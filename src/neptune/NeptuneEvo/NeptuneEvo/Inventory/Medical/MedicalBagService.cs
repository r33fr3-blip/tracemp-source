using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MySqlConnector;
using NeptuneEvo.Character;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Inventory.Medical;

public static class MedicalBagService
{
	public const string Location = "container";

	public const int Capacity = 8;

	public const int OtherType = 16;

	public static bool IsContainer(string? dataId)
	{
		if (dataId != null && dataId.StartsWith("container_", StringComparison.Ordinal))
		{
			if (NeptuneEvo.Chars.Repository.ItemsData.TryGetRaw(dataId, out ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>> value) && value != null)
			{
				return !value.ContainsKey("CarKey");
			}
			return true;
		}
		return false;
	}

	private static int ContainerId(string dataId)
	{
		if (!dataId.StartsWith("container_", StringComparison.Ordinal) || !int.TryParse(dataId.Substring(10), out var result) || result <= 0)
		{
			return 0;
		}
		return result;
	}

	private static List<InventoryItemData> OwnedBags(ExtPlayer player)
	{
		int num = player.GetCharacterData()?.UUID ?? 0;
		SessionData session = player.GetSessionData();
		if (num <= 0 || session == null || session.LookingStats || !NeptuneEvo.Chars.Repository.ItemsData.TryGetRaw($"char_{num}", out ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>> value) || value == null || !value.TryGetValue("inventory", out var value2))
		{
			return new List<InventoryItemData>();
		}
		return value2.Values.Where((InventoryItemData item) =>
		{
			if (item != null && item.ItemId == ItemId.MedicalBag && item.SqlId > 0 && item.Count == 1 && !item.Locked)
			{
				ItemsTrade? itemsTrade = session.ItemsTrade;
				if (itemsTrade == null)
				{
					return true;
				}
				return !itemsTrade.IsSqlReserved(item.SqlId);
			}
			return false;
		}).ToList();
	}

	public static async Task<bool> PrepareOwnedBagsAsync(ExtPlayer player)
	{
		int[] array = await Trigger.RunOnMainThreadAsync(() => (from item in OwnedBags(player)
			select item.SqlId).ToArray(), "PrepareOwnedBagsAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Medical\\MedicalBagService.cs", 47).ConfigureAwait(continueOnCapturedContext: false);
		foreach (int num2 in array)
		{
			string dataId = $"container_{num2}";
			if (!(await LocationHydrationFlight.EnsureAsync(dataId, () => NeptuneEvo.Chars.Repository.TryEnsureLoaded(dataId)).ConfigureAwait(continueOnCapturedContext: false)))
			{
				return false;
			}
		}
		return true;
	}

	public static bool CanAccessOwnedMedicalLocation(ExtPlayer player, string dataId, string sqlLocation, int sqlId)
	{
		int num = player.GetCharacterData()?.UUID ?? 0;
		if (num > 0)
		{
			SessionData? sessionData = player.GetSessionData();
			if (sessionData != null && !sessionData.LookingStats && sqlId > 0)
			{
				if (dataId == $"char_{num}" && (sqlLocation == "inventory" || sqlLocation == "fastSlots"))
				{
					if (NeptuneEvo.Chars.Repository.ItemsData.TryGetRaw(dataId, out ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>> value) && value != null && value.TryGetValue(sqlLocation, out var value2))
					{
						return value2.Values.Any((InventoryItemData item) =>
						{
							if (item.SqlId == sqlId && !item.Locked)
							{
								SessionData? sessionData2 = player.GetSessionData();
								if (sessionData2 == null)
								{
									return true;
								}
								return sessionData2.ItemsTrade?.IsSqlReserved(item.SqlId) != true;
							}
							return false;
						});
					}
					return false;
				}
				if (sqlLocation != "container" || !OwnedBags(player).Any((InventoryItemData item) => item.SqlId == ContainerId(dataId)))
				{
					return false;
				}
				if (NeptuneEvo.Chars.Repository.ItemsData.TryGetRaw(dataId, out ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>> value3) && value3 != null && value3.TryGetValue("container", out var value4))
				{
					return value4.Values.Any((InventoryItemData item) =>
					{
						if (item.SqlId == sqlId && !item.Locked)
						{
							SessionData? sessionData2 = player.GetSessionData();
							if (sessionData2 == null)
							{
								return true;
							}
							return sessionData2.ItemsTrade?.IsSqlReserved(item.SqlId) != true;
						}
						return false;
					});
				}
				return false;
			}
		}
		return false;
	}

