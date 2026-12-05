using System;
using System.Collections.Generic;
using System.IO;
using GTANetworkAPI;
using NeptuneEvo.Character;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.VehicleModel;

internal class DroneJammer : Script
{
	public class Zone
	{
		public float X { get; set; }

		public float Y { get; set; }

		public float Z { get; set; }

		public float Radius { get; set; } = 40f;

		public uint Dimension { get; set; }
	}

	private static readonly nLog Log = new nLog("VehicleModel.DroneJammer");

	private static readonly object Lock = new object();

	private static List<Zone> Zones = new List<Zone>();

	private static string DataPath = "";

	[ServerEvent(Event.ResourceStart)]
	public void OnResourceStart()
	{
		if (ServerBootCoordinator.DeferResourceStart("NeptuneEvo.VehicleModel.DroneJammer.OnResourceStart", () =>
		{
			OnResourceStart();
		}))
		{
			return;
		}
		try
		{
			DataPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory ?? "", "Data", "drone_jammers.json");
			Load();
			BroadcastZones();
		}
		catch (Exception arg)
		{
			Log.Write($"OnResourceStart Exception: {arg}");
		}
	}

	private static void Load()
	{
		lock (Lock)
		{
			try
			{
				if (string.IsNullOrEmpty(DataPath) || !File.Exists(DataPath))
				{
					Zones = new List<Zone>();
				}
				else
				{
					Zones = JsonConvert.DeserializeObject<List<Zone>>(File.ReadAllText(DataPath)) ?? new List<Zone>();
				}
			}
			catch (Exception arg)
			{
				Log.Write($"Load Exception: {arg}");
				Zones = new List<Zone>();
			}
		}
	}

	private static void Save()
	{
		lock (Lock)
		{
			try
			{
				if (!string.IsNullOrEmpty(DataPath))
				{
					string directoryName = Path.GetDirectoryName(DataPath);
					if (!string.IsNullOrEmpty(directoryName) && !Directory.Exists(directoryName))
					{
						Directory.CreateDirectory(directoryName);
					}
					File.WriteAllText(DataPath, JsonConvert.SerializeObject(Zones, Formatting.Indented));
				}
			}
			catch (Exception arg)
			{
				Log.Write($"Save Exception: {arg}");
			}
		}
	}

	public static string ZonesJson()
	{
		lock (Lock)
		{
			return JsonConvert.SerializeObject(Zones);
		}
	}

	public static void BroadcastZones(ExtPlayer? only = null)
	{
		string a = ZonesJson();
		if (only != null)
		{
			ClientEvents.client_drone_jammer_zones(only, a);
			return;
		}
		foreach (ExtPlayer player in Repository.GetPlayers())
		{
			if (!(player == null) && player.IsCharacterData())
			{
				ClientEvents.client_drone_jammer_zones(player, a);
			}
		}
	}

	public static bool IsInJammerZone(Vector3 pos, uint dimension)
	{
		lock (Lock)
		{
			foreach (Zone zone in Zones)
			{
				if (zone.Dimension == 0 || zone.Dimension == dimension)
				{
					float num = pos.X - zone.X;
					float num2 = pos.Y - zone.Y;
					float num3 = pos.Z - zone.Z;
					if (num * num + num2 * num2 + num3 * num3 <= zone.Radius * zone.Radius)
					{
						return true;
					}
				}
			}
		}
		return false;
	}

	[Command("dronejammer")]
	public void CmdDroneJammer(ExtPlayer player, string action = "list", float radius = 40f)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "dronejammer"))
			{
				return;
			}
			action = (action ?? "list").ToLowerInvariant();
			switch (action)
			{
			case "list":
				lock (Lock)
				{
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, $"Jammer зон: {Zones.Count}", 4000);
					for (int j = 0; j < Zones.Count; j++)
					{
						Zone zone2 = Zones[j];
						Trigger.SendChatMessage(player, $"#{j} ({zone2.X:0.0}, {zone2.Y:0.0}, {zone2.Z:0.0}) r={zone2.Radius} dim={zone2.Dimension}");
					}
					break;
				}
			case "add":
			{
				if (radius < 5f)
				{
					radius = 5f;
				}
				if (radius > 500f)
				{
					radius = 500f;
				}
				Vector3 position = player.Position;
				lock (Lock)
				{
					Zones.Add(new Zone
					{
						X = position.X,
						Y = position.Y,
						Z = position.Z,
						Radius = radius,
						Dimension = player.Dimension
					});
					Save();
				}
				BroadcastZones();
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Jammer зона добавлена r={radius}", 3000);
				break;
			}
			case "remove":
			{
				int num = -1;
				lock (Lock)
				{
					float num2 = float.MaxValue;
					for (int i = 0; i < Zones.Count; i++)
					{
						Zone zone = Zones[i];
						float num3 = player.Position.DistanceTo(new Vector3(zone.X, zone.Y, zone.Z));
						if (num3 < num2)
						{
							num2 = num3;
							num = i;
						}
					}
					if (num >= 0)
					{
						Zones.RemoveAt(num);
						Save();
					}
				}
				if (num < 0)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Зон нет.", 3000);
					break;
				}
				BroadcastZones();
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Ближайшая jammer зона удалена.", 3000);
				break;
			}
			default:
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "/dronejammer list | add [radius] | remove", 5000);
				break;
			}
		}
		catch (Exception arg)
		{
			Log.Write($"CmdDroneJammer Exception: {arg}");
		}
	}
}
