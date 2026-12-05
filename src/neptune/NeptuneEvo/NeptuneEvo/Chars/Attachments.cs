using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using GTANetworkAPI;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Utils.Sync;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Redage.SDK;

namespace NeptuneEvo.Chars;

internal class Attachments : Script
{
	public static class AttachmentsName
	{
		public static uint AirHorn = NAPI.Util.GetHashKey("airhorn");

		public static uint Vape = NAPI.Util.GetHashKey("vape");

		public static uint Rod = NAPI.Util.GetHashKey("rod");

		public static uint Beer = NAPI.Util.GetHashKey("beer");

		public static uint Vodka = NAPI.Util.GetHashKey("vodka");

		public static uint Stzopen = NAPI.Util.GetHashKey("stzopen");

		public static uint Cava = NAPI.Util.GetHashKey("cava");

		public static uint Cognac = NAPI.Util.GetHashKey("cognac");

		public static uint Wine = NAPI.Util.GetHashKey("wine");

		public static uint Moonshine = NAPI.Util.GetHashKey("moonshine");

		public static uint Viski = NAPI.Util.GetHashKey("viski");

		public static uint Tequila = NAPI.Util.GetHashKey("tequila");

		public static uint Burger = NAPI.Util.GetHashKey("burger");

		public static uint HotDog = NAPI.Util.GetHashKey("hotdog");

		public static uint Pizza = NAPI.Util.GetHashKey("pizza");

		public static uint Sandwich = NAPI.Util.GetHashKey("sandwich");

		public static uint Crisps = NAPI.Util.GetHashKey("crisps");

		public static uint CoffeeCup = NAPI.Util.GetHashKey("coffeecup");

		public static uint Milk = NAPI.Util.GetHashKey("milk");

		public static uint Meteorite = NAPI.Util.GetHashKey("meteorite");

		public static uint EgoChaser = NAPI.Util.GetHashKey("egochaser");

		public static uint Donuts = NAPI.Util.GetHashKey("donuts");

		public static uint Pancakes = NAPI.Util.GetHashKey("pancakes");

		public static uint Milkshake = NAPI.Util.GetHashKey("milkshake");

		public static uint PitStopToast = NAPI.Util.GetHashKey("pitstoptoast");

		public static uint Shawarma = NAPI.Util.GetHashKey("shawarma");

		public static uint Joint = NAPI.Util.GetHashKey("joint");

		public static uint eCola = NAPI.Util.GetHashKey("ecola");

		public static uint Sprunk = NAPI.Util.GetHashKey("sprunk");

		public static uint Guitar = NAPI.Util.GetHashKey("guitar");

		public static uint Bongo = NAPI.Util.GetHashKey("bongo");

		public static uint Press1 = NAPI.Util.GetHashKey("press1");

		public static uint Press2 = NAPI.Util.GetHashKey("press2");

		public static uint ElGuitar = NAPI.Util.GetHashKey("elguitar");

		public static uint Cuffs = NAPI.Util.GetHashKey("cuffs");

		public static uint MoneyBag = NAPI.Util.GetHashKey("moneybag");

		public static uint Postal = NAPI.Util.GetHashKey("postalobj");

		public static uint PhoneCall = NAPI.Util.GetHashKey("phonecall");

		public static uint Microphone = NAPI.Util.GetHashKey("microphone");

		public static uint Tablet = NAPI.Util.GetHashKey("tablet");

		public static uint HairClipper = NAPI.Util.GetHashKey("HairClipper");

		public static uint Umbrella = NAPI.Util.GetHashKey("umbrella");

		public static uint Rose = NAPI.Util.GetHashKey("rose");

		public static uint News_camera = NAPI.Util.GetHashKey("news_camera");

		public static uint News_mic = NAPI.Util.GetHashKey("news_mic");

		public static uint Electric_guitar = NAPI.Util.GetHashKey("electric_guitar");

		public static uint Binoculars = NAPI.Util.GetHashKey("binoculars");

		public static uint Clipboard = NAPI.Util.GetHashKey("clipboard");

		public static uint Bong = NAPI.Util.GetHashKey("bong");

		public static uint Teddy = NAPI.Util.GetHashKey("teddy");

