using System;
using System.Collections.Generic;
using System.Data;
using System.Threading;
using System.Threading.Tasks;
using Database;
using MySqlConnector;
using NeptuneEvo.Core;
using NeptuneEvo.Database.Models;
using NeptuneEvo.Handles;
using Redage.SDK;
using Redage.SDK.Models;

namespace NeptuneEvo.MoneySystem;

public static class CashBankExchangeStore
{
	private static readonly nLog Log = new nLog("MoneySystem.CashBankExchangeStore");

	public static async Task<bool> TryCashToBankAsync(int uuid, int bankId, long cashAmount, long bankCreditAmount, ExtPlayer? syncPlayer = null, int commissionBankId = 0, long commissionAmount = 0L)
	{
		if (uuid <= 0 || bankId <= 0 || cashAmount <= 0 || bankCreditAmount < 0)
		{
			return false;
		}
		if (commissionAmount < 0 || (commissionAmount > 0 && commissionBankId <= 0))
		{
			return false;
		}
		if (commissionBankId > 0 && commissionBankId == bankId)
		{
			return false;
		}
		try
		{
			return await EconomyWriteCoordinator.RunAsync(BuildGates(uuid, bankId, commissionBankId), async () =>
			{
				await Money.FlushMoneyHeldAsync(uuid).ConfigureAwait(continueOnCapturedContext: false);
				using (ServerBD db = ServerDb.OpenMain())
				{
					await Bank.SaveHeldAsync(db, bankId).ConfigureAwait(continueOnCapturedContext: false);
					if (commissionBankId > 0)
					{
						await Bank.SaveHeldAsync(db, commissionBankId).ConfigureAwait(continueOnCapturedContext: false);
					}
				}
				MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
				bool result;
				await using (MySqlConnection connection = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase)))
				{
					await connection.OpenAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
					bool flag;
					await using (MySqlTransaction tx = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
					{
						try
						{
							CashBankExchangeOutcome outcome = await CashToBankInTx(connection, tx, uuid, bankId, cashAmount, bankCreditAmount, commissionBankId, commissionAmount).ConfigureAwait(continueOnCapturedContext: false);
							if (!outcome.Ok)
							{
								await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
								flag = false;
							}
							else
							{
								await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
								EconomyRamProjection.SyncMoneyFromSqlHeld(uuid, outcome.CashBalanceAfter);
								Bank.SyncBalanceFromSqlHeld(bankId, outcome.BankBalanceAfter, syncPlayer);
								if (commissionBankId > 0)
								{
									Bank.SyncBalanceFromSqlHeld(commissionBankId, outcome.CommissionBankBalanceAfter);
								}
								flag = true;
							}
						}
						catch
						{
							try
							{
								await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
							}
							catch
							{
							}
							throw;
						}
					}
					result = flag;
				}
				return result;
			}).ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (Exception arg)
		{
			Log.Write($"TryCashToBankAsync Exception: {arg}");
			return false;
		}
	}

	public static async Task<bool> TryBankToCashAsync(int uuid, int bankId, long bankDebitAmount, long cashCreditAmount, ExtPlayer? syncPlayer = null, int commissionBankId = 0, long commissionAmount = 0L)
	{
		if (uuid <= 0 || bankId <= 0 || bankDebitAmount <= 0 || cashCreditAmount < 0)
		{
			return false;
		}
		if (commissionAmount < 0 || (commissionAmount > 0 && commissionBankId <= 0))
		{
			return false;
		}
		if (commissionBankId > 0 && commissionBankId == bankId)
		{
			return false;
		}
		try
		{
			return await EconomyWriteCoordinator.RunAsync(BuildGates(uuid, bankId, commissionBankId), async () =>
			{
				await Money.FlushMoneyHeldAsync(uuid).ConfigureAwait(continueOnCapturedContext: false);
				using (ServerBD db = ServerDb.OpenMain())
				{
					await Bank.SaveHeldAsync(db, bankId).ConfigureAwait(continueOnCapturedContext: false);
					if (commissionBankId > 0)
					{
						await Bank.SaveHeldAsync(db, commissionBankId).ConfigureAwait(continueOnCapturedContext: false);
					}
				}
				MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
				bool result;
				await using (MySqlConnection connection = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase)))
				{
					await connection.OpenAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
					bool flag;
					await using (MySqlTransaction tx = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
					{
						try
						{
							CashBankExchangeOutcome outcome = await BankToCashInTx(connection, tx, uuid, bankId, bankDebitAmount, cashCreditAmount, commissionBankId, commissionAmount).ConfigureAwait(continueOnCapturedContext: false);
							if (!outcome.Ok)
							{
								await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
								flag = false;
							}
							else
							{
								await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
								EconomyRamProjection.SyncMoneyFromSqlHeld(uuid, outcome.CashBalanceAfter);
								Bank.SyncBalanceFromSqlHeld(bankId, outcome.BankBalanceAfter, syncPlayer);
								if (commissionBankId > 0)
								{
									Bank.SyncBalanceFromSqlHeld(commissionBankId, outcome.CommissionBankBalanceAfter);
								}
								flag = true;
							}
						}
						catch
						{
							try
							{
								await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
							}
							catch
							{
							}
							throw;
						}
					}
					result = flag;
				}
				return result;
			}).ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (Exception arg)
		{
			Log.Write($"TryBankToCashAsync Exception: {arg}");
			return false;
		}
	}

