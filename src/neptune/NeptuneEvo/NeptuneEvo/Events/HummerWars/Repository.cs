using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GTANetworkAPI;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Utils.Sync;
using NeptuneEvo.VehicleData.LocalData.Models;
using NeptuneEvo.VehicleModel;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Events.HummerWars;

public class Repository : Script
{
	private static readonly nLog Log = new nLog("Events.HummerWars");

	private static List<Vector3> HummerSpawnPoints = new List<Vector3>
	{
		new Vector3(2654.9934f, 1671.1798f, 24.717735f),
		new Vector3(2676.0793f, 1609.2812f, 24.728043f),
		new Vector3(2752.9163f, 1652.2336f, 24.792036f),
		new Vector3(2785.1714f, 1686.9968f, 24.753677f),
		new Vector3(2790.5542f, 1593.3606f, 24.731241f),
		new Vector3(2825.5537f, 1576.59f, 24.785332f),
		new Vector3(2854.7627f, 1468.769f, 24.783604f),
		new Vector3(2732.2307f, 1371.344f, 24.752823f),
		new Vector3(2747.0203f, 1445.687f, 24.7202f),
		new Vector3(2675.2795f, 1430.2025f, 24.729845f)
	};

	private static List<Vector3> HummerSpawnRotation = new List<Vector3>
	{
		new Vector3(-0.13685405f, -0.027968336f, 179.82333f),
		new Vector3(-0.31440577f, -0.05128011f, 91.911064f),
		new Vector3(-0.18541525f, -0.97248536f, -89.11945f),
		new Vector3(-0.10852481f, -1.4530311f, 93.227165f),
		new Vector3(-0.11890537f, -0.075005636f, -112.7751f),
		new Vector3(-0.04352934f, 0.08438995f, 158.37283f),
		new Vector3(-0.22312278f, 0.005383855f, 72.74882f),
		new Vector3(-0.07216768f, -0.006422937f, 0.76610553f),
		new Vector3(-0.118358806f, -0.10172164f, -15.441076f),
		new Vector3(-0.022973347f, -0.004863574f, -0.07045811f)
	};

	private static List<HummerData> ActiveHummers = new List<HummerData>();

	private static bool HummerWarsActive;

	private static DateTime EventStartTime = DateTime.MinValue;

	private static readonly GreenZoneDefinition Zone = LoadZone();

	private static Dictionary<int, string> HummerTypes = new Dictionary<int, string>
	{
		{ 0, "Химический" },
		{ 1, "Медицинский" },
		{ 2, "Государственный" },
		{ 3, "Военный" }
	};

	public static bool IsHummerWarsActive()
	{
		return HummerWarsActive;
	}

	private static GreenZoneDefinition LoadZone()
	{
		using Stream stream = typeof(Repository).Assembly.GetManifestResourceStream("NeptuneEvo.VzhZone.json") ?? throw new InvalidOperationException("VZH geometry resource missing");
		using StreamReader streamReader = new StreamReader(stream);
		return JsonConvert.DeserializeObject<GreenZoneDefinition>(streamReader.ReadToEnd()) ?? throw new InvalidOperationException("VZH geometry invalid");
	}

	public static bool IsWithinZone(Vector3 position, uint dimension)
	{
		if (dimension != 0 || position == null || !float.IsFinite(position.X) || !float.IsFinite(position.Y) || !float.IsFinite(position.Z))
		{
			return false;
		}
		List<GreenZoneVertex> vertices = Zone.vertices;
		if (position.Z < vertices.Min((GreenZoneVertex vertex) => vertex.z) - 1.12f || position.Z > vertices.Max((GreenZoneVertex vertex) => vertex.z) - 1.12f + Zone.height)
		{
			return false;
		}
		return GreenZoneGeometry.PointInPolygon2D(position.X, position.Y, vertices);
	}

	public static bool IsInVzhZone(ExtPlayer? player)
	{
		if (HummerWarsActive && player != null && player.Exists)
		{
			return IsWithinZone(player.Position, player.Dimension);
		}
		return false;
	}

