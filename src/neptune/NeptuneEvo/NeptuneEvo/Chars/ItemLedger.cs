using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using MySqlConnector;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Database.Models;
using NeptuneEvo.Fractions.SupplyRequests;
using NeptuneEvo.Inventory;
using NeptuneEvo.Inventory.Consumables;
using NeptuneEvo.Inventory.Medical;
using Redage.SDK;

namespace NeptuneEvo.Chars;

public static class ItemLedger
{
	public sealed class SlotSnap
	{
		public int AutoId;

		public string DataId = "";

		public string Location = "";

		public short ItemId;

		public int Count;

		public string? Data;

		public int Price;

		public short SlotId;

		public ulong RowVersion;

		public bool RamOnly;
	}

	public sealed class MutationSnap
	{
		public int AutoId;

		public string DataId = "";

		public string Location = "";

		public short SlotId;

		public short ItemId;

		public int Count;

		public string? Data;

		public int Price;

		public ulong RowVersion;

		public bool Deleted;
	}

	public readonly struct LedgerResult
	{
		public List<MutationSnap> Snaps { get; }

		public string? FailReason { get; }

		public bool Ok => string.IsNullOrEmpty(FailReason);

		private LedgerResult(List<MutationSnap> snaps, string? failReason)
		{
			Snaps = snaps;
			FailReason = failReason;
		}

		public static LedgerResult Success(List<MutationSnap> snaps)
		{
			return new LedgerResult(snaps ?? new List<MutationSnap>(), null);
		}

		public static LedgerResult Fail(string reason)
		{
			return new LedgerResult(new List<MutationSnap>(), reason ?? "failed");
		}
	}

	public sealed class CommitPlanResult
	{
		public bool Ok;

		public string Reason = "";

		public List<MutationSnap> Snaps = new List<MutationSnap>();
	}

	public sealed class PlaceStatus
	{
		public bool Missing;
	}

	public sealed class TradeTransferLeg
	{
		public string SourceDataId = "";

		public string SourceLocation = "";

		public short SourceSlot;

		public int ExpectedSqlId;

		public int ExpectedCount;

		public string TargetDataId = "";

		public string TargetLocation = "";

		public short TargetSlot;
	}

	private static readonly nLog Log = new nLog("Chars.ItemLedger");

