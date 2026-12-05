using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Database;
using LinqToDB;
using LinqToDB.Data;
using Localization;
using NeptuneEvo.Accounts;
using NeptuneEvo.Accounts.Autorization;
using NeptuneEvo.Accounts.Models;
using NeptuneEvo.Character;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using NeptuneEvo.Identity;
using NeptuneEvo.Players.Connect;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Players.Session.Models;
using NeptuneEvo.Utils;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Players.Session;

public class Repository
{
	private static readonly nLog Log = new nLog("Players.Session");

	private static int SessionDays = 30;

	public static string SessionHash(SessionData sessionData)
	{
		if (sessionData == null)
		{
			return string.Empty;
		}
		string text = sessionData.RealSocialClub ?? "";
		string text2 = ((!string.IsNullOrEmpty(sessionData.DeviceUid)) ? sessionData.DeviceUid : (sessionData.RealHWID ?? ""));
		if (string.IsNullOrEmpty(text) || string.IsNullOrEmpty(text2) || string.Equals(text2, "NONE", StringComparison.OrdinalIgnoreCase))
		{
			return string.Empty;
		}
		return NeptuneEvo.Accounts.Repository.GetSha512(text + "_" + text2);
	}

	private static List<string> CandidateHashes(SessionData sessionData)
	{
		List<string> result = new List<string>();
		if (sessionData == null)
		{
			return result;
		}
		string sc = sessionData.RealSocialClub ?? "";
		if (string.IsNullOrEmpty(sc))
		{
			return result;
		}
		string devicePart = sessionData.DeviceUid ?? "";
		string text = sessionData.RealHWID ?? "";
		if (string.Equals(text, "NONE", StringComparison.OrdinalIgnoreCase))
		{
			text = "";
		}
		string ip = sessionData.Address ?? "";
		Add(devicePart, withIp: false);
		Add(text, withIp: false);
		if (!string.IsNullOrEmpty(ip))
		{
			Add(devicePart, withIp: true);
			Add(text, withIp: true);
		}
		return result;
		void Add(string text2, bool withIp)
		{
			if (!string.IsNullOrEmpty(text2))
			{
				string text3 = (withIp ? NeptuneEvo.Accounts.Repository.GetSha512(sc + "_" + ip + "_" + text2) : NeptuneEvo.Accounts.Repository.GetSha512(sc + "_" + text2));
				if (!string.IsNullOrEmpty(text3) && !result.Contains(text3))
				{
					result.Add(text3);
				}
			}
		}
	}

	private static async Task UpsertSessionAsync(ServerBD db, string hash, long accountId)
	{
		if (string.IsNullOrEmpty(hash) || accountId <= 0)
		{
			return;
		}
		using CancellationTokenSource budget = SqlExecutionScope.CreateBudget();
		DateTime data = DateTime.Now.AddDays(SessionDays);
		await db.ExecuteAsync("\r\nINSERT INTO sessions (`hash`, `account_id`, `data`, `oneTime`)\r\nVALUES (@hash, @accountId, @data, 0)\r\nON DUPLICATE KEY UPDATE\r\n  `account_id` = VALUES(`account_id`),\r\n  `data` = VALUES(`data`),\r\n  `oneTime` = 0", new { hash, accountId, data }, budget.Token);
	}

	public static async Task DeleteByAccountAsync(ServerBD db, long accountId)
	{
		if (accountId > 0)
		{
			await db.Sessions.Where((Sessions s) => s.AccountId == accountId).DeleteAsync();
		}
	}

