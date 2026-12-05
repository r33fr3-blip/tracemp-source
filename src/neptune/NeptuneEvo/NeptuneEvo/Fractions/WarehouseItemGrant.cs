using System;
using System.Collections.Generic;
using System.Threading;
using Localization;
using MySqlConnector;
using NeptuneEvo.Anticheat;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.Fractions.Crafting;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Table.Stock;
using Redage.SDK;

namespace NeptuneEvo.Fractions;

internal static class WarehouseItemGrant
{
	private static readonly HashSet<int> Pending = new HashSet<int>();

	private static readonly nLog Log = new nLog("WarehouseItemGrant");

	public static void ReturnArmor(ExtPlayer player, FractionData stock, Action? onSuccess = null)
	{
		ItemStruct itemStruct = NeptuneEvo.Chars.Repository.isItemAnyBodyArmor(player, "inventory");
		if (itemStruct?.Item == null)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouHaveNoBronik), 3000);
			return;
		}
		SessionData session = player.GetSessionData();
		CharacterData character = player.GetCharacterData();
		if (session == null || character == null || itemStruct?.Item == null || itemStruct.Item.SqlId <= 0 || itemStruct.Item.Locked || !GunStockAccessService.IsGunStockOpen(stock) || !CraftingManager.CanAccessCraftStock(player, stock) || !CraftingManager.IsAtWarehouseStock(player, stock.Id))
		{
			return;
		}
		int uuid = character.UUID;
		if (!Pending.Add(uuid))
		{
			return;
		}
		int generation = session.SessionGeneration;
		int deathEpoch = session.DeathData.DeathEpoch;
		int playerId = player.Value;
		int expectedId = itemStruct.Item.SqlId;
		string location = itemStruct.Location;
		int slot = itemStruct.Index;
		string characterId = $"char_{uuid}";
		string warehouseId = $"Fraction_{stock.Id}";
		string key = $"warehouse:armor_return:{uuid}:{Guid.NewGuid():N}";
		bool finalized = false;
		EconomyGrants.ScheduleCharacterCredit(key, async (CancellationToken ct) =>
		{
			using (SqlExecutionScope.Enter(ct))
			{
				if (!(await LocationHydrationFlight.EnsureAsync(warehouseId, () => NeptuneEvo.Chars.Repository.TryEnsureLoaded(warehouseId)).ConfigureAwait(continueOnCapturedContext: false)))
				{
					return false;
				}
				InventoryDomainService.ExecuteResult result = await InventoryDomainService.ExecuteAsync(key, "warehouse_armor_return", uuid, InventoryWriteChannel.OrderedBagKeys(characterId, warehouseId), async (MySqlConnection connection, MySqlTransaction tx) =>
				{
					string updatedData = null;
					if (!(await Trigger.RunOnMainThreadAsync(() =>
					{
						if (!Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player2) || player2.GetUUID() != uuid || player2.GetSessionData() != session || player2.GetCharacterData() != character || session.DeathData.DeathEpoch != deathEpoch || session.DeathData.InDeath || session.CuffedData.Cuffed || player2.GetFractionData() != stock || !GunStockAccessService.IsGunStockOpen(stock) || !CraftingManager.CanAccessCraftStock(player2, stock) || !CraftingManager.IsAtWarehouseStock(player2, stock.Id))
						{
							return false;
						}
						InventoryItemData itemData = NeptuneEvo.Chars.Repository.GetItemData(player2, location, slot);
						if (itemData.SqlId != expectedId || itemData.Locked || !BodyArmorCatalog.IsBodyArmor(itemData.ItemId))
						{
							return false;
						}
						if (location == "accessories")
						{
							updatedData = BodyArmorSerial.DataWithArmorHpLeavingBodyArmorSlot(itemData.Data ?? "", NeptuneEvo.Chars.Repository.ResolveEquippedBodyArmorHp(player2), BodyArmorCatalog.GetMaxArmor(itemData.ItemId));
						}
						return true;
					}, ct, "ReturnArmor", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\WarehouseItemGrant.cs", 57).ConfigureAwait(continueOnCapturedContext: false)))
					{
						return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:access_denied");
					}
					if (!(await ItemLedger.LoadSlotsForUpdateAsync(connection, tx, characterId, location).ConfigureAwait(continueOnCapturedContext: false)).Exists((ItemLedger.SlotSnap row) => !row.RamOnly && row.AutoId == expectedId && row.SlotId == slot && row.Count == 1 && BodyArmorCatalog.IsBodyArmor((ItemId)row.ItemId)))
					{
						return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:stale_slot");
					}
					List<ItemLedger.MutationSnap> list = await ItemLedger.PlaceExistingIntoBagAsync(connection, tx, expectedId, warehouseId, "Fraction", NeptuneEvo.Chars.Repository.InventoryMaxSlots["Fraction"], stack: false, updatedData, updatedData != null).ConfigureAwait(continueOnCapturedContext: false);
					return (Snaps: list ?? new List<ItemLedger.MutationSnap>(), ResultJson: (list == null) ? "fail:no_free_slot" : null);
				}, null, recordOperation: true, projectViaOutbox: true).ConfigureAwait(continueOnCapturedContext: false);
				if (!result.Ok && !FractionCraftService.IsTerminalFailure(result.Error))
				{
					return false;
				}
				if (result.Ok)
				{
					await InventoryDomainService.ApplyLocalProjectionAsync(result.Snaps).ConfigureAwait(continueOnCapturedContext: false);
				}
				await Trigger.RunOnMainThreadAsync(() =>
				{
					if (!finalized)
					{
						finalized = true;
						Pending.Remove(uuid);
						if (Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player2) && player2.GetUUID() == uuid && player2.GetCharacterData() == character)
						{
							if (result.Ok && location == "accessories" && !BodyArmorCatalog.IsBodyArmor(NeptuneEvo.Chars.Repository.GetItemData(player2, "accessories", 7).ItemId))
							{
								session.ArmorHealth = -1;
								AnticheatTac.SetPlayerArmor(player2, 0);
								ClothesComponents.SetSpecialClothes(player2, 9, 0, 0);
								ClothesComponents.UpdateClothes(player2);
							}
							NeptuneEvo.Chars.Repository.ResyncOpenInventoryUi(player2);
							Notify.Send(player2, (!result.Ok) ? NotifyType.Error : NotifyType.Success, NotifyPosition.BottomCenter, result.Ok ? "Бронежилет возвращён на склад." : "Не удалось вернуть бронежилет. Проверьте доступ и место на складе.", 4000);
							if (result.Ok)
							{
								onSuccess?.Invoke();
							}
						}
					}
				}, "ReturnArmor", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\WarehouseItemGrant.cs", 80).ConfigureAwait(continueOnCapturedContext: false);
				return true;
			}
		}, new DurableWorkOptions
		{
			OwnerUuid = uuid,
			MaxAttempts = int.MaxValue
		});
	}

	public static void DepositMedicKit(ExtPlayer player, FractionData stock, string location, short slot, int expectedSqlId, Action onSuccess)
	{
		if (FractionCraftService.IsMajesticFraction(stock.Id))
		{
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Готовые аптечки остаются предметами. На склад принимаются медицинские материалы.", 4000);
			return;
		}
		int uuid = player.GetUUID();
		int generation = player.GetSessionData()?.SessionGeneration ?? 0;
		int playerId = player.Value;
		if (uuid <= 0 || expectedSqlId <= 0 || !Pending.Add(uuid))
		{
			return;
		}
		string key = $"warehouse:deposit:{uuid}:{Guid.NewGuid():N}";
		bool finalized = false;
		EconomyGrants.ScheduleCharacterCredit(key, async (CancellationToken ct) =>
		{
			InventoryDomainService.ExecuteResult result = await InventoryDomainService.ExecuteAsync(key, "warehouse_deposit", uuid, InventoryWriteChannel.OrderedBagKeys($"char_{uuid}"), async (MySqlConnection connection, MySqlTransaction tx) =>
			{
				if (!(await ItemLedger.LoadSlotsForUpdateAsync(connection, tx, $"char_{uuid}", location).ConfigureAwait(continueOnCapturedContext: false)).Exists((ItemLedger.SlotSnap row) => !row.RamOnly && row.SlotId == slot && row.AutoId == expectedSqlId && row.ItemId == 1 && row.Count >= 1))
				{
					return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:stale_slot");
				}
				ItemLedger.LedgerResult ledgerResult = await ItemLedger.ConsumeFromSlotAsync(connection, tx, $"char_{uuid}", location, slot, 1).ConfigureAwait(continueOnCapturedContext: false);
				return (Snaps: ledgerResult.Snaps, ResultJson: ledgerResult.Ok ? null : "fail:stale_slot");
			}, null, recordOperation: true, projectViaOutbox: true).ConfigureAwait(continueOnCapturedContext: false);
			if (!result.Ok && result.Error != "stale_slot")
			{
				return false;
			}
			if (result.Ok)
			{
				await InventoryDomainService.ApplyLocalProjectionAsync(result.Snaps).ConfigureAwait(continueOnCapturedContext: false);
			}
			await Trigger.RunOnMainThreadAsync(() =>
			{
				if (!finalized)
				{
					finalized = true;
					Pending.Remove(uuid);
					if (result.Ok)
					{
						stock.MedKits++;
						stock.UpdateLabel();
					}
					if (Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player2) && player2.GetUUID() == uuid)
					{
						NeptuneEvo.Chars.Repository.ResyncOpenInventoryUi(player2);
						if (result.Ok)
						{
							onSuccess();
						}
						else
						{
							Notify.Send(player2, NotifyType.Error, NotifyPosition.BottomCenter, "Аптечка уже перемещена. Обновите инвентарь и повторите попытку.", 3000);
						}
					}
				}
			}, "DepositMedicKit", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\WarehouseItemGrant.cs", 132).ConfigureAwait(continueOnCapturedContext: false);
			return true;
		}, new DurableWorkOptions
		{
			OwnerUuid = uuid,
			MaxAttempts = int.MaxValue
		});
	}

	public static void Start(ExtPlayer player, FractionData stock, ItemId item, string data, int materials, int kits, Action onSuccess, int count = 1)
	{
		if (FractionCraftService.IsMajesticFraction(stock.Id))
		{
			CraftingManager.StartMajesticCraft(player, stock, item, count);
			return;
		}
		int uuid = player.GetUUID();
		int generation = player.GetSessionData()?.SessionGeneration ?? 0;
		int playerId = player.Value;
		if (uuid <= 0 || count < 1 || count > 100 || materials < 0 || kits < 0 || !Pending.Add(uuid))
		{
			return;
		}
		if (stock.Materials < materials || stock.MedKits < kits)
		{
			Pending.Remove(uuid);
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, (materials > 0) ? DataName.WarehouseNoMats : DataName.WarehouseNoAptekas), 3000);
			return;
		}
		stock.Materials -= materials;
		stock.MedKits -= kits;
		stock.UpdateLabel();
		string key = $"warehouse:legacy:{uuid}:{Guid.NewGuid():N}";
		bool finalized = false;
		EconomyGrants.ScheduleCharacterCredit(key, async (CancellationToken ct) =>
		{
			using (SqlExecutionScope.Enter(ct))
			{
				InventoryDomainService.ExecuteResult result = await InventoryDomainService.ExecuteAsync(key, "warehouse_item", uuid, InventoryWriteChannel.OrderedBagKeys($"char_{uuid}"), async (MySqlConnection connection, MySqlTransaction tx) =>
				{
					ItemLedger.CommitPlanResult commitPlanResult = await ItemLedger.TryCommitPlanAsync(connection, tx, $"char_{uuid}", "inventory", item, count, data, 35, stack: true, 0, initializeFoodData: true).ConfigureAwait(continueOnCapturedContext: false);
					return (Snaps: commitPlanResult.Snaps, ResultJson: commitPlanResult.Ok ? null : ("fail:" + commitPlanResult.Reason));
				}, null, recordOperation: true, projectViaOutbox: true).ConfigureAwait(continueOnCapturedContext: false);
				if (!result.Ok && result.Error != "no_free_slot" && result.Error != "invalid_item" && result.Error != "unknown_item" && result.Error != "invalid_food_data")
				{
					Log.Write("Pending receipt=" + key + " reason=" + result.Error, nLog.Type.Warn);
					return false;
				}
				if (result.Ok)
				{
					await InventoryDomainService.ApplyLocalProjectionAsync(result.Snaps).ConfigureAwait(continueOnCapturedContext: false);
				}
				await Trigger.RunOnMainThreadAsync(() =>
				{
					if (!finalized)
					{
						finalized = true;
						Pending.Remove(uuid);
						if (!result.Ok)
						{
							stock.Materials += materials;
							stock.MedKits += kits;
							stock.UpdateLabel();
						}
						if (Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player2) && player2.GetUUID() == uuid)
						{
							NeptuneEvo.Chars.Repository.ResyncOpenInventoryUi(player2);
							if (result.Ok)
							{
								onSuccess();
							}
							else
							{
								Notify.Send(player2, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoSpaceInventory), 3000);
							}
						}
					}
				}, "Start", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\WarehouseItemGrant.cs", 192).ConfigureAwait(continueOnCapturedContext: false);
				return true;
			}
		}, new DurableWorkOptions
		{
			OwnerUuid = uuid,
			MaxAttempts = int.MaxValue
		});
	}
}
