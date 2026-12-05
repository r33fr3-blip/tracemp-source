using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using GTANetworkAPI;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Fractions.FortMaterials;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Fractions.SupplyRequests;
using NeptuneEvo.Handles;
using NeptuneEvo.Inventory.Crafting;
using NeptuneEvo.Jobs.Postavka;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.VehicleData.LocalData;
using NeptuneEvo.VehicleData.LocalData.Models;
using Redage.SDK;

namespace NeptuneEvo.Fractions.SupplyCombat;

public class Repository : Script
{
	private class VehicleCombatState
	{
		public ExtVehicle? Vehicle;
	}

	private class FractionRoster
	{
		public readonly List<int> Claimed = new List<int>();

		public readonly List<int> Waiting = new List<int>();
	}

	private class SupplySession
	{
		public readonly int RequestId;

		public readonly ConcurrentDictionary<int, VehicleCombatState> Vehicles = new ConcurrentDictionary<int, VehicleCombatState>();

		public readonly ConcurrentDictionary<int, FractionRoster> Rosters = new ConcurrentDictionary<int, FractionRoster>();

		public readonly ConcurrentDictionary<int, int> ParticipantToFraction = new ConcurrentDictionary<int, int>();

		public readonly ConcurrentDictionary<int, int> WaitingToFraction = new ConcurrentDictionary<int, int>();

		public readonly ConcurrentDictionary<int, int> HospitalDeaths = new ConcurrentDictionary<int, int>();

		public readonly ConcurrentDictionary<int, byte> RkExhausted = new ConcurrentDictionary<int, byte>();

		public readonly ConcurrentDictionary<int, DateTime> WantedCooldown = new ConcurrentDictionary<int, DateTime>();

		public SupplySession(int requestId)
		{
			RequestId = requestId;
		}
	}

	private static readonly nLog Log = new nLog("Fractions.SupplyCombat");

	public const float ZoneRadius = 100f;

	public const int WantedLevelOnBarracks = 1;

	public const int WantedCooldownSec = 30;

	private static readonly uint BarracksHash = 3471458123u;

	private static readonly uint Barracks2Hash = NAPI.Util.GetHashKey("barracks2");

	private static readonly uint Barracks3Hash = NAPI.Util.GetHashKey("barracks3");

	private static readonly int StunGunHash = 911657153;

	private static readonly object SessionLock = new object();

	private static readonly ConcurrentDictionary<int, SupplySession> Sessions = new ConcurrentDictionary<int, SupplySession>();

	private static readonly ConcurrentDictionary<int, int> PlayerSessions = new ConcurrentDictionary<int, int>();

	private static readonly ConcurrentDictionary<int, int> AwaitingHospital = new ConcurrentDictionary<int, int>();

	private static bool TickStarted;

	public static bool HasActiveVehicles()
	{
		return Sessions.Values.Any((SupplySession session) => session.Vehicles.Count > 0);
	}

	public static bool EnsurePickupAccess(ExtPlayer player)
	{
		int activeRequestId = NeptuneEvo.Fractions.SupplyRequests.Repository.ActiveRequestId;
		if (activeRequestId <= 0 || !CanFight(player))
		{
			return false;
		}
		SupplySession orAdd = Sessions.GetOrAdd(activeRequestId, (int id) => new SupplySession(id));
		if (!IsNearAnySupplyVehicle(player, orAdd, 100f))
		{
			return !IsRkExhausted(player, activeRequestId);
		}
		SelectSession(player, orAdd);
		TryClaimOrPassive(player, orAdd);
		EnsureTick();
		if (orAdd.ParticipantToFraction.ContainsKey(player.GetUUID()))
		{
			return !IsRkExhausted(player, activeRequestId);
		}
		return false;
	}

	public static void CompleteDelivery(int requestId)
	{
		lock (SessionLock)
		{
			if (Sessions.TryGetValue(requestId, out SupplySession value) && value.Vehicles.Count == 0 && (!ContainerSpawn.GlobalVariables.isPostavkaStarted || NeptuneEvo.Fractions.SupplyRequests.Repository.ActiveRequestId != requestId) && !MaterialCarryService.HasForRequest(requestId))
			{
				EndSessionUnlocked(value, completeTransport: false);
			}
		}
	}

	public static bool HasPostavkaVehicleInWorld()
	{
		foreach (ExtVehicle item in VehicleWorldSnapshotCache.CaptureGeneration().Vehicles)
		{
			if (item != null && item.Exists && IsPostavkaVehicle(item))
			{
				return true;
			}
		}
		return false;
	}

	public static List<ExtVehicle> CollectPostavkaVehicles()
	{
		List<ExtVehicle> list = new List<ExtVehicle>();
		foreach (ExtVehicle item in VehicleWorldSnapshotCache.CaptureGeneration().Vehicles)
		{
			if (item != null && item.Exists && IsPostavkaVehicle(item))
			{
				list.Add(item);
			}
		}
		return list;
	}

