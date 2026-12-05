using System;
using System.Data;
using System.Threading;
using System.Threading.Tasks;
using MySqlConnector;
using NeptuneEvo.Chars;
using NeptuneEvo.Handles;
using Redage.SDK;
using Redage.SDK.Models;

namespace NeptuneEvo.Core;

public static class AccountCurrencyEngine
{
	public static async Task<bool> TryApplyAsync(string operationKey, string domain, string operationType, int accountId, AccountCurrency currency, int delta, string? payloadJson = null, CancellationToken cancellationToken = default(CancellationToken))
	{
		using CancellationTokenSource budget = SqlExecutionScope.CreateBudget(cancellationToken);
		using (SqlExecutionScope.Enter(budget.Token))
		{
			budget.Token.ThrowIfCancellationRequested();
			if (delta == 0)
			{
				return true;
			}
			if (accountId <= 0 || string.IsNullOrWhiteSpace(operationKey))
			{
				return false;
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
						if (!(await TryApplyInTxAsync(connection, tx, operationKey, domain, operationType, accountId, currency, delta, payloadJson).ConfigureAwait(continueOnCapturedContext: false)))
						{
							await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
							flag = false;
						}
						else
						{
							await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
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
		}
	}

	public static async Task<bool> TryApplyInTxAsync(MySqlConnection connection, MySqlTransaction tx, string operationKey, string domain, string operationType, int accountId, AccountCurrency currency, int delta, string? payloadJson = null)
	{
		if (delta == 0)
		{
			return true;
		}
		if (accountId <= 0 || string.IsNullOrWhiteSpace(operationKey))
		{
			return false;
		}
		string column = ColumnName(currency);
		string currencyName = column;
		EconomyOpRow op = await EconomyOps.EnsureInTransaction(connection, tx, operationKey, domain, operationType, payloadJson).ConfigureAwait(continueOnCapturedContext: false);
		if (op == null)
		{
			return false;
		}
		if (op.Status == "completed")
		{
			return true;
		}
		string entryKey = EconomyLedger.ClaimKey(operationKey + ":" + currencyName);
		string a = await EconomyLedger.ReadStatusForUpdateInTx(connection, tx, entryKey).ConfigureAwait(continueOnCapturedContext: false);
		if (string.Equals(a, "applied", StringComparison.Ordinal))
		{
			return await EconomyOps.MarkStatusInTransaction(connection, tx, op.Id, op.Status, "completed").ConfigureAwait(continueOnCapturedContext: false);
		}
		if (!string.Equals(a, "missing", StringComparison.Ordinal))
		{
			return false;
		}
		await using (MySqlCommand lockCmd = new MySqlCommand("SELECT `" + column + "` FROM `accounts` WHERE `id`=@id FOR UPDATE", connection, tx))
		{
			lockCmd.Parameters.AddWithValue("@id", accountId);
			object obj = await lockCmd.ExecuteScalarAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			if (obj == null || obj == DBNull.Value)
			{
				return false;
			}
		}
		if (delta > 0)
		{
			await using MySqlCommand lockCmd = new MySqlCommand("UPDATE `accounts` SET `" + column + "`=IF(`" + column + "`>@max-@d,@max,`" + column + "`+@d) WHERE `id`=@id", connection, tx);
			lockCmd.Parameters.AddWithValue("@d", delta);
			lockCmd.Parameters.AddWithValue("@max", int.MaxValue);
			lockCmd.Parameters.AddWithValue("@id", accountId);
			if (await lockCmd.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false) < 1)
			{
				return false;
			}
		}
		else
		{
			int num = -delta;
			await using MySqlCommand lockCmd = new MySqlCommand("UPDATE `accounts` SET `" + column + "`=`" + column + "`-@n WHERE `id`=@id AND `" + column + "`>=@n", connection, tx);
			lockCmd.Parameters.AddWithValue("@n", num);
			lockCmd.Parameters.AddWithValue("@id", accountId);
			if (await lockCmd.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false) < 1)
			{
				return false;
			}
		}
		if (!(await EconomyLedger.TryClaimAppliedInTransaction(connection, tx, entryKey, op.Id, "account", accountId, delta, currencyName, domain, payloadJson).ConfigureAwait(continueOnCapturedContext: false)))
		{
			return false;
		}
		return await EconomyOps.MarkStatusInTransaction(connection, tx, op.Id, op.Status, "completed").ConfigureAwait(continueOnCapturedContext: false);
	}

	public static bool SyncOnlineFromDb(ExtPlayer? onlinePlayer, AccountCurrency currency)
	{
		if (onlinePlayer == null)
		{
			return false;
		}
		return currency switch
		{
			AccountCurrency.TraceCoins => UpdateData.SyncTraceCoinsFromDb(onlinePlayer), 
			AccountCurrency.RubleCoins => UpdateData.SyncRubleCoinsFromDb(onlinePlayer), 
			_ => false, 
		};
	}

	private static string ColumnName(AccountCurrency currency)
	{
		return currency switch
		{
			AccountCurrency.TraceCoins => "TraceCoins", 
			AccountCurrency.RubleCoins => "RubleCoins", 
			_ => throw new ArgumentOutOfRangeException("currency", currency, null), 
		};
	}
}
