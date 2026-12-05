using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data;
using MySqlConnector;
using Redage.SDK;

namespace NeptuneEvo.Core.Identity;

public static class IdentityLookup
{
	private static readonly nLog Log = new nLog("Identity.IdentityLookup");

	public static ConcurrentDictionary<string, int> RefCodes { get; } = new ConcurrentDictionary<string, int>();

	public static ConcurrentDictionary<int, string> PlayerNames { get; } = new ConcurrentDictionary<int, string>();

	public static ConcurrentDictionary<int, int> PlayerBankAccs { get; } = new ConcurrentDictionary<int, int>();

	public static ConcurrentDictionary<int, int> BankIdToUuid { get; } = new ConcurrentDictionary<int, int>();

	public static ConcurrentDictionary<string, int> PlayerUUIDs { get; } = new ConcurrentDictionary<string, int>();

	public static ConcurrentDictionary<int, int> SimCards { get; } = new ConcurrentDictionary<int, int>();

	public static bool IsKnownPlayerName(string name)
	{
		int uuid;
		return TryGetUuidByName(name, out uuid);
	}

	public static string? GetPlayerName(int uuid)
	{
		if (!TryGetPlayerName(uuid, out string name))
		{
			return null;
		}
		return name;
	}

	public static bool TryGetPlayerName(int uuid, out string? name)
	{
		name = null;
		if (uuid <= 0)
		{
			return false;
		}
		if (PlayerNames.TryGetValue(uuid, out name) && !string.IsNullOrEmpty(name))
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
				CommandText = "SELECT `firstname`,`lastname` FROM `characters` WHERE `uuid`=@uuid LIMIT 1"
			};
			mySqlCommand.Parameters.AddWithValue("@uuid", uuid);
			using DataTable dataTable = MySQL.QueryRead(mySqlCommand);
			if (dataTable == null || dataTable.Rows.Count == 0)
			{
				name = null;
				return false;
			}
			string text = Convert.ToString(dataTable.Rows[0]["firstname"]);
			string text2 = Convert.ToString(dataTable.Rows[0]["lastname"]);
			name = text + "_" + text2;
			PlayerNames[uuid] = name;
			PlayerUUIDs.TryAdd(name, uuid);
			return true;
		}
		catch (Exception arg)
		{
			Log.Write($"TryGetPlayerName Exception: {arg}");
			name = null;
			return false;
		}
	}

	public static bool TryGetUuidByName(string name, out int uuid)
	{
		uuid = 0;
		if (string.IsNullOrEmpty(name))
		{
			return false;
		}
		if (PlayerUUIDs.TryGetValue(name, out uuid) && uuid > 0)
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
				CommandText = "SELECT `uuid`,`firstname`,`lastname` FROM `characters` WHERE CONCAT(`firstname`,'_',`lastname`)=@name LIMIT 1"
			};
			mySqlCommand.Parameters.AddWithValue("@name", name);
			using DataTable dataTable = MySQL.QueryRead(mySqlCommand);
			if (dataTable == null || dataTable.Rows.Count == 0)
			{
				uuid = 0;
				return false;
			}
			uuid = Convert.ToInt32(dataTable.Rows[0]["uuid"]);
			string text = Convert.ToString(dataTable.Rows[0]["firstname"]) + "_" + Convert.ToString(dataTable.Rows[0]["lastname"]);
			PlayerNames.TryAdd(uuid, text);
			PlayerUUIDs.TryAdd(text, uuid);
			if (!string.Equals(name, text, StringComparison.Ordinal))
			{
				PlayerUUIDs.TryAdd(name, uuid);
			}
			return uuid > 0;
		}
		catch (Exception arg)
		{
			Log.Write($"TryGetUuidByName Exception: {arg}");
			uuid = 0;
			return false;
		}
	}

	public static bool TryGetSimUuid(int sim, out int uuid)
	{
		uuid = 0;
		if (sim == -1)
		{
			return false;
		}
		if (SimCards.TryGetValue(sim, out uuid) && uuid > 0)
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
				CommandText = "SELECT `uuid` FROM `characters` WHERE `sim`=@sim AND `sim`<>-1 LIMIT 1"
			};
			mySqlCommand.Parameters.AddWithValue("@sim", sim);
			using DataTable dataTable = MySQL.QueryRead(mySqlCommand);
			if (dataTable == null || dataTable.Rows.Count == 0)
			{
				uuid = 0;
				return false;
			}
			uuid = Convert.ToInt32(dataTable.Rows[0]["uuid"]);
			if (uuid > 0)
			{
				SimCards.TryAdd(sim, uuid);
			}
			return uuid > 0;
		}
		catch (Exception arg)
		{
			Log.Write($"TryGetSimUuid Exception: {arg}");
			uuid = 0;
			return false;
		}
	}

	public static bool TryGetSimByUuid(int uuid, out int sim)
	{
		sim = -1;
		if (uuid <= 0)
		{
			return false;
		}
		foreach (KeyValuePair<int, int> simCard in SimCards)
		{
			if (simCard.Value == uuid)
			{
				sim = simCard.Key;
				return true;
			}
		}
		if (Trigger.IsOnMainThread)
		{
			return false;
		}
		try
		{
			using MySqlCommand mySqlCommand = new MySqlCommand
			{
				CommandText = "SELECT `sim` FROM `characters` WHERE `uuid`=@uuid AND `sim`<>-1 LIMIT 1"
			};
			mySqlCommand.Parameters.AddWithValue("@uuid", uuid);
			using DataTable dataTable = MySQL.QueryRead(mySqlCommand);
			if (dataTable == null || dataTable.Rows.Count == 0)
			{
				sim = -1;
				return false;
			}
			sim = Convert.ToInt32(dataTable.Rows[0]["sim"]);
			if (sim != -1)
			{
				SimCards.TryAdd(sim, uuid);
			}
			return sim != -1;
		}
		catch (Exception arg)
		{
			Log.Write($"TryGetSimByUuid Exception: {arg}");
			sim = -1;
			return false;
		}
	}

	public static bool TryGetBankId(int uuid, out int bankId)
	{
		bankId = 0;
		if (uuid <= 0)
		{
			return false;
		}
		if (PlayerBankAccs.TryGetValue(uuid, out bankId) && bankId > 0)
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
				CommandText = "SELECT `bank` FROM `characters` WHERE `uuid`=@uuid LIMIT 1"
			};
			mySqlCommand.Parameters.AddWithValue("@uuid", uuid);
			using DataTable dataTable = MySQL.QueryRead(mySqlCommand);
			if (dataTable == null || dataTable.Rows.Count == 0)
			{
				bankId = 0;
				return false;
			}
			bankId = Convert.ToInt32(dataTable.Rows[0]["bank"]);
			if (bankId > 0)
			{
				RegisterPersonalBank(uuid, bankId);
			}
			return bankId > 0;
		}
		catch (Exception arg)
		{
			Log.Write($"TryGetBankId Exception: {arg}");
			bankId = 0;
			return false;
		}
	}

	public static bool TryGetUuidByBankId(int bankId, out int uuid)
	{
		uuid = 0;
		if (bankId <= 0)
		{
			return false;
		}
		if (BankIdToUuid.TryGetValue(bankId, out uuid) && uuid > 0)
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
				CommandText = "SELECT `uuid` FROM `characters` WHERE `bank`=@bank LIMIT 1"
			};
			mySqlCommand.Parameters.AddWithValue("@bank", bankId);
			using DataTable dataTable = MySQL.QueryRead(mySqlCommand);
			if (dataTable == null || dataTable.Rows.Count == 0)
			{
				uuid = 0;
				return false;
			}
			uuid = Convert.ToInt32(dataTable.Rows[0]["uuid"]);
			if (uuid > 0)
			{
				RegisterPersonalBank(uuid, bankId);
			}
			return uuid > 0;
		}
		catch (Exception arg)
		{
			Log.Write($"TryGetUuidByBankId Exception: {arg}");
			uuid = 0;
			return false;
		}
	}

	public static bool TryGetRefCodeUuid(string code, out int uuid)
	{
		uuid = 0;
		if (string.IsNullOrEmpty(code))
		{
			return false;
		}
		if (RefCodes.TryGetValue(code, out uuid) && uuid > 0)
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
				CommandText = "SELECT `uuid` FROM `characters` WHERE `refcode`=@code LIMIT 1"
			};
			mySqlCommand.Parameters.AddWithValue("@code", code);
			using DataTable dataTable = MySQL.QueryRead(mySqlCommand);
			if (dataTable == null || dataTable.Rows.Count == 0)
			{
				uuid = 0;
				return false;
			}
			uuid = Convert.ToInt32(dataTable.Rows[0]["uuid"]);
			if (uuid > 0)
			{
				RefCodes.TryAdd(code, uuid);
			}
			return uuid > 0;
		}
		catch (Exception arg)
		{
			Log.Write($"TryGetRefCodeUuid Exception: {arg}");
			uuid = 0;
			return false;
		}
	}

	public static void RegisterPersonalBank(int uuid, int bankId)
	{
		if (uuid > 0 && bankId > 0)
		{
			if (PlayerBankAccs.TryGetValue(uuid, out var value) && value > 0 && value != bankId)
			{
				BankIdToUuid.TryRemove(value, out var _);
			}
			PlayerBankAccs[uuid] = bankId;
			BankIdToUuid[bankId] = uuid;
		}
	}

	public static void UnregisterPersonalBank(int uuid)
	{
		if (uuid > 0 && PlayerBankAccs.TryRemove(uuid, out var value) && value > 0)
		{
			BankIdToUuid.TryRemove(value, out var _);
		}
	}
}
