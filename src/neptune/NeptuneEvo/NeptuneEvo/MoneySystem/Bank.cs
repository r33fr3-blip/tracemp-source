using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Database;
using GTANetworkAPI;
using LinqToDB;
using Localization;
using MySqlConnector;
using NeptuneEvo.Atms.Models;
using NeptuneEvo.BattlePass;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Database.Models;
using NeptuneEvo.Handles;
using NeptuneEvo.Players.Phone.Messages;
using NeptuneEvo.Utils;
using Redage.SDK;

namespace NeptuneEvo.MoneySystem;

internal class Bank : Script
{
	public enum BankNotifyType
	{
		PaySuccess,
		PayIn,
		PayOut,
		PayError,
		InputError
	}

	public enum BankFlushOutcome
	{
		Applied,
		StaleEpoch,
		MissingAccount,
		TransientFail,
		NotLoaded
	}

	public enum BankApplyCommittedOutcome
	{
		Applied,
		BadArgs,
		MissingAccount,
		GenerationMismatch,
		Overdraft
	}

	internal class Data
	{
		private bool _isSave;

		public int ID { get; set; }

		public int Type { get; set; }

		public string Holder => ResolveHolderName(ID);

		public long Balance { get; set; }

		public long Generation { get; set; } = 1L;

		public bool IsSave
		{
			get
			{
				return _isSave;
			}
			set
			{
				_isSave = value;
				if (value)
				{
					DirtyAccounts[ID] = 0;
				}
				else
				{
					DirtyAccounts.TryRemove(ID, out var _);
				}
			}
		}
	}

	public static readonly nLog Log = new nLog("MoneySystem.Bank");

	public static ConcurrentDictionary<int, Data> Accounts = new ConcurrentDictionary<int, Data>();

	internal static readonly ConcurrentDictionary<int, byte> DirtyAccounts = new ConcurrentDictionary<int, byte>();

	public static bool LazyAccounts = true;

	private static readonly ConcurrentDictionary<int, object> AccountChangeLocks = new ConcurrentDictionary<int, object>();

	public static bool HasPendingDirtyAccounts => !DirtyAccounts.IsEmpty;

	public static async Task Init()
	{
		_ = 1;
		try
		{
			if (LazyAccounts)
			{
				Log.Write("Bank lazy mode");
				return;
			}
			Log.Write("Loading Bank Accounts...");
			await using ServerBD db = ServerDb.OpenMain();
			foreach (Moneys item in await LinqToDBAsyncCompatibility.ToListAsync(db.Money))
			{
				Data data = new Data();
				data.ID = Convert.ToInt32(item.Id);
				data.Type = Convert.ToInt32(item.Type);
				data.Balance = Math.Max(0L, item.Balance);
				Accounts.TryAdd(data.ID, data);
			}
		}
		catch (Exception ex)
		{
			Log.Write("Bank Exception: " + ex.ToString());
		}
	}

	private static object GetAccountChangeLock(int bankId)
	{
		return AccountChangeLocks.GetOrAdd(bankId, (int _) => new object());
	}

