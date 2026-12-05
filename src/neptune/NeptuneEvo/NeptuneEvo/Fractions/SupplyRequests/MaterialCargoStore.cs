using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MySqlConnector;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.Fractions.Crafting.Classes;
using NeptuneEvo.Fractions.Crafting.Data;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Fractions.SupplyCombat;
using NeptuneEvo.Handles;
using NeptuneEvo.Inventory.Crafting;
using NeptuneEvo.Jobs.Postavka;
using NeptuneEvo.Organizations;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Organizations.Player;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Table.Models;
using NeptuneEvo.Utils;
using NeptuneEvo.VehicleData.LocalData;
using NeptuneEvo.VehicleData.LocalData.Models;
using Redage.SDK;

namespace NeptuneEvo.Fractions.SupplyRequests;

public static class MaterialCargoStore
{
	private static readonly ConcurrentDictionary<string, byte> Pending = new ConcurrentDictionary<string, byte>();

	private static readonly ConcurrentDictionary<string, byte> DestroyedCargo = new ConcurrentDictionary<string, byte>();

	public static bool IsCargoUnavailable(string? dataId)
	{
		if (dataId != null)
		{
			return DestroyedCargo.ContainsKey(dataId);
		}
		return false;
	}

	public static bool IsCargoUnavailable(ExtVehicle vehicle)
	{
		return IsCargoUnavailable(VehicleManager.GetVehicleToInventory(vehicle.NumberPlate));
	}

	public static void DestroyCargo(ExtVehicle vehicle)
	{
		VehicleLocalData vehicleLocalData = vehicle.GetVehicleLocalData();
		if (vehicleLocalData == null || (!vehicleLocalData.CanMats && !vehicleLocalData.CanMedKits && !NeptuneEvo.Fractions.SupplyCombat.Repository.IsPostavkaVehicle(vehicle) && (vehicleLocalData.Access != VehicleAccess.Organization || (Stocks.maxMats(vehicle) <= 0 && vehicle.Model != 2186977100u))))
		{
			return;
		}
		vehicleLocalData.IsDeath = true;
		string bag = VehicleManager.GetVehicleToInventory(vehicleLocalData.NumberPlate ?? vehicle.NumberPlate);
		if (string.IsNullOrEmpty(bag) || !DestroyedCargo.TryAdd(bag, 0))
		{
			return;
		}
		NeptuneEvo.Chars.Repository.ItemsAllClose(bag);
		NeptuneEvo.Chars.Repository.ClearVehicleBagInUse(vehicle);
		string key = $"supply:destroy:{bag}:{Guid.NewGuid():N}";
		EconomyGrants.ScheduleCharacterCredit(key, async (CancellationToken ct) =>
		{
			using (SqlExecutionScope.Enter(ct))
			{
				InventoryDomainService.ExecuteResult executeResult = await InventoryDomainService.ExecuteAsync(key, "destroy_cargo", 0, InventoryWriteChannel.OrderedBagKeys(bag), async (MySqlConnection connection, MySqlTransaction tx) =>
				{
					List<ItemLedger.SlotSnap> source = await ItemLedger.LoadSlotsForUpdateAsync(connection, tx, bag, "vehicle").ConfigureAwait(continueOnCapturedContext: false);
					List<ItemLedger.MutationSnap> snaps = new List<ItemLedger.MutationSnap>();
					foreach (ItemLedger.SlotSnap item in source.Where((ItemLedger.SlotSnap row) => !row.RamOnly && MaterialSupplyRules.IsCargo((ItemId)row.ItemId)))
					{
						ItemLedger.LedgerResult ledgerResult = await ItemLedger.ConsumeFromSlotAsync(connection, tx, bag, "vehicle", item.SlotId, item.Count).ConfigureAwait(continueOnCapturedContext: false);
						if (!ledgerResult.Ok)
						{
							return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:stale_slot");
						}
						snaps.AddRange(ledgerResult.Snaps);
					}
					return ((List<ItemLedger.MutationSnap> Snaps, string? ResultJson))(Snaps: snaps, ResultJson: null);
				}, null, recordOperation: true, projectViaOutbox: true).ConfigureAwait(continueOnCapturedContext: false);
				if (!executeResult.Ok)
				{
					return false;
				}
				await InventoryDomainService.ApplyLocalProjectionAsync(executeResult.Snaps).ConfigureAwait(continueOnCapturedContext: false);
				DestroyedCargo.TryRemove(bag, out var _);
				return true;
			}
		}, new DurableWorkOptions
		{
			MaxAttempts = int.MaxValue
		});
	}