	public static bool CanOpen(ExtPlayer player, string dataId)
	{
		return OwnedBags(player).Any((InventoryItemData item) => item.SqlId == ContainerId(dataId));
	}

	public static bool TryResolveOwnedMedicalItem(ExtPlayer player, ItemId itemId, out ItemStruct item, out string dataId, out string location)
	{
		item = new ItemStruct(null, -1, null);
		dataId = "";
		location = "";
		int num = player.GetCharacterData()?.UUID ?? 0;
		if (num > 0)
		{
			SessionData? sessionData = player.GetSessionData();
			if (sessionData != null && !sessionData.LookingStats)
			{
				List<(string, string)> list = new List<(string, string)>
				{
					($"char_{num}", "inventory"),
					($"char_{num}", "fastSlots")
				};
				if (NeptuneEvo.Chars.Repository.ItemsInfo.TryGetValue(itemId, out ItemsInfo value) && value.CanMedicalBag == true)
				{
					list.AddRange(from bag in OwnedBags(player)
						select ($"container_{bag.SqlId}", Location: "container"));
				}
				foreach (var item2 in list)
				{
					if (!NeptuneEvo.Chars.Repository.ItemsData.TryGetRaw(item2.Item1, out ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>> value2) || value2 == null || !value2.TryGetValue(item2.Item2, out var value3))
					{
						continue;
					}
					foreach (KeyValuePair<int, InventoryItemData> item3 in value3.OrderBy((KeyValuePair<int, InventoryItemData> pair) => pair.Key))
					{
						InventoryItemData value4 = item3.Value;
						if (value4.ItemId == itemId && value4.SqlId > 0 && value4.Count > 0 && !value4.Locked)
						{
							SessionData? sessionData2 = player.GetSessionData();
							if (sessionData2 == null || sessionData2.ItemsTrade?.IsSqlReserved(value4.SqlId) != true)
							{
								dataId = item2.Item1;
								location = item2.Item2;
								item = new ItemStruct(location, item3.Key, new InventoryItemData(value4.SqlId, value4.ItemId, value4.Count, value4.Data, item3.Key)
								{
									Price = value4.Price,
									LedgerRowVersion = value4.LedgerRowVersion
								});
								return true;
							}
						}
					}
				}
				return false;
			}
		}
		return false;
	}

	public static async Task<bool> TryOpenAsync(ExtPlayer player, string uiLocation, int index, InventoryItemData item)
	{
		if (item.ItemId != ItemId.MedicalBag || uiLocation != "inventory")
		{
			return false;
		}
		bool result;
		try
		{
			(int Uuid, int Generation) identity = await Trigger.RunOnMainThreadAsync(() => (Uuid: player.GetCharacterData()?.UUID ?? 0, Generation: player.GetSessionData()?.SessionGeneration ?? 0), "TryOpenAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Medical\\MedicalBagService.cs", 117).ConfigureAwait(continueOnCapturedContext: false);
			string dataId = $"container_{item.SqlId}";
			bool flag = !(await Trigger.RunOnMainThreadAsync(() => CanOpen(player, dataId), "TryOpenAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Medical\\MedicalBagService.cs", 121).ConfigureAwait(continueOnCapturedContext: false));
			if (!flag)
			{
				flag = !(await LocationHydrationFlight.EnsureAsync(dataId, () => NeptuneEvo.Chars.Repository.TryEnsureLoaded(dataId)).ConfigureAwait(continueOnCapturedContext: false));
			}
			if (flag)
			{
				result = true;
			}
			else
			{
				await Trigger.RunOnMainThreadAsync(() =>
				{
					if (player.GetCharacterData()?.UUID == identity.Uuid && player.GetSessionData()?.SessionGeneration == identity.Generation && CanOpen(player, dataId) && NeptuneEvo.Chars.Repository.GetItemData(player, "inventory", index).SqlId == item.SqlId)
					{
						if (player.GetSessionData()?.InventoryOtherLocationName == dataId)
						{
							NeptuneEvo.Chars.Repository.OtherClose(player);
						}
						else
						{
							NeptuneEvo.Chars.Repository.LoadOtherItemsData(player, "container", item.SqlId.ToString(), 16, 8, $"{630}_{item.SqlId}");
						}
					}
				}, "TryOpenAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Medical\\MedicalBagService.cs", 124).ConfigureAwait(continueOnCapturedContext: false);
				result = true;
			}
		}
		finally
		{
			await Trigger.RunOnMainThreadAsync(() =>
			{
				if (player.IsCharacterData())
				{
					ClientEvents.client_inventory_UpdateSlot(player, "inventory", index, JsonConvert.SerializeObject(NeptuneEvo.Chars.Repository.GetItemData(player, "inventory", index)), false);
				}
			}, "TryOpenAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Medical\\MedicalBagService.cs", 140).ConfigureAwait(continueOnCapturedContext: false);
		}
		return result;
	}

