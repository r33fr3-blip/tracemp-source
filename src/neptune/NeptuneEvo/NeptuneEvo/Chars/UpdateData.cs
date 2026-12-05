using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;
using Database;
using GTANetworkAPI;
using LinqToDB;
using Localization;
using NeptuneEvo.Accounts;
using NeptuneEvo.Accounts.Models;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Database.Models;
using NeptuneEvo.Events;
using NeptuneEvo.Fractions;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Handles;
using NeptuneEvo.MoneySystem;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Utils;
using NeptuneEvo.Utils.Sync;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Chars;

internal class UpdateData : Script
{
	private static readonly nLog Log = new nLog("Chars.UpdateData");

	public const int MinCombatLevel = 0;

	public const int MinCombatEquipLevel = 3;

	private static readonly ConcurrentDictionary<string, SemaphoreSlim> TraceCoinsGates = new ConcurrentDictionary<string, SemaphoreSlim>(StringComparer.Ordinal);

	private static readonly AsyncKeyedGate CurrencySyncGates = new AsyncKeyedGate();

	private static bool IsBelowCombatLevelRestricted(ExtPlayer player, int minLevel)
	{
		CharacterData characterData = player?.GetCharacterData();
		if (characterData == null)
		{
			return false;
		}
		if (characterData.LVL >= minLevel)
		{
			return false;
		}
		if ((object)player == null)
		{
			return false;
		}
		int fractionId = player.GetFractionId();
		FractionsType value;
		return fractionId <= 0 || !Manager.FractionTypes.TryGetValue(fractionId, out value) || value != FractionsType.Gangs;
	}

	public static bool IsCombatRestricted(ExtPlayer player)
	{
		return IsBelowCombatLevelRestricted(player, 0);
	}

	public static bool IsCombatEquipRestricted(ExtPlayer player)
	{
		return IsBelowCombatLevelRestricted(player, 3);
	}

	public static bool IsCombatEquipBlocked(ExtPlayer player, ItemId item)
	{
		if (item == ItemId.Wrench)
		{
			return false;
		}
		if (Airsoft.IsAirsoftCombatActive(player))
		{
			return false;
		}
		return IsCombatEquipRestricted(player);
	}

	public static bool IsCombatWeaponHashBlocked(ExtPlayer player, int weaponHash)
	{
		if (weaponHash == 419712736)
		{
			return false;
		}
		return IsCombatEquipRestricted(player);
	}

	public static void ClearTraceCoinsGate(string login)
	{
		if (!string.IsNullOrEmpty(login))
		{
			TraceCoinsGates.TryRemove(login, out SemaphoreSlim _);
		}
	}

	public static async Task<(bool ok, int balanceAfter)> TraceCoinsTryApplyAsync(ExtPlayer player, int value, string msg, bool immediateSave = false, AccountData? expectedAccount = null, SessionData? expectedSession = null, CharacterData? expectedCharacter = null, int? expectedGeneration = null)
	{
		object obj = expectedAccount;
		if (obj == null)
		{
			obj = (((object)player != null) ? player.GetAccountData() : null);
		}
		AccountData accountData = (AccountData)obj;
		string text = accountData?.Login;
		if ((object)player == null || accountData == null || player.AccountData != accountData || string.IsNullOrEmpty(text) || accountData.AccountId <= 0 || accountData.AccountId > int.MaxValue)
		{
			return (ok: false, balanceAfter: 0);
		}
		SessionData sessionData = expectedSession ?? player.SessionData;
		CharacterData characterData = expectedCharacter ?? player.CharacterData;
		(AccountData Account, long AccountId, string Login, SessionData Session, int Generation, CharacterData Character, int Uuid) source = (Account: accountData, AccountId: accountData.AccountId, Login: text, Session: sessionData, Generation: expectedGeneration ?? sessionData?.SessionGeneration ?? 0, Character: characterData, Uuid: characterData?.UUID ?? 0);
		using CancellationTokenSource budget = SqlExecutionScope.CreateBudget();
		using (SqlExecutionScope.Enter(budget.Token))
		{
			SemaphoreSlim gate = TraceCoinsGates.GetOrAdd(source.Login, (string _) => new SemaphoreSlim(1, 1));
			await gate.WaitAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
			try
			{
				return await TraceCoinsTryApplyCoreAsync(player, value, msg, source).ConfigureAwait(continueOnCapturedContext: false);
			}
			finally
			{
				gate.Release();
			}
		}
	}

