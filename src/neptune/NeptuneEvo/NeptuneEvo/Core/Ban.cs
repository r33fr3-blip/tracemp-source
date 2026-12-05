using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Database;
using LinqToDB;
using NeptuneEvo.Accounts;
using NeptuneEvo.Accounts.Models;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Core.Identity;
using NeptuneEvo.Handles;
using NeptuneEvo.Identity;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Utils;
using Redage.SDK;

namespace NeptuneEvo.Core;

internal class Ban
{
	private static readonly nLog Log = new nLog("Core.Ban");

	private const int PendingIpBanDisplayNameMaxLen = 52;

	public static bool IsUsableHardwareId(string? hwid)
	{
		if (!string.IsNullOrEmpty(hwid))
		{
			return !string.Equals(hwid, "NONE", StringComparison.OrdinalIgnoreCase);
		}
		return false;
	}

	public static bool IsUsableSocialClubId(string? socialclub)
	{
		if (!string.IsNullOrEmpty(socialclub))
		{
			return !string.Equals(socialclub, "NONE", StringComparison.OrdinalIgnoreCase);
		}
		return false;
	}

	public static bool MatchesConnectIdentity(Banneds ban, string? liveHwid, string? liveSocialClub, long? liveAccountId = null)
	{
		if (ban == null)
		{
			return false;
		}
		string text = ban.Socialclub ?? "";
		string text2 = liveSocialClub ?? "";
		if (IsUsableSocialClubId(text) && IsUsableSocialClubId(text2) && string.Equals(text, text2, StringComparison.Ordinal))
		{
			return true;
		}
		if (liveAccountId.HasValue && liveAccountId.GetValueOrDefault() > 0)
		{
			long? accountId = ban.AccountId;
			if (accountId.HasValue && accountId.GetValueOrDefault() > 0 && ban.AccountId.Value == liveAccountId.Value)
			{
				return true;
			}
		}
		if (!IsUsableHardwareId(liveHwid) || !IsUsableHardwareId(ban.Hwid))
		{
			return false;
		}
		if (!string.Equals(ban.Hwid, liveHwid, StringComparison.OrdinalIgnoreCase))
		{
			return false;
		}
		if (!IsUsableSocialClubId(text))
		{
			return true;
		}
		if (string.Equals(text, text2, StringComparison.Ordinal))
		{
			return true;
		}
		Log.Write($"Hardban HWID near-miss banId={ban.Id} banSc={text} liveSc={text2} banAccount={ban.AccountId} liveAccount={liveAccountId}", nLog.Type.Warn);
		return false;
	}

	public static async Task<Banneds?> FindActiveHardBanForConnectAsync(ServerBD db, string? liveHwid, string? liveSocialClub, long? liveAccountId = null)
	{
		if (db == null)
		{
			return null;
		}
		DateTime now = ServerTime.NowMsk;
		bool scOk = IsUsableSocialClubId(liveSocialClub);
		bool hwidOk = IsUsableHardwareId(liveHwid);
		long accountIdValue = liveAccountId.GetValueOrDefault();
		bool accountOk = accountIdValue > 0;
		string liveSc = liveSocialClub ?? "";
		string liveHw = liveHwid ?? "";
		if (!scOk && !hwidOk && !accountOk)
		{
			return null;
		}
		foreach (Banneds item in await LinqToDBAsyncCompatibility.ToListAsync(from b in db.Banned
			where b.Until > now && b.Ishard > 0
			where (accountOk && (b.AccountId ?? 0) == accountIdValue) || (scOk && (b.Socialclub ?? "") == liveSc) || (hwidOk && (b.Hwid ?? "") == liveHw)
			orderby b.Id descending
			select b).ConfigureAwait(continueOnCapturedContext: false))
		{
			if (MatchesConnectIdentity(item, liveHwid, liveSocialClub, liveAccountId))
			{
				return item;
			}
		}
		return null;
	}

	public static async Task<Banneds?>? GetIsHard(string hwid)
	{
		try
		{
			if (!IsUsableHardwareId(hwid))
			{
				return null;
			}
			Banneds result;
			await using (ServerBD db = ServerDb.OpenMain())
			{
				result = await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(from b in db.Banned
					where b.Hwid == hwid
					where b.Ishard > 0
					where b.Until > ServerTime.NowMsk
					select b);
			}
			return result;
		}
		catch (Exception ex)
		{
			Log.Write("Delete Exception: " + ex.ToString());
		}
		return null;
	}

	public static async Task<Banneds?>? GetBanToUUID(ServerBD db, int UUID)
	{
		try
		{
			return await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(from b in db.Banned
				where b.Uuid == UUID
				where b.Until > ServerTime.NowMsk
				select b);
		}
		catch (Exception ex)
		{
			Log.Write("Delete Exception: " + ex.ToString());
		}
		return null;
	}

	public static async Task<Banneds?>? GetBanToLogin(string Login)
	{
		_ = 2;
		try
		{
			Banneds result;
			await using (ServerBD db = ServerDb.OpenMain())
			{
				long[] accountIds = await ResolveBanAccountIdsAsync(db, Login).ConfigureAwait(continueOnCapturedContext: false);
				result = ((accountIds.Length != 0) ? (await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(from b in db.Banned
					where b.AccountId != (long?)null && accountIds.Contains(b.AccountId.Value)
					where b.Until > ServerTime.NowMsk
					select b)) : null);
			}
			return result;
		}
		catch (Exception ex)
		{
			Log.Write("Delete Exception: " + ex.ToString());
		}
		return null;
	}

