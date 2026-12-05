using System;
using System.Threading.Tasks;
using MySqlConnector;
using Newtonsoft.Json;
using Redage.SDK;
using Redage.SDK.Models;

namespace NeptuneEvo.Events.HeliCrash;

internal static class HeliCrashStore
{
	private static async Task<MySqlConnection> ConnectAsync()
	{
		MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
		MySqlConnection connection = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase));
		await connection.OpenAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
		return connection;
	}

	public static async Task InitializeAsync()
	{
		await using MySqlConnection connection = await ConnectAsync().ConfigureAwait(continueOnCapturedContext: false);
		using MySqlCommand command = new MySqlCommand("CREATE TABLE IF NOT EXISTS helicrash_events (event_key VARCHAR(96) NOT NULL PRIMARY KEY, payload LONGTEXT NOT NULL, opened_mask INT NOT NULL DEFAULT 0, claimed_mask INT NOT NULL DEFAULT 0, ends_at DATETIME NOT NULL, complete TINYINT NOT NULL DEFAULT 0, INDEX active_events(complete,ends_at)) ENGINE=InnoDB", connection);
		await command.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static async Task<HeliCrashPlan?> ReadAsync(string? key = null)
	{
		HeliCrashPlan result;
		await using (MySqlConnection connection = await ConnectAsync().ConfigureAwait(continueOnCapturedContext: false))
		{
			using MySqlCommand command = new MySqlCommand((key == null) ? "SELECT payload,opened_mask,claimed_mask,complete FROM helicrash_events WHERE complete=0 AND ends_at>UTC_TIMESTAMP() ORDER BY ends_at DESC LIMIT 1" : "SELECT payload,opened_mask,claimed_mask,complete FROM helicrash_events WHERE event_key=@key", connection);
			if (key != null)
			{
				command.Parameters.AddWithValue("@key", key);
			}
			using MySqlDataReader reader = await command.ExecuteReaderAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			if (!(await reader.ReadAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false)))
			{
				result = null;
			}
			else
			{
				HeliCrashPlan heliCrashPlan = JsonConvert.DeserializeObject<HeliCrashPlan>(reader.GetString(0));
				if (heliCrashPlan == null)
				{
					result = null;
				}
				else
				{
					heliCrashPlan.Opened = reader.GetInt32(1);
					heliCrashPlan.Claimed = reader.GetInt32(2);
					heliCrashPlan.Complete = reader.GetBoolean(3);
					result = heliCrashPlan;
				}
			}
		}
		return result;
	}

	public static async Task<HeliCrashPlan> CreateAsync(HeliCrashPlan plan)
	{
		HeliCrashPlan result;
		await using (MySqlConnection connection = await ConnectAsync().ConfigureAwait(continueOnCapturedContext: false))
		{
			using MySqlCommand command = new MySqlCommand("INSERT IGNORE INTO helicrash_events(event_key,payload,ends_at) VALUES(@key,@payload,@end)", connection);
			command.Parameters.AddWithValue("@key", plan.Key);
			command.Parameters.AddWithValue("@payload", JsonConvert.SerializeObject(plan));
			command.Parameters.AddWithValue("@end", plan.EndsAt);
			await command.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			result = (await ReadAsync(plan.Key).ConfigureAwait(continueOnCapturedContext: false)) ?? throw new InvalidOperationException("HeliCrash state missing after insert");
		}
		return result;
	}

	public static async Task<bool> MarkAsync(MySqlConnection connection, MySqlTransaction tx, string key, int bit, bool claim)
	{
		string commandText = (claim ? "UPDATE helicrash_events SET claimed_mask=claimed_mask|@bit WHERE event_key=@key AND complete=0 AND ends_at>UTC_TIMESTAMP() AND (opened_mask&@bit)<>0 AND (claimed_mask&@bit)=0" : "UPDATE helicrash_events SET opened_mask=opened_mask|@bit WHERE event_key=@key AND complete=0 AND ends_at>UTC_TIMESTAMP() AND (opened_mask&@bit)=0");
		using MySqlCommand command = new MySqlCommand(commandText, connection, tx);
		command.Parameters.AddWithValue("@key", key);
		command.Parameters.AddWithValue("@bit", bit);
		return await command.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false) == 1;
	}

	public static async Task FinishAsync(string key)
	{
		await using MySqlConnection connection = await ConnectAsync().ConfigureAwait(continueOnCapturedContext: false);
		using MySqlCommand command = new MySqlCommand("UPDATE helicrash_events SET complete=1 WHERE event_key=@key", connection);
		command.Parameters.AddWithValue("@key", key);
		await command.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static async Task RescheduleAsync(HeliCrashPlan plan)
	{
		await using MySqlConnection connection = await ConnectAsync().ConfigureAwait(continueOnCapturedContext: false);
		using MySqlCommand command = new MySqlCommand("UPDATE helicrash_events SET payload=@payload,ends_at=@end WHERE event_key=@key AND complete=0", connection);
		command.Parameters.AddWithValue("@key", plan.Key);
		command.Parameters.AddWithValue("@payload", JsonConvert.SerializeObject(plan));
		command.Parameters.AddWithValue("@end", plan.EndsAt);
		await command.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
	}
}