	private static async Task<(bool ok, int balanceAfter)> TraceCoinsTryApplyCoreAsync(ExtPlayer player, int value, string msg, (AccountData Account, long AccountId, string Login, SessionData? Session, int Generation, CharacterData? Character, int Uuid) source)
	{
		ExtPlayer livePlayer = player;
		bool applied = false;
		int knownBalance = 0;
		try
		{
			AccountData accountData = source.Account;
			if (livePlayer.AccountData != accountData || accountData.AccountId != source.AccountId || !string.Equals(accountData.Login, source.Login, StringComparison.Ordinal) || livePlayer.SessionData != source.Session || (source.Session?.SessionGeneration ?? 0) != source.Generation || livePlayer.CharacterData != source.Character || (source.Character?.UUID ?? 0) != source.Uuid)
			{
				return (ok: false, balanceAfter: 0);
			}
			string login;
			int accountId;
			long? logAccountId;
			string hwid;
			string ip;
			string socialClub;
			int balanceBefore;
			using (PlayerSyncLocks.AcquireAccountLock(source.Login))
			{
				login = source.Login;
				accountId = (int)source.AccountId;
				logAccountId = source.AccountId;
				hwid = accountData.HWID ?? "";
				ip = accountData.IP ?? "";
				socialClub = accountData.SocialClub ?? "";
				balanceBefore = accountData.TraceCoins;
				knownBalance = balanceBefore;
			}
			if (accountId <= 0)
			{
				return (ok: false, balanceAfter: 0);
			}
			string payloadJson = JsonConvert.SerializeObject(new
			{
				msg = msg,
				delta = value,
				accountId = accountId,
				kind = "trace_coins"
			});
			bool ok = await EconomyTraceCoins.TryApplyByAccountIdAsync(EconomyOperationKeys.ForAttempt("account", "trace_coins", accountId, EconomyOps.HashPayload(payloadJson), Guid.NewGuid().ToString("N")), "account", "trace_coins", accountId, value, null, payloadJson).ConfigureAwait(continueOnCapturedContext: false);
			applied = ok;
			(bool, int?) tuple = await SyncTraceCoinsFromDbAsync(livePlayer, source).ConfigureAwait(continueOnCapturedContext: false);
			int balanceAfter;
			using (PlayerSyncLocks.AcquireAccountLock(login))
			{
				balanceAfter = tuple.Item2 ?? accountData.TraceCoins;
			}
			knownBalance = balanceAfter;
			if (!ok)
			{
				bool flag = value < 0 && balanceAfter < -value;
				Log.Write($"TraceCoins: engine fail login={login} accountId={accountId} delta={value} synced={balanceAfter} ({msg})", (!flag) ? nLog.Type.Warn : nLog.Type.Info);
				return (ok: false, balanceAfter: balanceAfter);
			}
			if (msg != string.Empty)
			{
				NeptuneEvo.Core.GameLog.AccountLog(logAccountId, hwid, ip, socialClub, $"{msg} ({value} TraceCoins)");
			}
			Trigger.SetMainTask(() =>
			{
				if (livePlayer.AccountData == accountData && accountData.AccountId == source.AccountId && livePlayer.SessionData == source.Session && (source.Session?.SessionGeneration ?? 0) == source.Generation && livePlayer.CharacterData == source.Character && (source.Character?.UUID ?? 0) == source.Uuid)
				{
					TCoinsLogger.LogTransaction(livePlayer, "TraceCoins", value, balanceBefore, balanceAfter, msg);
				}
			}, "TraceCoinsTryApplyCoreAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\UpdateData.cs", 179);
			return (ok: true, balanceAfter: balanceAfter);
		}
		catch (Exception ex)
		{
			Exception ex2 = ex;
			Exception e = ex2;
			Log.Write("TraceCoinsTryApply Exception: " + e.ToString(), nLog.Type.Error);
			try
			{
				Trigger.SetMainTask(() =>
				{
					if (player.AccountData == source.Account && source.Account.AccountId == source.AccountId && player.SessionData == source.Session && (source.Session?.SessionGeneration ?? 0) == source.Generation && player.CharacterData == source.Character && (source.Character?.UUID ?? 0) == source.Uuid)
					{
						TCoinsLogger.LogError(player, "TraceCoins", e);
					}
				}, "TraceCoinsTryApplyCoreAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\UpdateData.cs", 196);
			}
			catch (Exception ex3)
			{
				Log.Write("TraceCoins error logging admission failed: " + ex3.GetType().Name, nLog.Type.Warn);
			}
			return (ok: applied, balanceAfter: knownBalance);
		}
	}