	private static async Task<long[]> ResolveBanAccountIdsAsync(ServerBD db, string login)
	{
		long identityId = await IdentityClient.ResolveAccountIdAsync(login).ConfigureAwait(continueOnCapturedContext: false);
		if (identityId <= 0)
		{
			return Array.Empty<long>();
		}
		long num = await AccountIds.ResolveByIdentityAsync(identityId).ConfigureAwait(continueOnCapturedContext: false);
		HashSet<long> accountIds = new HashSet<long>();
		if (num > 0)
		{
			accountIds.Add(num);
		}
		if (identityId != num)
		{
			long num2 = await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(from a in db.Accounts
				where a.Id == identityId
				select a.TraceId).ConfigureAwait(continueOnCapturedContext: false);
			if (num2 <= 0 || num2 == identityId)
			{
				accountIds.Add(identityId);
			}
		}
		return accountIds.ToArray();
	}

	public static async Task AddOrUpdateBannedIp(ServerBD db, string ip, DateTime until, int? idBanned)
	{
		try
		{
			DateTime dateTime = ServerTime.NowMsk.AddDays(14.0);
			if (until > dateTime)
			{
				until = dateTime;
			}
			if (await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(db.BannedIps.Where((BannedIps b) => b.Ip == ip)) != null)
			{
				await db.BannedIps.Where((BannedIps b) => b.Ip == ip).Set((BannedIps b) => b.Until, until).Set((BannedIps b) => b.IdBanned, idBanned)
					.UpdateAsync();
			}
			else
			{
				await db.InsertAsync(new BannedIps
				{
					Ip = ip,
					Until = until,
					IdBanned = idBanned
				});
			}
		}
		catch (Exception ex)
		{
			Log.Write("AddOrUpdateBannedIp Exception: " + ex.ToString());
		}
	}

	private static async Task ApplyHardBanIpListAsync(ServerBD db, string ip, int? idBanned)
	{
		Task<int?> asnForIpAsync = VpnCheck.GetAsnForIpAsync(ip);
		if (asnForIpAsync == null)
		{
			Log.Write("HardBan: BannedIps не добавлен (ASN task null) ip=" + ip);
			return;
		}
		int? num = await asnForIpAsync;
		if (!num.HasValue)
		{
			Log.Write("HardBan: BannedIps не добавлен (ASN не определён) ip=" + ip);
			return;
		}
		if (!VpnCheck.IsSafeToHardBanIp(num.Value))
		{
			Log.Write($"HardBan: BannedIps пропущен (vpn/hosting) ip={ip} asn={num.Value} score={VpnCheck.Classify(num.Value)}");
			return;
		}
		Log.Write($"HardBan: BannedIps добавлен ip={ip} asn={num.Value}");
		await AddOrUpdateBannedIp(db, ip, ServerTime.NowMsk.AddDays(14.0), idBanned);
	}

	public static async Task<bool> TryFinalizePendingIpBanAsync(ExtPlayer player)
	{
		SessionData sessionData = player?.GetSessionData();
		if (sessionData == null || !sessionData.PendingIpBanUntil.HasValue)
		{
			return false;
		}
		AccountData accountData = player.GetAccountData();
		if (accountData == null)
		{
			return false;
		}
		string playerAddress = sessionData.Address ?? "";
		string playerSerial = sessionData.RealHWID;
		string realSocialClub = sessionData.RealSocialClub;
		bool result;
		await using (ServerBD db = ServerDb.OpenMain())
		{
			BannedIps ipBan = await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(db.BannedIps.Where((BannedIps b) => b.Ip == playerAddress && b.Until > ServerTime.NowMsk));
			if (ipBan == null)
			{
				sessionData.PendingIpBanUntil = null;
				sessionData.PendingIpBanSourceBannedId = null;
				result = false;
			}
			else if (await LinqToDBAsyncCompatibility.AnyAsync(db.IpWhitelist, (IpWhitelists w) => w.Ip == playerAddress))
			{
				sessionData.PendingIpBanUntil = null;
				sessionData.PendingIpBanSourceBannedId = null;
				result = false;
			}
			else
			{
				Banneds banneds = null;
				if (ipBan.IdBanned.HasValue)
				{
					banneds = await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(db.Banned.Where((Banneds b) => b.Id == ipBan.IdBanned.Value));
				}
				string deviceUid = sessionData.DeviceUid ?? "";
				string fpHash = sessionData.FpHash ?? "";
				string fpEnvHash = sessionData.FpEnvHash ?? "";
				bool flag = (banneds?.Hwid ?? "") != (playerSerial ?? "");
				bool flag2 = (banneds?.Socialclub ?? "") != (realSocialClub ?? "");
				bool flag3 = !string.IsNullOrEmpty(deviceUid) && (banneds?.DeviceUid ?? "") != deviceUid;
				bool needNewRecord = banneds != null && (flag | flag2 | flag3);
				int uuid = -1;
				string displayName = accountData.Login ?? "";
				if (accountData.LastSelectCharUUID > 0)
				{
					var anon = await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(from c in db.Characters
						where c.Uuid == accountData.LastSelectCharUUID
						select new { c.Uuid, c.Firstname, c.Lastname });
					if (anon != null)
					{
						uuid = anon.Uuid;
						string text = anon.Firstname ?? "";
						string text2 = anon.Lastname ?? "";
						displayName = ((string.IsNullOrEmpty(text) && string.IsNullOrEmpty(text2)) ? (accountData.Login ?? "") : (text + "_" + text2));
					}
				}
				if (displayName.Length > 52)
				{
					displayName = displayName.Substring(0, 52);
				}
				bool shouldInsert = false;
				if (needNewRecord)
				{
					shouldInsert = true;
				}
				else if (!(await LinqToDBAsyncCompatibility.AnyAsync(db.Banned, (Banneds b) => b.Ip == playerAddress && b.Until > ServerTime.NowMsk && (b.Hwid ?? "") == (playerSerial ?? "") && (b.Socialclub ?? "") == (realSocialClub ?? ""))))
				{
					shouldInsert = true;
				}
				if (shouldInsert)
				{
					await db.InsertAsync(new Banneds
					{
						Uuid = uuid,
						Name = displayName,
						AccountId = accountData.AccountId,
						Time = ServerTime.NowMsk,
						Until = ipBan.Until,
						Ishard = 1,
						Ip = (VpnCheck.IsPrivateIp(playerAddress) ? null : playerAddress),
						Socialclub = SocialClubField.ForBanned(realSocialClub ?? ""),
						Hwid = playerSerial,
						DeviceUid = (string.IsNullOrEmpty(deviceUid) ? null : deviceUid),
						FpHash = (string.IsNullOrEmpty(fpHash) ? null : fpHash),
						FpEnvHash = (string.IsNullOrEmpty(fpEnvHash) ? null : fpEnvHash),
						Reason = "Бан по IP",
						Byadmin = "system"
					});
				}
				sessionData.PendingIpBanUntil = null;
				sessionData.PendingIpBanSourceBannedId = null;
				DateTime until = ipBan.Until;
				Trigger.SetMainTask(() =>
				{
					try
					{
						if (!(player == null) && player.IsSessionData())
						{
							player.setBan("Вы заблокированы по IP до " + ServerTime.FormatBanUntilBody(until) + ". Причина: Бан по IP (system)");
							player.Kick("Бан по IP");
						}
					}
					catch (Exception arg)
					{
						Log.Write($"TryFinalizePendingIpBanAsync SetMainTask Exception: {arg}");
					}
				}, "TryFinalizePendingIpBanAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Ban.cs", 358);
				result = true;
			}
		}
		return result;
	}