	public static void ClearPostavkaFlags(IEnumerable<ExtVehicle> vehicles)
	{
		foreach (ExtVehicle vehicle in vehicles)
		{
			if (!(vehicle == null) && vehicle.Exists)
			{
				VehicleLocalData vehicleLocalData = vehicle.GetVehicleLocalData();
				if (vehicleLocalData != null)
				{
					vehicleLocalData.CutCargoLock = false;
				}
				vehicle.SetSharedData("IS_POSTAVKA_VEHICLE", false);
				vehicle.SetSharedData("SUPPLY_SPEED_CAP", -1f);
				vehicle.SetSharedData("SUPPLY_BARRICADE", false);
				vehicle.SetSharedData("SUPPLY_EMPTY_DRIVER", false);
			}
		}
	}

	public static void RecoverVehicle(ExtVehicle vehicle, int requestId = 0)
	{
		if (!(vehicle == null) && vehicle.Exists && IsBarracksModel(vehicle.Model))
		{
			string vehicleToInventory = VehicleManager.GetVehicleToInventory(vehicle.NumberPlate);
			int[] array = ((NeptuneEvo.Chars.Repository.ItemsData.TryGetRaw(vehicleToInventory, out ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>> value) && value != null && value.TryGetValue("vehicle", out var value2)) ? (from item in value2.Values
				where item.Count > 0 && MaterialSupplyRules.IsCargo(item.ItemId)
				select MaterialSupplyRules.RequestId(item.Data) into id
				where id > 0
				select id).Distinct().ToArray() : Array.Empty<int>());
			int[] array2 = ((array.Length != 0) ? array : new int[1] { requestId });
			foreach (int cargoRequestId in array2)
			{
				TryRegisterVehicle(vehicle, cargoRequestId);
			}
		}
	}

	public static bool IsPostavkaVehicle(ExtVehicle vehicle)
	{
		if (vehicle != null && vehicle.Exists)
		{
			return Main.GetSharedData(vehicle, "IS_POSTAVKA_VEHICLE", defaultValue: false);
		}
		return false;
	}

	public static bool IsBarracksModel(uint model)
	{
		if (model != BarracksHash && model != Barracks2Hash)
		{
			return model == Barracks3Hash;
		}
		return true;
	}

	public static bool HasSupplyCargo(ExtVehicle vehicle)
	{
		if (vehicle == null || !vehicle.Exists || !IsBarracksModel(vehicle.Model))
		{
			return false;
		}
		string vehicleToInventory = VehicleManager.GetVehicleToInventory(vehicle.NumberPlate);
		if (NeptuneEvo.Chars.Repository.IsLocationReady(vehicleToInventory) && NeptuneEvo.Chars.Repository.ItemsData.TryGetValue(vehicleToInventory, out ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>> value) && value != null && value.TryGetValue("vehicle", out var value2))
		{
			return value2.Values.Any((InventoryItemData item) => item.Count > 0 && (MaterialSupplyRules.IsCargo(item.ItemId) || CraftProductCrates.Read(item.ItemId, item.Data) != null));
		}
		return false;
	}

	public static RegisterVehicleResult TryRegisterVehicle(ExtVehicle vehicle, int cargoRequestId = 0)
	{
		if (!HasSupplyCargo(vehicle))
		{
			return RegisterVehicleResult.InvalidVehicle;
		}
		int num = ((cargoRequestId > 0) ? cargoRequestId : (VehicleSession(vehicle)?.RequestId ?? (-(vehicle.Value + 1))));
		SupplySession supplySession = VehicleSession(vehicle);
		if (supplySession != null && supplySession.RequestId < 0 && supplySession.RequestId != num)
		{
			supplySession.Vehicles.TryRemove(vehicle.Value, out VehicleCombatState _);
			if (supplySession.Vehicles.IsEmpty)
			{
				EndSessionUnlocked(supplySession, completeTransport: false);
			}
		}
		lock (SessionLock)
		{
			SupplySession orAdd = Sessions.GetOrAdd(num, (int id) => new SupplySession(id));
			VehicleCombatState value2 = VehicleSession(vehicle)?.Vehicles[vehicle.Value] ?? new VehicleCombatState
			{
				Vehicle = vehicle
			};
			orAdd.Vehicles[vehicle.Value] = value2;
			EnsureTick();
		}
		if (!IsPostavkaVehicle(vehicle))
		{
			VehicleLocalData vehicleLocalData = vehicle.GetVehicleLocalData();
			if (vehicleLocalData != null)
			{
				vehicleLocalData.CutCargoLock = false;
			}
		}
		vehicle.SetSharedData("IS_POSTAVKA_VEHICLE", true);
		ClientEvents.client_supplyCombat_syncForAll(true);
		return RegisterVehicleResult.Ok;
	}

	public static bool RegisterVehicle(ExtVehicle vehicle)
	{
		return TryRegisterVehicle(vehicle) == RegisterVehicleResult.Ok;
	}

