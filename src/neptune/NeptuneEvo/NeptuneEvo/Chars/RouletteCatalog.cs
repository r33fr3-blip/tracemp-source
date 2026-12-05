using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Database;
using LinqToDB;
using NeptuneEvo.ArmorSkins;
using NeptuneEvo.Chars.Animations;
using NeptuneEvo.Chars.Animations.Classes;
using NeptuneEvo.Chars.Animations.Players;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.DeathScreens;
using NeptuneEvo.Events;
using NeptuneEvo.Inventory.Consumables;
using NeptuneEvo.Premium;
using NeptuneEvo.Utils.Sync;
using Newtonsoft.Json.Linq;

namespace NeptuneEvo.Chars;

internal static class RouletteCatalog
{
	private static readonly JObject AnimationNames = ReadNames("NeptuneEvo.AnimationNames.json");

	private static readonly JObject DeathScreenNames = (ReadNames("NeptuneEvo.DeathScreenCatalog.json")["names"] as JObject) ?? throw new InvalidDataException("Missing death screen names");

	private static JObject ReadNames(string resource)
	{
		using Stream stream = typeof(RouletteCatalog).Assembly.GetManifestResourceStream(resource) ?? throw new InvalidDataException("Missing catalog " + resource);
		using StreamReader streamReader = new StreamReader(stream);
		return JObject.Parse(streamReader.ReadToEnd());
	}

	public static async Task<List<RouletteCaseData>> LoadAsync()
	{
		ArmorSkinCatalog.Reload();
		List<RouletteCaseData> cases = await RouletteCaseStore.LoadAsync().ConfigureAwait(continueOnCapturedContext: false);
		if (cases.Any((RouletteCaseData c) => c == null || c.CaseId < 0 || c.CaseId > 255) || cases.Select((RouletteCaseData c) => c.CaseId).Distinct().Count() != cases.Count)
		{
			throw new InvalidDataException("Invalid or duplicate case IDs");
		}
		Dictionary<int, RouletteCaseData> byId = cases.ToDictionary((RouletteCaseData c) => c.CaseId);
		foreach (RouletteCaseData item2 in cases)
		{
			if (string.IsNullOrWhiteSpace(item2.Name) || item2.Price < 0 || item2.PriceRub < 0 || item2.ReturnTC < 0 || item2.Discount < 0 || item2.Discount > 100 || item2.Limit < 0 || item2.Sold < 0 || (item2.StartsAt.HasValue && item2.EndsAt.HasValue && item2.StartsAt >= item2.EndsAt))
			{
				throw new InvalidDataException($"caseId={item2.CaseId}: invalid metadata");
			}
		}
		foreach (RouletteCaseData item3 in cases)
		{
			item3.RouletteItemsData = new List<RouletteItemData>();
			item3.RouletteItemsDataFemale = new List<RouletteItemData>();
		}
		List<RouletteCaseData> result;
		await using (ConfigBD db = ServerDb.OpenConfig())
		{
			foreach (Roulettes item4 in await LinqToDBAsyncCompatibility.ToListAsync(db.Roulette.OrderBy((Roulettes r) => r.AutoId)))
			{
				if (!item4.CaseId.HasValue || !byId.TryGetValue(item4.CaseId.Value, out var value))
				{
					throw new InvalidDataException($"roulette autoId={item4.AutoId}: unknown caseId");
				}
				try
				{
					if (!item4.ReturnTC.HasValue || item4.ReturnTC < 0 || !item4.Percent.HasValue || item4.Percent < 0 || !item4.Color.HasValue || item4.Color < 0 || item4.Color > 5)
					{
						throw new InvalidDataException("Invalid prize columns");
					}
					JObject jObject = JObject.Parse(item4.RewardData);
					bool[] array = new bool[2] { true, false };
					foreach (bool flag in array)
					{
						JToken jToken = jObject;
						if (item4.RewardType == RouletteRewardType.Clothing || item4.RewardType == RouletteRewardType.ArmorSkin)
						{
							if (!jObject.ContainsKey("male") && !jObject.ContainsKey("female"))
							{
								throw new InvalidDataException("Missing male/female reward");
							}
							jToken = jObject[flag ? "male" : "female"];
							if (jToken == null || jToken.Type == JTokenType.Null)
							{
								continue;
							}
						}
						List<JToken> list = Variants(item4.RewardType, jToken, flag).ToList();
						foreach (JToken item5 in list)
						{
							Validate(item4.RewardType, item5, flag, byId);
							if (item4.RewardType == RouletteRewardType.Bundle)
							{
								ResolveBundleNames(item5, flag, byId);
							}
							RouletteItemData item = new RouletteItemData(ResolveRewardName(item4.Name, item4.RewardType, item5, flag, byId), ResolveRewardImage(item4.Image, item4.RewardType, item5, flag, byId), item4.ReturnTC.Value, item4.Percent.Value, (RouletteColor)item4.Color.Value)
							{
								RewardId = item4.AutoId,
								RewardType = item4.RewardType,
								RewardData = item5,
								Weight = (decimal)item4.Percent.Value / (decimal)list.Count,
								Variant = list.IndexOf(item5),
								GenderMale = flag
							};
							(flag ? value.RouletteItemsData : value.RouletteItemsDataFemale).Add(item);
						}
					}
				}
				catch (Exception ex)
				{
					throw new InvalidDataException($"roulette autoId={item4.AutoId}: {ex.Message}", ex);
				}
			}
			foreach (RouletteCaseData item6 in cases)
			{
				List<RouletteItemData>[] array2 = new List<RouletteItemData>[2] { item6.RouletteItemsData, item6.RouletteItemsDataFemale };
				for (int num = 0; num < array2.Length; num++)
				{
					if (array2[num].Sum((RouletteItemData r) => r.Weight) > 2147483647m)
					{
						throw new InvalidDataException($"caseId={item6.CaseId}: weight overflow");
					}
				}
			}
			result = cases;
		}
		return result;
	}