	public static async Task<List<SlotSnap>> LoadSlotsForUpdateAsync(MySqlConnection c, MySqlTransaction tx, string dataId, string location, bool includeInvalidSlots = false, bool includeRamOccupancy = true, bool forUpdate = true)
	{
		List<SlotSnap> list = new List<SlotSnap>();
		List<SlotSnap> result;
		await using (MySqlCommand cmd = new MySqlCommand("SELECT `auto_id`,`item_id`,`item_count`,`item_data`,`slotId`,`row_version` FROM `items_data` WHERE `data_id`=@d AND `location`=@l" + (forUpdate ? " FOR UPDATE" : ""), c, tx))
		{
			cmd.Parameters.AddWithValue("@d", dataId);
			cmd.Parameters.AddWithValue("@l", location);
			List<SlotSnap> list2;
			await using (MySqlDataReader reader = await cmd.ExecuteReaderAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
			{
				while (await reader.ReadAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
				{
					short num = (short)(reader.IsDBNull(4) ? (-1) : reader.GetInt16(4));
					if (num >= 0 || includeInvalidSlots)
					{
						short itemId = (short)((!reader.IsDBNull(1)) ? reader.GetInt16(1) : 0);
						list.Add(new SlotSnap
						{
							AutoId = reader.GetInt32(0),
							DataId = dataId,
							Location = location,
							ItemId = itemId,
							Count = ((!reader.IsDBNull(2)) ? reader.GetInt32(2) : 0),
							Data = (reader.IsDBNull(3) ? null : reader.GetString(3)),
							Price = 0,
							SlotId = num,
							RowVersion = (reader.IsDBNull(5) ? 1 : reader.GetUInt64(5))
						});
					}
				}
				OverlayRamPrices(list, dataId, location);
				if (includeRamOccupancy)
				{
					OverlayRamOccupancy(list, dataId, location);
				}
				list2 = list;
			}
			result = list2;
		}
		return result;
	}

	private static void OverlayRamPrices(List<SlotSnap> slots, string dataId, string location)
	{
		if (slots == null || slots.Count == 0 || string.IsNullOrEmpty(dataId) || string.IsNullOrEmpty(location) || !Repository.ItemsData.Raw.TryGetValue(dataId, out ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>> value) || value == null || !value.TryGetValue(location, out var value2) || value2 == null)
		{
			return;
		}
		Dictionary<int, int> dictionary = new Dictionary<int, int>(value2.Count);
		foreach (KeyValuePair<int, InventoryItemData> item in value2)
		{
			InventoryItemData value3 = item.Value;
			if (value3 != null && value3.SqlId > 0)
			{
				dictionary[value3.SqlId] = value3.Price;
			}
		}
		for (int i = 0; i < slots.Count; i++)
		{
			SlotSnap slotSnap = slots[i];
			if (dictionary.TryGetValue(slotSnap.AutoId, out var value4))
			{
				slotSnap.Price = value4;
			}
		}
	}

	private static void OverlayRamOccupancy(List<SlotSnap> slots, string dataId, string location)
	{
		if (slots == null || string.IsNullOrEmpty(dataId) || string.IsNullOrEmpty(location) || !Repository.ItemsData.Raw.TryGetValue(dataId, out ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>> value) || value == null || !value.TryGetValue(location, out var value2) || value2 == null)
		{
			return;
		}
		HashSet<int> hashSet = new HashSet<int>(slots.Count);
		foreach (SlotSnap slot in slots)
		{
			hashSet.Add(slot.SlotId);
		}
		foreach (KeyValuePair<int, InventoryItemData> item in value2)
		{
			int num = item.Key;
			InventoryItemData value3 = item.Value;
			if (value3 != null && value3.ItemId != ItemId.Debug)
			{
				if (value3.Index >= 0)
				{
					num = value3.Index;
				}
				if (num >= 0 && !hashSet.Contains(num))
				{
					hashSet.Add(num);
					slots.Add(new SlotSnap
					{
						AutoId = ((value3.SqlId > 0) ? value3.SqlId : 0),
						DataId = dataId,
						Location = location,
						ItemId = (short)value3.ItemId,
						Count = value3.Count,
						Data = value3.Data,
						Price = value3.Price,
						SlotId = (short)num,
						RowVersion = 0uL,
						RamOnly = true
					});
				}
			}
		}
	}

	public static async Task<CommitPlanResult> TryCommitPlanAsync(MySqlConnection c, MySqlTransaction tx, string dataId, string location, ItemId itemId, int count, string? itemData, int maxSlots, bool stack, int price, bool initializeFoodData = false, ISet<int>? releasedSqlIds = null)
	{
		itemId = InventoryItemRetirement.Resolve(itemId);
		if (initializeFoodData)
		{
			itemData = FoodItemService.InitializeGrantData(itemId, itemData);
		}
		if (!MaterialSupplyRules.CanStore(itemId, dataId, location))
		{
			return new CommitPlanResult
			{
				Ok = false,
				Reason = "invalid_item"
			};
		}
		MedicalBagService.ValidateDestination(itemId, location);
		await MedicalBagService.ValidateContainerOwnerAsync(c, tx, dataId, location).ConfigureAwait(continueOnCapturedContext: false);
		List<SlotSnap> slots = await LoadSlotsForUpdateAsync(c, tx, dataId, location).ConfigureAwait(continueOnCapturedContext: false);
		if (releasedSqlIds != null)
		{
			slots.RemoveAll((SlotSnap slot) => slot.RamOnly && releasedSqlIds.Contains(slot.AutoId));
		}
		List<InventorySlotSnapshot> list = new List<InventorySlotSnapshot>(slots.Count);
		Dictionary<int, SlotSnap> bySql = new Dictionary<int, SlotSnap>(slots.Count);
		CollectPlanSlots(slots, list, bySql);
		if (!InventorySlotPlanner.TryPlan(list, itemId, count, itemData, maxSlots, stack, price, out List<InventorySlotPlanStep> steps, out string failReason))
		{
			int count2 = list.Count;
			string text = $"item plan failed data_id={dataId} loc={location} item={(int)itemId} count={count} " + $"maxSlots={maxSlots} occupied={count2} reason={failReason}";
			if (failReason == "no_free_slot")
			{
				Log.Write(text);
			}
			else
			{
				Log.Write(text, nLog.Type.Warn);
			}
			return new CommitPlanResult
			{
				Ok = false,
				Reason = (failReason ?? "")
			};
		}
		List<MutationSnap> result = new List<MutationSnap>(steps.Count);
		foreach (InventorySlotPlanStep step in steps)
		{
			if (step.IsNew)
			{
				List<MutationSnap> list2 = result;
				list2.Add(await InsertOrReviveAsync(c, tx, slots, dataId, location, (short)step.SlotId, itemId, step.NewCount, step.ItemData, price).ConfigureAwait(continueOnCapturedContext: false));
				continue;
			}
			if (!bySql.TryGetValue(step.SqlId, out SlotSnap prev))
			{
				throw new InvalidOperationException($"item plan update missing sqlId={step.SqlId}");
			}
			if (!(await UpdateCountCasAsync(c, tx, step.SqlId, step.NewCount, prev.RowVersion).ConfigureAwait(continueOnCapturedContext: false)))
			{
				throw new InvalidOperationException($"item row_version cas failed sqlId={step.SqlId} v={prev.RowVersion}");
			}
			result.Add(new MutationSnap
			{
				AutoId = step.SqlId,
				DataId = dataId,
				Location = location,
				SlotId = (short)step.SlotId,
				ItemId = prev.ItemId,
				Count = step.NewCount,
				Data = prev.Data,
				Price = prev.Price,
				RowVersion = prev.RowVersion + 1,
				Deleted = false
			});
			prev = null;
		}
		return new CommitPlanResult
		{
			Ok = true,
			Snaps = result
		};
	}

	public static async Task<List<MutationSnap>> CommitPlanAsync(MySqlConnection c, MySqlTransaction tx, string dataId, string location, ItemId itemId, int count, string? itemData, int maxSlots, bool stack, int price)
	{
		CommitPlanResult commitPlanResult = await TryCommitPlanAsync(c, tx, dataId, location, itemId, count, itemData, maxSlots, stack, price).ConfigureAwait(continueOnCapturedContext: false);
		if (!commitPlanResult.Ok)
		{
			throw new InventoryPlanFailedException(commitPlanResult.Reason, $"item plan failed data_id={dataId} loc={location} item={(int)itemId} count={count} reason={commitPlanResult.Reason}");
		}
		return commitPlanResult.Snaps;
	}

	public static async Task<CommitPlanResult> TryCommitPlanWithFixedSqlIdAsync(MySqlConnection c, MySqlTransaction tx, string dataId, string location, int fixedAutoId, ItemId itemId, int count, string? itemData, int maxSlots, bool stack, int price)
	{
		if (fixedAutoId <= 0)
		{
			throw new ArgumentOutOfRangeException("fixedAutoId");
		}
		itemId = InventoryItemRetirement.Resolve(itemId);
		if (!MaterialSupplyRules.CanStore(itemId, dataId, location))
		{
			return new CommitPlanResult
			{
				Ok = false,
				Reason = "invalid_item"
			};
		}
		MedicalBagService.ValidateDestination(itemId, location);
		await MedicalBagService.ValidateContainerOwnerAsync(c, tx, dataId, location).ConfigureAwait(continueOnCapturedContext: false);
		List<SlotSnap> slots = await LoadSlotsForUpdateAsync(c, tx, dataId, location).ConfigureAwait(continueOnCapturedContext: false);
		List<InventorySlotSnapshot> list = new List<InventorySlotSnapshot>(slots.Count);
		Dictionary<int, SlotSnap> bySql = new Dictionary<int, SlotSnap>(slots.Count);
		CollectPlanSlots(slots, list, bySql);
		if (!InventorySlotPlanner.TryPlan(list, itemId, count, itemData, maxSlots, stack, price, out List<InventorySlotPlanStep> steps, out string failReason))
		{
			int count2 = list.Count;
			Log.Write($"item fixed plan failed data_id={dataId} loc={location} item={(int)itemId} count={count} " + $"maxSlots={maxSlots} occupied={count2} reason={failReason}", nLog.Type.Warn);
			return new CommitPlanResult
			{
				Ok = false,
				Reason = (failReason ?? "")
			};
		}
		List<MutationSnap> result = new List<MutationSnap>(steps.Count);
		bool fixedUsed = false;
		foreach (InventorySlotPlanStep step in steps)
		{
			if (step.IsNew)
			{
				int? fixedAutoId2 = null;
				if (!fixedUsed)
				{
					fixedUsed = true;
					if (FindDebugTombstone(slots, step.SlotId) == null)
					{
						fixedAutoId2 = fixedAutoId;
					}
				}
				List<MutationSnap> list2 = result;
				list2.Add(await InsertOrReviveAsync(c, tx, slots, dataId, location, (short)step.SlotId, itemId, step.NewCount, step.ItemData, price, fixedAutoId2).ConfigureAwait(continueOnCapturedContext: false));
				continue;
			}
			if (!bySql.TryGetValue(step.SqlId, out SlotSnap prev))
			{
				throw new InvalidOperationException($"item fixed plan update missing sqlId={step.SqlId}");
			}
			if (!(await UpdateCountCasAsync(c, tx, step.SqlId, step.NewCount, prev.RowVersion).ConfigureAwait(continueOnCapturedContext: false)))
			{
				throw new InvalidOperationException($"item row_version cas failed sqlId={step.SqlId} v={prev.RowVersion}");
			}
			result.Add(new MutationSnap
			{
				AutoId = step.SqlId,
				DataId = dataId,
				Location = location,
				SlotId = (short)step.SlotId,
				ItemId = prev.ItemId,
				Count = step.NewCount,
				Data = prev.Data,
				Price = prev.Price,
				RowVersion = prev.RowVersion + 1,
				Deleted = false
			});
			prev = null;
		}
		return new CommitPlanResult
		{
			Ok = true,
			Snaps = result
		};
	}

	public static async Task<List<MutationSnap>> CommitPlanWithFixedSqlIdAsync(MySqlConnection c, MySqlTransaction tx, string dataId, string location, int fixedAutoId, ItemId itemId, int count, string? itemData, int maxSlots, bool stack, int price)
	{
		CommitPlanResult commitPlanResult = await TryCommitPlanWithFixedSqlIdAsync(c, tx, dataId, location, fixedAutoId, itemId, count, itemData, maxSlots, stack, price).ConfigureAwait(continueOnCapturedContext: false);
		if (!commitPlanResult.Ok)
		{
			throw new InventoryPlanFailedException(commitPlanResult.Reason, $"item fixed plan failed data_id={dataId} loc={location} item={(int)itemId} count={count} reason={commitPlanResult.Reason}");
		}
		return commitPlanResult.Snaps;
	}

	public static async Task<LedgerResult> ConsumeFromSlotAsync(MySqlConnection c, MySqlTransaction tx, string dataId, string location, short slotId, int consumeCount, bool dropGhost = false)
	{
		if (consumeCount <= 0)
		{
			throw new ArgumentOutOfRangeException("consumeCount");
		}
		List<SlotSnap> slots = await LoadSlotsForUpdateAsync(c, tx, dataId, location).ConfigureAwait(continueOnCapturedContext: false);
		SlotSnap ghost = FindRamOnly(slots, slotId);
		SlotSnap source = await ResolveSqlSlotAsync(c, tx, slots, slotId).ConfigureAwait(continueOnCapturedContext: false);
		if (source != null && !string.IsNullOrEmpty(source.DataId) && !string.Equals(source.DataId, dataId, StringComparison.Ordinal))
		{
			source = null;
		}
		if (source == null)
		{
			if (dropGhost && ghost != null && ghost.AutoId > 0)
			{
				return LedgerResult.Success(new List<MutationSnap>
				{
					new MutationSnap
					{
						AutoId = ghost.AutoId,
						DataId = dataId,
						Location = location,
						SlotId = slotId,
						ItemId = ghost.ItemId,
						Count = 0,
						Data = ghost.Data,
						Price = ghost.Price,
						RowVersion = 1uL,
						Deleted = true
					}
				});
			}
			return LedgerResult.Fail($"consume slot empty data_id={dataId} loc={location} slot={slotId}");
		}
		if (consumeCount > source.Count)
		{
			throw new InvalidOperationException($"consume exceeds source sqlId={source.AutoId} have={source.Count} want={consumeCount}");
		}
		int remain = source.Count - consumeCount;
		if (remain <= 0)
		{
			if (!(await DeleteCasAsync(c, tx, source.AutoId, source.RowVersion, source).ConfigureAwait(continueOnCapturedContext: false)))
			{
				throw new InvalidOperationException($"item delete cas failed sqlId={source.AutoId}");
			}
			return LedgerResult.Success(new List<MutationSnap>
			{
				new MutationSnap
				{
					AutoId = source.AutoId,
					DataId = dataId,
					Location = location,
					SlotId = slotId,
					ItemId = source.ItemId,
					Count = 0,
					Data = source.Data,
					Price = source.Price,
					RowVersion = source.RowVersion + 1,
					Deleted = true
				}
			});
		}
		if (!(await UpdateCountCasAsync(c, tx, source.AutoId, remain, source.RowVersion).ConfigureAwait(continueOnCapturedContext: false)))
		{
			throw new InvalidOperationException($"item row_version cas failed sqlId={source.AutoId}");
		}
		return LedgerResult.Success(new List<MutationSnap>
		{
			new MutationSnap
			{
				AutoId = source.AutoId,
				DataId = dataId,
				Location = location,
				SlotId = slotId,
				ItemId = source.ItemId,
				Count = remain,
				Data = source.Data,
				Price = source.Price,
				RowVersion = source.RowVersion + 1,
				Deleted = false
			}
		});
	}

	public static async Task<List<MutationSnap>> DeleteSlotAsync(MySqlConnection c, MySqlTransaction tx, string dataId, string location, short slotId)
	{
		SlotSnap slotSnap = await ResolveSqlSlotAsync(c, tx, await LoadSlotsForUpdateAsync(c, tx, dataId, location).ConfigureAwait(continueOnCapturedContext: false), slotId).ConfigureAwait(continueOnCapturedContext: false);
		if (slotSnap == null)
		{
			return new List<MutationSnap>();
		}
		LedgerResult ledgerResult = await ConsumeFromSlotAsync(c, tx, dataId, location, slotId, slotSnap.Count).ConfigureAwait(continueOnCapturedContext: false);
		return ledgerResult.Ok ? ledgerResult.Snaps : new List<MutationSnap>();
	}

	public static async Task<List<MutationSnap>> InsertFixedSlotAsync(MySqlConnection c, MySqlTransaction tx, string dataId, string location, short slotId, ItemId itemId, int count, string? itemData, int price = 0, bool includeRamOccupancy = true)
	{
		if (count <= 0)
		{
			return new List<MutationSnap>();
		}
		if (slotId < 0)
		{
			return new List<MutationSnap>();
		}
		List<SlotSnap> slots = await LoadSlotsForUpdateAsync(c, tx, dataId, location, includeInvalidSlots: false, includeRamOccupancy).ConfigureAwait(continueOnCapturedContext: false);
		SlotSnap slotSnap = FindSlot(slots, slotId);
		if (slotSnap != null && !IsDebugTombstone(slotSnap))
		{
			throw new InvalidOperationException($"slot occupied data_id={dataId} loc={location} slot={slotId}");
		}
		List<MutationSnap> list = new List<MutationSnap>();
		List<MutationSnap> list2 = list;
		list2.Add(await InsertOrReviveAsync(c, tx, slots, dataId, location, slotId, itemId, count, itemData, price).ConfigureAwait(continueOnCapturedContext: false));
		return list;
	}

	public static async Task<LedgerResult> SwapAtomicAsync(MySqlConnection c, MySqlTransaction tx, string dataIdA, string locationA, short slotA, string? dataOverrideA, string dataIdB, string locationB, short slotB, string? dataOverrideB, int expectedSqlIdA = 0, int expectedSqlIdB = 0)
	{
		bool sameBag = string.Equals(dataIdA, dataIdB, StringComparison.Ordinal) && string.Equals(locationA, locationB, StringComparison.Ordinal);
		if (sameBag && slotA == slotB)
		{
			return LedgerResult.Success(new List<MutationSnap>());
		}
		List<SlotSnap> slotsA;
		List<SlotSnap> slotsB;
		if (sameBag)
		{
			slotsA = await LoadSlotsForUpdateAsync(c, tx, dataIdA, locationA).ConfigureAwait(continueOnCapturedContext: false);
			slotsB = slotsA;
		}
		else if (CompareBag(dataIdA, locationA, dataIdB, locationB) <= 0)
		{
			slotsA = await LoadSlotsForUpdateAsync(c, tx, dataIdA, locationA).ConfigureAwait(continueOnCapturedContext: false);
			slotsB = await LoadSlotsForUpdateAsync(c, tx, dataIdB, locationB).ConfigureAwait(continueOnCapturedContext: false);
		}
		else
		{
			slotsB = await LoadSlotsForUpdateAsync(c, tx, dataIdB, locationB).ConfigureAwait(continueOnCapturedContext: false);
			slotsA = await LoadSlotsForUpdateAsync(c, tx, dataIdA, locationA).ConfigureAwait(continueOnCapturedContext: false);
		}
		SlotSnap ghostA = FindRamOnly(slotsA, slotA);
		SlotSnap ghostB = FindRamOnly(slotsB, slotB);
		SlotSnap itemA = await ResolveSqlSlotAsync(c, tx, slotsA, slotA, sameBag ? null : slotsB).ConfigureAwait(continueOnCapturedContext: false);
		SlotSnap itemB = await ResolveSqlSlotAsync(c, tx, slotsB, slotB, sameBag ? null : slotsA).ConfigureAwait(continueOnCapturedContext: false);
		if (itemA == null || itemB == null)
		{
			List<MutationSnap> list = new List<MutationSnap>();
			if (itemA == null && ghostA != null && ghostA.AutoId > 0)
			{
				list.Add(new MutationSnap
				{
					AutoId = ghostA.AutoId,
					DataId = (ghostA.DataId ?? dataIdA),
					Location = (ghostA.Location ?? locationA),
					SlotId = ghostA.SlotId,
					ItemId = ghostA.ItemId,
					Count = 0,
					Data = ghostA.Data,
					Price = ghostA.Price,
					RowVersion = 1uL,
					Deleted = true
				});
			}
			if (itemB == null && ghostB != null && ghostB.AutoId > 0)
			{
				list.Add(new MutationSnap
				{
					AutoId = ghostB.AutoId,
					DataId = (ghostB.DataId ?? dataIdB),
					Location = (ghostB.Location ?? locationB),
					SlotId = ghostB.SlotId,
					ItemId = ghostB.ItemId,
					Count = 0,
					Data = ghostB.Data,
					Price = ghostB.Price,
					RowVersion = 1uL,
					Deleted = true
				});
			}
			if (list.Count > 0)
			{
				return LedgerResult.Success(list);
			}
			if (itemA == null)
			{
				return LedgerResult.Fail($"swap slot empty data_id={dataIdA} loc={locationA} slot={slotA}");
			}
			return LedgerResult.Fail($"swap slot empty data_id={dataIdB} loc={locationB} slot={slotB}");
		}
		if (itemA.AutoId == itemB.AutoId)
		{
			return LedgerResult.Success(new List<MutationSnap>());
		}
		if (expectedSqlIdA > 0 && itemA.AutoId != expectedSqlIdA)
		{
			return LedgerResult.Fail($"swap sql mismatch data_id={dataIdA} loc={locationA} slot={slotA} have={itemA.AutoId} want={expectedSqlIdA}");
		}
		if (expectedSqlIdB > 0 && itemB.AutoId != expectedSqlIdB)
		{
			return LedgerResult.Fail($"swap sql mismatch data_id={dataIdB} loc={locationB} slot={slotB} have={itemB.AutoId} want={expectedSqlIdB}");
		}
		if (dataOverrideA != null)
		{
			if (!(await UpdateDataCasAsync(c, tx, itemA.AutoId, dataOverrideA, itemA.RowVersion).ConfigureAwait(continueOnCapturedContext: false)))
			{
				throw new InvalidOperationException($"item data cas failed sqlId={itemA.AutoId}");
			}
			itemA.Data = dataOverrideA;
			itemA.RowVersion++;
		}
		if (dataOverrideB != null)
		{
			if (!(await UpdateDataCasAsync(c, tx, itemB.AutoId, dataOverrideB, itemB.RowVersion).ConfigureAwait(continueOnCapturedContext: false)))
			{
				throw new InvalidOperationException($"item data cas failed sqlId={itemB.AutoId}");
			}
			itemB.Data = dataOverrideB;
			itemB.RowVersion++;
		}
		if (!(await RelocateCasAsync(c, tx, itemA.AutoId, dataIdA, locationA, -32000, itemA.RowVersion, itemA).ConfigureAwait(continueOnCapturedContext: false)))
		{
			throw new InvalidOperationException($"item relocate cas failed sqlId={itemA.AutoId}");
		}
		itemA.RowVersion++;
		if (!(await RelocateCasAsync(c, tx, itemB.AutoId, dataIdA, locationA, slotA, itemB.RowVersion, itemB).ConfigureAwait(continueOnCapturedContext: false)))
		{
			throw new InvalidOperationException($"item relocate cas failed sqlId={itemB.AutoId}");
		}
		itemB.RowVersion++;
		if (!(await RelocateCasAsync(c, tx, itemA.AutoId, dataIdB, locationB, slotB, itemA.RowVersion, itemA).ConfigureAwait(continueOnCapturedContext: false)))
		{
			throw new InvalidOperationException($"item relocate cas failed sqlId={itemA.AutoId}");
		}
		itemA.RowVersion++;
		List<MutationSnap> list2 = new List<MutationSnap>
		{
			new MutationSnap
			{
				AutoId = itemA.AutoId,
				DataId = dataIdA,
				Location = locationA,
				SlotId = slotA,
				ItemId = itemA.ItemId,
				Count = 0,
				Data = itemA.Data,
				Price = itemA.Price,
				RowVersion = itemA.RowVersion,
				Deleted = true
			},
			new MutationSnap
			{
				AutoId = itemB.AutoId,
				DataId = dataIdB,
				Location = locationB,
				SlotId = slotB,
				ItemId = itemB.ItemId,
				Count = 0,
				Data = itemB.Data,
				Price = itemB.Price,
				RowVersion = itemB.RowVersion,
				Deleted = true
			},
			new MutationSnap
			{
				AutoId = itemB.AutoId,
				DataId = dataIdA,
				Location = locationA,
				SlotId = slotA,
				ItemId = itemB.ItemId,
				Count = itemB.Count,
				Data = itemB.Data,
				Price = itemB.Price,
				RowVersion = itemB.RowVersion,
				Deleted = false
			},
			new MutationSnap
			{
				AutoId = itemA.AutoId,
				DataId = dataIdB,
				Location = locationB,
				SlotId = slotB,
				ItemId = itemA.ItemId,
				Count = itemA.Count,
				Data = itemA.Data,
				Price = itemA.Price,
				RowVersion = itemA.RowVersion,
				Deleted = false
			}
		};
		AddOriginClear(list2, itemA, dataIdA, locationA, slotA, dataIdB, locationB, slotB);
		AddOriginClear(list2, itemB, dataIdB, locationB, slotB, dataIdA, locationA, slotA);
		return LedgerResult.Success(list2);
	}

	public static async Task<List<MutationSnap>> UpdateDataInSlotAsync(MySqlConnection c, MySqlTransaction tx, string dataId, string location, short slotId, string? itemData)
	{
		List<SlotSnap> slots = await LoadSlotsForUpdateAsync(c, tx, dataId, location).ConfigureAwait(continueOnCapturedContext: false);
		SlotSnap slot = (await ResolveSqlSlotAsync(c, tx, slots, slotId).ConfigureAwait(continueOnCapturedContext: false)) ?? throw new InventoryPlanFailedException("stale_slot", $"update data slot empty data_id={dataId} loc={location} slot={slotId}");
		if (!(await UpdateDataCasAsync(c, tx, slot.AutoId, itemData, slot.RowVersion).ConfigureAwait(continueOnCapturedContext: false)))
		{
			throw new InvalidOperationException($"item data cas failed sqlId={slot.AutoId}");
		}
		string text = (string.IsNullOrEmpty(slot.DataId) ? dataId : slot.DataId);
		string text2 = (string.IsNullOrEmpty(slot.Location) ? location : slot.Location);
		List<MutationSnap> list = new List<MutationSnap>
		{
			new MutationSnap
			{
				AutoId = slot.AutoId,
				DataId = text,
				Location = text2,
				SlotId = slot.SlotId,
				ItemId = slot.ItemId,
				Count = slot.Count,
				Data = itemData,
				Price = slot.Price,
				RowVersion = slot.RowVersion + 1,
				Deleted = false
			}
		};
		SlotSnap slotSnap = FindRamOnly(slots, slotId);
		if (slotSnap != null && slotSnap.AutoId == slot.AutoId && (slotSnap.SlotId != slot.SlotId || !string.Equals(slotSnap.DataId, text, StringComparison.Ordinal) || !string.Equals(slotSnap.Location, text2, StringComparison.Ordinal)))
		{
			list.Add(new MutationSnap
			{
				AutoId = slot.AutoId,
				DataId = slotSnap.DataId,
				Location = slotSnap.Location,
				SlotId = slotSnap.SlotId,
				ItemId = slotSnap.ItemId,
				Count = 0,
				Data = slotSnap.Data,
				Price = slotSnap.Price,
				RowVersion = slot.RowVersion + 1,
				Deleted = true
			});
		}
		return list;
	}

	public static async Task<LedgerResult> RelocateSqlIdAsync(MySqlConnection c, MySqlTransaction tx, int autoId, string targetDataId, string targetLocation, short targetSlotId, int? newCount = null, string? newData = null, bool setData = false, bool requireCurrentSlot = false, bool requireCurrentBag = false, ulong? expectedRowVersion = null, int? expectedSourceSlot = null, bool includeRamOccupancy = true)
	{
		if (autoId <= 0)
		{
			throw new ArgumentOutOfRangeException("autoId");
		}
		if (string.IsNullOrEmpty(targetDataId) || string.IsNullOrEmpty(targetLocation))
		{
			throw new ArgumentException("target bag required");
		}
		if (targetSlotId < 0)
		{
			throw new ArgumentOutOfRangeException("targetSlotId");
		}
		SlotSnap peek = await PeekBagByAutoIdAsync(c, tx, autoId).ConfigureAwait(continueOnCapturedContext: false);
		if (peek == null)
		{
			return LedgerResult.Fail($"relocate missing sqlId={autoId}");
		}
		bool sameBag = string.Equals(peek.DataId, targetDataId, StringComparison.Ordinal) && string.Equals(peek.Location, targetLocation, StringComparison.Ordinal);
		if ((requireCurrentSlot | requireCurrentBag) && !sameBag)
		{
			return LedgerResult.Fail($"relocate stale bag sqlId={autoId}");
		}
		List<SlotSnap> sourceSlots;
		List<SlotSnap> targetSlots;
		if (sameBag)
		{
			sourceSlots = await LoadSlotsForUpdateAsync(c, tx, targetDataId, targetLocation, includeInvalidSlots: true, includeRamOccupancy).ConfigureAwait(continueOnCapturedContext: false);
			targetSlots = sourceSlots;
		}
		else if (CompareBag(peek.DataId, peek.Location, targetDataId, targetLocation) <= 0)
		{
			sourceSlots = await LoadSlotsForUpdateAsync(c, tx, peek.DataId, peek.Location, includeInvalidSlots: true, includeRamOccupancy).ConfigureAwait(continueOnCapturedContext: false);
			targetSlots = await LoadSlotsForUpdateAsync(c, tx, targetDataId, targetLocation, includeInvalidSlots: false, includeRamOccupancy).ConfigureAwait(continueOnCapturedContext: false);
		}
		else
		{
			targetSlots = await LoadSlotsForUpdateAsync(c, tx, targetDataId, targetLocation, includeInvalidSlots: false, includeRamOccupancy).ConfigureAwait(continueOnCapturedContext: false);
			sourceSlots = await LoadSlotsForUpdateAsync(c, tx, peek.DataId, peek.Location, includeInvalidSlots: true, includeRamOccupancy).ConfigureAwait(continueOnCapturedContext: false);
		}
		SlotSnap row = FindByAutoId(sourceSlots, autoId);
		if (row == null)
		{
			return LedgerResult.Fail($"relocate missing after lock sqlId={autoId}");
		}
		if (requireCurrentSlot && row.SlotId != targetSlotId)
		{
			return LedgerResult.Fail($"relocate stale slot sqlId={autoId}");
		}
		if (expectedRowVersion.HasValue && (expectedRowVersion.Value == 0L || row.RowVersion != expectedRowVersion.Value))
		{
			return LedgerResult.Fail($"relocate stale version sqlId={autoId}");
		}
		if (expectedSourceSlot.HasValue && row.SlotId != expectedSourceSlot.Value)
		{
			return LedgerResult.Fail($"relocate stale source slot sqlId={autoId}");
		}
		string oldDataId = peek.DataId;
		string oldLocation = peek.Location;
		short oldSlotId = row.SlotId;
		SlotSnap slotSnap = FindSlot(targetSlots, targetSlotId);
		if (slotSnap != null && slotSnap.AutoId != autoId)
		{
			if (slotSnap.RamOnly)
			{
				return LedgerResult.Fail($"relocate target ram occupied data_id={targetDataId} loc={targetLocation} slot={targetSlotId}");
			}
			if (!IsDebugTombstone(slotSnap))
			{
				return LedgerResult.Fail($"relocate target occupied data_id={targetDataId} loc={targetLocation} slot={targetSlotId}");
			}
			await VacateDebugAtAsync(targetSlots, targetSlotId, c, tx).ConfigureAwait(continueOnCapturedContext: false);
		}
		int count = newCount ?? row.Count;
		string data = (setData ? newData : row.Data);
		if (count != row.Count)
		{
			if (!(await UpdateCountCasAsync(c, tx, autoId, count, row.RowVersion).ConfigureAwait(continueOnCapturedContext: false)))
			{
				throw new InvalidOperationException($"item count cas failed sqlId={autoId}");
			}
			row.RowVersion++;
			row.Count = count;
		}
		if (setData && !string.Equals(data, row.Data, StringComparison.Ordinal))
		{
			if (!(await UpdateDataCasAsync(c, tx, autoId, data, row.RowVersion).ConfigureAwait(continueOnCapturedContext: false)))
			{
				throw new InvalidOperationException($"item data cas failed sqlId={autoId}");
			}
			row.RowVersion++;
			row.Data = data;
		}
		bool moved = !sameBag || oldSlotId != targetSlotId;
		if (moved)
		{
			if (!(await RelocateCasAsync(c, tx, autoId, targetDataId, targetLocation, targetSlotId, row.RowVersion, row).ConfigureAwait(continueOnCapturedContext: false)))
			{
				throw new InvalidOperationException($"item relocate cas failed sqlId={autoId}");
			}
			row.RowVersion++;
		}
		List<MutationSnap> list = new List<MutationSnap>(2);
		if (moved)
		{
			list.Add(new MutationSnap
			{
				AutoId = autoId,
				DataId = oldDataId,
				Location = oldLocation,
				SlotId = oldSlotId,
				ItemId = row.ItemId,
				Count = 0,
				Data = row.Data,
				Price = row.Price,
				RowVersion = row.RowVersion,
				Deleted = true
			});
		}
		list.Add(new MutationSnap
		{
			AutoId = autoId,
			DataId = targetDataId,
			Location = targetLocation,
			SlotId = targetSlotId,
			ItemId = row.ItemId,
			Count = count,
			Data = data,
			Price = row.Price,
			RowVersion = row.RowVersion,
			Deleted = false
		});
		return LedgerResult.Success(list);
	}

	public static async Task<List<MutationSnap>?> PlaceExistingIntoBagAsync(MySqlConnection c, MySqlTransaction tx, int autoId, string targetDataId, string targetLocation, int maxSlots, bool stack, string? newData = null, bool setData = false, int? overridePrice = null, PlaceStatus? status = null)
	{
		if (autoId <= 0)
		{
			throw new ArgumentOutOfRangeException("autoId");
		}
		if (string.IsNullOrEmpty(targetDataId) || string.IsNullOrEmpty(targetLocation))
		{
			throw new ArgumentException("target bag required");
		}
		SlotSnap peek = await PeekBagByAutoIdAsync(c, tx, autoId).ConfigureAwait(continueOnCapturedContext: false);
		if (peek == null)
		{
			if (status != null)
			{
				status.Missing = true;
			}
			Log.Write($"place missing sqlId={autoId}");
			return null;
		}
		List<SlotSnap> sourceSlots;
		List<SlotSnap> targetSlots;
		if (string.Equals(peek.DataId, targetDataId, StringComparison.Ordinal) && string.Equals(peek.Location, targetLocation, StringComparison.Ordinal))
		{
			sourceSlots = await LoadSlotsForUpdateAsync(c, tx, targetDataId, targetLocation).ConfigureAwait(continueOnCapturedContext: false);
			targetSlots = sourceSlots;
		}
		else if (CompareBag(peek.DataId, peek.Location, targetDataId, targetLocation) <= 0)
		{
			sourceSlots = await LoadSlotsForUpdateAsync(c, tx, peek.DataId, peek.Location).ConfigureAwait(continueOnCapturedContext: false);
			targetSlots = await LoadSlotsForUpdateAsync(c, tx, targetDataId, targetLocation).ConfigureAwait(continueOnCapturedContext: false);
		}
		else
		{
			targetSlots = await LoadSlotsForUpdateAsync(c, tx, targetDataId, targetLocation).ConfigureAwait(continueOnCapturedContext: false);
			sourceSlots = await LoadSlotsForUpdateAsync(c, tx, peek.DataId, peek.Location).ConfigureAwait(continueOnCapturedContext: false);
		}
		SlotSnap row = FindByAutoId(sourceSlots, autoId);
		if (row == null)
		{
			if (status != null)
			{
				status.Missing = true;
			}
			Log.Write($"place missing after lock sqlId={autoId}");
			return null;
		}
		ulong version = row.RowVersion;
		if (!MaterialSupplyRules.CanStore((ItemId)row.ItemId, targetDataId, targetLocation))
		{
			return null;
		}
		MedicalBagService.ValidateDestination((ItemId)row.ItemId, targetLocation);
		await MedicalBagService.ValidateContainerOwnerAsync(c, tx, targetDataId, targetLocation).ConfigureAwait(continueOnCapturedContext: false);
		string planData = row.Data;
		if (setData && !string.Equals(newData, row.Data, StringComparison.Ordinal))
		{
			if (!(await UpdateDataCasAsync(c, tx, autoId, newData, version).ConfigureAwait(continueOnCapturedContext: false)))
			{
				throw new InvalidOperationException($"place data cas failed sqlId={autoId}");
			}
			version++;
			row.Data = newData;
			row.RowVersion = version;
			planData = newData;
		}
		int planPrice = overridePrice ?? row.Price;
		List<InventorySlotSnapshot> existing = new List<InventorySlotSnapshot>(targetSlots.Count);
		Dictionary<int, SlotSnap> bySql = new Dictionary<int, SlotSnap>(targetSlots.Count);
		CollectPlanSlots(targetSlots, existing, bySql, autoId);
		if (!InventorySlotPlanner.TryPlan(existing, (ItemId)row.ItemId, row.Count, planData, maxSlots, stack, planPrice, out List<InventorySlotPlanStep> steps, out string failReason))
		{
			Log.Write($"place plan failed data_id={targetDataId} loc={targetLocation} item={row.ItemId} count={row.Count} reason={failReason}");
			return null;
		}
		List<MutationSnap> result = new List<MutationSnap>(steps.Count + 1);
		int remain = row.Count;
		short? newSlot = null;
		foreach (InventorySlotPlanStep step in steps)
		{
			if (step.IsNew)
			{
				if (!newSlot.HasValue)
				{
					newSlot = (short)step.SlotId;
					continue;
				}
				await VacateDebugAtAsync(targetSlots, (short)step.SlotId, c, tx).ConfigureAwait(continueOnCapturedContext: false);
				await MedicalBagService.ValidateInsertionAsync(c, tx, targetDataId, targetLocation, (short)step.SlotId, (ItemId)row.ItemId).ConfigureAwait(continueOnCapturedContext: false);
				int autoId2 = await Items.InsertItemInTxAsync(c, tx, targetDataId, row.ItemId, step.CountDelta, planData, targetLocation, (short)step.SlotId).ConfigureAwait(continueOnCapturedContext: false);
				remain -= step.CountDelta;
				result.Add(new MutationSnap
				{
					AutoId = autoId2,
					DataId = targetDataId,
					Location = targetLocation,
					SlotId = (short)step.SlotId,
					ItemId = row.ItemId,
					Count = step.CountDelta,
					Data = planData,
					Price = planPrice,
					RowVersion = 1uL,
					Deleted = false
				});
				continue;
			}
			if (!bySql.TryGetValue(step.SqlId, out SlotSnap prev))
			{
				throw new InvalidOperationException($"place plan update missing sqlId={step.SqlId}");
			}
			if (!(await UpdateCountCasAsync(c, tx, step.SqlId, step.NewCount, prev.RowVersion).ConfigureAwait(continueOnCapturedContext: false)))
			{
				throw new InvalidOperationException($"place stack cas failed sqlId={step.SqlId}");
			}
			int num = step.NewCount - prev.Count;
			remain -= num;
			prev.Count = step.NewCount;
			prev.RowVersion++;
			result.Add(new MutationSnap
			{
				AutoId = step.SqlId,
				DataId = targetDataId,
				Location = targetLocation,
				SlotId = prev.SlotId,
				ItemId = prev.ItemId,
				Count = step.NewCount,
				Data = prev.Data,
				Price = prev.Price,
				RowVersion = prev.RowVersion,
				Deleted = false
			});
			prev = null;
		}
		if (remain < 0)
		{
			throw new InvalidOperationException($"place plan over-consumed sqlId={autoId}");
		}
		if (remain == 0)
		{
			if (!(await DeleteCasAsync(c, tx, autoId, version, row).ConfigureAwait(continueOnCapturedContext: false)))
			{
				throw new InvalidOperationException($"place delete after stack failed sqlId={autoId}");
			}
			result.Add(new MutationSnap
			{
				AutoId = autoId,
				DataId = peek.DataId,
				Location = peek.Location,
				SlotId = row.SlotId,
				ItemId = row.ItemId,
				Count = 0,
				Data = row.Data,
				Price = row.Price,
				RowVersion = version + 1,
				Deleted = true
			});
			return result;
		}
		if (!newSlot.HasValue)
		{
			throw new InvalidOperationException($"place plan remaining without free slot sqlId={autoId}");
		}
		await VacateDebugAtAsync(targetSlots, newSlot.Value, c, tx).ConfigureAwait(continueOnCapturedContext: false);
		if (remain != row.Count)
		{
			if (!(await UpdateCountCasAsync(c, tx, autoId, remain, version).ConfigureAwait(continueOnCapturedContext: false)))
			{
				throw new InvalidOperationException($"place shrink cas failed sqlId={autoId}");
			}
			version++;
			row.Count = remain;
		}
		if (!(await RelocateCasAsync(c, tx, autoId, targetDataId, targetLocation, newSlot.Value, version, row).ConfigureAwait(continueOnCapturedContext: false)))
		{
			throw new InvalidOperationException($"place relocate cas failed sqlId={autoId}");
		}
		version++;
		result.Add(new MutationSnap
		{
			AutoId = autoId,
			DataId = peek.DataId,
			Location = peek.Location,
			SlotId = row.SlotId,
			ItemId = row.ItemId,
			Count = 0,
			Data = planData,
			Price = planPrice,
			RowVersion = version,
			Deleted = true
		});
		result.Add(new MutationSnap
		{
			AutoId = autoId,
			DataId = targetDataId,
			Location = targetLocation,
			SlotId = newSlot.Value,
			ItemId = row.ItemId,
			Count = remain,
			Data = planData,
			Price = planPrice,
			RowVersion = version,
			Deleted = false
		});
		return result;
	}

	public static async Task<List<MutationSnap>> TradeTransferAsync(MySqlConnection c, MySqlTransaction tx, IReadOnlyList<TradeTransferLeg> legs)
	{
		if (legs == null || legs.Count == 0)
		{
			return new List<MutationSnap>();
		}
		List<(string DataId, string Location)> bags = new List<(string, string)>();
		foreach (TradeTransferLeg leg2 in legs)
		{
			if (leg2 != null)
			{
				AddBag(leg2.SourceDataId, leg2.SourceLocation);
				AddBag(leg2.TargetDataId, leg2.TargetLocation);
			}
		}
		bags.Sort(((string DataId, string Location) a, (string DataId, string Location) b) => CompareBag(a.DataId, a.Location, b.DataId, b.Location));
		Dictionary<string, List<SlotSnap>> locked = new Dictionary<string, List<SlotSnap>>(StringComparer.Ordinal);
		foreach (var item in bags)
		{
			string text = item.DataId + "\n" + item.Location;
			Dictionary<string, List<SlotSnap>> dictionary = locked;
			string key = text;
			dictionary[key] = await LoadSlotsForUpdateAsync(c, tx, item.DataId, item.Location).ConfigureAwait(continueOnCapturedContext: false);
		}
		int maxSlots = 35;
		if (Repository.InventoryMaxSlots.TryGetValue("inventory", out var value) && value > 0)
		{
			maxSlots = value;
		}
		List<(TradeTransferLeg Leg, SlotSnap Item, short OriginSlot)> staged = new List<(TradeTransferLeg, SlotSnap, short)>();
		List<SlotSnap> sourceSlots;
		for (int i = 0; i < legs.Count; i++)
		{
			TradeTransferLeg leg = legs[i];
			if (leg != null)
			{
				string key2 = leg.SourceDataId + "\n" + leg.SourceLocation;
				if (!locked.TryGetValue(key2, out sourceSlots))
				{
					throw new InvalidOperationException("trade transfer bag lock missing");
				}
				SlotSnap source = FindSqlSlot(sourceSlots, leg.SourceSlot);
				if (source == null)
				{
					throw new InventoryPlanFailedException("stale_slot", $"trade source empty data_id={leg.SourceDataId} loc={leg.SourceLocation} slot={leg.SourceSlot}");
				}
				if (source.AutoId != leg.ExpectedSqlId || source.Count != leg.ExpectedCount)
				{
					throw new InventoryPlanFailedException("stale_slot", $"trade source mismatch sqlId={source.AutoId}/{leg.ExpectedSqlId} count={source.Count}/{leg.ExpectedCount}");
				}
				short tempSlot = (short)(-32000 - i);
				if (!(await RelocateCasAsync(c, tx, source.AutoId, leg.SourceDataId, leg.SourceLocation, tempSlot, source.RowVersion, source, allowTradeReservation: true).ConfigureAwait(continueOnCapturedContext: false)))
				{
					throw new InvalidOperationException($"trade temp relocate cas failed sqlId={source.AutoId}");
				}
				sourceSlots.Remove(source);
				SlotSnap slotSnap = new SlotSnap
				{
					AutoId = source.AutoId,
					DataId = leg.SourceDataId,
					Location = leg.SourceLocation,
					ItemId = source.ItemId,
					Count = source.Count,
					Data = source.Data,
					Price = source.Price,
					SlotId = tempSlot,
					RowVersion = source.RowVersion + 1
				};
				sourceSlots.Add(slotSnap);
				staged.Add((leg, slotSnap, leg.SourceSlot));
				sourceSlots = null;
			}
		}
		Dictionary<string, HashSet<short>> reservedDest = new Dictionary<string, HashSet<short>>(StringComparer.Ordinal);
		List<MutationSnap> result = new List<MutationSnap>(staged.Count * 2);
		foreach (var item2 in staged)
		{
			TradeTransferLeg leg = item2.Leg;
			SlotSnap source = item2.Item;
			short tempSlot = item2.OriginSlot;
			string key3 = leg.SourceDataId + "\n" + leg.SourceLocation;
			string key4 = leg.TargetDataId + "\n" + leg.TargetLocation;
			if (!locked.TryGetValue(key3, out sourceSlots) || !locked.TryGetValue(key4, out List<SlotSnap> targetSlots))
			{
				throw new InvalidOperationException("trade transfer bag lock missing");
			}
			if (!reservedDest.TryGetValue(key4, out HashSet<short> value2))
			{
				value2 = (reservedDest[key4] = new HashSet<short>());
			}
			short destSlot = (leg.TargetSlot = PickFreeTradeSlot(targetSlots, leg.TargetSlot, value2, maxSlots));
			value2.Add(destSlot);
			await VacateDebugAtAsync(targetSlots, destSlot, c, tx).ConfigureAwait(continueOnCapturedContext: false);
			if (!(await RelocateCasAsync(c, tx, source.AutoId, leg.TargetDataId, leg.TargetLocation, destSlot, source.RowVersion, source, allowTradeReservation: true).ConfigureAwait(continueOnCapturedContext: false)))
			{
				throw new InvalidOperationException($"trade relocate cas failed sqlId={source.AutoId}");
			}
			sourceSlots.Remove(source);
			SlotSnap slotSnap2 = new SlotSnap
			{
				AutoId = source.AutoId,
				ItemId = source.ItemId,
				Count = source.Count,
				Data = source.Data,
				Price = source.Price,
				SlotId = destSlot,
				RowVersion = source.RowVersion + 1
			};
			targetSlots.Add(slotSnap2);
			result.Add(new MutationSnap
			{
				AutoId = source.AutoId,
				DataId = leg.SourceDataId,
				Location = leg.SourceLocation,
				SlotId = tempSlot,
				ItemId = source.ItemId,
				Count = 0,
				Data = source.Data,
				Price = source.Price,
				RowVersion = slotSnap2.RowVersion,
				Deleted = true
			});
			result.Add(new MutationSnap
			{
				AutoId = source.AutoId,
				DataId = leg.TargetDataId,
				Location = leg.TargetLocation,
				SlotId = destSlot,
				ItemId = source.ItemId,
				Count = source.Count,
				Data = source.Data,
				Price = source.Price,
				RowVersion = slotSnap2.RowVersion,
				Deleted = false
			});
			sourceSlots = null;
			targetSlots = null;
		}
		return result;
		void AddBag(string dataId, string location)
		{
			if (string.IsNullOrEmpty(dataId) || string.IsNullOrEmpty(location))
			{
				throw new ArgumentException("trade leg bag required");
			}
			for (int j = 0; j < bags.Count; j++)
			{
				if (string.Equals(bags[j].DataId, dataId, StringComparison.Ordinal) && string.Equals(bags[j].Location, location, StringComparison.Ordinal))
				{
					return;
				}
			}
			bags.Add((dataId, location));
		}
	}

	private static short PickFreeTradeSlot(List<SlotSnap> slots, short preferred, HashSet<short> reserved, int maxSlots)
	{
		if (preferred >= 0 && preferred < maxSlots && Free(preferred))
		{
			return preferred;
		}
		for (short num = 0; num < maxSlots; num++)
		{
			if (Free(num))
			{
				return num;
			}
		}
		throw new InventoryPlanFailedException("no_free_slot", $"trade target no free slot preferred={preferred} max={maxSlots}");
		bool Free(short slot)
		{
			if (reserved.Contains(slot))
			{
				return false;
			}
			SlotSnap slotSnap = FindSlot(slots, slot);
			if (slotSnap != null)
			{
				return IsDebugTombstone(slotSnap);
			}
			return true;
		}
	}

	public static async Task<List<MutationSnap>> DeleteSqlIdAsync(MySqlConnection c, MySqlTransaction tx, int autoId)
	{
		if (autoId <= 0)
		{
			throw new ArgumentOutOfRangeException("autoId");
		}
		SlotSnap row = await LoadByAutoIdForUpdateAsync(c, tx, autoId).ConfigureAwait(continueOnCapturedContext: false);
		if (row == null)
		{
			return new List<MutationSnap>();
		}
		if (!(await DeleteCasAsync(c, tx, autoId, row.RowVersion, row).ConfigureAwait(continueOnCapturedContext: false)))
		{
			throw new InvalidOperationException($"item delete cas failed sqlId={autoId}");
		}
		return new List<MutationSnap>
		{
			new MutationSnap
			{
				AutoId = autoId,
				DataId = row.DataId,
				Location = row.Location,
				SlotId = row.SlotId,
				ItemId = row.ItemId,
				Count = 0,
				Data = row.Data,
				Price = row.Price,
				RowVersion = row.RowVersion + 1,
				Deleted = true
			}
		};
	}

	public static async Task<List<MutationSnap>> PurgeBagAsync(MySqlConnection c, MySqlTransaction tx, string dataId)
	{
		if (string.IsNullOrEmpty(dataId))
		{
			return new List<MutationSnap>();
		}
		List<MutationSnap> snaps = new List<MutationSnap>();
		await using (MySqlCommand select = new MySqlCommand("SELECT `auto_id`,`location`,`slotId`,`item_id`,`item_count`,`item_data`,`row_version` FROM `items_data` WHERE `data_id`=@d FOR UPDATE", c, tx))
		{
			select.Parameters.AddWithValue("@d", dataId);
			await using MySqlDataReader reader = await select.ExecuteReaderAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			while (await reader.ReadAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
			{
				snaps.Add(new MutationSnap
				{
					AutoId = reader.GetInt32(0),
					DataId = dataId,
					Location = (reader.IsDBNull(1) ? "" : reader.GetString(1)),
					SlotId = (short)(reader.IsDBNull(2) ? (-1) : reader.GetInt16(2)),
					ItemId = (short)((!reader.IsDBNull(3)) ? reader.GetInt16(3) : 0),
					Count = 0,
					Data = (reader.IsDBNull(5) ? null : reader.GetString(5)),
					Price = 0,
					RowVersion = (reader.IsDBNull(6) ? 1 : reader.GetUInt64(6)) + 1,
					Deleted = true
				});
			}
		}
		if (snaps.Count == 0)
		{
			return snaps;
		}
		await MedicalBagService.ValidatePurgeAsync(c, tx, dataId, snaps).ConfigureAwait(continueOnCapturedContext: false);
		await using (MySqlCommand select = new MySqlCommand("DELETE FROM `items_data` WHERE `data_id`=@d", c, tx))
		{
			select.Parameters.AddWithValue("@d", dataId);
			await select.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
		}
		return snaps;
	}

	public static async Task<LedgerResult> MoveAtomicAsync(MySqlConnection c, MySqlTransaction tx, string sourceDataId, string sourceLocation, short sourceSlotId, int moveCount, string targetDataId, string targetLocation, short targetSlotId, int targetMaxSlots, bool stack = true, string? sourceDataOverride = null, int expectedSqlId = 0)
	{
		if (moveCount <= 0)
		{
			throw new ArgumentOutOfRangeException("moveCount");
		}
		if (targetMaxSlots <= 0 || targetSlotId < -1 || targetSlotId >= targetMaxSlots)
		{
			throw new InvalidOperationException($"target slot out of range slot={targetSlotId} max={targetMaxSlots}");
		}
		bool sameBag = string.Equals(sourceDataId, targetDataId, StringComparison.Ordinal) && string.Equals(sourceLocation, targetLocation, StringComparison.Ordinal);
		if (sameBag && sourceSlotId == targetSlotId)
		{
			return LedgerResult.Success(new List<MutationSnap>());
		}
		List<SlotSnap> sourceSlots;
		List<SlotSnap> targetSlots;
		if (sameBag)
		{
			sourceSlots = await LoadSlotsForUpdateAsync(c, tx, sourceDataId, sourceLocation).ConfigureAwait(continueOnCapturedContext: false);
			targetSlots = sourceSlots;
		}
		else if (CompareBag(sourceDataId, sourceLocation, targetDataId, targetLocation) <= 0)
		{
			sourceSlots = await LoadSlotsForUpdateAsync(c, tx, sourceDataId, sourceLocation).ConfigureAwait(continueOnCapturedContext: false);
			targetSlots = await LoadSlotsForUpdateAsync(c, tx, targetDataId, targetLocation).ConfigureAwait(continueOnCapturedContext: false);
		}
		else
		{
			targetSlots = await LoadSlotsForUpdateAsync(c, tx, targetDataId, targetLocation).ConfigureAwait(continueOnCapturedContext: false);
			sourceSlots = await LoadSlotsForUpdateAsync(c, tx, sourceDataId, sourceLocation).ConfigureAwait(continueOnCapturedContext: false);
		}
		SlotSnap ghost = FindRamOnly(sourceSlots, sourceSlotId);
		SlotSnap source = await ResolveSqlSlotAsync(c, tx, sourceSlots, sourceSlotId, sameBag ? null : targetSlots).ConfigureAwait(continueOnCapturedContext: false);
		if (source == null)
		{
			if (expectedSqlId > 0)
			{
				return LedgerResult.Fail("source_changed");
			}
			if (ghost != null && ghost.AutoId > 0)
			{
				return LedgerResult.Success(new List<MutationSnap>
				{
					new MutationSnap
					{
						AutoId = ghost.AutoId,
						DataId = ghost.DataId,
						Location = ghost.Location,
						SlotId = ghost.SlotId,
						ItemId = ghost.ItemId,
						Count = 0,
						Data = ghost.Data,
						Price = ghost.Price,
						RowVersion = 1uL,
						Deleted = true
					}
				});
			}
			return LedgerResult.Fail($"source slot empty data_id={sourceDataId} loc={sourceLocation} slot={sourceSlotId}");
		}
		if (expectedSqlId > 0 && source.AutoId != expectedSqlId)
		{
			return LedgerResult.Fail("source_changed");
		}
		if (targetSlotId == -1)
		{
			if (sameBag || moveCount > source.Count)
			{
				return LedgerResult.Fail("invalid_auto_move");
			}
			if (!string.Equals(source.DataId, sourceDataId, StringComparison.Ordinal) || !string.Equals(source.Location, sourceLocation, StringComparison.Ordinal) || source.SlotId != sourceSlotId)
			{
				return LedgerResult.Fail("source_changed");
			}
			List<InventorySlotSnapshot> existing = new List<InventorySlotSnapshot>();
			Dictionary<int, SlotSnap> bySql = new Dictionary<int, SlotSnap>();
			CollectPlanSlots(targetSlots, existing, bySql);
			if (!InventorySlotPlanner.TryPlan(existing, (ItemId)source.ItemId, moveCount, sourceDataOverride ?? source.Data, targetMaxSlots, stack, source.Price, out List<InventorySlotPlanStep> steps, out string failReason))
			{
				return LedgerResult.Fail(failReason);
			}
			List<MutationSnap> snaps = new List<MutationSnap>();
			foreach (InventorySlotPlanStep item in steps)
			{
				LedgerResult result = await MoveAtomicAsync(c, tx, sourceDataId, sourceLocation, sourceSlotId, item.CountDelta, targetDataId, targetLocation, (short)item.SlotId, targetMaxSlots, stack, sourceDataOverride, source.AutoId).ConfigureAwait(continueOnCapturedContext: false);
				if (!result.Ok)
				{
					return result;
				}
				snaps.AddRange(result.Snaps);
			}
			return LedgerResult.Success(snaps);
		}
		string fromDataId = (string.IsNullOrEmpty(source.DataId) ? sourceDataId : source.DataId);
		string fromLocation = (string.IsNullOrEmpty(source.Location) ? sourceLocation : source.Location);
		short fromSlot = source.SlotId;
		if (string.Equals(fromDataId, targetDataId, StringComparison.Ordinal) && string.Equals(fromLocation, targetLocation, StringComparison.Ordinal) && fromSlot == targetSlotId)
		{
			List<MutationSnap> list = new List<MutationSnap>();
			AddGhostClear(list, ghost, source, targetDataId, targetLocation, targetSlotId);
			list.Add(new MutationSnap
			{
				AutoId = source.AutoId,
				DataId = fromDataId,
				Location = fromLocation,
				SlotId = fromSlot,
				ItemId = source.ItemId,
				Count = source.Count,
				Data = source.Data,
				Price = source.Price,
				RowVersion = source.RowVersion,
				Deleted = false
			});
			return LedgerResult.Success(list);
		}
		if (moveCount > source.Count)
		{
			throw new InvalidOperationException($"move count exceeds source sqlId={source.AutoId} have={source.Count} want={moveCount}");
		}
		if (!MaterialSupplyRules.CanStore((ItemId)source.ItemId, targetDataId, targetLocation))
		{
			return LedgerResult.Fail("invalid_item");
		}
		MedicalBagService.ValidateDestination((ItemId)source.ItemId, targetLocation);
		await MedicalBagService.ValidateContainerOwnerAsync(c, tx, targetDataId, targetLocation).ConfigureAwait(continueOnCapturedContext: false);
		if (sourceDataOverride != null)
		{
			if (!(await UpdateDataCasAsync(c, tx, source.AutoId, sourceDataOverride, source.RowVersion).ConfigureAwait(continueOnCapturedContext: false)))
			{
				throw new InvalidOperationException($"item data cas failed sqlId={source.AutoId}");
			}
			source.Data = sourceDataOverride;
			source.RowVersion++;
		}
		SlotSnap target = FindSqlSlot(targetSlots, targetSlotId);
		if (target == null)
		{
			SlotSnap slotSnap = FindRamOnly(targetSlots, targetSlotId);
			if (slotSnap != null && slotSnap.AutoId > 0 && slotSnap.AutoId != source.AutoId)
			{
				return LedgerResult.Fail($"target ram occupied data_id={targetDataId} loc={targetLocation} slot={targetSlotId}");
			}
		}
		if (target != null && IsDebugTombstone(target))
		{
			await VacateDebugAtAsync(targetSlots, targetSlotId, c, tx).ConfigureAwait(continueOnCapturedContext: false);
			target = null;
		}
		List<MutationSnap> result2 = new List<MutationSnap>(2);
		ItemId itemId = (ItemId)source.ItemId;
		if (target == null)
		{
			if (moveCount == source.Count)
			{
				if (!(await RelocateCasAsync(c, tx, source.AutoId, targetDataId, targetLocation, targetSlotId, source.RowVersion, source).ConfigureAwait(continueOnCapturedContext: false)))
				{
					throw new InvalidOperationException($"item relocate cas failed sqlId={source.AutoId}");
				}
				result2.Add(new MutationSnap
				{
					AutoId = source.AutoId,
					DataId = fromDataId,
					Location = fromLocation,
					SlotId = fromSlot,
					ItemId = source.ItemId,
					Count = 0,
					Data = source.Data,
					Price = source.Price,
					RowVersion = source.RowVersion + 1,
					Deleted = true
				});
				result2.Add(new MutationSnap
				{
					AutoId = source.AutoId,
					DataId = targetDataId,
					Location = targetLocation,
					SlotId = targetSlotId,
					ItemId = source.ItemId,
					Count = source.Count,
					Data = source.Data,
					Price = source.Price,
					RowVersion = source.RowVersion + 1,
					Deleted = false
				});
				AddGhostClear(result2, ghost, source, targetDataId, targetLocation, targetSlotId);
				return LedgerResult.Success(result2);
			}
			await MedicalBagService.ValidateInsertionAsync(c, tx, targetDataId, targetLocation, targetSlotId, itemId).ConfigureAwait(continueOnCapturedContext: false);
			int sqlId = await Items.InsertItemInTxAsync(c, tx, targetDataId, source.ItemId, moveCount, source.Data, targetLocation, targetSlotId).ConfigureAwait(continueOnCapturedContext: false);
			int remain = source.Count - moveCount;
			if (!(await UpdateCountCasAsync(c, tx, source.AutoId, remain, source.RowVersion).ConfigureAwait(continueOnCapturedContext: false)))
			{
				throw new InvalidOperationException($"item row_version cas failed sqlId={source.AutoId}");
			}
			result2.Add(new MutationSnap
			{
				AutoId = source.AutoId,
				DataId = fromDataId,
				Location = fromLocation,
				SlotId = fromSlot,
				ItemId = source.ItemId,
				Count = remain,
				Data = source.Data,
				Price = source.Price,
				RowVersion = source.RowVersion + 1,
				Deleted = false
			});
			result2.Add(new MutationSnap
			{
				AutoId = sqlId,
				DataId = targetDataId,
				Location = targetLocation,
				SlotId = targetSlotId,
				ItemId = source.ItemId,
				Count = moveCount,
				Data = source.Data,
				Price = source.Price,
				RowVersion = 1uL,
				Deleted = false
			});
			AddGhostClear(result2, ghost, source, targetDataId, targetLocation, targetSlotId);
			return LedgerResult.Success(result2);
		}
		if (!stack || !InventorySlotPlanner.CanStackOnto((ItemId)target.ItemId, target.Data, target.Price, itemId, source.Data, source.Price))
		{
			return LedgerResult.Fail($"target slot occupied data_id={targetDataId} loc={targetLocation} slot={targetSlotId}");
		}
		if (!Repository.ItemsInfo.TryGetValue(itemId, out ItemsInfo value) || value.Stack <= 0)
		{
			throw new InvalidOperationException($"item stack info missing item={(int)itemId}");
		}
		int num = Math.Max(1, value.Stack) - target.Count;
		if (num <= 0 || moveCount > num)
		{
			throw new InvalidOperationException($"target stack full sqlId={target.AutoId} space={num} want={moveCount}");
		}
		int newTargetCount = target.Count + moveCount;
		if (!(await UpdateCountCasAsync(c, tx, target.AutoId, newTargetCount, target.RowVersion).ConfigureAwait(continueOnCapturedContext: false)))
		{
			throw new InvalidOperationException($"item row_version cas failed sqlId={target.AutoId}");
		}
		result2.Add(new MutationSnap
		{
			AutoId = target.AutoId,
			DataId = targetDataId,
			Location = targetLocation,
			SlotId = targetSlotId,
			ItemId = target.ItemId,
			Count = newTargetCount,
			Data = target.Data,
			Price = target.Price,
			RowVersion = target.RowVersion + 1,
			Deleted = false
		});
		int newSourceCount = source.Count - moveCount;
		if (newSourceCount <= 0)
		{
			if (!(await DeleteCasAsync(c, tx, source.AutoId, source.RowVersion, source).ConfigureAwait(continueOnCapturedContext: false)))
			{
				throw new InvalidOperationException($"item delete cas failed sqlId={source.AutoId}");
			}
			result2.Add(new MutationSnap
			{
				AutoId = source.AutoId,
				DataId = fromDataId,
				Location = fromLocation,
				SlotId = fromSlot,
				ItemId = source.ItemId,
				Count = 0,
				Data = source.Data,
				Price = source.Price,
				RowVersion = source.RowVersion + 1,
				Deleted = true
			});
		}
		else
		{
			if (!(await UpdateCountCasAsync(c, tx, source.AutoId, newSourceCount, source.RowVersion).ConfigureAwait(continueOnCapturedContext: false)))
			{
				throw new InvalidOperationException($"item row_version cas failed sqlId={source.AutoId}");
			}
			result2.Add(new MutationSnap
			{
				AutoId = source.AutoId,
				DataId = fromDataId,
				Location = fromLocation,
				SlotId = fromSlot,
				ItemId = source.ItemId,
				Count = newSourceCount,
				Data = source.Data,
				Price = source.Price,
				RowVersion = source.RowVersion + 1,
				Deleted = false
			});
		}
		AddGhostClear(result2, ghost, source, targetDataId, targetLocation, targetSlotId);
		return LedgerResult.Success(result2);
	}

	private static bool IsDebugTombstone(SlotSnap slot)
	{
		if (slot.AutoId > 0)
		{
			return slot.ItemId == 0;
		}
		return false;
	}

	private static SlotSnap? FindDebugTombstone(List<SlotSnap> slots, int slotId)
	{
		foreach (SlotSnap slot in slots)
		{
			if (slot.SlotId == slotId && IsDebugTombstone(slot))
			{
				return slot;
			}
		}
		return null;
	}

	private static async Task VacateDebugAtAsync(List<SlotSnap> slots, short slotId, MySqlConnection c, MySqlTransaction tx)
	{
		SlotSnap tomb = FindDebugTombstone(slots, slotId);
		if (tomb != null)
		{
			if (!(await DeleteCasAsync(c, tx, tomb.AutoId, tomb.RowVersion, tomb).ConfigureAwait(continueOnCapturedContext: false)))
			{
				throw new InvalidOperationException($"tombstone delete cas failed sqlId={tomb.AutoId} v={tomb.RowVersion}");
			}
			Items.MarkItemDeleted(tomb.AutoId);
			slots.Remove(tomb);
		}
	}

	private static async Task<bool> ReviveTombstoneCasAsync(MySqlConnection c, MySqlTransaction tx, int autoId, short itemId, int count, string? itemData, ulong rowVersion)
	{
		if (count < 0)
		{
			throw new InvalidOperationException($"item_count cannot be negative sqlId={autoId} count={count}");
		}
		bool result;
		await using (MySqlCommand cmd = new MySqlCommand("UPDATE `items_data` SET `item_id`=@iid, `item_count`=@c, `item_data`=@d, `row_version`=`row_version`+1 WHERE `auto_id`=@id AND `item_id`=@dbg AND `row_version`=@v", c, tx))
		{
			cmd.Parameters.AddWithValue("@iid", itemId);
			cmd.Parameters.AddWithValue("@c", count);
			cmd.Parameters.AddWithValue("@d", ((object)itemData) ?? ((object)DBNull.Value));
			cmd.Parameters.AddWithValue("@id", autoId);
			cmd.Parameters.AddWithValue("@dbg", (short)0);
			cmd.Parameters.AddWithValue("@v", rowVersion);
			result = await cmd.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false) == 1;
		}
		return result;
	}

	private static async Task<MutationSnap> InsertOrReviveAsync(MySqlConnection c, MySqlTransaction tx, List<SlotSnap> slots, string dataId, string location, short slotId, ItemId itemId, int count, string? itemData, int price, int? fixedAutoId = null)
	{
		itemId = InventoryItemRetirement.Resolve(itemId);
		MaterialSupplyRules.ValidateDestination(itemId, dataId, location);
		if (InventoryItemRetirement.IsRemoved(itemId))
		{
			throw new InventoryPlanFailedException("unknown_item", $"Item {(int)itemId} has been retired");
		}
		if (!fixedAutoId.HasValue && string.IsNullOrEmpty(itemData) && MedicalItemService.IsDefibrillator(itemId))
		{
			itemData = MedicalItemService.GetInitialDefibrillatorCharges(itemId).ToString();
		}
		await MedicalBagService.ValidateInsertionAsync(c, tx, dataId, location, slotId, itemId, fixedAutoId.GetValueOrDefault()).ConfigureAwait(continueOnCapturedContext: false);
		SlotSnap tomb = FindDebugTombstone(slots, slotId);
		if (tomb != null)
		{
			if (!(await ReviveTombstoneCasAsync(c, tx, tomb.AutoId, (short)itemId, count, itemData, tomb.RowVersion).ConfigureAwait(continueOnCapturedContext: false)))
			{
				throw new InvalidOperationException($"tombstone revive cas failed sqlId={tomb.AutoId} v={tomb.RowVersion}");
			}
			Items.ClearItemDeleted(tomb.AutoId);
			tomb.ItemId = (short)itemId;
			tomb.Count = count;
			tomb.Data = itemData;
			tomb.Price = price;
			tomb.RowVersion++;
			return new MutationSnap
			{
				AutoId = tomb.AutoId,
				DataId = dataId,
				Location = location,
				SlotId = slotId,
				ItemId = (short)itemId,
				Count = count,
				Data = itemData,
				Price = price,
				RowVersion = tomb.RowVersion,
				Deleted = false
			};
		}
		int autoId;
		if (fixedAutoId.HasValue)
		{
			int reuseId = fixedAutoId.GetValueOrDefault();
			if (reuseId > 0)
			{
				await Items.InsertItemInTxAsync(c, tx, reuseId, dataId, (short)itemId, count, itemData, location, slotId).ConfigureAwait(continueOnCapturedContext: false);
				autoId = reuseId;
				goto IL_049b;
			}
		}
		autoId = await Items.InsertItemInTxAsync(c, tx, dataId, (short)itemId, count, itemData, location, slotId).ConfigureAwait(continueOnCapturedContext: false);
		goto IL_049b;
		IL_049b:
		slots.Add(new SlotSnap
		{
			AutoId = autoId,
			DataId = dataId,
			Location = location,
			ItemId = (short)itemId,
			Count = count,
			Data = itemData,
			Price = price,
			SlotId = slotId,
			RowVersion = 1uL
		});
		return new MutationSnap
		{
			AutoId = autoId,
			DataId = dataId,
			Location = location,
			SlotId = slotId,
			ItemId = (short)itemId,
			Count = count,
			Data = itemData,
			Price = price,
			RowVersion = 1uL,
			Deleted = false
		};
	}

	private static int CompareBag(string dataIdA, string locationA, string dataIdB, string locationB)
	{
		int num = string.CompareOrdinal(dataIdA, dataIdB);
		if (num == 0)
		{
			return string.CompareOrdinal(locationA, locationB);
		}
		return num;
	}

	private static SlotSnap? FindSlot(List<SlotSnap> slots, short slotId)
	{
		foreach (SlotSnap slot in slots)
		{
			if (slot.SlotId == slotId)
			{
				return slot;
			}
		}
		return null;
	}

	private static SlotSnap? FindSqlSlot(List<SlotSnap> slots, short slotId)
	{
		foreach (SlotSnap slot in slots)
		{
			if (!slot.RamOnly && slot.SlotId == slotId)
			{
				return slot;
			}
		}
		return null;
	}

	private static SlotSnap? FindRamOnly(List<SlotSnap> slots, short slotId)
	{
		foreach (SlotSnap slot in slots)
		{
			if (slot.RamOnly && slot.SlotId == slotId)
			{
				return slot;
			}
		}
		return null;
	}

	private static SlotSnap? FindByAutoId(List<SlotSnap> slots, int autoId)
	{
		if (autoId <= 0)
		{
			return null;
		}
		foreach (SlotSnap slot in slots)
		{
			if (!slot.RamOnly && slot.AutoId == autoId)
			{
				return slot;
			}
		}
		return null;
	}

	private static async Task<SlotSnap?> ResolveSqlSlotAsync(MySqlConnection c, MySqlTransaction tx, List<SlotSnap> slots, short slotId, List<SlotSnap>? other = null)
	{
		SlotSnap slotSnap = FindSqlSlot(slots, slotId);
		if (slotSnap != null)
		{
			return slotSnap;
		}
		SlotSnap slotSnap2 = FindRamOnly(slots, slotId);
		if (slotSnap2 == null || slotSnap2.AutoId <= 0)
		{
			return null;
		}
		slotSnap = FindByAutoId(slots, slotSnap2.AutoId);
		if (slotSnap == null && other != null && other != slots)
		{
			slotSnap = FindByAutoId(other, slotSnap2.AutoId);
		}
		if (slotSnap != null)
		{
			return slotSnap;
		}
		return await LoadByAutoIdForUpdateAsync(c, tx, slotSnap2.AutoId).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static void CollectPlanSlots(List<SlotSnap> slots, List<InventorySlotSnapshot> existing, Dictionary<int, SlotSnap> bySql, int skipAutoId = 0)
	{
		foreach (SlotSnap slot in slots)
		{
			if (slot.RamOnly)
			{
				if (slot.SlotId >= 0)
				{
					existing.Add(new InventorySlotSnapshot
					{
						SqlId = 0,
						SlotId = slot.SlotId,
						ItemId = (ItemId)slot.ItemId,
						Count = slot.Count,
						Data = slot.Data,
						Price = slot.Price
					});
				}
			}
			else if (skipAutoId <= 0 || slot.AutoId != skipAutoId)
			{
				if (slot.AutoId > 0)
				{
					bySql[slot.AutoId] = slot;
				}
				existing.Add(new InventorySlotSnapshot
				{
					SqlId = slot.AutoId,
					SlotId = slot.SlotId,
					ItemId = (ItemId)slot.ItemId,
					Count = slot.Count,
					Data = slot.Data,
					Price = slot.Price
				});
			}
		}
	}

	private static void AddOriginClear(List<MutationSnap> result, SlotSnap item, string uiDataId, string uiLocation, short uiSlot, string placeDataId, string placeLocation, short placeSlot)
	{
		if (item.AutoId > 0 && !string.IsNullOrEmpty(item.DataId) && !string.IsNullOrEmpty(item.Location) && (item.SlotId != uiSlot || !string.Equals(item.DataId, uiDataId, StringComparison.Ordinal) || !string.Equals(item.Location, uiLocation, StringComparison.Ordinal)) && (item.SlotId != placeSlot || !string.Equals(item.DataId, placeDataId, StringComparison.Ordinal) || !string.Equals(item.Location, placeLocation, StringComparison.Ordinal)))
		{
			result.Add(new MutationSnap
			{
				AutoId = item.AutoId,
				DataId = item.DataId,
				Location = item.Location,
				SlotId = item.SlotId,
				ItemId = item.ItemId,
				Count = 0,
				Data = item.Data,
				Price = item.Price,
				RowVersion = item.RowVersion,
				Deleted = true
			});
		}
	}

	private static void AddGhostClear(List<MutationSnap> result, SlotSnap? ghost, SlotSnap source, string destDataId, string destLocation, short destSlot)
	{
		if (ghost != null && ghost.RamOnly && ghost.AutoId > 0 && ghost.AutoId == source.AutoId && !string.IsNullOrEmpty(ghost.DataId) && !string.IsNullOrEmpty(ghost.Location) && (ghost.SlotId != source.SlotId || !string.Equals(ghost.DataId, source.DataId, StringComparison.Ordinal) || !string.Equals(ghost.Location, source.Location, StringComparison.Ordinal)) && (ghost.SlotId != destSlot || !string.Equals(ghost.DataId, destDataId, StringComparison.Ordinal) || !string.Equals(ghost.Location, destLocation, StringComparison.Ordinal)))
		{
			result.Add(new MutationSnap
			{
				AutoId = ghost.AutoId,
				DataId = ghost.DataId,
				Location = ghost.Location,
				SlotId = ghost.SlotId,
				ItemId = ghost.ItemId,
				Count = 0,
				Data = ghost.Data,
				Price = ghost.Price,
				RowVersion = source.RowVersion + 1,
				Deleted = true
			});
		}
	}

	private static async Task<SlotSnap?> PeekBagByAutoIdAsync(MySqlConnection c, MySqlTransaction tx, int autoId)
	{
		SlotSnap result;
		await using (MySqlCommand cmd = new MySqlCommand("SELECT `data_id`,`location` FROM `items_data` WHERE `auto_id`=@id", c, tx))
		{
			cmd.Parameters.AddWithValue("@id", autoId);
			SlotSnap slotSnap;
			await using (MySqlDataReader reader = await cmd.ExecuteReaderAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
			{
				slotSnap = ((await reader.ReadAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false)) ? new SlotSnap
				{
					AutoId = autoId,
					DataId = (reader.IsDBNull(0) ? "" : reader.GetString(0)),
					Location = (reader.IsDBNull(1) ? "" : reader.GetString(1))
				} : null);
			}
			result = slotSnap;
		}
		return result;
	}

	private static async Task<SlotSnap?> LoadByAutoIdForUpdateAsync(MySqlConnection c, MySqlTransaction tx, int autoId)
	{
		SlotSnap result;
		await using (MySqlCommand cmd = new MySqlCommand("SELECT `auto_id`,`item_id`,`item_count`,`item_data`,`slotId`,`row_version`,`data_id`,`location` FROM `items_data` WHERE `auto_id`=@id FOR UPDATE", c, tx))
		{
			cmd.Parameters.AddWithValue("@id", autoId);
			SlotSnap slotSnap;
			await using (MySqlDataReader reader = await cmd.ExecuteReaderAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
			{
				if (!(await reader.ReadAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false)))
				{
					slotSnap = null;
				}
				else
				{
					short itemId = (short)((!reader.IsDBNull(1)) ? reader.GetInt16(1) : 0);
					slotSnap = new SlotSnap
					{
						AutoId = reader.GetInt32(0),
						ItemId = itemId,
						Count = ((!reader.IsDBNull(2)) ? reader.GetInt32(2) : 0),
						Data = (reader.IsDBNull(3) ? null : reader.GetString(3)),
						Price = 0,
						SlotId = (short)(reader.IsDBNull(4) ? (-1) : reader.GetInt16(4)),
						RowVersion = (reader.IsDBNull(5) ? 1 : reader.GetUInt64(5)),
						DataId = (reader.IsDBNull(6) ? "" : reader.GetString(6)),
						Location = (reader.IsDBNull(7) ? "" : reader.GetString(7))
					};
				}
			}
			result = slotSnap;
		}
		return result;
	}

	private static async Task<bool> UpdateCountCasAsync(MySqlConnection c, MySqlTransaction tx, int autoId, int newCount, ulong rowVersion)
	{
		StationaryShieldService.RequireMutationAllowed(autoId);
		if (newCount < 0)
		{
			throw new InvalidOperationException($"item_count cannot be negative sqlId={autoId} count={newCount}");
		}
		bool result;
		await using (MySqlCommand cmd = new MySqlCommand("UPDATE `items_data` SET `item_count`=@c, `row_version`=`row_version`+1 WHERE `auto_id`=@id AND `row_version`=@v", c, tx))
		{
			cmd.Parameters.AddWithValue("@c", newCount);
			cmd.Parameters.AddWithValue("@id", autoId);
			cmd.Parameters.AddWithValue("@v", rowVersion);
			result = await cmd.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false) == 1;
		}
		return result;
	}

	private static async Task<bool> UpdateDataCasAsync(MySqlConnection c, MySqlTransaction tx, int autoId, string? itemData, ulong rowVersion)
	{
		StationaryShieldService.RequireMutationAllowed(autoId);
		bool result;
		await using (MySqlCommand cmd = new MySqlCommand("UPDATE `items_data` SET `item_data`=@d, `row_version`=`row_version`+1 WHERE `auto_id`=@id AND `row_version`=@v", c, tx))
		{
			cmd.Parameters.AddWithValue("@d", ((object)itemData) ?? ((object)DBNull.Value));
			cmd.Parameters.AddWithValue("@id", autoId);
			cmd.Parameters.AddWithValue("@v", rowVersion);
			result = await cmd.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false) == 1;
		}
		return result;
	}

	private static async Task<bool> DeleteCasAsync(MySqlConnection c, MySqlTransaction tx, int autoId, ulong rowVersion, SlotSnap row)
	{
		StationaryShieldService.RequireMutationAllowed(autoId);
		await MedicalBagService.ValidateDeletionAsync(c, tx, row).ConfigureAwait(continueOnCapturedContext: false);
		bool result;
		await using (MySqlCommand cmd = new MySqlCommand("DELETE FROM `items_data` WHERE `auto_id`=@id AND `row_version`=@v", c, tx))
		{
			cmd.Parameters.AddWithValue("@id", autoId);
			cmd.Parameters.AddWithValue("@v", rowVersion);
			result = await cmd.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false) == 1;
		}
		return result;
	}

