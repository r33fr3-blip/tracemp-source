using System;
using System.Threading.Tasks;
using MySqlConnector;
using NeptuneEvo.Accounts;
using NeptuneEvo.Accounts.Models;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Handles;
using Redage.SDK;
using Redage.SDK.Models;

namespace NeptuneEvo.Database.Models;

public class CurrencyProtectionLogger
{
	private static readonly nLog Log = new nLog("Database.CurrencyProtectionLogger");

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

	private static string SafePlayerName(CharacterData? characterData)
	{
		if (characterData == null)
		{
			return "";
		}
		string text = characterData.FirstName ?? "";
		string text2 = characterData.LastName ?? "";
		if (text.Length == 0 && text2.Length == 0)
		{
			return "";
		}
		return text + "_" + text2;
	}

	public static async Task LogDeltaDroppedAsync(long? accountId, int delta, string note, string reason, string details = "")
	{
		_ = 3;
		try
		{
			string logsConnectionString = GetLogsConnectionString();
			await using MySqlConnection connection = new MySqlConnection(logsConnectionString);
			await connection.OpenAsync();
			await using MySqlCommand command = new MySqlCommand("\n                    INSERT INTO currency_protection_logs \n                    (timestamp, log_type, player_uuid, player_name, account_id, hwid, ip, social_club, \n                     operation, currency_type, amount, context, reason, details)\n                    VALUES \n                    (@timestamp, @logType, @playerUuid, @playerName, @accountId, @hwid, @ip, @socialClub,\n                     @operation, @currencyType, @amount, @context, @reason, @details)", connection);
			command.Parameters.AddWithValue("@timestamp", DateTime.Now);
			command.Parameters.AddWithValue("@logType", "TC_DELTA_DROPPED");
			command.Parameters.AddWithValue("@playerUuid", 0);
			command.Parameters.AddWithValue("@playerName", "");
			command.Parameters.AddWithValue("@accountId", AccountIdParam(accountId));
			command.Parameters.AddWithValue("@hwid", "");
			command.Parameters.AddWithValue("@ip", "");
			command.Parameters.AddWithValue("@socialClub", "");
			command.Parameters.AddWithValue("@operation", "TraceCoinsDelta");
			command.Parameters.AddWithValue("@currencyType", "TC");
			command.Parameters.AddWithValue("@amount", delta);
			command.Parameters.AddWithValue("@context", note ?? "");
			command.Parameters.AddWithValue("@reason", reason ?? "");
			command.Parameters.AddWithValue("@details", details ?? "");
			await command.ExecuteNonQueryAsync();
		}
		catch (Exception arg)
		{
			Log.Write($"LogDeltaDroppedAsync Exception accountId={accountId} delta={delta}: {arg}", nLog.Type.Error);
		}
	}

	public static async Task LogTransactionAsync(ExtPlayer player, string operation, string currencyType, int amount, int balanceBefore, int balanceAfter, string context)
	{
		_ = 3;
		try
		{
			if (player == null)
			{
				return;
			}
			AccountData accountData = player.GetAccountData();
			CharacterData characterData = player.GetCharacterData();
			if (accountData == null || characterData == null)
			{
				return;
			}
			string playerName = SafePlayerName(characterData);
			string logsConnectionString = GetLogsConnectionString();
			await using MySqlConnection connection = new MySqlConnection(logsConnectionString);
			await connection.OpenAsync();
			await using MySqlCommand command = new MySqlCommand("\n                    INSERT INTO currency_protection_logs \n                    (timestamp, log_type, player_uuid, player_name, account_id, hwid, ip, social_club, \n                     operation, currency_type, amount, balance_before, balance_after, context)\n                    VALUES \n                    (@timestamp, @logType, @playerUuid, @playerName, @accountId, @hwid, @ip, @socialClub,\n                     @operation, @currencyType, @amount, @balanceBefore, @balanceAfter, @context)", connection);
			string value;
			if (currencyType == "TC")
			{
				value = "TC_TRANSACTION";
			}
			else
			{
				value = ((currencyType == "RUBLES") ? "RUBLE_TRANSACTION" : "EVENTCOIN_TRANSACTION");
			}
			command.Parameters.AddWithValue("@timestamp", DateTime.Now);
			command.Parameters.AddWithValue("@logType", value);
			command.Parameters.AddWithValue("@playerUuid", characterData.UUID);
			command.Parameters.AddWithValue("@playerName", playerName);
			command.Parameters.AddWithValue("@accountId", AccountIdParam((accountData.AccountId > 0) ? new long?(accountData.AccountId) : ((long?)null)));
			command.Parameters.AddWithValue("@hwid", accountData.HWID ?? "");
			command.Parameters.AddWithValue("@ip", accountData.IP ?? "");
			command.Parameters.AddWithValue("@socialClub", accountData.SocialClub ?? "");
			command.Parameters.AddWithValue("@operation", operation ?? "");
			command.Parameters.AddWithValue("@currencyType", currencyType ?? "");
			command.Parameters.AddWithValue("@amount", amount);
			command.Parameters.AddWithValue("@balanceBefore", balanceBefore);
			command.Parameters.AddWithValue("@balanceAfter", balanceAfter);
			command.Parameters.AddWithValue("@context", context ?? "");
			await command.ExecuteNonQueryAsync();
		}
		catch (Exception)
		{
		}
	}

