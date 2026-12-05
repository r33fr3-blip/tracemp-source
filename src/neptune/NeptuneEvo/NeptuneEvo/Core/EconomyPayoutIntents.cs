using System;
using System.Threading.Tasks;
using MySqlConnector;
using Redage.SDK;

namespace NeptuneEvo.Core;

public static class EconomyPayoutIntents
{
	public const string StatusPending = "pending";

	public const string StatusApplied = "applied";

	public const string StatusRejected = "rejected";

	public const string StatusFailed = "failed";

	public const string StatusDead = "dead";

	public const string StatusCancelledByWipe = "cancelled_by_wipe";

	public const string TargetCharacter = "character";

	public const string TargetBank = "bank";

	public const string TargetAccount = "account";

	public const string CurrencyCash = "cash";

	public const string CurrencyBank = "bank";

	public const string CurrencyTraceCoins = "TraceCoins";

	public const string CurrencyRubleCoins = "RubleCoins";

	public static async Task<EconomyPayoutIntentRow?> EnsureInTransaction(MySqlConnection conn, MySqlTransaction tx, string intentKey, string domain, string operationType, string targetType, int targetId, long amount, string currency, string? payloadJson, string reason = "", bool requireFunds = false, EconomyOutboxAction? onApplied = null)
	{
		if (string.IsNullOrWhiteSpace(intentKey))
		{
			throw new ArgumentException("intentKey required", "intentKey");
		}
		if (string.IsNullOrWhiteSpace(domain))
		{
			throw new ArgumentException("domain required", "domain");
		}
		if (string.IsNullOrWhiteSpace(operationType))
		{
			throw new ArgumentException("operationType required", "operationType");
		}
		if (targetId <= 0)
		{
			return null;
		}
		EconomyPayoutIntentRow economyPayoutIntentRow = await ReadByKeyInTx(conn, tx, intentKey).ConfigureAwait(continueOnCapturedContext: false);
		if (economyPayoutIntentRow == null)
		{
			if (!(await EconomyLedger.EnqueueInTransaction(conn, tx, intentKey, targetType, targetId, amount, reason, requireFunds, onApplied, null, currency).ConfigureAwait(continueOnCapturedContext: false)))
			{
				return null;
			}
			economyPayoutIntentRow = await ReadByKeyInTx(conn, tx, intentKey).ConfigureAwait(continueOnCapturedContext: false);
			if (economyPayoutIntentRow == null)
			{
				return null;
			}
		}
		else if (!string.Equals(economyPayoutIntentRow.TargetType, targetType, StringComparison.Ordinal) || economyPayoutIntentRow.TargetId != targetId || economyPayoutIntentRow.Amount != amount || !string.Equals(economyPayoutIntentRow.Currency, currency, StringComparison.Ordinal))
		{
			EconomyIntegrityDiagnostics.AlertImpossible("economy_payout_intent_payload_mismatch", $"entry={economyPayoutIntentRow.Id}");
			return null;
		}
		economyPayoutIntentRow.Domain = domain;
		economyPayoutIntentRow.OperationType = operationType;
		return economyPayoutIntentRow;
	}

	private static async Task<EconomyPayoutIntentRow?> ReadByKeyInTx(MySqlConnection conn, MySqlTransaction tx, string intentKey)
	{
		EconomyPayoutIntentRow result;
		await using (MySqlCommand cmd = new MySqlCommand("SELECT `id`,`entry_key`,`target_type`,`target_id`,`amount`,`currency`,`payload_hash`,`payload_json`,`status` FROM `economy_ledger` WHERE `entry_key`=@k LIMIT 1 FOR UPDATE", conn, tx))
		{
			cmd.Parameters.AddWithValue("@k", intentKey);
			EconomyPayoutIntentRow economyPayoutIntentRow;
			await using (MySqlDataReader reader = await cmd.ExecuteReaderAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
			{
				economyPayoutIntentRow = ((await reader.ReadAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false)) ? new EconomyPayoutIntentRow
				{
					Id = reader.GetUInt64(0),
					IntentKey = reader.GetString(1),
					TargetType = reader.GetString(2),
					TargetId = reader.GetInt32(3),
					Amount = reader.GetInt64(4),
					Currency = reader.GetString(5),
					PayloadHash = (reader.IsDBNull(6) ? "" : reader.GetString(6)),
					PayloadJson = (reader.IsDBNull(7) ? null : reader.GetString(7)),
					Status = reader.GetString(8)
				} : null);
			}
			result = economyPayoutIntentRow;
		}
		return result;
	}
}
