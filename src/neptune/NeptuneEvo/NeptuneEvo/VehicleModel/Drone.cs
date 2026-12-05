using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using GTANetworkAPI;
using Localization;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Events;
using NeptuneEvo.Fractions;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Jobs.Models;
using NeptuneEvo.Organizations.CrewSystem.Classes;
using NeptuneEvo.Organizations.CrewSystem.Extensions;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Table.Models;
using NeptuneEvo.Utils;
using NeptuneEvo.VehicleData.LocalData;
using NeptuneEvo.VehicleData.LocalData.Models;
using NeptuneEvo.World.War;
using NeptuneEvo.World.War.Models;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.VehicleModel;

internal class Drone : Script
{
	private static readonly nLog Log = new nLog("VehicleModel.Drone");

	private const string DroneTypePolice = "police";

	private const string DroneTypeScanner = "scanner";

	private const string DroneTypeKamikaze = "kamikaze";

	private const float ScannerRadius = 100f;

	private const int ScannerMarkerFadeMs = 4000;

	private const int ScannerCooldownMs = 30000;

	private const float HealthPolice = 5000f;

	private const float HealthScanner = 2500f;

	private const float HealthKamikaze = 5000f;

	private const float HealthAdmin = 5000f;

	private const int KamikazeDamage = 5000;

	private const float KamikazeRadius = 15f;

	private const int KamikazeSafeMs = 5000;

	private const float KamikazePosTolerance = 25f;

	private const float KamikazeFxRange = 350f;

	private static readonly uint KamikazeWeaponHash = NAPI.Util.GetHashKey("WEAPON_RPG");

	private const string DroneControlsTip = "WASD — полёт/поворот · Space/Ctrl — высота · F — выйти";

	private static readonly ConcurrentDictionary<int, ExtVehicle> PersonalDrones = new ConcurrentDictionary<int, ExtVehicle>();

	private static readonly ConcurrentDictionary<int, (DateTime LaunchUtc, int ItemSqlId)> KamikazeSessions = new ConcurrentDictionary<int, (DateTime, int)>();

	private static readonly ConcurrentDictionary<int, DateTime> ScannerCooldowns = new ConcurrentDictionary<int, DateTime>();

	private static readonly ConcurrentDictionary<int, byte> DroneCleanupGuard = new ConcurrentDictionary<int, byte>();

	private static Dictionary<int, (string, int)> FractionDroneData = new Dictionary<int, (string, int)>
	{
		{
			6,
			("spec2", 2)
		},
		{
			7,
			("spec1", 3)
		},
		{
			9,
			("spec1", 3)
		},
		{
			15,
			("spec2", 2)
		},
		{
			8,
			("spec2", 2)
		},
		{
			14,
			("spec1", 2)
		},
		{
			18,
			("spec1", 3)
		}
	};

	public static void ClearScannerCooldown(int uuid)
	{
		if (uuid > 0)
		{
			ScannerCooldowns.TryRemove(uuid, out var _);
		}
	}