	public static void UnregisterVehicle(ExtVehicle vehicle)
	{
		if (vehicle == null)
		{
			return;
		}
		lock (SessionLock)
		{
			foreach (SupplySession value2 in Sessions.Values)
			{
				KeyValuePair<int, VehicleCombatState>[] array = value2.Vehicles.Where((KeyValuePair<int, VehicleCombatState> pair) => (object)pair.Value.Vehicle == vehicle).ToArray();
				foreach (KeyValuePair<int, VehicleCombatState> keyValuePair in array)
				{
					value2.Vehicles.TryRemove(keyValuePair.Key, out VehicleCombatState _);
				}
				if (value2.Vehicles.Count == 0)
				{
					NeptuneEvo.Fractions.SupplyRequests.Repository.OnTransportPhaseComplete(value2.RequestId);
				}
			}
			UpdatePlayersNearSupply();
		}
		ClearPostavkaFlags(new ExtVehicle[1] { vehicle });
	}

	public static void OnPostavkaStatusCleared(ExtVehicle vehicle)
	{
		VehicleLocalData vehicleLocalData = vehicle?.GetVehicleLocalData();
		if (vehicleLocalData != null)
		{
			vehicleLocalData.CutCargoLock = false;
		}
		if (vehicle != null && vehicle.Exists)
		{
			vehicle.SetSharedData("IS_POSTAVKA_VEHICLE", false);
		}
		if (vehicle != null)
		{
			UnregisterVehicle(vehicle);
		}
	}

	public static void ClearOnVehicleDeath(ExtVehicle vehicle)
	{
		if (!(vehicle == null))
		{
			VehicleLocalData vehicleLocalData = vehicle.GetVehicleLocalData();
			if (vehicleLocalData != null)
			{
				vehicleLocalData.CutCargoLock = false;
			}
			if (vehicle.Exists)
			{
				vehicle.SetSharedData("IS_POSTAVKA_VEHICLE", false);
			}
			if (vehicle != null)
			{
				UnregisterVehicle(vehicle);
			}
		}
	}

	public static void ForceEnd()
	{
		lock (SessionLock)
		{
			ClearPostavkaFlags(CollectPostavkaVehicles());
			SupplySession[] array = Sessions.Values.ToArray();
			for (int i = 0; i < array.Length; i++)
			{
				EndSessionUnlocked(array[i], completeTransport: false);
			}
		}
		NeptuneEvo.Fractions.SupplyRequests.Repository.OnForceCancelled("Принудительно завершено");
	}

	public static string BuildStatus()
	{
		StringBuilder stringBuilder = new StringBuilder($"Supply: phase={NeptuneEvo.Fractions.SupplyRequests.Repository.GetRuntimePhase()}, activeRequestId={NeptuneEvo.Fractions.SupplyRequests.Repository.ActiveRequestId}, pier={ContainerSpawn.GlobalVariables.isPostavkaStarted}, lastAt={NeptuneEvo.Fractions.SupplyRequests.Repository.LastPostavkaAt:yyyy-MM-dd HH:mm}");
		foreach (SupplySession item in Sessions.Values.OrderBy((SupplySession session) => session.RequestId))
		{
			stringBuilder.Append($" | request={item.RequestId} vehicles={item.Vehicles.Count} participants={item.ParticipantToFraction.Count} waiting={item.WaitingToFraction.Count}");
			foreach (VehicleCombatState value in item.Vehicles.Values)
			{
				ExtVehicle vehicle = value.Vehicle;
				if ((object)vehicle != null && vehicle.Exists)
				{
					stringBuilder.Append($" | veh {vehicle.NumberPlate} actor={vehicle.GetVehicleLocalData()?.Fraction ?? 0}");
				}
			}
			foreach (KeyValuePair<int, FractionRoster> roster in item.Rosters)
			{
				lock (roster.Value.Claimed)
				{
					stringBuilder.Append($" | side{roster.Key}: claimed={roster.Value.Claimed.Count} waiting={roster.Value.Waiting.Count}");
				}
			}
		}
		return stringBuilder.ToString();
	}

	public static string BuildDumpNear(ExtPlayer player, float radius = 100f)
	{
		if (player == null)
		{
			return "no player";
		}
		if (PlayerSession(player) == null)
		{
			return "no session";
		}
		StringBuilder stringBuilder = new StringBuilder();
		foreach (ExtPlayer player2 in NeptuneEvo.Character.Repository.GetPlayers())
		{
			if (!(player2 == null) && player2.Exists && !(player2.Position.DistanceTo(player.Position) > radius))
			{
				CharacterData characterData = player2.GetCharacterData();
				SessionData sessionData = player2.GetSessionData();
				if (characterData != null && sessionData != null)
				{
					stringBuilder.AppendLine($"{player2.Name} uuid={characterData.UUID} frac={player2.GetFractionId()} part={sessionData.IsSupplyParticipant} pass={sessionData.IsSupplyPassive}");
				}
			}
		}
		if (stringBuilder.Length != 0)
		{
			return stringBuilder.ToString();
		}
		return "none nearby";
	}

