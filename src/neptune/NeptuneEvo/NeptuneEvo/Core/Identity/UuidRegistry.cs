using System;
using System.Collections.Concurrent;
using System.Data;
using MySqlConnector;
using Redage.SDK;

namespace NeptuneEvo.Core.Identity;

public static class UuidRegistry
{
	private static readonly nLog Log = new nLog("Identity.UuidRegistry");

	private static readonly ConcurrentDictionary<int, byte> Registry = new ConcurrentDictionary<int, byte>();

	public static int Count => Registry.Count;

	public static bool IsCached(int uuid)
	{
		if (uuid > 0)
		{
			return Registry.ContainsKey(uuid);
		}
		return false;
	}

	public static bool Contains(int uuid)
	{
		if (uuid <= 0)
		{
			return false;
		}
		if (Registry.ContainsKey(uuid))
		{
			return true;
		}
		if (Trigger.IsOnMainThread)
		{
			return false;
		}
		try
		{
			using MySqlCommand mySqlCommand = new MySqlCommand
			{
				CommandText = "SELECT 1 FROM `characters` WHERE `uuid`=@uuid LIMIT 1"
			};
			mySqlCommand.Parameters.AddWithValue("@uuid", uuid);
			using DataTable dataTable = MySQL.QueryRead(mySqlCommand);
			if (dataTable != null && dataTable.Rows.Count > 0)
			{
				Registry.TryAdd(uuid, 0);
				return true;
			}
		}
		catch (Exception arg)
		{
			Log.Write($"ContainsUuid Exception: {arg}");
		}
		return false;
	}

	public static bool TryAdd(int uuid)
	{
		return Registry.TryAdd(uuid, 0);
	}

	public static bool TryRemove(int uuid)
	{
		byte value;
		return Registry.TryRemove(uuid, out value);
	}
}
