using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using MySqlConnector;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.Database.Models;
using NeptuneEvo.Inventory.Consumables;
using NeptuneEvo.Utils;
using Redage.SDK;
using Redage.SDK.Models;

namespace NeptuneEvo.Inventory.Drop;

public static class ItemDropStore
{
	public sealed class DropRow
	{
		public ulong Id;

		public int ItemSqlId;

		public short ItemId;

		public int Count;

		public string? Data;

		public int Price;

		public double X;

		public double Y;

		public double Z;

		public int Dimension;

		public ulong RowVersion;

		public string Status = "ground";

		public DateTime ExpiresAt;
	}

	public const int GroundTtlMinutes = 15;

	public const string GroundLocation = "ground";

	public const short GroundSlotId = 0;

	private static readonly nLog Log = new nLog("Inventory.Drop.ItemDropStore");

	private static int _expiryStarted;

	private static int _expiryRunning;

	private static readonly BoundedPendingQueue<ulong> StaleExpiredDropIds = new BoundedPendingQueue<ulong>(8192);

	private static readonly PostCommitBuffer<MySqlTransaction, ulong> PendingCleanup = new PostCommitBuffer<MySqlTransaction, ulong>();

	private static long CleanupOverflow;

	public static void PublishCommittedCleanup(MySqlTransaction tx)
	{
		PendingCleanup.PublishCommitted(tx, (ulong id) =>
		{
			try
			{
				StaleExpiredDropIds.Enqueue(id);
			}
			catch (InvalidOperationException)
			{
				if (Interlocked.Increment(ref CleanupOverflow) % 100 == 1)
				{
					Log.Write("Stale drop cleanup capacity reached; periodic world cleanup will reconcile", nLog.Type.Warn);
				}
			}
		});
	}

	public static bool TryDequeueStaleExpiredDropId(out ulong dropId)
	{
		return StaleExpiredDropIds.TryDequeue(out dropId);
	}

	public static string GroundDataId(ulong dropId)
	{
		string text = "drop_" + dropId;
		if (text.Length > 22)
		{
			throw new InvalidOperationException($"drop data_id length {text.Length} exceeds {22} dropId={dropId}");
		}
		return text;
	}

	private static string NewPendingGroundDataId()
	{
		return "dp" + Guid.NewGuid().ToString("N").Substring(0, 20);
	}

