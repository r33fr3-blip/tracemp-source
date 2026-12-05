using System;
using System.Collections.Generic;
using System.Linq;
using NeptuneEvo.BattlePass.Models;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Table.Tasks.Models;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace NeptuneEvo.Character;

public static class CharacterJsonCodec
{
	private static bool IsSentinel(string value)
	{
		if (!string.IsNullOrEmpty(value))
		{
			return value == "-1";
		}
		return true;
	}

	public static bool IsEmptyDemorgan(DemorganInfo? info)
	{
		if (info == null)
		{
			return true;
		}
		bool flag = info.Items != null && info.Items.Count > 0;
		if (IsSentinel(info.Admin) && IsSentinel(info.Reason))
		{
			return !flag;
		}
		return false;
	}

	public static string? SerializeDemorgan(DemorganInfo? info)
	{
		if (IsEmptyDemorgan(info))
		{
			return null;
		}
		return JsonConvert.SerializeObject(info);
	}

	public static DemorganInfo DeserializeDemorgan(string? json)
	{
		if (IsEmptyWire(json))
		{
			return new DemorganInfo();
		}
		try
		{
			DemorganInfo demorganInfo;
			DemorganInfo result = (demorganInfo = JsonConvert.DeserializeObject<DemorganInfo>(json ?? "") ?? new DemorganInfo());
			if (demorganInfo.Items == null)
			{
				List<DemorganSeizedItem> list = (demorganInfo.Items = new List<DemorganSeizedItem>());
			}
			return result;
		}
		catch
		{
			return new DemorganInfo();
		}
	}

	public static WarnInfo NormalizeWarnInfo(WarnInfo? warnInfo)
	{
		if (warnInfo == null)
		{
			warnInfo = new WarnInfo();
		}
		string[] array = warnInfo.Admin ?? Array.Empty<string>();
		string[] array2 = warnInfo.Reason ?? Array.Empty<string>();
		if (array.Length < 3)
		{
			Array.Resize(ref array, 3);
		}
		if (array2.Length < 3)
		{
			Array.Resize(ref array2, 3);
		}
		for (int i = 0; i < array.Length; i++)
		{
			if (array[i] == null)
			{
				array[i] = "-1";
			}
		}
		for (int j = 0; j < array2.Length; j++)
		{
			if (array2[j] == null)
			{
				array2[j] = "-1";
			}
		}
		warnInfo.Admin = array;
		warnInfo.Reason = array2;
		return warnInfo;
	}

	public static bool IsEmptyWarn(WarnInfo? info, int warns)
	{
		if (warns > 0)
		{
			return false;
		}
		info = NormalizeWarnInfo(info);
		for (int i = 0; i < 3; i++)
		{
			if (!IsSentinel(info.Admin[i]) || !IsSentinel(info.Reason[i]))
			{
				return false;
			}
		}
		return true;
	}

	public static string? SerializeWarn(WarnInfo? info, int warns)
	{
		if (IsEmptyWarn(info, warns))
		{
			return null;
		}
		return JsonConvert.SerializeObject(NormalizeWarnInfo(info));
	}

	public static WarnInfo DeserializeWarn(string? json)
	{
		if (IsEmptyWire(json))
		{
			return NormalizeWarnInfo(new WarnInfo());
		}
		try
		{
			return NormalizeWarnInfo(JsonConvert.DeserializeObject<WarnInfo>(json ?? ""));
		}
		catch
		{
			return NormalizeWarnInfo(new WarnInfo());
		}
	}

	public static bool IsEmptyArrest(ArrestInfo? info)
	{
		if (info == null)
		{
			return true;
		}
		if (string.IsNullOrEmpty(info.By))
		{
			return string.IsNullOrEmpty(info.Reason);
		}
		return false;
	}

	public static string? SerializeArrest(ArrestInfo? info)
	{
		if (IsEmptyArrest(info))
		{
			return null;
		}
		return JsonConvert.SerializeObject(info);
	}

	public static ArrestInfo DeserializeArrest(string? json)
	{
		if (IsEmptyWire(json))
		{
			return new ArrestInfo();
		}
		try
		{
			return JsonConvert.DeserializeObject<ArrestInfo>(json ?? "") ?? new ArrestInfo();
		}
		catch
		{
			return new ArrestInfo();
		}
	}

	public static bool IsEmptyHair(DateTime lastHairChangeTime)
	{
		if (!(lastHairChangeTime <= DateTime.MinValue))
		{
			return lastHairChangeTime.Year < 2000;
		}
		return true;
	}

	public static string? SerializeHair(DateTime lastHairChangeTime)
	{
		if (IsEmptyHair(lastHairChangeTime))
		{
			return null;
		}
		return JsonConvert.SerializeObject(new
		{
			LastHairChangeTime = lastHairChangeTime
		});
	}