	public static void EnsureAccountLoaded(int bankId)
	{
		if (bankId <= 0 || Accounts.ContainsKey(bankId))
		{
			return;
		}
		if (Trigger.IsOnMainThread)
		{
			if (Trigger.SetDefaultTask((CancellationToken ct) => EnsureAccountLoadedAsync(bankId, ct), -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "EnsureAccountLoaded", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\MoneySystem\\Bank.cs", 111) != TaskQueueAdmitResult.Accepted)
			{
				Log.Write($"EnsureAccountLoaded admit rejected bank={bankId}");
			}
		}
		else
		{
			EnsureAccountLoadedAsync(bankId, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false).GetAwaiter().GetResult();
		}
	}

	private static async Task EnsureAccountLoadedAsync(int bankId, CancellationToken cancellationToken)
	{
		if (Accounts.ContainsKey(bankId))
		{
			return;
		}
		try
		{
			CancellationTokenSource budget = SqlExecutionScope.CreateBudget(cancellationToken);
			try
			{
				using (SqlExecutionScope.Enter(budget.Token))
				{
					await EconomyWriteCoordinator.RunAsync(new string[1] { EconomyWriteCoordinator.Bank(bankId) }, async () =>
					{
						if (!Accounts.ContainsKey(bankId))
						{
							(int, long)? tuple = await BankTransferStore.LoadAccountSqlAsync(MySQL.GetMainConnectionString(), bankId, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
							if (tuple.HasValue)
							{
								Data data = new Data
								{
									ID = bankId,
									Type = tuple.Value.Item1,
									Balance = Math.Max(0L, tuple.Value.Item2)
								};
								lock (GetAccountChangeLock(bankId))
								{
									Accounts.TryAdd(data.ID, data);
								}
							}
						}
					}, 5000, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
				}
			}
			finally
			{
				if (budget != null)
				{
					((IDisposable)budget).Dispose();
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("EnsureAccountLoaded Exception: " + ex.ToString());
		}
	}

	public static long GetBalance(int bankId)
	{
		EnsureAccountLoaded(bankId);
		if (!Accounts.TryGetValue(bankId, out Data value))
		{
			return 0L;
		}
		return value.Balance;
	}

	public static ExtPlayer? GetOnlinePlayerByBankId(int bankId)
	{
		if (bankId <= 0 || !Main.BankIdToUuid.TryGetValue(bankId, out var value) || value <= 0)
		{
			return null;
		}
		return Main.GetPlayerByUUID(value);
	}

	public static string ResolveHolderName(int bankId)
	{
		if (bankId <= 0 || !Main.BankIdToUuid.TryGetValue(bankId, out var value) || value <= 0)
		{
			return string.Empty;
		}
		if (!Main.PlayerNames.TryGetValue(value, out string value2))
		{
			return string.Empty;
		}
		return value2;
	}

	public static int ResolveHolderUuid(int bankId)
	{
		if (bankId <= 0 || !Main.BankIdToUuid.TryGetValue(bankId, out var value))
		{
			return 0;
		}
		return value;
	}

	private static bool ChangeUnsafe(int bankId, long amount, bool notify = true, ExtPlayer? syncPlayer = null)
	{
		EconomyIntegrityDiagnostics.AlertImpossible("bank_change_unsafe_bypass", $"bankId={bankId} amount={amount}");
		return false;
	}

	public static bool Change(int bankId, long amount, bool notify = true, ExtPlayer? syncPlayer = null)
	{
		EconomyIntegrityDiagnostics.AlertImpossible("bank_change_bypass", $"bankId={bankId} amount={amount} notify={notify}");
		return false;
	}

	public static bool ChangeHeld(int bankId, long amount, bool notify = true, ExtPlayer? syncPlayer = null)
	{
		EconomyIntegrityDiagnostics.AlertImpossible("bank_change_held_bypass", $"bankId={bankId} amount={amount} notify={notify}");
		return false;
	}

	public static bool ChangeAllowNegative(int bankId, long amount, bool notify = false, ExtPlayer? syncPlayer = null)
	{
		EconomyIntegrityDiagnostics.AlertImpossible("bank_change_allow_negative_bypass", $"bankId={bankId} amount={amount}");
		return false;
	}

	public static bool ChangeAllowNegativeHeld(int bankId, long amount, bool notify = false, ExtPlayer? syncPlayer = null)
	{
		EconomyIntegrityDiagnostics.AlertImpossible("bank_change_allow_negative_held_bypass", $"bankId={bankId} amount={amount}");
		return false;
	}

	public static bool ZeroBalance(int bankId)
	{
		EconomyIntegrityDiagnostics.AlertImpossible("bank_zero_balance_bypass", $"bankId={bankId}");
		return false;
	}

	public static bool ZeroBalanceHeld(int bankId)
	{
		EconomyIntegrityDiagnostics.AlertImpossible("bank_zero_balance_held_bypass", $"bankId={bankId}");
		return false;
	}

	public static void SyncBalanceFromSql(int bankId, long balance)
	{
		if (bankId > 0)
		{
			SyncBalanceFromSqlHeld(bankId, balance);
		}
	}

	internal static void InvalidateSqlBalanceHeld(int bankId)
	{
		EconomyWriteCoordinator.AssertHeld(EconomyWriteCoordinator.Bank(bankId));
		lock (GetAccountChangeLock(bankId))
		{
			Accounts.TryRemove(bankId, out Data _);
			DirtyAccounts.TryRemove(bankId, out var _);
		}
	}

	public static void SyncBalanceFromSqlHeld(int bankId, long balance, ExtPlayer? syncPlayer = null, bool pushHud = true)
	{
		if (bankId <= 0)
		{
			return;
		}
		EnsureAccountLoaded(bankId);
		lock (GetAccountChangeLock(bankId))
		{
			if (Accounts.TryGetValue(bankId, out Data value) && value != null)
			{
				if (balance < 0)
				{
					EconomyIntegrityDiagnostics.AlertImpossible("bank_sync_negative_sql", $"bankId={bankId} type={value.Type} oldBalance={balance}");
				}
				value.Balance = Math.Max(0L, balance);
				value.Generation++;
				value.IsSave = balance < 0;
				if (pushHud)
				{
					PushPersonalBankHud(value, syncPlayer);
				}
			}
		}
	}

	private static void PushPersonalBankHud(Data bank, ExtPlayer? syncPlayer)
	{
		if (bank == null)
		{
			return;
		}
		ExtPlayer extPlayer = syncPlayer;
		if (extPlayer == null)
		{
			int num = ResolveHolderUuid(bank.ID);
			if (num > 0)
			{
				extPlayer = Main.GetPlayerByUUID(num);
			}
			if (extPlayer == null)
			{
				extPlayer = GetOnlinePlayerByBankId(bank.ID);
			}
			if (extPlayer == null && bank.Type == 1)
			{
				foreach (ExtPlayer player2 in NeptuneEvo.Character.Repository.GetPlayers())
				{
					CharacterData characterData = player2.GetCharacterData();
					if (characterData != null && characterData.Bank == bank.ID)
					{
						extPlayer = player2;
						break;
					}
				}
			}
		}
		if (extPlayer == null)
		{
			return;
		}
		int playerId = extPlayer.Value;
		int gen = extPlayer.SessionData?.SessionGeneration ?? 0;
		bool requireGen = extPlayer.SessionData != null;
		int bankId = bank.ID;
		long bal = bank.Balance;
		Trigger.SetMainTask(() =>
		{
			if (Trigger.TryResolvePlayer(playerId, gen, requireGen, out ExtPlayer player))
			{
				CharacterData characterData2 = player.GetCharacterData();
				if (characterData2 != null && characterData2.Bank == bankId)
				{
					characterData2.BankMoney = bal;
					ClientEvents.client_charStore_BankMoney(player, bal);
				}
			}
		}, "PushPersonalBankHud", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\MoneySystem\\Bank.cs", 324);
	}

	public static long CaptureGenerationHeld(int bankId)
	{
		if (bankId <= 0)
		{
			return 0L;
		}
		EconomyWriteCoordinator.AssertHeld(EconomyWriteCoordinator.Bank(bankId));
		EnsureAccountLoaded(bankId);
		lock (GetAccountChangeLock(bankId))
		{
			Data value;
			return Accounts.TryGetValue(bankId, out value) ? value.Generation : 0;
		}
	}

	public static BankApplyCommittedOutcome ApplyCommittedBalanceDeltaHeld(int bankId, long expectedGeneration, long delta, out long actualGeneration)
	{
		actualGeneration = 0L;
		if (bankId <= 0 || delta == 0L || expectedGeneration <= 0)
		{
			return BankApplyCommittedOutcome.BadArgs;
		}
		EconomyWriteCoordinator.AssertHeld(EconomyWriteCoordinator.Bank(bankId));
		lock (GetAccountChangeLock(bankId))
		{
			if (!Accounts.TryGetValue(bankId, out Data value) || value == null)
			{
				return BankApplyCommittedOutcome.MissingAccount;
			}
			actualGeneration = value.Generation;
			if (value.Generation != expectedGeneration)
			{
				return BankApplyCommittedOutcome.GenerationMismatch;
			}
			if (value.Balance < 0)
			{
				value.Balance = 0L;
				value.Generation++;
			}
			if (delta < 0 && value.Balance + delta < 0)
			{
				return BankApplyCommittedOutcome.Overdraft;
			}
			value.Balance += delta;
			value.Generation++;
			actualGeneration = value.Generation;
			PushPersonalBankHud(value, GetOnlinePlayerByBankId(bankId));
			return BankApplyCommittedOutcome.Applied;
		}
	}

	public static bool ApplyCommittedBalanceDeltaHeld(int bankId, long expectedGeneration, long delta)
	{
		long actualGeneration;
		return ApplyCommittedBalanceDeltaHeld(bankId, expectedGeneration, delta, out actualGeneration) == BankApplyCommittedOutcome.Applied;
	}

	public static void SetBalance(int bankId, long balance, bool markDirty = true)
	{
		if (bankId > 0)
		{
			SetBalanceHeld(bankId, balance, markDirty);
		}
	}

	public static void SetBalanceHeld(int bankId, long balance, bool markDirty = true)
	{
		if (bankId <= 0)
		{
			return;
		}
		EnsureAccountLoaded(bankId);
		lock (GetAccountChangeLock(bankId))
		{
			if (Accounts.TryGetValue(bankId, out Data value) && value != null)
			{
				value.Balance = Math.Max(0L, balance);
				value.Generation++;
				value.IsSave = markDirty;
				PushPersonalBankHud(value, GetOnlinePlayerByBankId(bankId));
			}
		}
	}

	public static bool Transfer(int firstAccID, int lastAccID, long amount, ExtPlayer? syncSender = null)
	{
		EconomyIntegrityDiagnostics.AlertImpossible("bank_transfer_bypass", $"from={firstAccID} to={lastAccID} amount={amount}");
		return false;
	}

	public static bool TransferHeld(int firstAccID, int lastAccID, long amount, ExtPlayer? syncSender = null)
	{
		EconomyIntegrityDiagnostics.AlertImpossible("bank_transfer_held_bypass", $"from={firstAccID} to={lastAccID} amount={amount}");
		return false;
	}

	public static void SetSave(int bankId)
	{
		if (bankId <= 0)
		{
			return;
		}
		lock (GetAccountChangeLock(bankId))
		{
			if (Accounts.TryGetValue(bankId, out Data value))
			{
				value.IsSave = true;
			}
		}
	}

	public static async Task Save(ServerBD db, int bankId)
	{
		if (bankId <= 0)
		{
			return;
		}
		try
		{
			await EconomyWriteCoordinator.RunAsync(new string[1] { EconomyWriteCoordinator.Bank(bankId) }, () => SaveHeldAsync(db, bankId)).ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (Exception ex)
		{
			lock (GetAccountChangeLock(bankId))
			{
				if (Accounts.TryGetValue(bankId, out Data value))
				{
					value.IsSave = true;
				}
			}
			Log.Write("Save Exception: " + ex.ToString());
		}
	}

	public static async Task<BankFlushOutcome> SaveHeldAsync(ServerBD db, int bankId)
	{
		EconomyWriteCoordinator.AssertHeld(EconomyWriteCoordinator.Bank(bankId));
		long balanceToSave;
		lock (GetAccountChangeLock(bankId))
		{
			if (!Accounts.ContainsKey(bankId))
			{
				return BankFlushOutcome.NotLoaded;
			}
			if (Accounts[bankId].Balance < 0)
			{
				Accounts[bankId].Balance = 0L;
				Accounts[bankId].Generation++;
			}
			balanceToSave = Accounts[bankId].Balance;
		}
		try
		{
			using MySqlCommand cmd = new MySqlCommand("UPDATE `money` m SET m.`balance`=@b WHERE m.`id`=@id");
			cmd.Parameters.AddWithValue("@b", balanceToSave);
			cmd.Parameters.AddWithValue("@id", bankId);
			if (await MySQL.QueryAsyncAffected(cmd).ConfigureAwait(continueOnCapturedContext: false) == 1)
			{
				lock (GetAccountChangeLock(bankId))
				{
					if (!Accounts.TryGetValue(bankId, out Data value))
					{
						return BankFlushOutcome.NotLoaded;
					}
					value.IsSave = value.Balance != balanceToSave;
				}
				return BankFlushOutcome.Applied;
			}
			using MySqlCommand read = new MySqlCommand("SELECT `balance` FROM `money` WHERE `id`=@id LIMIT 1");
			read.Parameters.AddWithValue("@id", bankId);
			using DataTable dataTable = await MySQL.QueryReadAsync(read).ConfigureAwait(continueOnCapturedContext: false);
			if (dataTable == null || dataTable.Rows.Count == 0)
			{
				lock (GetAccountChangeLock(bankId))
				{
					if (Accounts.TryGetValue(bankId, out Data value2))
					{
						value2.IsSave = false;
					}
				}
				EconomyIntegrityDiagnostics.AlertImpossible("bank.flush.missing", $"bankId={bankId}");
				return BankFlushOutcome.MissingAccount;
			}
			long num = Convert.ToInt64(dataTable.Rows[0]["balance"]);
			if (num == balanceToSave)
			{
				lock (GetAccountChangeLock(bankId))
				{
					if (!Accounts.TryGetValue(bankId, out Data value3))
					{
						return BankFlushOutcome.NotLoaded;
					}
					value3.IsSave = value3.Balance != balanceToSave;
				}
				return BankFlushOutcome.Applied;
			}
			SyncBalanceFromSqlHeld(bankId, num, GetOnlinePlayerByBankId(bankId));
			EconomyIntegrityDiagnostics.AlertImpossible("bank.flush.stale", $"bankId={bankId} ram={balanceToSave} sql={num}");
			return BankFlushOutcome.StaleEpoch;
		}
		catch (Exception arg)
		{
			lock (GetAccountChangeLock(bankId))
			{
				if (Accounts.TryGetValue(bankId, out Data value4))
				{
					value4.IsSave = true;
				}
			}
			Log.Write($"SaveHeldAsync bankId={bankId}: {arg}");
			return BankFlushOutcome.TransientFail;
		}
	}

	public static async Task SaveAllPending(ServerBD db)
	{
		try
		{
			List<int> banksToSave = DirtyAccounts.Keys.ToList();
			foreach (int item in banksToSave)
			{
				await Save(db, item);
			}
			if (banksToSave.Count > 0)
			{
				Log.Write($"SaveAllPending: Сохранено {banksToSave.Count} банковских счетов", nLog.Type.Success);
			}
		}
		catch (Exception ex)
		{
			Log.Write("SaveAllPending Exception: " + ex.ToString());
		}
	}

	public static async Task SaveAllPendingForShutdownAsync(ServerBD db, long remainingBudgetMs)
	{
		if (remainingBudgetMs < 1)
		{
			throw new TimeoutException("shutdown bank flush budget exhausted");
		}
		Stopwatch sw = Stopwatch.StartNew();
		List<int> banksToSave = DirtyAccounts.Keys.ToList();
		foreach (int bankId in banksToSave)
		{
			int timeoutMs = RemainingGateMs();
			BankFlushOutcome outcome = BankFlushOutcome.TransientFail;
			if (!(await EconomyWriteCoordinator.TryRunAsync(new string[1] { EconomyWriteCoordinator.Bank(bankId) }, async () =>
			{
				outcome = await SaveHeldAsync(db, bankId).ConfigureAwait(continueOnCapturedContext: false);
			}, timeoutMs).ConfigureAwait(continueOnCapturedContext: false)))
			{
				throw new TimeoutException($"shutdown bank flush gate timeout bankId={bankId}");
			}
			if (outcome != BankFlushOutcome.Applied)
			{
				throw new InvalidOperationException($"bank shutdown flush failed bankId={bankId} outcome={outcome}");
			}
		}
		if (banksToSave.Count > 0)
		{
			Log.Write($"SaveAllPendingForShutdownAsync: saved {banksToSave.Count} bank accounts", nLog.Type.Success);
		}
		int RemainingGateMs()
		{
			long num = remainingBudgetMs - sw.ElapsedMilliseconds;
			if (num < 1)
			{
				throw new TimeoutException("shutdown bank flush budget exhausted");
			}
			if (num <= int.MaxValue)
			{
				return (int)num;
			}
			return int.MaxValue;
		}
	}

	public static long CalculateAtmCommission(long amount, string operationType, CardType? cardType, int uuid = 0, AtmData? atm = null)
	{
		try
		{
			if (amount <= 0)
			{
				return 0L;
			}
			if (atm != null && atm.IsOwner())
			{
				double commissionPercent = atm.GetCommissionPercent(amount, operationType);
				return (long)((double)amount * commissionPercent);
			}
			long num = 0L;
			long num2 = 0L;
			if (cardType.HasValue && BankSystem.CardTypes.ContainsKey(cardType.Value))
			{
				CardData cardData = BankSystem.CardTypes[cardType.Value];
				switch (operationType)
				{
				case "AtmIn":
					num2 = cardData.AtmInLimit;
					break;
				case "AtmOut":
					num2 = cardData.AtmOutLimit;
					break;
				case "Transfer":
					num2 = cardData.TransferDailyLimit;
					break;
				}
				if (uuid > 0)
				{
					num = BankSystem.GetUsedAmount(uuid, operationType, cardType);
				}
				if (num + amount <= num2)
				{
					return 0L;
				}
				long num3 = ((num2 > num) ? (num2 - num) : 0);
				long num4 = amount - num3;
				if (num4 <= 0)
				{
					return 0L;
				}
				double num5 = atm?.GetCommissionPercent(num4, operationType) ?? GetDefaultCommissionPercent(num4, operationType);
				return (long)((double)num4 * num5);
			}
			double num6 = atm?.GetCommissionPercent(amount, operationType) ?? GetDefaultCommissionPercent(amount, operationType);
			return (long)((double)amount * num6);
		}
		catch (Exception ex)
		{
			Log.Write("CalculateAtmCommission Exception: " + ex.ToString());
			return 0L;
		}
	}

	private static double GetDefaultCommissionPercent(long amount, string operationType)
	{
		switch (operationType)
		{
		case "AtmIn":
		case "AtmOut":
			if (amount > 50000000000L)
			{
				return 0.25;
			}
			return 0.1;
		case "Transfer":
			if (amount > 50000000000L)
			{
				return 0.25;
			}
			return 0.15;
		default:
			return 0.0;
		}
	}

	public static void BankNotify(ExtPlayer player, BankNotifyType type, string info)
	{
		try
		{
			switch (type)
			{
			case BankNotifyType.InputError:
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.ErrorInput), 3000);
				return;
			case BankNotifyType.PayError:
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.ErrorWithdraw), 3000);
				return;
			}
			if (!long.TryParse(info, out var result))
			{
				Log.Write("BankNotify: Некорректный формат суммы: " + info);
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.ErrorInput), 3000);
				return;
			}
			switch (type)
			{
			case BankNotifyType.PayIn:
				NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(player, 4386, LangFunc.GetText(LangType.Ru, DataName.MoneyIncome, Wallet.Format(result)), ServerTime.NowMsk);
				if (result >= 10)
				{
					NeptuneEvo.BattlePass.Repository.UpdateReward(player, 5);
				}
				break;
			case BankNotifyType.PayOut:
				NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(player, 4386, LangFunc.GetText(LangType.Ru, DataName.MoneyOutcome, Wallet.Format(result)), ServerTime.NowMsk);
				break;
			default:
				Log.Write($"BankNotify: Неизвестный тип уведомления: {type}");
				break;
			}
		}
		catch (Exception ex)
		{
			Log.Write("BankNotify Exception: " + ex.ToString());
		}
	}

	public static Task<int> Create(string holder, int type = 1, long balance = 0L)
	{
		return CreateAccount(type, balance);
	}

	public static Task<int> Create(int uuidIgnored, int type = 1, long balance = 0L)
	{
		return CreateAccount(type, balance);
	}

	private static async Task<int> CreateAccount(int type, long balance)
	{
		_ = 1;
		try
		{
			int result;
			await using (ServerBD db = ServerDb.OpenMain())
			{
				int num = await db.InsertWithInt32IdentityAsync(new Moneys
				{
					Type = (sbyte)type,
					Balance = balance
				});
				Data value = new Data
				{
					ID = num,
					Type = type,
					Balance = balance
				};
				Accounts.TryAdd(num, value);
				Log.Write($"Created new Bank Account! ID:{num}", nLog.Type.Success);
				result = num;
			}
			return result;
		}
		catch (Exception ex)
		{
			Log.Write("Create Exception: " + ex.ToString());
			return 0;
		}
	}

	public static void Remove(int bankId)
	{
		try
		{
			if (bankId > 0)
			{
				lock (GetAccountChangeLock(bankId))
				{
					Accounts.TryRemove(bankId, out Data _);
					DirtyAccounts.TryRemove(bankId, out var _);
				}
				NeptuneEvo.Database.Models.Bank.OnDell(bankId);
				Log.Write("Bank account deleted! ID:" + bankId, nLog.Type.Warn);
			}
		}
		catch (Exception ex)
		{
			Log.Write("Remove Exception: " + ex.ToString());
		}
	}

	public static Data? Get(string holder)
	{
		if (string.IsNullOrEmpty(holder) || !Main.PlayerUUIDs.TryGetValue(holder, out var value))
		{
			return null;
		}
		return GetByHolderUuid(value);
	}

	public static Data? GetByHolderUuid(int uuid)
	{
		if (uuid <= 0 || !Main.PlayerBankAccs.TryGetValue(uuid, out var value) || value <= 0)
		{
			return null;
		}
		return Get(value);
	}

	public static Data? Get(int bankId)
	{
		EnsureAccountLoaded(bankId);
		if (Accounts.ContainsKey(bankId))
		{
			return Accounts[bankId];
		}
		return null;
	}

	public static bool AccountExists(int bankId)
	{
		EnsureAccountLoaded(bankId);
		return Accounts.ContainsKey(bankId);
	}
}