	public static void StartExpiryWorker()
	{
		if (Interlocked.Exchange(ref _expiryStarted, 1) != 0)
		{
			return;
		}
		Timers.Start("itemDropExpiry", 30000, () =>
		{
			if (!WorldBootGate.ShouldPauseBackgroundWorkers && Interlocked.CompareExchange(ref _expiryRunning, 1, 0) == 0 && Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				try
				{
					await ExpirePastDueStandaloneAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch (OperationCanceledException) when (ct.IsCancellationRequested)
				{
				}
				catch (Exception arg)
				{
					Log.Write($"ExpirePastDueStandaloneAsync Exception: {arg}");
				}
				finally
				{
					Interlocked.Exchange(ref _expiryRunning, 0);
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "StartExpiryWorker", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Drop\\ItemDropStore.cs", 65) != TaskQueueAdmitResult.Accepted)
			{
				Interlocked.Exchange(ref _expiryRunning, 0);
				Log.Write("ItemDropStore admit rejected");
			}
		});
	}

	public static async Task ExpirePastDueStandaloneAsync(CancellationToken cancellationToken = default(CancellationToken))
	{
		using CancellationTokenSource budget = SqlExecutionScope.CreateBudget(cancellationToken);
		using (SqlExecutionScope.Enter(budget.Token))
		{
			MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
			await using MySqlConnection connection = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase));
			await connection.OpenAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
			int attempt = 0;
			while (true)
			{
				await using (MySqlTransaction tx = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, budget.Token).ConfigureAwait(continueOnCapturedContext: false))
				{
					try
					{
						int count = await ExpirePastDueAsync(connection, tx, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
						await tx.CommitAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
						PublishCommittedCleanup(tx);
						if (count < 128)
						{
							break;
						}
						attempt = -1;
						goto IL_05de;
					}
					catch (MySqlException ex) when ((ex.Number == 1213 || ex.Number == 1205) && attempt < 2)
					{
						try
						{
							await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
						}
						catch
						{
						}
						await Task.Delay(RetryBackoff.DelayMs(attempt + 1, 0), budget.Token).ConfigureAwait(continueOnCapturedContext: false);
						goto IL_05de;
					}
					catch
					{
						try
						{
							await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
						}
						catch
						{
						}
						throw;
					}
				}
				IL_05de:
				attempt++;
			}
		}
	}

	public static async Task<bool> ExpireDropStandaloneAsync(ulong dropId, ulong expectedVersion)
	{
		using CancellationTokenSource budget = SqlExecutionScope.CreateBudget(SqlExecutionScope.CurrentToken, 15000);
		using (SqlExecutionScope.Enter(budget.Token))
		{
			MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
			bool result;
			await using (MySqlConnection connection = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase)))
			{
				await connection.OpenAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
				int attempt = 0;
				bool flag;
				while (true)
				{
					await using (MySqlTransaction tx = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, budget.Token).ConfigureAwait(continueOnCapturedContext: false))
					{
						try
						{
							bool expired = await MarkExpiredCasAsync(connection, tx, dropId, expectedVersion).ConfigureAwait(continueOnCapturedContext: false);
							if (!expired)
							{
								await using MySqlCommand status = new MySqlCommand("SELECT `status` FROM `item_drops` WHERE `id`=@id", connection, tx);
								status.Parameters.AddWithValue("@id", dropId);
								object obj = await status.ExecuteScalarAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
								expired = obj == null || !string.Equals(Convert.ToString(obj), "ground", StringComparison.Ordinal);
							}
							await tx.CommitAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
							PublishCommittedCleanup(tx);
							flag = expired;
						}
						catch (MySqlException ex) when ((ex.Number == 1213 || ex.Number == 1205) && attempt < 2)
						{
							try
							{
								await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
							}
							catch
							{
							}
							await Task.Delay(RetryBackoff.DelayMs(attempt + 1, (int)dropId), budget.Token).ConfigureAwait(continueOnCapturedContext: false);
							goto IL_07a0;
						}
						catch
						{
							try
							{
								await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
							}
							catch
							{
							}
							throw;
						}
					}
					break;
					IL_07a0:
					attempt++;
				}
				result = flag;
			}
			return result;
		}
	}

	public static async Task<DropRow?> TransferFullToGroundAsync(MySqlConnection connection, MySqlTransaction tx, int itemSqlId, double x, double y, double z, int dimension, int? droppedByUuid)
	{
		if (itemSqlId <= 0)
		{
			return null;
		}
		short itemId;
		int count;
		string itemData;
		await using (MySqlCommand select = new MySqlCommand("SELECT `item_id`,`item_count`,`item_data`,`row_version` FROM `items_data` WHERE `auto_id`=@id FOR UPDATE", connection, tx))
		{
			select.Parameters.AddWithValue("@id", itemSqlId);
			DropRow result;
			await using (MySqlDataReader reader = await select.ExecuteReaderAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
			{
				if (!(await reader.ReadAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false)))
				{
					result = null;
					goto IL_02e3;
				}
				itemId = (short)((!reader.IsDBNull(0)) ? reader.GetInt16(0) : 0);
				count = ((!reader.IsDBNull(1)) ? reader.GetInt32(1) : 0);
				itemData = (reader.IsDBNull(2) ? null : reader.GetString(2));
				if (!reader.IsDBNull(3))
				{
					reader.GetUInt64(3);
				}
			}
			goto end_IL_0072;
			IL_02e3:
			return result;
			end_IL_0072:;
		}
		if (count <= 0 || !Enum.IsDefined(typeof(ItemId), (int)itemId) || itemId == 0 || itemId == 634)
		{
			return null;
		}
		DropRow drop = await InsertGroundRowAsync(connection, tx, itemSqlId, itemId, count, itemData, 0, x, y, z, dimension, droppedByUuid).ConfigureAwait(continueOnCapturedContext: false);
		if (drop == null)
		{
			return null;
		}
		if (!(await ItemLedger.RelocateSqlIdAsync(connection, tx, itemSqlId, GroundDataId(drop.Id), "ground", 0).ConfigureAwait(continueOnCapturedContext: false)).Ok)
		{
			return null;
		}
		return drop;
	}

	public static async Task<(IReadOnlyList<ItemLedger.MutationSnap> Source, DropRow Drop)?> TransferFullFromSlotAsync(MySqlConnection connection, MySqlTransaction tx, string sourceDataId, string sourceLocation, short sourceSlotId, int expectedSqlId, double x, double y, double z, int dimension, int? droppedByUuid)
	{
		if (string.IsNullOrEmpty(sourceDataId) || string.IsNullOrEmpty(sourceLocation))
		{
			return null;
		}
		List<ItemLedger.SlotSnap> list = await ItemLedger.LoadSlotsForUpdateAsync(connection, tx, sourceDataId, sourceLocation).ConfigureAwait(continueOnCapturedContext: false);
		ItemLedger.SlotSnap source = null;
		foreach (ItemLedger.SlotSnap item2 in list)
		{
			if (item2.SlotId == sourceSlotId)
			{
				source = item2;
				break;
			}
		}
		if (source == null || source.Count <= 0)
		{
			return null;
		}
		if (expectedSqlId > 0 && source.AutoId != expectedSqlId)
		{
			return null;
		}
		DropRow dropRow = await TransferFullToGroundAsync(connection, tx, source.AutoId, x, y, z, dimension, droppedByUuid).ConfigureAwait(continueOnCapturedContext: false);
		if (dropRow == null)
		{
			return null;
		}
		List<ItemLedger.MutationSnap> item = new List<ItemLedger.MutationSnap>
		{
			new ItemLedger.MutationSnap
			{
				AutoId = source.AutoId,
				DataId = sourceDataId,
				Location = sourceLocation,
				SlotId = sourceSlotId,
				ItemId = source.ItemId,
				Count = 0,
				Data = source.Data,
				Price = source.Price,
				RowVersion = source.RowVersion + 1,
				Deleted = true
			}
		};
		return (item, dropRow);
	}

	public static async Task<(IReadOnlyList<ItemLedger.MutationSnap> Source, DropRow Drop)?> DropPartialFromSlotAsync(MySqlConnection connection, MySqlTransaction tx, string sourceDataId, string sourceLocation, short sourceSlotId, int dropCount, double x, double y, double z, int dimension, int? droppedByUuid)
	{
		if (dropCount <= 0 || string.IsNullOrEmpty(sourceDataId) || string.IsNullOrEmpty(sourceLocation))
		{
			return null;
		}
		List<ItemLedger.SlotSnap> list = await ItemLedger.LoadSlotsForUpdateAsync(connection, tx, sourceDataId, sourceLocation).ConfigureAwait(continueOnCapturedContext: false);
		ItemLedger.SlotSnap source = null;
		foreach (ItemLedger.SlotSnap item in list)
		{
			if (item.SlotId == sourceSlotId)
			{
				source = item;
				break;
			}
		}
		if (source == null || source.Count < dropCount || source.ItemId == 634)
		{
			return null;
		}
		int remain = source.Count - dropCount;
		List<ItemLedger.MutationSnap> sourceSnaps = new List<ItemLedger.MutationSnap>(1);
		if (remain <= 0)
		{
			DropRow dropRow = await TransferFullToGroundAsync(connection, tx, source.AutoId, x, y, z, dimension, droppedByUuid).ConfigureAwait(continueOnCapturedContext: false);
			if (dropRow == null)
			{
				return null;
			}
			sourceSnaps.Add(new ItemLedger.MutationSnap
			{
				AutoId = source.AutoId,
				DataId = sourceDataId,
				Location = sourceLocation,
				SlotId = sourceSlotId,
				ItemId = source.ItemId,
				Count = 0,
				Data = source.Data,
				Price = source.Price,
				RowVersion = source.RowVersion + 1,
				Deleted = true
			});
			return (sourceSnaps, dropRow);
		}
		await using (MySqlCommand upd = new MySqlCommand("UPDATE `items_data` SET `item_count`=@c, `row_version`=`row_version`+1 WHERE `auto_id`=@id AND `row_version`=@v AND `item_count`>=@need", connection, tx))
		{
			upd.Parameters.AddWithValue("@c", remain);
			upd.Parameters.AddWithValue("@id", source.AutoId);
			upd.Parameters.AddWithValue("@v", source.RowVersion);
			upd.Parameters.AddWithValue("@need", dropCount);
			if (await upd.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false) != 1)
			{
				throw new InvalidOperationException($"drop partial cas failed sqlId={source.AutoId}");
			}
		}
		sourceSnaps.Add(new ItemLedger.MutationSnap
		{
			AutoId = source.AutoId,
			DataId = sourceDataId,
			Location = sourceLocation,
			SlotId = sourceSlotId,
			ItemId = source.ItemId,
			Count = remain,
			Data = source.Data,
			Price = source.Price,
			RowVersion = source.RowVersion + 1,
			Deleted = false
		});
		string dataId = NewPendingGroundDataId();
		int groundSqlId = await Items.InsertItemInTxAsync(connection, tx, dataId, source.ItemId, dropCount, source.Data, "ground", 0).ConfigureAwait(continueOnCapturedContext: false);
		DropRow drop = await InsertGroundRowAsync(connection, tx, groundSqlId, source.ItemId, dropCount, source.Data, source.Price, x, y, z, dimension, droppedByUuid).ConfigureAwait(continueOnCapturedContext: false);
		if (drop == null)
		{
			throw new InvalidOperationException("drop partial ground insert failed");
		}
		if (!(await Items.UpdateItemDataIdInTxAsync(connection, tx, groundSqlId, GroundDataId(drop.Id)).ConfigureAwait(continueOnCapturedContext: false)))
		{
			throw new InvalidOperationException($"drop partial data_id update failed sqlId={groundSqlId}");
		}
		return (sourceSnaps, drop);
	}

	public static async Task<DropRow?> InsertNewGroundAsync(MySqlConnection connection, MySqlTransaction tx, short itemId, int count, string? itemData, int price, double x, double y, double z, int dimension, int? droppedByUuid)
	{
		if (count <= 0)
		{
			return null;
		}
		string dataId = NewPendingGroundDataId();
		int sqlId = await Items.InsertItemInTxAsync(connection, tx, dataId, itemId, count, itemData, "ground", 0).ConfigureAwait(continueOnCapturedContext: false);
		DropRow drop = await InsertGroundRowAsync(connection, tx, sqlId, itemId, count, itemData, price, x, y, z, dimension, droppedByUuid).ConfigureAwait(continueOnCapturedContext: false);
		if (drop == null)
		{
			return null;
		}
		if (!(await Items.UpdateItemDataIdInTxAsync(connection, tx, sqlId, GroundDataId(drop.Id)).ConfigureAwait(continueOnCapturedContext: false)))
		{
			throw new InvalidOperationException($"drop new ground data_id update failed sqlId={sqlId}");
		}
		return drop;
	}

	public static async Task<(DropRow Drop, List<ItemLedger.MutationSnap> Target)?> PickupFullAsync(MySqlConnection connection, MySqlTransaction tx, ulong dropId, ulong expectedVersion, string targetDataId, string targetLocation, int maxSlots, bool stack = true)
	{
		DropRow drop = await LockGroundAsync(connection, tx, dropId).ConfigureAwait(continueOnCapturedContext: false);
		if (drop == null || drop.RowVersion != expectedVersion || drop.Count <= 0)
		{
			return null;
		}
		if (!(await MarkPickedCasAsync(connection, tx, dropId, expectedVersion).ConfigureAwait(continueOnCapturedContext: false)))
		{
			return null;
		}
		List<ItemLedger.MutationSnap> list = await PlaceGroundItemIntoBagAsync(connection, tx, drop, targetDataId, targetLocation, maxSlots, stack).ConfigureAwait(continueOnCapturedContext: false);
		if (list == null)
		{
			return null;
		}
		drop.Status = "picked";
		drop.RowVersion = expectedVersion + 1;
		return (drop, list);
	}

	public static async Task<(DropRow Drop, List<ItemLedger.MutationSnap> Target)?> PickupPartialAsync(MySqlConnection connection, MySqlTransaction tx, ulong dropId, ulong expectedVersion, int pickupCount, string targetDataId, string targetLocation, int maxSlots, bool stack = true)
	{
		if (pickupCount <= 0)
		{
			return null;
		}
		DropRow drop = await LockGroundAsync(connection, tx, dropId).ConfigureAwait(continueOnCapturedContext: false);
		if (drop == null || drop.RowVersion != expectedVersion || drop.Count <= 0)
		{
			return null;
		}
		if (pickupCount > drop.Count)
		{
			pickupCount = drop.Count;
		}
		List<ItemLedger.MutationSnap> target;
		if (pickupCount >= drop.Count)
		{
			if (!(await MarkPickedCasAsync(connection, tx, dropId, expectedVersion).ConfigureAwait(continueOnCapturedContext: false)))
			{
				return null;
			}
			target = await PlaceGroundItemIntoBagAsync(connection, tx, drop, targetDataId, targetLocation, maxSlots, stack).ConfigureAwait(continueOnCapturedContext: false);
			if (target == null)
			{
				return null;
			}
			drop.Status = "picked";
			drop.Count = 0;
			drop.RowVersion = expectedVersion + 1;
			return (drop, target);
		}
		ItemLedger.CommitPlanResult commitPlanResult = await ItemLedger.TryCommitPlanAsync(connection, tx, targetDataId, targetLocation, (ItemId)drop.ItemId, pickupCount, drop.Data, maxSlots, stack, drop.Price).ConfigureAwait(continueOnCapturedContext: false);
		if (!commitPlanResult.Ok)
		{
			return null;
		}
		target = commitPlanResult.Snaps;
		int remain = drop.Count - pickupCount;
		if (!(await UpdateCountCasAsync(connection, tx, dropId, remain, expectedVersion).ConfigureAwait(continueOnCapturedContext: false)))
		{
			throw new InvalidOperationException($"drop partial pickup count cas failed id={dropId}");
		}
		await SyncGroundItemCountAsync(connection, tx, drop.ItemSqlId, remain).ConfigureAwait(continueOnCapturedContext: false);
		drop.Count = remain;
		drop.RowVersion = expectedVersion + 1;
		drop.Status = "ground";
		return (drop, target);
	}

	public static async Task<List<ItemLedger.MutationSnap>?> PickupBagEquipAsync(MySqlConnection connection, MySqlTransaction tx, ulong dropId, ulong expectedVersion, int dropItemSqlId, short dropItemId, int dropCount, string? dropData, int dropPrice, string charDataId, int wornSqlId, short freeInvSlot)
	{
		if (!(await MarkPickedCasAsync(connection, tx, dropId, expectedVersion).ConfigureAwait(continueOnCapturedContext: false)))
		{
			return null;
		}
		List<ItemLedger.MutationSnap> result = new List<ItemLedger.MutationSnap>();
		if (wornSqlId > 0 && freeInvSlot >= 0)
		{
			ItemLedger.LedgerResult ledgerResult = await ItemLedger.RelocateSqlIdAsync(connection, tx, wornSqlId, charDataId, "inventory", freeInvSlot).ConfigureAwait(continueOnCapturedContext: false);
			if (!ledgerResult.Ok)
			{
				return null;
			}
			result.AddRange(ledgerResult.Snaps);
		}
		List<ItemLedger.MutationSnap> result2;
		await using (MySqlCommand peekCmd = new MySqlCommand("SELECT `auto_id` FROM `items_data` WHERE `auto_id`=@id LIMIT 1", connection, tx))
		{
			peekCmd.Parameters.AddWithValue("@id", dropItemSqlId);
			if (await peekCmd.ExecuteScalarAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false) != null)
			{
				ItemLedger.LedgerResult ledgerResult2 = await ItemLedger.RelocateSqlIdAsync(connection, tx, dropItemSqlId, charDataId, "accessories", 8).ConfigureAwait(continueOnCapturedContext: false);
				if (!ledgerResult2.Ok)
				{
					result2 = null;
				}
				else
				{
					foreach (ItemLedger.MutationSnap snap in ledgerResult2.Snaps)
					{
						if (!snap.Deleted)
						{
							result.Add(snap);
						}
					}
					result2 = result;
				}
				goto IL_043a;
			}
		}
		ItemRamHydrator.ClearAppliedVersion(dropItemSqlId);
		await Items.InsertItemInTxAsync(connection, tx, dropItemSqlId, charDataId, dropItemId, dropCount, dropData, "accessories", 8).ConfigureAwait(continueOnCapturedContext: false);
		result.Add(new ItemLedger.MutationSnap
		{
			AutoId = dropItemSqlId,
			DataId = charDataId,
			Location = "accessories",
			SlotId = 8,
			ItemId = dropItemId,
			Count = dropCount,
			Data = dropData,
			Price = dropPrice,
			RowVersion = 1uL,
			Deleted = false
		});
		return result;
		IL_043a:
		return result2;
	}

	public static async Task<bool> MarkPickedCasAsync(MySqlConnection connection, MySqlTransaction tx, ulong dropId, ulong expectedVersion)
	{
		bool result;
		await using (MySqlCommand cmd = new MySqlCommand("UPDATE `item_drops` SET `status`='picked', `row_version`=`row_version`+1, `updated_at`=@now, `picked_at`=@now WHERE `id`=@id AND `status`='ground' AND `row_version`=@v", connection, tx))
		{
			cmd.Parameters.AddWithValue("@now", ServerTime.NowMsk);
			cmd.Parameters.AddWithValue("@id", dropId);
			cmd.Parameters.AddWithValue("@v", expectedVersion);
			result = await cmd.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false) == 1;
		}
		return result;
	}

	public static async Task<bool> MarkExpiredCasAsync(MySqlConnection connection, MySqlTransaction tx, ulong dropId, ulong expectedVersion)
	{
		bool result;
		await using (MySqlCommand cmd = new MySqlCommand("UPDATE `item_drops` SET `status`='expired', `row_version`=`row_version`+1, `updated_at`=@now WHERE `id`=@id AND `status`='ground' AND `row_version`=@v", connection, tx))
		{
			cmd.Parameters.AddWithValue("@now", ServerTime.NowMsk);
			cmd.Parameters.AddWithValue("@id", dropId);
			cmd.Parameters.AddWithValue("@v", expectedVersion);
			if (await cmd.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false) != 1)
			{
				result = false;
			}
			else
			{
				await DeleteGroundBagAsync(connection, tx, dropId, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
				PendingCleanup.Add(tx, dropId);
				result = true;
			}
		}
		return result;
	}

	public static async Task<bool> UpdateCountCasAsync(MySqlConnection connection, MySqlTransaction tx, ulong dropId, int newCount, ulong expectedVersion)
	{
		if (newCount <= 0)
		{
			return await MarkPickedCasAsync(connection, tx, dropId, expectedVersion).ConfigureAwait(continueOnCapturedContext: false);
		}
		bool result;
		await using (MySqlCommand cmd = new MySqlCommand("UPDATE `item_drops` SET `item_count`=@c, `row_version`=`row_version`+1, `updated_at`=@now WHERE `id`=@id AND `status`='ground' AND `row_version`=@v", connection, tx))
		{
			cmd.Parameters.AddWithValue("@c", newCount);
			cmd.Parameters.AddWithValue("@now", ServerTime.NowMsk);
			cmd.Parameters.AddWithValue("@id", dropId);
			cmd.Parameters.AddWithValue("@v", expectedVersion);
			result = await cmd.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false) == 1;
		}
		return result;
	}

	public static async Task<DropRow?> ReadGroundAsync(MySqlConnection connection, ulong id)
	{
		DropRow result;
		await using (MySqlCommand command = new MySqlCommand("SELECT id,item_sql_id,item_id,item_count,item_data,pos_x,pos_y,pos_z,dimension,row_version,status,expires_at FROM item_drops WHERE id=@id AND status='ground' AND expires_at>@now", connection))
		{
			command.Parameters.AddWithValue("@id", id);
			command.Parameters.AddWithValue("@now", ServerTime.NowMsk);
			DropRow dropRow;
			await using (MySqlDataReader reader = await command.ExecuteReaderAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
			{
				dropRow = ((await reader.ReadAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false)) ? ReadDropRow(reader) : null);
			}
			result = dropRow;
		}
		return result;
	}

	public static async Task<IReadOnlyList<DropRow>> LoadGroundForBootAsync(MySqlConnection connection)
	{
		List<DropRow> list = new List<DropRow>();
		DateTime nowMsk = ServerTime.NowMsk;
		IReadOnlyList<DropRow> result;
		await using (MySqlCommand cmd = new MySqlCommand("SELECT `id`,`item_sql_id`,`item_id`,`item_count`,`item_data`,`pos_x`,`pos_y`,`pos_z`,`dimension`,`row_version`,`status`,`expires_at` FROM `item_drops` WHERE `status`='ground' AND `expires_at`>@now ORDER BY `id`", connection))
		{
			cmd.Parameters.AddWithValue("@now", nowMsk);
			IReadOnlyList<DropRow> readOnlyList;
			await using (MySqlDataReader reader = await cmd.ExecuteReaderAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
			{
				while (await reader.ReadAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
				{
					list.Add(ReadDropRow(reader));
				}
				readOnlyList = list;
			}
			result = readOnlyList;
		}
		return result;
	}

	public static async Task<int> ExpirePastDueAsync(MySqlConnection connection, MySqlTransaction tx, CancellationToken cancellationToken = default(CancellationToken))
	{
		if (!cancellationToken.CanBeCanceled)
		{
			cancellationToken = SqlExecutionScope.CurrentToken;
		}
		using (SqlExecutionScope.Enter(cancellationToken))
		{
			List<(ulong Id, ulong Version)> rows = new List<(ulong, ulong)>();
			await using (MySqlCommand select = new MySqlCommand("SELECT `id`,`row_version` FROM `item_drops` WHERE `status`='ground' AND `expires_at`<=@now ORDER BY `id` LIMIT 128 FOR UPDATE", connection, tx))
			{
				select.Parameters.AddWithValue("@now", ServerTime.NowMsk);
				await using MySqlDataReader reader = await select.ExecuteReaderAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
				while (await reader.ReadAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false))
				{
					rows.Add((reader.GetUInt64(0), reader.GetUInt64(1)));
				}
			}
			foreach (var item in rows)
			{
				cancellationToken.ThrowIfCancellationRequested();
				await MarkExpiredCasAsync(connection, tx, item.Id, item.Version).ConfigureAwait(continueOnCapturedContext: false);
			}
			return rows.Count;
		}
	}

	private static async Task<List<ItemLedger.MutationSnap>?> PlaceGroundItemIntoBagAsync(MySqlConnection connection, MySqlTransaction tx, DropRow drop, string targetDataId, string targetLocation, int maxSlots, bool stack)
	{
		await using (MySqlCommand peekCmd = new MySqlCommand("SELECT `auto_id` FROM `items_data` WHERE `auto_id`=@id LIMIT 1", connection, tx))
		{
			peekCmd.Parameters.AddWithValue("@id", drop.ItemSqlId);
			if (await peekCmd.ExecuteScalarAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false) != null)
			{
				return await ItemLedger.PlaceExistingIntoBagAsync(connection, tx, drop.ItemSqlId, targetDataId, targetLocation, maxSlots, stack).ConfigureAwait(continueOnCapturedContext: false);
			}
		}
		ItemRamHydrator.ClearAppliedVersion(drop.ItemSqlId);
		ItemLedger.CommitPlanResult commitPlanResult = await ItemLedger.TryCommitPlanWithFixedSqlIdAsync(connection, tx, targetDataId, targetLocation, drop.ItemSqlId, (ItemId)drop.ItemId, drop.Count, drop.Data, maxSlots, stack, drop.Price).ConfigureAwait(continueOnCapturedContext: false);
		return commitPlanResult.Ok ? commitPlanResult.Snaps : null;
	}

	private static async Task SyncGroundItemCountAsync(MySqlConnection connection, MySqlTransaction tx, int itemSqlId, int remain)
	{
		if (itemSqlId <= 0)
		{
			return;
		}
		await using MySqlCommand cmd = new MySqlCommand("UPDATE `items_data` SET `item_count`=@c, `row_version`=`row_version`+1 WHERE `auto_id`=@id AND `location`=@loc", connection, tx);
		cmd.Parameters.AddWithValue("@c", remain);
		cmd.Parameters.AddWithValue("@id", itemSqlId);
		cmd.Parameters.AddWithValue("@loc", "ground");
		await cmd.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static async Task DeleteGroundBagAsync(MySqlConnection connection, MySqlTransaction tx, ulong dropId, CancellationToken cancellationToken = default(CancellationToken))
	{
		await using MySqlCommand cmd = new MySqlCommand("DELETE FROM `items_data` WHERE `data_id`=@d AND `location`=@loc", connection, tx);
		cmd.Parameters.AddWithValue("@d", GroundDataId(dropId));
		cmd.Parameters.AddWithValue("@loc", "ground");
		await cmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static async Task<(List<ItemLedger.MutationSnap> Snaps, string? ResultJson)> ConsumeHookahChargeAsync(MySqlConnection connection, MySqlTransaction tx, ulong dropId, int sqlId, Func<bool>? validate = null)
	{
		DropRow drop = await LockGroundAsync(connection, tx, dropId).ConfigureAwait(continueOnCapturedContext: false);
		if (drop == null || drop.ItemSqlId != sqlId || drop.ItemId != 249 || drop.Count != 1 || drop.ExpiresAt <= ServerTime.NowMsk)
		{
			return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:stale_hookah");
		}
		ItemLedger.SlotSnap slotSnap = (await ItemLedger.LoadSlotsForUpdateAsync(connection, tx, GroundDataId(dropId), "ground").ConfigureAwait(continueOnCapturedContext: false)).Find((ItemLedger.SlotSnap value) => !value.RamOnly && value.AutoId == sqlId && value.ItemId == 249 && value.SlotId == 0 && value.Count == 1);
		if (slotSnap == null)
		{
			return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:stale_hookah");
		}
		if (!int.TryParse(FoodItemService.InitializeGrantData(ItemId.Hookah, slotSnap.Data), out var charges) || charges <= 0)
		{
			return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:empty_hookah");
		}
		bool flag = validate != null;
		if (flag)
		{
			flag = !(await Trigger.RunOnMainThreadAsync(validate, "ConsumeHookahChargeAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Drop\\ItemDropStore.cs", 742).ConfigureAwait(continueOnCapturedContext: false));
		}
		if (flag)
		{
			return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:stale_hookah");
		}
		string data = (charges - 1).ToString(CultureInfo.InvariantCulture);
		List<ItemLedger.MutationSnap> snaps = await ItemLedger.UpdateDataInSlotAsync(connection, tx, GroundDataId(dropId), "ground", 0, data).ConfigureAwait(continueOnCapturedContext: false);
		(List<ItemLedger.MutationSnap> Snaps, string? ResultJson) result;
		await using (MySqlCommand command = new MySqlCommand("UPDATE `item_drops` SET `item_data`=@data,`row_version`=`row_version`+1,`updated_at`=@now WHERE `id`=@id AND `row_version`=@version AND `status`='ground'", connection, tx))
		{
			command.Parameters.AddWithValue("@data", data);
			command.Parameters.AddWithValue("@now", ServerTime.NowMsk);
			command.Parameters.AddWithValue("@id", dropId);
			command.Parameters.AddWithValue("@version", drop.RowVersion);
			if (await command.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false) != 1)
			{
				throw new InventoryPlanFailedException("stale_hookah", "stale_hookah");
			}
			result = (Snaps: snaps, ResultJson: (drop.RowVersion + 1).ToString(CultureInfo.InvariantCulture));
		}
		return result;
	}

	private static async Task<DropRow?> LockGroundAsync(MySqlConnection connection, MySqlTransaction tx, ulong dropId)
	{
		DropRow result;
		await using (MySqlCommand cmd = new MySqlCommand("SELECT `id`,`item_sql_id`,`item_id`,`item_count`,`item_data`,`pos_x`,`pos_y`,`pos_z`,`dimension`,`row_version`,`status`,`expires_at` FROM `item_drops` WHERE `id`=@id AND `status`='ground' FOR UPDATE", connection, tx))
		{
			cmd.Parameters.AddWithValue("@id", dropId);
			DropRow dropRow;
			await using (MySqlDataReader reader = await cmd.ExecuteReaderAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
			{
				dropRow = ((await reader.ReadAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false)) ? ReadDropRow(reader) : null);
			}
			result = dropRow;
		}
		return result;
	}

	private static DropRow ReadDropRow(MySqlDataReader reader)
	{
		return new DropRow
		{
			Id = reader.GetUInt64(0),
			ItemSqlId = reader.GetInt32(1),
			ItemId = (short)((!reader.IsDBNull(2)) ? reader.GetInt16(2) : 0),
			Count = ((!reader.IsDBNull(3)) ? reader.GetInt32(3) : 0),
			Data = (reader.IsDBNull(4) ? null : reader.GetString(4)),
			Price = 0,
			X = (reader.IsDBNull(5) ? 0.0 : reader.GetDouble(5)),
			Y = (reader.IsDBNull(6) ? 0.0 : reader.GetDouble(6)),
			Z = (reader.IsDBNull(7) ? 0.0 : reader.GetDouble(7)),
			Dimension = ((!reader.IsDBNull(8)) ? reader.GetInt32(8) : 0),
			RowVersion = (reader.IsDBNull(9) ? 1 : reader.GetUInt64(9)),
			Status = (reader.IsDBNull(10) ? "ground" : reader.GetString(10)),
			ExpiresAt = (reader.IsDBNull(11) ? ServerTime.NowMsk : reader.GetDateTime(11))
		};
	}

	private static async Task<DropRow?> InsertGroundRowAsync(MySqlConnection connection, MySqlTransaction tx, int itemSqlId, short itemId, int count, string? itemData, int price, double x, double y, double z, int dimension, int? droppedByUuid)
	{
		itemId = (short)InventoryItemRetirement.Resolve((ItemId)itemId);
		if (count <= 0 || itemSqlId <= 0 || InventoryItemRetirement.IsRemoved((ItemId)itemId))
		{
			return null;
		}
		ulong? existingId = null;
		ulong existingVersion = 1uL;
		string existingStatus = "ground";
		await using (MySqlCommand lockCmd = new MySqlCommand("SELECT `id`,`status`,`row_version` FROM `item_drops` WHERE `active_item_sql_id`=@sid FOR UPDATE", connection, tx))
		{
			lockCmd.Parameters.AddWithValue("@sid", itemSqlId);
			await using MySqlDataReader reader = await lockCmd.ExecuteReaderAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			if (await reader.ReadAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
			{
				existingId = reader.GetUInt64(0);
				existingStatus = (reader.IsDBNull(1) ? "ground" : reader.GetString(1));
				existingVersion = (reader.IsDBNull(2) ? 1 : reader.GetUInt64(2));
			}
		}
		if (existingId.HasValue && existingStatus == "ground")
		{
			string liveDataId = null;
			string liveLocation = null;
			await using (MySqlCommand lockCmd = new MySqlCommand("SELECT `data_id`,`location` FROM `items_data` WHERE `auto_id`=@id FOR UPDATE", connection, tx))
			{
				lockCmd.Parameters.AddWithValue("@id", itemSqlId);
				await using MySqlDataReader reader = await lockCmd.ExecuteReaderAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
				if (await reader.ReadAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
				{
					liveDataId = (reader.IsDBNull(0) ? null : reader.GetString(0));
					liveLocation = (reader.IsDBNull(1) ? null : reader.GetString(1));
				}
			}
			string b = GroundDataId(existingId.Value);
			if (string.Equals(liveDataId, b, StringComparison.Ordinal) && string.Equals(liveLocation, "ground", StringComparison.Ordinal))
			{
				return await LockGroundAsync(connection, tx, existingId.Value).ConfigureAwait(continueOnCapturedContext: false);
			}
			if (!(await MarkExpiredCasAsync(connection, tx, existingId.Value, existingVersion).ConfigureAwait(continueOnCapturedContext: false)))
			{
				return null;
			}
			Log.Write($"stale ground expired reason=stale_conflict sqlId={itemSqlId} dropId={existingId.Value}");
		}
		DateTime nowMsk = ServerTime.NowMsk;
		DateTime expiresAt = nowMsk.AddMinutes(15.0);
		await using (MySqlCommand lockCmd = new MySqlCommand("INSERT INTO `item_drops` (`item_sql_id`,`item_id`,`item_count`,`item_data`,`pos_x`,`pos_y`,`pos_z`,`dimension`,`dropped_by_uuid`,`row_version`,`status`,`created_at`,`updated_at`,`expires_at`) VALUES (@sid,@iid,@c,@d,@x,@y,@z,@dim,@u,1,'ground',@now,@now,@exp)", connection, tx))
		{
			lockCmd.Parameters.AddWithValue("@sid", itemSqlId);
			lockCmd.Parameters.AddWithValue("@iid", itemId);
			lockCmd.Parameters.AddWithValue("@c", count);
			lockCmd.Parameters.AddWithValue("@d", ((object)itemData) ?? ((object)DBNull.Value));
			lockCmd.Parameters.AddWithValue("@x", x);
			lockCmd.Parameters.AddWithValue("@y", y);
			lockCmd.Parameters.AddWithValue("@z", z);
			lockCmd.Parameters.AddWithValue("@dim", dimension);
			lockCmd.Parameters.AddWithValue("@u", ((object)droppedByUuid) ?? DBNull.Value);
			lockCmd.Parameters.AddWithValue("@now", nowMsk);
			lockCmd.Parameters.AddWithValue("@exp", expiresAt);
			await lockCmd.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
		}
		ulong id;
		await using (MySqlCommand lockCmd = new MySqlCommand("SELECT LAST_INSERT_ID()", connection, tx))
		{
			id = Convert.ToUInt64(await lockCmd.ExecuteScalarAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false));
		}
		return new DropRow
		{
			Id = id,
			ItemSqlId = itemSqlId,
			ItemId = itemId,
			Count = count,
			Data = itemData,
			Price = 0,
			X = x,
			Y = y,
			Z = z,
			Dimension = dimension,
			RowVersion = 1uL,
			Status = "ground",
			ExpiresAt = expiresAt
		};
	}
}