	public static async Task<SessionEnum> GetSession(ServerBD db, ExtPlayer player, CancellationToken cancellationToken = default(CancellationToken))
	{
		_ = 7;
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return SessionEnum.Error;
			}
			if (Main.ServerNumber > 0 && !SocialClubBind.IsLiveIdValid(sessionData.RealSocialClub))
			{
				return SessionEnum.Error;
			}
			List<string> hashes = CandidateHashes(sessionData);
			if (hashes.Count == 0)
			{
				return SessionEnum.Error;
			}
			DateTime now = DateTime.Now;
			Sessions session = await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(from s in db.Sessions
				where hashes.Contains(s.Hash) && s.Data >= now
				orderby s.Data descending
				select s, cancellationToken);
			ConnectFlow.EnsureCurrentActive();
			if (session != null)
			{
				global::Database.Accounts account = await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(db.Accounts.Where((global::Database.Accounts a) => a.Id == session.AccountId), cancellationToken);
				ConnectFlow.EnsureCurrentActive();
				if (account != null)
				{
					long num = LocalAccountLink.TraceIdOrZero(account);
					if (num <= 0)
					{
						return SessionEnum.Error;
					}
					sessionData.ConnectFlow?.Stage("session_identity");
					IdentityAccountSnapshot identity = await IdentityClient.GetAccountAsync(num);
					ConnectFlow.EnsureCurrentActive();
					if (identity == null || identity.Draft)
					{
						return SessionEnum.Error;
					}
					bool item = (await SocialClubGate.RequireMatchForLoginAsync(db, account.Id, account.Socialclub, sessionData.RealSocialClub, sessionData.SocialClubName, account.SocialclubName)).Item1;
					ConnectFlow.EnsureCurrentActive();
					if (!item)
					{
						return SessionEnum.Error;
					}
					string banSc = account.Socialclub ?? "";
					Banneds banneds = await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(from v in db.Banned
						where (v.AccountId ?? 0) == account.Id || (!string.IsNullOrEmpty(banSc) && v.Socialclub == banSc)
						where v.Until > ServerTime.NowMsk
						where v.Ishard > 0
						select v, cancellationToken);
					ConnectFlow.EnsureCurrentActive();
					if (banneds != null)
					{
						if (Ban.MatchesConnectIdentity(banneds, sessionData.RealHWID, sessionData.RealSocialClub, account.Id))
						{
							player.setHardBan(banneds);
							return SessionEnum.Ban;
						}
						Log.Write($"Skip session hardban near-miss account={account.Id} banId={banneds.Id}", nLog.Type.Warn);
					}
					ConnectFlow.EnsureCurrentActive();
					string email = identity.Email ?? "";
					sessionData.Name = identity.Login;
					sessionData.AuntificationData = new AuntificationData
					{
						Login = identity.Login,
						IdentityId = identity.AccountId,
						Email = email,
						IsCreateAccount = true
					};
					sessionData.IsSession = true;
					string canonical = SessionHash(sessionData);
					if (!string.IsNullOrEmpty(canonical))
					{
						await UpsertSessionAsync(db, canonical, session.AccountId);
						if (!string.Equals(session.Hash, canonical, StringComparison.Ordinal))
						{
							await db.Sessions.Where((Sessions s) => s.Hash == session.Hash).DeleteAsync();
						}
					}
					ConnectFlow.EnsureCurrentActive();
					await SaveSession(db, player);
					ConnectFlow.EnsureCurrentActive();
					ClientEvents.client_character_accountIsSession(player, true);
					return SessionEnum.Success;
				}
				return SessionEnum.NoAccount;
			}
		}
		catch (OperationCanceledException)
		{
			throw;
		}
		catch (Exception ex2)
		{
			Log.Write("GetSession Exception: " + ex2.ToString());
		}
		return SessionEnum.Error;
	}

	public static async Task EnsurePersistentSessionAsync(ServerBD db, ExtPlayer player, long accountId, bool syncClient = true)
	{
		if (accountId <= 0)
		{
			return;
		}
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			return;
		}
		string text = SessionHash(sessionData);
		if (string.IsNullOrEmpty(text))
		{
			return;
		}
		await UpsertSessionAsync(db, text, accountId);
		sessionData.IsSession = true;
		if (syncClient)
		{
			Trigger.SetMainTask(() =>
			{
				ClientEvents.client_character_accountIsSession(player, true);
			}, "EnsurePersistentSessionAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Session\\Repository.cs", 247);
		}
	}

	public static async Task SaveSession(ServerBD db, ExtPlayer player)
	{
		try
		{
			SessionSaveSnapshot sessionSaveSnapshot = CaptureSaveSnapshot(player, player.GetAccountData()?.AccountId ?? 0);
			if (sessionSaveSnapshot != null)
			{
				await SaveSession(db, sessionSaveSnapshot);
			}
		}
		catch (Exception ex)
		{
			Log.Write("DeleteSessions Exception: " + ex.ToString());
		}
	}

	public static SessionSaveSnapshot? CaptureSaveSnapshot(ExtPlayer player, long accountId)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			return null;
		}
		string text = SessionHash(sessionData);
		if (string.IsNullOrEmpty(text))
		{
			return null;
		}
		return new SessionSaveSnapshot
		{
			CanonicalHash = text,
			CandidateHashesJson = JsonConvert.SerializeObject(CandidateHashes(sessionData)),
			AccountId = accountId,
			IsSpawned = (player.GetCharacterData()?.IsSpawned ?? false)
		};
	}

	public static async Task SaveSession(ServerBD db, SessionSaveSnapshot snapshot)
	{
		_ = 3;
		try
		{
			if (snapshot == null || string.IsNullOrEmpty(snapshot.CanonicalHash))
			{
				return;
			}
			List<string> hashes = JsonConvert.DeserializeObject<List<string>>(snapshot.CandidateHashesJson) ?? new List<string>();
			bool flag = hashes.Count > 0;
			if (flag)
			{
				flag = await LinqToDBAsyncCompatibility.AnyAsync(db.Sessions, (Sessions s) => hashes.Contains(s.Hash));
			}
			if (flag)
			{
				long num = snapshot.AccountId;
				if (num <= 0)
				{
					num = (await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(db.Sessions.Where((Sessions s) => hashes.Contains(s.Hash))))?.AccountId ?? 0;
				}
				if (num > 0)
				{
					await UpsertSessionAsync(db, snapshot.CanonicalHash, num);
				}
			}
			else if (snapshot.AccountId > 0 && snapshot.IsSpawned)
			{
				await UpsertSessionAsync(db, snapshot.CanonicalHash, snapshot.AccountId);
			}
		}
		catch (Exception ex)
		{
			Log.Write("DeleteSessions Exception: " + ex.ToString());
			throw;
		}
	}

	public static void UpdateSession(ExtPlayer player)
	{
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 3;
			try
			{
				SessionData sessionData = player.GetSessionData();
				if (sessionData != null)
				{
					AccountData accountData = player.GetAccountData();
					if (accountData != null)
					{
						await using ServerBD db = ServerDb.OpenMain();
						List<string> hashes = CandidateHashes(sessionData);
						string canonical = SessionHash(sessionData);
						bool flag = hashes.Count > 0;
						if (flag)
						{
							flag = await LinqToDBAsyncCompatibility.AnyAsync(db.Sessions, (Sessions s) => hashes.Contains(s.Hash));
						}
						if (!flag)
						{
							if (string.IsNullOrEmpty(canonical))
							{
								return;
							}
							await UpsertSessionAsync(db, canonical, accountData.AccountId);
							sessionData.IsSession = true;
							Trigger.SetMainTask(() =>
							{
								ClientEvents.client_character_accountIsSession(player, true);
								Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SessionSaved), 3000);
							}, "UpdateSession", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Session\\Repository.cs", 341);
						}
						else
						{
							await db.Sessions.Where((Sessions s) => hashes.Contains(s.Hash)).DeleteAsync();
							sessionData.IsSession = false;
							Trigger.SetMainTask(() =>
							{
								ClientEvents.client_character_accountIsSession(player, false);
								Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SessionBroken), 3000);
							}, "UpdateSession", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Session\\Repository.cs", 355);
						}
					}
				}
			}
			catch (Exception ex)
			{
				Log.Write("DeleteSessions Exception: " + ex.ToString());
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "UpdateSession", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Session\\Repository.cs", 316) != TaskQueueAdmitResult.Accepted)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
		}
	}

	public static async Task DeleteHashAsync(ServerBD db, SessionData sessionData)
	{
		if (sessionData == null)
		{
			return;
		}
		List<string> hashes = CandidateHashes(sessionData);
		if (hashes.Count != 0)
		{
			await db.Sessions.Where((Sessions s) => hashes.Contains(s.Hash)).DeleteAsync();
		}
	}

	public static async Task DeleteSessions(ServerBD db)
	{
		try
		{
			await db.Sessions.Where((Sessions s) => s.Data < DateTime.Now).DeleteAsync();
		}
		catch (Exception ex)
		{
			Log.Write("DeleteSessions Exception: " + ex.ToString());
		}
	}
}