	public static RouletteRewardType RewardType(string? type)
	{
		return type switch
		{
			"item" => RouletteRewardType.Item, 
			"clothing" => RouletteRewardType.Clothing, 
			"premium" => RouletteRewardType.Premium, 
			"armor_skin" => RouletteRewardType.ArmorSkin, 
			"vehicle" => RouletteRewardType.Vehicle, 
			"animation" => RouletteRewardType.Animation, 
			"rubles" => RouletteRewardType.Rubles, 
			"trace_coins" => RouletteRewardType.TraceCoins, 
			"cash" => RouletteRewardType.Cash, 
			"music" => RouletteRewardType.Music, 
			"death_screen" => RouletteRewardType.DeathScreen, 
			"case" => RouletteRewardType.Case, 
			"bundle" => RouletteRewardType.Bundle, 
			_ => throw new InvalidDataException("Unknown reward type " + type), 
		};
	}

	public static JToken GenderData(RouletteRewardType type, JToken data, bool male)
	{
		if (data == null)
		{
			throw new InvalidDataException("Missing reward data");
		}
		bool flag = ((type == RouletteRewardType.Clothing || type == RouletteRewardType.ArmorSkin) ? true : false);
		if (flag && data is JObject jObject && (jObject.ContainsKey("male") || jObject.ContainsKey("female")))
		{
			return data[male ? "male" : "female"] ?? JValue.CreateNull();
		}
		return data;
	}

	public static IEnumerable<JToken> Variants(RouletteRewardType type, JToken data, bool male)
	{
		if (data.Type == JTokenType.Null)
		{
			yield break;
		}
		if (type != RouletteRewardType.Clothing || !(data is JArray jArray))
		{
			yield return data.DeepClone();
			yield break;
		}
		List<JArray> list = new List<JArray>
		{
			new JArray()
		};
		foreach (JToken item in jArray)
		{
			if (item["textures"] != null && (!(item["textures"] is JArray) || item["texture"] != null))
			{
				throw new InvalidDataException("Use texture or a textures array");
			}
			JArray jArray2 = (item["textures"] as JArray) ?? new JArray(((int?)item["texture"]).GetValueOrDefault());
			if (jArray2.Count == 0 || jArray2.Count > 256 || jArray2.Any((JToken t) => t.Type != JTokenType.Integer) || jArray2.Distinct(JToken.EqualityComparer).Count() != jArray2.Count)
			{
				throw new InvalidDataException("Invalid clothing textures array");
			}
			List<JArray> list2 = new List<JArray>();
			foreach (JArray item2 in list)
			{
				foreach (JToken item3 in jArray2)
				{
					if (list2.Count >= 256)
					{
						throw new InvalidDataException("Clothing variant budget exceeded");
					}
					JObject jObject = (JObject)item.DeepClone();
					jObject.Remove("textures");
					jObject["texture"] = item3.DeepClone();
					JArray jArray3 = (JArray)item2.DeepClone();
					jArray3.Add(jObject);
					list2.Add(jArray3);
				}
			}
			list = list2;
		}
		foreach (JArray item4 in list)
		{
			yield return item4;
		}
	}

