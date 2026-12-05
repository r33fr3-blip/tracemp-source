using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using NeptuneEvo.Core;
using Newtonsoft.Json.Linq;

namespace NeptuneEvo.Events;

public static class PvPWeaponDamageData
{
	private const int DefaultBaseDamage = 25;

	private const float DefaultMaxRange = 55f;

	private const float RangeBuffer = 40f;

	private const float MeleeRangeBuffer = 3f;

	private const string EmbeddedResourceName = "NeptuneEvo.Events.Data.pvp_weapon_damage.json";

	private static readonly object LoadLock;

	private static Dictionary<int, PvPWeaponConfig> _byHash;

	private static Dictionary<int, PvPBoneType> _boneTypeById;

	private static PvPDamageBoneMultipliers _boneMultipliers;

	private static PvPDamageDistanceConfig _distance;

	private static bool _loaded;

	public static PvPDamageDistanceConfig Distance => _distance;

	public static PvPDamageBoneMultipliers BoneMultipliers => _boneMultipliers;

	public static bool IsLoaded => _loaded;

	static PvPWeaponDamageData()
	{
		LoadLock = new object();
		_byHash = new Dictionary<int, PvPWeaponConfig>();
		_boneTypeById = new Dictionary<int, PvPBoneType>();
		_boneMultipliers = new PvPDamageBoneMultipliers();
		_distance = new PvPDamageDistanceConfig();
		Reload(logSuccess: false);
	}

	public static bool Reload(bool logSuccess = true)
	{
		lock (LoadLock)
		{
			string text = null;
			string text2 = null;
			string text3 = ResolveJsonPath();
			if (text3 != null)
			{
				try
				{
					text = File.ReadAllText(text3);
					text2 = text3;
				}
				catch (Exception ex)
				{
					Log("Failed to read pvp_weapon_damage.json (" + text3 + "): " + ex.Message);
				}
			}
			if (text == null)
			{
				text = ReadEmbeddedJson();
				if (text != null)
				{
					text2 = "embedded resource";
				}
			}
			if (text == null)
			{
				Log("pvp_weapon_damage.json not found (disk or embedded) — weapon damage table is empty.");
				_byHash = new Dictionary<int, PvPWeaponConfig>();
				_boneTypeById = new Dictionary<int, PvPBoneType>();
				_loaded = false;
				return false;
			}
			try
			{
				if (!TryParseBalanceJson(text, out PvPDamageJsonRoot root, out Dictionary<int, PvPWeaponConfig> byHash))
				{
					Log("pvp_weapon_damage.json has no weapons (" + text2 + ").");
					_loaded = false;
					return false;
				}
				if (root == null)
				{
					_loaded = false;
					return false;
				}
				_byHash = byHash;
				_distance = root.Distance ?? new PvPDamageDistanceConfig();
				_boneMultipliers = root.BoneMultipliers ?? new PvPDamageBoneMultipliers();
				_boneTypeById = BuildBoneTypeMap(root.BoneGroups);
				_loaded = true;
				if (logSuccess)
				{
					Log($"Loaded {_byHash.Count} weapons from {text2}");
				}
				return true;
			}
			catch (Exception ex2)
			{
				Log("Failed to parse pvp_weapon_damage.json (" + text2 + "): " + ex2.Message);
				_loaded = false;
				return false;
			}
		}
	}

	private static bool TryParseBalanceJson(string jsonText, out PvPDamageJsonRoot? root, out Dictionary<int, PvPWeaponConfig> byHash)
	{
		root = null;
		byHash = new Dictionary<int, PvPWeaponConfig>();
		JObject jObject = JObject.Parse(jsonText);
		PvPDamageJsonRoot pvPDamageJsonRoot = new PvPDamageJsonRoot();
		JToken? jToken = jObject["version"];
		pvPDamageJsonRoot.Version = ((jToken != null) ? jToken.Value<int>() : 2);
		pvPDamageJsonRoot.Distance = jObject["distance"]?.ToObject<PvPDamageDistanceConfig>() ?? new PvPDamageDistanceConfig();
		pvPDamageJsonRoot.BoneMultipliers = jObject["boneMultipliers"]?.ToObject<PvPDamageBoneMultipliers>() ?? new PvPDamageBoneMultipliers();
		pvPDamageJsonRoot.BoneGroups = jObject["boneGroups"]?.ToObject<Dictionary<string, List<int>>>();
		root = pvPDamageJsonRoot;
		JToken jToken2 = jObject["weapons"];
		if (jToken2 == null)
		{
			return false;
		}
		if (jToken2 is JObject jObject2)
		{
			foreach (JProperty item in jObject2.Properties())
			{
				PvPDamageJsonWeaponDef pvPDamageJsonWeaponDef = item.Value.ToObject<PvPDamageJsonWeaponDef>();
				if (pvPDamageJsonWeaponDef != null)
				{
					int key = ((pvPDamageJsonWeaponDef.Hash != 0) ? pvPDamageJsonWeaponDef.Hash : Joaat(item.Name));
					float num = ((pvPDamageJsonWeaponDef.HeadCf > 0f) ? pvPDamageJsonWeaponDef.HeadCf : 1.5f);
					byHash[key] = new PvPWeaponConfig(pvPDamageJsonWeaponDef.Damage, pvPDamageJsonWeaponDef.Range, num, pvPDamageJsonWeaponDef.ShotCount, num, pvPDamageJsonWeaponDef.IsPet, pvPDamageJsonWeaponDef.IsMelee, pvPDamageJsonWeaponDef.Time);
				}
			}
		}
		else if (jToken2 is JArray jArray)
		{
			foreach (JToken item2 in jArray)
			{
				PvPDamageJsonWeapon pvPDamageJsonWeapon = item2.ToObject<PvPDamageJsonWeapon>();
				if (pvPDamageJsonWeapon != null)
				{
					int key2 = ((pvPDamageJsonWeapon.Hash != 0) ? pvPDamageJsonWeapon.Hash : Joaat(pvPDamageJsonWeapon.Name ?? string.Empty));
					float num2;
					if (pvPDamageJsonWeapon.HeadCf > 0f)
					{
						num2 = pvPDamageJsonWeapon.HeadCf;
					}
					else
					{
						num2 = ((pvPDamageJsonWeapon.HeadMultiplier > 0f) ? pvPDamageJsonWeapon.HeadMultiplier : 1.5f);
					}
					byHash[key2] = new PvPWeaponConfig(pvPDamageJsonWeapon.Damage, pvPDamageJsonWeapon.Range, num2, pvPDamageJsonWeapon.ShotCount, num2, pvPDamageJsonWeapon.IsPet, pvPDamageJsonWeapon.IsMelee, pvPDamageJsonWeapon.Time);
				}
			}
		}
		return byHash.Count > 0;
	}

