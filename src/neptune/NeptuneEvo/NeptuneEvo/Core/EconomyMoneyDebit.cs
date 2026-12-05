using System;
using System.Threading.Tasks;
using MySqlConnector;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Handles;
using Redage.SDK;

namespace NeptuneEvo.Core;

public static class EconomyMoneyDebit
{
	public static async Task<EconomyMoneyDebitOutcome> TryDebitInTx(MySqlConnection connection, MySqlTransaction tx, string targetType, int targetId, long amount, bool requireFunds = true)
	{
		if (connection == null)
		{
			throw new ArgumentNullException("connection");
		}
		if (tx == null)
		{
			throw new ArgumentNullException("tx");
		}
		if (targetType != "character" && targetType != "bank")
		{
			throw new ArgumentException("unknown target type " + targetType, "targetType");
		}
		if (targetId <= 0)
		{
			return EconomyMoneyDebitOutcome.Fail(0L);
		}
		if (amount < 0)
		{
			return EconomyMoneyDebitOutcome.Fail(0L);
		}
		if (amount == 0L)
		{
			long? num = await ReadBalanceForUpdate(connection, tx, targetType, targetId).ConfigureAwait(continueOnCapturedContext: false);
			return num.HasValue ? EconomyMoneyDebitOutcome.Success(num.Value) : EconomyMoneyDebitOutcome.Fail(0L);
		}
		long? locked = await ReadBalanceForUpdate(connection, tx, targetType, targetId).ConfigureAwait(continueOnCapturedContext: false);
		if (!locked.HasValue)
		{
			return EconomyMoneyDebitOutcome.Fail(0L);
		}
		if (requireFunds && locked.Value < amount)
		{
			return EconomyMoneyDebitOutcome.Fail(locked.Value);
		}
		int affected;
		if (targetType == "bank")
		{
			string commandText = (requireFunds ? "UPDATE `money` SET `balance`=`balance`-@a WHERE `id`=@id AND `balance`>=@a" : "UPDATE `money` SET `balance`=GREATEST(0, `balance`-@a) WHERE `id`=@id");
			await using MySqlCommand debit = new MySqlCommand(commandText, connection, tx);
			debit.Parameters.AddWithValue("@a", amount);
			debit.Parameters.AddWithValue("@id", targetId);
			affected = await debit.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
		}
		else
		{
			string commandText2 = (requireFunds ? "UPDATE `characters` SET `money`=`money`-@a WHERE `uuid`=@u AND `money`>=@a" : "UPDATE `characters` SET `money`=GREATEST(0, `money`-@a) WHERE `uuid`=@u");
			await using MySqlCommand debit = new MySqlCommand(commandText2, connection, tx);
			debit.Parameters.AddWithValue("@a", amount);
			debit.Parameters.AddWithValue("@u", targetId);
			affected = await debit.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
		}
		if (affected != 1)
		{
			return EconomyMoneyDebitOutcome.Fail(locked.Value);
		}
		long? num2 = await ReadBalance(connection, tx, targetType, targetId).ConfigureAwait(continueOnCapturedContext: false);
		return num2.HasValue ? EconomyMoneyDebitOutcome.Success(num2.Value) : EconomyMoneyDebitOutcome.Fail(0L);
	}

	public static async Task<EconomyMoneyDebitOutcome> TryCreditInTx(MySqlConnection connection, MySqlTransaction tx, string targetType, int targetId, long amount)
	{
		if (connection == null)
		{
			throw new ArgumentNullException("connection");
		}
		if (tx == null)
		{
			throw new ArgumentNullException("tx");
		}
		if (targetType != "character" && targetType != "bank")
		{
			throw new ArgumentException("unknown target type " + targetType, "targetType");
		}
		if (targetId <= 0)
		{
			return EconomyMoneyDebitOutcome.Fail(0L);
		}
		if (amount < 0)
		{
			return EconomyMoneyDebitOutcome.Fail(0L);
		}
		if (amount == 0L)
		{
			long? num = await ReadBalanceForUpdate(connection, tx, targetType, targetId).ConfigureAwait(continueOnCapturedContext: false);
			return num.HasValue ? EconomyMoneyDebitOutcome.Success(num.Value) : EconomyMoneyDebitOutcome.Fail(0L);
		}
		long? locked = await ReadBalanceForUpdate(connection, tx, targetType, targetId).ConfigureAwait(continueOnCapturedContext: false);
		if (!locked.HasValue)
		{
			return EconomyMoneyDebitOutcome.Fail(0L);
		}
		int affected;
		if (targetType == "bank")
		{
			await using MySqlCommand credit = new MySqlCommand("UPDATE `money` SET `balance`=`balance`+@a WHERE `id`=@id", connection, tx);
			credit.Parameters.AddWithValue("@a", amount);
			credit.Parameters.AddWithValue("@id", targetId);
			affected = await credit.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
		}
		else
		{
			await using MySqlCommand credit = new MySqlCommand("UPDATE `characters` SET `money`=`money`+@a WHERE `uuid`=@u", connection, tx);
			credit.Parameters.AddWithValue("@a", amount);
			credit.Parameters.AddWithValue("@u", targetId);
			affected = await credit.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
		}
		if (affected != 1)
		{
			return EconomyMoneyDebitOutcome.Fail(locked.Value);
		}
		long? num2 = await ReadBalance(connection, tx, targetType, targetId).ConfigureAwait(continueOnCapturedContext: false);
		return num2.HasValue ? EconomyMoneyDebitOutcome.Success(num2.Value) : EconomyMoneyDebitOutcome.Fail(0L);
	}