		public static uint Barbell = NAPI.Util.GetHashKey("barbell");

		public static uint Pickaxe = NAPI.Util.GetHashKey("mine_pickaxe");

		public static uint MineRock = NAPI.Util.GetHashKey("mine_rock");

		public static uint prop_wheelbarrow01a = NAPI.Util.GetHashKey("prop_wheelbarrow01a");

		public static uint WorkAxeProp = NAPI.Util.GetHashKey("work_axe");

		public static uint Ball = NAPI.Util.GetHashKey("ball");

		public static uint HealthKit = NAPI.Util.GetHashKey("healthKit");

		public static uint Jad = NAPI.Util.GetHashKey("jad");

		public static uint VehicleNumber = NAPI.Util.GetHashKey("vehicleNumber");

		public static uint Cocaine = NAPI.Util.GetHashKey("bkr_prop_coke_powder_02");

		public static uint Neonstick = NAPI.Util.GetHashKey("neonstick");

		public static uint Neonstickr = NAPI.Util.GetHashKey("neonstickr");

		public static uint Glowstick = NAPI.Util.GetHashKey("Glowstick");

		public static uint Glowstickr = NAPI.Util.GetHashKey("Glowstickr");

		public static uint PoliceDrone = NAPI.Util.GetHashKey("police_drone_hand");

		public static uint ScannerDrone = NAPI.Util.GetHashKey("scanner_drone_hand");

		public static uint KamikazeDrone = NAPI.Util.GetHashKey("kamikaze_drone_hand");

		public static uint Armybox = NAPI.Util.GetHashKey("ammobox");

		public static uint WeaponMaterialBox = NAPI.Util.GetHashKey("weaponmaterialbox");

		public static uint TechnicalMaterialBox = NAPI.Util.GetHashKey("technicalmaterialbox");

		public static uint MedicalMaterialBox = NAPI.Util.GetHashKey("medicalmaterialbox");

		public static uint Medbox = NAPI.Util.GetHashKey("medbox");

		public static uint Medboxaz = NAPI.Util.GetHashKey("medicalboxaz");

		public static uint Heavysnipermk2box = NAPI.Util.GetHashKey("heavysnipermk2box");
	}

	private static readonly nLog Log = new nLog("Chars.Attachments");

	private static readonly JObject ClothingCatalog = LoadClothingCatalog();

	private static readonly uint[] ClothingPropHashes = ClothingCatalog["props"].Select((JToken p) => NAPI.Util.GetHashKey(p["name"].Value<string>())).ToArray();

	private static readonly HashSet<uint> ClothingHashes = new HashSet<uint>(ClothingPropHashes);

	private static object? ResolvedClothingSource;

	private static string ClothingDrawablesJson = "[]";

	private static readonly List<(bool Male, int Component, bool Prop, ClothesData Entry, Dictionary<int, uint[]> Textures)> ResolvedClothing = new List<(bool, int, bool, ClothesData, Dictionary<int, uint[]>)>();

	private static JObject LoadClothingCatalog()
	{
		using Stream stream = typeof(Attachments).Assembly.GetManifestResourceStream("NeptuneEvo.ClothingAttachments.json") ?? throw new InvalidOperationException("Clothing attachment catalog is missing");
		using StreamReader streamReader = new StreamReader(stream);
		return JObject.Parse(streamReader.ReadToEnd());
	}

	private static ClothesComponent ClothingComponent(int component, bool prop)
	{
		if (prop)
		{
			return component switch
			{
				1 => ClothesComponent.Glasses, 
				0 => ClothesComponent.Hat, 
				_ => ClothesComponent.Ears, 
			};
		}
		return component switch
		{
			8 => ClothesComponent.Undershort, 
			7 => ClothesComponent.Accessories, 
			5 => ClothesComponent.Bugs, 
			1 => ClothesComponent.Masks, 
			_ => ClothesComponent.Decals, 
		};
	}