	public static async Task LogSuspiciousActivityAsync(ExtPlayer player, string operation, string currencyType, string reason, string details = "")
	{
		_ = 3;
		try
		{
			if (player == null)
			{
				return;
			}
			AccountData accountData = player.GetAccountData();
			CharacterData characterData = player.GetCharacterData();
			if (accountData == null || characterData == null)
			{
				return;
			}
			string playerName = SafePlayerName(characterData);
			string logsConnectionString = GetLogsConnectionString();
			await using MySqlConnection connection = new MySqlConnection(logsConnectionString);
			await connection.OpenAsync();
			await using MySqlCommand command = new MySqlCommand("\n                    INSERT INTO currency_protection_logs \n                    (timestamp, log_type, player_uuid, player_name, account_id, hwid, ip, social_club, \n                     operation, currency_type, reason, details)\n                    VALUES \n                    (@timestamp, @logType, @playerUuid, @playerName, @accountId, @hwid, @ip, @socialClub,\n                     @operation, @currencyType, @reason, @details)", connection);
			string value = ((currencyType == "TC") ? "TC_SUSPICIOUS" : "RUBLE_SUSPICIOUS");
			command.Parameters.AddWithValue("@timestamp", DateTime.Now);
			command.Parameters.AddWithValue("@logType", value);
			command.Parameters.AddWithValue("@playerUuid", characterData.UUID);
			command.Parameters.AddWithValue("@playerName", playerName);
			command.Parameters.AddWithValue("@accountId", AccountIdParam((accountData.AccountId > 0) ? new long?(accountData.AccountId) : ((long?)null)));
			command.Parameters.AddWithValue("@hwid", accountData.HWID ?? "");
			command.Parameters.AddWithValue("@ip", accountData.IP ?? "");
			command.Parameters.AddWithValue("@socialClub", accountData.SocialClub ?? "");
			command.Parameters.AddWithValue("@operation", operation ?? "");
			command.Parameters.AddWithValue("@currencyType", currencyType ?? "");
			command.Parameters.AddWithValue("@reason", reason ?? "");
			command.Parameters.AddWithValue("@details", details ?? "");
			await command.ExecuteNonQueryAsync();
		}
		catch (Exception)
		{
		}
	}