	public static DateTime DeserializeHair(string? json)
	{
		try
		{
			if (string.IsNullOrWhiteSpace(json) || json.Trim().Equals("null", StringComparison.OrdinalIgnoreCase) || json.Trim().Equals("undefined", StringComparison.OrdinalIgnoreCase))
			{
				return DateTime.MinValue;
			}
			Dictionary<string, object> dictionary = JsonConvert.DeserializeObject<Dictionary<string, object>>(json ?? "");
			if (dictionary != null && dictionary.ContainsKey("LastHairChangeTime"))
			{
				if (dictionary["LastHairChangeTime"] is DateTime result)
				{
					return result;
				}
				if (dictionary["LastHairChangeTime"] is string s && DateTime.TryParse(s, out var result2))
				{
					return result2;
				}
			}
		}
		catch
		{
		}
		return DateTime.MinValue;
	}

	public static bool IsEmptyMission(MissionData? data)
	{
		if (data == null)
		{
			return true;
		}
		if (data.Tasks == null || data.Tasks.Count == 0)
		{
			return data.Select < 0;
		}
		return false;
	}

	public static string? SerializeMission(MissionData? data)
	{
		if (IsEmptyMission(data))
		{
			return null;
		}
		return JsonConvert.SerializeObject(data);
	}

	public static MissionData DeserializeMission(string? json)
	{
		if (IsEmptyWire(json))
		{
			return new MissionData();
		}
		try
		{
			return JsonConvert.DeserializeObject<MissionData>(json ?? "") ?? new MissionData();
		}
		catch
		{
			return new MissionData();
		}
	}

	public static Dictionary<int, int>? CompactJobSkills(Dictionary<int, int>? skills)
	{
		if (skills == null || skills.Count == 0)
		{
			return null;
		}
		Dictionary<int, int> dictionary = skills.Where((KeyValuePair<int, int> kv) => kv.Value != 0).ToDictionary((KeyValuePair<int, int> kv) => kv.Key, (KeyValuePair<int, int> kv) => kv.Value);
		if (dictionary.Count != 0)
		{
			return dictionary;
		}
		return null;
	}

	public static string? SerializeJobSkills(Dictionary<int, int>? skills)
	{
		Dictionary<int, int> dictionary = CompactJobSkills(skills);
		if (dictionary != null)
		{
			return JsonConvert.SerializeObject(dictionary);
		}
		return null;
	}

	public static Dictionary<int, int> DeserializeJobSkills(string? json)
	{
		if (IsEmptyWire(json))
		{
			return new Dictionary<int, int>();
		}
		try
		{
			return JsonConvert.DeserializeObject<Dictionary<int, int>>(json ?? "") ?? new Dictionary<int, int>();
		}
		catch
		{
			return new Dictionary<int, int>();
		}
	}

	public static bool IsEmptyFractionTask(TableTaskPlayerData? task)
	{
		if (task != null)
		{
			if (task.Count == 0)
			{
				return !task.Success;
			}
			return false;
		}
		return true;
	}

	public static TableTaskPlayerData[]? CompactFractionTasks(IEnumerable<TableTaskPlayerData>? tasks)
	{
		if (tasks == null)
		{
			return null;
		}
		TableTaskPlayerData[] array = tasks.Where((TableTaskPlayerData t) => !IsEmptyFractionTask(t)).ToArray();
		if (array.Length != 0)
		{
			return array;
		}
		return null;
	}

	public static string? SerializeFractionTasks(IEnumerable<TableTaskPlayerData>? tasks)
	{
		TableTaskPlayerData[] array = CompactFractionTasks(tasks);
		if (array != null)
		{
			return JsonConvert.SerializeObject(array);
		}
		return null;
	}

	public static TableTaskPlayerData[] DeserializeFractionTasks(string? json)
	{
		if (IsEmptyWire(json))
		{
			return Array.Empty<TableTaskPlayerData>();
		}
		try
		{
			return JsonConvert.DeserializeObject<TableTaskPlayerData[]>(json ?? "") ?? Array.Empty<TableTaskPlayerData>();
		}
		catch
		{
			return Array.Empty<TableTaskPlayerData>();
		}
	}

	public static string? SerializeWanted(WantedLevel? wanted)
	{
		if (wanted != null)
		{
			return JsonConvert.SerializeObject(wanted);
		}
		return null;
	}

	public static WantedLevel? DeserializeWanted(string? json)
	{
		if (IsEmptyWire(json))
		{
			return null;
		}
		try
		{
			WantedLevel wantedLevel = JsonConvert.DeserializeObject<WantedLevel>(json ?? "");
			if (wantedLevel == null || wantedLevel.Level <= 0)
			{
				return null;
			}
			if (wantedLevel.Level > 5)
			{
				wantedLevel.Level = 5;
			}
			return wantedLevel;
		}
		catch
		{
			return null;
		}
	}