	private static void ResolveBundleNames(JToken data, bool male, IReadOnlyDictionary<int, RouletteCaseData> cases)
	{
		JToken[] array = ((JArray)data["rewards"]).ToArray();
		foreach (JToken jToken in array)
		{
			RouletteRewardType rouletteRewardType = RewardType((string?)jToken["type"]);
			JToken jToken2 = GenderData(rouletteRewardType, jToken["data"], male);
			if (jToken2.Type == JTokenType.Null)
			{
				jToken.Remove();
				continue;
			}
			jToken["name"] = ResolveRewardName((string?)jToken["name"], rouletteRewardType, jToken2, male, cases);
			if (rouletteRewardType == RouletteRewardType.Bundle)
			{
				ResolveBundleNames(jToken2, male, cases);
			}
		}
	}

	internal static string ResolveRewardName(string? name, RouletteRewardType type, JToken data, bool male, IReadOnlyDictionary<int, RouletteCaseData> cases)
	{
		if (!string.IsNullOrWhiteSpace(name))
		{
			return Regex.Replace(name, "\\s+", " ").Trim();
		}
		switch (type)
		{
		case RouletteRewardType.Item:
		{
			ItemId itemId = (ItemId)(int)data["itemId"];
			string name2 = Repository.ItemsInfo[itemId].Name;
			string text = (string?)data["data"];
			string text2;
			if (itemId != ItemId.CarCoupon || string.IsNullOrWhiteSpace(text))
			{
				text2 = name2;
				if (text2 == null)
				{
					return itemId.ToString();
				}
			}
			else
			{
				text2 = name2 + ": " + (BusinessManager.GetVehInfoData(text.ToLowerInvariant())?.name ?? text);
			}
			return text2;
		}
		case RouletteRewardType.Vehicle:
		{
			string text3 = (string?)data["model"];
			return BusinessManager.GetVehInfoData(text3.ToLowerInvariant())?.name ?? text3;
		}
		case RouletteRewardType.Clothing:
			return string.Join(" + ", ((JArray)data).Select((JToken piece) =>
			{
				ItemId itemId2 = (ItemId)(int)piece["itemId"];
				int num2 = (int)piece["catalogId"];
				ClothesComponent component;
				ClothesData entry;
				return (!ClothesComponents.TryGetClothesComponent(itemId2, out component) || !ClothesComponents.TryGetClothesCatalogEntry(male, component, num2, out entry) || string.IsNullOrWhiteSpace(entry.Name)) ? $"{Repository.ItemsInfo[itemId2].Name} #{num2}" : entry.Name;
			}).Distinct());
		case RouletteRewardType.Animation:
		case RouletteRewardType.Music:
		{
			string text4 = AnimationKey(type, data).Split('.').Last();
			return ((string?)AnimationNames[text4]) ?? text4;
		}
		case RouletteRewardType.ArmorSkin:
		{
			int num = (int)data["skinId"];
			if (!ArmorSkinCatalog.TryGetRow(num, male, out ArmorSkinRow row) || string.IsNullOrWhiteSpace(row?.Title))
			{
				return $"Скин бронежилета #{num}";
			}
			return row.Title;
		}
		case RouletteRewardType.DeathScreen:
		{
			(string, int) tuple = DeathScreenCatalog.Read(data);
			string propertyName;
			if (tuple.Item1 == "death_screen_design")
			{
				propertyName = "designSkins";
			}
			else
			{
				propertyName = ((tuple.Item1 == "death_screen_emoji") ? "emojiSkins" : "phraseSkins");
			}
			return ((string?)DeathScreenNames[propertyName]?[tuple.Item2.ToString()]) ?? throw new InvalidDataException("Missing death screen name");
		}
		case RouletteRewardType.Premium:
			return string.Format("VIP {0}", Enum.Parse<PremiumTier>((string?)data["tier"], ignoreCase: true));
		case RouletteRewardType.Rubles:
			return "Ruble Coins";
		case RouletteRewardType.TraceCoins:
			return "Trace Coins";
		case RouletteRewardType.Cash:
			return "Игровая валюта";
		case RouletteRewardType.Case:
			return cases[(int)data["caseId"]].Name;
		case RouletteRewardType.Bundle:
			return "Комплект";
		default:
			throw new InvalidDataException($"Unknown reward name type {type}");
		}
	}

