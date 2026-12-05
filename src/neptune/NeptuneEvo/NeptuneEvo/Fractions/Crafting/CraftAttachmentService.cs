using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MySqlConnector;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Utils;
using Redage.SDK;

namespace NeptuneEvo.Fractions.Crafting;

public static class CraftAttachmentService
{
	private static readonly HashSet<int> Pending = new HashSet<int>();

	public static void OnStart()
	{
	}

	public static int GetArmorPiercing(InventoryItemData weapon)
	{
		if (!WeaponModificationCatalog.HasArmorPiercing(weapon))
		{
			return 0;
		}
		return 20;
	}

	public static int GetMaxClip(InventoryItemData weapon)
	{
		int result = ((!WeaponRepository.WeaponsClipsMax.TryGetValue(weapon.ItemId, out var value)) ? 1 : value);
		uint hash = (uint)WeaponRepository.GetHash(weapon.ItemId.ToString());
		if (WeaponComponents.WeaponsComponents.TryGetValue(hash, out wComponentsData value2) && value2.DefaultClipSize > 0)
		{
			result = value2.DefaultClipSize;
		}
		string key = $"weapon_{weapon.SqlId}";
		if (NeptuneEvo.Chars.Repository.ItemsData.TryGetValue(key, out ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>> value3) && value3 != null && value3.TryGetValue("weapon", out var value4) && value4 != null)
		{
			foreach (InventoryItemData value7 in value4.Values)
			{
				if (value7 != null && value7.Count > 0 && TryParse(value7.Data, out var weapon2, out var component) && weapon2 == hash && WeaponComponents.WeaponsComponents.TryGetValue(hash, out wComponentsData value5) && value5.Components != null && value5.Components.TryGetValue(component, out wComponentData value6) && WeaponModificationCatalog.Matches(value7.ItemId, value6) && value6.ClipSize > 0)
				{
					return value6.ClipSize;
				}
			}
		}
		return result;
	}

	private static bool TryParse(string? data, out uint weapon, out uint component)
	{
		weapon = 0u;
		component = 0u;
		string[] array = data?.Split('_');
		if (array != null && array.Length == 2 && uint.TryParse(array[0], out weapon))
		{
			return uint.TryParse(array[1], out component);
		}
		return false;
	}

	private static bool TryCategory(ItemId item, out wComponentsType type)
	{
		wComponentsType wComponentsType2;
		switch (item)
		{
		case ItemId.cClip:
			wComponentsType2 = wComponentsType.Clip;
			break;
		case ItemId.cArmorPiercingClip:
			wComponentsType2 = wComponentsType.ArmorPiercingClip;
			break;
		case ItemId.cGrip:
			wComponentsType2 = wComponentsType.Grip;
			break;
		case ItemId.cScope:
		case ItemId.HolographicSight:
			wComponentsType2 = wComponentsType.Scope;
			break;
		case ItemId.cSuppressor:
			wComponentsType2 = wComponentsType.Suppressor;
			break;
		case ItemId.cFlashlight:
			wComponentsType2 = wComponentsType.Flashlight;
			break;
		default:
			wComponentsType2 = (wComponentsType)0;
			break;
		}
		type = wComponentsType2;
		return type != 0;
	}

	private static InventoryItemData? FindWeapon(ExtPlayer player, int sqlId)
	{
		if (!NeptuneEvo.Chars.Repository.ItemsData.TryGetRaw($"char_{player.GetUUID()}", out ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>> value) || value == null)
		{
			return null;
		}
		string[] array = new string[2] { "inventory", "fastSlots" };
		foreach (string key in array)
		{
			if (!value.TryGetValue(key, out var value2))
			{
				continue;
			}
			foreach (InventoryItemData value4 in value2.Values)
			{
				if (value4.SqlId == sqlId && value4.Count == 1 && NeptuneEvo.Chars.Repository.ItemsInfo.TryGetValue(value4.ItemId, out ItemsInfo value3) && value3.functionType == newItemType.Weapons)
				{
					return value4;
				}
			}
		}
		return null;
	}