	public static string? SerializeStarterPacks(List<int>? packs)
	{
		if (packs == null || packs.Count == 0)
		{
			return null;
		}
		return JsonConvert.SerializeObject(packs);
	}

	public static List<bool> DeserializeLicenses(string? json)
	{
		return DeserializeBoolFlags(json, 10, 10);
	}

	public static List<bool> DeserializeAchievements(string? json)
	{
		return DeserializeBoolFlags(json, 10);
	}

	public static string? NullIfEmpty(string? value)
	{
		if (!string.IsNullOrWhiteSpace(value))
		{
			return value.Trim();
		}
		return null;
	}

	public static string? NullIfEmptyWedding(string? value)
	{
		if (string.IsNullOrWhiteSpace(value))
		{
			return null;
		}
		string text = value.Trim();
		if (!(text == "0"))
		{
			return text;
		}
		return null;
	}

	public static bool IsJunkRefcode(string? value)
	{
		if (string.IsNullOrWhiteSpace(value))
		{
			return true;
		}
		string text = value.Trim();
		if (text.IndexOf('{') < 0 && text.IndexOf('}') < 0)
		{
			return text.IndexOf(':') >= 0;
		}
		return true;
	}

	public static string? NullIfEmptyRefcode(string? value)
	{
		if (value == null || IsJunkRefcode(value))
		{
			return null;
		}
		return value.Trim();
	}

	public static string? BanReasonForDb(bool banned, string? reason)
	{
		if (!banned)
		{
			return null;
		}
		return NullIfEmpty(reason);
	}

	public static string CoalesceEmpty(string? value)
	{
		return value ?? "";
	}

	private static bool IsEmptyWire(string? json)
	{
		if (string.IsNullOrWhiteSpace(json))
		{
			return true;
		}
		string text = json.Trim();
		if (!text.Equals("null", StringComparison.OrdinalIgnoreCase) && !text.Equals("undefined", StringComparison.OrdinalIgnoreCase) && !(text == "{}"))
		{
			return text == "[]";
		}
		return true;
	}

	public static List<int> DeserializeStarterPacks(string? json)
	{
		if (IsEmptyWire(json))
		{
			return new List<int>();
		}
		try
		{
			return JsonConvert.DeserializeObject<List<int>>(json ?? "") ?? new List<int>();
		}
		catch
		{
			return new List<int>();
		}
	}

	public static string? SerializeBoolFlags(IList<bool>? flags)
	{
		if (flags == null || flags.Count == 0)
		{
			return null;
		}
		List<int> list = new List<int>();
		for (int i = 0; i < flags.Count; i++)
		{
			if (flags[i])
			{
				list.Add(i);
			}
		}
		if (list.Count != 0)
		{
			return JsonConvert.SerializeObject(list);
		}
		return null;
	}

	public static List<bool> DeserializeBoolFlags(string? json, int emptyCount, int padTo = 0)
	{
		if (IsEmptyWire(json))
		{
			return CreateFalseList(emptyCount);
		}
		try
		{
			JToken jToken = JToken.Parse(json ?? "");
			if (jToken == null || jToken.Type != JTokenType.Array)
			{
				return CreateFalseList(emptyCount);
			}
			JArray jArray = (JArray)jToken;
			if (jArray.Count == 0)
			{
				return CreateFalseList(emptyCount);
			}
			if (jArray.All((JToken t) => t.Type == JTokenType.Boolean))
			{
				List<bool> list = jArray.Select((JToken t) => t.Value<bool>()).ToList();
				if (padTo > 0)
				{
					while (list.Count < padTo)
					{
						list.Add(item: false);
					}
				}
				return list;
			}
			if (jArray.All((JToken t) => t.Type == JTokenType.Integer))
			{
				List<int> list2 = (from t in jArray
					select t.Value<int>() into i
					where i >= 0
					select i).ToList();
				int num = Math.Max(emptyCount, padTo);
				if (list2.Count > 0)
				{
					num = Math.Max(num, list2.Max() + 1);
				}
				List<bool> list3 = CreateFalseList(num);
				foreach (int item in list2)
				{
					if (item < list3.Count)
					{
						list3[item] = true;
					}
				}
				return list3;
			}
		}
		catch
		{
		}
		return CreateFalseList(emptyCount);
	}

	private static List<bool> CreateFalseList(int count)
	{
		List<bool> list = new List<bool>(Math.Max(0, count));
		for (int i = 0; i < count; i++)
		{
			list.Add(item: false);
		}
		return list;
	}
}
