using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.Linq;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;
using Database;
using LinqToDB;
using MySqlConnector;
using NeptuneEvo.Accounts;
using NeptuneEvo.Core;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Database.Models;

public class Money
{
	private static readonly nLog Log = new nLog("Database.Money");

	private const int MoneyFlushGateTimeoutMs = 3000;

	private static readonly object BatchLock = new object();

	private static readonly ConcurrentDictionary<long, SemaphoreSlim> TraceCoinsAccountLocks = new ConcurrentDictionary<long, SemaphoreSlim>();

	private static Dictionary<int, object[]> MoneyUpdateList = new Dictionary<int, object[]>();

	public static void Start()
	{
		WorkerLifecycle.Start("Money", WorkerAsync);
	}

	public static void ClearTraceCoinsAccountLock(long accountId)
	{
		if (accountId > 0)
		{
			TraceCoinsAccountLocks.TryRemove(accountId, out SemaphoreSlim _);
		}
	}

	public static async Task<(TraceCoinsAdjustResult result, int newBalance)> TryAdjustTraceCoinsByLoginAsync(string login, int delta, string operationNote = "")
	{
		if (string.IsNullOrEmpty(login))
		{
			return (result: TraceCoinsAdjustResult.PermanentFail, newBalance: 0);
		}
		long num = await ResolveAccountIdAsync(login);
		if (num <= 0)
		{
			return (result: TraceCoinsAdjustResult.PermanentFail, newBalance: 0);
		}
		return await TryAdjustTraceCoinsByAccountIdAsync(num, delta, operationNote);
	}

	public static async Task<int?> TryGetTraceCoinsByLoginAsync(string login)
	{
		if (string.IsNullOrEmpty(login))
		{
			return null;
		}
		try
		{
			long num = await ResolveAccountIdAsync(login);
			if (num <= 0)
			{
				return null;
			}
			return await TryGetTraceCoinsByAccountIdAsync(num);
		}
		catch (Exception arg)
		{
			Log.Write($"TryGetTraceCoinsByLoginAsync Exception login={login}: {arg}", nLog.Type.Error);
			return null;
		}
	}

	public static async Task<int?> TryGetRubleCoinsByLoginAsync(string login)
	{
		if (string.IsNullOrEmpty(login))
		{
			return null;
		}
		try
		{
			long num = await ResolveAccountIdAsync(login);
			if (num <= 0)
			{
				return null;
			}
			return await TryGetRubleCoinsByAccountIdAsync(num);
		}
		catch (Exception arg)
		{
			Log.Write($"TryGetRubleCoinsByLoginAsync Exception login={login}: {arg}", nLog.Type.Error);
			return null;
		}
	}

	private static async Task<long> ResolveAccountIdAsync(string login)
	{
		try
		{
			return await AccountIds.ResolveByLoginAsync(login).ConfigureAwait(continueOnCapturedContext: false);
		}
		catch
		{
			return 0L;
		}
	}

	private static async Task<int?> TryGetTraceCoinsByAccountIdAsync(long accountId)
	{
		if (accountId <= 0)
		{
			return null;
		}
		try
		{
			int? result;
			await using (ServerBD db = ServerDb.OpenMain())
			{
				result = await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(db.Accounts.Where((global::Database.Accounts a) => a.Id == accountId).Select((Expression<Func<global::Database.Accounts, int?>>)((global::Database.Accounts a) => a.TraceCoins)), SqlExecutionScope.CurrentToken);
			}
			return result;
		}
		catch
		{
			return null;
		}
	}