	internal static string ResolveRewardImage(string? image, RouletteRewardType type, JToken data, bool male, IReadOnlyDictionary<int, RouletteCaseData> cases)
	{
		if (type == RouletteRewardType.Clothing && data is JArray { Count: >0 } jArray)
		{
			JToken jToken = jArray[0];
			if (jToken["images"] is JObject jObject && jObject[(string?)jToken["texture"]] != null)
			{
				image = (string?)jObject[(string?)jToken["texture"]];
			}
			image = image?.Replace("{texture}", ((int)jToken["texture"]).ToString());
		}
		if (!string.IsNullOrWhiteSpace(image))
		{
			string text = image.Trim();
			if (Uri.TryCreate(text, UriKind.Absolute, out Uri result) && (result.Scheme == Uri.UriSchemeHttp || result.Scheme == Uri.UriSchemeHttps))
			{
				return text;
			}
			throw new InvalidDataException("Reward image must be an absolute HTTP(S) URL or null");
		}
		switch (type)
		{
		case RouletteRewardType.Item:
		{
			ItemId itemId = (ItemId)(int)data["itemId"];
			if (itemId != ItemId.CarCoupon || string.IsNullOrWhiteSpace((string?)data["data"]))
			{
				return $"inventoryItem^{(int)itemId}";
			}
			return ResolveImage(((string?)data["data"]).ToLowerInvariant(), RouletteRewardType.Vehicle);
		}
		case RouletteRewardType.Vehicle:
			return ResolveImage(((string?)data["model"]).ToLowerInvariant(), type);
		case RouletteRewardType.Animation:
		{
			string key2 = AnimationKey(type, data);
			if (!AnimationsManager.GetAnimationData(key2, out AnimationData animationData))
			{
				animationData = AnimationsManager.Config.Animations.SelectMany((AnimationCategoryData category) => category.Animations).FirstOrDefault((KeyValuePair<string, AnimationData> entry) => entry.Key == key2).Value;
			}
			return AnimationsManager.ResolveAnimationPictureUrl(key2, animationData);
		}
		case RouletteRewardType.Music:
			return "https://cdn.trace-rp.com/cloud/animations/pictures/mediaSounds/music.webp";
		case RouletteRewardType.DeathScreen:
		{
			(string, int) tuple = DeathScreenCatalog.Read(data);
			return DeathScreenCatalog.Image(tuple.Item1, tuple.Item2);
		}
		case RouletteRewardType.ArmorSkin:
			return ArmorSkinCase.PreviewUrl((int)data["skinId"]);
		case RouletteRewardType.Clothing:
		{
			JToken jToken2 = data[0];
			string text2 = (ItemId)(int)jToken2["itemId"] switch
			{
				ItemId.Hat => "hats", 
				ItemId.Mask => "masks", 
				ItemId.Ears => "ears", 
				ItemId.Glasses => "glasses", 
				ItemId.Jewelry => "accessories", 
				ItemId.Top => "tops", 
				ItemId.Undershit => "undershit", 
				ItemId.Leg => "legs", 
				ItemId.Bracelets => "bracelets", 
				ItemId.Watches => "watches", 
				ItemId.Gloves => "gloves", 
				ItemId.Feet => "shoes", 
				_ => "decals", 
			};
			return string.Format("https://cdn.trace-rp.com/cloud/inventoryItems/clothes/{0}/{1}/{2}_{3}.png", male ? "male" : "female", text2, (int)jToken2["catalogId"], ((int?)jToken2["texture"]).GetValueOrDefault());
		}
		case RouletteRewardType.Premium:
		{
			PremiumTier premiumTier = Enum.Parse<PremiumTier>((string?)data["tier"], ignoreCase: true);
			return $"https://cdn.trace-rp.com/cloud/img/roulette/items_{(int)(12 + premiumTier)}.png";
		}
		case RouletteRewardType.Rubles:
			return "https://cdn.trace-rp.com/hud/ruble.svg";
		case RouletteRewardType.TraceCoins:
			return "https://cdn.trace-rp.com/cloud/donate_rub/donate/tcoin.png";
		case RouletteRewardType.Cash:
			return "https://cdn.trace-rp.com/cloud/donate_rub/donate/money.png";
		case RouletteRewardType.Case:
		{
			int key = (int)data["caseId"];
			RouletteCaseData value;
			return ResolveImage((cases.TryGetValue(key, out value) && !string.IsNullOrWhiteSpace(value.Image)) ? value.Image : key.ToString(), type);
		}
		case RouletteRewardType.Bundle:
			return $"inventoryItem^{684}";
		default:
			throw new InvalidDataException($"Unknown reward image type {type}");
		}
	}

