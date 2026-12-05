using System;
using System.Collections.Generic;
using System.IO;
using GTANetworkAPI;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Core;

public static class GreenZoneGeometry
{
	private static readonly nLog Log = new nLog("Core.GreenZoneGeometry");

	private static Dictionary<int, GreenZoneDefinition> _zones = new Dictionary<int, GreenZoneDefinition>();

	private static bool _loaded;

	public static void EnsureLoaded()
	{
		if (_loaded)
		{
			return;
		}
		_loaded = true;
		try
		{
			if (!File.Exists("settings/greenZones.json"))
			{
				Log.Write("Missing settings/greenZones.json — green zone authority disabled until file is present", nLog.Type.Error);
				return;
			}
			List<GreenZoneDefinition>? obj = JsonConvert.DeserializeObject<List<GreenZoneDefinition>>(File.ReadAllText("settings/greenZones.json")) ?? new List<GreenZoneDefinition>();
			Dictionary<int, GreenZoneDefinition> dictionary = new Dictionary<int, GreenZoneDefinition>();
			foreach (GreenZoneDefinition item in obj)
			{
				if (item != null && item.vertices != null && item.vertices.Count >= 3)
				{
					dictionary[item.id] = item;
				}
			}
			_zones = dictionary;
			Log.Write($"Loaded {_zones.Count} green zone polygons", nLog.Type.Success);
		}
		catch (Exception arg)
		{
			Log.Write($"EnsureLoaded Exception: {arg}");
		}
	}

	public static bool IsPointInZone(Vector3 position, int zoneId)
	{
		EnsureLoaded();
		if (!_zones.TryGetValue(zoneId, out GreenZoneDefinition value) || value.vertices == null || value.vertices.Count < 3)
		{
			return false;
		}
		float num = float.MaxValue;
		float num2 = float.MinValue;
		foreach (GreenZoneVertex vertex in value.vertices)
		{
			if (vertex.z < num)
			{
				num = vertex.z;
			}
			if (vertex.z > num2)
			{
				num2 = vertex.z;
			}
		}
		num -= 1.12f;
		num2 = Math.Max(num2, num) + Math.Max(1f, value.height);
		if (position.Z < num - 2f || position.Z > num2 + 2f)
		{
			return false;
		}
		return PointInPolygon2D(position.X, position.Y, value.vertices);
	}

	public static bool TryGetZoneAt(Vector3 position, out int zoneId)
	{
		EnsureLoaded();
		zoneId = -1;
		foreach (KeyValuePair<int, GreenZoneDefinition> zone in _zones)
		{
			if (IsPointInZone(position, zone.Key))
			{
				zoneId = zone.Key;
				return true;
			}
		}
		return false;
	}

	public static bool PointInPolygon2D(float x, float y, List<GreenZoneVertex> area)
	{
		bool flag = false;
		int num = 0;
		int index = area.Count - 1;
		while (num < area.Count)
		{
			float x2 = area[num].x;
			float y2 = area[num].y;
			float x3 = area[index].x;
			float y3 = area[index].y;
			if (y2 > y != y3 > y && x < (x3 - x2) * (y - y2) / ((y3 - y2 == 0f) ? float.Epsilon : (y3 - y2)) + x2)
			{
				flag = !flag;
			}
			index = num++;
		}
		return flag;
	}
}
