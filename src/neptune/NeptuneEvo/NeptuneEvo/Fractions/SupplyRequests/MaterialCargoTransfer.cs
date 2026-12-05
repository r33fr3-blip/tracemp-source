using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using GTANetworkAPI;
using MySqlConnector;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Fractions.SupplyCombat;
using NeptuneEvo.Handles;
using NeptuneEvo.Inventory.Crafting;
using NeptuneEvo.Jobs.Postavka;
using NeptuneEvo.Organizations;
using NeptuneEvo.Organizations.Player;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Table.Models;
using NeptuneEvo.VehicleData.LocalData;
using NeptuneEvo.VehicleData.LocalData.Models;
using NeptuneEvo.VehicleModel;
using Redage.SDK;

namespace NeptuneEvo.Fractions.SupplyRequests;

public static class MaterialCargoTransfer
{
	private static readonly ConcurrentDictionary<int, byte> Pending = new ConcurrentDictionary<int, byte>();

	public static bool IsTransport(ExtVehicle vehicle)
	{
		if (vehicle.Exists)
		{
			VehicleLocalData vehicleLocalData = vehicle.GetVehicleLocalData();
			if (vehicleLocalData != null && !vehicleLocalData.IsDeath && !MaterialCargoStore.IsCargoUnavailable(vehicle) && !MaterialSupplyRules.IsAircraft(vehicle.Model) && (vehicleLocalData.Access != VehicleAccess.Organization || FamilyMaterialVehicles.IsDedicated(vehicleLocalData.Fraction, vehicle.NumberPlate)))
			{
				if (!vehicleLocalData.CanMats && !vehicleLocalData.CanMedKits)
				{
					if (vehicleLocalData.Access == VehicleAccess.Organization)
					{
						if (Stocks.maxMats(vehicle) <= 0)
						{
							return vehicle.Model == 2186977100u;
						}
						return true;
					}
					return false;
				}
				return true;
			}
		}
		return false;
	}

	public static bool OwnsTransport(ExtPlayer player, ExtVehicle vehicle)
	{
		if (IsTransport(vehicle))
		{
			VehicleLocalData vehicleLocalData = vehicle.GetVehicleLocalData();
			if (vehicleLocalData != null)
			{
				if (vehicleLocalData.Access != VehicleAccess.Fraction)
				{
					if (vehicleLocalData.Access == VehicleAccess.Organization && vehicleLocalData.Fraction == player.GetOrganizationData()?.Id && player.IsOrganizationAccess(RankToAccess.TakeStock, notify: false))
					{
						return (player.GetOrganizationMemberData()?.Rank ?? 0) >= vehicleLocalData.MinRank;
					}
					return false;
				}
				if (vehicleLocalData.Fraction == player.GetFractionId())
				{
					return (player.GetFractionMemberData()?.Rank ?? 0) >= vehicleLocalData.MinRank;
				}
				return false;
			}
		}
		return false;
	}

	public static bool CanOpen(ExtPlayer player, ExtVehicle vehicle)
	{
		if (OwnsTransport(player, vehicle))
		{
			VehicleLocalData? vehicleLocalData = vehicle.GetVehicleLocalData();
			if (vehicleLocalData == null || vehicleLocalData.Access != VehicleAccess.Fraction || player.IsFractionAccess(RankToAccess.TakeStock, notify: false))
			{
				if (NeptuneEvo.Fractions.SupplyCombat.Repository.IsPostavkaVehicle(vehicle))
				{
					return HasSupplyAccess(player);
				}
				return true;
			}
		}
		return false;
	}

	private static bool HasSupplyAccess(ExtPlayer player)
	{
		SessionData? sessionData = player.GetSessionData();
		if (sessionData != null && !sessionData.IsSupplyPassive && !NeptuneEvo.Fractions.SupplyCombat.Repository.IsRkExhausted(player))
		{
			return MaterialSupplyRules.CanParticipate(player);
		}
		return false;
	}