	public static async Task<CashBankExchangeOutcome> CashToBankInTx(MySqlConnection connection, MySqlTransaction tx, int uuid, int bankId, long cashAmount, long bankCreditAmount, int commissionBankId = 0, long commissionAmount = 0L)
	{
		if (connection == null)
		{
			throw new ArgumentNullException("connection");
		}
		if (tx == null)
		{
			throw new ArgumentNullException("tx");
		}
		if (uuid <= 0 || bankId <= 0 || cashAmount <= 0 || bankCreditAmount < 0)
		{
			return CashBankExchangeOutcome.Fail(0L, 0L, 0L);
		}
		if (commissionAmount < 0 || (commissionAmount > 0 && commissionBankId <= 0))
		{
			return CashBankExchangeOutcome.Fail(0L, 0L, 0L);
		}
		if (commissionBankId > 0 && commissionBankId == bankId)
		{
			return CashBankExchangeOutcome.Fail(0L, 0L, 0L);
		}
		AssertGates(uuid, bankId, commissionBankId);
		if (!(await LockTargets(connection, tx, uuid, bankId, commissionBankId).ConfigureAwait(continueOnCapturedContext: false)))
		{
			return CashBankExchangeOutcome.Fail(0L, 0L, 0L);
		}
		EconomyMoneyDebitOutcome debit = await EconomyMoneyDebit.TryDebitInTx(connection, tx, "character", uuid, cashAmount).ConfigureAwait(continueOnCapturedContext: false);
		if (!debit.Ok)
		{
			return CashBankExchangeOutcome.Fail(debit.BalanceAfter, 0L, 0L);
		}
		long bankAfter;
		if (bankCreditAmount > 0)
		{
			EconomyMoneyDebitOutcome economyMoneyDebitOutcome = await EconomyMoneyDebit.TryCreditInTx(connection, tx, "bank", bankId, bankCreditAmount).ConfigureAwait(continueOnCapturedContext: false);
			if (!economyMoneyDebitOutcome.Ok)
			{
				return CashBankExchangeOutcome.Fail(debit.BalanceAfter, economyMoneyDebitOutcome.BalanceAfter, 0L);
			}
			bankAfter = economyMoneyDebitOutcome.BalanceAfter;
		}
		else
		{
			EconomyMoneyDebitOutcome economyMoneyDebitOutcome2 = await EconomyMoneyDebit.TryDebitInTx(connection, tx, "bank", bankId, 0L, requireFunds: false).ConfigureAwait(continueOnCapturedContext: false);
			if (!economyMoneyDebitOutcome2.Ok)
			{
				return CashBankExchangeOutcome.Fail(debit.BalanceAfter, 0L, 0L);
			}
			bankAfter = economyMoneyDebitOutcome2.BalanceAfter;
		}
		long commissionBankBalance = 0L;
		if (commissionAmount > 0)
		{
			EconomyMoneyDebitOutcome economyMoneyDebitOutcome3 = await EconomyMoneyDebit.TryCreditInTx(connection, tx, "bank", commissionBankId, commissionAmount).ConfigureAwait(continueOnCapturedContext: false);
			if (!economyMoneyDebitOutcome3.Ok)
			{
				return CashBankExchangeOutcome.Fail(debit.BalanceAfter, bankAfter, economyMoneyDebitOutcome3.BalanceAfter);
			}
			commissionBankBalance = economyMoneyDebitOutcome3.BalanceAfter;
		}
		return CashBankExchangeOutcome.Success(debit.BalanceAfter, bankAfter, commissionBankBalance);
	}