	public static void Transfer(ExtPlayer player, int fractionId, string dataId, string location, ItemId resource, int count, bool deposit, int maxSlots, int requestId = 0)
	{
		Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Материалы переносите пешком по ящику через E между транспортом и меткой склада.", 5000);
	}

	public static void Unload(ExtPlayer player)
	{
		if (player.IsInVehicle)
		{
			ExtVehicle? extVehicle = ExtVehicle.FromVehicle(player.Vehicle);
			if ((object)extVehicle != null && extVehicle.GetVehicleLocalData()?.Access == VehicleAccess.Organization)
			{
				UnloadOrganization(player);
				return;
			}
		}
		SessionData session = player.GetSessionData();
		CharacterData character = player.GetCharacterData();
		int uuid = player.GetUUID();
		if (session == null || character == null || uuid <= 0 || !player.IsInVehicle || player.VehicleSeat != 0)
		{
			return;
		}
		ExtVehicle vehicle = ExtVehicle.FromVehicle(player.Vehicle);
		VehicleLocalData local = vehicle?.GetVehicleLocalData();
		VehicleLocalData vehicleLocalData = local;
		bool isVzh = vehicleLocalData != null && vehicleLocalData.Access == VehicleAccess.VZH && local.By == "VZH";
		int fractionId = session.OnFracStock;
		if (vehicle != null && MaterialSupplyRules.IsAircraft(vehicle.Model))
		{
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Выйдите из транспорта, возьмите ящик через E и принесите его на метку разгрузки", 5000);
			return;
		}
		FractionData fractionData = Manager.GetFractionData(fractionId);
		if (vehicle == null || local == null || fractionData == null || !MaterialSupplyRules.IsMajesticFraction(fractionId) || !MaterialSupplyRules.CanUnload(vehicle, fractionId) || !MaterialSupplyRules.AtStock(player, vehicle, fractionId) || (!local.CanMats && !local.CanMedKits))
		{
			return;
		}
		int ownerFraction = player.GetFractionId();
		if ((ownerFraction != fractionId && (ownerFraction != 14 || !Repository.IsGovFraction(fractionId))) || !player.IsFractionAccess(RankToAccess.TakeStock, notify: false) || (!fractionData.IsOpenStock && fractionId != 14))
		{
			return;
		}
		string dataId = VehicleManager.GetVehicleToInventory(local.NumberPlate ?? vehicle.NumberPlate);
		string pending = "unload:" + dataId;
		if (Pending.Count >= 2048 || !Pending.TryAdd(pending, 0))
		{
			return;
		}
		string key = $"supply:unload:{uuid}:{Guid.NewGuid():N}";
		int generation = session.SessionGeneration;
		int deathEpoch = session.DeathData.DeathEpoch;
		int playerId = player.Value;
		string sourcePlate = local.NumberPlate ?? vehicle.NumberPlate;
		int sourceSqlId = VehicleManager.GetVehicleToNumber(sourcePlate)?.SqlId ?? 0;
		string warehouseId = $"Fraction_{fractionId}";
		int warehouseSlots = NeptuneEvo.Chars.Repository.InventoryMaxSlots["Fraction"];
		HashSet<ItemId> outputs = new HashSet<ItemId>(from recipe in MajesticCrafts.Get(fractionId)
			select recipe.ItemId);
		bool vzhEmpty = false;
		EconomyGrants.ScheduleCharacterCredit(key, async (CancellationToken ct) =>
		{
			string[] array = new string[2] { dataId, warehouseId };
			foreach (string bag in array)
			{
				if (!(await LocationHydrationFlight.EnsureAsync(bag, () => NeptuneEvo.Chars.Repository.TryEnsureLoaded(bag)).ConfigureAwait(continueOnCapturedContext: false)))
				{
					return false;
				}
			}
			InventoryDomainService.ExecuteResult result = await FractionCraftService.ExecuteAsync(key, uuid, fractionId, InventoryWriteChannel.OrderedBagKeys(dataId, warehouseId), async (MySqlConnection connection, MySqlTransaction tx) =>
			{
				if (!(await Trigger.RunOnMainThreadAsync(() =>
				{
					if (!Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player2) || player2.GetUUID() != uuid || player2.GetSessionData() != session || player2.GetCharacterData() != character)
					{
						return false;
					}
					SessionData sessionData = player2.GetSessionData();
					FractionData fractionData2 = Manager.GetFractionData(fractionId);
					return sessionData != null && sessionData.DeathData.DeathEpoch == deathEpoch && !sessionData.DeathData.InDeath && !sessionData.DeathData.IsDying && !sessionData.CuffedData.Cuffed && sessionData.OnFracStock == fractionId && player2.GetFractionId() == ownerFraction && fractionData2 != null && (fractionData2.IsOpenStock || fractionId == 14) && player2.IsFractionAccess(RankToAccess.TakeStock, notify: false) && VehicleAllowed(player2, vehicle, local, sourcePlate, sourceSqlId, dataId, fractionId, deposit: true, "all");
				}, "Unload", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\SupplyRequests\\MaterialCargoStore.cs", 123).ConfigureAwait(continueOnCapturedContext: false)))
				{
					return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:access_denied");
				}
				List<ItemLedger.SlotSnap> rows = await ItemLedger.LoadSlotsForUpdateAsync(connection, tx, dataId, "vehicle").ConfigureAwait(continueOnCapturedContext: false);
				HashSet<int> usable = await UsableSqlIdsAsync(rows, playerId, generation, uuid).ConfigureAwait(continueOnCapturedContext: false);
				List<ItemLedger.MutationSnap> snaps = new List<ItemLedger.MutationSnap>();
				if (ownerFraction == fractionId && local.Access == VehicleAccess.Fraction && local.Fraction == fractionId)
				{
					foreach (ItemLedger.SlotSnap row in from slotSnap in rows.Where((ItemLedger.SlotSnap slotSnap) =>
						{
							if (!slotSnap.RamOnly && usable.Contains(slotSnap.AutoId))
							{
								if (!outputs.Contains((ItemId)slotSnap.ItemId))
								{
									CraftProductCrates.Contents contents = CraftProductCrates.Read((ItemId)slotSnap.ItemId, slotSnap.Data);
									if (contents == null || !CraftProductCrates.CanStore(contents, fractionId))
									{
										goto IL_006a;
									}
								}
								return !MaterialSupplyRules.IsCargo((ItemId)slotSnap.ItemId);
							}
							goto IL_006a;
							IL_006a:
							return false;
						})
						orderby slotSnap.AutoId
						select slotSnap)
					{
						List<ItemLedger.SlotSnap> target = await ItemLedger.LoadSlotsForUpdateAsync(connection, tx, warehouseId, "Fraction").ConfigureAwait(continueOnCapturedContext: false);
						HashSet<int> usableTarget = await UsableSqlIdsAsync(target, playerId, generation, uuid).ConfigureAwait(continueOnCapturedContext: false);
						usableTarget.UnionWith(from snap in snaps
							where snap.DataId == warehouseId && snap.Location == "Fraction" && !snap.Deleted
							select snap.AutoId);
						bool stack = !target.Any((ItemLedger.SlotSnap slot) => !usableTarget.Contains(slot.AutoId) && InventorySlotPlanner.CanStackOnto((ItemId)slot.ItemId, slot.Data, slot.Price, (ItemId)row.ItemId, row.Data, row.Price));
						List<ItemLedger.MutationSnap> list = await ItemLedger.PlaceExistingIntoBagAsync(connection, tx, row.AutoId, warehouseId, "Fraction", warehouseSlots, stack).ConfigureAwait(continueOnCapturedContext: false);
						if (list == null)
						{
							return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:no_free_slot");
						}
						snaps.AddRange(list);
					}
				}
				if (isVzh)
				{
					vzhEmpty = (await ItemLedger.LoadSlotsForUpdateAsync(connection, tx, dataId, "vehicle", includeInvalidSlots: false, includeRamOccupancy: false).ConfigureAwait(continueOnCapturedContext: false)).Count == 0;
				}
				return (snaps.Count == 0 && !vzhEmpty) ? (Snaps: snaps, ResultJson: "fail:insufficient_materials") : (Snaps: snaps, ResultJson: null);
			}, ct).ConfigureAwait(continueOnCapturedContext: false);
			if (!result.Ok && !FractionCraftService.IsTerminalFailure(result.Error))
			{
				return false;
			}
			Pending.TryRemove(pending, out var _);
			await Trigger.RunOnMainThreadAsync(() =>
			{
				if (vehicle.Exists)
				{
					NeptuneEvo.Jobs.Postavka.Repository.UpdateMaterialCountInVehicle(vehicle);
					Stocks.RefreshPostavkaStatus(vehicle);
				}
				if (Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player2) && player2.GetUUID() == uuid)
				{
					if ((result.Ok & isVzh & vzhEmpty) && NeptuneEvo.Chars.Repository.getCountItems(dataId) == 0 && VehicleAllowed(player2, vehicle, local, sourcePlate, sourceSqlId, dataId, fractionId, deposit: true, "all"))
					{
						Manager.sendFractionMessage(fractionId, "~o~[F] " + player2.Name + ", сдал хаммер с перехваченным грузом.", inChat: true);
						VehicleStreaming.DeleteVehicle(vehicle);
					}
					Notify.Send(player2, (!result.Ok) ? NotifyType.Error : NotifyType.Success, NotifyPosition.BottomCenter, result.Ok ? "Продукция выгружена на склад. Материалы переносите пешком по ящику через E." : ErrorText(result.Error), 5000);
					NeptuneEvo.Chars.Repository.ResyncOpenInventoryUi(player2);
					Stocks.SendStockCounters(player2);
				}
			}, "Unload", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\SupplyRequests\\MaterialCargoStore.cs", 164).ConfigureAwait(continueOnCapturedContext: false);
			return true;
		}, new DurableWorkOptions
		{
			OwnerUuid = uuid,
			MaxAttempts = int.MaxValue
		});
	}

	private static void UnloadOrganization(ExtPlayer player)
	{
		SessionData session = player.GetSessionData();
		CharacterData character = player.GetCharacterData();
		OrganizationData stock = player.GetOrganizationData();
		if (session == null || character == null || stock == null || !stock.Stock || !stock.IsOpenStock || !player.IsOrganizationAccess(RankToAccess.TakeStock, notify: false) || !FractionCraftLogistics.TryVehicle(player, out ExtVehicle vehicle, out string dataId, out int _) || vehicle == null || !MaterialSupplyRules.AtFamilyWarehouse(player))
		{
			return;
		}
		string pending = "unload:" + dataId;
		if (Pending.Count >= 2048 || !Pending.TryAdd(pending, 0))
		{
			return;
		}
		int uuid = character.UUID;
		int playerId = player.Value;
		int generation = session.SessionGeneration;
		int deathEpoch = session.DeathData.DeathEpoch;
		string warehouseId = $"Organization_{stock.Id}";
		int warehouseSlot = stock.WarehouseSlot;
		string plate = vehicle.NumberPlate;
		string key = $"supply:family_unload:{uuid}:{Guid.NewGuid():N}";
		EconomyGrants.ScheduleCharacterCredit(key, async (CancellationToken ct) =>
		{
			string[] array = new string[2] { dataId, warehouseId };
			foreach (string bag in array)
			{
				if (!(await LocationHydrationFlight.EnsureAsync(bag, () => NeptuneEvo.Chars.Repository.TryEnsureLoaded(bag)).ConfigureAwait(continueOnCapturedContext: false)))
				{
					return false;
				}
			}
			using (SqlExecutionScope.Enter(ct))
			{
				InventoryDomainService.ExecuteResult result = await InventoryDomainService.ExecuteAsync(key, "family_cargo", uuid, InventoryWriteChannel.OrderedBagKeys(dataId, warehouseId), async (MySqlConnection connection, MySqlTransaction tx) =>
				{
					bool flag = !(await Trigger.RunOnMainThreadAsync(() => Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player2) && player2.GetUUID() == uuid && player2.GetCharacterData() == character && player2.GetSessionData() == session && session.DeathData.DeathEpoch == deathEpoch && player2.GetOrganizationData() == stock && stock.WarehouseSlot == warehouseSlot && stock.Stock && stock.IsOpenStock && player2.IsOrganizationAccess(RankToAccess.TakeStock, notify: false) && FractionCraftLogistics.TryVehicle(player2, out ExtVehicle vehicle2, out string dataId2, out int _) && (object)vehicle2 == vehicle && dataId2 == dataId && vehicle.NumberPlate == plate && MaterialSupplyRules.AtFamilyWarehouse(player2), ct, "UnloadOrganization", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\SupplyRequests\\MaterialCargoStore.cs", 214).ConfigureAwait(continueOnCapturedContext: false));
					if (!flag)
					{
						flag = !(await FamilyWarehouses.OwnsSlotAsync(connection, tx, stock.Id, warehouseSlot).ConfigureAwait(continueOnCapturedContext: false));
					}
					if (flag)
					{
						return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:access_denied");
					}
					await SqlTransactionTables.RequireInnoDbAsync(connection, tx, ct, "items_data", "economy_ops", "economy_effects").ConfigureAwait(continueOnCapturedContext: false);
					List<ItemLedger.SlotSnap> rows = await ItemLedger.LoadSlotsForUpdateAsync(connection, tx, dataId, "vehicle").ConfigureAwait(continueOnCapturedContext: false);
					HashSet<int> usable = await UsableSqlIdsAsync(rows, playerId, generation, uuid).ConfigureAwait(continueOnCapturedContext: false);
					decimal weight = await FamilyWarehouses.WeightAsync(connection, tx, await ItemLedger.LoadSlotsForUpdateAsync(connection, tx, warehouseId, "Organization").ConfigureAwait(continueOnCapturedContext: false)).ConfigureAwait(continueOnCapturedContext: false);
					int capacity = FamilyWarehouseConfig.FromSlot(stock.WarehouseSlot)?.Capacity ?? 0;
					List<ItemLedger.MutationSnap> snaps = new List<ItemLedger.MutationSnap>();
					foreach (ItemLedger.SlotSnap item in rows.Where((ItemLedger.SlotSnap row) =>
					{
						if (!row.RamOnly && usable.Contains(row.AutoId))
						{
							CraftProductCrates.Contents contents = CraftProductCrates.Read((ItemId)row.ItemId, row.Data);
							if (contents != null)
							{
								return CraftProductCrates.CanStore(contents, -stock.Id);
							}
						}
						return false;
					}))
					{
						if (MaterialSupplyRules.CanDeliver(item.Data, -stock.Id))
						{
							decimal added = CraftProductCrates.Weight((ItemId)item.ItemId, item.Data, item.Count);
							if (!(weight + added > (decimal)capacity))
							{
								List<ItemLedger.MutationSnap> list = await ItemLedger.PlaceExistingIntoBagAsync(connection, tx, item.AutoId, warehouseId, "Organization", NeptuneEvo.Chars.Repository.InventoryMaxSlots["Organization"], stack: false, (MaterialSupplyRules.RequestId(item.Data) > 0) ? "" : item.Data, setData: true).ConfigureAwait(continueOnCapturedContext: false);
								weight += added;
								if (list == null)
								{
									return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:no_free_slot");
								}
								snaps.AddRange(list);
							}
						}
					}
					return (Snaps: snaps, ResultJson: (snaps.Count > 0) ? null : "fail:insufficient_materials");
				}, null, recordOperation: true, projectViaOutbox: true).ConfigureAwait(continueOnCapturedContext: false);
				if (result.Ok)
				{
					await InventoryDomainService.ApplyLocalProjectionAsync(result.Snaps).ConfigureAwait(continueOnCapturedContext: false);
				}
				if (!result.Ok && !FractionCraftService.IsTerminalFailure(result.Error))
				{
					return false;
				}
				Pending.TryRemove(pending, out var _);
				await Trigger.RunOnMainThreadAsync(() =>
				{
					if (Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player2) && player2.GetUUID() == uuid)
					{
						if (vehicle.Exists)
						{
							NeptuneEvo.Jobs.Postavka.Repository.UpdateMaterialCountInVehicle(vehicle);
							Stocks.RefreshPostavkaStatus(vehicle);
						}
						NeptuneEvo.Chars.Repository.ResyncOpenInventoryUi(player2);
						Notify.Send(player2, (!result.Ok) ? NotifyType.Error : NotifyType.Success, NotifyPosition.BottomCenter, result.Ok ? "Груз выгружен на склад семьи. Не поместившиеся ящики остались в транспорте." : ErrorText(result.Error), 4000);
					}
				}, "UnloadOrganization", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\SupplyRequests\\MaterialCargoStore.cs", 248).ConfigureAwait(continueOnCapturedContext: false);
				return true;
			}
		}, new DurableWorkOptions
		{
			OwnerUuid = uuid,
			MaxAttempts = int.MaxValue
		});
	}

	internal static Task<HashSet<int>> UsableSqlIdsAsync(IEnumerable<ItemLedger.SlotSnap> rows, int playerId, long generation, int uuid)
	{
		return Trigger.RunOnMainThreadAsync(() =>
		{
			HashSet<int> hashSet = new HashSet<int>();
			if (!Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player) || player.GetUUID() != uuid)
			{
				return hashSet;
			}
			ItemsTrade itemsTrade = player.GetSessionData()?.ItemsTrade;
			foreach (ItemLedger.SlotSnap row in rows)
			{
				if (!row.RamOnly && NeptuneEvo.Chars.Repository.ItemsData.TryGetRaw(row.DataId, out ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>> value) && value != null && value.TryGetValue(row.Location, out var value2) && value2.TryGetValue(row.SlotId, out var value3) && value3.SqlId == row.AutoId && value3.ItemId == (ItemId)row.ItemId && value3.Count == row.Count && !((value3.Data ?? "") != (row.Data ?? "")) && value3.LedgerRowVersion == row.RowVersion && !value3.Locked && (itemsTrade == null || !itemsTrade.IsSqlReserved(row.AutoId)) && (MaterialSupplyRules.RequestId(row.Data) <= 0 || !NeptuneEvo.Fractions.SupplyCombat.Repository.IsRkExhausted(player, MaterialSupplyRules.RequestId(row.Data))))
				{
					hashSet.Add(row.AutoId);
				}
			}
			return hashSet;
		}, "UsableSqlIdsAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\SupplyRequests\\MaterialCargoStore.cs", 261);
	}

	private static bool VehicleAllowed(ExtPlayer player, ExtVehicle vehicle, VehicleLocalData local, string plate, int sqlId, string dataId, int stockId, bool deposit, string type)
	{
		SessionData sessionData = player.GetSessionData();
		int fractionId = player.GetFractionId();
		bool flag = local.Access == VehicleAccess.VZH && local.By == "VZH";
		if (sessionData == null || local.IsDeath || IsCargoUnavailable(vehicle) || !vehicle.Exists || local != vehicle.GetVehicleLocalData() || local.NumberPlate != plate || vehicle.NumberPlate != plate || (VehicleManager.GetVehicleToNumber(plate)?.SqlId ?? 0) != sqlId || VehicleManager.GetVehicleToInventory(plate) != dataId || (local.Access != VehicleAccess.Fraction && !flag) || !player.IsInVehicle || (object)ExtVehicle.FromVehicle(player.Vehicle) != vehicle || player.VehicleSeat != 0 || !MaterialSupplyRules.AtStock(player, vehicle, stockId) || !MaterialSupplyRules.CanUnload(vehicle, stockId) || (!MaterialSupplyRules.IsAircraft(vehicle.Model) && !local.CanMats && ((!(type == "medical") && !(type == "all")) || !local.CanMedKits)) || (fractionId != stockId && (!deposit || fractionId != 14 || !Repository.IsGovFraction(stockId))))
		{
			return false;
		}
		bool flag2 = NeptuneEvo.Fractions.SupplyCombat.Repository.IsPostavkaVehicle(vehicle);
		if (flag2 && (sessionData.IsSupplyPassive || NeptuneEvo.Fractions.SupplyCombat.Repository.IsRkExhausted(player) || !player.IsFractionAccess(RankToAccess.SupplyParticipant, notify: false)))
		{
			return false;
		}
		if (!flag)
		{
			if (local.Fraction != fractionId)
			{
				if (deposit & flag2)
				{
					return local.CutCargoLock;
				}
				return false;
			}
			return true;
		}
		if (deposit)
		{
			return fractionId == stockId;
		}
		return false;
	}

	private static string ErrorText(string? error)
	{
		return error switch
		{
			"access_denied" => "Нет доступа к перемещению груза", 
			"no_free_slot" => "Недостаточно свободных ячеек для груза", 
			"stock_full" => "Недостаточно свободного места для груза", 
			_ => "Нет доступной продукции. Материалы переносите пешком по ящику через E", 
		};
	}
}
