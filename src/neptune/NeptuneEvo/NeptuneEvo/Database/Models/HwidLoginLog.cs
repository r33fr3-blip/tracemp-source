using System;
using System.Threading.Tasks;
using MySqlConnector;
using Redage.SDK;
using Redage.SDK.Models;

namespace NeptuneEvo.Database.Models;

public static class HwidLoginLog
{
	private static string GetLogsConnectionString()
	{
		return MySQL.GetConnectionString(Settings.ReadAsync("mainDB", new MysqlSettings()), "trace_mainlogs");
	}

	public static string MaskEmail(string email)
	{
		if (string.IsNullOrEmpty(email))
		{
			return "";
		}
		int num = email.IndexOf('@');
		if (num <= 0)
		{
			return "***";
		}
		string text = email.Substring(0, num);
		string text2 = email.Substring(num + 1);
		string text3 = text[..Math.Min(3, Math.Max(1, text.Length))] + "***";
		int num2 = text2.LastIndexOf('.');
		string text5;
		if (num2 > 0 && num2 < text2.Length - 1)
		{
			string text4 = text2.Substring(0, num2);
			text5 = string.Concat(str2: text2.Substring(num2), str0: (text4.Length > 0) ? text4.Substring(0, 1) : "?", str1: "***");
		}
		else
		{
			text5 = "***";
		}
		return text3 + "@" + text5;
	}

	public static async Task UpsertAsync(string hwid, string ip, string socialName, string socialId, string emailPlain)
	{
		_ = 3;
		try
		{
			if (string.IsNullOrEmpty(hwid))
			{
				return;
			}
			string hint = MaskEmail(emailPlain);
			string logsConnectionString = GetLogsConnectionString();
			await using MySqlConnection connection = new MySqlConnection(logsConnectionString);
			await connection.OpenAsync();
			await using MySqlCommand command = new MySqlCommand("\r\nINSERT INTO hwid_login_log (hwid, ip, social_name, social_id, email_hint, last_visit)\r\nVALUES (@hwid, @ip, @social_name, @social_id, @email_hint, @last_visit)\r\nON DUPLICATE KEY UPDATE\r\n  ip = VALUES(ip),\r\n  social_name = VALUES(social_name),\r\n  social_id = VALUES(social_id),\r\n  email_hint = VALUES(email_hint),\r\n  last_visit = VALUES(last_visit)", connection);
			command.Parameters.AddWithValue("@hwid", hwid);
			command.Parameters.AddWithValue("@ip", ip ?? "");
			command.Parameters.AddWithValue("@social_name", socialName ?? "");
			command.Parameters.AddWithValue("@social_id", socialId ?? "");
			command.Parameters.AddWithValue("@email_hint", hint);
			command.Parameters.AddWithValue("@last_visit", DateTime.Now);
			await command.ExecuteNonQueryAsync();
		}
		catch (Exception)
		{
		}
	}
}