	public static async Task UseAsync(ExtPlayer player, InventoryItemData item, string location, int slot)
	{
		int uuid = player.GetUUID();
		int generation = player.GetSessionData()?.SessionGeneration ?? 0;
		int playerId = player.Value;
		int sqlId = item.SqlId;
		ItemId itemId = item.ItemId;
		string sourceData = item.Data;
		ulong sourceVersion = item.LedgerRowVersion;
		bool flag = uuid <= 0 || sqlId <= 0;
		if (!flag)
		{
			string text = location;
			bool flag2 = ((text == "inventory" || text == "fastSlots") ? true : false);
			flag = !flag2;
		}
		if (flag)
		{
			return;
		}
		bool bound = TryParse(sourceData, out var weaponHash, out var component);
		uint boundWeaponHash = weaponHash;
		int num;
		if (bound && WeaponComponents.WeaponsComponents.TryGetValue(boundWeaponHash, out wComponentsData value))
		{
			Dictionary<uint, wComponentData> components = value.Components;
			if (components != null && components.TryGetValue(component, out var value2) && value2.Price == 0)
			{
				num = (WeaponModificationCatalog.Matches(itemId, value2) ? 1 : 0);
				goto IL_01f9;
			}
		}
		num = 0;
		goto IL_01f9;
		IL_01f9:
		bool reusable = (byte)num != 0;
		string selectedWeaponBag = null;
		InventoryItemData weaponItem = await Trigger.RunOnMainThreadAsync(() =>
		{
			if (!Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player2) || player2.GetUUID() != uuid)
			{
				return (InventoryItemData)null;
			}
			SessionData sessionData = player2.GetSessionData();
			InventoryItemData itemData = NeptuneEvo.Chars.Repository.GetItemData(player2, location, slot);
			if (sessionData != null && !sessionData.DeathData.InDeath && !sessionData.CuffedData.Cuffed && itemData.SqlId == sqlId && itemData.ItemId == itemId && itemData.Count == 1 && !itemData.Locked)
			{
				ItemsTrade? itemsTrade = sessionData.ItemsTrade;
				if (itemsTrade == null || !itemsTrade.IsSqlReserved(sqlId))
				{
					InventoryItemData inventoryItemData = null;
					string? inventoryOtherLocationName = sessionData.InventoryOtherLocationName;
					if (inventoryOtherLocationName != null && inventoryOtherLocationName.StartsWith("weapon_", StringComparison.Ordinal))
					{
						selectedWeaponBag = sessionData.InventoryOtherLocationName;
						if (int.TryParse(selectedWeaponBag.Substring(7), out var result))
						{
							inventoryItemData = FindWeapon(player2, result);
						}
					}
					else if (bound)
					{
						InventoryItemData inventoryItemData2 = sessionData.ActiveWeap?.Item;
						if (inventoryItemData2 != null && (reusable || WeaponRepository.GetHash(inventoryItemData2.ItemId.ToString()) == (WeaponRepository.Hash)boundWeaponHash))
						{
							inventoryItemData = inventoryItemData2;
						}
						else
						{
							WeaponRepository.Hash hash = (WeaponRepository.Hash)weaponHash;
							if (Enum.TryParse<ItemId>(hash.ToString(), out var result2))
							{
								inventoryItemData = NeptuneEvo.Chars.Repository.isItem(player2, "inventory", result2)?.Item ?? NeptuneEvo.Chars.Repository.isItem(player2, "fastSlots", result2)?.Item;
							}
						}
					}
					else
					{
						inventoryItemData = sessionData.ActiveWeap?.Item;
					}
					if (inventoryItemData != null && inventoryItemData.SqlId > 0 && !inventoryItemData.Locked)
					{
						ItemsTrade? itemsTrade2 = sessionData.ItemsTrade;
						if (itemsTrade2 == null || !itemsTrade2.IsSqlReserved(inventoryItemData.SqlId))
						{
							return new InventoryItemData(inventoryItemData.SqlId, inventoryItemData.ItemId, inventoryItemData.Count, inventoryItemData.Data)
							{
								LedgerRowVersion = inventoryItemData.LedgerRowVersion
							};
						}
					}
					return (InventoryItemData)null;
				}
			}
			return (InventoryItemData)null;
		}, "UseAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Crafting\\CraftAttachmentService.cs", 90).ConfigureAwait(continueOnCapturedContext: false);
		string message = ((selectedWeaponBag != null) ? "Выбранное оружие несовместимо с этим обвесом." : "Возьмите в руки оружие, совместимое с этим обвесом.");
		if (weaponItem != null && weaponItem.SqlId > 0)
		{
			weaponHash = (uint)WeaponRepository.GetHash(weaponItem.ItemId.ToString());
			if (WeaponComponents.WeaponsComponents.TryGetValue(weaponHash, out wComponentsData config))
			{
				Dictionary<uint, wComponentData> components2 = config.Components;
				if (components2 != null)
				{
					wComponentsType type = (wComponentsType)0;
					if (bound && weaponHash == boundWeaponHash && components2.TryGetValue(component, out wComponentData value3) && WeaponModificationCatalog.Matches(itemId, value3))
					{
						type = value3.Type;
					}
					else if (((!bound && string.IsNullOrEmpty(sourceData)) | reusable) && TryCategory(itemId, out type))
					{
						component = (from entry in components2
							where entry.Value.Type == type && entry.Value.Item == itemId
							orderby (entry.Value.Price != 0) ? 1 : 0
							select entry.Key).FirstOrDefault();
					}
					if (type != 0 && component != 0)
					{
						if (!(await Trigger.RunOnMainThreadAsync(() => Pending.Count < 2048 && Pending.Add(sqlId), "UseAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Crafting\\CraftAttachmentService.cs", 133).ConfigureAwait(continueOnCapturedContext: false)))
						{
							return;
						}
						int weaponSqlId = weaponItem.SqlId;
						string data = $"{weaponHash}_{component}";
						string characterBag = $"char_{uuid}";
						string weaponBag = $"weapon_{weaponSqlId}";
						string receipt = $"craft_attachment:{uuid}:{Guid.NewGuid():N}";
						EconomyGrants.ScheduleCharacterCredit(receipt, async (CancellationToken ct) =>
						{
							using (SqlExecutionScope.Enter(ct))
							{
								InventoryDomainService.ExecuteResult result = await InventoryDomainService.ExecuteAsync(receipt, "craft_attachment", uuid, InventoryWriteChannel.OrderedBagKeys(characterBag, weaponBag), async (MySqlConnection connection, MySqlTransaction transaction) =>
								{
									await SqlTransactionTables.RequireInnoDbAsync(connection, transaction, SqlExecutionScope.CurrentToken, "items_data", "economy_ops", "economy_effects").ConfigureAwait(continueOnCapturedContext: false);
									if (!(await Trigger.RunOnMainThreadAsync(() =>
									{
										if (!Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player2) || player2.GetUUID() != uuid)
										{
											return false;
										}
										SessionData sessionData = player2.GetSessionData();
										InventoryItemData itemData = NeptuneEvo.Chars.Repository.GetItemData(player2, location, slot);
										InventoryItemData inventoryItemData = FindWeapon(player2, weaponSqlId);
										if (sessionData != null && !sessionData.DeathData.InDeath && !sessionData.CuffedData.Cuffed && (selectedWeaponBag == null || sessionData.InventoryOtherLocationName == selectedWeaponBag) && itemData.SqlId == sqlId && itemData.ItemId == itemId && itemData.Count == 1 && !itemData.Locked && itemData.Data == sourceData && itemData.LedgerRowVersion == sourceVersion && inventoryItemData != null && inventoryItemData.SqlId == weaponSqlId && !inventoryItemData.Locked && inventoryItemData.Data == weaponItem.Data && inventoryItemData.LedgerRowVersion == weaponItem.LedgerRowVersion)
										{
											ItemsTrade? itemsTrade = sessionData.ItemsTrade;
											if (itemsTrade == null || !itemsTrade.IsSqlReserved(sqlId))
											{
												ItemsTrade? itemsTrade2 = sessionData.ItemsTrade;
												if (itemsTrade2 == null)
												{
													return true;
												}
												return !itemsTrade2.IsSqlReserved(weaponSqlId);
											}
										}
										return false;
									}, ct, "UseAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Crafting\\CraftAttachmentService.cs", 148).ConfigureAwait(continueOnCapturedContext: false)))
									{
										return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:stale_slot");
									}
									List<ItemLedger.SlotSnap> source = await ItemLedger.LoadSlotsForUpdateAsync(connection, transaction, characterBag, location, includeInvalidSlots: false, includeRamOccupancy: false).ConfigureAwait(continueOnCapturedContext: false);
									if (!source.Exists((ItemLedger.SlotSnap row) => row.AutoId == sqlId && row.ItemId == (short)itemId && row.SlotId == slot && row.Count == 1 && row.Data == sourceData && (sourceVersion == 0L || row.RowVersion == sourceVersion)))
									{
										return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:stale_slot");
									}
									List<ItemLedger.SlotSnap> list = ((!(location == "inventory")) ? (await ItemLedger.LoadSlotsForUpdateAsync(connection, transaction, characterBag, "inventory", includeInvalidSlots: false, includeRamOccupancy: false).ConfigureAwait(continueOnCapturedContext: false)) : source);
									List<ItemLedger.SlotSnap> inventory = list;
									list = ((!(location == "fastSlots")) ? (await ItemLedger.LoadSlotsForUpdateAsync(connection, transaction, characterBag, "fastSlots", includeInvalidSlots: false, includeRamOccupancy: false).ConfigureAwait(continueOnCapturedContext: false)) : source);
									List<ItemLedger.SlotSnap> second = list;
									if (!inventory.Concat(second).Any((ItemLedger.SlotSnap row) => row.AutoId == weaponSqlId && row.ItemId == (short)weaponItem.ItemId && row.Count == 1 && row.Data == weaponItem.Data && (weaponItem.LedgerRowVersion == 0L || row.RowVersion == weaponItem.LedgerRowVersion)))
									{
										return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:weapon_missing");
									}
									if ((await ItemLedger.LoadSlotsForUpdateAsync(connection, transaction, weaponBag, "weapon", includeInvalidSlots: false, includeRamOccupancy: false).ConfigureAwait(continueOnCapturedContext: false)).Any((ItemLedger.SlotSnap row) => TryParse(row.Data, out var weapon, out var component2) && weapon == weaponHash && components2.TryGetValue(component2, out wComponentData value4) && WeaponModificationCatalog.SameSlot(value4.Type, type)))
									{
										return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:already_installed");
									}
									List<ItemLedger.MutationSnap> list2 = await ItemLedger.PlaceExistingIntoBagAsync(connection, transaction, sqlId, weaponBag, "weapon", config.Count, stack: true, data, setData: true).ConfigureAwait(continueOnCapturedContext: false);
									return (list2 != null) ? (Snaps: list2, ResultJson: null) : (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:no_space");
								}, null, recordOperation: true, projectViaOutbox: true).ConfigureAwait(continueOnCapturedContext: false);
								bool flag3 = !result.Ok;
								if (flag3)
								{
									bool flag4;
									switch (result.Error)
									{
									case "stale_slot":
									case "weapon_missing":
									case "already_installed":
									case "no_space":
										flag4 = true;
										break;
									default:
										flag4 = false;
										break;
									}
									flag3 = !flag4;
								}
								if (flag3)
								{
									return false;
								}
								if (result.Ok)
								{
									await InventoryDomainService.ApplyLocalProjectionAsync(result.Snaps).ConfigureAwait(continueOnCapturedContext: false);
								}
								string resultMessage = (result.Ok ? ("Обвес установлен на " + NeptuneEvo.Chars.Repository.ItemsInfo[weaponItem.ItemId].Name + ".") : ((result.Error == "already_installed") ? "На оружии уже установлен обвес этого типа." : "Не удалось установить обвес."));
								await Trigger.RunOnMainThreadAsync(() =>
								{
									Pending.Remove(sqlId);
									if (Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player2) && player2.GetUUID() == uuid)
									{
										if (result.Ok)
										{
											SessionData? sessionData = player2.GetSessionData();
											if (sessionData != null && sessionData.ActiveWeap?.Item?.SqlId == weaponSqlId)
											{
												WeaponComponents.Give(player2, weaponHash, weaponBag, "weapon");
											}
										}
										Notify.Send(player2, (!result.Ok) ? NotifyType.Error : NotifyType.Success, NotifyPosition.BottomCenter, resultMessage, 3000);
										NeptuneEvo.Chars.Repository.ResyncOpenInventoryUi(player2);
									}
								}, "UseAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Crafting\\CraftAttachmentService.cs", 184).ConfigureAwait(continueOnCapturedContext: false);
								return true;
							}
						}, new DurableWorkOptions
						{
							OwnerUuid = uuid,
							MaxAttempts = int.MaxValue
						});
						return;
					}
				}
			}
		}
		await Trigger.RunOnMainThreadAsync(() =>
		{
			if (Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player2) && player2.GetUUID() == uuid)
			{
				Notify.Send(player2, NotifyType.Error, NotifyPosition.BottomCenter, message, 3000);
			}
		}, "UseAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Crafting\\CraftAttachmentService.cs", 199).ConfigureAwait(continueOnCapturedContext: false);
	}
}
