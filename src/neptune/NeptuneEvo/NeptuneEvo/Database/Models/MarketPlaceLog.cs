using System;
using System.Threading.Tasks;
using MySqlConnector;
using NeptuneEvo.Utils;
using Redage.SDK;
using Redage.SDK.Models;

namespace NeptuneEvo.Database.Models;

public class MarketPlaceLog
{
	private static string GetLogsConnectionString()
	{
		MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
		return MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase + "logs");
	}

	public static async Task LogAsync(int playerUuid, string playerName, string action, int lotId, string lotType, long price = 0L, long commission = 0L, int count = 0, string? paymentType = null, string? data = null, string? additionalInfo = null, int? itemId = null, string? itemData = null, int? sellerUuid = null)
	{
		_ = 3;
		try
		{
			string logsConnectionString = GetLogsConnectionString();
			await using MySqlConnection connection = new MySqlConnection(logsConnectionString);
			await connection.OpenAsync();
			await using MySqlCommand command = new MySqlCommand("\r\n                    INSERT INTO marketplace_logs \r\n                    (player_uuid, seller_uuid, player_name, action, lot_id, lot_type, price, commission, count, payment_type, data, created_at, additional_info, item_id, item_data)\r\n                    VALUES \r\n                    (@playerUuid, @sellerUuid, @playerName, @action, @lotId, @lotType, @price, @commission, @count, @paymentType, @data, @createdAt, @additionalInfo, @itemId, @itemData)", connection);
			int num = 100;
			int num2 = 50;
			int num3 = 50;
			int num4 = 50;
			int num5 = 1000;
			int num6 = 500;
			int num7 = 1000;
			command.Parameters.AddWithValue("@playerUuid", playerUuid);
			command.Parameters.AddWithValue("@sellerUuid", sellerUuid.HasValue ? ((object)sellerUuid.Value) : DBNull.Value);
			command.Parameters.AddWithValue("@playerName", ((playerName ?? "").Length > num) ? (playerName ?? "").Substring(0, num) : (playerName ?? ""));
			command.Parameters.AddWithValue("@action", ((action ?? "").Length > num2) ? (action ?? "").Substring(0, num2) : (action ?? ""));
			command.Parameters.AddWithValue("@lotId", lotId);
			command.Parameters.AddWithValue("@lotType", ((lotType ?? "").Length > num3) ? (lotType ?? "").Substring(0, num3) : (lotType ?? ""));
			command.Parameters.AddWithValue("@price", price);
			command.Parameters.AddWithValue("@commission", commission);
			command.Parameters.AddWithValue("@count", count);
			command.Parameters.AddWithValue("@paymentType", ((paymentType ?? "").Length > num4) ? (paymentType ?? "").Substring(0, num4) : (paymentType ?? ""));
			command.Parameters.AddWithValue("@data", ((data ?? "").Length > num5) ? (data ?? "").Substring(0, num5) : (data ?? ""));
			command.Parameters.AddWithValue("@createdAt", ServerTime.NowMsk);
			command.Parameters.AddWithValue("@additionalInfo", ((additionalInfo ?? "").Length > num6) ? (additionalInfo ?? "").Substring(0, num6) : (additionalInfo ?? ""));
			command.Parameters.AddWithValue("@itemId", itemId.HasValue ? ((object)itemId.Value) : DBNull.Value);
			command.Parameters.AddWithValue("@itemData", (itemData != null && itemData.Length > num7) ? itemData.Substring(0, num7) : (((object)itemData) ?? ((object)DBNull.Value)));
			await command.ExecuteNonQueryAsync();
		}
		catch (Exception arg)
		{
			Console.WriteLine($"[MarketPlaceLog Error] {arg}");
		}
	}
}
