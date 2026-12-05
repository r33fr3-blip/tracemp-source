using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MySqlConnector;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.Database.Models;
using NeptuneEvo.Fractions.SupplyRequests;
using NeptuneEvo.Inventory;
using NeptuneEvo.Utils;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Redage.SDK;
using Redage.SDK.Models;

namespace NeptuneEvo.Chars;

public static class InventoryDomainService
{
	public sealed class ExecuteResult
	{
		public bool Ok;

		public string? Error;

		public List<ItemLedger.MutationSnap> Snaps = new List<ItemLedger.MutationSnap>();

		public string? ResultJson;
	}

	public sealed class WarehouseGrantLine
	{
		public ItemId ItemId;

		public int Count;

		public string? Data;
	}

	private sealed class ProjectPayload
	{
		public string OperationKey = "";

		public List<ItemLedger.MutationSnap> Snaps = new List<ItemLedger.MutationSnap>();

		public bool RefreshFromSql;
	}

	public const string Domain = "inventory";

	public const string OutboxPrefix = "inventory:project:";

	private static readonly nLog Log = new nLog("Chars.InventoryDomainService");

	private static long _operationSeq;

	public static void Register()
	{
		EconomyEffects.Register("inventory:project:", HandleProjectOutboxAsync);
	}

	public static async Task<ExecuteResult> ExecuteAsync(string operationKey, string operationType, int actorUuid, IEnumerable<string> bagKeys, Func<MySqlConnection, MySqlTransaction, Task<(List<ItemLedger.MutationSnap> Snaps, string? ResultJson)>> work, string? payloadJson = null, bool recordOperation = false, bool projectViaOutbox = false, bool refreshProjectionFromSql = false)
	{
		if (InventoryWriteChannel.IsStopped)
		{
			return FailStopped(operationKey);
		}
		try
		{
			Func<CancellationToken, Task<ExecuteResult>> work2 = (CancellationToken ct) => ExecuteInnerAsync(operationKey, operationType, actorUuid, work, payloadJson, recordOperation, projectViaOutbox, ct, null, null, null, refreshProjectionFromSql);
			string operationKey2 = operationKey;
			return (await InventoryWriteChannel.RunAsync(bagKeys, work2, default, operationKey2).ConfigureAwait(continueOnCapturedContext: false)) ?? Fail(InventoryWriteChannel.IsStopped ? "channel_stopped" : "channel_null");
		}
		catch (InventoryWriteChannelStoppedException)
		{
			return FailStopped(operationKey);
		}
		catch (InventoryWriteChannelTimeoutException ex2)
		{
			Log.Write($"ExecuteAsync timeout op={operationKey} mayHaveCommitted={ex2.WorkMayHaveCommitted}");
			if (!ex2.WorkMayHaveCommitted)
			{
				return Fail("timeout");
			}
			using CancellationTokenSource recovery = new CancellationTokenSource(5000);
			using (SqlExecutionScope.Enter(recovery.Token))
			{
				InventoryOperationResolveResult inventoryOperationResolveResult = await InventoryOperationResolver.ResolveAsync(operationKey, projectIfCommitted: false, operationType, payloadJson, actorUuid).ConfigureAwait(continueOnCapturedContext: false);
				if (inventoryOperationResolveResult.Ok)
				{
					return new ExecuteResult
					{
						Ok = true,
						Snaps = inventoryOperationResolveResult.Snaps,
						ResultJson = inventoryOperationResolveResult.ResultJson
					};
				}
				return Fail((inventoryOperationResolveResult.Status == InventoryOperationResolveStatus.Missing) ? "timeout_unknown" : $"timeout_{inventoryOperationResolveResult.Status}");
			}
		}
		catch (Exception ex3)
		{
			Log.Write($"ExecuteAsync Exception op={operationKey}: {ex3}");
			return Fail(ex3.GetType().Name);
		}
	}

	public static Task EnqueueProjectionInTransactionAsync(MySqlConnection connection, MySqlTransaction tx, string operationKey, List<ItemLedger.MutationSnap> snaps, bool refreshFromSql = false)
	{
		return EconomyEffects.EnqueueInTransaction(connection, tx, "inventory", operationKey, "inventory:project:" + operationKey, JsonConvert.SerializeObject(new ProjectPayload
		{
			OperationKey = operationKey,
			Snaps = snaps,
			RefreshFromSql = (refreshFromSql || snaps.Any((ItemLedger.MutationSnap snap) => MaterialSupplyRules.IsCargo((ItemId)snap.ItemId)))
		}));
	}

	public static async Task ApplyLocalProjectionAsync(List<ItemLedger.MutationSnap> snaps)
	{
		if (snaps == null || snaps.Count == 0)
		{
			return;
		}
		await ItemRamHydrator.HydrateCommittedAsync(GroupSnaps(snaps)).ConfigureAwait(continueOnCapturedContext: false);
		foreach (ItemLedger.MutationSnap snap in snaps)
		{
			if (snap != null && snap.AutoId > 0)
			{
				Items.ClearItemBusy(snap.AutoId);
				if (snap.Deleted)
				{
					Items.ClearItemDeleted(snap.AutoId);
				}
				else
				{
					Items.ClearPendingInsert(snap.AutoId);
				}
			}
		}
	}

