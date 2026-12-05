using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using Newtonsoft.Json.Linq;

namespace NeptuneEvo.Chars;

public static class WeaponModificationCatalog
{
	public static readonly Dictionary<uint, wComponentsData> Components = Load();

	private static Dictionary<uint, wComponentsData> Load()
	{
		using Stream stream = typeof(WeaponModificationCatalog).Assembly.GetManifestResourceStream("NeptuneEvo.WeaponModules.json") ?? throw new InvalidOperationException("Weapon module catalog missing");
		using StreamReader streamReader = new StreamReader(stream);
		JObject jObject = JObject.Parse(streamReader.ReadToEnd());
		Dictionary<uint, wComponentsData> dictionary = new Dictionary<uint, wComponentsData>();
		foreach (JProperty item2 in ((JObject)jObject["legacyComponents"]).Properties())
		{
			Dictionary<uint, wComponentData> dictionary2 = new Dictionary<uint, wComponentData>();
			foreach (JProperty item3 in ((JObject)item2.Value["Components"]).Properties())
			{
				wComponentsType type = (wComponentsType)item3.Value.Value<int>("Type");
				ItemId item = (Enum.TryParse<ItemId>("c" + type, out var result) ? result : ItemId.Debug);
				dictionary2[uint.Parse(item3.Name)] = new wComponentData(item3.Value.Value<string>("Name"), item3.Value.Value<string>("Desc"), item3.Value.Value<int>("Price"), type)
				{
					Item = item
				};
			}
			dictionary[uint.Parse(item2.Name)] = new wComponentsData(item2.Value.Value<int>("Count"), dictionary2);
		}
		foreach (JProperty item4 in ((JObject)jObject["weapons"]).Properties())
		{
			uint key = item4.Value.Value<uint>("weaponHash");
			Dictionary<uint, wComponentData> dictionary3 = ((dictionary.TryGetValue(key, out var value) && value.Components != null) ? value.Components : new Dictionary<uint, wComponentData>());
			foreach (JToken item5 in (JArray)item4.Value["attachments"])
			{
				int num = item5.Value<int>("id");
				JToken jToken = jObject["items"][num.ToString()];
				dictionary3[item5.Value<uint>("componentHash")] = new wComponentData(jToken.Value<string>("titleRussian"), jToken.Value<string>("descriptionRussian"), 0, (wComponentsType)item5.Value<int>("type"))
				{
					Item = (ItemId)item5.Value<int>("itemId"),
					ClipSize = item5.Value<int?>("clipSize").GetValueOrDefault()
				};
			}
			dictionary[key] = new wComponentsData(dictionary3.Values.Select((wComponentData part) => Slot(part.Type)).Distinct().Count(), dictionary3)
			{
				DefaultClipSize = item4.Value.Value<int>("defaultClipSize")
			};
		}
		return dictionary;
	}

	private static wComponentsType Slot(wComponentsType type)
	{
		if (type != wComponentsType.ArmorPiercingClip)
		{
			return type;
		}
		return wComponentsType.Clip;
	}

	public static bool SameSlot(wComponentsType first, wComponentsType second)
	{
		return Slot(first) == Slot(second);
	}

	public static bool Matches(ItemId item, wComponentData component)
	{
		if (component.Item != item)
		{
			if (item == ItemId.cScope)
			{
				return component.Item == ItemId.HolographicSight;
			}
			return false;
		}
		return true;
	}

	public static bool HasArmorPiercing(InventoryItemData weapon)
	{
		uint hash = (uint)WeaponRepository.GetHash(weapon.ItemId.ToString());
		if (Components.TryGetValue(hash, out wComponentsData config) && config.Components != null && Repository.ItemsData.TryGetValue($"weapon_{weapon.SqlId}", out ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>> value) && value != null && value.TryGetValue("weapon", out var value2))
		{
			return value2.Values.Any((InventoryItemData item) =>
			{
				if (item.Count > 0 && item.ItemId == ItemId.cArmorPiercingClip)
				{
					string[] array = item.Data?.Split('_');
					if (array != null && array.Length == 2 && uint.TryParse(array[0], out var result) && result == hash && uint.TryParse(array[1], out var result2) && config.Components.TryGetValue(result2, out wComponentData value3))
					{
						return value3.Type == wComponentsType.ArmorPiercingClip;
					}
				}
				return false;
			});
		}
		return false;
	}
}