	private static async Task<long?> ReadBalanceForUpdate(MySqlConnection connection, MySqlTransaction tx, string targetType, int targetId)
	{
		long? result;
		if (targetType == "bank")
		{
			await using (MySqlCommand cmd = new MySqlCommand("SELECT `balance` FROM `money` WHERE `id`=@id LIMIT 1 FOR UPDATE", connection, tx))
			{
				cmd.Parameters.AddWithValue("@id", targetId);
				object obj = await cmd.ExecuteScalarAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
				result = ((obj != null && obj != DBNull.Value) ? new long?(Convert.ToInt64(obj)) : ((long?)null));
			}
			return result;
		}
		await using (MySqlCommand cash = new MySqlCommand("SELECT `money` FROM `characters` WHERE `uuid`=@u LIMIT 1 FOR UPDATE", connection, tx))
		{
			cash.Parameters.AddWithValue("@u", targetId);
			object obj2 = await cash.ExecuteScalarAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			result = ((obj2 != null && obj2 != DBNull.Value) ? new long?(Convert.ToInt64(obj2)) : ((long?)null));
		}
		return result;
	}

	private static async Task<long?> ReadBalance(MySqlConnection connection, MySqlTransaction tx, string targetType, int targetId)
	{
		long? result;
		if (targetType == "bank")
		{
			await using (MySqlCommand cmd = new MySqlCommand("SELECT `balance` FROM `money` WHERE `id`=@id LIMIT 1", connection, tx))
			{
				cmd.Parameters.AddWithValue("@id", targetId);
				object obj = await cmd.ExecuteScalarAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
				result = ((obj != null && obj != DBNull.Value) ? new long?(Convert.ToInt64(obj)) : ((long?)null));
			}
			return result;
		}
		await using (MySqlCommand cash = new MySqlCommand("SELECT `money` FROM `characters` WHERE `uuid`=@u LIMIT 1", connection, tx))
		{
			cash.Parameters.AddWithValue("@u", targetId);
			object obj2 = await cash.ExecuteScalarAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			result = ((obj2 != null && obj2 != DBNull.Value) ? new long?(Convert.ToInt64(obj2)) : ((long?)null));
		}
		return result;
	}

	public static async Task<bool> TryDebitCharacterAsync(ExtPlayer player, string operationKey, string domain, string operationType, long amount, string reason, string? payloadJson = null, EconomyOutboxAction? onApplied = null)
	{
		if (player == null || amount <= 0)
		{
			return false;
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return false;
		}
		try
		{
			return await EconomyGrants.CreditCharacterAsync(operationKey, domain, operationType, characterData.UUID, -amount, reason, payloadJson, requireFunds: true, onApplied).ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (Exception ex)
		{
			EconomyIntegrityDiagnostics.AlertOperational("money_debit_online_exception", "key=" + operationKey + " err=" + ex.GetType().Name);
			return false;
		}
	}

	public static void EnqueueRefund(string sourceOperationKey, string domain, int characterUuid, long amount, string reason)
	{
		if (characterUuid > 0 && amount > 0 && !string.IsNullOrWhiteSpace(sourceOperationKey))
		{
			EconomyGrants.EnqueueCharacterCredit("refund:" + sourceOperationKey, domain, "refund", characterUuid, amount, reason, "{\"source_operation\":\"" + sourceOperationKey + "\"}");
		}
	}
}
