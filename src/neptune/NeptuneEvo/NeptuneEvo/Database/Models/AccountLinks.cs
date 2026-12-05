using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MySqlConnector;
using NeptuneEvo.Accounts;
using NeptuneEvo.Utils;
using Redage.SDK;
using Redage.SDK.Models;

namespace NeptuneEvo.Database.Models;

public static class AccountLinks
{
	private static DeviceLinkWeights? _weights;

	private static readonly object Lock = new object();

	public static DeviceLinkWeights Weights()
	{
		if (_weights != null)
		{
			return _weights;
		}
		lock (Lock)
		{
			if (_weights != null)
			{
				return _weights;
			}
			_weights = Settings.ReadAsync("deviceLinkWeights", new DeviceLinkWeights()) ?? new DeviceLinkWeights();
			return _weights;
		}
	}

	private static string MainConnectionString()
	{
		MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
		return MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase);
	}

	public static async Task<List<AccountLinkHit>> FindAsync(long accountId, int limit = 0)
	{
		Dictionary<long, AccountLinkHit> result = new Dictionary<long, AccountLinkHit>();
		DeviceLinkWeights w = Weights();
		if (limit <= 0)
		{
			limit = Math.Max(1, w.maxResults);
		}
		if (accountId <= 0)
		{
			return new List<AccountLinkHit>();
		}
		try
		{
			await using MySqlConnection connection = new MySqlConnection(MainConnectionString());
			await connection.OpenAsync();
			HashSet<string> deviceUids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			HashSet<string> hwids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			HashSet<string> scIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			HashSet<string> fps = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			HashSet<string> ips = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			await using (MySqlCommand cmd = new MySqlCommand("SELECT device_uid, hwid_last, sc_id_last, fp_hash, ip_last FROM account_devices WHERE account_id = @accountId", connection))
			{
				cmd.Parameters.AddWithValue("@accountId", accountId);
				await using MySqlDataReader reader = await cmd.ExecuteReaderAsync();
				while (await reader.ReadAsync())
				{
					AddIf(deviceUids, reader.IsDBNull(0) ? null : reader.GetString(0));
					AddIf(hwids, reader.IsDBNull(1) ? null : reader.GetString(1));
					AddIf(scIds, reader.IsDBNull(2) ? null : reader.GetString(2));
					AddIf(fps, reader.IsDBNull(3) ? null : reader.GetString(3));
					string text = (reader.IsDBNull(4) ? null : reader.GetString(4));
					if (!string.IsNullOrEmpty(text) && !VpnCheck.IsPrivateIp(text))
					{
						ips.Add(text);
					}
				}
			}
			await using (MySqlCommand cmd = new MySqlCommand("\nSELECT device_uid, hwid, sc_id_live, fp_hash, ip FROM account_login_history\nWHERE account_id = @accountId ORDER BY id DESC LIMIT 50", connection))
			{
				cmd.Parameters.AddWithValue("@accountId", accountId);
				await using MySqlDataReader reader = await cmd.ExecuteReaderAsync();
				while (await reader.ReadAsync())
				{
					AddIf(deviceUids, reader.IsDBNull(0) ? null : reader.GetString(0));
					AddIf(hwids, reader.IsDBNull(1) ? null : reader.GetString(1));
					AddIf(scIds, reader.IsDBNull(2) ? null : reader.GetString(2));
					AddIf(fps, reader.IsDBNull(3) ? null : reader.GetString(3));
					string text2 = (reader.IsDBNull(4) ? null : reader.GetString(4));
					if (!string.IsNullOrEmpty(text2) && !VpnCheck.IsPrivateIp(text2))
					{
						ips.Add(text2);
					}
				}
			}
			await CollectByAttr(connection, result, accountId, "device_uid", deviceUids, w.device_uid, "device_uid");
			await CollectByAttr(connection, result, accountId, "hwid", hwids, w.hwid, "hwid");
			await CollectByAttr(connection, result, accountId, "sc_id_live", scIds, w.socialclub, "socialclub");
			await CollectByAttr(connection, result, accountId, "fp_hash", fps, w.fp_core, "fp_core");
			await CollectByAttr(connection, result, accountId, "ip", ips, w.ip, "ip");
			HashSet<int> sourceAsns = new HashSet<int>();
			foreach (string item in ips.Take(5))
			{
				int? num = await VpnCheck.GetAsnForIpAsync(item);
				if (num.HasValue && num.Value > 0 && VpnCheck.IsSafeToHardBanIp(num.Value))
				{
					sourceAsns.Add(num.Value);
				}
			}
			if (sourceAsns.Count > 0 && result.Count > 0)
			{
				foreach (AccountLinkHit hit in result.Values.ToList())
				{
					await using MySqlCommand cmd = new MySqlCommand("SELECT DISTINCT ip FROM account_login_history WHERE account_id = @accountId AND ip IS NOT NULL AND ip != '' ORDER BY id DESC LIMIT 5", connection);
					cmd.Parameters.AddWithValue("@accountId", hit.AccountId);
					await using MySqlDataReader reader = await cmd.ExecuteReaderAsync();
					while (await reader.ReadAsync())
					{
						string ip = reader.GetString(0);
						if (!VpnCheck.IsPrivateIp(ip))
						{
							int? num2 = await VpnCheck.GetAsnForIpAsync(ip);
							if (num2.HasValue && sourceAsns.Contains(num2.Value) && VpnCheck.IsSafeToHardBanIp(num2.Value))
							{
								AddReason(result, hit.AccountId, w.asn, "asn");
								break;
							}
						}
					}
				}
			}
			if (result.Count > 0)
			{
				List<long> list = result.Keys.ToList();
				string text3 = string.Join(",", list.Select((long _, int i) => "@l" + i));
				await using MySqlCommand cmd = new MySqlCommand("\nSELECT DISTINCT account_id FROM banned\nWHERE until > @now AND ishard > 0 AND account_id IN (" + text3 + ")", connection);
				cmd.Parameters.AddWithValue("@now", ServerTime.NowMsk);
				for (int num3 = 0; num3 < list.Count; num3++)
				{
					cmd.Parameters.AddWithValue("@l" + num3, list[num3]);
				}
				await using MySqlDataReader reader = await cmd.ExecuteReaderAsync();
				while (await reader.ReadAsync())
				{
					long @int = reader.GetInt64(0);
					if (result.TryGetValue(@int, out AccountLinkHit value))
					{
						value.HardBanned = true;
					}
				}
			}
			try
			{
				foreach (AccountLinkHit value2 in result.Values)
				{
					if (string.IsNullOrEmpty(value2.Login))
					{
						AccountLinkHit hit = value2;
						hit.Login = (await AccountIds.ResolveLoginAsync(value2.AccountId).ConfigureAwait(continueOnCapturedContext: false)) ?? "";
					}
				}
			}
			catch
			{
			}
		}
		catch (Exception)
		{
		}
		return (from h in result.Values
			orderby h.Score descending, h.HardBanned descending
			select h).Take(limit).ToList();
	}

	private static void AddIf(HashSet<string> set, string? v)
	{
		if (!string.IsNullOrEmpty(v) && !(v == "NONE"))
		{
			set.Add(v);
		}
	}

	private static void AddReason(Dictionary<long, AccountLinkHit> result, long accountId, int weight, string reason)
	{
		if (accountId > 0 && weight > 0)
		{
			if (!result.TryGetValue(accountId, out AccountLinkHit value))
			{
				value = (result[accountId] = new AccountLinkHit
				{
					AccountId = accountId
				});
			}
			if (!value.Reasons.Contains(reason))
			{
				value.Reasons.Add(reason);
				value.Score += weight;
			}
		}
	}

	private static async Task CollectByAttr(MySqlConnection connection, Dictionary<long, AccountLinkHit> result, long accountId, string column, HashSet<string> values, int weight, string reason)
	{
		if (values == null || values.Count == 0 || weight <= 0)
		{
			return;
		}
		List<string> list = values.Where((string v) => !string.IsNullOrEmpty(v)).Take(20).ToList();
		if (list.Count == 0)
		{
			return;
		}
		string text = string.Join(",", list.Select((string _, int i) => "@v" + i));
		await using MySqlCommand cmd = new MySqlCommand("\nSELECT DISTINCT account_id FROM account_login_history\nWHERE `" + column + "` IN (" + text + ") AND account_id <> @accountId\nLIMIT 100", connection);
		cmd.Parameters.AddWithValue("@accountId", accountId);
		for (int num = 0; num < list.Count; num++)
		{
			cmd.Parameters.AddWithValue("@v" + num, list[num]);
		}
		await using MySqlDataReader reader = await cmd.ExecuteReaderAsync();
		while (await reader.ReadAsync())
		{
			AddReason(result, reader.GetInt64(0), weight, reason);
		}
	}
}
