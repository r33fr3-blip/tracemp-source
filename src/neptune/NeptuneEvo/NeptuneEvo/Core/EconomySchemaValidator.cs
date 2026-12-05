using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using MySqlConnector;
using Redage.SDK;

namespace NeptuneEvo.Core;

public static class EconomySchemaValidator
{
	private static readonly nLog Log = new nLog("Core.EconomySchema");

	private static readonly (string Table, string[] Columns)[] Required = new (string, string[])[18]
	{
		("economy_ops", new string[32]
		{
			"op_key", "domain", "op_type", "status", "active_key", "actor_uuid", "peer_uuid", "external_id", "revision", "payload_hash",
			"payload_json", "result_json", "action_token_hash", "token_expires_at", "token_consumed_at", "confirm_attempts", "attempts", "lease_owner", "lease_until", "next_attempt_at",
			"terminal_reason", "last_error", "cancel_reason", "created_at", "updated_at", "expires_at", "committed_at", "completed_at", "cancelled_at", "expired_at",
			"trade_actor_lock", "trade_peer_lock"
		}),
		("economy_effects", new string[15]
		{
			"op_id", "effect_type", "effect_key", "payload_hash", "payload_json", "asset_ref", "status", "attempts", "lease_owner", "lease_until",
			"next_attempt_at", "last_error", "created_at", "claimed_at", "applied_at"
		}),
		("economy_ledger", new string[19]
		{
			"entry_key", "op_id", "target_type", "target_id", "amount", "currency", "require_funds", "reason", "success_effect_key", "success_payload_json",
			"reject_effect_key", "reject_payload_json", "payload_hash", "payload_json", "status", "attempts", "last_error", "created_at", "applied_at"
		}),
		("economy_domain_acks", new string[7] { "ack_key", "domain", "status", "payload_json", "last_error", "created_at", "applied_at" }),
		("item_drops", new string[16]
		{
			"item_sql_id", "active_item_sql_id", "item_id", "item_count", "item_data", "pos_x", "pos_y", "pos_z", "dimension", "dropped_by_uuid",
			"row_version", "status", "created_at", "updated_at", "expires_at", "picked_at"
		}),
		("e-dev_marketplace-profiles", new string[2] { "next_storage_expiry_at", "storage_version" }),
		("e-dev_marketplace-items", new string[3] { "row_version", "active_purchase_id", "listing_operation_key" }),
		("e-dev_marketplace-auction", new string[6] { "next_bet_seq", "settlement_status", "settlement_version", "settlement_key", "settlement_payload_json", "settlement_error" }),
		("fort_material_points", new string[8] { "point_id", "session_key", "remaining", "actor", "capture_uuid", "capture_until", "captured", "refresh_at" }),
		("fort_material_attacks", new string[3] { "actor", "raid_date", "attacks" }),
		("fort_material_radio", new string[2] { "id", "disabled_until" }),
		("fraction_supply_requests", new string[2] { "delivered_amount", "seized_amount" }),
		("houses", new string[2] { "id", "owner_uuid" }),
		("businesses", new string[2] { "id", "owner_uuid" }),
		("atms", new string[2] { "id", "owner_uuid" }),
		("vehicles", new string[2] { "auto_id", "owner_uuid" }),
		("items_data", new string[5] { "auto_id", "data_id", "location", "slotId", "row_version" }),
		("phonemessage", new string[10] { "autoId", "fromUuid", "fromPhone", "toUuid", "toPhone", "date", "type", "text", "fromStatus", "toStatus" })
	};

	private static readonly (string Table, string Column, string[] Values)[] RequiredEnumValues = new (string, string, string[])[5]
	{
		("economy_ops", "status", new string[5] { "prize_pending", "prize_claimed", "prize_sold", "prize_dead", "closed" }),
		("economy_ledger", "status", new string[5] { "pending", "applied", "rejected", "orphaned", "cancelled_by_wipe" }),
		("economy_effects", "status", new string[6] { "pending", "claimed", "running", "applied", "failed", "dead" }),
		("economy_ledger", "currency", new string[4] { "cash", "bank", "TraceCoins", "RubleCoins" }),
		("e-dev_marketplace-auction", "settlement_status", new string[4] { "active", "settling", "completed", "cancelled" })
	};