	private static void ResolveClothingCatalog()
	{
		if (ResolvedClothingSource == ClothesComponents.ClothesComponentData)
		{
			return;
		}
		ResolvedClothing.Clear();
		List<int[]> list = new List<int[]>();
		foreach (IGrouping<(int, int, int, bool), JToken> item2 in from slot in ClothingCatalog["slots"]
			group slot by (Gender: slot[0].Value<int>(), Component: slot[1].Value<int>(), CatalogId: slot[3].Value<int>(), Prop: slot[4].Value<int>() == 1))
		{
			(int, int, int, bool) key = item2.Key;
			if (!ClothesComponents.TryGetClothesCatalogEntry(key.Item1 == 0, ClothingComponent(key.Item2, key.Item4), key.Item3, out ClothesData entry))
			{
				continue;
			}
			list.Add(new int[5]
			{
				key.Item1,
				key.Item2,
				key.Item3,
				entry.Variation,
				key.Item4 ? 1 : 0
			});
			Dictionary<int, uint[]> item = item2.ToDictionary((JToken slot) => slot[5].Value<int>(), (JToken slot) => slot[6].Select((JToken index) => ClothingPropHashes[index.Value<int>()]).ToArray());
			ResolvedClothing.Add((key.Item1 == 0, key.Item2, key.Item4, entry, item));
		}
		ClothingDrawablesJson = JsonConvert.SerializeObject(list);
		ResolvedClothingSource = ClothesComponents.ClothesComponentData;
	}

	public static void SyncClothing(ExtPlayer player)
	{
		CharacterData characterData = player.GetCharacterData();
		SessionData sessionData = player.GetSessionData();
		if (characterData == null || sessionData == null)
		{
			return;
		}
		ResolveClothingCatalog();
		HashSet<uint> wanted = new HashSet<uint>();
		foreach (var item in ResolvedClothing)
		{
			if (item.Male == characterData.Gender && ((item.Prop ? characterData.Accessory : characterData.Clothes).TryGetValue(item.Component, out var value) || (!item.Prop && characterData.UsedClothes.TryGetValue(item.Component, out value))) && value.Drawable == item.Entry.Variation && ClothesComponents.IsKnownClothesTexture(item.Entry, value.Texture) && (item.Textures.TryGetValue(value.Texture, out uint[] value2) || item.Textures.TryGetValue(-1, out value2)))
			{
				wanted.UnionWith(value2);
			}
		}
		if (!player.HasSharedData("clothingAttachmentDrawables") || player.GetSharedData<string>("clothingAttachmentDrawables") != ClothingDrawablesJson)
		{
			Trigger.SetSharedData(player, "clothingAttachmentDrawables", ClothingDrawablesJson);
		}
		bool flag = sessionData.Attachments.RemoveAll((uint id) => ClothingHashes.Contains(id) && !wanted.Contains(id)) > 0;
		foreach (uint item2 in wanted)
		{
			if (!sessionData.Attachments.Contains(item2))
			{
				sessionData.Attachments.Add(item2);
				flag = true;
			}
		}
		if (flag)
		{
			Trigger.SetSharedData(player, "attachmentsData", JsonConvert.SerializeObject(sessionData.Attachments));
		}
	}

	[CustomEvent("server.clothesProps.fly")]
	public void FlyClothingProp(ExtPlayer player)
	{
		CharacterData characterData = player.GetCharacterData();
		SessionData session = player.GetSessionData();
		if (characterData == null || !characterData.IsSpawned || session == null || session.DeathData.InDeath || session.DeathData.IsDying)
		{
			return;
		}
		SyncClothing(player);
		if (ClothingCatalog["props"].Any((JToken prop) => prop["animation"] != null && session.Attachments.Contains(NAPI.Util.GetHashKey(prop["name"].Value<string>()))))
		{
			long num = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
			if (!player.HasData("ClothingPropBurstAt") || num - player.GetData<long>("ClothingPropBurstAt") >= 10000)
			{
				player.SetData("ClothingPropBurstAt", num);
				Trigger.SetSharedData(player, "clothingPropBurst", num);
			}
		}
	}

