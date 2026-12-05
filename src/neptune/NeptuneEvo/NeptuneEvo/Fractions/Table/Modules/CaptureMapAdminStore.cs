using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data;
using MySqlConnector;
using NeptuneEvo.Debugs;
using NeptuneEvo.Utils;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Fractions.Table.Modules;

public static class CaptureMapAdminStore
{
	private static readonly ConcurrentDictionary<int, CaptureMapAdminConfig> Cache = new ConcurrentDictionary<int, CaptureMapAdminConfig>();

	public static void EnsureLoaded(int orgId)
	{
		if (!Cache.ContainsKey(orgId))
		{
			HydrateFromDb(orgId);
		}
	}

	public static CaptureMapAdminConfig Get(int orgId)
	{
		EnsureLoaded(orgId);
		return Cache.GetOrAdd(orgId, (int _) => new CaptureMapAdminConfig());
	}

	public static void SaveAction(int orgId, string action, string payload)
	{
		CaptureMapAdminConfig captureMapAdminConfig = Get(orgId);
		switch (action)
		{
		case "saveConfig":
			captureMapAdminConfig.ConfigJson = (string.IsNullOrWhiteSpace(payload) ? "{}" : payload);
			break;
		case "saveEditedAttack":
		{
			List<object> list = ParseList(captureMapAdminConfig.AttacksJson);
			list.Add(new
			{
				savedAt = ServerTime.FormatRoundTripMsk(ServerTime.NowMsk),
				payload = payload
			});
			captureMapAdminConfig.AttacksJson = JsonConvert.SerializeObject(list);
			break;
		}
		case "executeAdminAction":
		{
			List<object> list2 = ParseList(captureMapAdminConfig.EffectsJson);
			list2.Add(new
			{
				action = "executeAdminAction",
				payload = payload,
				at = ServerTime.FormatRoundTripMsk(ServerTime.NowMsk)
			});
			captureMapAdminConfig.EffectsJson = JsonConvert.SerializeObject(list2);
			break;
		}
		case "processEffect":
		{
			List<object> list3 = ParseList(captureMapAdminConfig.EffectsJson);
			list3.Add(new
			{
				action = "processEffect",
				payload = payload,
				at = ServerTime.FormatRoundTripMsk(ServerTime.NowMsk)
			});
			captureMapAdminConfig.EffectsJson = JsonConvert.SerializeObject(list3);
			break;
		}
		case "updateNumbersHideZones":
			captureMapAdminConfig.HiddenZonesJson = (string.IsNullOrWhiteSpace(payload) ? "[]" : payload);
			break;
		}
		Cache[orgId] = captureMapAdminConfig;
		PersistToDb(orgId, captureMapAdminConfig);
	}

	private static void HydrateFromDb(int orgId)
	{
		try
		{
			using MySqlCommand mySqlCommand = new MySqlCommand("SELECT payload FROM org_capture_admin WHERE organization_id=@orgId LIMIT 1");
			mySqlCommand.Parameters.AddWithValue("@orgId", orgId);
			using DataTable dataTable = MySQL.QueryRead(mySqlCommand);
			if (dataTable != null && dataTable.Rows.Count > 0)
			{
				string value = dataTable.Rows[0]["payload"]?.ToString();
				if (!string.IsNullOrWhiteSpace(value))
				{
					CaptureMapAdminConfig captureMapAdminConfig = JsonConvert.DeserializeObject<CaptureMapAdminConfig>(value);
					if (captureMapAdminConfig != null)
					{
						Cache[orgId] = captureMapAdminConfig;
						return;
					}
				}
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
		Cache[orgId] = new CaptureMapAdminConfig();
	}

	private static void PersistToDb(int orgId, CaptureMapAdminConfig cfg)
	{
		try
		{
			string value = JsonConvert.SerializeObject(cfg);
			using MySqlCommand mySqlCommand = new MySqlCommand("INSERT INTO org_capture_admin (organization_id, payload) VALUES (@orgId, @payload) ON DUPLICATE KEY UPDATE payload=@payload, updated_at=CURRENT_TIMESTAMP");
			mySqlCommand.Parameters.AddWithValue("@orgId", orgId);
			mySqlCommand.Parameters.AddWithValue("@payload", value);
			MySQL.Query(mySqlCommand);
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	private static List<object> ParseList(string json)
	{
		try
		{
			return JsonConvert.DeserializeObject<List<object>>(json) ?? new List<object>();
		}
		catch
		{
			return new List<object>();
		}
	}

	public static void DeleteForOrg(int orgId)
	{
		Cache.TryRemove(orgId, out CaptureMapAdminConfig _);
		try
		{
			using MySqlCommand mySqlCommand = new MySqlCommand("DELETE FROM org_capture_admin WHERE organization_id=@orgId");
			mySqlCommand.Parameters.AddWithValue("@orgId", orgId);
			MySQL.Query(mySqlCommand);
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}
}