	private static async Task<(TraceCoinsAdjustResult result, int newBalance)> TryAdjustTraceCoinsByAccountIdAsync(long accountId, int delta, string operationNote = "")
	{
		if (accountId <= 0 || accountId > int.MaxValue)
		{
			return (result: TraceCoinsAdjustResult.PermanentFail, newBalance: 0);
		}
		if (delta == 0)
		{
			int? num = await TryGetTraceCoinsByAccountIdAsync(accountId);
			return num.HasValue ? (result: TraceCoinsAdjustResult.Ok, newBalance: num.Value) : (result: TraceCoinsAdjustResult.PermanentFail, newBalance: 0);
		}
		try
		{
			string operationKey = $"tc:adj:{accountId}:{Guid.NewGuid():N}";
			string payloadJson = JsonConvert.SerializeObject(new
			{
				msg = operationNote,
				delta = delta,
				accountId = accountId,
				kind = "trace_coins_adj"
			});
			bool ok = await AccountCurrencyEngine.TryApplyAsync(operationKey, "account", "trace_coins", (int)accountId, AccountCurrency.TraceCoins, delta, payloadJson).ConfigureAwait(continueOnCapturedContext: false);
			int? num2 = await TryGetTraceCoinsByAccountIdAsync(accountId);
			if (!ok)
			{
				return num2.HasValue ? (result: TraceCoinsAdjustResult.PermanentFail, newBalance: num2.Value) : (result: TraceCoinsAdjustResult.PermanentFail, newBalance: 0);
			}
			return num2.HasValue ? (result: TraceCoinsAdjustResult.Ok, newBalance: num2.Value) : (result: TraceCoinsAdjustResult.PermanentFail, newBalance: 0);
		}
		catch (Exception arg)
		{
			Log.Write($"TryAdjustTraceCoinsByAccountIdAsync Exception accountId={accountId} delta={delta}: {arg}", nLog.Type.Error);
			return (result: TraceCoinsAdjustResult.TransientFail, newBalance: 0);
		}
	}