	public static void AddAttachment(ExtPlayer player, uint attachmentHash, bool send = true)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null && !sessionData.Attachments.Contains(attachmentHash))
			{
				sessionData.Attachments.Add(attachmentHash);
				if (send)
				{
					Trigger.SetSharedData(player, "attachmentsData", JsonConvert.SerializeObject(sessionData.Attachments));
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("AddAttachment Exception: " + ex.ToString());
		}
	}

	public static void RemoveAttachment(ExtPlayer player, uint attachmentHash, bool send = true)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null && sessionData.Attachments.Contains(attachmentHash))
			{
				sessionData.Attachments.Remove(attachmentHash);
				if (send)
				{
					Trigger.SetSharedData(player, "attachmentsData", JsonConvert.SerializeObject(sessionData.Attachments));
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("AddAttachment Exception: " + ex.ToString());
		}
	}

	public static bool HasAttachment(ExtPlayer player, uint attachmentHash)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null && sessionData.Attachments.Contains(attachmentHash))
			{
				return true;
			}
			return false;
		}
		catch (Exception ex)
		{
			Log.Write("HasAttachment Exception: " + ex.ToString());
			return false;
		}
	}

	[CustomEvent("staticAttachments.Add")]
	public void staticAttachmentsAdd(ExtPlayer player, string hash)
	{
		try
		{
			if (int.TryParse(hash, out var result) && !ClothingHashes.Contains((uint)result))
			{
				AddAttachment(player, (uint)result);
			}
		}
		catch (Exception ex)
		{
			Log.Write("staticAttachmentsAdd Exception: " + ex.ToString());
		}
	}

	[CustomEvent("staticAttachments.Save")]
	public void staticAttachmentsSave(ExtPlayer player, string model, int BoneId, string sPos, string sRot)
	{
		try
		{
			Vector3 vector = JsonConvert.DeserializeObject<Vector3>(sPos);
			Vector3 vector2 = JsonConvert.DeserializeObject<Vector3>(sRot);
			if ((object)vector == null || (object)vector2 == null)
			{
				return;
			}
			using StreamWriter streamWriter = new StreamWriter("attachments.txt", append: true, Encoding.UTF8);
			Thread.CurrentThread.CurrentCulture = new CultureInfo("en-US");
			int num = ThreadSafeRandom.Next(1, 9);
			streamWriter.Write($"mp.attachments.register('{model}-{num}', '{model}', {BoneId}, new mp.Vector3({vector.X}, {vector.Y}, {vector.Z}), new mp.Vector3({vector2.X}, {vector2.Y}, {vector2.Z}), true);\r\n");
			streamWriter.Close();
			Trigger.SendChatMessage(player, $"Saved {model}-{num}");
		}
		catch (Exception ex)
		{
			Log.Write("staticAttachmentsSave Exception: " + ex.ToString());
		}
	}

	[CustomEvent("staticAttachments.Remove")]
	public void staticAttachmentsRemove(ExtPlayer player, string hash)
	{
		try
		{
			if (int.TryParse(hash, out var result) && !ClothingHashes.Contains((uint)result))
			{
				RemoveAttachment(player, (uint)result);
			}
		}
		catch (Exception ex)
		{
			Log.Write("staticAttachmentsRemove Exception: " + ex.ToString());
		}
	}

	[Command("natt")]
	public void CMD_NAttachments(ExtPlayer player, string id, int boneName)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "att") || Main.ServerNumber == 0)
			{
				ClientEvents.objecteditor_attach_start(player, id, boneName);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_NAttachments Exception: " + ex.ToString());
		}
	}

	[Command("createanimlist")]
	public void CMD_animplayer(ExtPlayer player, string text)
	{
		try
		{
			if (Main.ServerNumber == 0)
			{
				ClientEvents.createAnimList(player, text);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_animFlag Exception: " + ex.ToString());
		}
	}

	[Command("findanim")]
	public void CMD_animplayer(ExtPlayer player, int dist, string name)
	{
		try
		{
			if (Main.ServerNumber == 0)
			{
				ClientEvents.findAnim(player, dist, name);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_animFlag Exception: " + ex.ToString());
		}
	}

	[Command("animflag")]
	public void CMD_findAnim(ExtPlayer player, int flag)
	{
		try
		{
			if (Main.ServerNumber == 0)
			{
				ClientEvents.animFlag(player, flag);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_findAnim Exception: " + ex.ToString());
		}
	}
}
