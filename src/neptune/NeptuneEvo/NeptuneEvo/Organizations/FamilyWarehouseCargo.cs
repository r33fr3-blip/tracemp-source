using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading;
using MySqlConnector;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.Fractions;
using NeptuneEvo.Fractions.SupplyRequests;
using NeptuneEvo.Handles;
using NeptuneEvo.Inventory.Crafting;
using NeptuneEvo.Jobs.Postavka;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Organizations.Player;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Table.Stock;
using NeptuneEvo.Utils;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Redage.SDK;
using Redage.SDK.Models;

namespace NeptuneEvo.Organizations;

public static class FamilyWarehouseCargo
{
	private static readonly ConcurrentDictionary<string, byte> Pending = new ConcurrentDictionary<string, byte>();

	public static void Open(ExtPlayer player, bool unload, bool result = false, bool success = true, string message = "")
	{
		SessionData sessionData = player.GetSessionData();
		OrganizationData family = player.GetOrganizationData();
		if (sessionData == null || family == null || !FamilyWarehouses.AtCargo(player) || !FractionCraftLogistics.TryVehicle(player, out ExtVehicle vehicle, out string truck, out int _) || vehicle == null)
		{
			Reply(player, success: false, "Нет доступа к погрузке.");
			return;
		}
		int playerId = player.Value;
		int uuid = player.GetUUID();
		int generation = sessionData.SessionGeneration;
		int slot = family.WarehouseSlot;
		string warehouse = $"Organization_{family.Id}";
		decimal capacity = MaterialSupplyRules.CargoCapacity(vehicle);
		if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
		{
			try
			{
				string[] array = new string[2] { warehouse, truck };
				foreach (string bag in array)
				{
					if (!(await LocationHydrationFlight.EnsureAsync(bag, () => NeptuneEvo.Chars.Repository.TryEnsureLoaded(bag)).ConfigureAwait(continueOnCapturedContext: false)))
					{
						throw new InvalidOperationException("Cargo hydration failed");
					}
				}
				(List<ItemLedger.SlotSnap> stored, List<ItemLedger.SlotSnap> cargo, HashSet<int> storedUsable, HashSet<int> cargoUsable, decimal storedWeight, decimal cargoWeight) frame = await EconomyWriteCoordinator.RunAsync(InventoryWriteChannel.OrderedBagKeys(warehouse, truck), async () =>
				{
					using (SqlExecutionScope.Enter(ct))
					{
						MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
						(List<ItemLedger.SlotSnap> stored, List<ItemLedger.SlotSnap> cargo, HashSet<int> storedUsable, HashSet<int> cargoUsable, decimal storedWeight, decimal cargoWeight) result2;
						await using (MySqlConnection connection = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase)))
						{
							await connection.OpenAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
							(List<ItemLedger.SlotSnap> stored, List<ItemLedger.SlotSnap> cargo, HashSet<int> storedUsable, HashSet<int> cargoUsable, decimal storedWeight, decimal cargoWeight) tuple;
							await using (MySqlTransaction tx = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct).ConfigureAwait(continueOnCapturedContext: false))
							{
								List<ItemLedger.SlotSnap> stored = await ItemLedger.LoadSlotsForUpdateAsync(connection, tx, warehouse, "Organization", includeInvalidSlots: true).ConfigureAwait(continueOnCapturedContext: false);
								List<ItemLedger.SlotSnap> cargo = await ItemLedger.LoadSlotsForUpdateAsync(connection, tx, truck, "vehicle", includeInvalidSlots: true).ConfigureAwait(continueOnCapturedContext: false);
								HashSet<int> storedUsable = await MaterialCargoStore.UsableSqlIdsAsync(stored, playerId, generation, uuid).ConfigureAwait(continueOnCapturedContext: false);
								HashSet<int> cargoUsable = await MaterialCargoStore.UsableSqlIdsAsync(cargo, playerId, generation, uuid).ConfigureAwait(continueOnCapturedContext: false);
								decimal storedWeight = await FamilyWarehouses.WeightAsync(connection, tx, stored).ConfigureAwait(continueOnCapturedContext: false);
								decimal cargoWeight = await FamilyWarehouses.WeightAsync(connection, tx, cargo).ConfigureAwait(continueOnCapturedContext: false);
								await tx.CommitAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
								tuple = (stored: stored, cargo: cargo, storedUsable: storedUsable, cargoUsable: cargoUsable, storedWeight: storedWeight, cargoWeight: cargoWeight);
							}
							result2 = tuple;
						}
						return result2;
					}
				}).ConfigureAwait(continueOnCapturedContext: false);
				await Trigger.RunOnMainThreadAsync((Action)(() =>
				{
					if (Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer current) && current.GetUUID() == uuid)
					{
						if (current.GetOrganizationData() != family || family.WarehouseSlot != slot || !FamilyWarehouses.AtCargo(current) || !FractionCraftLogistics.TryVehicle(current, out ExtVehicle vehicle2, out string dataId, out int _) || vehicle2 != vehicle || dataId != truck)
						{
							Reply(current, success: false, "Машина или доступ к складу изменились.");
						}
						else
						{
							string text = JsonConvert.SerializeObject(new
							{
								Title = family.Name,
								Truck = truck,
								Slot = slot,
								Unload = unload,
								Warehouse = Rows(frame.stored, frame.storedUsable),
								Cargo = Rows(frame.cargo, frame.cargoUsable),
								WarehouseWeight = frame.storedWeight,
								CargoWeight = frame.cargoWeight,
								WarehouseCapacity = FamilyWarehouseConfig.FromSlot(slot).Capacity,
								CargoCapacity = capacity
							});
							if (result)
							{
								Trigger.ClientEvent(current, "client.familyWarehouse.cargoResult", text, success, message);
							}
							else
							{
								Trigger.ClientEvent(current, "client.familyWarehouse.cargoOpen", text);
							}
						}
					}
					JArray Rows(IEnumerable<ItemLedger.SlotSnap> rows, HashSet<int> usable)
					{
						return new JArray(from row in rows
							where row.ItemId != 0 && row.Count > 0 && row.SlotId >= 0
							select WarehouseInventoryView.Row(current, warehouse, JObject.FromObject(new InventoryItemData(row.AutoId, (ItemId)row.ItemId, row.Count, row.Data, row.SlotId)
							{
								Locked = !usable.Contains(row.AutoId)
							})));
					}
				}), ct, "Open", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\FamilyWarehouseCargo.cs", 69).ConfigureAwait(continueOnCapturedContext: false);
			}
			catch (Exception arg)
			{
				new nLog("FamilyWarehouseCargo").Write($"Cargo view failed: {arg}");
				await Trigger.RunOnMainThreadAsync(() =>
				{
					if (Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player2) && player2.GetUUID() == uuid)
					{
						Reply(player2, success: false, "Не удалось загрузить груз. Попробуйте ещё раз.");
					}
				}, "Open", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\FamilyWarehouseCargo.cs", 99).ConfigureAwait(continueOnCapturedContext: false);
			}
		}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Open", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\FamilyWarehouseCargo.cs", 46) != TaskQueueAdmitResult.Accepted)
		{
			Reply(player, success: false, "Склад занят. Повторите запрос.");
		}
	}

	public static void Request(ExtPlayer player, string truck, int slot, bool unload, int sqlId, int count)
	{
		if (count > 0 && sqlId > 0)
		{
			OrganizationData? organizationData = player.GetOrganizationData();
			if (organizationData != null && organizationData.WarehouseSlot == slot)
			{
				string source = (unload ? truck : $"Organization_{player.GetOrganizationData().Id}");
				Transfer(player, unload, source, truck, sqlId, count);
				return;
			}
		}
		Reply(player, success: false, "Груз или склад изменились.");
	}

	private static void Reply(ExtPlayer player, bool success, string message)
	{
		Trigger.ClientEvent(player, "client.familyWarehouse.cargoResult", "", success, message);
	}

	private static void Transfer(ExtPlayer player, bool unload, string source, string truck, int sqlId, int count)
	{
		OrganizationData family = player.GetOrganizationData();
		CharacterData character = player.GetCharacterData();
		SessionData session = player.GetSessionData();
		if (family == null || character == null || session == null || !FamilyWarehouses.AtCargo(player) || !FractionCraftLogistics.TryVehicle(player, out ExtVehicle vehicle, out string dataId, out int maxSlots) || vehicle == null || dataId != truck || source != (unload ? truck : $"Organization_{family.Id}"))
		{
			Reply(player, success: false, "Нет доступа к погрузке.");
			return;
		}
		string text = $"Organization_{family.Id}";
		string destination = (unload ? text : truck);
		string sourceLocation = (unload ? "vehicle" : "Organization");
		string destinationLocation = (unload ? "Organization" : "vehicle");
		int maxSlots2 = (unload ? NeptuneEvo.Chars.Repository.InventoryMaxSlots["Organization"] : maxSlots);
		decimal capacity = (unload ? ((decimal)FamilyWarehouseConfig.FromSlot(family.WarehouseSlot).Capacity) : MaterialSupplyRules.CargoCapacity(vehicle));
		int playerId = player.Value;
		int generation = session.SessionGeneration;
		int uuid = character.UUID;
		int deathEpoch = session.DeathData.DeathEpoch;
		int warehouseSlot = family.WarehouseSlot;
		string plate = vehicle.NumberPlate;
		if (Pending.Count >= 2048 || !Pending.TryAdd(truck, 0))
		{
			Reply(player, success: false, "Предыдущий перенос ещё выполняется.");
			return;
		}
		string key = $"family_cargo:{uuid}:{Guid.NewGuid():N}";
		EconomyGrants.ScheduleCharacterCredit(key, async (CancellationToken ct) =>
		{
			string[] array = new string[2] { source, destination };
			foreach (string bag in array)
			{
				if (!(await LocationHydrationFlight.EnsureAsync(bag, () => NeptuneEvo.Chars.Repository.TryEnsureLoaded(bag)).ConfigureAwait(continueOnCapturedContext: false)))
				{
					return false;
				}
			}
			using (SqlExecutionScope.Enter(ct))
			{
				InventoryDomainService.ExecuteResult result = await InventoryDomainService.ExecuteAsync(key, "family_cargo", uuid, InventoryWriteChannel.OrderedBagKeys(source, destination), async (MySqlConnection connection, MySqlTransaction tx) =>
				{
					bool flag = !(await Trigger.RunOnMainThreadAsync(() => Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player2) && player2.GetUUID() == uuid && player2.GetSessionData() == session && player2.GetCharacterData() == character && session.DeathData.DeathEpoch == deathEpoch && player2.GetOrganizationData() == family && family.WarehouseSlot == warehouseSlot && FamilyWarehouses.AtCargo(player2) && FractionCraftLogistics.TryVehicle(player2, out ExtVehicle vehicle2, out string dataId2, out int _) && (object)vehicle2 == vehicle && dataId2 == truck && vehicle2.NumberPlate == plate, ct, "Transfer", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\FamilyWarehouseCargo.cs", 161).ConfigureAwait(continueOnCapturedContext: false));
					if (!flag)
					{
						flag = !(await FamilyWarehouses.OwnsSlotAsync(connection, tx, family.Id, warehouseSlot).ConfigureAwait(continueOnCapturedContext: false));
					}
					if (flag)
					{
						return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:access_denied");
					}
					await SqlTransactionTables.RequireInnoDbAsync(connection, tx, ct, "organizations", "items_data", "economy_ops", "economy_effects").ConfigureAwait(continueOnCapturedContext: false);
					List<ItemLedger.SlotSnap> rows = await ItemLedger.LoadSlotsForUpdateAsync(connection, tx, source, sourceLocation).ConfigureAwait(continueOnCapturedContext: false);
					HashSet<int> usable = await MaterialCargoStore.UsableSqlIdsAsync(rows, playerId, generation, uuid).ConfigureAwait(continueOnCapturedContext: false);
					ItemLedger.SlotSnap row = rows.FirstOrDefault((ItemLedger.SlotSnap slotSnap) => slotSnap.AutoId == sqlId && !slotSnap.RamOnly && usable.Contains(slotSnap.AutoId) && slotSnap.Count >= count);
					if (row == null)
					{
						return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:stale_slot");
					}
					if (MaterialSupplyRules.IsCargo((ItemId)row.ItemId))
					{
						return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:access_denied");
					}
					CraftProductCrates.Contents contents = CraftProductCrates.Read((ItemId)row.ItemId, row.Data);
					if (!(await Trigger.RunOnMainThreadAsync(() => Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player2) && player2.GetUUID() == uuid && GunStockAccessService.CanTakeItemId(player2, family, player2.GetOrganizationMemberData()?.Rank ?? 0, (ItemId)(((int?)contents?.Item) ?? ((int)row.ItemId))), ct, "Transfer", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\FamilyWarehouseCargo.cs", 177).ConfigureAwait(continueOnCapturedContext: false)) || (contents != null && !CraftProductCrates.CanStore(contents, -family.Id)))
					{
						return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:access_denied");
					}
					List<ItemLedger.SlotSnap> targets = await ItemLedger.LoadSlotsForUpdateAsync(connection, tx, destination, destinationLocation, includeInvalidSlots: true).ConfigureAwait(continueOnCapturedContext: false);
					if (await FamilyWarehouses.WeightAsync(connection, tx, targets).ConfigureAwait(continueOnCapturedContext: false) + await FamilyWarehouses.WeightAsync(connection, tx, new ItemLedger.SlotSnap[1]
					{
						new ItemLedger.SlotSnap
						{
							AutoId = row.AutoId,
							ItemId = row.ItemId,
							Count = count,
							Data = row.Data
						}
					}).ConfigureAwait(continueOnCapturedContext: false) > capacity)
					{
						return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:stock_full");
					}
					int stack = NeptuneEvo.Chars.Repository.ItemsInfo.GetValueOrDefault((ItemId)row.ItemId)?.Stack ?? 1;
					HashSet<int> targetUsable = await MaterialCargoStore.UsableSqlIdsAsync(targets, playerId, generation, uuid).ConfigureAwait(continueOnCapturedContext: false);
					short num = targets.FirstOrDefault((ItemLedger.SlotSnap item) => targetUsable.Contains(item.AutoId) && !item.RamOnly && item.ItemId == row.ItemId && item.Data == row.Data && item.Count + count <= stack && item.SlotId >= 0 && item.SlotId < maxSlots2)?.SlotId ?? (-1);
					short slot = 0;
					while (num < 0 && slot < maxSlots2)
					{
						if (!targets.Any((ItemLedger.SlotSnap item) => item.SlotId == slot && item.ItemId != 0))
						{
							num = slot;
						}
						slot++;
					}
					if (num < 0)
					{
						return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:no_free_slot");
					}
					ItemLedger.LedgerResult moved = await ItemLedger.MoveAtomicAsync(connection, tx, source, sourceLocation, row.SlotId, count, destination, destinationLocation, num, maxSlots2, stack: true, (unload && MaterialSupplyRules.RequestId(row.Data) > 0) ? "" : row.Data).ConfigureAwait(continueOnCapturedContext: false);
					if (moved.Ok & unload)
					{
						await SupplyDeliveryLedger.CreditAsync(connection, tx, row.Data ?? "", count * MaterialSupplyRules.Units((ItemId)row.ItemId, row.Data), -family.Id).ConfigureAwait(continueOnCapturedContext: false);
					}
					return (Snaps: moved.Snaps, ResultJson: moved.Ok ? null : ("fail:" + moved.FailReason));
				}, null, recordOperation: true, projectViaOutbox: true).ConfigureAwait(continueOnCapturedContext: false);
				if (result.Ok)
				{
					await InventoryDomainService.ApplyLocalProjectionAsync(result.Snaps).ConfigureAwait(continueOnCapturedContext: false);
				}
				if (!result.Ok && !FractionCraftService.IsTerminalFailure(result.Error))
				{
					return false;
				}
				Pending.TryRemove(truck, out var _);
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
						Open(player2, unload, result: true, result.Ok, result.Ok ? "Груз перенесён." : "Недостаточно места, груз изменился или нет доступа.");
						ExtPlayer player3 = player2;
						int type = ((!result.Ok) ? 1 : 2);
						string msg = ((!result.Ok) ? ((result.Error == "stock_full" || result.Error == "no_free_slot") ? "Недостаточно места для груза." : "Груз изменился или нет доступа. Откройте меню повторно.") : (unload ? "Груз выгружен на склад." : "Груз загружен в машину."));
						Notify.Send(player3, (NotifyType)type, NotifyPosition.BottomCenter, msg, 4000);
					}
				}, ct, "Transfer", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\FamilyWarehouseCargo.cs", 202).ConfigureAwait(continueOnCapturedContext: false);
				return true;
			}
		}, new DurableWorkOptions
		{
			OwnerUuid = uuid,
			MaxAttempts = int.MaxValue
		});
	}
}
