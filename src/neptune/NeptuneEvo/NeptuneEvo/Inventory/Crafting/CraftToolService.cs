using System;
using System.Threading.Tasks;
using GTANetworkAPI;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Fractions;
using NeptuneEvo.Fractions.FortMaterials;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Fractions.SupplyCombat;
using NeptuneEvo.Fractions.SupplyRequests;
using NeptuneEvo.Handles;
using NeptuneEvo.Organizations;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Organizations.Player;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Table.Models;
using NeptuneEvo.VehicleData.LocalData;
using NeptuneEvo.VehicleData.LocalData.Models;
using Redage.SDK;

namespace NeptuneEvo.Inventory.Crafting;

public static class CraftToolService
{
	public sealed class CargoLockAttempt
	{
		public int Uuid { get; set; }

		public int Generation { get; set; }

		public ExtVehicle Vehicle { get; set; }

		public VehicleLocalData VehicleLocal { get; set; }

		public int VehicleSqlId { get; set; }

		public uint Dimension { get; set; }

		public string NumberPlate { get; set; } = "";

		public string Location { get; set; } = "";

		public int Index { get; set; }

		public int ItemSqlId { get; set; }

		public int SupplyRequestId { get; set; }

		public string? TimeoutTimer { get; set; }
	}

	public static bool IsDrill(ItemId itemId)
	{
		if (itemId != ItemId.BagWithDrill)
		{
			return itemId == ItemId.Drill1500w;
		}
		return true;
	}

