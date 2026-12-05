using System;
using System.Data;
using System.Threading;
using System.Threading.Tasks;
using Database;
using MySqlConnector;
using NeptuneEvo.Core;
using NeptuneEvo.Handles;
using Redage.SDK;
using Redage.SDK.Models;

namespace NeptuneEvo.MoneySystem;

public static class BankTransferStore
{
	private static readonly nLog Log = new nLog("MoneySystem.BankTransferStore");

	public static async Task<(int Type, long Balance)?> LoadAccountSqlAsync(string connectionString, int bankId, CancellationToken cancellationToken = default(CancellationToken))
	{
		if (bankId <= 0)
		{
			return null;
		}
		using CancellationTokenSource budget = SqlExecutionScope.CreateBudget(cancellationToken);
		using (SqlExecutionScope.Enter(budget.Token))
		{
			(int Type, long Balance)? result;
			await using (MySqlConnection connection = new MySqlConnection(connectionString))
			{
				await connection.OpenAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
				(int Type, long Balance)? tuple;
				await using (MySqlTransaction transaction = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, budget.Token).ConfigureAwait(continueOnCapturedContext: false))
				{
					(int Type, long Balance)? account = null;
					await using (MySqlCommand read = new MySqlCommand("SELECT `type`,`balance` FROM `money` WHERE `id`=@id FOR UPDATE", connection, transaction))
					{
						read.Parameters.AddWithValue("@id", bankId);
						await using MySqlDataReader rows = await read.ExecuteReaderAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
						if (await rows.ReadAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false))
						{
							account = (rows.GetInt32(0), rows.GetInt64(1));
						}
					}
					await transaction.CommitAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
					tuple = account;
				}
				result = tuple;
			}
			return result;
		}
	}

	public static async Task<bool> TryDebitAsync(int bankId, long amount, ExtPlayer? syncPlayer = null)
	{
		if (bankId <= 0 || amount <= 0)
		{
			return false;
		}
		try
		{
			return await EconomyWriteCoordinator.RunAsync(new string[1] { EconomyWriteCoordinator.Bank(bankId) }, async () =>
			{
				using (ServerBD db = ServerDb.OpenMain())
				{
					await Bank.SaveHeldAsync(db, bankId).ConfigureAwait(continueOnCapturedContext: false);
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
							BankMoneyOutcome outcome = await DebitInTx(connection, tx, bankId, amount).ConfigureAwait(continueOnCapturedContext: false);
							if (!outcome.Ok)
							{
								await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
								flag = false;
							}
							else
							{
								await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
								Bank.SyncBalanceFromSqlHeld(bankId, outcome.BalanceAfter, syncPlayer ?? Bank.GetOnlinePlayerByBankId(bankId));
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
			Log.Write($"TryDebitAsync Exception: {arg}");
			return false;
		}
	}

	public static async Task<bool> TryCreditAsync(int bankId, long amount, ExtPlayer? syncPlayer = null)
	{
		if (bankId <= 0 || amount <= 0)
		{
			return false;
		}
		try
		{
			return await EconomyWriteCoordinator.RunAsync(new string[1] { EconomyWriteCoordinator.Bank(bankId) }, async () =>
			{
				using (ServerBD db = ServerDb.OpenMain())
				{
					await Bank.SaveHeldAsync(db, bankId).ConfigureAwait(continueOnCapturedContext: false);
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
							BankMoneyOutcome outcome = await CreditInTx(connection, tx, bankId, amount).ConfigureAwait(continueOnCapturedContext: false);
							if (!outcome.Ok)
							{
								await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
								flag = false;
							}
							else
							{
								await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
								Bank.SyncBalanceFromSqlHeld(bankId, outcome.BalanceAfter, syncPlayer ?? Bank.GetOnlinePlayerByBankId(bankId));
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
			Log.Write($"TryCreditAsync Exception: {arg}");
			return false;
		}
	}

	public static async Task<bool> TryTransferAsync(int fromBankId, int toBankId, long amount, long commission = 0L, ExtPlayer? syncSender = null)
	{
		if (fromBankId <= 0 || toBankId <= 0 || fromBankId == toBankId || amount <= 0 || commission < 0)
		{
			return false;
		}
		try
		{
			return await EconomyWriteCoordinator.RunAsync(new string[2]
			{
				EconomyWriteCoordinator.Bank(Math.Min(fromBankId, toBankId)),
				EconomyWriteCoordinator.Bank(Math.Max(fromBankId, toBankId))
			}, async () =>
			{
				using (ServerBD db = ServerDb.OpenMain())
				{
					await Bank.SaveHeldAsync(db, fromBankId).ConfigureAwait(continueOnCapturedContext: false);
					await Bank.SaveHeldAsync(db, toBankId).ConfigureAwait(continueOnCapturedContext: false);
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
							BankPeerTransferOutcome outcome = await TransferInTx(connection, tx, fromBankId, toBankId, amount, commission).ConfigureAwait(continueOnCapturedContext: false);
							if (!outcome.Ok)
							{
								await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
								flag = false;
							}
							else
							{
								await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
								Bank.SyncBalanceFromSqlHeld(fromBankId, outcome.FromBalanceAfter, syncSender ?? Bank.GetOnlinePlayerByBankId(fromBankId));
								Bank.SyncBalanceFromSqlHeld(toBankId, outcome.ToBalanceAfter, Bank.GetOnlinePlayerByBankId(toBankId));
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
			Log.Write($"TryTransferAsync Exception: {arg}");
			return false;
		}
	}

	public static async Task<BankMoneyOutcome> DebitInTx(MySqlConnection connection, MySqlTransaction tx, int bankId, long amount)
	{
		if (connection == null)
		{
			throw new ArgumentNullException("connection");
		}
		if (tx == null)
		{
			throw new ArgumentNullException("tx");
		}
		if (bankId <= 0 || amount <= 0)
		{
			return BankMoneyOutcome.Fail(0L);
		}
		EconomyWriteCoordinator.AssertHeld(EconomyWriteCoordinator.Bank(bankId));
		EconomyMoneyDebitOutcome economyMoneyDebitOutcome = await EconomyMoneyDebit.TryDebitInTx(connection, tx, "bank", bankId, amount).ConfigureAwait(continueOnCapturedContext: false);
		return economyMoneyDebitOutcome.Ok ? BankMoneyOutcome.Success(economyMoneyDebitOutcome.BalanceAfter) : BankMoneyOutcome.Fail(economyMoneyDebitOutcome.BalanceAfter);
	}

	public static async Task<BankMoneyOutcome> CreditInTx(MySqlConnection connection, MySqlTransaction tx, int bankId, long amount)
	{
		if (connection == null)
		{
			throw new ArgumentNullException("connection");
		}
		if (tx == null)
		{
			throw new ArgumentNullException("tx");
		}
		if (bankId <= 0 || amount <= 0)
		{
			return BankMoneyOutcome.Fail(0L);
		}
		EconomyWriteCoordinator.AssertHeld(EconomyWriteCoordinator.Bank(bankId));
		EconomyMoneyDebitOutcome economyMoneyDebitOutcome = await EconomyMoneyDebit.TryCreditInTx(connection, tx, "bank", bankId, amount).ConfigureAwait(continueOnCapturedContext: false);
		return economyMoneyDebitOutcome.Ok ? BankMoneyOutcome.Success(economyMoneyDebitOutcome.BalanceAfter) : BankMoneyOutcome.Fail(economyMoneyDebitOutcome.BalanceAfter);
	}

	public static async Task<BankPeerTransferOutcome> TransferInTx(MySqlConnection connection, MySqlTransaction tx, int fromBankId, int toBankId, long amount, long commission = 0L)
	{
		if (connection == null)
		{
			throw new ArgumentNullException("connection");
		}
		if (tx == null)
		{
			throw new ArgumentNullException("tx");
		}
		if (fromBankId <= 0 || toBankId <= 0 || fromBankId == toBankId || amount <= 0 || commission < 0)
		{
			return BankPeerTransferOutcome.Fail(0L, 0L);
		}
		int num = Math.Min(fromBankId, toBankId);
		int second = Math.Max(fromBankId, toBankId);
		EconomyWriteCoordinator.AssertHeld(EconomyWriteCoordinator.Bank(num), EconomyWriteCoordinator.Bank(second));
		if (!(await EconomyMoneyDebit.TryDebitInTx(connection, tx, "bank", num, 0L, requireFunds: false).ConfigureAwait(continueOnCapturedContext: false)).Ok)
		{
			return BankPeerTransferOutcome.Fail(0L, 0L);
		}
		if (!(await EconomyMoneyDebit.TryDebitInTx(connection, tx, "bank", second, 0L, requireFunds: false).ConfigureAwait(continueOnCapturedContext: false)).Ok)
		{
			return BankPeerTransferOutcome.Fail(0L, 0L);
		}
		long amount2 = checked(amount + commission);
		EconomyMoneyDebitOutcome debit = await EconomyMoneyDebit.TryDebitInTx(connection, tx, "bank", fromBankId, amount2).ConfigureAwait(continueOnCapturedContext: false);
		if (!debit.Ok)
		{
			return BankPeerTransferOutcome.Fail(debit.BalanceAfter, 0L);
		}
		EconomyMoneyDebitOutcome economyMoneyDebitOutcome = await EconomyMoneyDebit.TryCreditInTx(connection, tx, "bank", toBankId, amount).ConfigureAwait(continueOnCapturedContext: false);
		if (!economyMoneyDebitOutcome.Ok)
		{
			return BankPeerTransferOutcome.Fail(debit.BalanceAfter, economyMoneyDebitOutcome.BalanceAfter);
		}
		return BankPeerTransferOutcome.Success(debit.BalanceAfter, economyMoneyDebitOutcome.BalanceAfter);
	}
}