	private static readonly (string Table, string IndexName, bool Unique, string[] Columns)[] RequiredIndexes = new (string, string, bool, string[])[9]
	{
		("economy_ops", "uq_economy_ops_key", true, new string[1] { "op_key" }),
		("economy_ops", "uq_economy_ops_trade_actor_lock", true, new string[1] { "trade_actor_lock" }),
		("economy_ops", "uq_economy_ops_trade_peer_lock", true, new string[1] { "trade_peer_lock" }),
		("economy_ops", "idx_economy_ops_due", false, new string[3] { "status", "next_attempt_at", "id" }),
		("economy_effects", "uq_economy_effects_key", true, new string[1] { "effect_key" }),
		("economy_effects", "idx_economy_effects_due", false, new string[3] { "status", "next_attempt_at", "id" }),
		("economy_ledger", "uq_economy_ledger_key", true, new string[1] { "entry_key" }),
		("item_drops", "uq_item_drops_active_sql_id", true, new string[1] { "active_item_sql_id" }),
		("items_data", "uq_items_data_slot", true, new string[3] { "data_id", "location", "slotId" })
	};

	public static async Task<(bool Ok, string Details)> ValidateAsync()
	{
		List<string> missing = new List<string>();
		(string Table, string[] Columns)[] required = Required;
		for (int i = 0; i < required.Length; i++)
		{
			var (table, columns) = required[i];
			try
			{
				await RequireColumns(table, columns).ConfigureAwait(continueOnCapturedContext: false);
			}
			catch (Exception ex)
			{
				missing.Add(ex.Message);
			}
		}
		(string Table, string Column, string[] Values)[] requiredEnumValues = RequiredEnumValues;
		for (int i = 0; i < requiredEnumValues.Length; i++)
		{
			var (table2, column, values) = requiredEnumValues[i];
			try
			{
				await RequireEnumValues(table2, column, values).ConfigureAwait(continueOnCapturedContext: false);
			}
			catch (Exception ex2)
			{
				missing.Add(ex2.Message);
			}
		}
		string[] array = new string[2] { "items_data", "item_drops" };
		foreach (string table3 in array)
		{
			try
			{
				await RequireTextCapacity(table3, "item_data", 2048).ConfigureAwait(continueOnCapturedContext: false);
			}
			catch (Exception ex3)
			{
				missing.Add(ex3.Message);
			}
		}
		try
		{
			await RequireIntNotNull("e-dev_marketplace-auction", "type").ConfigureAwait(continueOnCapturedContext: false);
			await RequireBigInt("e-dev_marketplace-auction", "cost").ConfigureAwait(continueOnCapturedContext: false);
			await RequireBigInt("e-dev_marketplace-auction", "betStep").ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (Exception ex4)
		{
			missing.Add(ex4.Message);
		}
		(string Table, string IndexName, bool Unique, string[] Columns)[] requiredIndexes = RequiredIndexes;
		for (int i = 0; i < requiredIndexes.Length; i++)
		{
			var (table4, indexName, unique, columns2) = requiredIndexes[i];
			try
			{
				await RequireIndex(table4, indexName, unique, columns2).ConfigureAwait(continueOnCapturedContext: false);
			}
			catch (Exception ex5)
			{
				missing.Add(ex5.Message);
			}
		}
		try
		{
			await RequireAutoIncrement("items_data", "auto_id", includeDrops: true).ConfigureAwait(continueOnCapturedContext: false);
			await RequireAutoIncrement("phonemessage", "autoId").ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (Exception ex6)
		{
			missing.Add(ex6.Message);
		}
		try
		{
			await RequireZeroLegacyDropRows().ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (Exception ex7)
		{
			missing.Add(ex7.Message);
		}
		if (missing.Count == 0)
		{
			return (Ok: true, Details: string.Empty);
		}
		return (Ok: false, Details: string.Join("; ", missing));
	}

	public static async Task ValidateOrThrowAsync()
	{
		var (flag, text) = await ValidateAsync().ConfigureAwait(continueOnCapturedContext: false);
		if (flag)
		{
			return;
		}
		Log.Write("Economy schema mismatch: " + text, nLog.Type.Error);
		throw new InvalidOperationException("Economy schema mismatch: " + text);
	}

	private static async Task RequireTextCapacity(string table, string column, int minimumLength)
	{
		using MySqlCommand cmd = new MySqlCommand("SELECT `CHARACTER_MAXIMUM_LENGTH` FROM `information_schema`.`COLUMNS` WHERE `TABLE_SCHEMA`=DATABASE() AND `TABLE_NAME`=@t AND `COLUMN_NAME`=@c LIMIT 1");
		cmd.Parameters.AddWithValue("@t", table);
		cmd.Parameters.AddWithValue("@c", column);
		using DataTable dataTable = await MySQL.QueryReadAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
		long num = ((dataTable != null && dataTable.Rows.Count > 0 && dataTable.Rows[0][0] != DBNull.Value) ? Convert.ToInt64(dataTable.Rows[0][0]) : 0);
		if (num < minimumLength)
		{
			throw new InvalidOperationException($"table `{table}` column `{column}` must hold at least {minimumLength} characters, got {num}; apply 20261015_item_payload_capacity.sql");
		}
	}

	private static async Task RequireBigInt(string table, string column)
	{
		using MySqlCommand cmd = new MySqlCommand("SELECT `DATA_TYPE` FROM `information_schema`.`COLUMNS` WHERE `TABLE_SCHEMA`=DATABASE() AND `TABLE_NAME`=@t AND `COLUMN_NAME`=@c LIMIT 1");
		cmd.Parameters.AddWithValue("@t", table);
		cmd.Parameters.AddWithValue("@c", column);
		using DataTable dataTable = await MySQL.QueryReadAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
		string text = ((dataTable == null || dataTable.Rows.Count <= 0) ? "" : (dataTable.Rows[0][0]?.ToString() ?? ""));
		if (!string.Equals(text, "bigint", StringComparison.OrdinalIgnoreCase))
		{
			throw new InvalidOperationException("table `" + table + "` column `" + column + "` must be BIGINT, got " + text);
		}
	}

	private static async Task RequireIntNotNull(string table, string column)
	{
		using MySqlCommand cmd = new MySqlCommand("SELECT `DATA_TYPE`,`IS_NULLABLE` FROM `information_schema`.`COLUMNS` WHERE `TABLE_SCHEMA`=DATABASE() AND `TABLE_NAME`=@t AND `COLUMN_NAME`=@c LIMIT 1");
		cmd.Parameters.AddWithValue("@t", table);
		cmd.Parameters.AddWithValue("@c", column);
		using DataTable dataTable = await MySQL.QueryReadAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
		string text = ((dataTable == null || dataTable.Rows.Count <= 0) ? "" : (dataTable.Rows[0][0]?.ToString() ?? ""));
		string text2 = ((dataTable == null || dataTable.Rows.Count <= 0) ? "" : (dataTable.Rows[0][1]?.ToString() ?? ""));
		if (!string.Equals(text, "int", StringComparison.OrdinalIgnoreCase) || !string.Equals(text2, "NO", StringComparison.OrdinalIgnoreCase))
		{
			throw new InvalidOperationException("table `" + table + "` column `" + column + "` must be INT NOT NULL, got " + text + " nullable=" + text2);
		}
	}

	private static async Task RequireEnumValues(string table, string column, params string[] values)
	{
		using MySqlCommand cmd = new MySqlCommand("SELECT `COLUMN_TYPE` FROM `information_schema`.`COLUMNS` WHERE `TABLE_SCHEMA`=DATABASE() AND `TABLE_NAME`=@t AND `COLUMN_NAME`=@c LIMIT 1");
		cmd.Parameters.AddWithValue("@t", table);
		cmd.Parameters.AddWithValue("@c", column);
		using DataTable dataTable = await MySQL.QueryReadAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
		string columnType = ((dataTable == null || dataTable.Rows.Count <= 0) ? "" : (dataTable.Rows[0][0]?.ToString() ?? ""));
		if (columnType.Length == 0)
		{
			throw new InvalidOperationException("table `" + table + "` column `" + column + "` not found");
		}
		string[] array = values.Where((string v) => columnType.IndexOf("'" + v + "'", StringComparison.OrdinalIgnoreCase) < 0).ToArray();
		if (array.Length != 0)
		{
			throw new InvalidOperationException("table `" + table + "` column `" + column + "` missing enum values [" + string.Join(", ", array) + "]: " + columnType);
		}
	}

	private static async Task RequireIndex(string table, string indexName, bool unique, params string[] columns)
	{
		using MySqlCommand cmd = new MySqlCommand("SELECT `COLUMN_NAME`,`SEQ_IN_INDEX`,`NON_UNIQUE` FROM `information_schema`.`STATISTICS` WHERE `TABLE_SCHEMA`=DATABASE() AND `TABLE_NAME`=@t AND `INDEX_NAME`=@i ORDER BY `SEQ_IN_INDEX` ASC");
		cmd.Parameters.AddWithValue("@t", table);
		cmd.Parameters.AddWithValue("@i", indexName);
		using DataTable dataTable = await MySQL.QueryReadAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
		if (dataTable == null || dataTable.Rows.Count == 0)
		{
			throw new InvalidOperationException("table `" + table + "` missing index `" + indexName + "`");
		}
		DataRow[] array = (from DataRow r in dataTable.Rows
			orderby Convert.ToInt32(r["SEQ_IN_INDEX"])
			select r).ToArray();
		string[] array2 = array.Select((DataRow r) => r["COLUMN_NAME"]?.ToString() ?? "").ToArray();
		if (array2.Length != columns.Length || !columns.SequenceEqual(array2, StringComparer.OrdinalIgnoreCase))
		{
			throw new InvalidOperationException("table `" + table + "` index `" + indexName + "` expected exact columns [" + string.Join(", ", columns) + "] got [" + string.Join(", ", array2) + "]");
		}
		bool flag = Convert.ToInt32(array[0]["NON_UNIQUE"]) == 0;
		if (flag != unique)
		{
			throw new InvalidOperationException($"table `{table}` index `{indexName}` expected unique={unique} got unique={flag}");
		}
	}

	private static async Task RequireColumns(string table, params string[] columns)
	{
		string text = string.Join(", ", Array.ConvertAll(columns, (string c) => "`" + c + "`"));
		using MySqlCommand cmd = new MySqlCommand("SELECT " + text + " FROM `" + table + "` LIMIT 0");
		try
		{
			using (await MySQL.QueryReadAsync(cmd).ConfigureAwait(continueOnCapturedContext: false))
			{
			}
		}
		catch (Exception ex)
		{
			throw new InvalidOperationException("table `" + table + "` missing required columns [" + string.Join(", ", columns) + "]: " + ex.Message);
		}
	}

	private static async Task RequireAutoIncrement(string table, string column, bool includeDrops = false)
	{
		using (MySqlCommand extraCmd = new MySqlCommand("SELECT `EXTRA` FROM `information_schema`.`COLUMNS` WHERE `TABLE_SCHEMA`=DATABASE() AND `TABLE_NAME`='" + table + "' AND `COLUMN_NAME`='" + column + "' LIMIT 1"))
		{
			using DataTable dataTable = await MySQL.QueryReadAsync(extraCmd).ConfigureAwait(continueOnCapturedContext: false);
			if (((dataTable == null || dataTable.Rows.Count <= 0) ? "" : (dataTable.Rows[0][0]?.ToString() ?? "")).IndexOf("auto_increment", StringComparison.OrdinalIgnoreCase) < 0)
			{
				throw new InvalidOperationException(table + "." + column + " must be AUTO_INCREMENT");
			}
		}
		using MySqlCommand cmd = new MySqlCommand("SELECT t.`AUTO_INCREMENT`, GREATEST(COALESCE((SELECT MAX(`" + column + "`) FROM `" + table + "`), 0), " + (includeDrops ? "COALESCE((SELECT MAX(`item_sql_id`) FROM `item_drops`), 0)" : "0") + ") AS `max_auto_id` FROM `information_schema`.`TABLES` t WHERE t.`TABLE_SCHEMA`=DATABASE() AND t.`TABLE_NAME`='" + table + "' LIMIT 1");
		using DataTable dataTable2 = await MySQL.QueryReadAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
		if (dataTable2 == null || dataTable2.Rows.Count == 0 || dataTable2.Rows[0]["AUTO_INCREMENT"] == DBNull.Value)
		{
			throw new InvalidOperationException(table + " AUTO_INCREMENT metadata missing");
		}
		ulong num = Convert.ToUInt64(dataTable2.Rows[0]["AUTO_INCREMENT"]);
		ulong num2 = Convert.ToUInt64(dataTable2.Rows[0]["max_auto_id"]);
		if (num <= num2)
		{
			throw new InvalidOperationException($"{table}.AUTO_INCREMENT={num} must be > maximum persisted identity={num2}");
		}
	}

	private static async Task RequireZeroLegacyDropRows()
	{
		using MySqlCommand cmd = new MySqlCommand("SELECT COUNT(*) FROM `items_data` WHERE `data_id`='drop'");
		using DataTable dataTable = await MySQL.QueryReadAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
		if (dataTable == null || dataTable.Rows.Count == 0)
		{
			throw new InvalidOperationException("unable to count legacy items_data drop rows");
		}
		long num = Convert.ToInt64(dataTable.Rows[0][0]);
		if (num != 0L)
		{
			throw new InvalidOperationException($"legacy items_data data_id='drop' rows still present: {num}");
		}
	}
}
