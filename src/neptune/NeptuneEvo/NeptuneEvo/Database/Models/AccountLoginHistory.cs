using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Database;
using LinqToDB;
using MySqlConnector;
using NeptuneEvo.Utils;
using Redage.SDK;
using Redage.SDK.Models;

namespace NeptuneEvo.Database.Models;

public static class AccountLoginHistory
{
	private static string MainConnectionString()
	{
		MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
		return MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase);
	}

	public static string ToDisplayHwid(string hwid)
	{
		if (string.IsNullOrEmpty(hwid))
		{
			return "";
		}
		if (hwid.Length <= 20)
		{
			return hwid;
		}
		return hwid.Substring(0, 8) + "…" + hwid.Substring(hwid.Length - 4);
	}

	public static async Task AppendAsync(long accountId, string ip, string hwid, string socialclub, string? deviceUid = null, string? fpHash = null, string? scIdLive = null, string? scNameLive = null, string? serialLive = null, string? fpEnvHash = null)
	{
		_ = 3;
		try
		{
			if (accountId <= 0)
			{
				return;
			}
			await using MySqlConnection connection = new MySqlConnection(MainConnectionString());
			await connection.OpenAsync();
			await using MySqlCommand command = new MySqlCommand("\r\nINSERT INTO account_login_history\r\n(`account_id`,`ip`,`hwid`,`socialclub`,`created_at`,`device_uid`,`fp_hash`,`fp_env_hash`,`sc_id_live`,`sc_name_live`,`serial_live`)\r\nVALUES (@accountId, @ip, @hwid, @social, @loggedAt, @duid, @fp, @fpenv, @scid, @scname, @serial)", connection);
			command.Parameters.AddWithValue("@accountId", accountId);
			command.Parameters.AddWithValue("@ip", ip ?? "");
			command.Parameters.AddWithValue("@hwid", hwid ?? "");
			command.Parameters.AddWithValue("@social", SocialClubField.ForLoginHistory(socialclub));
			command.Parameters.AddWithValue("@loggedAt", ServerTime.NowMsk);
			command.Parameters.AddWithValue("@duid", ((object)deviceUid) ?? ((object)DBNull.Value));
			command.Parameters.AddWithValue("@fp", ((object)fpHash) ?? ((object)DBNull.Value));
			command.Parameters.AddWithValue("@fpenv", ((object)fpEnvHash) ?? ((object)DBNull.Value));
			command.Parameters.AddWithValue("@scid", string.IsNullOrEmpty(scIdLive) ? ((IConvertible)DBNull.Value) : ((IConvertible)SocialClubField.ForScIdLive(scIdLive)));
			command.Parameters.AddWithValue("@scname", string.IsNullOrEmpty(scNameLive) ? ((IConvertible)DBNull.Value) : ((IConvertible)SocialClubField.ForScName(scNameLive)));
			command.Parameters.AddWithValue("@serial", ((object)serialLive) ?? ((object)DBNull.Value));
			await command.ExecuteNonQueryAsync();
		}
		catch (Exception)
		{
		}
	}

	public static async Task<bool> MatchesPriorSessionAsync(long accountId, string ip, string hwid, int take = 20)
	{
		try
		{
			if (accountId <= 0 || string.IsNullOrEmpty(ip) || string.IsNullOrEmpty(hwid) || hwid == "NONE")
			{
				return false;
			}
			bool result;
			await using (ServerBD db = ServerDb.OpenMain())
			{
				List<AccountLoginHistories> list = await LinqToDBAsyncCompatibility.ToListAsync((from h in db.AccountLoginHistory
					where h.AccountId == accountId
					orderby h.Id descending
					select h).Take(take));
				if (list.Count <= 1)
				{
					result = false;
					goto IL_02f3;
				}
				foreach (AccountLoginHistories item in list.Skip(1))
				{
					if ((!string.Equals(item.Hwid, hwid, StringComparison.OrdinalIgnoreCase) && !string.Equals(item.SerialLive, hwid, StringComparison.OrdinalIgnoreCase)) || !string.Equals(item.Ip, ip, StringComparison.OrdinalIgnoreCase))
					{
						continue;
					}
					result = true;
					goto IL_02f3;
				}
			}
			goto end_IL_0028;
			IL_02f3:
			return result;
			end_IL_0028:;
		}
		catch (Exception)
		{
		}
		return false;
	}

	public static async Task<List<Dictionary<string, string>>> ListForAccountAsync(long accountId, int limit)
	{
		List<Dictionary<string, string>> rows = new List<Dictionary<string, string>>();
		try
		{
			if (accountId <= 0 || limit < 1)
			{
				return rows;
			}
			await using MySqlConnection connection = new MySqlConnection(MainConnectionString());
			await connection.OpenAsync();
			await using MySqlCommand command = new MySqlCommand("\r\nSELECT `created_at`,`ip`,`hwid`,`socialclub`,`device_uid`,`fp_hash`,`fp_env_hash`\r\nFROM account_login_history\r\nWHERE `account_id` = @accountId\r\nORDER BY `id` DESC\r\nLIMIT @lim", connection);
			command.Parameters.AddWithValue("@accountId", accountId);
			command.Parameters.AddWithValue("@lim", limit);
			await using MySqlDataReader reader = await command.ExecuteReaderAsync();
			while (await reader.ReadAsync())
			{
				DateTime dateTime = reader.GetDateTime(0);
				string value = (reader.IsDBNull(1) ? "" : reader.GetString(1));
				string hwid = (reader.IsDBNull(2) ? "" : reader.GetString(2));
				string value2 = (reader.IsDBNull(3) ? "" : reader.GetString(3));
				string hwid2 = ((reader.FieldCount > 4 && !reader.IsDBNull(4)) ? reader.GetString(4) : "");
				string hwid3 = ((reader.FieldCount > 5 && !reader.IsDBNull(5)) ? reader.GetString(5) : "");
				string hwid4 = ((reader.FieldCount > 6 && !reader.IsDBNull(6)) ? reader.GetString(6) : "");
				rows.Add(new Dictionary<string, string>
				{
					["source"] = "Журнал входов",
					["at"] = dateTime.ToString("dd.MM.yyyy HH:mm"),
					["region"] = "—",
					["social"] = value2,
					["ip"] = value,
					["hwid"] = ToDisplayHwid(hwid),
					["device"] = ToDisplayHwid(hwid2),
					["fp"] = ToDisplayHwid(hwid3),
					["fpenv"] = ToDisplayHwid(hwid4)
				});
			}
		}
		catch (Exception)
		{
		}
		return rows;
	}
}