	public static string ResolveImage(string? image, RouletteRewardType type)
	{
		if (type == RouletteRewardType.Music)
		{
			return "https://cdn.trace-rp.com/cloud/animations/pictures/mediaSounds/music.webp";
		}
		string text = image?.Trim() ?? string.Empty;
		if (string.IsNullOrEmpty(text))
		{
			return string.Empty;
		}
		if (type == RouletteRewardType.Case)
		{
			text = Regex.Replace(text, "\\.png(?=[?#]|$)", ".webp", RegexOptions.IgnoreCase);
		}
		if (Uri.TryCreate(text, UriKind.Absolute, out Uri result) && (result.Scheme == Uri.UriSchemeHttp || result.Scheme == Uri.UriSchemeHttps))
		{
			return text;
		}
		text = text.TrimStart('/');
		if (!text.Contains('/'))
		{
			text = type switch
			{
				RouletteRewardType.Animation => "animations/pictures/", 
				RouletteRewardType.Vehicle => "inventoryItems/vehicle/", 
				RouletteRewardType.Case => "img/new_roulette/keys/", 
				RouletteRewardType.ArmorSkin => "inventoryItems/armors/", 
				_ => "inventoryItems/items/", 
			} + text;
		}
		if (!Path.HasExtension(text))
		{
			text += ((type == RouletteRewardType.Case) ? ".webp" : ".png");
		}
		return new Uri("https://cdn.trace-rp.com/cloud/" + text).AbsoluteUri;
	}

	public static string AnimationKey(RouletteRewardType type, JToken data)
	{
		string text = ((string?)data["key"])?.Trim();
		if (type == RouletteRewardType.Music && !string.IsNullOrEmpty(text) && !text.StartsWith("mediaSounds.list.", StringComparison.Ordinal) && !text.StartsWith("m:", StringComparison.Ordinal))
		{
			text = "mediaSounds.list." + text;
		}
		return AnimationKeyStorage.ToCanonical(text);
	}

	public static int Amount(RouletteItemData item)
	{
		RouletteRewardType rewardType = item.RewardType;
		if ((uint)(rewardType - 6) <= 2u)
		{
			return Number(item.RewardData, "amount", 1, int.MaxValue);
		}
		if (item.RewardType == RouletteRewardType.Case)
		{
			return Number(item.RewardData, "count", 1, 255, 1);
		}
		if (item.RewardType != RouletteRewardType.Item)
		{
			return 1;
		}
		var (num, num2) = CountRange(item.RewardData);
		if (num != num2)
		{
			return ThreadSafeRandom.Next(num, num2 + 1);
		}
		return num;
	}