	public static bool CanLaunch(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			return false;
		}
		if (sessionData.WarData.IsWarZone && NeptuneEvo.World.War.Repository.Wars.TryGetValue(sessionData.WarData.WarId, out NeptuneEvo.World.War.Models.WarData value) && value.Type == WarType.Gangs)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Дроны запрещены в зоне капта.", 3000);
			return false;
		}
		return true;
	}

	private static bool HasPoliceDroneItem(ExtPlayer player)
	{
		if (NeptuneEvo.Chars.Repository.isItem(player, "inventory", ItemId.PoliceDrone) == null)
		{
			return NeptuneEvo.Chars.Repository.isItem(player, "fastSlots", ItemId.PoliceDrone) != null;
		}
		return true;
	}

	private static ItemId? GetHeldDroneItem(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData?.ActiveWeap?.Item == null || sessionData.ActiveWeap.Index < 0)
		{
			return null;
		}
		ItemId itemId = sessionData.ActiveWeap.Item.ItemId;
		if (itemId == ItemId.PoliceDrone || itemId == ItemId.ScannerDrone || itemId == ItemId.KamikazeDrone)
		{
			return itemId;
		}
		return null;
	}

	private static void RemoveHandDroneAttachments(ExtPlayer player)
	{
		Attachments.RemoveAttachment(player, Attachments.AttachmentsName.PoliceDrone);
		Attachments.RemoveAttachment(player, Attachments.AttachmentsName.ScannerDrone);
		Attachments.RemoveAttachment(player, Attachments.AttachmentsName.KamikazeDrone);
	}

	private static void ApplyDroneTabletAnim(ExtPlayer player)
	{
		try
		{
			Trigger.PlayAnimation(player, "amb@code_human_in_bus_passenger_idles@female@tablet@base", "base", 49, share: true, "tablet");
		}
		catch (Exception ex)
		{
			Log.Write("ApplyDroneTabletAnim Exception: " + ex.ToString());
		}
	}

	private static void ClearDroneTabletAnim(ExtPlayer player)
	{
		try
		{
			Attachments.RemoveAttachment(player, Attachments.AttachmentsName.Tablet);
			Trigger.StopAnimation(player);
		}
		catch (Exception ex)
		{
			Log.Write("ClearDroneTabletAnim Exception: " + ex.ToString());
		}
	}

	private static Vector3 GetDroneSpawnPos(ExtPlayer player)
	{
		double num = (double)player.Heading * (Math.PI / 180.0);
		float num2 = (float)(0.0 - Math.Sin(num));
		float num3 = (float)Math.Cos(num);
		return new Vector3(player.Position.X + num2 * 2.5f, player.Position.Y + num3 * 2.5f, player.Position.Z + 2.2f);
	}

	private static void ApplyDroneHealth(ExtVehicle drone, float health)
	{
		try
		{
			if (!(drone == null) && drone.Exists)
			{
				drone.Health = health;
			}
		}
		catch
		{
		}
	}

	private static void BeginSeatedSession(ExtPlayer player, ExtVehicle drone, string droneType, Vector3 launchPos, float health)
	{
		try
		{
			drone.SetSharedData("droneOwner", player.Value);
		}
		catch
		{
		}
		ApplyDroneHealth(drone, health);
		RemoveHandDroneAttachments(player);
		ApplyDroneTabletAnim(player);
		ClientEvents.client_dron_init(player, launchPos.X, launchPos.Y, launchPos.Z);
		ClientEvents.client_drone_bind(player, drone.Value);
		ClientEvents.client_drone_type(player, droneType);
		ClientEvents.client_drone_toggle(player, true);
		DroneJammer.BroadcastZones(player);
	}

	[Command("drone")]
	public void CreateDrone(ExtPlayer player)
	{
		if (!player.IsCharacterData() || !CommandsAccess.CanUseCmd(player, "drone"))
		{
			return;
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return;
		}
		if (PersonalDrones.ContainsKey(characterData.UUID))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У вас уже запущен дрон.", 3000);
			return;
		}
		string numberPlate = VehicleManager.GenerateNumber(VehicleAccess.Admin, "DRONE-");
		Vector3 droneSpawnPos = GetDroneSpawnPos(player);
		ExtVehicle extVehicle = VehicleStreaming.CreateVehicle(4008920556u, droneSpawnPos, player.Rotation.Z, 0, 0, numberPlate, byte.MaxValue, locked: false, engine: true, 0u, 9999, -1, cm: false, cd: false, cmk: false, player.Name, VehicleAccess.Admin);
		if (extVehicle == null || !extVehicle.Exists)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось запустить дрон.", 3000);
			return;
		}
		extVehicle.SetSharedData("attachmentsData", JsonConvert.SerializeObject(new List<uint> { NAPI.Util.GetHashKey("spec1") }));
		extVehicle.SetSharedData("isDrone", true);
		extVehicle.SetSharedData("droneType", "police");
		extVehicle.SetSharedData("droneOwner", player.Value);
		characterData.ExteriorPos = player.Position;
		if (!PersonalDrones.TryAdd(characterData.UUID, extVehicle))
		{
			VehicleStreaming.DeleteVehicle(extVehicle);
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У вас уже запущен дрон.", 3000);
		}
		else
		{
			BeginSeatedSession(player, extVehicle, "police", characterData.ExteriorPos, 5000f);
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "WASD — полёт/поворот · Space/Ctrl — высота · F — выйти", 10000);
		}
	}

	[CustomEvent("server.table.dron")]
	public static void CreateDroneFraction(ExtPlayer player)
	{
		try
		{
			if (player.IsFractionAccess(RankToAccess.Dron) && CanLaunch(player))
			{
				if (!HasPoliceDroneItem(player))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Для запуска нужен полицейский дрон в инвентаре.", 3000);
				}
				else
				{
					TrySpawnPoliceDrone(player, requireFractionVehicle: true);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CreateDroneFraction Exception: " + ex.ToString());
		}
	}

	[CustomEvent("server.drone.launch")]
	public static void LaunchFromHands(ExtPlayer player)
	{
		try
		{
			if (!CanLaunch(player))
			{
				return;
			}
			ItemId? heldDroneItem = GetHeldDroneItem(player);
			if (!heldDroneItem.HasValue)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Достаньте дрон в руки.", 3000);
			}
			else if (heldDroneItem == ItemId.PoliceDrone)
			{
				if (!player.IsFractionAccess(RankToAccess.Dron))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoAccess), 3000);
				}
				else
				{
					TrySpawnPoliceDrone(player, requireFractionVehicle: false);
				}
			}
			else if (heldDroneItem == ItemId.ScannerDrone)
			{
				TrySpawnScannerDrone(player);
			}
			else if (heldDroneItem == ItemId.KamikazeDrone)
			{
				TrySpawnKamikazeDrone(player);
			}
		}
		catch (Exception ex)
		{
			Log.Write("LaunchFromHands Exception: " + ex.ToString());
		}
	}

	[CustomEvent("server.drone.exit")]
	public static void RemoteExit(ExtPlayer player, bool broken = false)
	{
		if (!InboundArgs.server_drone_exitArgs.TryParse(new object[1] { broken }, out var dto, out var _))
		{
			return;
		}
		broken = dto.A0;
		try
		{
			if (broken)
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Дрон уничтожен.", 4000);
			}
			CleanupPlayerDrone(player);
		}
		catch (Exception arg)
		{
			Log.Write($"RemoteExit Exception: {arg}");
		}
	}

	[CustomEvent("server.drone.scan")]
	public static void ScannerScan(ExtPlayer player)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || !PersonalDrones.TryGetValue(characterData.UUID, out ExtVehicle value) || value == null || !value.Exists || !value.HasSharedData("isDrone") || !value.HasSharedData("droneType") || value.GetSharedData<string>("droneType") != "scanner")
			{
				return;
			}
			Vector3 dronePos = value.Position;
			uint playerDimension = UpdateData.GetPlayerDimension(player);
			if (DroneJammer.IsInJammerZone(dronePos, playerDimension))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сканер заглушён в зоне jammer.", 3000);
				return;
			}
			if (ScannerCooldowns.TryGetValue(characterData.UUID, out var value2) && (ServerTime.NowMsk - value2).TotalMilliseconds < 30000.0)
			{
				int num = (int)Math.Ceiling((30000.0 - (ServerTime.NowMsk - value2).TotalMilliseconds) / 1000.0);
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"Сканер на перезарядке: {num} сек.", 3000);
				return;
			}
			ScannerCooldowns[characterData.UUID] = ServerTime.NowMsk;
			List<object> markers = new List<object>();
			HashSet<string> seen = new HashSet<string>();
			foreach (ExtPlayer player2 in NeptuneEvo.Character.Repository.GetPlayers())
			{
				if (!(player2 == null) && player2.IsCharacterData() && !(player2 == player) && !(dronePos.DistanceTo(player2.Position) > 100f))
				{
					AddMarker(player2.Position.X, player2.Position.Y, player2.Position.Z);
				}
			}
			string a = JsonConvert.SerializeObject(markers);
			List<ExtPlayer> list = new List<ExtPlayer> { player };
			if (player.GetPlayerCrew(out Crew crew))
			{
				ExtPlayer[] players = crew.GetPlayers();
				foreach (ExtPlayer extPlayer in players)
				{
					if (!(extPlayer == null) && !(extPlayer == player))
					{
						list.Add(extPlayer);
					}
				}
			}
			ClientEvents.client_drone_scanner_markersToPlayers(list.ToArray(), a, 4000);
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, $"Сканер: обнаружено целей — {markers.Count}.", 3000);
			void AddMarker(float x, float y, float z)
			{
				string item = $"{(int)(x * 10f)}:{(int)(y * 10f)}";
				if (seen.Add(item) && !(dronePos.DistanceTo(new Vector3(x, y, z)) > 105f))
				{
					markers.Add(new { x, y, z });
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("ScannerScan Exception: " + ex.ToString());
		}
	}

	private static bool TrySpawnPoliceDrone(ExtPlayer player, bool requireFractionVehicle)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return false;
		}
		int fractionId = player.GetFractionId();
		if (!FractionDroneData.ContainsKey(fractionId))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoAccess), 3000);
			return false;
		}
		if (Configs.FractionDrones[fractionId].Count >= FractionDroneData[fractionId].Item2)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.Only2DronesAvaible, FractionDroneData[fractionId].Item2), 5000);
			return false;
		}
		if (PersonalDrones.ContainsKey(characterData.UUID))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У вас уже запущен дрон.", 3000);
			return false;
		}
		ExtVehicle extVehicle = null;
		float z = player.Rotation.Z;
		string text = null;
		Vector3 pos;
		if (player.Vehicle != null)
		{
			extVehicle = ExtVehicle.FromVehicle(player.Vehicle);
			if (extVehicle != null && extVehicle.Exists)
			{
				VehicleLocalData vehicleLocalData = extVehicle.GetVehicleLocalData();
				if (vehicleLocalData != null && extVehicle.Model != 4008920556u && vehicleLocalData.Access == VehicleAccess.Fraction && vehicleLocalData.Fraction == fractionId)
				{
					pos = extVehicle.Position + new Vector3(2f, 2f, 0f);
					z = player.Rotation.Z;
					text = extVehicle.NumberPlate;
				}
				else
				{
					if (requireFractionVehicle)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouMustBeInVeh), 3000);
						return false;
					}
					pos = GetDroneSpawnPos(player);
				}
			}
			else
			{
				if (requireFractionVehicle)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouMustBeInVeh), 3000);
					return false;
				}
				pos = GetDroneSpawnPos(player);
			}
		}
		else
		{
			if (requireFractionVehicle)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouMustBeInVeh), 3000);
				return false;
			}
			pos = GetDroneSpawnPos(player);
		}
		string numberPlate = VehicleManager.GenerateNumber(VehicleAccess.Fraction, "DRONE-");
		ExtVehicle extVehicle2 = VehicleStreaming.CreateVehicle(4008920556u, pos, z, 0, 0, numberPlate, byte.MaxValue, locked: false, engine: false, 0u, 9999, -1, cm: false, cd: false, cmk: false, "NONE", VehicleAccess.Fraction, fractionId, -1, JobsId.None, 0f, 0);
		if (extVehicle2 == null || !extVehicle2.Exists)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось запустить дрон.", 3000);
			return false;
		}
		extVehicle2.SetSharedData("attachmentsData", JsonConvert.SerializeObject(new List<uint> { NAPI.Util.GetHashKey(FractionDroneData[fractionId].Item1) }));
		extVehicle2.SetSharedData("isDrone", true);
		extVehicle2.SetSharedData("droneType", "police");
		extVehicle2.SetSharedData("droneOwner", player.Value);
		Configs.FractionDrones[fractionId][extVehicle2] = text ?? "";
		characterData.ExteriorPos = player.Position;
		if (!PersonalDrones.TryAdd(characterData.UUID, extVehicle2))
		{
			Configs.FractionDrones[fractionId].Remove(extVehicle2);
			VehicleStreaming.DeleteVehicle(extVehicle2);
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У вас уже запущен дрон.", 3000);
			return false;
		}
		WeaponRepository.RemoveHands(player);
		BeginSeatedSession(player, extVehicle2, "police", characterData.ExteriorPos, 5000f);
		Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "WASD — полёт/поворот · Space/Ctrl — высота · F — выйти", 10000);
		return true;
	}

	private static bool TrySpawnScannerDrone(ExtPlayer player)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return false;
		}
		if (PersonalDrones.ContainsKey(characterData.UUID))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У вас уже запущен дрон.", 3000);
			return false;
		}
		Vector3 droneSpawnPos = GetDroneSpawnPos(player);
		string numberPlate = VehicleManager.GenerateNumber(VehicleAccess.Admin, "SCAN-");
		ExtVehicle extVehicle = VehicleStreaming.CreateVehicle(4008920556u, droneSpawnPos, player.Rotation.Z, 0, 0, numberPlate, byte.MaxValue, locked: false, engine: true, 0u, 9999, -1, cm: false, cd: false, cmk: false, player.Name, VehicleAccess.Admin);
		if (extVehicle == null || !extVehicle.Exists)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось запустить дрон.", 3000);
			return false;
		}
		extVehicle.SetSharedData("attachmentsData", JsonConvert.SerializeObject(new List<uint> { NAPI.Util.GetHashKey("spec2") }));
		extVehicle.SetSharedData("isDrone", true);
		extVehicle.SetSharedData("droneType", "scanner");
		extVehicle.SetSharedData("droneOwner", player.Value);
		characterData.ExteriorPos = player.Position;
		if (!PersonalDrones.TryAdd(characterData.UUID, extVehicle))
		{
			VehicleStreaming.DeleteVehicle(extVehicle);
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У вас уже запущен дрон.", 3000);
			return false;
		}
		WeaponRepository.RemoveHands(player);
		BeginSeatedSession(player, extVehicle, "scanner", characterData.ExteriorPos, 2500f);
		Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "WASD — полёт/поворот · Space/Ctrl — высота · F — выйти · удержание E — сканер", 10000);
		return true;
	}

	private static bool TrySpawnKamikazeDrone(ExtPlayer player)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return false;
		}
		if (PersonalDrones.ContainsKey(characterData.UUID))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У вас уже запущен дрон.", 3000);
			return false;
		}
		int valueOrDefault = (player.GetSessionData()?.ActiveWeap?.Item?.SqlId).GetValueOrDefault();
		Vector3 droneSpawnPos = GetDroneSpawnPos(player);
		string numberPlate = VehicleManager.GenerateNumber(VehicleAccess.Admin, "KAMI-");
		ExtVehicle extVehicle = VehicleStreaming.CreateVehicle(4008920556u, droneSpawnPos, player.Rotation.Z, 0, 0, numberPlate, byte.MaxValue, locked: false, engine: true, 0u, 9999, -1, cm: false, cd: false, cmk: false, player.Name, VehicleAccess.Admin);
		if (extVehicle == null || !extVehicle.Exists)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось запустить дрон.", 3000);
			return false;
		}
		extVehicle.SetSharedData("attachmentsData", JsonConvert.SerializeObject(new List<uint>
		{
			NAPI.Util.GetHashKey("spec3"),
			NAPI.Util.GetHashKey("drone_rpg")
		}));
		extVehicle.SetSharedData("isDrone", true);
		extVehicle.SetSharedData("droneType", "kamikaze");
		extVehicle.SetSharedData("droneOwner", player.Value);
		characterData.ExteriorPos = player.Position;
		if (!PersonalDrones.TryAdd(characterData.UUID, extVehicle))
		{
			VehicleStreaming.DeleteVehicle(extVehicle);
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У вас уже запущен дрон.", 3000);
			return false;
		}
		KamikazeSessions[characterData.UUID] = (ServerTime.NowMsk, valueOrDefault);
		WeaponRepository.RemoveHands(player);
		BeginSeatedSession(player, extVehicle, "kamikaze", characterData.ExteriorPos, 5000f);
		Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Камикадзе: 5 секунд защита от детонации. WASD — полёт/поворот · Space/Ctrl — высота · F — выйти", 10000);
		return true;
	}

	[CustomEvent("server.drone.detonate")]
	public static void KamikazeDetonate(ExtPlayer player, float x, float y, float z)
	{
		if (!InboundArgs.server_drone_detonateArgs.TryParse(new object[3] { x, y, z }, out var dto, out var _))
		{
			return;
		}
		x = dto.A0;
		y = dto.A1;
		z = dto.A2;
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || !PersonalDrones.TryGetValue(characterData.UUID, out ExtVehicle value) || value == null || !value.Exists || !value.HasSharedData("droneType") || value.GetSharedData<string>("droneType") != "kamikaze" || !KamikazeSessions.TryGetValue(characterData.UUID, out (DateTime, int) value2) || (ServerTime.NowMsk - value2.Item1).TotalMilliseconds < 4800.0)
			{
				return;
			}
			Vector3 vector = value.Position;
			Vector3 vector2 = new Vector3(x, y, z);
			if (vector.DistanceTo(vector2) <= 25f)
			{
				vector = vector2;
			}
			if (!KamikazeSessions.TryRemove(characterData.UUID, out value2))
			{
				return;
			}
			ConsumeKamikazeItem(player, value2.Item2);
			uint playerDimension = UpdateData.GetPlayerDimension(player);
			foreach (ExtPlayer item in Main.GetPlayersInRadiusOfPosition(vector, 15f, playerDimension))
			{
				if (!(item == null) && item.IsCharacterData() && !(item == player))
				{
					ApplyKamikazeDamage(item, player, 5000);
				}
			}
			ClientEvents.client_drone_explodeInRange(vector, 350f, vector.X, vector.Y, vector.Z);
			ParticleFx.PlayFXonPos(vector, 350f, vector.X, vector.Y, vector.Z, "core", "exp_grd_rpg_lod", 4000);
			ParticleFx.PlayFXonPos(vector, 350f, vector.X, vector.Y, vector.Z, "core", "exp_grd_rpg", 3500);
			ParticleFx.PlayFXonPos(vector, 350f, vector.X, vector.Y, vector.Z, "core", "exp_grd_vehicle_lod", 3500);
			ParticleFx.PlayFXonPos(vector, 350f, vector.X, vector.Y, vector.Z, "core", "exp_grd_boat", 3000);
			ParticleFx.PlayFXonPos(vector, 350f, vector.X, vector.Y, vector.Z, "core", "ent_sht_flame", 2500);
			CleanupPlayerDrone(player, warpBack: true, value);
		}
		catch (Exception ex)
		{
			Log.Write("KamikazeDetonate Exception: " + ex.ToString());
		}
	}

	private static void ConsumeKamikazeItem(ExtPlayer player, int itemSqlId)
	{
		try
		{
			if (itemSqlId > 0)
			{
				ItemStruct found = NeptuneEvo.Chars.Repository.isItem(player, "inventory", itemSqlId);
				if (found != null && found.Item != null && found.Item.ItemId == ItemId.KamikazeDrone)
				{
					if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
					{
						await NeptuneEvo.Chars.Repository.RemoveIndexAsync(player, found.Location ?? "", found.Index).ConfigureAwait(continueOnCapturedContext: false);
					}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "ConsumeKamikazeItem", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\VehicleModel\\Drone.cs", 616) != TaskQueueAdmitResult.Accepted)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
					}
					return;
				}
			}
			ItemStruct byId = NeptuneEvo.Chars.Repository.isItem(player, "inventory", ItemId.KamikazeDrone) ?? NeptuneEvo.Chars.Repository.isItem(player, "fastSlots", ItemId.KamikazeDrone);
			if (byId != null && Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				await NeptuneEvo.Chars.Repository.RemoveIndexAsync(player, byId.Location ?? "", byId.Index).ConfigureAwait(continueOnCapturedContext: false);
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "ConsumeKamikazeItem", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\VehicleModel\\Drone.cs", 630) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("ConsumeKamikazeItem Exception: " + ex.ToString());
		}
	}

	private static void ApplyKamikazeDamage(ExtPlayer target, ExtPlayer attacker, int damage)
	{
		CustomDamage.PlayerDamage(target, attacker, KamikazeWeaponHash, damage);
	}

	public static void CleanupPlayerDrone(ExtPlayer player, bool warpBack = true, ExtVehicle? preferredVehicle = null)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			int uUID = characterData.UUID;
			if (!DroneCleanupGuard.TryAdd(uUID, 1))
			{
				return;
			}
			try
			{
				KamikazeSessions.TryRemove(uUID, out (DateTime, int) _);
				ExtVehicle extVehicle = null;
				bool flag = PersonalDrones.TryRemove(uUID, out ExtVehicle value2);
				if (flag)
				{
					extVehicle = value2;
				}
				if (extVehicle == null && preferredVehicle != null && preferredVehicle.Exists && preferredVehicle.HasSharedData("isDrone") && preferredVehicle.GetSharedData<bool>("isDrone"))
				{
					extVehicle = preferredVehicle;
				}
				if (extVehicle == null && player.IsInVehicle)
				{
					ExtVehicle extVehicle2 = ExtVehicle.FromVehicle(player.Vehicle);
					if (extVehicle2 != null && extVehicle2.Exists && extVehicle2.HasSharedData("isDrone") && extVehicle2.GetSharedData<bool>("isDrone"))
					{
						extVehicle = extVehicle2;
					}
				}
				bool flag2 = characterData.ExteriorPos != null && (Math.Abs(characterData.ExteriorPos.X) > 0.01f || Math.Abs(characterData.ExteriorPos.Y) > 0.01f);
				if (!flag && extVehicle == null && !flag2)
				{
					return;
				}
				VehicleLocalData vehicleLocalData = ((extVehicle != null && extVehicle.Exists) ? extVehicle.GetVehicleLocalData() : null);
				string text = null;
				int num = -1;
				Vector3 exteriorPos = characterData.ExteriorPos;
				Vector3 position = player.Position;
				int vehId = -1;
				if (extVehicle != null && extVehicle.Exists)
				{
					position = extVehicle.Position;
					vehId = extVehicle.Value;
				}
				if (vehicleLocalData != null && vehicleLocalData.Access == VehicleAccess.Fraction && Configs.FractionDrones.ContainsKey(vehicleLocalData.Fraction) && extVehicle != null && Configs.FractionDrones[vehicleLocalData.Fraction].ContainsKey(extVehicle))
				{
					text = Configs.FractionDrones[vehicleLocalData.Fraction][extVehicle];
					num = vehicleLocalData.Fraction;
					Configs.FractionDrones[vehicleLocalData.Fraction].Remove(extVehicle);
				}
				if (extVehicle != null && extVehicle.Exists)
				{
					try
					{
						extVehicle.SetSharedData("attachmentsData", "[]");
						extVehicle.SetSharedData("isDrone", false);
						extVehicle.SetSharedData("droneType", "");
						extVehicle.SetSharedData("droneOwner", -1);
					}
					catch
					{
					}
					if (player.IsInVehicle && player.Vehicle == extVehicle)
					{
						try
						{
							player.WarpOutOfVehicle();
						}
						catch
						{
						}
					}
					ExtVehicle toDelete = extVehicle;
					ClientEvents.client_drone_forceCleanupInRange(position, 250f, vehId);
					ClientEvents.client_drone_forceCleanup(player, vehId);
					Timers.StartOnce(300, () =>
					{
						Trigger.SetMainTask(() =>
						{
							try
							{
								if (toDelete != null && toDelete.Exists)
								{
									VehicleStreaming.DeleteVehicle(toDelete);
								}
							}
							catch (Exception arg)
							{
								Log.Write($"CleanupPlayerDrone DeleteVehicle Exception: {arg}");
							}
							Timers.StartOnce(250, () =>
							{
								Trigger.SetMainTask(() =>
								{
									try
									{
										if (toDelete != null && toDelete.Exists)
										{
											Log.Write($"CleanupPlayerDrone force Delete vehId={vehId}");
											toDelete.Delete();
										}
									}
									catch (Exception arg2)
									{
										Log.Write($"CleanupPlayerDrone force Delete Exception: {arg2}");
									}
								}, "CleanupPlayerDrone", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\VehicleModel\\Drone.cs", 742);
							}, isnapitask: true, "CleanupPlayerDrone", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\VehicleModel\\Drone.cs", 742);
						}, "CleanupPlayerDrone", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\VehicleModel\\Drone.cs", 730);
					}, isnapitask: true, "CleanupPlayerDrone", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\VehicleModel\\Drone.cs", 730);
				}
				RemoveHandDroneAttachments(player);
				ClearDroneTabletAnim(player);
				ClientEvents.client_drone_toggle(player, false);
				ClientEvents.client_drone_type(player, "");
				ClientEvents.client_drone_scanner_clear(player);
				ClientEvents.client_drone_held(player, 0);
				Vector3 vector = exteriorPos;
				characterData.ExteriorPos = new Vector3();
				if (!warpBack)
				{
					return;
				}
				if (!string.IsNullOrEmpty(text) && num >= 0)
				{
					ExtVehicle vehicleToNumber = NeptuneEvo.VehicleData.LocalData.Repository.GetVehicleToNumber(VehicleAccess.Fraction, text);
					if (vehicleToNumber != null)
					{
						List<int> list = new List<int> { 0, 1, 2 };
						foreach (ExtPlayer player2 in NeptuneEvo.Character.Repository.GetPlayers())
						{
							if (player2.IsCharacterData() && player2.IsInVehicle && !(player2.Vehicle != vehicleToNumber) && list.Contains(player2.VehicleSeat))
							{
								list.Remove(player2.VehicleSeat);
							}
						}
						if (list.Count == 0)
						{
							TeleportDetectMonitor.SetEntityPositionWithReset(player, new Vector3(vehicleToNumber.Position.X + 3f, vehicleToNumber.Position.Y + 3f, vehicleToNumber.Position.Z));
						}
						else
						{
							VehicleManager.SafeSetIntoVehicle(player, vehicleToNumber, list[0]);
						}
						return;
					}
				}
				if (vector != null && (Math.Abs(vector.X) > 0.01f || Math.Abs(vector.Y) > 0.01f))
				{
					TeleportDetectMonitor.SetEntityPositionWithReset(player, vector);
				}
			}
			finally
			{
				DroneCleanupGuard.TryRemove(uUID, out var _);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CleanupPlayerDrone Exception: " + ex.ToString());
		}
	}

	[ServerEvent(Event.PlayerEnterVehicle)]
	public void Event_OnPlayerEnterVehicle(ExtPlayer player, Vehicle vehicle, sbyte seatId)
	{
		try
		{
			if (player == null || vehicle == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			ExtVehicle extVehicle = ExtVehicle.FromVehicle(vehicle);
			if (extVehicle != null && extVehicle.Exists && extVehicle.HasSharedData("isDrone") && extVehicle.GetSharedData<bool>("isDrone"))
			{
				try
				{
					player.WarpOutOfVehicle();
					return;
				}
				catch
				{
					return;
				}
			}
			if (PersonalDrones.ContainsKey(characterData.UUID))
			{
				CleanupPlayerDrone(player);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"Event_OnPlayerEnterVehicle Exception: {arg}");
		}
	}

	[ServerEvent(Event.PlayerExitVehicle)]
	public void Event_OnPlayerExitVehicle(ExtPlayer player, Vehicle vehicleDrone)
	{
		try
		{
			if (player == null || vehicleDrone == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				ExtVehicle extVehicle = ExtVehicle.FromVehicle(vehicleDrone);
				if (!(extVehicle == null) && extVehicle.Exists && extVehicle.HasSharedData("isDrone") && extVehicle.GetSharedData<bool>("isDrone") && (PersonalDrones.ContainsKey(characterData.UUID) || (extVehicle.HasSharedData("droneOwner") && extVehicle.GetSharedData<int>("droneOwner") == player.Value)))
				{
					CleanupPlayerDrone(player, warpBack: true, extVehicle);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("Event_OnPlayerExitVehicle Exception: " + ex.ToString());
		}
	}

	[ServerEvent(Event.PlayerDeath)]
	public void OnPlayerDeath(ExtPlayer player, ExtPlayer killer, uint reason)
	{
		CleanupPlayerDrone(player, warpBack: false);
	}

	[ServerEvent(Event.PlayerDisconnected)]
	public void OnPlayerDisconnected(ExtPlayer player, DisconnectionType type, string reason)
	{
		CleanupPlayerDrone(player, warpBack: false);
	}
}