	public static async Task<CashBankExchangeOutcome> BankToCashInTx(MySqlConnection connection, MySqlTransaction tx, int uuid, int bankId, long bankDebitAmount, long cashCreditAmount, int commissionBankId = 0, long commissionAmount = 0L)
	{
		if (connection == null)
		{
			throw new ArgumentNullException("connection");
		}
		if (tx == null)
		{
			throw new ArgumentNullException("tx");
		}
		if (uuid <= 0 || bankId <= 0 || bankDebitAmount <= 0 || cashCreditAmount < 0)
		{
			return CashBankExchangeOutcome.Fail(0L, 0L, 0L);
		}
		if (commissionAmount < 0 || (commissionAmount > 0 && commissionBankId <= 0))
		{
			return CashBankExchangeOutcome.Fail(0L, 0L, 0L);
		}
		if (commissionBankId > 0 && commissionBankId == bankId)
		{
			return CashBankExchangeOutcome.Fail(0L, 0L, 0L);
		}
		AssertGates(uuid, bankId, commissionBankId);
		if (!(await LockTargets(connection, tx, uuid, bankId, commissionBankId).ConfigureAwait(continueOnCapturedContext: false)))
		{
			return CashBankExchangeOutcome.Fail(0L, 0L, 0L);
		}
		EconomyMoneyDebitOutcome debit = await EconomyMoneyDebit.TryDebitInTx(connection, tx, "bank", bankId, bankDebitAmount).ConfigureAwait(continueOnCapturedContext: false);
		if (!debit.Ok)
		{
			return CashBankExchangeOutcome.Fail(0L, debit.BalanceAfter, 0L);
		}
		long cashAfter;
		if (cashCreditAmount > 0)
		{
			EconomyMoneyDebitOutcome economyMoneyDebitOutcome = await EconomyMoneyDebit.TryCreditInTx(connection, tx, "character", uuid, cashCreditAmount).ConfigureAwait(continueOnCapturedContext: false);
			if (!economyMoneyDebitOutcome.Ok)
			{
				return CashBankExchangeOutcome.Fail(economyMoneyDebitOutcome.BalanceAfter, debit.BalanceAfter, 0L);
			}
			cashAfter = economyMoneyDebitOutcome.BalanceAfter;
		}
		else
		{
			EconomyMoneyDebitOutcome economyMoneyDebitOutcome2 = await EconomyMoneyDebit.TryDebitInTx(connection, tx, "character", uuid, 0L, requireFunds: false).ConfigureAwait(continueOnCapturedContext: false);
			if (!economyMoneyDebitOutcome2.Ok)
			{
				return CashBankExchangeOutcome.Fail(0L, debit.BalanceAfter, 0L);
			}
			cashAfter = economyMoneyDebitOutcome2.BalanceAfter;
		}
		long commissionBankBalance = 0L;
		if (commissionAmount > 0)
		{
			EconomyMoneyDebitOutcome economyMoneyDebitOutcome3 = await EconomyMoneyDebit.TryCreditInTx(connection, tx, "bank", commissionBankId, commissionAmount).ConfigureAwait(continueOnCapturedContext: false);
			if (!economyMoneyDebitOutcome3.Ok)
			{
				return CashBankExchangeOutcome.Fail(cashAfter, debit.BalanceAfter, economyMoneyDebitOutcome3.BalanceAfter);
			}
			commissionBankBalance = economyMoneyDebitOutcome3.BalanceAfter;
		}
		return CashBankExchangeOutcome.Success(cashAfter, debit.BalanceAfter, commissionBankBalance);
	}

	private static IReadOnlyList<string> BuildGates(int uuid, int bankId, int commissionBankId)
	{
		List<string> list = new List<string>
		{
			EconomyWriteCoordinator.Character(uuid),
			EconomyWriteCoordinator.Bank(bankId)
		};
		if (commissionBankId > 0)
		{
			list.Add(EconomyWriteCoordinator.Bank(commissionBankId));
		}
		return EconomyWriteCoordinator.OrderedKeys(list);
	}

	private static void AssertGates(int uuid, int bankId, int commissionBankId)
	{
		EconomyWriteCoordinator.AssertHeld(EconomyWriteCoordinator.Character(uuid));
		EconomyWriteCoordinator.AssertHeld(EconomyWriteCoordinator.Bank(bankId));
		if (commissionBankId > 0)
		{
			EconomyWriteCoordinator.AssertHeld(EconomyWriteCoordinator.Bank(commissionBankId));
		}
	}

	private static async Task<bool> LockTargets(MySqlConnection connection, MySqlTransaction tx, int uuid, int bankId, int commissionBankId)
	{
		if (!(await EconomyMoneyDebit.TryDebitInTx(connection, tx, "character", uuid, 0L, requireFunds: false).ConfigureAwait(continueOnCapturedContext: false)).Ok)
		{
			return false;
		}
		if (!(await EconomyMoneyDebit.TryDebitInTx(connection, tx, "bank", bankId, 0L, requireFunds: false).ConfigureAwait(continueOnCapturedContext: false)).Ok)
		{
			return false;
		}
		if (commissionBankId > 0 && !(await EconomyMoneyDebit.TryDebitInTx(connection, tx, "bank", commissionBankId, 0L, requireFunds: false).ConfigureAwait(continueOnCapturedContext: false)).Ok)
		{
			return false;
		}
		return true;
	}
}