	public static void Online(ExtPlayer player, DateTime until, bool ishard, string reason, string admin)
	{
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			try
			{
				await OnlineAsync(player, until, ishard, reason, admin);
			}
			catch (Exception ex)
			{
				Log.Write("Online Exception: " + ex.ToString());
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Online", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Ban.cs", 378) != TaskQueueAdmitResult.Accepted)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
		}
	}

	public static async Task<Banneds?> OnlineAsync(ExtPlayer player, DateTime until, bool ishard, string reason, string admin)
	{
		_ = 2;
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return null;
			}
			AccountData accountData = player.GetAccountData();
			if (accountData == null)
			{
				return null;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				Log.Write("Can't ban player " + sessionData.Name, nLog.Type.Error);
				return null;
			}
			int uUID = characterData.UUID;
			string name = sessionData.Name;
			_ = accountData.Login;
			string address = sessionData.Address ?? "";
			string realSocialClub = sessionData.RealSocialClub;
			string realHWID = sessionData.RealHWID;
			string deviceUid = sessionData.DeviceUid;
			string fpHash = sessionData.FpHash;
			string fpEnvHash = sessionData.FpEnvHash;
			string ip = (VpnCheck.IsPrivateIp(address) ? null : address);
			Banneds result;
			await using (ServerBD db = ServerDb.OpenMain())
			{
				Banneds banRecord = new Banneds
				{
					Uuid = uUID,
					Name = name,
					AccountId = accountData.AccountId,
					Time = ServerTime.NowMsk,
					Until = until,
					Ishard = Convert.ToSByte(ishard),
					Ip = ip,
					Socialclub = SocialClubField.ForBanned(realSocialClub ?? ""),
					Hwid = realHWID,
					DeviceUid = (string.IsNullOrEmpty(deviceUid) ? null : deviceUid),
					FpHash = (string.IsNullOrEmpty(fpHash) ? null : fpHash),
					FpEnvHash = (string.IsNullOrEmpty(fpEnvHash) ? null : fpEnvHash),
					Reason = reason,
					Byadmin = admin
				};
				object obj = await db.InsertWithIdentityAsync(banRecord);
				if (obj != null)
				{
					banRecord.Id = Convert.ToInt32(obj);
				}
				if (ishard && !string.IsNullOrEmpty(address) && !VpnCheck.IsPrivateIp(address))
				{
					int? idBanned = ((banRecord.Id > 0) ? new int?(banRecord.Id) : ((int?)null));
					await ApplyHardBanIpListAsync(db, address, idBanned);
				}
				result = banRecord;
			}
			return result;
		}
		catch (Exception ex)
		{
			Log.Write("OnlineAsync Exception: " + ex.ToString());
			return null;
		}
	}

	public static bool EnforceOnlineHardBan(ExtPlayer target, DateTime until, string reason, string adminName, int adminUuidForLog)
	{
		if (Trigger.IsOnMainThread)
		{
			return Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				try
				{
					await EnforceOnlineHardBanAsync(target, until, reason, adminName, adminUuidForLog).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch (Exception arg2)
				{
					Log.Write($"EnforceOnlineHardBan Exception: {arg2}");
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "EnforceOnlineHardBan", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Ban.cs", 464) == TaskQueueAdmitResult.Accepted;
		}
		try
		{
			return EnforceOnlineHardBanAsync(target, until, reason, adminName, adminUuidForLog).GetAwaiter().GetResult();
		}
		catch (Exception arg)
		{
			Log.Write($"EnforceOnlineHardBan Exception: {arg}");
			return false;
		}
	}

	public static async Task<bool> EnforceOnlineHardBanAsync(ExtPlayer target, DateTime until, string reason, string adminName, int adminUuidForLog)
	{
		CharacterData characterData = target.GetCharacterData();
		if (characterData == null)
		{
			return false;
		}
		AccountData accountData = target.GetAccountData();
		long? accountId = ((accountData != null && accountData.AccountId > 0) ? new long?(accountData.AccountId) : ((long?)null));
		Banneds ban = await OnlineAsync(target, until, ishard: true, reason, adminName).ConfigureAwait(continueOnCapturedContext: false);
		if (ban == null)
		{
			return false;
		}
		await Trigger.RunOnMainThreadAsync(() =>
		{
			if (Main.SafeEntityExists(target))
			{
				GameLog.Ban(adminUuidForLog, characterData.UUID, accountId, until, reason, isHard: true);
				SessionData sessionData = target.GetSessionData();
				if (sessionData != null)
				{
					sessionData.AccBanned = true;
				}
				target.setHardBan(ban);
			}
		}, "EnforceOnlineHardBanAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Ban.cs", 497).ConfigureAwait(continueOnCapturedContext: false);
		return true;
	}

	public static bool EnforceOnlineBan(ExtPlayer target, DateTime until, string reason, string adminName, int adminUuidForLog)
	{
		if (Trigger.IsOnMainThread)
		{
			return Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				try
				{
					await EnforceOnlineBanAsync(target, until, reason, adminName, adminUuidForLog).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch (Exception arg2)
				{
					Log.Write($"EnforceOnlineBan Exception: {arg2}");
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "EnforceOnlineBan", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Ban.cs", 512) == TaskQueueAdmitResult.Accepted;
		}
		try
		{
			return EnforceOnlineBanAsync(target, until, reason, adminName, adminUuidForLog).GetAwaiter().GetResult();
		}
		catch (Exception arg)
		{
			Log.Write($"EnforceOnlineBan Exception: {arg}");
			return false;
		}
	}

	public static async Task<bool> EnforceOnlineBanAsync(ExtPlayer target, DateTime until, string reason, string adminName, int adminUuidForLog)
	{
		CharacterData characterData = target.GetCharacterData();
		if (characterData == null)
		{
			return false;
		}
		AccountData accountData = target.GetAccountData();
		long? accountId = ((accountData != null && accountData.AccountId > 0) ? new long?(accountData.AccountId) : ((long?)null));
		if (await OnlineAsync(target, until, ishard: false, reason, adminName).ConfigureAwait(continueOnCapturedContext: false) == null)
		{
			return false;
		}
		await Trigger.RunOnMainThreadAsync(() =>
		{
			if (Main.SafeEntityExists(target))
			{
				GameLog.Ban(adminUuidForLog, characterData.UUID, accountId, until, reason, isHard: false);
				SessionData sessionData = target.GetSessionData();
				if (sessionData != null)
				{
					sessionData.AccBanned = true;
				}
				string text = ((until.Year >= 3000) ? ServerTime.FormatBanUntilBody(until) : ("до " + ServerTime.FormatBanUntilBody(until)));
				target.setBan("Вы заблокированы " + text + ". Причина: " + reason);
			}
		}, "EnforceOnlineBanAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Ban.cs", 545).ConfigureAwait(continueOnCapturedContext: false);
		return true;
	}

	public static void DisconnectBannedOnline(ExtPlayer target, bool isHard, string reason, string adminName, int uuid, string login, DateTime until)
	{
		if (!(target == null) && target.Exists)
		{
			SessionData sessionData = target.GetSessionData();
			if (sessionData != null)
			{
				sessionData.AccBanned = true;
			}
			if (isHard)
			{
				target.setHardBan(new Banneds
				{
					Uuid = uuid,
					Name = target.Name,
					AccountId = target.GetAccountData()?.AccountId,
					Time = ServerTime.NowMsk,
					Until = until,
					Ishard = 1,
					Reason = reason,
					Byadmin = adminName
				});
			}
			else
			{
				string text = ((until.Year >= 3000) ? ServerTime.FormatBanUntilBody(until) : ("до " + ServerTime.FormatBanUntilBody(until)));
				target.setBan("Вы заблокированы " + text + ". Причина: " + reason);
			}
		}
	}

	public static async Task<Banneds?> GetBanByUuidAsync(int uuid)
	{
		try
		{
			Banneds result;
			await using (ServerBD db = ServerDb.OpenMain())
			{
				result = await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(db.Banned.Where((Banneds b) => b.Uuid == uuid && b.Until > ServerTime.NowMsk));
			}
			return result;
		}
		catch (Exception ex)
		{
			Log.Write("GetBanByUuidAsync Exception: " + ex.ToString());
			return null;
		}
	}

	public static Banneds? GetBanByUuid(int uuid)
	{
		try
		{
			if (Trigger.IsOnMainThread)
			{
				Log.Write($"GetBanByUuid refused on Main uuid={uuid}");
				return null;
			}
			return GetBanByUuidAsync(uuid).ConfigureAwait(continueOnCapturedContext: false).GetAwaiter().GetResult();
		}
		catch (Exception ex)
		{
			Log.Write("GetBanByUuid Exception: " + ex.ToString());
			return null;
		}
	}

	public static async Task<HashSet<int>> GetActiveBannedUuidsAsync(IReadOnlyCollection<int> uuids)
	{
		HashSet<int> result = new HashSet<int>();
		if (uuids == null || uuids.Count == 0)
		{
			return result;
		}
		try
		{
			List<int> list = uuids.Where((int u) => u > 0).Distinct().ToList();
			if (list.Count == 0)
			{
				return result;
			}
			DateTime now = ServerTime.NowMsk;
			await using ServerBD db = ServerDb.OpenMain();
			foreach (int item in await LinqToDBAsyncCompatibility.ToListAsync(from b in db.Banned
				where list.Contains(b.Uuid) && b.Until > now
				select b.Uuid).ConfigureAwait(continueOnCapturedContext: false))
			{
				result.Add(item);
			}
		}
		catch (Exception ex)
		{
			Log.Write("GetActiveBannedUuidsAsync Exception: " + ex.ToString());
		}
		return result;
	}

	public static async Task<bool> UpgradeOfflineSoftBanToHardAsync(string nickname, DateTime until, string reason, string admin)
	{
		_ = 8;
		try
		{
			if (!IdentityLookup.TryGetUuidByName(nickname, out var uuid) || uuid <= 0)
			{
				return false;
			}
			bool result;
			await using (ServerBD db = ServerDb.OpenMain())
			{
				Banneds ban = await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(db.Banned.Where((Banneds b) => b.Uuid == uuid));
				if (ban == null || ban.Ishard > 0)
				{
					result = false;
				}
				else
				{
					string login = await Main.GetLoginFromUUIDAsync(uuid).ConfigureAwait(continueOnCapturedContext: false);
					if (login == null)
					{
						result = false;
					}
					else
					{
						await IdentityClient.EnsureHealthyCachedAsync();
						if (!IdentityClient.IsAvailable)
						{
							result = false;
						}
						else
						{
							long identityId = (await IdentityClient.LookupAccountAsync(login).ConfigureAwait(continueOnCapturedContext: false))?.AccountId ?? 0;
							if (identityId <= 0)
							{
								result = false;
							}
							else
							{
								var anon = await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(from a in db.Accounts
									select new { a.Hwid, a.Ip, a.Id, a.Socialclub, a.TraceId } into a
									where a.TraceId == identityId
									select a);
								if (anon == null)
								{
									result = false;
								}
								else
								{
									long accountId = anon.Id;
									string ip = anon.Ip;
									string socialclub = anon.Socialclub ?? "";
									string hwid = anon.Hwid;
									string deviceUid = null;
									string fpHash = null;
									string fpEnvHash = null;
									AccountDevices accountDevices = await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(from d in db.AccountDevices
										where d.AccountId == accountId
										orderby d.LastSeen descending
										select d);
									if (accountDevices != null)
									{
										deviceUid = accountDevices.DeviceUid;
										fpHash = accountDevices.FpHash;
										fpEnvHash = accountDevices.FpEnvHash;
									}
									await db.Banned.Where((Banneds b) => b.Id == ban.Id).Set((Banneds b) => b.Ishard, Convert.ToSByte(1)).Set((Banneds b) => b.Until, until)
										.Set((Banneds b) => b.Reason, reason)
										.Set((Banneds b) => b.Byadmin, admin)
										.Set((Banneds b) => b.AccountId, accountId)
										.Set((Banneds b) => b.Ip, VpnCheck.IsPrivateIp(ip) ? null : ip)
										.Set((Banneds b) => b.Socialclub, SocialClubField.ForBanned(socialclub))
										.Set((Banneds b) => b.Hwid, hwid)
										.Set((Banneds b) => b.DeviceUid, string.IsNullOrEmpty(deviceUid) ? null : deviceUid)
										.Set((Banneds b) => b.FpHash, string.IsNullOrEmpty(fpHash) ? null : fpHash)
										.Set((Banneds b) => b.FpEnvHash, string.IsNullOrEmpty(fpEnvHash) ? null : fpEnvHash)
										.UpdateAsync();
									if (!string.IsNullOrEmpty(ip) && !VpnCheck.IsPrivateIp(ip))
									{
										await ApplyHardBanIpListAsync(db, ip, ban.Id);
									}
									result = true;
								}
							}
						}
					}
				}
			}
			return result;
		}
		catch (Exception ex)
		{
			Log.Write("UpgradeOfflineSoftBanToHardAsync Exception: " + ex.ToString());
			return false;
		}
	}

	public static bool UpgradeOfflineSoftBanToHard(string nickname, DateTime until, string reason, string admin)
	{
		if (Trigger.IsOnMainThread)
		{
			return Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				try
				{
					await UpgradeOfflineSoftBanToHardAsync(nickname, until, reason, admin).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch (Exception arg)
				{
					Log.Write($"UpgradeOfflineSoftBanToHard Exception: {arg}");
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "UpgradeOfflineSoftBanToHard", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Ban.cs", 732) == TaskQueueAdmitResult.Accepted;
		}
		try
		{
			return UpgradeOfflineSoftBanToHardAsync(nickname, until, reason, admin).ConfigureAwait(continueOnCapturedContext: false).GetAwaiter().GetResult();
		}
		catch (Exception ex)
		{
			Log.Write("UpgradeOfflineSoftBanToHard Exception: " + ex.ToString());
			return false;
		}
	}

	public static bool OfflineBanToNickName(string nickname, DateTime until, bool ishard, string reason, string admin, int uuid = 0)
	{
		if (Trigger.IsOnMainThread)
		{
			return Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				try
				{
					await OfflineBanToNickNameAsync(nickname, until, ishard, reason, admin, uuid).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch (Exception arg)
				{
					Log.Write($"OfflineBanToNickName Exception: {arg}");
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "OfflineBanToNickName", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Ban.cs", 761) == TaskQueueAdmitResult.Accepted;
		}
		try
		{
			return OfflineBanToNickNameAsync(nickname, until, ishard, reason, admin, uuid).ConfigureAwait(continueOnCapturedContext: false).GetAwaiter().GetResult();
		}
		catch (Exception ex)
		{
			Log.Write("OfflineBanToNickName Exception: " + ex.ToString());
			return false;
		}
	}

	public static void QueueOfflineBan(string nickname, DateTime until, bool ishard, string reason, string admin, int uuid, Action<bool> done)
	{
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			bool ok = false;
			try
			{
				ok = await OfflineBanToNickNameAsync(nickname, until, ishard, reason, admin, uuid);
			}
			catch (Exception arg)
			{
				Log.Write($"QueueOfflineBan Exception: {arg}");
			}
			Trigger.SetMainTask(() =>
			{
				try
				{
					done(ok);
				}
				catch (Exception arg2)
				{
					Log.Write($"QueueOfflineBan done Exception: {arg2}");
				}
			}, "QueueOfflineBan", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Ban.cs", 799);
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "QueueOfflineBan", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Ban.cs", 788) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("Ban SetDefaultTask admit rejected");
		}
	}

	public static async Task<bool> OfflineBanToNickNameAsync(string nickname, DateTime until, bool ishard, string reason, string admin, int uuid = 0)
	{
		try
		{
			if (uuid <= 0 && (!IdentityLookup.TryGetUuidByName(nickname, out uuid) || uuid <= 0))
			{
				Log.Write("OfflineBanToNickName skip: no uuid nick=" + nickname);
				return false;
			}
			if (IdentityLookup.TryGetPlayerName(uuid, out string name) && !string.IsNullOrEmpty(name))
			{
				nickname = name;
			}
			bool result;
			await using (ServerBD db = ServerDb.OpenMain())
			{
				string ip;
				string socialclub;
				string hwid;
				long? accountIdForBan;
				string deviceUid;
				string fpHash;
				string fpEnvHash;
				if (await LinqToDBAsyncCompatibility.AnyAsync(db.Banned, (Banneds b) => b.Uuid == uuid && b.Until > ServerTime.NowMsk))
				{
					Log.Write($"OfflineBanToNickName skip: already banned uuid={uuid}");
					result = false;
				}
				else
				{
					ip = "";
					socialclub = "";
					hwid = "";
					accountIdForBan = null;
					deviceUid = null;
					fpHash = null;
					fpEnvHash = null;
					if (!ishard)
					{
						goto IL_08fd;
					}
					string text = await Main.GetLoginFromUUIDAsync(uuid).ConfigureAwait(continueOnCapturedContext: false);
					if (text == null)
					{
						Log.Write($"OfflineBanToNickName skip: no login uuid={uuid}");
						result = false;
					}
					else
					{
						string login = text;
						await IdentityClient.EnsureHealthyCachedAsync();
						if (!IdentityClient.IsAvailable)
						{
							Log.Write($"OfflineBanToNickName skip: identity down uuid={uuid}");
							result = false;
						}
						else
						{
							IdentityAccountSnapshot snap = await IdentityClient.LookupAccountAsync(login).ConfigureAwait(continueOnCapturedContext: false);
							long identityId = snap?.AccountId ?? 0;
							if (identityId <= 0)
							{
								Log.Write($"OfflineBanToNickName skip: identity id uuid={uuid} login={login}");
								result = false;
							}
							else
							{
								var anon = await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(from a in db.Accounts
									select new { a.Hwid, a.Ip, a.Id, a.Socialclub, a.TraceId } into a
									where a.TraceId == identityId
									select a);
								if (anon != null)
								{
									long accountId = anon.Id;
									accountIdForBan = accountId;
									ip = anon.Ip;
									socialclub = anon.Socialclub ?? "";
									if (snap?.Login == null)
									{
									}
									hwid = anon.Hwid;
									AccountDevices accountDevices = await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(from d in db.AccountDevices
										where d.AccountId == accountId
										orderby d.LastSeen descending
										select d);
									if (accountDevices != null)
									{
										deviceUid = accountDevices.DeviceUid;
										fpHash = accountDevices.FpHash;
										fpEnvHash = accountDevices.FpEnvHash;
									}
									goto IL_08fd;
								}
								Log.Write($"OfflineBanToNickName skip: no account uuid={uuid} identity={identityId}");
								result = false;
							}
						}
					}
				}
				goto end_IL_00ef;
				IL_08fd:
				Banneds obj = new Banneds
				{
					Uuid = uuid,
					Name = nickname,
					AccountId = accountIdForBan,
					Time = ServerTime.NowMsk,
					Until = until,
					Ishard = Convert.ToSByte(ishard),
					Ip = (VpnCheck.IsPrivateIp(ip) ? null : ip),
					Socialclub = SocialClubField.ForBanned(socialclub),
					Hwid = hwid,
					DeviceUid = deviceUid,
					FpHash = fpHash,
					FpEnvHash = fpEnvHash,
					Reason = reason,
					Byadmin = admin
				};
				object obj2 = await db.InsertWithIdentityAsync(obj);
				if (ishard && !string.IsNullOrEmpty(ip) && !VpnCheck.IsPrivateIp(ip))
				{
					int? idBanned = ((obj2 != null) ? new int?(Convert.ToInt32(obj2)) : ((int?)null));
					await ApplyHardBanIpListAsync(db, ip, idBanned);
				}
				result = true;
				end_IL_00ef:;
			}
			return result;
		}
		catch (Exception ex)
		{
			Log.Write("OfflineBanToNickNameAsync Exception: " + ex.ToString());
			return false;
		}
	}

	public static void OfflineBanToLogin(string login, DateTime until, bool ishard, string reason, string admin)
	{
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 9;
			try
			{
				await using ServerBD db = ServerDb.OpenMain();
				await IdentityClient.EnsureHealthyCachedAsync();
				if (!IdentityClient.IsAvailable)
				{
					return;
				}
				long identityId = (await IdentityClient.LookupAccountAsync(login).ConfigureAwait(continueOnCapturedContext: false))?.AccountId ?? 0;
				if (identityId <= 0)
				{
					return;
				}
				long accountId = (await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(from a in db.Accounts
					select new { a.Id, a.TraceId } into a
					where a.TraceId == identityId
					select a))?.Id ?? 0;
				if (accountId <= 0)
				{
					return;
				}
				long[] banAccountIds = await ResolveBanAccountIdsAsync(db, login).ConfigureAwait(continueOnCapturedContext: false);
				if (await LinqToDBAsyncCompatibility.AnyAsync(db.Banned, (Banneds b) => b.AccountId != (long?)null && banAccountIds.Contains(b.AccountId.Value) && b.Until > ServerTime.NowMsk))
				{
					return;
				}
				string ip = "";
				string socialclub = "";
				string hwid = "";
				string deviceUid = null;
				string fpHash = null;
				string fpEnvHash = null;
				long? accountIdForBan = accountId;
				if (ishard)
				{
					accountIdForBan = accountId;
					var anon = await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(from a in db.Accounts
						select new { a.Hwid, a.Ip, a.Id, a.Socialclub } into a
						where a.Id == accountId
						select a);
					if (anon == null)
					{
						return;
					}
					ip = anon.Ip;
					socialclub = anon.Socialclub ?? "";
					hwid = anon.Hwid;
					AccountDevices accountDevices = await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(from d in db.AccountDevices
						where d.AccountId == accountId
						orderby d.LastSeen descending
						select d);
					if (accountDevices != null)
					{
						deviceUid = accountDevices.DeviceUid;
						fpHash = accountDevices.FpHash;
						fpEnvHash = accountDevices.FpEnvHash;
					}
				}
				Banneds obj = new Banneds
				{
					Uuid = -1,
					Name = "-",
					AccountId = accountIdForBan,
					Time = ServerTime.NowMsk,
					Until = until,
					Ishard = Convert.ToSByte(ishard),
					Ip = (VpnCheck.IsPrivateIp(ip) ? null : ip),
					Socialclub = SocialClubField.ForBanned(socialclub),
					Hwid = hwid,
					DeviceUid = deviceUid,
					FpHash = fpHash,
					FpEnvHash = fpEnvHash,
					Reason = reason,
					Byadmin = admin
				};
				object obj2 = await db.InsertWithIdentityAsync(obj);
				if (ishard && !string.IsNullOrEmpty(ip) && !VpnCheck.IsPrivateIp(ip))
				{
					int? idBanned = ((obj2 != null) ? new int?(Convert.ToInt32(obj2)) : ((int?)null));
					await ApplyHardBanIpListAsync(db, ip, idBanned);
				}
			}
			catch (Exception ex)
			{
				Log.Write("Online Exception: " + ex.ToString());
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "OfflineBanToLogin", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Ban.cs", 950) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("Ban SetDefaultTask admit rejected");
		}
	}

	public static async Task<bool> OfflineBanToLoginAsync(string login, DateTime until, bool ishard, string reason, string admin)
	{
		_ = 9;
		try
		{
			bool result;
			await using (ServerBD db = ServerDb.OpenMain())
			{
				await IdentityClient.EnsureHealthyCachedAsync();
				string ip;
				string socialclub;
				string hwid;
				string deviceUid;
				string fpHash;
				string fpEnvHash;
				long? accountIdForBan;
				if (!IdentityClient.IsAvailable)
				{
					result = false;
				}
				else
				{
					long identityId = (await IdentityClient.LookupAccountAsync(login).ConfigureAwait(continueOnCapturedContext: false))?.AccountId ?? 0;
					if (identityId <= 0)
					{
						result = false;
					}
					else
					{
						long accountId = (await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(from a in db.Accounts
							select new { a.Id, a.TraceId } into a
							where a.TraceId == identityId
							select a))?.Id ?? 0;
						if (accountId <= 0)
						{
							result = false;
						}
						else
						{
							long[] banAccountIds = await ResolveBanAccountIdsAsync(db, login).ConfigureAwait(continueOnCapturedContext: false);
							if (await LinqToDBAsyncCompatibility.AnyAsync(db.Banned, (Banneds b) => b.AccountId != (long?)null && banAccountIds.Contains(b.AccountId.Value) && b.Until > ServerTime.NowMsk))
							{
								result = false;
							}
							else
							{
								ip = "";
								socialclub = "";
								hwid = "";
								deviceUid = null;
								fpHash = null;
								fpEnvHash = null;
								accountIdForBan = accountId;
								if (!ishard)
								{
									goto IL_0932;
								}
								var anon = await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(from a in db.Accounts
									select new { a.Hwid, a.Ip, a.Id, a.Socialclub } into a
									where a.Id == accountId
									select a);
								if (anon != null)
								{
									ip = anon.Ip;
									socialclub = anon.Socialclub ?? "";
									hwid = anon.Hwid;
									AccountDevices accountDevices = await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(from d in db.AccountDevices
										where d.AccountId == accountId
										orderby d.LastSeen descending
										select d);
									if (accountDevices != null)
									{
										deviceUid = accountDevices.DeviceUid;
										fpHash = accountDevices.FpHash;
										fpEnvHash = accountDevices.FpEnvHash;
									}
									goto IL_0932;
								}
								result = false;
							}
						}
					}
				}
				goto end_IL_0068;
				IL_0932:
				Banneds obj = new Banneds
				{
					Uuid = -1,
					Name = "-",
					AccountId = accountIdForBan,
					Time = ServerTime.NowMsk,
					Until = until,
					Ishard = Convert.ToSByte(ishard),
					Ip = (VpnCheck.IsPrivateIp(ip) ? null : ip),
					Socialclub = SocialClubField.ForBanned(socialclub),
					Hwid = hwid,
					DeviceUid = deviceUid,
					FpHash = fpHash,
					FpEnvHash = fpEnvHash,
					Reason = reason,
					Byadmin = admin
				};
				object obj2 = await db.InsertWithIdentityAsync(obj);
				if (ishard && !string.IsNullOrEmpty(ip) && !VpnCheck.IsPrivateIp(ip))
				{
					int? idBanned = ((obj2 != null) ? new int?(Convert.ToInt32(obj2)) : ((int?)null));
					await ApplyHardBanIpListAsync(db, ip, idBanned);
				}
				result = true;
				end_IL_0068:;
			}
			return result;
		}
		catch (Exception ex)
		{
			Log.Write("OfflineBanToLoginAsync Exception: " + ex.ToString());
		}
		return false;
	}

	public static async Task<bool> PardonHard(string nickname)
	{
		try
		{
			bool result;
			await using (ServerBD db = ServerDb.OpenMain())
			{
				List<int> bannedIds = await LinqToDBAsyncCompatibility.ToListAsync(from b in db.Banned
					where b.Name.ToLower() == nickname.ToLower()
					select b.Id);
				if (bannedIds.Count == 0)
				{
					result = false;
				}
				else
				{
					await db.Banned.Where((Banneds b) => b.Name.ToLower() == nickname.ToLower()).Set((Banneds b) => b.Ishard, Convert.ToSByte(0)).UpdateAsync();
					await db.BannedIps.Where((BannedIps b) => b.IdBanned != (int?)null && bannedIds.Contains(b.IdBanned.Value)).DeleteAsync();
					result = true;
				}
			}
			return result;
		}
		catch (Exception ex)
		{
			Log.Write("PardonHard Exception: " + ex.ToString());
		}
		return false;
	}

	public static async Task<bool> Pardon(string nickname)
	{
		try
		{
			bool result;
			await using (ServerBD db = ServerDb.OpenMain())
			{
				List<int> bannedIds = await LinqToDBAsyncCompatibility.ToListAsync(from b in db.Banned
					where b.Name.ToLower() == nickname.ToLower()
					select b.Id);
				if (bannedIds.Count == 0)
				{
					result = false;
				}
				else
				{
					await db.Banned.Where((Banneds b) => b.Name.ToLower() == nickname.ToLower()).DeleteAsync();
					await db.BannedIps.Where((BannedIps b) => b.IdBanned != (int?)null && bannedIds.Contains(b.IdBanned.Value)).DeleteAsync();
					result = true;
				}
			}
			return result;
		}
		catch (Exception ex)
		{
			Log.Write("Pardon Exception: " + ex.ToString());
		}
		return false;
	}

	public static async Task<bool> PardonLogin(string login)
	{
		_ = 4;
		try
		{
			bool result;
			await using (ServerBD db = ServerDb.OpenMain())
			{
				long[] accountIds = await ResolveBanAccountIdsAsync(db, login).ConfigureAwait(continueOnCapturedContext: false);
				if (accountIds.Length == 0)
				{
					result = false;
				}
				else
				{
					List<int> bannedIds = await LinqToDBAsyncCompatibility.ToListAsync(from b in db.Banned
						where b.AccountId != (long?)null && accountIds.Contains(b.AccountId.Value)
						select b.Id);
					if (bannedIds.Count == 0)
					{
						result = false;
					}
					else
					{
						await db.Banned.Where((Banneds b) => b.AccountId != (long?)null && accountIds.Contains(b.AccountId.Value)).DeleteAsync();
						await db.BannedIps.Where((BannedIps b) => b.IdBanned != (int?)null && bannedIds.Contains(b.IdBanned.Value)).DeleteAsync();
						result = true;
					}
				}
			}
			return result;
		}
		catch (Exception ex)
		{
			Log.Write("PardonLogin Exception: " + ex.ToString());
		}
		return false;
	}

	public static async Task Delete()
	{
		_ = 2;
		try
		{
			await using ServerBD db = ServerDb.OpenMain();
			await db.Banned.Where((Banneds b) => ServerTime.NowMsk > b.Until).DeleteAsync();
			await db.BannedIps.Where((BannedIps b) => b.Until < ServerTime.NowMsk).DeleteAsync();
			Log.Write("Banned Deleted");
		}
		catch (Exception ex)
		{
			Log.Write("Delete Exception: " + ex.ToString());
		}
	}
}
