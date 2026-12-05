using System;
using System.Threading.Tasks;
using MySqlConnector;
using Redage.SDK;
using Redage.SDK.Models;

namespace NeptuneEvo.Database.Models;

public class CacheLog
{
	private static string GetLogsConnectionString()
	{
		MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
		return MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase + "logs");
	}

	public static async Task LogAsync(int playerUuid, string playerName, int cacheIndex, string cacheType, string actionType, int? itemId = null, string? itemName = null, int? itemCount = null, string? itemData = null)
	{
		_ = 3;
		try
		{
			string logsConnectionString = GetLogsConnectionString();
			await using MySqlConnection connection = new MySqlConnection(logsConnectionString);
			await connection.OpenAsync();
			await using MySqlCommand command = new MySqlCommand("\r\n                    INSERT INTO cache_logs \r\n                    (player_uuid, player_name, cache_index, cache_type, action_type, item_id, item_name, item_count, item_data, created_at)\r\n                    VALUES \r\n                    (@playerUuid, @playerName, @cacheIndex, @cacheType, @actionType, @itemId, @itemName, @itemCount, @itemData, @createdAt)", connection);
			command.Parameters.AddWithValue("@playerUuid", playerUuid);
			command.Parameters.AddWithValue("@playerName", playerName ?? "");
			command.Parameters.AddWithValue("@cacheIndex", cacheIndex);
			command.Parameters.AddWithValue("@cacheType", cacheType ?? "");
			command.Parameters.AddWithValue("@actionType", actionType ?? "");
			command.Parameters.AddWithValue("@itemId", itemId.HasValue ? ((object)itemId.Value) : DBNull.Value);
			command.Parameters.AddWithValue("@itemName", ((object)itemName) ?? ((object)DBNull.Value));
			command.Parameters.AddWithValue("@itemCount", itemCount.HasValue ? ((object)itemCount.Value) : DBNull.Value);
			command.Parameters.AddWithValue("@itemData", ((object)itemData) ?? ((object)DBNull.Value));
			command.Parameters.AddWithValue("@createdAt", DateTime.Now);
			await command.ExecuteNonQueryAsync();
		}
		catch (Exception arg)
		{
			Console.WriteLine($"[CacheLog Error] {arg}");
		}
	}
}