	private static async Task WorkerAsync(CancellationToken cancellationToken)
	{
		while (!cancellationToken.IsCancellationRequested)
		{
			try
			{
				await FlushMoneyUpdatesAsync(awaitGates: false);
			}
			catch (Exception ex)
			{
				Log.Write("LogsWorker Exception: " + ex.ToString());
			}
			await Task.Delay(5000, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
		}
	}

	public static async Task<(TraceCoinsAdjustResult result, int newBalance)> TryAdjustRubleCoinsByLoginAsync(string login, int delta, string operationNote = "")
	{
		if (string.IsNullOrEmpty(login))
		{
			return (result: TraceCoinsAdjustResult.PermanentFail, newBalance: 0);
		}
		long num = await ResolveAccountIdAsync(login);
		if (num <= 0)
		{
			return (result: TraceCoinsAdjustResult.PermanentFail, newBalance: 0);
		}
		return await TryAdjustRubleCoinsByAccountIdAsync(num, delta, operationNote);
	}

	public static async Task<(TraceCoinsAdjustResult result, int newBalance)> TryAdjustRubleCoinsByAccountIdAsync(long accountId, int delta, string operationNote = "")
	{
		if (accountId <= 0 || accountId > int.MaxValue)
		{
			return (result: TraceCoinsAdjustResult.PermanentFail, newBalance: 0);
		}
		if (delta == 0)
		{
			int? num = await TryGetRubleCoinsByAccountIdAsync(accountId);
			return num.HasValue ? (result: TraceCoinsAdjustResult.Ok, newBalance: num.Value) : (result: TraceCoinsAdjustResult.PermanentFail, newBalance: 0);
		}
		try
		{
			string operationKey = $"rc:adj:{accountId}:{Guid.NewGuid():N}";
			string payloadJson = JsonConvert.SerializeObject(new
			{
				msg = operationNote,
				delta = delta,
				accountId = accountId,
				kind = "ruble_coins_adj"
			});
			bool ok = await AccountCurrencyEngine.TryApplyAsync(operationKey, "account", "ruble_coins", (int)accountId, AccountCurrency.RubleCoins, delta, payloadJson).ConfigureAwait(continueOnCapturedContext: false);
			int? num2 = await TryGetRubleCoinsByAccountIdAsync(accountId);
			if (!ok)
			{
				return num2.HasValue ? (result: TraceCoinsAdjustResult.PermanentFail, newBalance: num2.Value) : (result: TraceCoinsAdjustResult.PermanentFail, newBalance: 0);
			}
			return num2.HasValue ? (result: TraceCoinsAdjustResult.Ok, newBalance: num2.Value) : (result: TraceCoinsAdjustResult.PermanentFail, newBalance: 0);
		}
		catch (Exception arg)
		{
			Log.Write($"TryAdjustRubleCoinsByAccountIdAsync Exception accountId={accountId} delta={delta}: {arg}", nLog.Type.Error);
			return (result: TraceCoinsAdjustResult.TransientFail, newBalance: 0);
		}
	}

	private static async Task<int?> TryGetRubleCoinsByAccountIdAsync(long accountId)
	{
		if (accountId <= 0)
		{
			return null;
		}
		try
		{
			int? result;
			await using (ServerBD db = ServerDb.OpenMain())
			{
				result = await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(db.Accounts.Where((global::Database.Accounts a) => a.Id == accountId).Select((Expression<Func<global::Database.Accounts, int?>>)((global::Database.Accounts a) => a.RubleCoins)), SqlExecutionScope.CurrentToken);
			}
			return result;
		}
		catch
		{
			return null;
		}
	}

	public static void AddMoneyUpdate(int uuid, long amount)
	{
		lock (BatchLock)
		{
			if (MoneyUpdateList.ContainsKey(uuid))
			{
				MoneyUpdateList.Remove(uuid);
			}
			MoneyUpdateList.Add(uuid, new object[2] { uuid, amount });
		}
	}

	public static void DiscardMoneyFlush(int uuid)
	{
		if (uuid <= 0)
		{
			return;
		}
		lock (BatchLock)
		{
			MoneyUpdateList.Remove(uuid);
		}
	}

	private static async Task FlushMoneyUpdatesAsync(bool awaitGates, bool failOnTimeout = false)
	{
		List<int> list;
		lock (BatchLock)
		{
			list = MoneyUpdateList.Keys.ToList();
		}
		if (list.Count == 0)
		{
			return;
		}
		ServerBD db = ServerDb.OpenMain();
		try
		{
			foreach (int uuid in list)
			{
				if (awaitGates)
				{
					await EconomyWriteCoordinator.RunAsync(new string[1] { EconomyWriteCoordinator.Character(uuid) }, () => FlushMoneyHeldAsync(db, uuid)).ConfigureAwait(continueOnCapturedContext: false);
				}
				else if (!(await EconomyWriteCoordinator.TryRunAsync(new string[1] { EconomyWriteCoordinator.Character(uuid) }, () => FlushMoneyHeldAsync(db, uuid), 3000).ConfigureAwait(continueOnCapturedContext: false)))
				{
					Log.Write($"FlushMoneyUpdatesAsync uuid={uuid} gate timeout; left queued", nLog.Type.Warn);
					if (failOnTimeout)
					{
						throw new TimeoutException($"money flush gate timeout uuid={uuid}");
					}
				}
			}
		}
		finally
		{
			if (db != null)
			{
				await db.DisposeAsync();
			}
		}
	}

	public static async Task FlushOnlineCharactersForShutdownAsync(IReadOnlyList<int> onlineUuids, long remainingBudgetMs)
	{
		if (remainingBudgetMs < 1)
		{
			throw new TimeoutException("shutdown money flush budget exhausted");
		}
		Stopwatch sw = Stopwatch.StartNew();
		if (onlineUuids == null || onlineUuids.Count == 0)
		{
			await FlushMoneyUpdatesAsync(awaitGates: true, failOnTimeout: true).ConfigureAwait(continueOnCapturedContext: false);
			if (sw.ElapsedMilliseconds >= remainingBudgetMs)
			{
				throw new TimeoutException("shutdown money flush budget exhausted after queue drain");
			}
			return;
		}
		List<int> list = (from u in onlineUuids.Where((int u) => u > 0).Distinct()
			orderby u
			select u).ToList();
		foreach (int uuid in list)
		{
			int timeoutMs = RemainingGateMs();
			if (!(await EconomyWriteCoordinator.TryRunAsync(new string[1] { EconomyWriteCoordinator.Character(uuid) }, async () =>
			{
				await using ServerBD db = ServerDb.OpenMain();
				if (await FlushMoneyHeldAsync(db, uuid).ConfigureAwait(continueOnCapturedContext: false) == MoneyFlushResult.TransientFail)
				{
					throw new InvalidOperationException($"money flush transient uuid={uuid}");
				}
			}, timeoutMs).ConfigureAwait(continueOnCapturedContext: false)))
			{
				throw new TimeoutException($"shutdown money flush gate timeout uuid={uuid}");
			}
		}
		RemainingGateMs();
		await FlushMoneyUpdatesAsync(awaitGates: true, failOnTimeout: true).ConfigureAwait(continueOnCapturedContext: false);
		if (sw.ElapsedMilliseconds < remainingBudgetMs)
		{
			return;
		}
		throw new TimeoutException("shutdown money flush budget exhausted after queue drain");
		int RemainingGateMs()
		{
			long num = remainingBudgetMs - sw.ElapsedMilliseconds;
			if (num < 1)
			{
				throw new TimeoutException("shutdown money flush budget exhausted");
			}
			if (num <= int.MaxValue)
			{
				return (int)num;
			}
			return int.MaxValue;
		}
	}

	public static async Task<MoneyFlushResult> FlushMoneyHeldAsync(int uuid)
	{
		MoneyFlushResult result;
		await using (ServerBD db = ServerDb.OpenMain())
		{
			result = await FlushMoneyHeldAsync(db, uuid).ConfigureAwait(continueOnCapturedContext: false);
		}
		return result;
	}

	private static async Task<MoneyFlushResult> FlushMoneyHeldAsync(ServerBD db, int uuid)
	{
		EconomyWriteCoordinator.AssertHeld(EconomyWriteCoordinator.Character(uuid));
		long money;
		lock (BatchLock)
		{
			if (!MoneyUpdateList.TryGetValue(uuid, out object[] value))
			{
				return MoneyFlushResult.NotQueued;
			}
			MoneyUpdateList.Remove(uuid);
			money = Convert.ToInt64(value[1]);
		}
		try
		{
			using MySqlCommand cmd = new MySqlCommand("UPDATE `characters` c SET c.`money`=@m WHERE c.`uuid`=@u");
			cmd.Parameters.AddWithValue("@m", money);
			cmd.Parameters.AddWithValue("@u", uuid);
			if (await MySQL.QueryAsyncAffected(cmd).ConfigureAwait(continueOnCapturedContext: false) == 1)
			{
				return MoneyFlushResult.Applied;
			}
			using MySqlCommand existsCmd = new MySqlCommand("SELECT `money` FROM `characters` WHERE `uuid`=@u LIMIT 1");
			existsCmd.Parameters.AddWithValue("@u", uuid);
			using DataTable dataTable = await MySQL.QueryReadAsync(existsCmd).ConfigureAwait(continueOnCapturedContext: false);
			if (dataTable == null || dataTable.Rows.Count == 0)
			{
				EconomyIntegrityDiagnostics.AlertImpossible("cash.flush.missing", $"uuid={uuid}");
				return MoneyFlushResult.MissingTarget;
			}
			long num = Convert.ToInt64(dataTable.Rows[0]["money"]);
			if (num == money)
			{
				return MoneyFlushResult.Applied;
			}
			EconomyRamProjection.SyncMoneyFromSqlHeld(uuid, num);
			EconomyIntegrityDiagnostics.AlertOperational("cash.flush.stale", $"uuid={uuid} queued={money} sql={num}");
			return MoneyFlushResult.StaleEpoch;
		}
		catch (Exception arg)
		{
			lock (BatchLock)
			{
				if (!MoneyUpdateList.ContainsKey(uuid))
				{
					MoneyUpdateList.Add(uuid, new object[2] { uuid, money });
				}
			}
			Log.Write($"FlushMoneyHeldAsync uuid={uuid} Exception: {arg}");
			return MoneyFlushResult.TransientFail;
		}
	}

	public static async Task<bool> TryAddTraceCoinsByCharacterUuidAsync(int characterUuid, int addAmount, string operationNote)
	{
		if (addAmount < 1)
		{
			return true;
		}
		try
		{
			bool result;
			await using (ServerBD db = ServerDb.OpenMain())
			{
				long accountId = await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(from a in db.Accounts
					where a.Character1 == characterUuid || a.Character2 == characterUuid || a.Character3 == characterUuid
					select a.Id, SqlExecutionScope.CurrentToken);
				if (accountId <= 0)
				{
					Log.Write($"TryAddTraceCoinsByCharacterUuidAsync: аккаунт не найден uuid={characterUuid} ({operationNote})", nLog.Type.Warn);
					result = false;
				}
				else
				{
					TraceCoinsAdjustResult item = (await TryAdjustTraceCoinsByAccountIdAsync(accountId, addAmount, operationNote)).Item1;
					if (item == TraceCoinsAdjustResult.Ok)
					{
						Log.Write($"TryAddTraceCoinsByCharacterUuidAsync: +{addAmount} TC accountId={accountId} uuid={characterUuid} ({operationNote})", nLog.Type.Success);
					}
					else
					{
						Log.Write($"TryAddTraceCoinsByCharacterUuidAsync: fail result={item} accountId={accountId} uuid={characterUuid} ({operationNote})", nLog.Type.Warn);
					}
					result = item == TraceCoinsAdjustResult.Ok;
				}
			}
			return result;
		}
		catch (Exception arg)
		{
			Log.Write($"TryAddTraceCoinsByCharacterUuidAsync Exception uuid={characterUuid}: {arg}", nLog.Type.Error);
			return false;
		}
	}

	public static async Task SaveAllPendingAsync(ServerBD db)
	{
		try
		{
			await FlushMoneyUpdatesAsync(awaitGates: true);
		}
		catch (Exception ex)
		{
			Log.Write("SaveAllPendingAsync Exception: " + ex.ToString());
		}
	}
}