	public static IReadOnlyList<string> GetMutationBagKeys(ExtPlayer player, string dataIdA, InventoryItemData itemA, string dataIdB, InventoryItemData itemB)
	{
		List<string> list = new List<string> { dataIdA, dataIdB };
		if (IsContainer(dataIdA) || IsContainer(dataIdB) || itemA.ItemId == ItemId.MedicalBag || itemB.ItemId == ItemId.MedicalBag)
		{
			list.Add($"char_{player.GetCharacterData()?.UUID ?? 0}");
			if (itemA.ItemId == ItemId.MedicalBag)
			{
				list.Add($"container_{itemA.SqlId}");
			}
			if (itemB.ItemId == ItemId.MedicalBag)
			{
				list.Add($"container_{itemB.SqlId}");
			}
		}
		return InventoryWriteChannel.OrderedBagKeys(list.ToArray());
	}

	public static async Task<bool> ValidateOwnedContainerAsync(MySqlConnection connection, MySqlTransaction tx, int uuid, string dataId)
	{
		if (!IsContainer(dataId))
		{
			return true;
		}
		ItemLedger.SlotSnap slotSnap = await ReadRowAsync(connection, tx, ContainerId(dataId)).ConfigureAwait(continueOnCapturedContext: false);
		if (slotSnap != null && slotSnap.ItemId != 630)
		{
			return true;
		}
		return uuid > 0 && slotSnap != null && slotSnap.ItemId == 630 && slotSnap.Count == 1 && slotSnap.DataId == $"char_{uuid}" && slotSnap.Location == "inventory" && !IsLocked(slotSnap);
	}

	private static bool IsLocked(ItemLedger.SlotSnap row)
	{
		if (NeptuneEvo.Chars.Repository.ItemsData.TryGetRaw(row.DataId, out ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>> value) && value != null && value.TryGetValue(row.Location, out var value2))
		{
			return value2.Values.Any((InventoryItemData item) => item.SqlId == row.AutoId && item.Locked);
		}
		return false;
	}

	private static async Task<ItemLedger.SlotSnap?> ReadRowAsync(MySqlConnection connection, MySqlTransaction tx, int sqlId)
	{
		if (sqlId <= 0)
		{
			return null;
		}
		ItemLedger.SlotSnap result;
		await using (MySqlCommand command = new MySqlCommand("SELECT `item_id`,`item_count`,`data_id`,`location` FROM `items_data` WHERE `auto_id`=@id FOR UPDATE", connection, tx))
		{
			command.Parameters.AddWithValue("@id", sqlId);
			ItemLedger.SlotSnap slotSnap;
			await using (MySqlDataReader reader = await command.ExecuteReaderAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
			{
				slotSnap = ((await reader.ReadAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false)) ? new ItemLedger.SlotSnap
				{
					AutoId = sqlId,
					ItemId = (short)((!reader.IsDBNull(0)) ? reader.GetInt16(0) : 0),
					Count = ((!reader.IsDBNull(1)) ? reader.GetInt32(1) : 0),
					DataId = (reader.IsDBNull(2) ? "" : reader.GetString(2)),
					Location = (reader.IsDBNull(3) ? "" : reader.GetString(3))
				} : null);
			}
			result = slotSnap;
		}
		return result;
	}