	public static async Task<IReadOnlyList<int>> ReadGenderChangeBackpackIdsAsync(int uuid, CancellationToken ct)
	{
		if (uuid <= 0)
		{
			throw new ArgumentOutOfRangeException("uuid");
		}
		string dataId = $"char_{uuid}";
		return await InventoryWriteChannel.RunAsync(InventoryWriteChannel.OrderedBagKeys(dataId), async (CancellationToken token) =>
		{
			MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
			IReadOnlyList<int> result;
			await using (MySqlConnection connection = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase)))
			{
				await connection.OpenAsync(token).ConfigureAwait(continueOnCapturedContext: false);
				IReadOnlyList<int> readOnlyList2;
				await using (MySqlCommand cmd = new MySqlCommand("SELECT `auto_id` FROM `items_data` WHERE `data_id`=@d AND `item_id`=@i AND `location`<>'fastSlots' ORDER BY `auto_id`", connection))
				{
					cmd.Parameters.AddWithValue("@d", dataId);
					cmd.Parameters.AddWithValue("@i", (short)(-5));
					List<int> ids = new List<int>();
					IReadOnlyList<int> readOnlyList;
					await using (MySqlDataReader reader = await cmd.ExecuteReaderAsync(token).ConfigureAwait(continueOnCapturedContext: false))
					{
						while (await reader.ReadAsync(token).ConfigureAwait(continueOnCapturedContext: false))
						{
							ids.Add(reader.GetInt32(0));
						}
						readOnlyList = ids;
					}
					readOnlyList2 = readOnlyList;
				}
				result = readOnlyList2;
			}
			return result;
		}, ct).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static async Task<List<ItemLedger.MutationSnap>> ChangeGenderInTransactionAsync(MySqlConnection connection, MySqlTransaction tx, int uuid, bool oldGender, bool newGender, IReadOnlyDictionary<int, string> clothes, IReadOnlyList<int> backpackIds)
	{
		if (uuid <= 0 || clothes == null || backpackIds == null)
		{
			throw new ArgumentException("Invalid appearance inventory input");
		}
		List<ItemLedger.MutationSnap> snaps = new List<ItemLedger.MutationSnap>();
		if (oldGender == newGender)
		{
			return snaps;
		}
		string dataId = $"char_{uuid}";
		HashSet<int> bagIds = new HashSet<int>(backpackIds);
		if (bagIds.Any((int id) => id <= 0))
		{
			throw new ArgumentException("Invalid appearance backpack input");
		}
		EconomyWriteCoordinator.AssertHeld(InventoryWriteChannel.OrderedBagKeys(new string[1] { dataId }.Concat(bagIds.Select((int id) => $"backpack_{id}")).ToArray()).ToArray());
		foreach (KeyValuePair<int, string> item in clothes)
		{
			if ((item.Key != 0 && item.Key != 5 && item.Key != 6 && item.Key != 9 && item.Key != 13) || !Repository.AccessoriesInfo.TryGetValue(item.Key, out var value) || !ClothesComponents.IsKnownClothesItem(value, item.Value) || new InventoryItemData(0, value, 1, item.Value).GetGender() != newGender)
			{
				throw new InventoryPlanFailedException("invalid_clothes", "Invalid appearance starter clothing");
			}
		}
		List<string> locations = new List<string>();
		await using (MySqlCommand cmd = new MySqlCommand("SELECT DISTINCT `location` FROM `items_data` WHERE `data_id`=@d AND `location`<>'fastSlots' ORDER BY `location`", connection, tx))
		{
			cmd.Parameters.AddWithValue("@d", dataId);
			await using MySqlDataReader reader = await cmd.ExecuteReaderAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			while (await reader.ReadAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
			{
				locations.Add(reader.GetString(0));
			}
		}
		List<ItemLedger.SlotSnap> rows = new List<ItemLedger.SlotSnap>();
		foreach (string item2 in locations)
		{
			List<ItemLedger.SlotSnap> list = rows;
			list.AddRange(await ItemLedger.LoadSlotsForUpdateAsync(connection, tx, dataId, item2, includeInvalidSlots: true, includeRamOccupancy: false).ConfigureAwait(continueOnCapturedContext: false));
		}
		if (!bagIds.SetEquals(from slotSnap in rows
			where slotSnap.ItemId == -5
			select slotSnap.AutoId))
		{
			throw new InventoryPlanFailedException("inventory_changed", "Appearance backpack inventory changed");
		}
		ItemLedger.SlotSnap[] characterRows = rows.ToArray();
		foreach (int item3 in bagIds.OrderBy((int id) => id))
		{
			List<ItemLedger.SlotSnap> list = rows;
			list.AddRange(await ItemLedger.LoadSlotsForUpdateAsync(connection, tx, $"backpack_{item3}", "backpack", includeInvalidSlots: true, includeRamOccupancy: false).ConfigureAwait(continueOnCapturedContext: false));
		}
		foreach (ItemLedger.SlotSnap item4 in rows)
		{
			ItemId itemId = (ItemId)item4.ItemId;
			if (Repository.ItemsInfo.TryGetValue(itemId, out ItemsInfo value2) && value2.functionType == newItemType.Clothes && itemId != ItemId.Bag && (itemId != ItemId.Mask || Repository.IsDisguiseMask(newGender, new InventoryItemData(item4.AutoId, itemId, item4.Count, item4.Data))))
			{
				List<ItemLedger.MutationSnap> list2 = snaps;
				list2.AddRange(await ItemLedger.DeleteSqlIdAsync(connection, tx, item4.AutoId).ConfigureAwait(continueOnCapturedContext: false));
			}
		}
		ItemLedger.SlotSnap[] array = characterRows;
		foreach (ItemLedger.SlotSnap row in array)
		{
			ItemId itemId2 = (ItemId)row.ItemId;
			if (row.Location != "accessories" || (itemId2 != ItemId.Bag && itemId2 != ItemId.Mask) || new InventoryItemData(row.AutoId, itemId2, row.Count, row.Data).GetGender() == newGender || snaps.Any((ItemLedger.MutationSnap snap) => snap.AutoId == row.AutoId && snap.Deleted))
			{
				continue;
			}
			List<ItemLedger.SlotSnap> source = await ItemLedger.LoadSlotsForUpdateAsync(connection, tx, dataId, "inventory", includeInvalidSlots: false, includeRamOccupancy: false).ConfigureAwait(continueOnCapturedContext: false);
			short num2 = -1;
			short slot;
			for (slot = 0; slot < 35; slot++)
			{
				if (!source.Any((ItemLedger.SlotSnap item) => item.SlotId == slot && item.ItemId != 0))
				{
					num2 = slot;
					break;
				}
			}
			if (num2 < 0)
			{
				throw new InventoryPlanFailedException("no_free_slot", "No space for appearance accessories");
			}
			ItemLedger.LedgerResult ledgerResult = await ItemLedger.RelocateSqlIdAsync(connection, tx, row.AutoId, dataId, "inventory", num2, Math.Max(1, row.Count), null, setData: false, requireCurrentSlot: false, requireCurrentBag: false, row.RowVersion, row.SlotId, includeRamOccupancy: false).ConfigureAwait(continueOnCapturedContext: false);
			if (!ledgerResult.Ok)
			{
				throw new InventoryPlanFailedException("inventory_changed", ledgerResult.FailReason ?? "Appearance accessory move failed");
			}
			snaps.AddRange(ledgerResult.Snaps);
		}
		foreach (KeyValuePair<int, string> item5 in clothes.OrderBy((KeyValuePair<int, string> item) => item.Key))
		{
			List<ItemLedger.MutationSnap> list2 = snaps;
			list2.AddRange(await ItemLedger.InsertFixedSlotAsync(connection, tx, dataId, "accessories", (short)item5.Key, Repository.AccessoriesInfo[item5.Key], 1, item5.Value, 0, includeRamOccupancy: false).ConfigureAwait(continueOnCapturedContext: false));
		}
		return snaps;
	}

	public static async Task ProjectAppearanceItemsAsync(IReadOnlyList<ItemLedger.MutationSnap> receiptSnaps, CancellationToken ct)
	{
		if (receiptSnaps == null || receiptSnaps.Count == 0)
		{
			return;
		}
		ItemLedger.MutationSnap[] receipt = receiptSnaps.Where((ItemLedger.MutationSnap snap) => snap != null && snap.AutoId > 0 && !string.IsNullOrEmpty(snap.DataId) && !string.IsNullOrEmpty(snap.Location)).ToArray();
		string[] dataIds = receipt.Select((ItemLedger.MutationSnap snap) => snap.DataId).Distinct(StringComparer.Ordinal).ToArray();
		Dictionary<int, ItemLedger.MutationSnap> byId = (from snap in receipt
			group snap by snap.AutoId).ToDictionary((IGrouping<int, ItemLedger.MutationSnap> group) => group.Key, (IGrouping<int, ItemLedger.MutationSnap> group) => group.Last());
		await InventoryWriteChannel.RunAsync(InventoryWriteChannel.OrderedBagKeys(dataIds), async (CancellationToken token) =>
		{
			MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
			bool result;
			await using (MySqlConnection connection = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase)))
			{
				await connection.OpenAsync(token).ConfigureAwait(continueOnCapturedContext: false);
				Dictionary<int, ItemLedger.MutationSnap> current = new Dictionary<int, ItemLedger.MutationSnap>();
				string[] array = dataIds;
				foreach (string dataId in array)
				{
					await using MySqlCommand cmd = new MySqlCommand("SELECT `auto_id`,`location`,`slotId`,`item_id`,`item_count`,`item_data`,`row_version` FROM `items_data` WHERE `data_id`=@d", connection);
					cmd.Parameters.AddWithValue("@d", dataId);
					await using MySqlDataReader reader = await cmd.ExecuteReaderAsync(token).ConfigureAwait(continueOnCapturedContext: false);
					while (await reader.ReadAsync(token).ConfigureAwait(continueOnCapturedContext: false))
					{
						int @int = reader.GetInt32(0);
						if (byId.TryGetValue(@int, out var value))
						{
							current[@int] = new ItemLedger.MutationSnap
							{
								AutoId = @int,
								DataId = dataId,
								Location = (reader.IsDBNull(1) ? "" : reader.GetString(1)),
								SlotId = (short)(reader.IsDBNull(2) ? (-1) : reader.GetInt16(2)),
								ItemId = (short)((!reader.IsDBNull(3)) ? reader.GetInt16(3) : 0),
								Count = ((!reader.IsDBNull(4)) ? reader.GetInt32(4) : 0),
								Data = (reader.IsDBNull(5) ? null : reader.GetString(5)),
								RowVersion = (reader.IsDBNull(6) ? 1 : reader.GetUInt64(6)),
								Price = value.Price,
								Deleted = (reader.IsDBNull(3) || reader.GetInt16(3) == 0)
							};
						}
					}
				}
				List<ItemLedger.MutationSnap> list = new List<ItemLedger.MutationSnap>();
				ItemLedger.MutationSnap[] array2 = receipt;
				foreach (ItemLedger.MutationSnap mutationSnap in array2)
				{
					current.TryGetValue(mutationSnap.AutoId, out ItemLedger.MutationSnap value2);
					if (value2 == null || value2.Deleted || !(value2.DataId == mutationSnap.DataId) || !(value2.Location == mutationSnap.Location) || value2.SlotId != mutationSnap.SlotId)
					{
						list.Add(new ItemLedger.MutationSnap
						{
							AutoId = mutationSnap.AutoId,
							DataId = mutationSnap.DataId,
							Location = mutationSnap.Location,
							SlotId = mutationSnap.SlotId,
							ItemId = mutationSnap.ItemId,
							Count = 0,
							Data = mutationSnap.Data,
							Price = mutationSnap.Price,
							RowVersion = Math.Max(mutationSnap.RowVersion, value2?.RowVersion ?? 0),
							Deleted = true
						});
					}
				}
				list.AddRange(current.Values);
				await ApplyLocalProjectionAsync(list).ConfigureAwait(continueOnCapturedContext: false);
				result = true;
			}
			return result;
		}, ct).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static string NewOperationKey(string operationType, IEnumerable<string> bagKeys)
	{
		string text = string.Join("|", bagKeys ?? Array.Empty<string>());
		if (text.Length > 96)
		{
			text = text.Substring(0, 96);
		}
		long num = Interlocked.Increment(ref _operationSeq);
		return $"inventory:{operationType}:{text}:{ServerTime.NowMsk.Ticks:x}:{num:x}";
	}

	public static Task<ExecuteResult> GrantInventoryOrWarehouseAsync(string operationKey, int uuid, IReadOnlyList<WarehouseGrantLine> lines)
	{
		if (uuid <= 0 || lines == null || lines.Count == 0)
		{
			return Task.FromResult(Fail("grant_input"));
		}
		string inventory = $"char_{uuid}";
		string warehouse = $"warehouse_{uuid}";
		return ExecuteAsync(operationKey, "quest_items", uuid, InventoryWriteChannel.OrderedBagKeys(inventory, warehouse), async (MySqlConnection connection, MySqlTransaction tx) =>
		{
			List<ItemLedger.MutationSnap> snaps = new List<ItemLedger.MutationSnap>();
			foreach (WarehouseGrantLine line in lines)
			{
				if (line == null || line.Count <= 0)
				{
					return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:invalid_item");
				}
				ItemId itemId = InventoryItemRetirement.Resolve(line.ItemId);
				if (!Repository.CanAddItemId(itemId))
				{
					return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:invalid_item");
				}
				ItemLedger.CommitPlanResult commitPlanResult = await ItemLedger.TryCommitPlanAsync(connection, tx, inventory, "inventory", itemId, line.Count, line.Data, 35, stack: true, 0, initializeFoodData: true).ConfigureAwait(continueOnCapturedContext: false);
				if (!commitPlanResult.Ok && commitPlanResult.Reason == "no_free_slot")
				{
					commitPlanResult = await ItemLedger.TryCommitPlanAsync(connection, tx, warehouse, "warehouse", itemId, line.Count, line.Data, 10000, stack: true, 0, initializeFoodData: true).ConfigureAwait(continueOnCapturedContext: false);
				}
				if (!commitPlanResult.Ok)
				{
					return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:" + commitPlanResult.Reason);
				}
				snaps.AddRange(commitPlanResult.Snaps);
			}
			return ((List<ItemLedger.MutationSnap> Snaps, string? ResultJson))(Snaps: snaps, ResultJson: null);
		}, JsonConvert.SerializeObject(lines), recordOperation: true, projectViaOutbox: true);
	}

	public static Task<ExecuteResult> GrantWarehouseAsync(string operationKey, string operationType, int uuid, IReadOnlyList<WarehouseGrantLine> lines)
	{
		if (uuid <= 0 || lines == null || lines.Count == 0)
		{
			return Task.FromResult(Fail("grant_input"));
		}
		string dataId = $"warehouse_{uuid}";
		string payloadJson = JsonConvert.SerializeObject(lines);
		return ExecuteAsync(operationKey, operationType, uuid, InventoryWriteChannel.OrderedBagKeys(dataId), async (MySqlConnection connection, MySqlTransaction tx) =>
		{
			List<ItemLedger.MutationSnap> snaps = new List<ItemLedger.MutationSnap>();
			foreach (WarehouseGrantLine line in lines)
			{
				if (line == null || line.Count <= 0)
				{
					return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:invalid_item");
				}
				ItemId itemId = InventoryItemRetirement.Resolve(line.ItemId);
				if (!Repository.CanAddItemId(itemId))
				{
					return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:invalid_item");
				}
				ItemLedger.CommitPlanResult commitPlanResult = await ItemLedger.TryCommitPlanAsync(connection, tx, dataId, "warehouse", itemId, line.Count, line.Data, 10000, stack: true, 0, initializeFoodData: true).ConfigureAwait(continueOnCapturedContext: false);
				if (!commitPlanResult.Ok)
				{
					return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:" + commitPlanResult.Reason);
				}
				snaps.AddRange(commitPlanResult.Snaps);
			}
			return ((List<ItemLedger.MutationSnap> Snaps, string? ResultJson))(Snaps: snaps, ResultJson: null);
		}, payloadJson, recordOperation: true, projectViaOutbox: true);
	}

	public static async Task<ExecuteResult> PurgeBagAsync(string dataId, int actorUuid = 0)
	{
		if (string.IsNullOrEmpty(dataId))
		{
			return Fail("empty_data_id");
		}
		IReadOnlyList<string> bagKeys = InventoryWriteChannel.OrderedBagKeys(dataId);
		return await ExecuteAsync(NewOperationKey("purge_bag", bagKeys), "purge_bag", actorUuid, bagKeys, async (MySqlConnection c, MySqlTransaction tx) =>
		{
			List<ItemLedger.MutationSnap> list = await ItemLedger.PurgeBagAsync(c, tx, dataId).ConfigureAwait(continueOnCapturedContext: false);
			foreach (ItemLedger.MutationSnap item in list)
			{
				if (item.Deleted && item.AutoId > 0)
				{
					Items.MarkItemDeleted(item.AutoId);
				}
			}
			return ((List<ItemLedger.MutationSnap> Snaps, string? ResultJson))(Snaps: list, ResultJson: null);
		}, JsonConvert.SerializeObject(new
		{
			data_id = dataId
		})).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static async Task<ExecuteResult> ExecuteInnerAsync(string operationKey, string operationType, int actorUuid, Func<MySqlConnection, MySqlTransaction, Task<(List<ItemLedger.MutationSnap> Snaps, string? ResultJson)>> work, string? payloadJson, bool recordOperation, bool projectViaOutbox, CancellationToken ct, string? connectionString = null, Action? afterReceiptRead = null, Action? afterCommit = null, bool refreshProjectionFromSql = false)
	{
		if (string.IsNullOrWhiteSpace(operationKey))
		{
			return Fail("operation_key");
		}
		if (string.IsNullOrWhiteSpace(operationType))
		{
			return Fail("operation_type");
		}
		if (work == null)
		{
			return Fail("work");
		}
		if (!projectViaOutbox)
		{
			recordOperation = false;
		}
		List<string> bagKeys = new List<string>();
		ExecuteResult knownSuccess = null;
		try
		{
			if (connectionString == null)
			{
				MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
				connectionString = MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase);
			}
			ExecuteResult result;
			await using (MySqlConnection connection = new MySqlConnection(connectionString))
			{
				await connection.OpenAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
				ExecuteResult executeResult;
				await using (MySqlTransaction tx = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct).ConfigureAwait(continueOnCapturedContext: false))
				{
					bool commitAttempted = false;
					try
					{
						if (!recordOperation)
						{
							goto IL_0552;
						}
						EconomyOpRow economyOpRow = await EconomyOps.EnsureInTransaction(connection, tx, operationKey, "inventory", operationType, payloadJson, actorUuid).ConfigureAwait(continueOnCapturedContext: false);
						afterReceiptRead?.Invoke();
						if (economyOpRow == null || economyOpRow.ActorUuid != actorUuid)
						{
							await tx.RollbackAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
							executeResult = Fail("operation_mismatch");
						}
						else
						{
							if (!EconomyOps.IsTerminalSuccess(economyOpRow.Status))
							{
								goto IL_0552;
							}
							if (!InventoryOperationResolver.TryReadSnaps(economyOpRow.ResultJson, out List<ItemLedger.MutationSnap> snaps))
							{
								executeResult = Fail("operation_mismatch");
							}
							else
							{
								knownSuccess = new ExecuteResult
								{
									Ok = true,
									Snaps = snaps,
									ResultJson = economyOpRow.ResultJson
								};
								using CancellationTokenSource cleanup = new CancellationTokenSource(5000);
								_ = 4;
								try
								{
									await tx.RollbackAsync(cleanup.Token).ConfigureAwait(continueOnCapturedContext: false);
								}
								catch (Exception ex)
								{
									Log.Write("Receipt replay cleanup op=" + operationKey + ": " + ex.GetType().Name, nLog.Type.Warn);
								}
								executeResult = knownSuccess;
							}
						}
						goto end_IL_02b1;
						IL_0552:
						List<ItemLedger.MutationSnap> snaps2;
						string resultJson;
						(snaps2, resultJson) = await work(connection, tx).ConfigureAwait(continueOnCapturedContext: false);
						if (snaps2 == null)
						{
							snaps2 = new List<ItemLedger.MutationSnap>();
						}
						if (!string.IsNullOrEmpty(resultJson) && resultJson.StartsWith("fail:", StringComparison.Ordinal))
						{
							try
							{
								await tx.RollbackAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
							}
							catch
							{
							}
							string reason = ((resultJson.Length > 5) ? resultJson.Substring(5) : "plan_failed");
							if (recordOperation)
							{
								await MarkFailedAsync(operationKey, operationType, actorUuid, payloadJson, "plan_failed", reason, connectionString).ConfigureAwait(continueOnCapturedContext: false);
							}
							executeResult = Fail(reason);
						}
						else
						{
							List<int> list = new List<int>();
							foreach (ItemLedger.MutationSnap item in snaps2)
							{
								if (!string.IsNullOrEmpty(item.DataId) && !bagKeys.Contains(item.DataId))
								{
									bagKeys.Add(item.DataId);
									Items.MarkBagPending(item.DataId);
								}
								if (item.AutoId > 0 && !list.Contains(item.AutoId))
								{
									list.Add(item.AutoId);
								}
								if (projectViaOutbox && item.AutoId > 0)
								{
									Items.MarkItemBusy(item.AutoId);
									if (item.Deleted)
									{
										Items.MarkItemDeleted(item.AutoId);
									}
								}
							}
							if (recordOperation)
							{
								DateTime nowMsk = ServerTime.NowMsk;
								string value = EconomyOps.HashPayload(EconomyOps.NormalizePayloadJson(payloadJson));
								string text = resultJson;
								if (string.IsNullOrEmpty(text) && snaps2.Count > 0)
								{
									text = JsonConvert.SerializeObject(snaps2);
								}
								string value2 = (projectViaOutbox ? "committed" : "projected");
								await using MySqlCommand insert = new MySqlCommand("INSERT INTO `economy_ops` (`op_key`,`domain`,`op_type`,`actor_uuid`,`status`,`payload_hash`,`payload_json`,`result_json`,`attempts`,`committed_at`,`created_at`,`updated_at`) VALUES (@k,@dom,@t,@a,@st,@h,@p,@r,0,@now,@now,@now) ON DUPLICATE KEY UPDATE `status`=IF(`status` IN ('committed','projected'), `status`, VALUES(`status`)), `result_json`=COALESCE(`result_json`, VALUES(`result_json`)), `terminal_reason`=NULL, `last_error`=NULL, `committed_at`=COALESCE(`committed_at`, VALUES(`committed_at`)), `updated_at`=@now", connection, tx);
								insert.Parameters.AddWithValue("@k", operationKey);
								insert.Parameters.AddWithValue("@dom", "inventory");
								insert.Parameters.AddWithValue("@t", operationType);
								insert.Parameters.AddWithValue("@a", actorUuid);
								insert.Parameters.AddWithValue("@st", value2);
								insert.Parameters.AddWithValue("@h", value);
								insert.Parameters.AddWithValue("@p", OpPayload(payloadJson, bagKeys, list));
								insert.Parameters.AddWithValue("@r", ((object)text) ?? ((object)DBNull.Value));
								insert.Parameters.AddWithValue("@now", nowMsk);
								await insert.ExecuteNonQueryAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
							}
							if (projectViaOutbox)
							{
								await EnqueueProjectionInTransactionAsync(connection, tx, operationKey, snaps2, refreshProjectionFromSql).ConfigureAwait(continueOnCapturedContext: false);
							}
							ct.ThrowIfCancellationRequested();
							commitAttempted = recordOperation;
							await tx.CommitAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
							afterCommit?.Invoke();
							ExecuteResult executeResult2;
							knownSuccess = (executeResult2 = new ExecuteResult
							{
								Ok = true,
								Snaps = snaps2,
								ResultJson = resultJson
							});
							executeResult = executeResult2;
						}
						end_IL_02b1:;
					}
					catch (InventoryPlanFailedException ex2)
					{
						try
						{
							await tx.RollbackAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
						}
						catch
						{
						}
						if (recordOperation)
						{
							await MarkFailedAsync(operationKey, operationType, actorUuid, payloadJson, ex2.GetType().Name, ex2.Message, connectionString).ConfigureAwait(continueOnCapturedContext: false);
						}
						executeResult = Fail(ex2.Reason);
					}
					catch (InvalidOperationException ex3) when (ex3.Message != null && ex3.Message.StartsWith("soft:", StringComparison.Ordinal))
					{
						try
						{
							await tx.RollbackAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
						}
						catch
						{
						}
						executeResult = Fail(ex3.Message);
					}
					catch (Exception ex4)
					{
						try
						{
							await tx.RollbackAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
						}
						catch
						{
						}
						Log.Write($"ExecuteInnerAsync Exception op={operationKey}: {ex4}");
						if (commitAttempted)
						{
							using CancellationTokenSource cleanup = new CancellationTokenSource(5000);
							InventoryOperationResolveResult inventoryOperationResolveResult = await InventoryOperationResolver.ResolveAsync(connectionString, operationKey, projectIfCommitted: false, cleanup.Token, operationType, payloadJson, actorUuid).ConfigureAwait(continueOnCapturedContext: false);
							if (!inventoryOperationResolveResult.Ok)
							{
								executeResult = Fail("commit_unknown");
							}
							else
							{
								ExecuteResult executeResult3 = new ExecuteResult
								{
									Ok = true,
									Snaps = inventoryOperationResolveResult.Snaps,
									ResultJson = inventoryOperationResolveResult.ResultJson
								};
								ExecuteResult executeResult2 = executeResult3;
								knownSuccess = executeResult3;
								executeResult = executeResult2;
							}
						}
						else
						{
							if (recordOperation)
							{
								await MarkFailedAsync(operationKey, operationType, actorUuid, payloadJson, (ex4 is MySqlException { Number: 1406 }) ? "invalid_item_data" : ex4.GetType().Name, ex4.Message, connectionString).ConfigureAwait(continueOnCapturedContext: false);
							}
							executeResult = Fail((ex4 is MySqlException { Number: 1406 }) ? "invalid_item_data" : ex4.GetType().Name);
						}
					}
				}
				result = executeResult;
			}
			return result;
		}
		catch (Exception ex7) when (knownSuccess != null)
		{
			Log.Write("Committed inventory cleanup op=" + operationKey + ": " + ex7.GetType().Name, nLog.Type.Warn);
			return knownSuccess;
		}
		finally
		{
			foreach (string item2 in bagKeys)
			{
				Items.ClearBagPending(item2);
			}
		}
	}

	private static async Task HandleProjectOutboxAsync(string? payloadJson)
	{
		if (string.IsNullOrWhiteSpace(payloadJson))
		{
			return;
		}
		ProjectPayload payload = JsonConvert.DeserializeObject<ProjectPayload>(payloadJson);
		if (payload == null || string.IsNullOrWhiteSpace(payload.OperationKey) || await IsAlreadyProjectedAsync(payload.OperationKey).ConfigureAwait(continueOnCapturedContext: false))
		{
			return;
		}
		if (payload.Snaps != null && payload.Snaps.Count > 0)
		{
			if (!payload.RefreshFromSql && !payload.Snaps.Any((ItemLedger.MutationSnap snap) => MaterialSupplyRules.IsCargo((ItemId)snap.ItemId)))
			{
				await ItemRamHydrator.HydrateCommittedAsync(GroupSnaps(payload.Snaps)).ConfigureAwait(continueOnCapturedContext: false);
			}
			else
			{
				await ProjectAppearanceItemsAsync(payload.Snaps, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			}
			foreach (ItemLedger.MutationSnap snap in payload.Snaps)
			{
				if (snap != null && snap.AutoId > 0)
				{
					Items.ClearItemBusy(snap.AutoId);
					if (snap.Deleted)
					{
						Items.ClearItemDeleted(snap.AutoId);
					}
					else
					{
						Items.ClearPendingInsert(snap.AutoId);
					}
				}
			}
		}
		await MarkProjectedAsync(payload.OperationKey).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static List<(string DataId, string Location, IReadOnlyList<ItemLedger.MutationSnap> Snaps)> GroupSnaps(List<ItemLedger.MutationSnap> snaps)
	{
		Dictionary<(string, string), List<ItemLedger.MutationSnap>> dictionary = new Dictionary<(string, string), List<ItemLedger.MutationSnap>>();
		foreach (ItemLedger.MutationSnap snap in snaps)
		{
			if (snap != null && !string.IsNullOrEmpty(snap.DataId) && !string.IsNullOrEmpty(snap.Location))
			{
				(string, string) key = (snap.DataId, snap.Location);
				if (!dictionary.TryGetValue(key, out var value))
				{
					value = (dictionary[key] = new List<ItemLedger.MutationSnap>());
				}
				value.Add(snap);
			}
		}
		List<(string, string, IReadOnlyList<ItemLedger.MutationSnap>)> list2 = new List<(string, string, IReadOnlyList<ItemLedger.MutationSnap>)>(dictionary.Count);
		foreach (KeyValuePair<(string, string), List<ItemLedger.MutationSnap>> item in dictionary)
		{
			list2.Add((item.Key.Item1, item.Key.Item2, item.Value));
		}
		return list2;
	}

	private static async Task MarkFailedAsync(string operationKey, string operationType, int actorUuid, string? payloadJson, string terminalReason, string? lastError, string? connectionString = null)
	{
		_ = 2;
		try
		{
			DateTime nowMsk = ServerTime.NowMsk;
			payloadJson = EconomyOps.NormalizePayloadJson(payloadJson);
			string text = "BINARY `domain`=BINARY @dom AND BINARY `op_type`=BINARY @t AND BINARY `payload_hash`=BINARY @h AND `actor_uuid`=@a AND `status` NOT IN ('committed','projected','completed')";
			using MySqlCommand cmd = new MySqlCommand("INSERT INTO `economy_ops` (`op_key`,`domain`,`op_type`,`actor_uuid`,`status`,`payload_hash`,`payload_json`,`terminal_reason`,`last_error`,`attempts`,`created_at`,`updated_at`) VALUES (@k,@dom,@t,@a,'failed',@h,@p,@tr,@err,1,@now,@now) ON DUPLICATE KEY UPDATE `status`=IF(" + text + ", 'failed', `status`), `terminal_reason`=IF(" + text + ", VALUES(`terminal_reason`), `terminal_reason`), `last_error`=IF(" + text + ", VALUES(`last_error`), `last_error`), `attempts`=IF(" + text + ", `attempts`+1, `attempts`), `updated_at`=IF(" + text + ", @now, `updated_at`)");
			cmd.Parameters.AddWithValue("@k", operationKey);
			cmd.Parameters.AddWithValue("@dom", "inventory");
			cmd.Parameters.AddWithValue("@t", operationType);
			cmd.Parameters.AddWithValue("@a", actorUuid);
			cmd.Parameters.AddWithValue("@h", EconomyOps.HashPayload(payloadJson));
			cmd.Parameters.AddWithValue("@p", ((object)payloadJson) ?? ((object)DBNull.Value));
			cmd.Parameters.AddWithValue("@tr", terminalReason);
			cmd.Parameters.AddWithValue("@err", Truncate(lastError));
			cmd.Parameters.AddWithValue("@now", nowMsk);
			if (connectionString == null)
			{
				MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
				connectionString = MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase);
			}
			using CancellationTokenSource budget = SqlExecutionScope.CreateBudget();
			await using MySqlConnection connection = new MySqlConnection(connectionString);
			await connection.OpenAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
			cmd.Connection = connection;
			await cmd.ExecuteNonQueryAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (Exception ex)
		{
			Log.Write("MarkFailedAsync op=" + operationKey + ": " + ex.Message);
		}
	}

	private static string OpPayload(string? payloadJson, List<string> bagKeys, List<int> itemIds)
	{
		return JsonConvert.SerializeObject(new
		{
			payload = (string.IsNullOrWhiteSpace(payloadJson) ? null : new JRaw(payloadJson)),
			bag_keys = bagKeys,
			item_ids = itemIds
		});
	}

	private static object Truncate(string? value)
	{
		if (string.IsNullOrEmpty(value))
		{
			return DBNull.Value;
		}
		if (value.Length > 512)
		{
			return value.Substring(0, 512);
		}
		return value;
	}

	private static async Task MarkProjectedAsync(string operationKey)
	{
		using MySqlCommand cmd = new MySqlCommand("UPDATE `economy_ops` SET `status`='projected', `updated_at`=@now WHERE `op_key`=@k AND `domain`='inventory' AND `status`='committed'");
		cmd.Parameters.AddWithValue("@now", ServerTime.NowMsk);
		cmd.Parameters.AddWithValue("@k", operationKey);
		await MySQL.QueryAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static async Task<bool> IsAlreadyProjectedAsync(string operationKey)
	{
		using MySqlCommand cmd = new MySqlCommand("SELECT `status` FROM `economy_ops` WHERE `op_key`=@k AND `domain`='inventory' LIMIT 1");
		cmd.Parameters.AddWithValue("@k", operationKey);
		using DataTable dataTable = await MySQL.QueryReadAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
		if (dataTable == null || dataTable.Rows.Count == 0)
		{
			return false;
		}
		string a = dataTable.Rows[0]["status"]?.ToString() ?? "";
		return string.Equals(a, "projected", StringComparison.OrdinalIgnoreCase) || string.Equals(a, "completed", StringComparison.OrdinalIgnoreCase);
	}

	private static ExecuteResult FailStopped(string operationKey)
	{
		if (!Admin.IsServerStoping)
		{
			Log.Write("channel stopped op=" + operationKey, nLog.Type.Warn);
		}
		return Fail("channel_stopped");
	}

	private static ExecuteResult Fail(string error)
	{
		return new ExecuteResult
		{
			Ok = false,
			Error = error
		};
	}
}
