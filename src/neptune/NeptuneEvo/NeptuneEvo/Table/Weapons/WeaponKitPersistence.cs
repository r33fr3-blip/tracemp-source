using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Database;
using LinqToDB;
using MySqlConnector;
using NeptuneEvo.Debugs;
using NeptuneEvo.Table.Models;
using NeptuneEvo.Utils;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Redage.SDK;

namespace NeptuneEvo.Table.Weapons;

public static class WeaponKitPersistence
{
	private const string PayloadKey = "tabletKits";

	public static bool TryLoad(TableSideKind side, int ownerId, out List<WeaponKitData> kits)
	{
		kits = new List<WeaponKitData>();
		try
		{
			using ServerBD serverBD = ServerDb.OpenMain();
			string json = ((side != TableSideKind.Fraction) ? (from o in serverBD.Organizations
				where o.Organization == ownerId
				select o.Weapons).FirstOrDefault() : (from f in serverBD.Fractions
				where f.Id == ownerId
				select f.Weapons).FirstOrDefault());
			return TryParse(json, out kits);
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
			return false;
		}
	}

	public static void Save(TableSideKind side, int ownerId, List<WeaponKitData> kits, int nextKitId)
	{
		string json = JsonConvert.SerializeObject(Serialize(kits, nextKitId));
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 2;
			try
			{
				await using ServerBD db = ServerDb.OpenMain();
				if (side != TableSideKind.Fraction)
				{
					await db.Organizations.Where((global::Database.Organizations o) => o.Organization == ownerId).Set((global::Database.Organizations o) => o.Weapons, json).UpdateAsync();
				}
				else
				{
					await db.Fractions.Where((global::Database.Fractions f) => f.Id == ownerId).Set((global::Database.Fractions f) => f.Weapons, json).UpdateAsync();
				}
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Save", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Table\\Weapons\\WeaponKitPersistence.cs", 50) != TaskQueueAdmitResult.Accepted)
		{
			Main.Log.Write("WeaponKitPersistence admit rejected");
		}
	}

	private static WeaponKitStoreDto Serialize(List<WeaponKitData> kits, int nextKitId)
	{
		return new WeaponKitStoreDto
		{
			NextKitId = nextKitId,
			Kits = kits
		};
	}

	internal static bool TryParse(string json, out List<WeaponKitData> kits)
	{
		kits = new List<WeaponKitData>();
		if (string.IsNullOrWhiteSpace(json))
		{
			return false;
		}
		try
		{
			JToken jToken = JToken.Parse(json.Trim());
			if (jToken.Type == JTokenType.Array)
			{
				return TryParseKitArray(jToken, out kits);
			}
			if (jToken.Type != JTokenType.Object)
			{
				return false;
			}
			JToken jToken2 = jToken["tabletKits"];
			if (jToken2 != null)
			{
				if (jToken2.Type == JTokenType.Object)
				{
					return TryParseStore(jToken2.ToObject<WeaponKitStoreDto>(), out kits);
				}
				if (jToken2.Type == JTokenType.Array)
				{
					return TryParseKitArray(jToken2, out kits);
				}
			}
			if (jToken["Kits"] != null || jToken["kits"] != null)
			{
				return TryParseStore(jToken.ToObject<WeaponKitStoreDto>(), out kits);
			}
			return false;
		}
		catch
		{
			return false;
		}
	}

	private static bool TryParseStore(WeaponKitStoreDto? store, out List<WeaponKitData> kits)
	{
		kits = new List<WeaponKitData>();
		if (store?.Kits == null)
		{
			return false;
		}
		foreach (WeaponKitData kit in store.Kits)
		{
			if (kit != null)
			{
				Normalize(kit);
				kits.Add(kit);
			}
		}
		return kits.Count > 0;
	}

	private static bool TryParseKitArray(JToken arrayToken, out List<WeaponKitData> kits)
	{
		kits = new List<WeaponKitData>();
		if (arrayToken == null || arrayToken.Type != JTokenType.Array)
		{
			return false;
		}
		foreach (JToken item in (IEnumerable<JToken>)arrayToken)
		{
			if (item != null && item.Type == JTokenType.Object)
			{
				WeaponKitData weaponKitData = item.ToObject<WeaponKitData>();
				if (weaponKitData != null)
				{
					Normalize(weaponKitData);
					kits.Add(weaponKitData);
				}
			}
		}
		return kits.Count > 0;
	}

	private static void Normalize(WeaponKitData item)
	{
		WeaponKitData weaponKitData = item;
		if (weaponKitData.Name == null)
		{
			weaponKitData.Name = "Набор";
		}
		weaponKitData = item;
		if (weaponKitData.Weapons == null)
		{
			weaponKitData.Weapons = new List<string>();
		}
		weaponKitData = item;
		if (weaponKitData.Access == null)
		{
			weaponKitData.Access = new List<RankToAccess>();
		}
		weaponKitData = item;
		if (weaponKitData.Items == null)
		{
			weaponKitData.Items = new List<WeaponKitItem>();
		}
		weaponKitData = item;
		if (weaponKitData.Ranks == null)
		{
			weaponKitData.Ranks = new List<int>();
		}
		weaponKitData = item;
		if (weaponKitData.Departments == null)
		{
			weaponKitData.Departments = new List<int>();
		}
		weaponKitData = item;
		if (weaponKitData.Usage == null)
		{
			weaponKitData.Usage = new Dictionary<int, WeaponKitUsage>();
		}
	}

	internal static async Task<string> ReadFractionAsync(MySqlConnection connection, MySqlTransaction? tx, int ownerId, TableSideKind side = TableSideKind.Fraction)
	{
		if (tx != null)
		{
			await SqlTransactionTables.RequireInnoDbAsync(connection, tx, SqlExecutionScope.CurrentToken, (side == TableSideKind.Fraction) ? "fractions" : "organizations").ConfigureAwait(continueOnCapturedContext: false);
		}
		string result;
		await using (MySqlCommand command = new MySqlCommand(((side == TableSideKind.Fraction) ? "SELECT `weapons` FROM `fractions` WHERE `id`=@id" : "SELECT `weapons` FROM `organizations` WHERE `organization`=@id") + ((tx == null) ? "" : " FOR UPDATE"), connection, tx))
		{
			command.Parameters.AddWithValue("@id", ownerId);
			object obj = await command.ExecuteScalarAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			if (obj == null)
			{
				throw new InvalidOperationException("fraction_not_found");
			}
			result = ((obj == DBNull.Value) ? "" : (Convert.ToString(obj) ?? ""));
		}
		return result;
	}

	internal static async Task WriteFractionAsync(MySqlConnection connection, MySqlTransaction tx, int ownerId, string previousJson, List<WeaponKitData> kits, TableSideKind side = TableSideKind.Fraction)
	{
		JObject jObject;
		try
		{
			jObject = (string.IsNullOrWhiteSpace(previousJson) ? new JObject() : JObject.Parse(previousJson));
		}
		catch (JsonException)
		{
			jObject = new JObject();
		}
		JObject jObject2 = JObject.FromObject(Serialize(kits, kits.Select((WeaponKitData kit) => kit.Id).DefaultIfEmpty(0).Max() + 1));
		if (jObject["tabletKits"] != null)
		{
			jObject["tabletKits"] = jObject2;
		}
		else
		{
			jObject["Kits"] = jObject2["Kits"];
			jObject["NextKitId"] = jObject2["NextKitId"];
		}
		await using MySqlCommand command = new MySqlCommand((side == TableSideKind.Fraction) ? "UPDATE `fractions` SET `weapons`=@json WHERE `id`=@id" : "UPDATE `organizations` SET `weapons`=@json WHERE `organization`=@id", connection, tx);
		command.Parameters.AddWithValue("@json", jObject.ToString(Formatting.None));
		command.Parameters.AddWithValue("@id", ownerId);
		await command.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
	}
}