	public static string AmountLabel(RouletteItemData item)
	{
		RouletteRewardType rewardType = item.RewardType;
		if ((uint)(rewardType - 6) <= 2u)
		{
			return Amount(item).ToString();
		}
		if (item.RewardType == RouletteRewardType.Case)
		{
			return $"{Amount(item)} шт.";
		}
		if (item.RewardType == RouletteRewardType.Bundle)
		{
			return string.Format("{0} наград", ((JArray)item.RewardData["rewards"]).Count);
		}
		if (item.RewardType != RouletteRewardType.Item)
		{
			return "1 штука";
		}
		(int Min, int Max) tuple = CountRange(item.RewardData);
		int item2 = tuple.Min;
		int item3 = tuple.Max;
		string text = ((item2 == item3) ? $"{item2} шт." : $"{item2}–{item3} шт.");
		if (item.RewardData["quality"] != null)
		{
			return string.Format("{0} · {1}%", text, Number(item.RewardData, "quality", 1, 100));
		}
		return text;
	}

	public static string GrantItemData(RouletteItemData item)
	{
		JToken rewardData = item.RewardData;
		ItemId itemId = (ItemId)(int)rewardData["itemId"];
		int? num = ((rewardData["quality"] == null) ? ((int?)null) : new int?(Number(rewardData, "quality", 1, 100)));
		if (BodyArmorCatalog.IsBodyArmor(itemId))
		{
			int maxArmor = BodyArmorCatalog.GetMaxArmor(itemId);
			return BodyArmorSerial.DonatePack(num.HasValue ? Math.Max(1, (int)((long)maxArmor * (long)num.Value / 100)) : (((int?)rewardData["armor"]) ?? maxArmor), maxArmor);
		}
		if (!num.HasValue)
		{
			return ((string?)rewardData["data"]) ?? "";
		}
		int num2 = Math.Max(1, (int)((long)QualityLimit(itemId) * (long)num.Value / 100));
		if (!CustomDamage.WeaponsHP.ContainsKey(itemId))
		{
			return num2.ToString(CultureInfo.InvariantCulture);
		}
		return $"CASE{Guid.NewGuid():N}_{num2}";
	}

	private static int QualityLimit(ItemId id)
	{
		if (BodyArmorCatalog.IsBodyArmor(id))
		{
			return BodyArmorCatalog.GetMaxArmor(id);
		}
		if (CustomDamage.WeaponsHP.TryGetValue(id, out var value))
		{
			return value;
		}
		return id switch
		{
			ItemId.shaver => 75, 
			ItemId.StationaryShield => 20000, 
			_ => FoodItemService.GetConditionLimit(id), 
		};
	}

	private static (int Min, int Max) CountRange(JToken data)
	{
		if (data["count"] != null)
		{
			if (data["minCount"] != null || data["maxCount"] != null)
			{
				throw new InvalidDataException("Use count or minCount/maxCount");
			}
			int num = Number(data, "count", 1, 10000);
			return (Min: num, Max: num);
		}
		if (data["minCount"] == null && data["maxCount"] == null)
		{
			return (Min: 1, Max: 1);
		}
		int num2 = Number(data, "minCount", 1, 10000);
		return (Min: num2, Max: Number(data, "maxCount", num2, 10000));
	}

	public static int Number(JToken value, string key, int min, int max, int? defaultValue = null)
	{
		JToken jToken = value[key];
		if (jToken == null && defaultValue.HasValue)
		{
			return defaultValue.Value;
		}
		if (jToken == null || jToken.Type != JTokenType.Integer || !int.TryParse(jToken.ToString(), out var result) || result < min || result > max)
		{
			throw new InvalidDataException("Invalid " + key);
		}
		return result;
	}