	private static void EndSessionUnlocked(SupplySession session, bool completeTransport)
	{
		if (!Sessions.TryRemove(session.RequestId, out SupplySession _))
		{
			return;
		}
		foreach (ExtPlayer player in NeptuneEvo.Character.Repository.GetPlayers())
		{
			if (player != null && player.Exists && PlayerSessions.TryGetValue(player.GetUUID(), out var value2) && value2 == session.RequestId)
			{
				PlayerSessions.TryRemove(player.GetUUID(), out var _);
				SetSupplyFlags(player, participant: false, passive: false);
			}
		}
		KeyValuePair<int, int>[] array = AwaitingHospital.Where((KeyValuePair<int, int> pending) => pending.Value == session.RequestId).ToArray();
		foreach (KeyValuePair<int, int> keyValuePair in array)
		{
			AwaitingHospital.TryRemove(keyValuePair.Key, out var _);
		}
		ClientEvents.client_supplyCombat_syncForAll(HasActiveVehicles());
		if (completeTransport)
		{
			NeptuneEvo.Fractions.SupplyRequests.Repository.OnTransportPhaseComplete(session.RequestId);
		}
	}

	private static void EnsureTick()
	{
		if (!TickStarted)
		{
			TickStarted = true;
			Timers.Start("supplyCombatTick", 500, Tick, isnapitask: true);
		}
	}

	private static void Tick()
	{
		if (Sessions.IsEmpty)
		{
			return;
		}
		try
		{
			HashSet<ExtVehicle> hashSet = new HashSet<ExtVehicle>();
			foreach (SupplySession value2 in Sessions.Values)
			{
				KeyValuePair<int, VehicleCombatState>[] array = value2.Vehicles.ToArray();
				for (int i = 0; i < array.Length; i++)
				{
					KeyValuePair<int, VehicleCombatState> keyValuePair = array[i];
					ExtVehicle vehicle = keyValuePair.Value.Vehicle;
					VehicleCombatState value;
					if (vehicle == null || !vehicle.Exists || !IsPostavkaVehicle(vehicle))
					{
						value2.Vehicles.TryRemove(keyValuePair.Key, out value);
					}
					else if (!HasSupplyCargo(vehicle))
					{
						value2.Vehicles.TryRemove(keyValuePair.Key, out value);
						hashSet.Add(vehicle);
					}
				}
				if (value2.Vehicles.Count == 0)
				{
					NeptuneEvo.Fractions.SupplyRequests.Repository.OnTransportPhaseComplete(value2.RequestId);
					if (value2.RequestId < 0)
					{
						EndSessionUnlocked(value2, completeTransport: false);
					}
				}
			}
			ClearPostavkaFlags(hashSet.Where((ExtVehicle vehicle2) => VehicleSession(vehicle2) == null));
			UpdatePlayersNearSupply();
		}
		catch (Exception arg)
		{
			Log.Write($"Tick Exception: {arg}");
		}
	}

	private static bool IsNearAnySupplyVehicle(ExtPlayer player, SupplySession s, float radius)
	{
		foreach (VehicleCombatState value in s.Vehicles.Values)
		{
			ExtVehicle extVehicle = value?.Vehicle;
			if (!(extVehicle == null) && extVehicle.Exists && extVehicle.Dimension == player.Dimension && player.Position.DistanceTo(extVehicle.Position) <= radius)
			{
				return true;
			}
		}
		return false;
	}

	private static void UpdatePlayersNearSupply()
	{
		foreach (ExtPlayer player in NeptuneEvo.Character.Repository.GetPlayers())
		{
			if (player == null || !player.Exists || player.GetCharacterData() == null)
			{
				continue;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null)
			{
				SupplySession supplySession = PlayerSession(player);
				if ((sessionData.DeathData.InDeath || sessionData.DeathData.IsDying) && supplySession != null && supplySession.ParticipantToFraction.ContainsKey(player.GetUUID()))
				{
					AwaitingHospital.TryAdd(player.GetUUID(), supplySession.RequestId);
				}
				else if (!sessionData.DeathData.InDeath && !sessionData.DeathData.IsDying)
				{
					AwaitingHospital.TryRemove(player.GetUUID(), out var _);
				}
				SupplySession supplySession2 = NearestSession(player);
				SelectSession(player, supplySession2);
				if (supplySession2 != null)
				{
					TryClaimOrPassive(player, supplySession2);
				}
			}
		}
	}

	private static SupplySession? PlayerSession(ExtPlayer player)
	{
		if (!PlayerSessions.TryGetValue(player.GetUUID(), out var value) || !Sessions.TryGetValue(value, out SupplySession value2))
		{
			return null;
		}
		return value2;
	}