	public static bool SyncTraceCoinsFromDb(ExtPlayer player)
	{
		if (Trigger.IsOnMainThread)
		{
			return Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				await SyncTraceCoinsFromDbAsync(player).ConfigureAwait(continueOnCapturedContext: false);
			}, player.Value, default, 15000, TaskQueueWorkPolicy.ExecuteAll, "SyncTraceCoinsFromDb", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\UpdateData.cs", 217) == TaskQueueAdmitResult.Accepted;
		}
		return SyncTraceCoinsFromDbAsync(player).GetAwaiter().GetResult();
	}

	public static bool SyncRubleCoinsFromDb(ExtPlayer player)
	{
		if (Trigger.IsOnMainThread)
		{
			return Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				await SyncRubleCoinsFromDbAsync(player).ConfigureAwait(continueOnCapturedContext: false);
			}, player.Value, default, 15000, TaskQueueWorkPolicy.ExecuteAll, "SyncRubleCoinsFromDb", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\UpdateData.cs", 230) == TaskQueueAdmitResult.Accepted;
		}
		return SyncRubleCoinsFromDbAsync(player).GetAwaiter().GetResult();
	}

	public static void TraceCoins(ExtPlayer player, int value, string msg, bool immediateSave = false)
	{
		TraceCoinsTryApplyAsync(player, value, msg, immediateSave);
	}

	public static void RubleCoins(ExtPlayer player, int value, string msg)
	{
		RubleCoinsTryApplyAsync(player, value, msg);
	}

	public static async Task<bool> RubleCoinsTryApplyAsync(ExtPlayer player, int value, string msg)
	{
		try
		{
			AccountData accountData = (((object)player != null) ? player.GetAccountData() : null);
			if ((object)player == null || accountData == null)
			{
				return false;
			}
			if (string.IsNullOrEmpty(accountData.Login) || accountData.AccountId <= 0)
			{
				Log.Write($"RubleCoins: missing login/accountId for player {player.Value}", nLog.Type.Error);
				return false;
			}
			string arg;
			int num;
			long? logAccountId;
			string hwid;
			string ip;
			string socialClub;
			int balanceBefore;
			using (PlayerSyncLocks.AcquireAccountLock(accountData.Login ?? ""))
			{
				arg = accountData.Login ?? "";
				num = (int)((accountData.AccountId > 0) ? accountData.AccountId : 0);
				logAccountId = ((accountData.AccountId > 0) ? new long?(accountData.AccountId) : ((long?)null));
				hwid = accountData.HWID ?? "";
				ip = accountData.IP ?? "";
				socialClub = accountData.SocialClub ?? "";
				balanceBefore = accountData.RubleCoins;
				if (value < 0 && accountData.RubleCoins + value < 0)
				{
					return false;
				}
			}
			if (num <= 0)
			{
				return false;
			}
			if (!(await AccountCurrencyEngine.TryApplyAsync($"rc:online:{arg}:{Guid.NewGuid():N}", payloadJson: JsonConvert.SerializeObject(new
			{
				msg = msg,
				delta = value,
				accountId = num,
				kind = "ruble_coins"
			}), domain: "account", operationType: "ruble_coins", accountId: num, currency: AccountCurrency.RubleCoins, delta: value).ConfigureAwait(continueOnCapturedContext: false)))
			{
				return false;
			}
			await SyncRubleCoinsFromDbAsync(player).ConfigureAwait(continueOnCapturedContext: false);
			int balanceAfter = accountData.RubleCoins;
			if (msg != string.Empty)
			{
				NeptuneEvo.Core.GameLog.AccountLog(logAccountId, hwid, ip, socialClub, $"{msg} ({value} RubleCoins)");
			}
			int playerId = player.Value;
			int gen = player.SessionData?.SessionGeneration ?? 0;
			bool requireGen = player.SessionData != null;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				if (!Trigger.TryResolvePlayer(playerId, gen, requireGen, out ExtPlayer player2))
				{
					return;
				}
				try
				{
					await CurrencyProtectionLogger.LogTransactionAsync(player2, "RubleCoins", "RUBLES", value, balanceBefore, balanceAfter, msg ?? string.Empty);
				}
				catch
				{
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "RubleCoinsTryApplyAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\UpdateData.cs", 309) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
			return true;
		}
		catch (Exception arg2)
		{
			Log.Write($"RubleCoins Exception: {arg2}");
			return false;
		}
	}

	public static byte CanIChange(ExtPlayer player, long value, bool errortext = false)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return 0;
			}
			if (Admin.IsServerStoping)
			{
				if (errortext)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.ServRestarting), 3000);
				}
				return 2;
			}
			if (0 > value)
			{
				return 3;
			}
			if (characterData.Money < value)
			{
				if (errortext)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoneyForIt, Wallet.Format(value - characterData.Money)), 5000);
				}
				return 3;
			}
			return byte.MaxValue;
		}
		catch (Exception ex)
		{
			Log.Write("Money Exception: " + ex.ToString());
			return 0;
		}
	}

	public static void Work(ExtPlayer player, int value)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null && characterData.WorkID != value)
			{
				characterData.WorkID = value;
				if (sessionData.WorkData != null)
				{
					sessionData.WorkData.PointsCount = 0L;
				}
				ClientEvents.client_charStore_WorkID(player, value);
			}
		}
		catch (Exception ex)
		{
			Log.Write("WorkId Exception: " + ex.ToString());
		}
	}

	public static void Level(ExtPlayer player, int value)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				characterData.LVL += value;
				Airsoft.RefreshCombatLevelProtection(player);
			}
		}
		catch (Exception ex)
		{
			Log.Write("Level Exception: " + ex.ToString());
		}
	}

	public static void Exp(ExtPlayer player, int value, int salary = 0)
	{
		try
		{
			if (player.GetAccountData() == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			characterData.EXP += value;
			if (characterData.EXP >= 3 + characterData.LVL * 3)
			{
				if (characterData.LVL == 5)
				{
					Trigger.SetSharedData(player, "NewUser", false);
				}
				characterData.EXP -= 3 + characterData.LVL * 3;
				Level(player, 1);
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NewLvl, characterData.LVL), 15000);
			}
			ClientEvents.payday(player, characterData.EXP, characterData.LVL, salary);
		}
		catch (Exception ex)
		{
			Log.Write("Exp Exception: " + ex.ToString());
		}
	}

	public static uint GetPlayerDimension(ExtPlayer player)
	{
		try
		{
			if (player == null)
			{
				return 0u;
			}
			if (Thread.CurrentThread.Name != "Main")
			{
				SessionData sessionData = player.GetSessionData();
				if (sessionData != null)
				{
					return sessionData.Dimension;
				}
			}
			return player.Dimension;
		}
		catch (Exception ex)
		{
			Main.Log.Write("GetPlayerDimension Exception: " + ex.ToString());
		}
		return 0u;
	}

	public static uint GetVehicleDimension(ExtVehicle vehicle)
	{
		try
		{
			if (Thread.CurrentThread.Name != "Main")
			{
				return 0u;
			}
			if (vehicle == null)
			{
				return 0u;
			}
			return vehicle.Dimension;
		}
		catch (Exception ex)
		{
			Main.Log.Write("GetVehicleDimension Exception: " + ex.ToString());
		}
		return 0u;
	}

	public static async Task<bool> SyncTraceCoinsFromDbAsync(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		AccountData accountData = player.GetAccountData();
		CharacterData characterData = player.CharacterData;
		return (await SyncTraceCoinsFromDbAsync(player, (Account: accountData, AccountId: accountData?.AccountId ?? 0, Login: accountData?.Login, Session: sessionData, Generation: sessionData?.SessionGeneration ?? 0, Character: characterData, Uuid: characterData?.UUID ?? 0)).ConfigureAwait(continueOnCapturedContext: false)).Item1;
	}

	private static async Task<(bool Published, int? Balance)> SyncTraceCoinsFromDbAsync(ExtPlayer player, (AccountData? Account, long AccountId, string? Login, SessionData? Session, int Generation, CharacterData? Character, int Uuid) source)
	{
		int? balance = null;
		try
		{
			using CancellationTokenSource budget = SqlExecutionScope.CreateBudget();
			using (SqlExecutionScope.Enter(budget.Token))
			{
				var (account, _, _, session, _, character, _) = source;
				if (account == null || string.IsNullOrEmpty(source.Login))
				{
					return (Published: false, Balance: null);
				}
				string login = source.Login;
				long accountId = source.AccountId;
				int uuid = source.Uuid;
				int generation = source.Generation;
				int playerId = session?.Value ?? (-1);
				using IDisposable gate = await CurrencySyncGates.TryAcquireAsync(login + ":tc", 5000, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
				if (gate == null)
				{
					return (Published: false, Balance: null);
				}
				await using (ServerBD db = ServerDb.OpenMain())
				{
					balance = await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(db.Accounts.Where((global::Database.Accounts row) => row.Id == accountId).Select((Expression<Func<global::Database.Accounts, int?>>)((global::Database.Accounts row) => row.TraceCoins)), budget.Token).ConfigureAwait(continueOnCapturedContext: false);
				}
				if (!balance.HasValue || session == null)
				{
					return (Published: false, Balance: balance);
				}
				bool flag = await Trigger.RunOnMainThreadAsync(() =>
				{
					if (!Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player2) || (object)player2 != player || player2.GetAccountData() != account || account.AccountId != accountId || !string.Equals(account.Login, login, StringComparison.Ordinal) || player2.GetSessionData() != session || session.SessionGeneration != generation || player2.CharacterData != character || (character?.UUID ?? 0) != uuid)
					{
						return false;
					}
					using (PlayerSyncLocks.AcquireAccountLock(login))
					{
						account.TraceCoins = balance.Value;
					}
					ClientEvents.client_accountStore_TraceCoins(player2, balance.Value);
					return true;
				}, budget.Token, "SyncTraceCoinsFromDbAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\UpdateData.CurrencySync.cs", 47).ConfigureAwait(continueOnCapturedContext: false);
				if (flag)
				{
					flag = await CurrencyHudReceipts.PublishAsync(player, rubles: false, budget.Token, generation, account, session).ConfigureAwait(continueOnCapturedContext: false);
				}
				return (Published: flag, Balance: balance);
			}
		}
		catch (Exception ex)
		{
			Log.Write("SyncTraceCoinsFromDb failed: " + ex.GetType().Name, nLog.Type.Warn);
			return (Published: false, Balance: balance);
		}
	}

	public static async Task<bool> SyncRubleCoinsFromDbAsync(ExtPlayer player)
	{
		try
		{
			using CancellationTokenSource budget = SqlExecutionScope.CreateBudget();
			using (SqlExecutionScope.Enter(budget.Token))
			{
				(AccountData Account, SessionData Session, int Id, int Generation, string Login) identity = await Trigger.RunOnMainThreadAsync(() => (Account: player.GetAccountData(), Session: player.GetSessionData(), Id: player.Value, Generation: player.GetSessionData()?.SessionGeneration ?? 0, Login: player.GetAccountData()?.Login), budget.Token, "SyncRubleCoinsFromDbAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\UpdateData.CurrencySync.cs", 73).ConfigureAwait(continueOnCapturedContext: false);
				AccountData account = identity.Account;
				if (account == null || identity.Session == null || string.IsNullOrEmpty(account.Login))
				{
					return false;
				}
				int generation = identity.Generation;
				using IDisposable gate = await CurrencySyncGates.TryAcquireAsync(identity.Login + ":rc", 5000, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
				if (gate == null)
				{
					return false;
				}
				int? balance = await Money.TryGetRubleCoinsByLoginAsync(identity.Login).ConfigureAwait(continueOnCapturedContext: false);
				if (!balance.HasValue)
				{
					return false;
				}
				bool flag = await Trigger.RunOnMainThreadAsync(() =>
				{
					if (!Trigger.TryResolvePlayer(identity.Id, generation, requireGeneration: true, out ExtPlayer player2) || player2.GetAccountData() != account || player2.GetSessionData() != identity.Session)
					{
						return false;
					}
					using (PlayerSyncLocks.AcquireAccountLock(identity.Login))
					{
						account.RubleCoins = balance.Value;
					}
					ClientEvents.client_accountStore_RubleCoins(player2, balance.Value);
					return true;
				}, budget.Token, "SyncRubleCoinsFromDbAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\UpdateData.CurrencySync.cs", 83).ConfigureAwait(continueOnCapturedContext: false);
				if (flag)
				{
					flag = await CurrencyHudReceipts.PublishAsync(player, rubles: true, budget.Token, generation).ConfigureAwait(continueOnCapturedContext: false);
				}
				return flag;
			}
		}
		catch (Exception ex)
		{
			Log.Write("SyncRubleCoinsFromDb failed: " + ex.GetType().Name, nLog.Type.Warn);
			return false;
		}
	}
}