	private static bool CanUseSource(ExtPlayer player, ExtVehicle source)
	{
		if (!CanOpen(player, source))
		{
			if (IsTransport(source))
			{
				return CraftToolService.CanAccessCargo(player, source);
			}
			return false;
		}
		return true;
	}

	private static bool Allowed(ExtPlayer player, ExtVehicle source, ExtVehicle target)
	{
		if (!player.IsInVehicle && player.Dimension == source.Dimension && source.Dimension == target.Dimension && player.Position.DistanceTo(source.Position) <= 5f && player.Position.DistanceTo(target.Position) <= 10f && source.Position.DistanceTo(target.Position) <= 12f && !VehicleStreaming.GetEngineState(source) && !VehicleStreaming.GetEngineState(target))
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null && !sessionData.DeathData.InDeath && !sessionData.DeathData.IsDying && !sessionData.CuffedData.Cuffed && !sessionData.CuffedData.CuffedByCop && !sessionData.CuffedData.CuffedByMafia)
			{
				CharacterData characterData = player.GetCharacterData();
				if (characterData != null && characterData.DemorganTime == 0 && characterData.ArrestTime == 0 && CanUseSource(player, source) && IsTransport(target))
				{
					if (OwnsTransport(player, target))
					{
						goto IL_014c;
					}
					if (player.GetFractionId() == 14)
					{
						VehicleLocalData vehicleLocalData = target.GetVehicleLocalData();
						if (vehicleLocalData != null && vehicleLocalData.Access == VehicleAccess.Fraction && Repository.IsGovFraction(vehicleLocalData.Fraction))
						{
							goto IL_014c;
						}
					}
				}
			}
		}
		goto IL_0161;
		IL_0161:
		return false;
		IL_014c:
		if (VehicleStreaming.GetDoorState(source, DoorId.DoorTrunk) == DoorState.DoorOpen)
		{
			return VehicleStreaming.GetDoorState(target, DoorId.DoorTrunk) == DoorState.DoorOpen;
		}
		goto IL_0161;
	}

	public static void Transfer(ExtPlayer player, ExtVehicle source)
	{
		ExtVehicle target = (from vehicle in VehicleWorldSnapshotCache.CaptureGeneration().Vehicles
			where vehicle != source && Allowed(player, source, vehicle)
			orderby vehicle.Position.DistanceTo(source.Position)
			select vehicle).FirstOrDefault();
		if (target == null)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Откройте багажники двух стоящих рядом матовозок и заглушите двигатели.", 5000);
			return;
		}
		int uuid = player.GetUUID();
		SessionData session = player.GetSessionData();
		CharacterData character = player.GetCharacterData();
		if (uuid <= 0 || session == null || character == null)
		{
			return;
		}
		int playerId = player.Value;
		int generation = session.SessionGeneration;
		int deathEpoch = session.DeathData.DeathEpoch;
		VehicleLocalData sourceLocal = source.GetVehicleLocalData();
		VehicleLocalData targetLocal = target.GetVehicleLocalData();
		string sourceBag = VehicleManager.GetVehicleToInventory(source.NumberPlate);
		string targetBag = VehicleManager.GetVehicleToInventory(target.NumberPlate);
		if (string.IsNullOrEmpty(sourceBag) || string.IsNullOrEmpty(targetBag) || sourceBag == targetBag || Pending.Count >= 2048 || !Pending.TryAdd(uuid, 0))
		{
			return;
		}
		int sourceOwner = ((sourceLocal.Access == VehicleAccess.Fraction) ? sourceLocal.Fraction : (-sourceLocal.Fraction));
		int targetOwner = ((targetLocal.Access == VehicleAccess.Fraction) ? targetLocal.Fraction : (-targetLocal.Fraction));
		bool generalCargo = targetLocal.CanMats || targetLocal.Access == VehicleAccess.Organization;
		bool medicalCargo = targetLocal.CanMedKits;
		int slots = vMain.GetMaxSlots(target);
		decimal capacity = MaterialSupplyRules.CargoCapacity(target);
		string key = $"supply:reload:{uuid}:{Guid.NewGuid():N}";
		Vector3 sourcePosition = source.Position;
		Vector3 targetPosition = target.Position;
		bool hadSupply = NeptuneEvo.Fractions.SupplyCombat.Repository.IsPostavkaVehicle(source);
		EconomyGrants.ScheduleCharacterCredit(key, async (CancellationToken ct) =>
		{
			using (SqlExecutionScope.Enter(ct))
			{
				foreach (string bag in InventoryWriteChannel.OrderedBagKeys(sourceBag, targetBag))
				{
					if (!(await LocationHydrationFlight.EnsureAsync(bag, () => NeptuneEvo.Chars.Repository.TryEnsureLoaded(bag)).ConfigureAwait(continueOnCapturedContext: false)))
					{
						return false;
					}
				}
				InventoryDomainService.ExecuteResult result = await InventoryDomainService.ExecuteAsync(key, "cargo_reload", uuid, InventoryWriteChannel.OrderedBagKeys(sourceBag, targetBag), async (MySqlConnection connection, MySqlTransaction tx) =>
				{
					IReadOnlyList<string> readOnlyList = InventoryWriteChannel.OrderedBagKeys(sourceBag, targetBag);
					Dictionary<string, List<ItemLedger.SlotSnap>> bags = new Dictionary<string, List<ItemLedger.SlotSnap>>();
					foreach (string item2 in readOnlyList)
					{
						Dictionary<string, List<ItemLedger.SlotSnap>> dictionary = bags;
						string key2 = item2;
						dictionary[key2] = await ItemLedger.LoadSlotsForUpdateAsync(connection, tx, item2, "vehicle").ConfigureAwait(continueOnCapturedContext: false);
					}
					bool flag = await Trigger.RunOnMainThreadAsync(() => Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player2) && player2.GetUUID() == uuid && player2.GetSessionData() == session && player2.GetCharacterData() == character && session.DeathData.DeathEpoch == deathEpoch && source.GetVehicleLocalData() == sourceLocal && target.GetVehicleLocalData() == targetLocal && VehicleManager.GetVehicleToInventory(source.NumberPlate) == sourceBag && VehicleManager.GetVehicleToInventory(target.NumberPlate) == targetBag && source.Position.DistanceTo(sourcePosition) <= 0.5f && target.Position.DistanceTo(targetPosition) <= 0.5f && Allowed(player2, source, target), "Transfer", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\SupplyRequests\\MaterialCargoTransfer.cs", 106).ConfigureAwait(continueOnCapturedContext: false);
					List<ItemLedger.MutationSnap> snaps = new List<ItemLedger.MutationSnap>();
					if (!flag || sourceBag == targetBag || slots <= 0)
					{
						return (Snaps: snaps, ResultJson: "fail:access_denied");
					}
					HashSet<int> usable = await MaterialCargoStore.UsableSqlIdsAsync(bags[sourceBag], playerId, generation, uuid).ConfigureAwait(continueOnCapturedContext: false);
					decimal weight = bags[targetBag].Sum((ItemLedger.SlotSnap slotSnap) => CraftProductCrates.Weight((ItemId)slotSnap.ItemId, slotSnap.Data, slotSnap.Count));
					foreach (ItemLedger.SlotSnap row in bags[sourceBag].Where((ItemLedger.SlotSnap slotSnap) => usable.Contains(slotSnap.AutoId)))
					{
						ItemId item = (ItemId)row.ItemId;
						CraftProductCrates.Contents contents = CraftProductCrates.Read(item, row.Data);
						if ((MaterialSupplyRules.IsCargo(item) || contents != null) && !MaterialSupplyRules.IsAirCargo(row.Data) && (contents != null || generalCargo || (medicalCargo && MaterialSupplyRules.Type(item) == "medical")) && (contents == null || CraftProductCrates.CanStore(contents, targetOwner)))
						{
							int num = MaterialSupplyRules.RequestId(row.Data);
							if (targetOwner > 0 && Repository.IsGovFraction(targetOwner) && num > 0)
							{
								await using MySqlCommand check = new MySqlCommand("SELECT requester_fraction_id FROM fraction_supply_requests WHERE id=@id AND status='scheduled' AND material_type=@type FOR UPDATE", connection, tx);
								check.Parameters.AddWithValue("@id", num);
								check.Parameters.AddWithValue("@type", MaterialSupplyRules.Type(item));
								object obj = await check.ExecuteScalarAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
								if (obj == null || obj == DBNull.Value || Convert.ToInt32(obj) != targetOwner)
								{
									continue;
								}
							}
							else if (targetOwner > 0 && Repository.IsGovFraction(targetOwner) && targetOwner != sourceOwner && contents == null)
							{
								continue;
							}
							decimal added = CraftProductCrates.Weight(item, row.Data, row.Count);
							if (!(weight + added > capacity))
							{
								List<ItemLedger.MutationSnap> list = await ItemLedger.PlaceExistingIntoBagAsync(connection, tx, row.AutoId, targetBag, "vehicle", slots, stack: false).ConfigureAwait(continueOnCapturedContext: false);
								if (list != null)
								{
									snaps.AddRange(list);
									weight += added;
								}
							}
						}
					}
					return (Snaps: snaps, ResultJson: (snaps.Count > 0) ? null : "fail:no_cargo");
				}, null, recordOperation: true, projectViaOutbox: true).ConfigureAwait(continueOnCapturedContext: false);
				if (!result.Ok && result.Error != "access_denied" && result.Error != "no_cargo")
				{
					return false;
				}
				if (result.Ok)
				{
					await InventoryDomainService.ApplyLocalProjectionAsync(result.Snaps).ConfigureAwait(continueOnCapturedContext: false);
				}
				await Trigger.RunOnMainThreadAsync(() =>
				{
					if (result.Ok && target.Exists && target.GetVehicleLocalData() == targetLocal)
					{
						if (hadSupply)
						{
							NeptuneEvo.Fractions.SupplyCombat.Repository.RecoverVehicle(target);
						}
						NeptuneEvo.Jobs.Postavka.Repository.UpdateMaterialCountInVehicle(target);
						if (source.Exists)
						{
							NeptuneEvo.Jobs.Postavka.Repository.UpdateMaterialCountInVehicle(source);
						}
						if (source.Exists && (!NeptuneEvo.Chars.Repository.ItemsData.TryGetRaw(sourceBag, out ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>> value) || value == null || !value.TryGetValue("vehicle", out var value2) || !value2.Values.Any((InventoryItemData item) => MaterialSupplyRules.IsCargo(item.ItemId) || CraftProductCrates.Read(item.ItemId, item.Data) != null)))
						{
							NeptuneEvo.Fractions.SupplyCombat.Repository.UnregisterVehicle(source);
						}
					}
					Pending.TryRemove(uuid, out var _);
					if (Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player2) && player2.GetUUID() == uuid)
					{
						NeptuneEvo.Chars.Repository.ResyncOpenInventoryUi(player2);
						Notify.Send(player2, (!result.Ok) ? NotifyType.Error : NotifyType.Success, NotifyPosition.BottomCenter, result.Ok ? "Груз перегружен. Не вместившиеся ящики остались в исходной матовозке." : "Перегрузка отменена: проверьте доступ, груз и свободное место.", 5000);
					}
				}, "Transfer", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\SupplyRequests\\MaterialCargoTransfer.cs", 145).ConfigureAwait(continueOnCapturedContext: false);
				return true;
			}
		}, new DurableWorkOptions
		{
			OwnerUuid = uuid,
			MaxAttempts = int.MaxValue
		});
	}
}