	private static SupplySession? VehicleSession(ExtVehicle vehicle)
	{
		return Sessions.Values.FirstOrDefault((SupplySession session) => session.Vehicles.TryGetValue(vehicle.Value, out VehicleCombatState value) && (object)value.Vehicle == vehicle);
	}

	private static bool CanFight(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData != null && sessionData.IsConnect && !sessionData.DeathData.InDeath && !sessionData.DeathData.IsDying && !sessionData.CuffedData.Cuffed && !sessionData.CuffedData.CuffedByCop && !sessionData.CuffedData.CuffedByMafia)
		{
			return MaterialSupplyRules.CanParticipate(player);
		}
		return false;
	}

	private static SupplySession? NearestSession(ExtPlayer player)
	{
		SupplySession supplySession = PlayerSession(player);
		if (supplySession != null && IsNearSession(player, supplySession))
		{
			return supplySession;
		}
		SupplySession result = null;
		float num = 100f;
		foreach (SupplySession value in Sessions.Values)
		{
			foreach (VehicleCombatState value2 in value.Vehicles.Values)
			{
				ExtVehicle vehicle = value2.Vehicle;
				if ((object)vehicle != null && vehicle.Exists && vehicle.Dimension == player.Dimension && player.Position.DistanceTo(vehicle.Position) <= num)
				{
					num = player.Position.DistanceTo(vehicle.Position);
					result = value;
				}
			}
		}
		return result;
	}

	private static bool IsNearSession(ExtPlayer player, SupplySession session)
	{
		return IsNearAnySupplyVehicle(player, session, 100f);
	}

	private static void SelectSession(ExtPlayer player, SupplySession? next)
	{
		if (PlayerSession(player) != next)
		{
			ReleaseParticipant(player, notify: false);
			if (next == null)
			{
				PlayerSessions.TryRemove(player.GetUUID(), out var _);
			}
			else
			{
				PlayerSessions[player.GetUUID()] = next.RequestId;
			}
			SetSupplyFlags(player, participant: false, passive: false);
		}
	}

	private static int Side(int actor)
	{
		if (actor <= 0 || !NeptuneEvo.Fractions.SupplyRequests.Repository.IsGovFraction(actor))
		{
			return 2;
		}
		return 1;
	}

	private static int ParticipantLimit(int side)
	{
		if (Main.ServerSettings.SupplyParticipantLimit <= 0)
		{
			if (side != 1)
			{
				return Main.ServerSettings.SupplyCrimeParticipantLimit;
			}
			return Main.ServerSettings.SupplyGovParticipantLimit;
		}
		return Main.ServerSettings.SupplyParticipantLimit;
	}

	private static void TryClaimOrPassive(ExtPlayer player, SupplySession s)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return;
		}
		int uUID = characterData.UUID;
		int num = MaterialSupplyRules.SupplyActor(player);
		if (!CanFight(player))
		{
			ReleaseParticipant(player, notify: false);
			SetSupplyFlags(player, participant: false, passive: true);
			return;
		}
		if (s.ParticipantToFraction.ContainsKey(uUID))
		{
			if (num == 0 || s.ParticipantToFraction[uUID] != num || !MaterialSupplyRules.CanParticipate(player))
			{
				ReleaseParticipant(player, notify: false);
				SetSupplyFlags(player, participant: false, passive: true);
			}
			else
			{
				SetSupplyFlags(player, participant: true, passive: false);
			}
			return;
		}
		if (num == 0 || !MaterialSupplyRules.CanParticipate(player))
		{
			RemoveFromWaiting(player, promote: false);
			SessionData? sessionData = player.GetSessionData();
			if (sessionData == null || !sessionData.IsSupplyPassive)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Нет права участия в поставке", 3000);
			}
			SetSupplyFlags(player, participant: false, passive: true);
			return;
		}
		if (Main.ServerSettings.SupplyRkEnabled && s.RkExhausted.ContainsKey(uUID))
		{
			RemoveFromWaiting(player, promote: false);
			SessionData? sessionData2 = player.GetSessionData();
			if (sessionData2 == null || !sessionData2.IsSupplyPassive)
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Попытки возврата на поставку исчерпаны — вы в пассиве", 4000);
			}
			SetSupplyFlags(player, participant: false, passive: true);
			return;
		}
		int num2 = Side(num);
		int num3 = ParticipantLimit(num2);
		FractionRoster orAdd = s.Rosters.GetOrAdd(num2, (int _) => new FractionRoster());
		lock (orAdd.Claimed)
		{
			if (RosterLogic.CanClaim(orAdd.Claimed.Count, num3))
			{
				RemoveFromWaitingLocked(s, orAdd, uUID);
				if (!orAdd.Claimed.Contains(uUID))
				{
					orAdd.Claimed.Add(uUID);
					s.ParticipantToFraction[uUID] = num;
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы стали участником поставки", 3000);
				}
				SetSupplyFlags(player, participant: true, passive: false);
			}
			else if (num3 <= 0)
			{
				SetSupplyFlags(player, participant: false, passive: true);
			}
			else
			{
				int num4 = RosterLogic.EnqueueWaiting(orAdd.Waiting, uUID);
				s.WaitingToFraction[uUID] = num;
				SessionData? sessionData3 = player.GetSessionData();
				if (sessionData3 == null || !sessionData3.IsSupplyPassive)
				{
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, $"Лимит участников. Вы в очереди #{num4}", 3000);
				}
				SetSupplyFlags(player, participant: false, passive: true);
			}
		}
	}

	private static void PromoteWaiting(SupplySession s, int fracId)
	{
		if (!s.Rosters.TryGetValue(fracId, out FractionRoster value))
		{
			return;
		}
		int limit = ParticipantLimit(fracId);
		lock (value.Claimed)
		{
			int promotedUuid;
			while (RosterLogic.TryPromoteFromWaiting(value.Waiting, value.Claimed, limit, (int uuid) =>
			{
				if (Main.ServerSettings.SupplyRkEnabled && s.RkExhausted.ContainsKey(uuid))
				{
					return false;
				}
				ExtPlayer extPlayer2 = FindPlayerByUuid(uuid);
				return extPlayer2 != null && PlayerSession(extPlayer2) == s && CanFight(extPlayer2) && IsNearSession(extPlayer2, s) && Side(MaterialSupplyRules.SupplyActor(extPlayer2)) == fracId && MaterialSupplyRules.CanParticipate(extPlayer2);
			}, out promotedUuid))
			{
				s.WaitingToFraction.TryRemove(promotedUuid, out var _);
				ExtPlayer extPlayer = FindPlayerByUuid(promotedUuid);
				if (extPlayer != null)
				{
					s.ParticipantToFraction[promotedUuid] = MaterialSupplyRules.SupplyActor(extPlayer);
				}
				if (extPlayer != null)
				{
					SetSupplyFlags(extPlayer, participant: true, passive: false);
					Notify.Send(extPlayer, NotifyType.Success, NotifyPosition.BottomCenter, "Слот освободился — вы участник поставки", 3000);
				}
			}
		}
	}

	private static ExtPlayer? FindPlayerByUuid(int uuid)
	{
		foreach (ExtPlayer player in NeptuneEvo.Character.Repository.GetPlayers())
		{
			CharacterData characterData = player?.GetCharacterData();
			if (characterData != null && characterData.UUID == uuid)
			{
				return player;
			}
		}
		return null;
	}

	private static void RemoveFromWaiting(ExtPlayer? player, bool promote)
	{
		CharacterData characterData = player?.GetCharacterData();
		if (characterData == null || player == null)
		{
			return;
		}
		SupplySession supplySession = PlayerSession(player);
		if (supplySession == null || !supplySession.WaitingToFraction.TryRemove(characterData.UUID, out var value))
		{
			return;
		}
		if (supplySession.Rosters.TryGetValue(Side(value), out FractionRoster value2))
		{
			lock (value2.Claimed)
			{
				value2.Waiting.Remove(characterData.UUID);
			}
		}
		if (promote)
		{
			PromoteWaiting(supplySession, Side(value));
		}
	}

	private static void RemoveFromWaitingLocked(SupplySession s, FractionRoster roster, int uuid)
	{
		roster.Waiting.Remove(uuid);
		s.WaitingToFraction.TryRemove(uuid, out var _);
	}

	public static void ReleaseParticipant(ExtPlayer? player, bool notify)
	{
		CharacterData characterData = player?.GetCharacterData();
		if (characterData == null || player == null)
		{
			return;
		}
		SupplySession supplySession = PlayerSession(player);
		if (supplySession == null)
		{
			return;
		}
		int uUID = characterData.UUID;
		if (player != null)
		{
			RemoveFromWaiting(player, promote: false);
		}
		if (!supplySession.ParticipantToFraction.TryRemove(uUID, out var value))
		{
			SetSupplyFlags(player, participant: false, passive: false);
			return;
		}
		if (supplySession.Rosters.TryGetValue(Side(value), out FractionRoster value2))
		{
			lock (value2.Claimed)
			{
				value2.Claimed.Remove(uUID);
			}
		}
		SetSupplyFlags(player, participant: false, passive: false);
		if (notify && player != null)
		{
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Вы больше не участник поставки", 3000);
		}
		PromoteWaiting(supplySession, Side(value));
	}

	private static void SetSupplyFlags(ExtPlayer? player, bool participant, bool passive)
	{
		if (!(player == null))
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null && (sessionData.IsSupplyParticipant != participant || sessionData.IsSupplyEventPassive != passive))
			{
				sessionData.IsSupplyParticipant = participant;
				sessionData.IsSupplyPassive = passive;
				SyncFlags(player);
			}
		}
	}

	public static void SyncFlags(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData != null)
		{
			bool flag = sessionData.IsSupplyParticipant || sessionData.IsFortParticipant;
			player.SetSharedData("SUPPLY_PARTICIPANT", flag);
			player.SetSharedData("SUPPLY_PASSIVE", sessionData.IsSupplyPassive);
			ClientEvents.client_supplyCombat_flags(player, flag, sessionData.IsSupplyPassive);
			if (flag)
			{
				WeaponRepository.TryHolsterIfEventBanned(player);
			}
		}
	}

	public static void OnPlayerDisconnect(ExtPlayer player)
	{
		ReleaseParticipant(player, notify: false);
		PlayerSessions.TryRemove(player.GetUUID(), out var value);
		AwaitingHospital.TryRemove(player.GetUUID(), out value);
	}

	[CustomEvent("server.supplyCombat.hit")]
	public void OnSupplyVehicleHit(ExtPlayer player, ExtVehicle vehicle, bool isMelee = false)
	{
		if (!InboundArgs.server_supplyCombat_hitArgs.TryParse(new object[2] { vehicle, isMelee }, out var dto, out var _))
		{
			return;
		}
		vehicle = (ExtVehicle)dto.A0;
		isMelee = dto.A1;
		try
		{
			if (!(player == null) && !(vehicle == null) && vehicle.Exists && !isMelee && IsPostavkaVehicle(vehicle) && !(player.Position.DistanceTo(vehicle.Position) > 120f))
			{
				int num = 0;
				try
				{
					num = (int)player.CurrentWeapon;
				}
				catch
				{
					num = 0;
				}
				if (num != StunGunHash && num != 0 && num != -1569615261)
				{
					TryWantedForBarracksAttack(player, vehicle);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"OnSupplyVehicleHit Exception: {arg}");
		}
	}

	public static void TryWantedForBarracksAttack(ExtPlayer player, ExtVehicle vehicle)
	{
		if (player == null || vehicle == null || !vehicle.Exists || !IsBarracksModel(vehicle.Model) || !IsPostavkaVehicle(vehicle))
		{
			return;
		}
		SessionData sessionData = player.GetSessionData();
		CharacterData characterData = player.GetCharacterData();
		if (sessionData == null || characterData == null)
		{
			return;
		}
		if (sessionData.IsSupplyParticipant || sessionData.IsFortParticipant)
		{
			int key = MaterialSupplyRules.SupplyActor(player);
			if (Manager.FractionTypes.TryGetValue(key, out var value) && value == FractionsType.Gov)
			{
				return;
			}
		}
		SupplySession supplySession = VehicleSession(vehicle);
		if (supplySession != null && (!supplySession.WantedCooldown.TryGetValue(characterData.UUID, out var value2) || !(value2 > DateTime.Now)))
		{
			supplySession.WantedCooldown[characterData.UUID] = DateTime.Now.AddSeconds(30.0);
			int level = Math.Max(characterData.WantedLVL?.Level ?? 0, 1);
			Police.setPlayerWantedLevel(player, new WantedLevel(level, "Supply", DateTime.Now, "Нападение на Barracks на поставке"));
		}
	}

	public static bool CanUseCargo(ExtPlayer player, int requestId)
	{
		if (!CanFight(player) || IsRkExhausted(player, requestId))
		{
			return false;
		}
		if (requestId > 0 && Sessions.TryGetValue(requestId, out SupplySession value) && IsNearSession(player, value))
		{
			SelectSession(player, value);
			TryClaimOrPassive(player, value);
			if (value.ParticipantToFraction.ContainsKey(player.GetUUID()))
			{
				SessionData? sessionData = player.GetSessionData();
				if (sessionData == null)
				{
					return false;
				}
				return !sessionData.IsSupplyPassive;
			}
			return false;
		}
		SessionData? sessionData2 = player.GetSessionData();
		if (sessionData2 == null)
		{
			return false;
		}
		return !sessionData2.IsSupplyPassive;
	}

	public static bool IsRkExhausted(ExtPlayer player, int requestId = 0)
	{
		if (!Main.ServerSettings.SupplyRkEnabled || player == null || !player.Exists)
		{
			return false;
		}
		SupplySession value;
		return ((requestId <= 0) ? PlayerSession(player) : (Sessions.TryGetValue(requestId, out value) ? value : null))?.RkExhausted.ContainsKey(player.GetUUID()) ?? false;
	}

	public static bool TryBlockRkBarracksEnter(ExtPlayer player, ExtVehicle vehicle)
	{
		if (player == null || vehicle == null || !vehicle.Exists)
		{
			return false;
		}
		if (!IsPostavkaVehicle(vehicle))
		{
			return false;
		}
		if (!IsBarracksModel(vehicle.Model))
		{
			return false;
		}
		if (!IsRkExhausted(player, VehicleSession(vehicle)?.RequestId ?? 0))
		{
			return false;
		}
		Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Попытки возврата на поставку исчерпаны — посадка в Barracks запрещена", 4000);
		VehicleManager.WarpPlayerOutOfVehicle(player);
		return true;
	}

	public static void OnPlayerEnterVehicleAttempt(ExtPlayer player, ExtVehicle vehicle)
	{
		try
		{
			TryBlockRkBarracksEnter(player, vehicle);
		}
		catch (Exception arg)
		{
			Log.Write($"OnPlayerEnterVehicleAttempt Exception: {arg}");
		}
	}

	public static void OnPlayerEnterVehicle(ExtPlayer player, ExtVehicle vehicle)
	{
		try
		{
			if (TryBlockRkBarracksEnter(player, vehicle) || player == null || vehicle == null || !vehicle.Exists || !IsBarracksModel(vehicle.Model))
			{
				return;
			}
			string bag = VehicleManager.GetVehicleToInventory(vehicle.NumberPlate);
			if (!NeptuneEvo.Chars.Repository.IsLocationReady(bag))
			{
				int playerId = player.Value;
				int generation = player.GetSessionData()?.SessionGeneration ?? 0;
				string plate = vehicle.NumberPlate;
				Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					bool loaded = await LocationHydrationFlight.EnsureAsync(bag, () => NeptuneEvo.Chars.Repository.TryEnsureLoaded(bag)).ConfigureAwait(continueOnCapturedContext: false);
					await Trigger.RunOnMainThreadAsync(() =>
					{
						if (loaded && vehicle.Exists && !(vehicle.NumberPlate != plate))
						{
							NeptuneEvo.Jobs.Postavka.Repository.UpdateMaterialCountInVehicle(vehicle);
							if (Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player2) && player2.IsInVehicle && player2.Vehicle == vehicle)
							{
								OnPlayerEnterVehicle(player2, vehicle);
							}
						}
					}, ct, "OnPlayerEnterVehicle", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\SupplyCombat\\Repository.cs", 696).ConfigureAwait(continueOnCapturedContext: false);
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "OnPlayerEnterVehicle", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\SupplyCombat\\Repository.cs", 693);
				return;
			}
			NeptuneEvo.Jobs.Postavka.Repository.UpdateMaterialCountInVehicle(vehicle);
			if (IsPostavkaVehicle(vehicle) && player.VehicleSeat == 0)
			{
				int key = MaterialSupplyRules.SupplyActor(player);
				if (!Manager.FractionTypes.TryGetValue(key, out var value) || value != FractionsType.Gov)
				{
					TryWantedForBarracksAttack(player, vehicle);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"OnPlayerEnterVehicle Exception: {arg}");
		}
	}

	public static bool BlocksDamage(ExtPlayer attacker, ExtPlayer target)
	{
		bool isRk;
		return TryGetDamageBlock(attacker, target, out isRk);
	}

	public static bool TryGetDamageBlock(ExtPlayer attacker, ExtPlayer target, out bool isRk)
	{
		isRk = false;
		if (attacker == null || target == null)
		{
			return false;
		}
		SessionData sessionData = attacker.GetSessionData();
		SessionData sessionData2 = target.GetSessionData();
		if (sessionData == null || sessionData2 == null)
		{
			return false;
		}
		if (!sessionData.IsSupplyPassive)
		{
			return sessionData2.IsSupplyPassive;
		}
		return true;
	}

	public static bool BlocksCuff(ExtPlayer actor, ExtPlayer target)
	{
		return BlocksDamage(actor, target);
	}

	public static void OnHospitalDeath(ExtPlayer player)
	{
		FortBattleRoster.OnDeath(player);
		try
		{
			if (!Main.ServerSettings.SupplyRkEnabled || player == null || !player.Exists)
			{
				return;
			}
			SupplySession supplySession = ((AwaitingHospital.TryRemove(player.GetUUID(), out var value) && Sessions.TryGetValue(value, out SupplySession value2)) ? value2 : PlayerSession(player));
			if (supplySession == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			SessionData sessionData = player.GetSessionData();
			if (characterData == null || sessionData == null)
			{
				return;
			}
			int uUID = characterData.UUID;
			if (value > 0 || sessionData.IsSupplyParticipant || supplySession.ParticipantToFraction.ContainsKey(uUID))
			{
				int num = supplySession.HospitalDeaths.AddOrUpdate(uUID, 1, (int _, int old) => old + 1);
				ReleaseParticipant(player, notify: false);
				int supplyRkLimit = Main.ServerSettings.SupplyRkLimit;
				if (RosterLogic.IsReturnExhausted(num, supplyRkLimit, rkEnabled: true))
				{
					supplySession.RkExhausted[uUID] = 1;
					Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Попытки возврата на поставку исчерпаны. В зоне вы будете в пассиве", 5000);
				}
				else
				{
					int num2 = Math.Max(0, supplyRkLimit - num);
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, (num2 == 0) ? "После следующей больницы возврат на поставку будет недоступен" : $"Осталось возвратов на поставку: {num2}", 4000);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"OnHospitalDeath Exception: {arg}");
		}
	}
}