	public static async Task LogDuplicationAttemptAsync(ExtPlayer player, string operation, string currencyType, string details = "")
	{
		_ = 3;
		try
		{
			if (player == null)
			{
				return;
			}
			AccountData accountData = player.GetAccountData();
			CharacterData characterData = player.GetCharacterData();
			if (accountData == null || characterData == null)
			{
				return;
			}
			int currentBalance = ((currencyType == "TC") ? accountData.TraceCoins : accountData.RubleCoins);
			string playerName = SafePlayerName(characterData);
			string logsConnectionString = GetLogsConnectionString();
			await using MySqlConnection connection = new MySqlConnection(logsConnectionString);
			await connection.OpenAsync();
			await using MySqlCommand command = new MySqlCommand("\n                    INSERT INTO currency_protection_logs \n                    (timestamp, log_type, player_uuid, player_name, account_id, hwid, ip, social_club, \n                     operation, currency_type, balance_after, details, reason)\n                    VALUES \n                    (@timestamp, @logType, @playerUuid, @playerName, @accountId, @hwid, @ip, @socialClub,\n                     @operation, @currencyType, @balanceAfter, @details, @reason)", connection);
			string value = ((currencyType == "TC") ? "TC_DUPLICATION" : "RUBLE_DUPLICATION");
			command.Parameters.AddWithValue("@timestamp", DateTime.Now);
			command.Parameters.AddWithValue("@logType", value);
			command.Parameters.AddWithValue("@playerUuid", characterData.UUID);
			command.Parameters.AddWithValue("@playerName", playerName);
			command.Parameters.AddWithValue("@accountId", AccountIdParam((accountData.AccountId > 0) ? new long?(accountData.AccountId) : ((long?)null)));
			command.Parameters.AddWithValue("@hwid", accountData.HWID ?? "");
			command.Parameters.AddWithValue("@ip", accountData.IP ?? "");
			command.Parameters.AddWithValue("@socialClub", accountData.SocialClub ?? "");
			command.Parameters.AddWithValue("@operation", operation ?? "");
			command.Parameters.AddWithValue("@currencyType", currencyType ?? "");
			command.Parameters.AddWithValue("@balanceAfter", currentBalance);
			command.Parameters.AddWithValue("@details", details ?? "");
			command.Parameters.AddWithValue("@reason", "ПОПЫТКА ДУБЛИРОВАНИЯ");
			await command.ExecuteNonQueryAsync();
		}
		catch (Exception)
		{
		}
	}

	public static async Task LogErrorAsync(ExtPlayer player, string operation, string currencyType, Exception exception)
	{
		_ = 3;
		try
		{
			if (player == null)
			{
				return;
			}
			AccountData accountData = player.GetAccountData();
			CharacterData characterData = player.GetCharacterData();
			string playerName = "Unknown";
			if (accountData != null && characterData != null)
			{
				playerName = SafePlayerName(characterData);
				if (playerName.Length == 0)
				{
					playerName = "Unknown";
				}
			}
			string logsConnectionString = GetLogsConnectionString();
			await using MySqlConnection connection = new MySqlConnection(logsConnectionString);
			await connection.OpenAsync();
			await using MySqlCommand command = new MySqlCommand("\n                    INSERT INTO currency_protection_logs \n                    (timestamp, log_type, player_uuid, player_name, account_id, hwid, ip, social_club, \n                     operation, currency_type, details, reason)\n                    VALUES \n                    (@timestamp, @logType, @playerUuid, @playerName, @accountId, @hwid, @ip, @socialClub,\n                     @operation, @currencyType, @details, @reason)", connection);
			string value = ((currencyType == "TC") ? "TC_ERROR" : "RUBLE_ERROR");
			command.Parameters.AddWithValue("@timestamp", DateTime.Now);
			command.Parameters.AddWithValue("@logType", value);
			command.Parameters.AddWithValue("@playerUuid", characterData?.UUID ?? 0);
			command.Parameters.AddWithValue("@playerName", playerName);
			command.Parameters.AddWithValue("@accountId", AccountIdParam((accountData != null && accountData.AccountId > 0) ? new long?(accountData.AccountId) : ((long?)null)));
			command.Parameters.AddWithValue("@hwid", accountData?.HWID ?? "Unknown");
			command.Parameters.AddWithValue("@ip", accountData?.IP ?? "Unknown");
			command.Parameters.AddWithValue("@socialClub", accountData?.SocialClub ?? "Unknown");
			command.Parameters.AddWithValue("@operation", operation ?? "");
			command.Parameters.AddWithValue("@currencyType", currencyType ?? "");
			command.Parameters.AddWithValue("@details", exception.StackTrace ?? "");
			command.Parameters.AddWithValue("@reason", exception.Message ?? "");
			await command.ExecuteNonQueryAsync();
		}
		catch (Exception)
		{
		}
	}
}