	private static async Task<bool> RelocateCasAsync(MySqlConnection c, MySqlTransaction tx, int autoId, string dataId, string location, short slotId, ulong rowVersion, SlotSnap row, bool allowTradeReservation = false)
	{
		if (autoId <= 0)
		{
			throw new InventoryPlanFailedException("stale_slot", $"item relocate missing sqlId={autoId}");
		}
		StationaryShieldService.RequireMutationAllowed(autoId);
		Items.RequireDataId(dataId);
		MaterialSupplyRules.ValidateDestination((ItemId)row.ItemId, dataId, location);
		await MedicalBagService.ValidateRelocationAsync(c, tx, row, dataId, location, slotId, allowTradeReservation).ConfigureAwait(continueOnCapturedContext: false);
		bool result;
		await using (MySqlCommand cmd = new MySqlCommand("UPDATE `items_data` SET `data_id`=@d, `location`=@l, `slotId`=@s, `row_version`=`row_version`+1 WHERE `auto_id`=@id AND `row_version`=@v", c, tx))
		{
			cmd.Parameters.AddWithValue("@d", dataId);
			cmd.Parameters.AddWithValue("@l", location);
			cmd.Parameters.AddWithValue("@s", slotId);
			cmd.Parameters.AddWithValue("@id", autoId);
			cmd.Parameters.AddWithValue("@v", rowVersion);
			result = await cmd.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false) == 1;
		}
		return result;
	}
}