	private static void Validate(RouletteRewardType type, JToken data, bool male, Dictionary<int, RouletteCaseData> cases, int depth = 0)
	{
		if (depth > 4)
		{
			throw new InvalidDataException("Bundle nesting exceeds four levels");
		}
		switch (type)
		{
		case RouletteRewardType.Case:
		{
			int key2 = Number(data, "caseId", 0, 255);
			Number(data, "count", 1, 255, 1);
			if (!cases.ContainsKey(key2))
			{
				throw new InvalidDataException("Unknown reward caseId");
			}
			break;
		}
		case RouletteRewardType.Bundle:
			if (!(data["rewards"] is JArray { Count: not 0, Count: <=32 } jArray))
			{
				throw new InvalidDataException("Bundle requires 1 to 32 rewards");
			}
			{
				foreach (JToken item in jArray)
				{
					Number(item, "returnTC", 0, int.MaxValue, 0);
					RouletteRewardType type2 = RewardType((string?)item["type"]);
					foreach (JToken item2 in Variants(type2, GenderData(type2, item["data"], male), male))
					{
						Validate(type2, item2, male, cases, depth + 1);
					}
				}
				break;
			}
		case RouletteRewardType.Item:
		{
			CountRange(data);
			ItemId itemId = (ItemId)Number(data, "itemId", -32768, 32767);
			if (!Repository.CanAddItemId(itemId) || (itemId < ItemId.Debug && !BodyArmorCatalog.IsBodyArmor(itemId)))
			{
				throw new InvalidDataException("Invalid item; use clothing for garments");
			}
			if (data["data"] != null && data["data"].Type != JTokenType.String)
			{
				throw new InvalidDataException("Item data must be a string");
			}
			if (data["quality"] != null)
			{
				Number(data, "quality", 1, 100);
				if (QualityLimit(itemId) <= 0)
				{
					throw new InvalidDataException("Item does not support quality");
				}
				if (data["data"] != null || data["armor"] != null)
				{
					throw new InvalidDataException("Use quality or data/armor");
				}
			}
			if (BodyArmorCatalog.IsBodyArmor(itemId))
			{
				Number(data, "armor", 0, BodyArmorCatalog.GetMaxArmor(itemId), BodyArmorCatalog.GetMaxArmor(itemId));
			}
			break;
		}
		case RouletteRewardType.Vehicle:
		{
			string text = (string?)data["model"];
			if (string.IsNullOrWhiteSpace(text) || text.Length > 50 || !text.All((char c) => char.IsLetterOrDigit(c) || c == '_'))
			{
				throw new InvalidDataException("Invalid vehicle model");
			}
			break;
		}
		case RouletteRewardType.Clothing:
			if (!(data is JArray { Count: not 0, Count: <=32 } jArray2))
			{
				throw new InvalidDataException("Clothing requires a set");
			}
			{
				foreach (JToken item3 in jArray2)
				{
					ItemId itemId2 = (ItemId)Number(item3, "itemId", -15, -1);
					int num = Number(item3, "catalogId", 0, int.MaxValue);
					int num2 = Number(item3, "texture", 0, int.MaxValue, 0);
					Number(item3, "count", 1, 100, 1);
					if (!ClothesComponents.TryGetClothesComponent(itemId2, out var component) || !ClothesComponents.TryResolveClothesCatalog(male, component, num, num2, out var _))
					{
						throw new InvalidDataException($"Unknown clothing itemId={itemId2} catalogId={num} texture={num2} male={male}");
					}
				}
				break;
			}
		case RouletteRewardType.Premium:
		{
			if (!Enum.TryParse<PremiumTier>((string?)data["tier"], ignoreCase: true, out var result) || !Enum.IsDefined(typeof(PremiumTier), result) || result == PremiumTier.None)
			{
				throw new InvalidDataException("Invalid premium tier or quantity");
			}
			Number(data, "days", 1, 3650);
			break;
		}
		case RouletteRewardType.ArmorSkin:
		{
			if (!ArmorSkinCatalog.TryGetRow(Number(data, "skinId", 0, int.MaxValue), male, out ArmorSkinRow row) || row == null || !ArmorSkinCatalog.IsPlayerFaction(row))
			{
				throw new InvalidDataException("Invalid armor skin or quantity");
			}
			break;
		}
		case RouletteRewardType.Animation:
		case RouletteRewardType.Music:
		{
			string key = AnimationKey(type, data);
			if (string.IsNullOrEmpty(key) || !AnimationsManager.IsPurchasableAnimationKey(key) || !AnimationsManager.Config.Animations.Any((AnimationCategoryData c) => c.Animations.ContainsKey(key) && (type != RouletteRewardType.Music || c.Type == "sounds")))
			{
				throw new InvalidDataException("Invalid animation or music key");
			}
			break;
		}
		case RouletteRewardType.DeathScreen:
			DeathScreenCatalog.Read(data);
			break;
		case RouletteRewardType.Rubles:
		case RouletteRewardType.TraceCoins:
		case RouletteRewardType.Cash:
			Number(data, "amount", 1, int.MaxValue);
			break;
		default:
			throw new InvalidDataException($"Unknown rewardType {type}");
		}
	}
}