	public static async Task<bool> TryUseAsync(ExtPlayer player, string location, int index, InventoryItemData item)
	{
		if (item.ItemId == ItemId.MilitaryBeaconBlue || item.ItemId == ItemId.MilitaryBeaconGreen || item.ItemId == ItemId.MilitaryBeaconRed)
		{
			await Trigger.RunOnMainThreadAsync(() =>
			{
				if (CanUse(player) && HasTool(player, location, index, item.ItemId, item.SqlId))
				{
					NeptuneEvo.Fractions.FortMaterials.Repository.UseBeacon(player, item.ItemId);
				}
			}, "TryUseAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Crafting\\CraftToolService.cs", 49).ConfigureAwait(continueOnCapturedContext: false);
			return true;
		}
		if (item.ItemId != ItemId.SpeedRadar && item.ItemId != ItemId.AngleGrinder)
		{
			return false;
		}
		await Trigger.RunOnMainThreadAsync(() =>
		{
			if (CanUse(player) && HasTool(player, location, index, item.ItemId, item.SqlId))
			{
				if (item.ItemId == ItemId.SpeedRadar)
				{
					MeasureSpeed(player, location, index, item.SqlId);
				}
				else
				{
					ExtVehicle extVehicle = NearestVehicle(player, 3f, materialsOnly: true);
					if (extVehicle == null)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Рядом нет матовозки с закрытым грузовым замком", 3000);
					}
					else
					{
						StartCargoLock(player, extVehicle, location, index, item.SqlId);
					}
				}
			}
		}, "TryUseAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Crafting\\CraftToolService.cs", 56).ConfigureAwait(continueOnCapturedContext: false);
		return true;
	}

	public static bool IsMaterialVehicle(ExtVehicle vehicle)
	{
		VehicleLocalData vehicleLocalData = vehicle.GetVehicleLocalData();
		if (vehicle.Exists && vehicleLocalData != null && !vehicleLocalData.IsDeath && (vehicleLocalData.Access == VehicleAccess.Fraction || vehicleLocalData.Access == VehicleAccess.Organization || vehicleLocalData.Access == VehicleAccess.OrganizationGarage))
		{
			if (!vehicleLocalData.CanMats && !vehicleLocalData.CanMedKits)
			{
				return NeptuneEvo.Fractions.SupplyCombat.Repository.IsPostavkaVehicle(vehicle);
			}
			return true;
		}
		return false;
	}

	public static bool CanAccessCargo(ExtPlayer player, ExtVehicle vehicle)
	{
		if (IsMaterialVehicle(vehicle))
		{
			VehicleLocalData? vehicleLocalData = vehicle.GetVehicleLocalData();
			if (vehicleLocalData != null && vehicleLocalData.CutCargoLock && CanUse(player))
			{
				return HasSupplyAccess(player, vehicle);
			}
		}
		return false;
	}

	public static bool TryStartCargoLock(ExtPlayer player, ExtVehicle vehicle)
	{
		if (!IsMaterialVehicle(vehicle))
		{
			return false;
		}
		ItemStruct itemStruct = NeptuneEvo.Chars.Repository.isItem(player, "inventory", ItemId.AngleGrinder);
		if (itemStruct?.Item == null || itemStruct.Item.Count < 1)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Для вскрытия грузового замка нужна болгарка", 3000);
		}
		else
		{
			StartCargoLock(player, vehicle, "inventory", itemStruct.Index, itemStruct.Item.SqlId);
		}
		return true;
	}

	private static void StartCargoLock(ExtPlayer player, ExtVehicle vehicle, string location, int index, int itemSqlId)
	{
		SessionData session = player.GetSessionData();
		CharacterData characterData = player.GetCharacterData();
		VehicleLocalData vehicleLocalData = vehicle.GetVehicleLocalData();
		if (session == null || characterData == null || vehicleLocalData == null || !CanUse(player) || player.IsInVehicle || session.IsHicjacking || !IsMaterialVehicle(vehicle) || !InRange(player, vehicle, 3f) || !HasTool(player, location, index, ItemId.AngleGrinder, itemSqlId))
		{
			return;
		}
		if (vehicleLocalData.CutCargoLock)
		{
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Грузовой замок уже спилен", 3000);
			return;
		}
		if (!HasSupplyAccess(player, vehicle))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Нет доступа к действиям на поставке", 3000);
			return;
		}
		if (session.InsideSafeZone != -1)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Нельзя спиливать замок в зелёной зоне", 3000);
			return;
		}
		CargoLockAttempt captured = new CargoLockAttempt
		{
			Uuid = characterData.UUID,
			Generation = session.SessionGeneration,
			Vehicle = vehicle,
			VehicleLocal = vehicleLocalData,
			VehicleSqlId = (VehicleManager.GetVehicleToNumber(vehicle.NumberPlate)?.SqlId ?? 0),
			Dimension = player.Dimension,
			NumberPlate = vehicle.NumberPlate,
			Location = location,
			Index = index,
			ItemSqlId = itemSqlId,
			SupplyRequestId = NeptuneEvo.Fractions.SupplyRequests.Repository.ActiveRequestId
		};
		session.CargoLockAttempt = captured;
		session.IsHicjacking = true;
		session.HijackingVehicle = vehicle;
		Trigger.PlayAnimation(player, "mini@safe_cracking", "idle_base", 39);
		Commands.RPChat("sme", player, "начал спиливать замок грузового отсека болгаркой");
		ClientEvents.fullblockMove(player, true);
		ClientEvents.freeze(player, true);
		ClientEvents.Client_LockBreak_Open(player);
		int playerId = player.Value;
		captured.TimeoutTimer = Timers.StartOnce(120000, () =>
		{
			if (Trigger.TryGetPlayerGeneration(playerId, captured.Generation, out ExtPlayer player2) && player2.GetSessionData() == session && session.CargoLockAttempt == captured)
			{
				TryFinishCargoLock(player2, success: false);
			}
		}, isnapitask: true, "StartCargoLock", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Crafting\\CraftToolService.cs", 141);
		if (captured.TimeoutTimer == null)
		{
			TryFinishCargoLock(player, success: false);
		}
	}

	public static bool TryFinishCargoLock(ExtPlayer player, bool success)
	{
		SessionData sessionData = player.GetSessionData();
		CargoLockAttempt cargoLockAttempt = sessionData?.CargoLockAttempt;
		if (sessionData == null || cargoLockAttempt == null)
		{
			return false;
		}
		ExtVehicle vehicle = cargoLockAttempt.Vehicle;
		bool flag = sessionData.IsHicjacking && (object)sessionData.HijackingVehicle == vehicle && sessionData.SessionGeneration == cargoLockAttempt.Generation && player.GetCharacterData()?.UUID == cargoLockAttempt.Uuid && CanUse(player) && !player.IsInVehicle && vehicle.Exists && vehicle.GetVehicleLocalData() == cargoLockAttempt.VehicleLocal && vehicle.NumberPlate == cargoLockAttempt.NumberPlate && vehicle.Dimension == cargoLockAttempt.Dimension && player.Dimension == cargoLockAttempt.Dimension && InRange(player, vehicle, 3f) && IsMaterialVehicle(vehicle) && HasSupplyAccess(player, vehicle) && sessionData.InsideSafeZone == -1 && (VehicleManager.GetVehicleToNumber(vehicle.NumberPlate)?.SqlId ?? 0) == cargoLockAttempt.VehicleSqlId && NeptuneEvo.Fractions.SupplyRequests.Repository.ActiveRequestId == cargoLockAttempt.SupplyRequestId && HasTool(player, cargoLockAttempt.Location, cargoLockAttempt.Index, ItemId.AngleGrinder, cargoLockAttempt.ItemSqlId);
		sessionData.CargoLockAttempt = null;
		if (cargoLockAttempt.TimeoutTimer != null)
		{
			Timers.Stop(cargoLockAttempt.TimeoutTimer);
		}
		sessionData.IsHicjacking = false;
		sessionData.HijackingVehicle = null;
		if (player.Exists)
		{
			Trigger.StopAnimation(player);
			ClientEvents.fullblockMove(player, false);
			ClientEvents.freeze(player, false);
			ClientEvents.Client_LockBreak_Close(player);
		}
		if (success & flag)
		{
			cargoLockAttempt.VehicleLocal.CutCargoLock = true;
			VehicleStreaming.SetDoorState(vehicle, DoorId.DoorTrunk, DoorState.DoorOpen);
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Замок спилен, грузовой отсек открыт", 3000);
		}
		else if (success)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вскрытие прервано: условия изменились", 3000);
		}
		return true;
	}

	private static bool HasSupplyAccess(ExtPlayer player, ExtVehicle vehicle)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null || sessionData.IsSupplyPassive || NeptuneEvo.Fractions.SupplyCombat.Repository.IsRkExhausted(player))
		{
			return false;
		}
		if (MaterialSupplyRules.SupplyActor(player) < 0 && !MaterialPerks.Has(-MaterialSupplyRules.SupplyActor(player), "interceptionOfTransport"))
		{
			return false;
		}
		if (NeptuneEvo.Fractions.SupplyCombat.Repository.IsPostavkaVehicle(vehicle))
		{
			if (sessionData.IsSupplyParticipant || sessionData.IsFortParticipant)
			{
				return MaterialSupplyRules.CanParticipate(player);
			}
			return false;
		}
		FractionMemberData fractionMemberData = player.GetFractionMemberData();
		if (fractionMemberData != null && NeptuneEvo.Fractions.Manager.FractionTypes.TryGetValue(fractionMemberData.Id, out var value))
		{
			switch (value)
			{
			case FractionsType.Mafia:
			case FractionsType.Gangs:
			case FractionsType.Bikers:
				return fractionMemberData.Rank >= 3;
			default:
				return false;
			case FractionsType.Gov:
				return true;
			}
		}
		if (player.IsOrganizationAccess(RankToAccess.OrgCrime, notify: false))
		{
			OrganizationData organizationData = player.GetOrganizationData();
			if (organizationData != null)
			{
				return MaterialPerks.Has(organizationData.Id, "interceptionOfTransport");
			}
		}
		return false;
	}

	private static bool CanUse(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		CharacterData characterData = player.GetCharacterData();
		if (player.Exists && sessionData != null && sessionData.LoggedIn && characterData != null && characterData.IsAlive && !sessionData.DeathData.InDeath && !sessionData.DeathData.IsDying && !sessionData.CuffedData.Cuffed && characterData.DemorganTime <= 0)
		{
			return characterData.ArrestTime <= 0;
		}
		return false;
	}

	private static bool HasTool(ExtPlayer player, string location, int index, ItemId type, int sqlId)
	{
		if ((location != "inventory" && location != "fastSlots") || index < 0 || sqlId <= 0)
		{
			return false;
		}
		InventoryItemData itemData = NeptuneEvo.Chars.Repository.GetItemData(player, location, index);
		if (itemData.ItemId == type && itemData.SqlId == sqlId && itemData.Count > 0 && !itemData.Locked)
		{
			SessionData? sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return true;
			}
			return sessionData.ItemsTrade?.IsSqlReserved(sqlId) != true;
		}
		return false;
	}

	private static bool InRange(ExtPlayer player, ExtVehicle vehicle, float radius)
	{
		if (player.Dimension != vehicle.Dimension)
		{
			return false;
		}
		float num = player.Position.DistanceTo(vehicle.Position);
		if (!float.IsNaN(num) && !float.IsInfinity(num))
		{
			return num <= radius;
		}
		return false;
	}

	private static ExtVehicle? NearestVehicle(ExtPlayer player, float radius, bool materialsOnly)
	{
		ExtVehicle result = null;
		float num = radius;
		foreach (ExtVehicle item in VehicleWorldSnapshotCache.GetInDimension(player.Dimension))
		{
			if (!item.Exists)
			{
				continue;
			}
			VehicleLocalData? vehicleLocalData = item.GetVehicleLocalData();
			if ((vehicleLocalData != null && vehicleLocalData.IsDeath) || (player.IsInVehicle && player.Vehicle?.Value == item.Value))
			{
				continue;
			}
			if (materialsOnly)
			{
				if (!IsMaterialVehicle(item))
				{
					continue;
				}
				VehicleLocalData? vehicleLocalData2 = item.GetVehicleLocalData();
				if (vehicleLocalData2 != null && vehicleLocalData2.CutCargoLock)
				{
					continue;
				}
			}
			float num2 = player.Position.DistanceTo(item.Position);
			if (!float.IsNaN(num2) && !float.IsInfinity(num2) && !(num2 > num))
			{
				num = num2;
				result = item;
			}
		}
		return result;
	}

	private static void MeasureSpeed(ExtPlayer player, string location, int index, int itemSqlId)
	{
		SessionData session = player.GetSessionData();
		if (session == null || session.CraftRadarUntilTick > Environment.TickCount64)
		{
			return;
		}
		ExtVehicle vehicle = NearestVehicle(player, 50f, materialsOnly: false);
		if (vehicle == null)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "В радиусе 50 метров нет транспорта для измерения", 3000);
			return;
		}
		session.CraftRadarUntilTick = Environment.TickCount64 + 1500;
		int uuid = player.GetCharacterData()?.UUID ?? 0;
		int generation = session.SessionGeneration;
		int playerId = player.Value;
		uint dimension = player.Dimension;
		Vector3 position = vehicle.Position;
		long started = Environment.TickCount64;
		VehicleLocalData local = vehicle.GetVehicleLocalData();
		string plate = vehicle.NumberPlate;
		int sqlId = VehicleManager.GetVehicleToNumber(plate)?.SqlId ?? 0;
		Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Измерение скорости " + plate + "…", 1500);
		Timers.StartOnce(1000, () =>
		{
			if (Trigger.TryGetPlayerGeneration(playerId, generation, out ExtPlayer player2) && player2.GetSessionData() == session)
			{
				CharacterData? characterData = player2.GetCharacterData();
				if (characterData != null && characterData.UUID == uuid)
				{
					if (!CanUse(player2) || !vehicle.Exists || vehicle.GetVehicleLocalData() != local || vehicle.Dimension != dimension || player2.Dimension != dimension || vehicle.NumberPlate != plate || !InRange(player2, vehicle, 50f) || (VehicleManager.GetVehicleToNumber(plate)?.SqlId ?? 0) != sqlId || !HasTool(player2, location, index, ItemId.SpeedRadar, itemSqlId))
					{
						Notify.Send(player2, NotifyType.Error, NotifyPosition.BottomCenter, "Измерение прервано: цель вышла из зоны действия", 3000);
					}
					else
					{
						double num = (double)(Environment.TickCount64 - started) / 1000.0;
						double num2 = ((num > 0.0) ? ((double)vehicle.Position.DistanceTo2D(position) / num * 3.6) : double.NaN);
						if (double.IsNaN(num2) || double.IsInfinity(num2) || num2 < 0.0 || num2 > 450.0)
						{
							Notify.Send(player2, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось получить достоверную скорость", 3000);
						}
						else
						{
							Notify.Send(player2, NotifyType.Info, NotifyPosition.BottomCenter, $"Транспорт {plate}: {Math.Round(num2)} км/ч", 4000);
						}
					}
				}
			}
		}, isnapitask: true, "MeasureSpeed", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Crafting\\CraftToolService.cs", 261);
	}
}