	public static bool BlocksAcrossBoundary(ExtPlayer attacker, ExtPlayer target)
	{
		if (HummerWarsActive && attacker != null && target != null)
		{
			return IsInVzhZone(attacker) != IsInVzhZone(target);
		}
		return false;
	}

	public static void SyncVzhFlag(ExtPlayer player)
	{
		if (player == null)
		{
			return;
		}
		try
		{
			bool flag = IsInVzhZone(player);
			if (!player.HasSharedData("VZH") || player.GetSharedData<bool>("VZH") != flag)
			{
				player.SetSharedData("VZH", flag);
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null)
			{
				if (flag)
				{
					sessionData.InsideRedZone = 1;
				}
				else if (sessionData.InsideRedZone == 1)
				{
					sessionData.InsideRedZone = -1;
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"SyncVzhFlag Exception: {arg}");
		}
	}

	private static void RefreshVzhFlags()
	{
		foreach (ExtPlayer player in NeptuneEvo.Character.Repository.GetPlayers())
		{
			SyncVzhFlag(player);
		}
	}

	public static void SyncHummerWarsState(ExtPlayer player)
	{
		if (player != null && player.IsCharacterData())
		{
			ClientEvents.client_HummerWars_active(player, HummerWarsActive);
			SyncVzhFlag(player);
		}
	}

	private static int GetColorHummer(int type)
	{
		return type switch
		{
			0 => 0, 
			1 => 27, 
			2 => 134, 
			3 => 128, 
			_ => 0, 
		};
	}

	[ServerEvent(Event.ResourceStart)]
	public void Event_ResourceStart()
	{
		if (ServerBootCoordinator.DeferResourceStart("NeptuneEvo.Events.HummerWars.Repository.Event_ResourceStart", () =>
		{
			Event_ResourceStart();
		}))
		{
			return;
		}
		Timers.Start("HummerWarsTimer", 60000, () =>
		{
			CheckHummerWarsTime();
		}, isnapitask: true);
		Timers.Start("HummerWarsZone", 500, () =>
		{
			if (HummerWarsActive)
			{
				RefreshVzhFlags();
			}
		}, isnapitask: true);
		Log.Write("HummerWars resource started.");
	}

	private static void CheckHummerWarsTime()
	{
		try
		{
			if (!HummerWarsActive && Schedule.DueDaily("vzh.start", 19, 0))
			{
				StartHummerWars();
			}
			if (HummerWarsActive)
			{
				if (Schedule.DueDaily("vzh.spawn.19_10", 19, 10))
				{
					SpawnHummer(1);
				}
				if (Schedule.DueDaily("vzh.spawn.19_20", 19, 20))
				{
					SpawnHummer(1);
				}
				if (Schedule.DueDaily("vzh.spawn.19_30", 19, 30))
				{
					SpawnHummer(1);
				}
				if (Schedule.DueDaily("vzh.spawn.19_40", 19, 40))
				{
					SpawnHummer(2);
				}
				if (Schedule.DueDaily("vzh.stop", 20, 0))
				{
					StopHummerWars();
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CheckHummerWarsTime Exception: " + ex.ToString());
		}
	}

	private static void SendMessageFractions(string message, bool phone = false, string? NotifyTypeValue = null, string? AdminLog = null)
	{
		try
		{
			foreach (ExtPlayer player in NeptuneEvo.Character.Repository.GetPlayers())
			{
				try
				{
					if (player.GetFractionMemberData() != null)
					{
						Trigger.SendChatMessage(player, "!{#cc971b}[ВЗХ] " + message);
						switch (NotifyTypeValue)
						{
						case "Warning":
							Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, message, 3000);
							break;
						case "Error":
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, message, 3000);
							break;
						case "Info":
							Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, message, 3000);
							break;
						case "Success":
							Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, message, 3000);
							break;
						}
					}
				}
				catch (Exception ex)
				{
					Log.Write("SendMessageFractions Foreach Exception: " + ex.ToString());
				}
			}
			if (AdminLog != null)
			{
				Trigger.SendToAdmins(3, "!{#FF0000}[A][ВЗХ] " + AdminLog + ".", 0);
			}
		}
		catch (Exception ex2)
		{
			Log.Write("SendMessageFractions Exception: " + ex2.ToString());
		}
	}

	public static void StartHummerWars()
	{
		try
		{
			if (HummerWarsActive)
			{
				Log.Write("Hummer Wars already active!");
				return;
			}
			HummerWarsActive = true;
			EventStartTime = DateTime.Now;
			Log.Write("Hummer Wars Started!");
			Trigger.SetMainTask(() =>
			{
				ClientEvents.client_HummerWars_activeForAll(true);
				RefreshVzhFlags();
			}, "StartHummerWars", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\VzhEvent.cs", 247);
			SendMessageFractions("~o~Внимание! Война за Хаммеры начинается!~w~", phone: true);
		}
		catch (Exception ex)
		{
			Log.Write("StartHummerWars Exception: " + ex.ToString());
		}
	}

	private static void SpawnHummer(int Count_Hummers)
	{
		for (int i = 0; i < Count_Hummers; i++)
		{
			try
			{
				int index = ThreadSafeRandom.Next(0, HummerSpawnPoints.Count);
				Vector3 vector = HummerSpawnPoints[index];
				Vector3 vector2 = HummerSpawnRotation[index];
				int num = ThreadSafeRandom.Next(0, HummerTypes.Count);
				string text = HummerTypes[num];
				int colorHummer = GetColorHummer(num);
				ExtVehicle extVehicle = VehicleStreaming.CreateVehicle(NAPI.Util.GetHashKey("patriot"), vector, vector2.Z, colorHummer, colorHummer, "VZH" + ThreadSafeRandom.Next(1000, 9999), byte.MaxValue, locked: true, engine: false, 0u, 120, -1, cm: true, cd: false, cmk: false, "VZH", VehicleAccess.VZH);
				if (extVehicle == null)
				{
					Log.Write($"[ERROR] Не удалось создать vehicle для события HummerWars. Spawn position: {vector}");
					break;
				}
				HummerData item = new HummerData
				{
					Vehicle = extVehicle,
					Type = text,
					NumbPlate = extVehicle.NumberPlate,
					Position = vector
				};
				ActiveHummers.Add(item);
				Log.Write($"Spawned a {text} at {vector} with plate {extVehicle.NumberPlate}");
				SendMessageFractions("~o~Внимание! Хаммер типа " + text + " заспавнился!~w~", phone: true);
				string inventory = VehicleManager.GetVehicleToInventory(extVehicle.NumberPlate);
				int maxSlots = vMain.GetMaxSlots(extVehicle);
				int lootTypeIndex = num;
				Trigger.SetTask(() =>
				{
					try
					{
						GenerateHummerLoot(inventory, maxSlots, lootTypeIndex);
					}
					catch (Exception arg)
					{
						Log.Write($"GenerateHummerLoot Exception: {arg}");
					}
				}, "SpawnHummer", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\VzhEvent.cs", 297);
			}
			catch (Exception ex)
			{
				Log.Write("SpawnHummer Exception: " + ex.ToString());
			}
		}
	}

	public static void GenerateHummerLoot(ExtVehicle vehicle, int hummerType)
	{
		if (!(vehicle == null))
		{
			GenerateHummerLoot(VehicleManager.GetVehicleToInventory(vehicle.NumberPlate), vMain.GetMaxSlots(vehicle), hummerType);
		}
	}

	private static void GenerateHummerLoot(string inventory, int maxSlots, int hummerType)
	{
		switch (hummerType)
		{
		case 0:
			NeptuneEvo.Chars.Repository.AddNewItem(null, inventory, "vehicle", ItemId.Drugs, ThreadSafeRandom.Next(20, 41), "", stack: true, maxSlots);
			NeptuneEvo.Chars.Repository.AddNewItem(null, inventory, "vehicle", ItemId.Spank, ThreadSafeRandom.Next(8, 30), "", stack: true, maxSlots);
			NeptuneEvo.Chars.Repository.AddNewItem(null, inventory, "vehicle", ItemId.GasCan, ThreadSafeRandom.Next(1, 3), "", stack: true, maxSlots);
			if (ThreadSafeRandom.Next(0, 100) < 70)
			{
				NeptuneEvo.Chars.Repository.AddNewItem(null, inventory, "vehicle", ItemId.Cocaine, ThreadSafeRandom.Next(10, 41), "", stack: true, maxSlots);
			}
			if (ThreadSafeRandom.Next(0, 100) < 75)
			{
				NeptuneEvo.Chars.Repository.AddNewItem(null, inventory, "vehicle", ItemId.Beer, ThreadSafeRandom.Next(5, 21), "", stack: true, maxSlots);
			}
			if (ThreadSafeRandom.Next(0, 100) < 25)
			{
				NeptuneEvo.Chars.Repository.AddNewItem(null, inventory, "vehicle", ItemId.Bong, ThreadSafeRandom.Next(1, 3), "", stack: true, maxSlots);
			}
			break;
		case 1:
			NeptuneEvo.Chars.Repository.AddNewItem(null, inventory, "vehicle", ItemId.HealthKit, ThreadSafeRandom.Next(25, 41), "", stack: true, maxSlots);
			NeptuneEvo.Chars.Repository.AddNewItem(null, inventory, "vehicle", ItemId.Bint, ThreadSafeRandom.Next(25, 51), "", stack: true, maxSlots);
			NeptuneEvo.Chars.Repository.AddNewItem(null, inventory, "vehicle", ItemId.Crisps, ThreadSafeRandom.Next(20, 26), "", stack: true, maxSlots);
			if (ThreadSafeRandom.Next(0, 100) < 10)
			{
				NeptuneEvo.Chars.Repository.AddNewItem(null, inventory, "vehicle", ItemId.defibrillator, ThreadSafeRandom.Next(1, 4), "", stack: true, maxSlots);
			}
			if (ThreadSafeRandom.Next(0, 100) < 70)
			{
				NeptuneEvo.Chars.Repository.AddNewItem(null, inventory, "vehicle", ItemId.Epinephrine, ThreadSafeRandom.Next(25, 51), "", stack: true, maxSlots);
			}
			if (ThreadSafeRandom.Next(0, 100) < 10)
			{
				NeptuneEvo.Chars.Repository.AddNewItem(null, inventory, "vehicle", ItemId.self_reanimation, ThreadSafeRandom.Next(1, 3), "", stack: true, maxSlots);
			}
			break;
		case 2:
		{
			for (int j = 0; j < ThreadSafeRandom.Next(20, 41); j++)
			{
				NeptuneEvo.Chars.Repository.AddNewItem(null, inventory, "vehicle", ItemId.BodyArmorHeavyService, 1, BodyArmorSerial.Format("GOV", 100), stack: true, maxSlots);
			}
			NeptuneEvo.Chars.Repository.AddNewItem(null, inventory, "vehicle", ItemId.RiflesAmmo, ThreadSafeRandom.Next(250, 501), "", stack: true, maxSlots);
			if (ThreadSafeRandom.Next(0, 100) < 60)
			{
				NeptuneEvo.Chars.Repository.AddNewItem(null, inventory, "vehicle", ItemId.SpecialCarbineMk2, ThreadSafeRandom.Next(1, 6), "", stack: true, maxSlots);
			}
			if (ThreadSafeRandom.Next(0, 100) < 75)
			{
				NeptuneEvo.Chars.Repository.AddNewItem(null, inventory, "vehicle", ItemId.Knife, ThreadSafeRandom.Next(1, 4), "", stack: true, maxSlots);
			}
			if (ThreadSafeRandom.Next(0, 100) < 70)
			{
				NeptuneEvo.Chars.Repository.AddNewItem(null, inventory, "vehicle", ItemId.MarksmanRifle, ThreadSafeRandom.Next(1, 4), "", stack: true, maxSlots);
			}
			if (ThreadSafeRandom.Next(0, 100) < 45)
			{
				NeptuneEvo.Chars.Repository.AddNewItem(null, inventory, "vehicle", ItemId.SpecialCarbine, ThreadSafeRandom.Next(1, 4), "", stack: true, maxSlots);
			}
			break;
		}
		case 3:
		{
			NeptuneEvo.Chars.Repository.AddNewItem(null, inventory, "vehicle", ItemId.Material, ThreadSafeRandom.Next(7500, 12501), "", stack: true, maxSlots);
			for (int i = 0; i < ThreadSafeRandom.Next(25, 51); i++)
			{
				NeptuneEvo.Chars.Repository.AddNewItem(null, inventory, "vehicle", ItemId.BodyArmorHeavyCriminal, 1, BodyArmorSerial.MatWar(100), stack: true, maxSlots);
			}
			if (ThreadSafeRandom.Next(0, 100) < 15)
			{
				NeptuneEvo.Chars.Repository.AddNewItem(null, inventory, "vehicle", ItemId.HeavySniper, ThreadSafeRandom.Next(1, 4), "", stack: true, maxSlots);
			}
			if (ThreadSafeRandom.Next(0, 100) < 70)
			{
				NeptuneEvo.Chars.Repository.AddNewItem(null, inventory, "vehicle", ItemId.SpecialCarbine, ThreadSafeRandom.Next(1, 4), "", stack: true, maxSlots);
			}
			if (ThreadSafeRandom.Next(0, 100) < 40)
			{
				NeptuneEvo.Chars.Repository.AddNewItem(null, inventory, "vehicle", ItemId.CombatMGMk2, ThreadSafeRandom.Next(1, 3), "", stack: true, maxSlots);
			}
			break;
		}
		default:
			Console.WriteLine("Unknown Hummer Type: " + hummerType);
			break;
		}
	}

	private static void StopHummerWars()
	{
		try
		{
			if (ActiveHummers == null)
			{
				Log.Write("ActiveHummers is null. Skipping loop.");
				return;
			}
			foreach (HummerData activeHummer in ActiveHummers)
			{
				if (activeHummer.Vehicle != null && activeHummer.Vehicle.NumberPlate == activeHummer.NumbPlate)
				{
					NeptuneEvo.Chars.Repository.RemoveAll(VehicleManager.GetVehicleToInventory(activeHummer.Vehicle.NumberPlate));
					VehicleStreaming.DeleteVehicle(activeHummer.Vehicle);
				}
			}
			ActiveHummers.Clear();
			HummerWarsActive = false;
			Log.Write("Hummer Wars Stopped!");
			Trigger.SetMainTask(() =>
			{
				ClientEvents.client_HummerWars_activeForAll(false);
				RefreshVzhFlags();
			}, "StopHummerWars", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\VzhEvent.cs", 418);
			SendMessageFractions("~o~Война за Хаммеры окончена!~w~", phone: true);
		}
		catch (Exception ex)
		{
			Log.Write("StopHummerWars Exception: " + ex.ToString());
		}
	}

	[Command("hummerstart")]
	public static void CMD_starthummerstart(ExtPlayer player)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null && characterData.AdminLVL >= 8)
			{
				if (HummerWarsActive)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ивент Хаммеры уже активен!", 3000);
					return;
				}
				StartHummerWars();
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Запустили ивент Хаммеры", 3000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_starthummerstart Exception: " + ex.ToString());
		}
	}

	[Command("hummerstop")]
	public static void CMD_stophummerstop(ExtPlayer player)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null && characterData.AdminLVL >= 8)
			{
				if (!HummerWarsActive)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ивент Хаммеры неактивен!", 3000);
					return;
				}
				StopHummerWars();
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Остановили ивент Хаммеры", 3000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_stophummerstop Exception: " + ex.ToString());
		}
	}
}
