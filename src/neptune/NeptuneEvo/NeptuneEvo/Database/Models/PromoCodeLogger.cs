using System;
using System.Threading.Tasks;
using MySqlConnector;
using NeptuneEvo.Accounts;
using NeptuneEvo.Accounts.Models;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Core;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using Redage.SDK;
using Redage.SDK.Models;

namespace NeptuneEvo.Database.Models;

public class PromoCodeLogger
{
	private static string GetLogsConnectionString()
	{
		return MySQL.GetConnectionString(Settings.ReadAsync("mainDB", new MysqlSettings()), "trace_mainlogs");
	}

	private static object AccountIdParam(long? accountId)
	{
		if (!accountId.HasValue || accountId.Value <= 0)
		{
			return DBNull.Value;
		}
		return accountId.Value;
	}

	public static async Task LogActivationAsync(ExtPlayer player, string promoCode, ulong usedTimes)
	{
		_ = 4;
		try
		{
			AccountData accountData = (((object)player != null) ? player.GetAccountData() : null);
			if (accountData == null)
			{
				return;
			}
			CharacterData characterData = (((object)player != null) ? player.GetCharacterData() : null);
			object obj = player?.GetName();
			if (obj == null)
			{
				obj = (((object)player == null) ? null : player.GetSessionData()?.Name) ?? "";
			}
			string playerName = (string)obj;
			try
			{
				ulong num = await PromoCodesService.ReadUsedAsync(promoCode).ConfigureAwait(continueOnCapturedContext: false);
				if (num != 0)
				{
					usedTimes = num;
				}
			}
			catch
			{
			}
			string logsConnectionString = GetLogsConnectionString();
			await using MySqlConnection connection = new MySqlConnection(logsConnectionString);
			await connection.OpenAsync();
			await using MySqlCommand command = new MySqlCommand("\n                    INSERT INTO promocode_logs \n                    (timestamp, operation_type, promo_code, player_uuid, player_name, account_id, hwid, ip, social_club, used_times, details)\n                    VALUES \n                    (@timestamp, @operationType, @promoCode, @playerUuid, @playerName, @accountId, @hwid, @ip, @socialClub, @usedTimes, @details)", connection);
			command.Parameters.AddWithValue("@timestamp", DateTime.Now);
			command.Parameters.AddWithValue("@operationType", "activation");
			command.Parameters.AddWithValue("@promoCode", promoCode ?? "");
			command.Parameters.AddWithValue("@playerUuid", (characterData != null) ? ((object)characterData.UUID) : DBNull.Value);
			command.Parameters.AddWithValue("@playerName", playerName);
			command.Parameters.AddWithValue("@accountId", AccountIdParam((accountData.AccountId > 0) ? new long?(accountData.AccountId) : ((long?)null)));
			command.Parameters.AddWithValue("@hwid", accountData.HWID ?? "");
			command.Parameters.AddWithValue("@ip", accountData.IP ?? "");
			command.Parameters.AddWithValue("@socialClub", accountData.SocialClub ?? "");
			command.Parameters.AddWithValue("@usedTimes", usedTimes);
			command.Parameters.AddWithValue("@details", "Игрок активировал промокод " + promoCode);
			await command.ExecuteNonQueryAsync();
		}
		catch (Exception arg)
		{
			Console.WriteLine($"[PromoCodeLogger.LogActivation Error] {arg}");
		}
	}