	private static async Task<bool> HasContentsAsync(MySqlConnection connection, MySqlTransaction tx, int bagId)
	{
		return (await ItemLedger.LoadSlotsForUpdateAsync(connection, tx, $"container_{bagId}", "container", includeInvalidSlots: true, includeRamOccupancy: false).ConfigureAwait(continueOnCapturedContext: false)).Any((ItemLedger.SlotSnap row) => row.ItemId != 0 && row.Count > 0);
	}

	private static async Task<bool> HasProtectedBackpackContentsAsync(MySqlConnection connection, MySqlTransaction tx, int bagId, bool groundTarget = false)
	{
		foreach (ItemLedger.SlotSnap row in await ItemLedger.LoadSlotsForUpdateAsync(connection, tx, $"backpack_{bagId}", "backpack", includeInvalidSlots: true, includeRamOccupancy: false).ConfigureAwait(continueOnCapturedContext: false))
		{
			bool flag = row.ItemId == 630;
			if (flag)
			{
				flag = await HasContentsAsync(connection, tx, row.AutoId).ConfigureAwait(continueOnCapturedContext: false);
			}
			if (flag)
			{
				return true;
			}
			if (groundTarget && NeptuneEvo.Chars.Repository.ItemsInfo.TryGetValue((ItemId)row.ItemId, out ItemsInfo value) && (value.DropOnDeath == false || value.DropOnLogout == false))
			{
				return true;
			}
		}
		return false;
	}

	private static async Task<string?> PersonalOwnerAsync(MySqlConnection connection, MySqlTransaction tx, string dataId, string location, bool allowFastSlots = false)
	{
		if (dataId.StartsWith("char_", StringComparison.Ordinal) && (location == "inventory" || (allowFastSlots && location == "fastSlots")))
		{
			return dataId;
		}
		if (!dataId.StartsWith("backpack_", StringComparison.Ordinal) || location != "backpack" || !int.TryParse(dataId.Substring(9), out var result))
		{
			return null;
		}
		ItemLedger.SlotSnap slotSnap = await ReadRowAsync(connection, tx, result).ConfigureAwait(continueOnCapturedContext: false);
		return (slotSnap != null && slotSnap.ItemId == -5 && slotSnap.Location == "accessories" && slotSnap.DataId.StartsWith("char_", StringComparison.Ordinal)) ? slotSnap.DataId : null;
	}

	public static void ValidateDestination(ItemId itemId, string location)
	{
		if (NeptuneEvo.Chars.Repository.ItemsInfo.TryGetValue(itemId, out ItemsInfo value))
		{
			if (location == "fastSlots" && value.CanQuickSlot == false)
			{
				throw new InventoryPlanFailedException("item_not_quick_slot", "item_not_quick_slot");
			}
			if (location == "container" && value.CanMedicalBag != true)
			{
				throw new InventoryPlanFailedException("medical_bag_item", "medical_bag_item");
			}
		}
	}

