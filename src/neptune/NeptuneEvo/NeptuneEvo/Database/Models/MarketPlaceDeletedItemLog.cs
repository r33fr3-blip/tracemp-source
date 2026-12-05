using System;
using System.Threading.Tasks;
using MySqlConnector;
using NeptuneEvo.Utils;
using Redage.SDK;
using Redage.SDK.Models;

namespace NeptuneEvo.Database.Models;

public class MarketPlaceDeletedItemLog
{
	private static string GetLogsConnectionString()
	{
		return MySQL.GetConnectionString(Settings.ReadAsync("mainDB", new MysqlSettings()), "trace_mainlogs");
	}

	public static async Task LogAsync(int playerUuid, string playerName, string itemType, int? itemId = null, string? itemData = null, int? storageItemId = null, string? deletionReason = null, DateTime? expiredDate = null)
	{
		_ = 3;
		try
		{
			string logsConnectionString = GetLogsConnectionString();
			await using MySqlConnection connection = new MySqlConnection(logsConnectionString);
			await connection.OpenAsync();
			await using MySqlCommand command = new MySqlCommand("\r\n                    INSERT INTO marketplace_deleted_items \r\n                    (player_uuid, player_name, item_type, item_id, item_data, storage_item_id, deletion_reason, expired_date, created_at)\r\n                    VALUES \r\n                    (@playerUuid, @playerName, @itemType, @itemId, @itemData, @storageItemId, @deletionReason, @expiredDate, @createdAt)", connection);
			int num = 100;
			int num2 = 50;
			int num3 = 100;
			int num4 = 65535;
			command.Parameters.AddWithValue("@playerUuid", playerUuid);
			command.Parameters.AddWithValue("@playerName", ((playerName ?? "").Length > num) ? (playerName ?? "").Substring(0, num) : (playerName ?? ""));
			command.Parameters.AddWithValue("@itemType", ((itemType ?? "").Length > num2) ? (itemType ?? "").Substring(0, num2) : (itemType ?? ""));
			command.Parameters.AddWithValue("@itemId", itemId.HasValue ? ((object)itemId.Value) : DBNull.Value);
			command.Parameters.AddWithValue("@itemData", (itemData != null && itemData.Length > num4) ? itemData.Substring(0, num4) : (((object)itemData) ?? ((object)DBNull.Value)));
			command.Parameters.AddWithValue("@storageItemId", storageItemId.HasValue ? ((object)storageItemId.Value) : DBNull.Value);
			command.Parameters.AddWithValue("@deletionReason", ((deletionReason ?? "").Length > num3) ? (deletionReason ?? "").Substring(0, num3) : (deletionReason ?? ""));
			command.Parameters.AddWithValue("@expiredDate", expiredDate.HasValue ? ((object)expiredDate.Value) : DBNull.Value);
			command.Parameters.AddWithValue("@createdAt", ServerTime.NowMsk);
			await command.ExecuteNonQueryAsync();
		}
		catch (Exception arg)
		{
			Console.WriteLine($"[MarketPlaceDeletedItemLog Error] {arg}");
		}
	}
}