	public static async Task LogRewardAsync(ExtPlayer player, string promoCode, uint rewardMoney, byte rewardVipLevel, ushort rewardVipDays, string rewardItemsJson, ulong usedTimes)
	{
		_ = 4;
		try
		{
			AccountData accountData = (((object)player != null) ? player.GetAccountData() : null);
			CharacterData characterData = (((object)player != null) ? player.GetCharacterData() : null);
			if (accountData == null || characterData == null)
			{
				return;
			}
			object obj = player?.GetName();
			if (obj == null)
			{
				obj = (((object)player == null) ? null : player.GetSessionData()?.Name) ?? "";
			}
			string playerName = (string)obj;
			try
			{
				ulong num = await PromoCodesService.ReadUsedAsync(promoCode).ConfigureAwait(continueOnCapturedContext: false);
				if (num != 0)
				{
					usedTimes = num;
				}
			}
			catch
			{
			}
			string logsConnectionString = GetLogsConnectionString();
			await using MySqlConnection connection = new MySqlConnection(logsConnectionString);
			await connection.OpenAsync();
			await using MySqlCommand command = new MySqlCommand("\n                    INSERT INTO promocode_logs \n                    (timestamp, operation_type, promo_code, player_uuid, player_name, account_id, hwid, ip, social_club, \n                     reward_money, reward_vip_level, reward_vip_days, reward_items, used_times, details)\n                    VALUES \n                    (@timestamp, @operationType, @promoCode, @playerUuid, @playerName, @accountId, @hwid, @ip, @socialClub,\n                     @rewardMoney, @rewardVipLevel, @rewardVipDays, @rewardItems, @usedTimes, @details)", connection);
			command.Parameters.AddWithValue("@timestamp", DateTime.Now);
			command.Parameters.AddWithValue("@operationType", "reward");
			command.Parameters.AddWithValue("@promoCode", promoCode ?? "");
			command.Parameters.AddWithValue("@playerUuid", characterData.UUID);
			command.Parameters.AddWithValue("@playerName", playerName);
			command.Parameters.AddWithValue("@accountId", AccountIdParam((accountData.AccountId > 0) ? new long?(accountData.AccountId) : ((long?)null)));
			command.Parameters.AddWithValue("@hwid", accountData.HWID ?? "");
			command.Parameters.AddWithValue("@ip", accountData.IP ?? "");
			command.Parameters.AddWithValue("@socialClub", accountData.SocialClub ?? "");
			command.Parameters.AddWithValue("@rewardMoney", rewardMoney);
			command.Parameters.AddWithValue("@rewardVipLevel", (rewardVipLevel > 0) ? ((object)rewardVipLevel) : DBNull.Value);
			command.Parameters.AddWithValue("@rewardVipDays", (rewardVipDays > 0) ? ((object)rewardVipDays) : DBNull.Value);
			command.Parameters.AddWithValue("@rewardItems", (!string.IsNullOrEmpty(rewardItemsJson)) ? ((IConvertible)rewardItemsJson) : ((IConvertible)DBNull.Value));
			command.Parameters.AddWithValue("@usedTimes", usedTimes);
			command.Parameters.AddWithValue("@details", $"Выдана награда за промокод {promoCode}: деньги={rewardMoney}, VIP={rewardVipLevel} на {rewardVipDays} дней");
			await command.ExecuteNonQueryAsync();
		}
		catch (Exception arg)
		{
			Console.WriteLine($"[PromoCodeLogger.LogReward Error] {arg}");
		}
	}

	public static async Task LogCreationAsync(string promoCode, uint creatorUuid, string details)
	{
		_ = 3;
		try
		{
			string logsConnectionString = GetLogsConnectionString();
			await using MySqlConnection connection = new MySqlConnection(logsConnectionString);
			await connection.OpenAsync();
			await using MySqlCommand command = new MySqlCommand("\n                    INSERT INTO promocode_logs \n                    (timestamp, operation_type, promo_code, player_uuid, details)\n                    VALUES \n                    (@timestamp, @operationType, @promoCode, @playerUuid, @details)", connection);
			command.Parameters.AddWithValue("@timestamp", DateTime.Now);
			command.Parameters.AddWithValue("@operationType", "create");
			command.Parameters.AddWithValue("@promoCode", promoCode ?? "");
			command.Parameters.AddWithValue("@playerUuid", (creatorUuid != 0) ? ((object)creatorUuid) : DBNull.Value);
			command.Parameters.AddWithValue("@details", details ?? "");
			await command.ExecuteNonQueryAsync();
		}
		catch (Exception arg)
		{
			Console.WriteLine($"[PromoCodeLogger.LogCreation Error] {arg}");
		}
	}

	public static async Task LogUpdateAsync(string promoCode, string details)
	{
		_ = 3;
		try
		{
			string logsConnectionString = GetLogsConnectionString();
			await using MySqlConnection connection = new MySqlConnection(logsConnectionString);
			await connection.OpenAsync();
			await using MySqlCommand command = new MySqlCommand("\n                    INSERT INTO promocode_logs \n                    (timestamp, operation_type, promo_code, details)\n                    VALUES \n                    (@timestamp, @operationType, @promoCode, @details)", connection);
			command.Parameters.AddWithValue("@timestamp", DateTime.Now);
			command.Parameters.AddWithValue("@operationType", "update");
			command.Parameters.AddWithValue("@promoCode", promoCode ?? "");
			command.Parameters.AddWithValue("@details", details ?? "");
			await command.ExecuteNonQueryAsync();
		}
		catch (Exception arg)
		{
			Console.WriteLine($"[PromoCodeLogger.LogUpdate Error] {arg}");
		}
	}
}
