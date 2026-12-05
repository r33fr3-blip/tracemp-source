using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using Database;
using LinqToDB;
using MySqlConnector;
using NeptuneEvo.Atms;
using NeptuneEvo.Atms.Models;
using NeptuneEvo.Character;
using NeptuneEvo.Core;
using NeptuneEvo.Handles;
using Redage.SDK;

namespace NeptuneEvo.Houses;

public static class PropertyOwnerHelper
{
	public const int StateOwnerUuid = 0;

	private const int WarmupChunkSize = 500;

	public static string ResolveOwnerName(int ownerUuid)
	{
		if (ownerUuid <= 0)
		{
			return string.Empty;
		}
		if (!Main.TryGetPlayerName(ownerUuid, out string name) || string.IsNullOrEmpty(name))
		{
			return string.Empty;
		}
		return name;
	}

	public static void WarmupOwnerNames(IEnumerable<int> ownerUuids)
	{
		if (ownerUuids == null)
		{
			return;
		}
		List<int> list = (from uuid in ownerUuids.Where((int uuid) => uuid > 0).Distinct()
			where !Main.PlayerNames.TryGetValue(uuid, out string value) || string.IsNullOrEmpty(value)
			select uuid).ToList();
		if (list.Count == 0)
		{
			return;
		}
		for (int num = 0; num < list.Count; num += 500)
		{
			List<int> values = list.Skip(num).Take(500).ToList();
			string text = string.Join(",", values);
			try
			{
				using MySqlCommand command = new MySqlCommand
				{
					CommandText = "SELECT `uuid`,`firstname`,`lastname` FROM `characters` WHERE `uuid` IN (" + text + ")"
				};
				using DataTable dataTable = MySQL.QueryRead(command);
				if (dataTable == null || dataTable.Rows.Count == 0)
				{
					continue;
				}
				foreach (DataRow row in dataTable.Rows)
				{
					if (row != null)
					{
						int num2 = Convert.ToInt32(row["uuid"]);
						string text2 = Convert.ToString(row["firstname"]) + "_" + Convert.ToString(row["lastname"]);
						if (!string.IsNullOrEmpty(text2) && !(text2 == "_"))
						{
							Main.PlayerNames[num2] = text2;
							Main.PlayerUUIDs.TryAdd(text2, num2);
						}
					}
				}
			}
			catch (Exception)
			{
			}
		}
	}

	public static void UpdateDisplayOwnerCache(int ownerUuid, string displayName)
	{
		if (ownerUuid <= 0)
		{
			return;
		}
		if (displayName == null)
		{
			displayName = string.Empty;
		}
		foreach (House item in HouseManager.Houses.Where((House h) => h.OwnerUuid == ownerUuid))
		{
			item.SetDisplayOwner(displayName);
		}
		foreach (Business item2 in BusinessManager.BizList.Values.Where((Business b) => b.OwnerUuid == ownerUuid))
		{
			item2.SetDisplayOwner(displayName);
		}
		foreach (AtmData item3 in from a in NeptuneEvo.Atms.Repository.GetAll()
			where a.OwnerUuid == ownerUuid
			select a)
		{
			item3.SetDisplayOwner(displayName);
		}
	}

	public static void ReconcileAllDisplayOwners()
	{
		WarmupOwnerNames((from h in HouseManager.Houses
			where h.OwnerUuid > 0
			select h.OwnerUuid).Concat(from b in BusinessManager.BizList.Values
			where b.OwnerUuid > 0
			select b.OwnerUuid).Concat(from a in NeptuneEvo.Atms.Repository.GetAll()
			where a.OwnerUuid > 0
			select a.OwnerUuid));
		List<int> list = new List<int>();
		foreach (House item in HouseManager.Houses.Where((House h) => h.OwnerUuid > 0))
		{
			string text = ResolveOwnerName(item.OwnerUuid);
			if (!string.IsNullOrEmpty(text) && !(item.Owner == text))
			{
				item.SetDisplayOwner(text, refreshLabel: false);
				list.Add(item.ID);
			}
		}
		List<int> list2 = new List<int>();
		foreach (Business item2 in BusinessManager.BizList.Values.Where((Business b) => b.OwnerUuid > 0))
		{
			string text2 = ResolveOwnerName(item2.OwnerUuid);
			if (!string.IsNullOrEmpty(text2) && !(item2.Owner == text2))
			{
				item2.SetDisplayOwner(text2, refreshLabel: false);
				list2.Add(item2.ID);
			}
		}
		foreach (AtmData item3 in from a in NeptuneEvo.Atms.Repository.GetAll()
			where a.OwnerUuid > 0
			select a)
		{
			string text3 = ResolveOwnerName(item3.OwnerUuid);
			if (!string.IsNullOrEmpty(text3) && item3.Owner != text3)
			{
				item3.SetDisplayOwner(text3);
			}
		}
		if (list.Count > 0)
		{
			HouseManager.ScheduleOwnedLabelsFanOut(list);
		}
		if (list2.Count > 0)
		{
			BusinessManager.ScheduleOwnedLabelsFanOut(list2);
		}
	}

	public static async Task<string> ResolveOwnerNameFromDbAsync(int ownerUuid)
	{
		if (ownerUuid <= 0)
		{
			return string.Empty;
		}
		string text = ResolveOwnerName(ownerUuid);
		if (!string.IsNullOrEmpty(text))
		{
			return text;
		}
		string result;
		await using (ServerBD db = ServerDb.OpenMain())
		{
			var anon = await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(from c in db.Characters
				where c.Uuid == ownerUuid && !c.IsDelete
				select new { c.Firstname, c.Lastname });
			if (anon == null)
			{
				result = string.Empty;
			}
			else
			{
				string text2 = anon.Firstname + "_" + anon.Lastname;
				if (!string.IsNullOrEmpty(text2) && text2 != "_")
				{
					Main.PlayerNames[ownerUuid] = text2;
					Main.PlayerUUIDs.TryAdd(text2, ownerUuid);
				}
				result = text2;
			}
		}
		return result;
	}

	public static void RefreshOwnedPropertyBlips(ExtPlayer player)
	{
		if (!(player == null) && player.IsCharacterData())
		{
			HouseManager.SetupGarageBlipsForPlayer(player);
			BusinessManager.SetupBusinessBlipsForPlayer(player);
		}
	}
}