	public static async Task ValidateRelocationAsync(MySqlConnection connection, MySqlTransaction tx, ItemLedger.SlotSnap row, string dataId, string location, short slotId, bool allowTradeReservation = false)
	{
		if (slotId >= 0)
		{
			ValidateDestination((ItemId)row.ItemId, location);
		}
		bool flag = row.ItemId == -5;
		if (flag)
		{
			flag = await HasProtectedBackpackContentsAsync(connection, tx, row.AutoId, location == "ground").ConfigureAwait(continueOnCapturedContext: false);
		}
		if (flag)
		{
			string text = ((!row.DataId.StartsWith("char_", StringComparison.Ordinal)) ? (await PersonalOwnerAsync(connection, tx, row.DataId, row.Location).ConfigureAwait(continueOnCapturedContext: false)) : row.DataId);
			string text2 = text;
			if (text2 == null || dataId != text2 || (location != "inventory" && location != "accessories"))
			{
				throw new InventoryPlanFailedException("medical_bag_not_empty", "medical_bag_not_empty");
			}
		}
		if (row.ItemId != 630 && row.Location != "container" && location != "container")
		{
			return;
		}
		if (row.ItemId == 630)
		{
			if (IsLocked(row) && !allowTradeReservation)
			{
				throw new InventoryPlanFailedException("medical_bag_locked", "medical_bag_locked");
			}
			if (await HasContentsAsync(connection, tx, row.AutoId).ConfigureAwait(continueOnCapturedContext: false))
			{
				string text3 = await PersonalOwnerAsync(connection, tx, row.DataId, row.Location).ConfigureAwait(continueOnCapturedContext: false);
				flag = text3 == null;
				if (!flag)
				{
					string text4 = text3;
					flag = text4 != await PersonalOwnerAsync(connection, tx, dataId, location).ConfigureAwait(continueOnCapturedContext: false);
				}
				if (flag)
				{
					throw new InventoryPlanFailedException("medical_bag_not_empty", "medical_bag_not_empty");
				}
			}
		}
		if (row.Location == "container" && row.DataId != dataId)
		{
			ItemLedger.SlotSnap bag = await ReadRowAsync(connection, tx, ContainerId(row.DataId)).ConfigureAwait(continueOnCapturedContext: false);
			string text = ((bag != null) ? (await PersonalOwnerAsync(connection, tx, bag.DataId, bag.Location).ConfigureAwait(continueOnCapturedContext: false)) : null);
			string text4 = text;
			string text5;
			if (location == "container")
			{
				ItemLedger.SlotSnap slotSnap = await ReadRowAsync(connection, tx, ContainerId(dataId)).ConfigureAwait(continueOnCapturedContext: false);
				text = ((slotSnap != null) ? (await PersonalOwnerAsync(connection, tx, slotSnap.DataId, slotSnap.Location).ConfigureAwait(continueOnCapturedContext: false)) : null);
				text5 = text;
			}
			else
			{
				text5 = await PersonalOwnerAsync(connection, tx, dataId, location, allowFastSlots: true).ConfigureAwait(continueOnCapturedContext: false);
			}
			if (text4 == null || text4 != text5 || bag == null || IsLocked(bag))
			{
				throw new InventoryPlanFailedException("medical_bag_owner", "medical_bag_owner");
			}
		}
		await ValidateInsertionAsync(connection, tx, dataId, location, slotId, (ItemId)row.ItemId, row.AutoId, slotId <= -32000).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static async Task ValidateInsertionAsync(MySqlConnection connection, MySqlTransaction tx, string dataId, string location, short slotId, ItemId itemId, int excludedSqlId = 0, bool allowTemporarySlot = false)
	{
		if (!allowTemporarySlot)
		{
			ValidateDestination(itemId, location);
		}
		if (location != "container")
		{
			return;
		}
		if (ContainerId(dataId) <= 0 || !NeptuneEvo.Chars.Repository.ItemsInfo.TryGetValue(itemId, out ItemsInfo info) || info.CanMedicalBag != true || (!allowTemporarySlot && (slotId < 0 || slotId >= 8)))
		{
			throw new InventoryPlanFailedException("medical_bag_item", "medical_bag_item");
		}
		await ValidateContainerOwnerAsync(connection, tx, dataId, location).ConfigureAwait(continueOnCapturedContext: false);
		if (allowTemporarySlot)
		{
			return;
		}
		List<ItemLedger.SlotSnap> list = await ItemLedger.LoadSlotsForUpdateAsync(connection, tx, dataId, location, includeInvalidSlots: true, includeRamOccupancy: false).ConfigureAwait(continueOnCapturedContext: false);
		int num = Math.Max(1, info.Width ?? 1) * Math.Max(1, info.Height ?? 1);
		foreach (ItemLedger.SlotSnap item in list)
		{
			if (item.AutoId != excludedSqlId && item.ItemId != 0 && item.Count > 0 && item.SlotId != -32000)
			{
				if (!NeptuneEvo.Chars.Repository.ItemsInfo.TryGetValue((ItemId)item.ItemId, out ItemsInfo value) || value.CanMedicalBag != true)
				{
					throw new InventoryPlanFailedException("medical_bag_item", "medical_bag_item");
				}
				num += Math.Max(1, value.Width ?? 1) * Math.Max(1, value.Height ?? 1);
			}
		}
		if (num <= 8)
		{
			return;
		}
		throw new InventoryPlanFailedException("medical_bag_full", "medical_bag_full");
	}

	public static async Task ValidateContainerOwnerAsync(MySqlConnection connection, MySqlTransaction tx, string dataId, string location)
	{
		if (!(location != "container"))
		{
			ItemLedger.SlotSnap slotSnap = await ReadRowAsync(connection, tx, ContainerId(dataId)).ConfigureAwait(continueOnCapturedContext: false);
			bool flag = slotSnap == null || slotSnap.ItemId != 630 || slotSnap.Count != 1 || IsLocked(slotSnap);
			if (!flag)
			{
				flag = await PersonalOwnerAsync(connection, tx, slotSnap.DataId, slotSnap.Location).ConfigureAwait(continueOnCapturedContext: false) == null;
			}
			if (flag)
			{
				throw new InventoryPlanFailedException("medical_bag_owner", "medical_bag_owner");
			}
		}
	}

	public static async Task ValidateDeletionAsync(MySqlConnection connection, MySqlTransaction tx, ItemLedger.SlotSnap row)
	{
		bool flag = row.ItemId == -5;
		if (flag)
		{
			flag = await HasProtectedBackpackContentsAsync(connection, tx, row.AutoId).ConfigureAwait(continueOnCapturedContext: false);
		}
		if (flag)
		{
			throw new InventoryPlanFailedException("medical_bag_not_empty", "medical_bag_not_empty");
		}
		flag = row.ItemId == 630;
		if (flag)
		{
			bool flag2 = IsLocked(row);
			if (!flag2)
			{
				flag2 = await HasContentsAsync(connection, tx, row.AutoId).ConfigureAwait(continueOnCapturedContext: false);
			}
			flag = flag2;
		}
		if (flag)
		{
			throw new InventoryPlanFailedException("medical_bag_not_empty", "medical_bag_not_empty");
		}
	}

	public static async Task ValidatePurgeAsync(MySqlConnection connection, MySqlTransaction tx, string dataId, IEnumerable<ItemLedger.MutationSnap> rows, HashSet<string>? visited = null)
	{
		if (visited == null)
		{
			visited = new HashSet<string>(StringComparer.Ordinal);
		}
		if (!visited.Add(dataId))
		{
			throw new InventoryPlanFailedException("inventory_container_cycle", "inventory_container_cycle");
		}
		foreach (ItemLedger.MutationSnap row in rows)
		{
			if (row.Location == "container")
			{
				throw new InventoryPlanFailedException("medical_bag_contents_protected", "medical_bag_contents_protected");
			}
			if (row.ItemId == 630)
			{
				await ValidateDeletionAsync(connection, tx, new ItemLedger.SlotSnap
				{
					AutoId = row.AutoId,
					ItemId = row.ItemId,
					DataId = row.DataId,
					Location = row.Location
				}).ConfigureAwait(continueOnCapturedContext: false);
			}
			if (row.ItemId == -5)
			{
				string backpackId = $"backpack_{row.AutoId}";
				await ValidatePurgeAsync(connection, tx, backpackId, (await ItemLedger.LoadSlotsForUpdateAsync(connection, tx, backpackId, "backpack", includeInvalidSlots: true, includeRamOccupancy: false).ConfigureAwait(continueOnCapturedContext: false)).Select((ItemLedger.SlotSnap item) => new ItemLedger.MutationSnap
				{
					AutoId = item.AutoId,
					ItemId = item.ItemId,
					DataId = item.DataId,
					Location = item.Location
				}), visited).ConfigureAwait(continueOnCapturedContext: false);
			}
		}
	}
}
