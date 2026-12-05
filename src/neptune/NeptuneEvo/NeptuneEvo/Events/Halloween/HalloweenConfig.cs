using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GTANetworkAPI;
using NeptuneEvo.Chars;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace NeptuneEvo.Events.Halloween;

internal static class HalloweenConfig
{
	internal const int CollectionCrystalRequirement = 20000;

	internal static readonly HalloweenSettings Settings = (File.Exists("settings/halloween.json") ? (JsonConvert.DeserializeObject<HalloweenSettings>(File.ReadAllText("settings/halloween.json")) ?? new HalloweenSettings()) : new HalloweenSettings());

	internal static readonly HalloweenAnimalZone[] AnimalZones = (Settings.AnimalZones ?? Array.Empty<HalloweenAnimalZone>()).Where((HalloweenAnimalZone zone) =>
	{
		if (zone != null)
		{
			string name = zone.Name;
			if (name != null)
			{
				int length = name.Length;
				if (length > 0 && length <= 64 && zone.Position != null && float.IsFinite(zone.Position.X) && float.IsFinite(zone.Position.Y) && float.IsFinite(zone.Position.Z) && Math.Abs(zone.Position.X) <= 10000f && Math.Abs(zone.Position.Y) <= 10000f)
				{
					return Math.Abs(zone.Position.Z) <= 1500f;
				}
			}
		}
		return false;
	}).Take(8).ToArray();

	private static readonly JObject Reference = Load();

	internal static readonly JToken Collection = Reference["Collection"];

	internal static readonly JToken Grave = Reference["Grave"];

	internal static readonly JObject Delivery = Load("NeptuneEvo.HalloweenDelivery.json");

	internal static readonly Vector3[][] DeliveryRoutes = Delivery["positions"].Select((JToken route) => route.Select(Point).ToArray()).ToArray();

	internal static readonly string[] DeliveryModels = Delivery["pointSettings"]["props"].Values<string>().ToArray();

	internal static readonly Vector3 DeliveryNpc = new Vector3(-755.578, 5584.7339, 36.6937);

	internal static readonly JObject City = Load("NeptuneEvo.HalloweenCity.json");

	internal static readonly JToken[] CityVariants = City["variables"].ToArray();

	internal static readonly Vector3 CityNpc = new Vector3(804.9495, 1281.3099, 360.345);

	internal static readonly Vector3 CityExit = Point(City["teleportToEnd"]["position"]);

	internal static readonly JObject Photo = Load("NeptuneEvo.HalloweenPhoto.json");

	internal static readonly JToken[] PhotoLocations = Photo["locations"].ToArray();

	internal static readonly Vector3 PhotoNpc = new Vector3(-395.8022, 6379.7803, 14.115);

	internal static readonly JObject Monument = Load("NeptuneEvo.HalloweenMonument.json");

	internal static readonly Vector3 MonumentNpc = new Vector3(-1611.7847, -1057.4901, 13.0366);

	internal static readonly JObject Graffiti = Load("NeptuneEvo.HalloweenGraffiti.json");

	internal static readonly Vector3 GraffitiNpc = new Vector3(-407.7099, 1073.5912, 327.6732);

	internal static readonly JObject Escape = Load("NeptuneEvo.HalloweenEscape.json");

	internal static readonly JObject Rifts = Load("NeptuneEvo.HalloweenRifts.json");

	internal static readonly JObject Arena = Load("NeptuneEvo.HalloweenArena.json");

	internal static readonly Vector3[] RiftCenters = Rifts["centers"].Select(Point).ToArray();

	internal static readonly Vector3 EscapeNpc = new Vector3(-1569.4154, 5158.3516, 19.726);

	internal static readonly Vector3 EscapeSafe = Point(Escape["safeColshape"]["position"]);

	internal static readonly Vector3[] Positions = Collection["Positions"].Select(Point).ToArray();

	internal static readonly JToken[] Graves = Grave["graves"].ToArray();

	internal static readonly Vector3[] GravePositions = Graves.Select((JToken grave) => Point(grave["position"])).Concat(Grave["fakeGraves"].Select(Point)).ToArray();

	internal static readonly Vector3 Exit = Point(Grave["teleportToEnd"]["position"]);

	internal static readonly Vector3 Npc = new Vector3(-1673.6835, -222.6066, 55.1443);

	internal static InventoryDomainService.WarehouseGrantLine[] CollectionRewards
	{
		get
		{
			InventoryDomainService.WarehouseGrantLine[] collectionRewards = Settings.CollectionRewards;
			if (collectionRewards != null)
			{
				int num = collectionRewards.Length;
				if (num > 0 && num <= 16 && collectionRewards.All((InventoryDomainService.WarehouseGrantLine line) =>
				{
					if (line != null)
					{
						int count = line.Count;
						if (count > 0 && count <= 10000 && (line.Data?.Length ?? 0) <= 1024)
						{
							return Repository.CanAddItemId(line.ItemId);
						}
					}
					return false;
				}))
				{
					return collectionRewards;
				}
			}
			return Array.Empty<InventoryDomainService.WarehouseGrantLine>();
		}
	}

	internal static Vector3 Point(JToken value)
	{
		if (!(value is JArray jArray))
		{
			return new Vector3((float)value["x"], (float)value["y"], (float)value["z"]);
		}
		return new Vector3((float)jArray[0], (float)jArray[1], (float)jArray[2]);
	}

	internal static int Day(DateTime now, bool preview)
	{
		if (!preview)
		{
			return Math.Clamp((now.Date - Settings.Start.Date).Days + 1, 1, 14);
		}
		return 10;
	}

	internal static int ArtifactType(int index, int day)
	{
		int[] array = (from type in Collection["Types"].Values<int>()
			where (int)Collection["Unlock"][type.ToString()] <= day
			select type).ToArray();
		return array[index % array.Length];
	}

	internal static IEnumerable<int> Active(HalloweenProgress state, int uuid)
	{
		return (from index in Enumerable.Range(0, Positions.Length)
			where !state.Found.Contains(index)
			orderby (uint)(index * 1103515245 + uuid * 12345)
			select index).Take((int)Collection["ActiveCount"]);
	}

	private static JObject Load(string name = "NeptuneEvo.Halloween.json")
	{
		using Stream stream = typeof(HalloweenConfig).Assembly.GetManifestResourceStream(name) ?? throw new InvalidOperationException("Missing Halloween reference");
		using StreamReader streamReader = new StreamReader(stream);
		return JObject.Parse(streamReader.ReadToEnd());
	}
}
