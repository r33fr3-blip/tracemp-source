using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Database;
using LinqToDB;
using NeptuneEvo.Accounts.Email.Models;
using NeptuneEvo.Accounts.Email.Registration;
using NeptuneEvo.Handles;
using NeptuneEvo.Identity;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Utils;
using Redage.SDK;

namespace NeptuneEvo.Accounts.Email;

public class Repository
{
	private static readonly nLog Log = new nLog("Repository");

	private static readonly Dictionary<string, EmailVerification> PendingByHash = new Dictionary<string, EmailVerification>();

	private static readonly Dictionary<string, (ExtPlayer Player, string Email)> ConfirmationByHash = new Dictionary<string, (ExtPlayer, string)>();

	private static readonly ConcurrentDictionary<string, int> ConfirmWatchTicks = new ConcurrentDictionary<string, int>();

	private const int ConfirmWatchMaxTicks = 450;

	private const int ConfirmWatchIntervalMs = 2000;

	public static async Task<string> Add(ExtPlayer player, string login, string email, string promo, int type = 0)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			return string.Empty;
		}
		if (EmailValidator.Validate(email, out string canonical) != EmailValidationCode.Valid)
		{
			return string.Empty;
		}
		email = canonical;
		foreach (KeyValuePair<string, EmailVerification> item in PendingByHash.Where((KeyValuePair<string, EmailVerification> kv) => kv.Value.Player == player).ToList())
		{
			StopRegistrationConfirmWatch(item.Key);
			PendingByHash.Remove(item.Key);
			if (item.Value.IdentityAccountId > 0)
			{
				try
				{
					await IdentityClient.AbandonAccountAsync(item.Value.IdentityAccountId);
				}
				catch
				{
				}
			}
		}
		string hash = NeptuneEvo.Accounts.Repository.GetSha512($"{DateTime.Now.Ticks}_{Main.ServerNumber}_{login}_{email}");
		DateTime time = DateTime.Now.AddMinutes(15.0);
		string result;
		await using (WebSiteBD webSiteBD = ServerDb.OpenWebSite())
		{
			await webSiteBD.Verifyconfirm.Where((Verifyconfirms vc) => vc.Socialclub == sessionData.RealSocialClub).DeleteAsync();
			await webSiteBD.InsertAsync(new Verifyconfirms
			{
				Hash = hash,
				Email = email,
				Socialclub = sessionData.RealSocialClub,
				Data = time,
				ServerId = (sbyte)Main.ServerNumber,
				Type = (sbyte)type
			});
			PendingByHash[hash] = new EmailVerification
			{
				Hash = hash,
				Player = player,
				Login = login.ToLower(),
				Email = email,
				Promo = (promo ?? ""),
				IdentityAccountId = 0L,
				Socialclub = (sessionData.RealSocialClub ?? ""),
				DeviceUid = sessionData.DeviceUid,
				ExpiresAt = time,
				EmailConfirmed = false,
				Ga = null,
				Type = (sbyte)type
			};
			sessionData.AuntificationData.RegistrationVerifyHash = hash;
			sessionData.AuntificationData.Login = login.ToLower();
			sessionData.AuntificationData.Email = email;
			sessionData.AuntificationData.RegistrationPromo = promo ?? "";
			sessionData.AuntificationData.RegistrationVerifyExpires = time;
			sessionData.AuntificationData.RegistrationEmailConfirmed = false;
			StartRegistrationConfirmWatch(player, hash);
			result = hash;
		}
		return result;
	}

	public static ExtPlayer? LiveRegistrationPlayer(ExtPlayer? player)
	{
		if (player == null)
		{
			return null;
		}
		if (!Main.PlayerIdToEntity.TryGetValue(player.Value, out ExtPlayer value) || value == null)
		{
			return null;
		}
		if (value.GetSessionData() == null)
		{
			return null;
		}
		return value;
	}

	public static ExtPlayer? ResolvePendingPlayer(string hash)
	{
		if (!PendingByHash.TryGetValue(hash, out EmailVerification value))
		{
			return null;
		}
		return LiveRegistrationPlayer(value.Player);
	}

	private static string ConfirmWatchTimerId(string hash)
	{
		return "email_confirm_" + hash;
	}

	private static void StopRegistrationConfirmWatch(string hash)
	{
		if (!string.IsNullOrEmpty(hash))
		{
			ConfirmWatchTicks.TryRemove(hash, out var _);
			Timers.Stop(ConfirmWatchTimerId(hash));
		}
	}

	private static void StartRegistrationConfirmWatch(ExtPlayer player, string hash)
	{
		StopRegistrationConfirmWatch(hash);
		ConfirmWatchTicks[hash] = 0;
		int playerId = player.Value;
		Timers.Start(ConfirmWatchTimerId(hash), 2000, () =>
		{
			if (!ConfirmWatchTicks.TryGetValue(hash, out var value))
			{
				Timers.Stop(ConfirmWatchTimerId(hash));
			}
			else
			{
				value++;
				if (value > 450)
				{
					StopRegistrationConfirmWatch(hash);
				}
				else
				{
					ConfirmWatchTicks[hash] = value;
					if (!PendingByHash.ContainsKey(hash))
					{
						StopRegistrationConfirmWatch(hash);
					}
					else if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
					{
						ExtPlayer live;
						if (!PendingByHash.ContainsKey(hash))
						{
							StopRegistrationConfirmWatch(hash);
						}
						else if (!Main.PlayerIdToEntity.TryGetValue(playerId, out live) || live == null)
						{
							StopRegistrationConfirmWatch(hash);
						}
						else
						{
							SessionData sessionData = live.GetSessionData();
							if (sessionData == null)
							{
								StopRegistrationConfirmWatch(hash);
							}
							else if (!string.Equals(sessionData.AuntificationData.RegistrationVerifyHash, hash, StringComparison.Ordinal))
							{
								StopRegistrationConfirmWatch(hash);
							}
							else
							{
								if (!sessionData.AuntificationData.RegistrationEmailConfirmed)
								{
									try
									{
										await using (WebSiteBD webDb = ServerDb.OpenWebSite())
										{
											Verifyconfirmhandlers handler = await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(webDb.Verifyconfirmhandler, (Verifyconfirmhandlers h) => h.Hash == hash);
											if (handler == null)
											{
												return;
											}
											Verifyconfirms verifyconfirms = await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(webDb.Verifyconfirm, (Verifyconfirms v) => v.Hash == hash);
											if (verifyconfirms == null)
											{
												await webDb.Verifyconfirmhandler.Where((Verifyconfirmhandlers h) => h.Hash == hash).DeleteAsync();
												return;
											}
											await NeptuneEvo.Accounts.Email.Registration.Repository.VerificationConfirmAsync(hash, handler.Ga ?? string.Empty, verifyconfirms, live);
											await webDb.Verifyconfirm.Where((Verifyconfirms v) => v.Hash == hash).DeleteAsync();
											await webDb.Verifyconfirmhandler.Where((Verifyconfirmhandlers h) => h.Hash == hash).DeleteAsync();
											StopRegistrationConfirmWatch(hash);
										}
										return;
									}
									catch
									{
										return;
									}
								}
								StopRegistrationConfirmWatch(hash);
							}
						}
					}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "StartRegistrationConfirmWatch", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Accounts\\Email\\Repository.cs", 159) == TaskQueueAdmitResult.Rejected)
					{
						Log.Write("email confirm watch admit rejected");
					}
				}
			}
		});
	}

	public static void ClearRegistrationSession(ExtPlayer? player)
	{
		SessionData sessionData = player?.GetSessionData();
		if (sessionData != null)
		{
			string registrationVerifyHash = sessionData.AuntificationData.RegistrationVerifyHash;
			if (!string.IsNullOrEmpty(registrationVerifyHash))
			{
				StopRegistrationConfirmWatch(registrationVerifyHash);
			}
			sessionData.AuntificationData.RegistrationVerifyHash = string.Empty;
			sessionData.AuntificationData.RegistrationPromo = string.Empty;
			sessionData.AuntificationData.RegistrationVerifyExpires = DateTime.MinValue;
			sessionData.AuntificationData.RegistrationEmailConfirmed = false;
		}
	}

	private static IEnumerable<ExtPlayer> EnumerateRegistrationPlayers()
	{
		foreach (ExtPlayer value in Main.PlayerIdToEntity.Values)
		{
			if (!(value == null) && value.GetSessionData() != null)
			{
				yield return value;
			}
		}
	}

	public static ExtPlayer? FindPlayerByRegistrationHash(string hash)
	{
		if (string.IsNullOrEmpty(hash))
		{
			return null;
		}
		foreach (ExtPlayer item in EnumerateRegistrationPlayers())
		{
			SessionData sessionData = item.GetSessionData();
			if (sessionData != null && string.Equals(sessionData.AuntificationData.RegistrationVerifyHash, hash, StringComparison.Ordinal))
			{
				return item;
			}
		}
		return null;
	}

	public static ExtPlayer? FindOnlinePlayerBySocialclub(string socialclub)
	{
		if (string.IsNullOrEmpty(socialclub))
		{
			return null;
		}
		foreach (ExtPlayer item in EnumerateRegistrationPlayers())
		{
			SessionData sessionData = item.GetSessionData();
			if (sessionData != null && !string.IsNullOrEmpty(sessionData.RealSocialClub) && string.Equals(sessionData.RealSocialClub, socialclub, StringComparison.OrdinalIgnoreCase))
			{
				return item;
			}
		}
		return null;
	}

	public static ExtPlayer? FindOnlinePlayerByRegistrationEmail(string email)
	{
		if (string.IsNullOrWhiteSpace(email))
		{
			return null;
		}
		email = email.Trim();
		foreach (ExtPlayer item in EnumerateRegistrationPlayers())
		{
			SessionData sessionData = item.GetSessionData();
			if (sessionData != null && string.Equals(sessionData.AuntificationData.Email, email, StringComparison.OrdinalIgnoreCase))
			{
				return item;
			}
		}
		return null;
	}

	public static ExtPlayer? FindOnlinePlayerForRegistration(string hash, string? socialclub, string? email)
	{
		ExtPlayer extPlayer = FindPlayerByRegistrationHash(hash);
		if (extPlayer != null)
		{
			return extPlayer;
		}
		ExtPlayer extPlayer2 = FindOnlinePlayerBySocialclub(socialclub ?? "");
		if (extPlayer2 != null)
		{
			return extPlayer2;
		}
		return FindOnlinePlayerByRegistrationEmail(email ?? "");
	}

	public static void PrepSessionForConfirmHash(ExtPlayer player, string hash, Verifyconfirms? verifyRow)
	{
		if (verifyRow == null || string.IsNullOrEmpty(hash))
		{
			return;
		}
		SessionData sessionData = player.GetSessionData();
		if (sessionData != null && (string.IsNullOrEmpty(verifyRow.Email) || string.IsNullOrEmpty(sessionData.AuntificationData.Email) || string.Equals(sessionData.AuntificationData.Email, verifyRow.Email, StringComparison.OrdinalIgnoreCase)))
		{
			sessionData.AuntificationData.RegistrationVerifyHash = hash;
			if (verifyRow.Data > DateTime.MinValue)
			{
				sessionData.AuntificationData.RegistrationVerifyExpires = verifyRow.Data;
			}
		}
	}

	public static void BindRegistrationSession(ExtPlayer player, EmailVerification pending)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData != null)
		{
			AuntificationData auntificationData = sessionData.AuntificationData;
			auntificationData.RegistrationVerifyHash = pending.Hash;
			auntificationData.Login = pending.Login;
			auntificationData.Email = pending.Email;
			auntificationData.RegistrationPromo = pending.Promo ?? "";
			auntificationData.IdentityId = pending.IdentityAccountId;
			auntificationData.RegistrationVerifyExpires = pending.ExpiresAt;
			auntificationData.RegistrationEmailConfirmed = pending.EmailConfirmed;
		}
	}

	public static EmailVerification? TryPendingFromSession(SessionData? sessionData, string hash, string? ga, string? fallbackEmail = null, string? fallbackSocialclub = null, DateTime? fallbackExpires = null)
	{
		if (sessionData == null || string.IsNullOrEmpty(hash))
		{
			return null;
		}
		AuntificationData auntificationData = sessionData.AuntificationData;
		if (!string.Equals(auntificationData.RegistrationVerifyHash, hash, StringComparison.Ordinal))
		{
			return null;
		}
		DateTime dateTime = auntificationData.RegistrationVerifyExpires;
		if (dateTime <= DateTime.MinValue)
		{
			dateTime = fallbackExpires ?? DateTime.Now.AddMinutes(15.0);
		}
		if (dateTime < DateTime.Now)
		{
			return null;
		}
		string text = ((!string.IsNullOrEmpty(auntificationData.Email)) ? auntificationData.Email : (fallbackEmail ?? ""));
		if (string.IsNullOrEmpty(text) || string.IsNullOrEmpty(auntificationData.Login))
		{
			return null;
		}
		auntificationData.RegistrationEmailConfirmed = true;
		EmailVerification emailVerification = new EmailVerification
		{
			Hash = hash,
			Player = null,
			Login = auntificationData.Login.ToLower(),
			Email = text,
			Promo = (auntificationData.RegistrationPromo ?? ""),
			IdentityAccountId = 0L,
			Socialclub = ((!string.IsNullOrEmpty(sessionData.RealSocialClub)) ? sessionData.RealSocialClub : (fallbackSocialclub ?? "")),
			DeviceUid = sessionData.DeviceUid,
			ExpiresAt = dateTime,
			EmailConfirmed = true,
			Ga = (string.IsNullOrWhiteSpace(ga) ? null : ga),
			Type = 0
		};
		PendingByHash[hash] = emailVerification;
		return emailVerification;
	}

	public static async Task<string> AddConfirmation(ExtPlayer player, string email)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			return string.Empty;
		}
		if (EmailValidator.Validate(email, out string canonical) != EmailValidationCode.Valid)
		{
			return string.Empty;
		}
		email = canonical;
		string hash = NeptuneEvo.Accounts.Repository.GetSha512($"{DateTime.Now.Ticks}_{Main.ServerNumber}_confirm_{email}");
		DateTime data = DateTime.Now.AddMinutes(15.0);
		string result;
		await using (WebSiteBD webSiteBD = ServerDb.OpenWebSite())
		{
			await webSiteBD.InsertAsync(new Verifyconfirms
			{
				Hash = hash,
				Email = email,
				Socialclub = sessionData.RealSocialClub,
				Data = data,
				ServerId = (sbyte)Main.ServerNumber,
				Type = 1
			});
			ConfirmationByHash[hash] = (player, email);
			result = hash;
		}
		return result;
	}

	public static (ExtPlayer? player, string? email) GetConfirmation(string hash)
	{
		if (ConfirmationByHash.TryGetValue(hash, out (ExtPlayer, string) value))
		{
			return (player: value.Item1, email: value.Item2);
		}
		return (player: null, email: null);
	}

	public static void DeleteConfirmation(string hash)
	{
		ConfirmationByHash.Remove(hash);
	}

	public static void VerificationDelete(ExtPlayer player)
	{
		CancelPendingForPlayer(player);
	}

	public static void CancelPendingForPlayer(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			return;
		}
		string socialclub = sessionData.RealSocialClub ?? "";
		ClearRegistrationSession(player);
		foreach (KeyValuePair<string, EmailVerification> item in PendingByHash.Where((KeyValuePair<string, EmailVerification> kv) => kv.Value.Player == player).ToList())
		{
			StopRegistrationConfirmWatch(item.Key);
			PendingByHash.Remove(item.Key);
		}
		if (!string.IsNullOrEmpty(socialclub) && Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			await CancelPendingBySocialclubAsync(socialclub);
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "CancelPendingForPlayer", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Accounts\\Email\\Repository.cs", 426) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("Repository admit rejected");
		}
	}

	private static async Task CancelPendingBySocialclubAsync(string socialclub)
	{
		if (string.IsNullOrEmpty(socialclub))
		{
			return;
		}
		await using WebSiteBD webSiteBD = ServerDb.OpenWebSite();
		if (Main.ServerNumber != 0)
		{
			await webSiteBD.Verifyconfirm.Where((Verifyconfirms vc) => vc.ServerId == Main.ServerNumber && vc.Socialclub == socialclub).DeleteAsync();
		}
		else
		{
			await webSiteBD.Verifyconfirm.Where((Verifyconfirms vc) => vc.Socialclub == socialclub).DeleteAsync();
		}
		List<EmailVerification> list = PendingByHash.Values.Where((EmailVerification p) => p.Socialclub == socialclub).ToList();
		if (list.Count == 0)
		{
			return;
		}
		foreach (EmailVerification item in list)
		{
			PendingByHash.Remove(item.Hash);
			if (item.IdentityAccountId > 0)
			{
				try
				{
					await IdentityClient.AbandonAccountAsync(item.IdentityAccountId);
				}
				catch
				{
				}
			}
		}
	}

	public static async Task VerificationsDelete()
	{
		await using WebSiteBD webSiteBD = ServerDb.OpenWebSite();
		await webSiteBD.Verifyconfirm.Where((Verifyconfirms vc) => vc.ServerId == Main.ServerNumber).DeleteAsync();
	}

	public static Task<EmailVerification?> GetPendingAsync(string hash)
	{
		if (string.IsNullOrEmpty(hash))
		{
			return Task.FromResult<EmailVerification>(null);
		}
		PendingByHash.TryGetValue(hash, out EmailVerification value);
		if (value == null || value.ExpiresAt < DateTime.Now)
		{
			return Task.FromResult<EmailVerification>(null);
		}
		return Task.FromResult(value);
	}

	public static Task<EmailVerification?> ConfirmEmailAsync(string hash, string ga)
	{
		if (string.IsNullOrWhiteSpace(hash) || hash.Length != 128)
		{
			return Task.FromResult<EmailVerification>(null);
		}
		if (!PendingByHash.TryGetValue(hash, out EmailVerification value) || value.ExpiresAt < DateTime.Now)
		{
			return Task.FromResult<EmailVerification>(null);
		}
		value.EmailConfirmed = true;
		value.Ga = (string.IsNullOrWhiteSpace(ga) ? null : ga);
		value.Player = null;
		return Task.FromResult(value);
	}

	public static async Task<EmailVerification?> ConfirmEmailFromVerifyAsync(string hash, string ga, string email, string socialclub, DateTime expiresAt, sbyte type)
	{
		if (string.IsNullOrWhiteSpace(hash) || hash.Length != 128)
		{
			return null;
		}
		if (expiresAt < DateTime.Now)
		{
			return null;
		}
		if (PendingByHash.TryGetValue(hash, out EmailVerification value) && value.ExpiresAt >= DateTime.Now)
		{
			value.EmailConfirmed = true;
			value.Ga = (string.IsNullOrWhiteSpace(ga) ? null : ga);
			value.Player = null;
			return value;
		}
		ExtPlayer extPlayer = FindPlayerByRegistrationHash(hash) ?? FindOnlinePlayerBySocialclub(socialclub);
		if (extPlayer != null)
		{
			SessionData sessionData = extPlayer.GetSessionData();
			if (sessionData != null && string.IsNullOrEmpty(sessionData.AuntificationData.RegistrationVerifyHash) && !string.IsNullOrEmpty(sessionData.AuntificationData.Login))
			{
				sessionData.AuntificationData.RegistrationVerifyHash = hash;
				sessionData.AuntificationData.RegistrationVerifyExpires = expiresAt;
				if (!string.IsNullOrEmpty(email))
				{
					sessionData.AuntificationData.Email = email;
				}
			}
			EmailVerification emailVerification = TryPendingFromSession(sessionData, hash, ga, email, socialclub, expiresAt);
			if (emailVerification != null)
			{
				return emailVerification;
			}
		}
		return null;
	}

	public static Task<EmailVerification?> FindActiveForSocialclubAsync(string socialclub)
	{
		if (string.IsNullOrEmpty(socialclub))
		{
			return Task.FromResult<EmailVerification>(null);
		}
		return Task.FromResult((from p in PendingByHash.Values
			where string.Equals(p.Socialclub, socialclub, StringComparison.OrdinalIgnoreCase) && p.ExpiresAt >= DateTime.Now
			orderby p.ExpiresAt descending
			select p).FirstOrDefault());
	}

	public static Task<EmailVerification?> FindConfirmedForConnectAsync(string socialclub, string? deviceUid)
	{
		if (string.IsNullOrEmpty(socialclub))
		{
			return Task.FromResult<EmailVerification>(null);
		}
		IEnumerable<EmailVerification> source = PendingByHash.Values.Where((EmailVerification p) => string.Equals(p.Socialclub, socialclub, StringComparison.OrdinalIgnoreCase) && p.EmailConfirmed && p.ExpiresAt >= DateTime.Now);
		if (Main.ServerNumber != 0 && !string.IsNullOrEmpty(deviceUid))
		{
			source = source.Where((EmailVerification p) => p.DeviceUid == null || p.DeviceUid == deviceUid);
		}
		return Task.FromResult(source.OrderByDescending((EmailVerification p) => p.ExpiresAt).FirstOrDefault());
	}

	public static Task DeletePendingAsync(string hash)
	{
		if (!string.IsNullOrEmpty(hash))
		{
			PendingByHash.Remove(hash);
		}
		return Task.CompletedTask;
	}

	public static Task DeletePendingForCredentialsAsync(string socialclub, string login, string email)
	{
		if (string.IsNullOrEmpty(socialclub))
		{
			return Task.CompletedTask;
		}
		login = login.ToLower();
		foreach (string item in (from kv in PendingByHash
			where kv.Value.Socialclub == socialclub && kv.Value.Login == login && kv.Value.Email == email
			select kv.Key).ToList())
		{
			PendingByHash.Remove(item);
		}
		return Task.CompletedTask;
	}

	public static async Task DeleteToTime()
	{
		await using WebSiteBD webSiteBD = ServerDb.OpenWebSite();
		await webSiteBD.Verifyconfirm.Where((Verifyconfirms vc) => vc.ServerId == Main.ServerNumber && vc.Data < DateTime.Now).DeleteAsync();
		List<EmailVerification> list = PendingByHash.Values.Where((EmailVerification p) => p.ExpiresAt < DateTime.Now).ToList();
		if (list.Count == 0)
		{
			return;
		}
		List<ExtPlayer> notifyPlayers = (from p in list
			select p.Player into p
			where p != null && p.IsSessionData()
			select p).Distinct().ToList();
		foreach (EmailVerification item in list)
		{
			PendingByHash.Remove(item.Hash);
			if (item.IdentityAccountId > 0)
			{
				try
				{
					await IdentityClient.AbandonAccountAsync(item.IdentityAccountId);
				}
				catch
				{
				}
			}
		}
		Trigger.SetMainTask(() =>
		{
			foreach (ExtPlayer item2 in notifyPlayers)
			{
				if (!(item2 == null) && item2.Exists)
				{
					Notify.Send(item2, NotifyType.Success, NotifyPosition.BottomCenter, "Истекло время на подтверждение почты. Попробуйте еще раз!", 10000);
				}
			}
		}, "DeleteToTime", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Accounts\\Email\\Repository.cs", 633);
	}
}