	private static int Joaat(string key)
	{
		if (string.IsNullOrEmpty(key))
		{
			return 0;
		}
		string text = key.ToLowerInvariant();
		uint num = 0u;
		string text2 = text;
		foreach (char c in text2)
		{
			num += c;
			num += num << 10;
			num ^= num >> 6;
		}
		num += num << 3;
		num ^= num >> 11;
		return (int)(num + (num << 15));
	}

	private static string? ReadEmbeddedJson()
	{
		try
		{
			using Stream stream = typeof(PvPWeaponDamageData).Assembly.GetManifestResourceStream("NeptuneEvo.Events.Data.pvp_weapon_damage.json");
			if (stream == null)
			{
				return null;
			}
			using StreamReader streamReader = new StreamReader(stream, Encoding.UTF8);
			return streamReader.ReadToEnd();
		}
		catch
		{
			return null;
		}
	}

	private static string? ResolveJsonPath()
	{
		string path = AppDomain.CurrentDomain.BaseDirectory ?? string.Empty;
		string[] array = new string[2]
		{
			Path.Combine(path, "Events", "Data", "pvp_weapon_damage.json"),
			Path.Combine(path, "pvp_weapon_damage.json")
		};
		foreach (string text in array)
		{
			if (File.Exists(text))
			{
				return text;
			}
		}
		return null;
	}

	private static Dictionary<int, PvPBoneType> BuildBoneTypeMap(Dictionary<string, List<int>>? groups)
	{
		Dictionary<int, PvPBoneType> dictionary = new Dictionary<int, PvPBoneType>();
		if (groups == null)
		{
			return dictionary;
		}
		foreach (KeyValuePair<string, List<int>> group in groups)
		{
			if (!TryParseBoneGroup(group.Key, out var boneType) || group.Value == null)
			{
				continue;
			}
			foreach (int item in group.Value)
			{
				dictionary[item] = boneType;
			}
		}
		return dictionary;
	}

	private static bool TryParseBoneGroup(string key, out PvPBoneType boneType)
	{
		switch (key?.ToLowerInvariant())
		{
		case "leg":
			boneType = PvPBoneType.Leg;
			return true;
		case "torso":
			boneType = PvPBoneType.Torso;
			return true;
		case "head":
			boneType = PvPBoneType.Head;
			return true;
		case "arm":
			boneType = PvPBoneType.Arm;
			return true;
		default:
			boneType = PvPBoneType.Unknown;
			return false;
		}
	}

	public static bool TryGetConfig(int weaponHash, out PvPWeaponConfig config)
	{
		return _byHash.TryGetValue(weaponHash, out config);
	}

	public static int GetShotCount(int weaponHash)
	{
		if (!TryGetConfig(weaponHash, out var config))
		{
			return 1;
		}
		return config.ShotCount;
	}

	public static float GetHitWeight(int weaponHash)
	{
		if (weaponHash == 1119849093 || weaponHash == -1238556825)
		{
			return 0.5f;
		}
		if (!TryGetConfig(weaponHash, out var config))
		{
			return 1f;
		}
		if (config.ShotCount <= 1)
		{
			return 1f;
		}
		return 1f / (float)config.ShotCount;
	}

	public static PvPBoneType GetBoneType(int boneId)
	{
		if (!_boneTypeById.TryGetValue(boneId, out var value))
		{
			return PvPBoneType.Unknown;
		}
		return value;
	}

	public static int GetDamageCap(int weaponHash, bool isHead)
	{
		if (!TryGetConfig(weaponHash, out var config))
		{
			return (int)(25f * (isHead ? 1.5f : 1f) * 1.5f);
		}
		float num = (isHead ? config.HeadMultiplier : 1f);
		return (int)Math.Ceiling((float)config.BaseDamage * num * 1.5f);
	}

	public static float GetMaxRange(int weaponHash)
	{
		if (TryGetConfig(weaponHash, out var config))
		{
			return config.MaxRange + (config.IsMelee ? 3f : 40f);
		}
		if (WeaponRepository.IsSniperCaliberWeapon(weaponHash))
		{
			return 125f;
		}
		return 55f;
	}

	public static int ComputePetDamage(int weaponOrModelHash, int boneId = 0, float distance = 0f)
	{
		return PvPDamageCalculator.ComputeDamage(weaponOrModelHash, boneId, distance);
	}

	private static void Log(string message)
	{
		try
		{
			string text = "logs";
			if (!Directory.Exists(text))
			{
				Directory.CreateDirectory(text);
			}
			File.AppendAllText(Path.Combine(text, "PvPWeaponDamageData.txt"), $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {message}{Environment.NewLine}");
		}
		catch
		{
		}
	}
}
