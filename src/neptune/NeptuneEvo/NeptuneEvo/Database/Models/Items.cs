using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;
using Database;
using MySqlConnector;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Fractions.SupplyRequests;
using NeptuneEvo.Inventory;
using Redage.SDK;

namespace NeptuneEvo.Database.Models;

public class Items
{
	private static readonly nLog Log = new nLog("Database.Items");

	private static readonly ConcurrentDictionary<int, byte> BusySqlIds = new ConcurrentDictionary<int, byte>();

	private static readonly ConcurrentDictionary<string, int> PendingBags = new ConcurrentDictionary<string, int>(StringComparer.Ordinal);

	private static readonly ConcurrentDictionary<int, byte> DeletedSqlIds = new ConcurrentDictionary<int, byte>();

	private static readonly ConcurrentDictionary<int, byte> PendingInserts = new ConcurrentDictionary<int, byte>();

	public const int DataIdMaxLength = 22;

	public static void Start()
	{
		WorkerLifecycle.Start("Items", WorkerAsync);
	}

	private static async Task WorkerAsync(CancellationToken cancellationToken)
	{
		while (!cancellationToken.IsCancellationRequested)
		{
			try
			{
				await FlushAsync();
				NeptuneEvo.Chars.Repository.SweepUnload();
			}
			catch (Exception ex)
			{
				Log.Write("LogsWorker Exception: " + ex.ToString());
			}
			await Task.Delay(30000, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
		}
	}

	public static async Task FlushAsync(ServerBD? db = null)
	{
		try
		{
			await InventoryWriteChannel.WaitEmptyAsync(TimeSpan.FromSeconds(15.0)).ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (Exception arg)
		{
			Log.Write($"FlushAsync WaitEmpty Exception: {arg}");
			throw;
		}
	}

	public static bool IsItemBusy(int sqlId)
	{
		if (sqlId > 0)
		{
			if (!BusySqlIds.ContainsKey(sqlId))
			{
				return PendingInserts.ContainsKey(sqlId);
			}
			return true;
		}
		return false;
	}

	public static bool HasPendingForDataId(string dataId)
	{
		if (!string.IsNullOrEmpty(dataId))
		{
			return PendingBags.ContainsKey(dataId);
		}
		return false;
	}

	public static void MarkBagPending(string dataId)
	{
		if (!string.IsNullOrEmpty(dataId))
		{
			PendingBags.AddOrUpdate(dataId, 1, (string _, int n) => n + 1);
		}
	}

	public static void ClearBagPending(string dataId)
	{
		if (!string.IsNullOrEmpty(dataId))
		{
			PendingBags.AddOrUpdate(dataId, 0, (string _, int n) =>
			{
				int num = n - 1;
				return (num > 0) ? num : 0;
			});
			if (PendingBags.TryGetValue(dataId, out var value) && value <= 0)
			{
				PendingBags.TryRemove(dataId, out var _);
			}
		}
	}

	public static void MarkItemBusy(int sqlId)
	{
		if (sqlId > 0)
		{
			BusySqlIds[sqlId] = 1;
		}
	}

	public static void ClearItemBusy(int sqlId)
	{
		if (sqlId > 0)
		{
			BusySqlIds.TryRemove(sqlId, out var _);
		}
	}

	public static void MarkItemDeleted(int sqlId)
	{
		if (sqlId > 0)
		{
			DeletedSqlIds[sqlId] = 1;
			BusySqlIds.TryRemove(sqlId, out var value);
			PendingInserts.TryRemove(sqlId, out value);
		}
	}

	public static void ClearItemDeleted(int sqlId)
	{
		if (sqlId > 0)
		{
			DeletedSqlIds.TryRemove(sqlId, out var _);
		}
	}

	public static void MarkPendingInsert(int sqlId)
	{
		if (sqlId > 0)
		{
			PendingInserts[sqlId] = 1;
		}
	}

	public static void ClearPendingInsert(int sqlId)
	{
		if (sqlId > 0)
		{
			PendingInserts.TryRemove(sqlId, out var _);
		}
	}

	public static bool IsPendingInsert(int sqlId)
	{
		if (sqlId > 0)
		{
			return PendingInserts.ContainsKey(sqlId);
		}
		return false;
	}

	public static async Task<bool> UpdateItemDataIdInTxAsync(MySqlConnection connection, MySqlTransaction tx, int autoId, string dataId)
	{
		if (autoId <= 0 || string.IsNullOrEmpty(dataId))
		{
			return false;
		}
		RequireDataId(dataId);
		bool result;
		await using (MySqlCommand cmd = new MySqlCommand("UPDATE `items_data` SET `data_id`=@did, `row_version`=`row_version`+1 WHERE `auto_id`=@id", connection, tx))
		{
			cmd.Parameters.AddWithValue("@did", dataId);
			cmd.Parameters.AddWithValue("@id", autoId);
			result = await cmd.ExecuteNonQueryAsync().ConfigureAwait(continueOnCapturedContext: false) == 1;
		}
		return result;
	}

	public static async Task<bool> UpdateItemCountInTxAsync(MySqlConnection connection, MySqlTransaction tx, int autoId, int newCount)
	{
		if (newCount < 0)
		{
			throw new InvalidOperationException($"item_count cannot be negative sqlId={autoId} count={newCount}");
		}
		bool result;
		await using (MySqlCommand cmd = new MySqlCommand("UPDATE `items_data` SET `item_count`=@c WHERE `auto_id`=@id", connection, tx))
		{
			cmd.Parameters.AddWithValue("@c", newCount);
			cmd.Parameters.AddWithValue("@id", autoId);
			result = await cmd.ExecuteNonQueryAsync().ConfigureAwait(continueOnCapturedContext: false) == 1;
		}
		return result;
	}

	public static bool IsItemDeleted(int sqlId)
	{
		if (sqlId > 0)
		{
			return DeletedSqlIds.ContainsKey(sqlId);
		}
		return false;
	}

	public static void RequireDataId(string dataId)
	{
		if (string.IsNullOrEmpty(dataId))
		{
			throw new ArgumentException("items_data.data_id is empty", "dataId");
		}
		if (dataId.Length > 22)
		{
			throw new ArgumentOutOfRangeException("dataId", dataId, $"items_data.data_id length {dataId.Length} exceeds {22}");
		}
	}

	public static async Task<int> InsertItemInTxAsync(MySqlConnection connection, MySqlTransaction tx, string dataId, short itemId, int itemCount, string? itemData, string location, short slotId)
	{
		RequireDataId(dataId);
		itemId = (short)InventoryItemRetirement.Resolve((ItemId)itemId);
		MaterialSupplyRules.ValidateDestination((ItemId)itemId, dataId, location);
		if (InventoryItemRetirement.IsRemoved((ItemId)itemId))
		{
			throw new InventoryPlanFailedException("unknown_item", $"Item {itemId} has been retired");
		}
		await using (MySqlCommand cmd = new MySqlCommand("INSERT INTO `items_data` (`data_id`,`item_id`,`item_count`,`item_data`,`location`,`slotId`,`row_version`) VALUES (@did,@iid,@c,@d,@loc,@slot,1)", connection, tx))
		{
			cmd.Parameters.AddWithValue("@did", dataId);
			cmd.Parameters.AddWithValue("@iid", itemId);
			cmd.Parameters.AddWithValue("@c", itemCount);
			cmd.Parameters.AddWithValue("@d", ((object)itemData) ?? ((object)DBNull.Value));
			cmd.Parameters.AddWithValue("@loc", location);
			cmd.Parameters.AddWithValue("@slot", slotId);
			await cmd.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
		}
		int result;
		await using (MySqlCommand idCmd = new MySqlCommand("SELECT LAST_INSERT_ID()", connection, tx))
		{
			int num = Convert.ToInt32(await idCmd.ExecuteScalarAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false));
			if (num <= 0)
			{
				throw new InvalidOperationException("items_data AUTO_INCREMENT returned invalid id");
			}
			result = num;
		}
		return result;
	}

	public static async Task InsertItemInTxAsync(MySqlConnection connection, MySqlTransaction tx, int autoId, string dataId, short itemId, int itemCount, string? itemData, string location, short slotId)
	{
		if (autoId <= 0)
		{
			throw new ArgumentOutOfRangeException("autoId");
		}
		RequireDataId(dataId);
		itemId = (short)InventoryItemRetirement.Resolve((ItemId)itemId);
		MaterialSupplyRules.ValidateDestination((ItemId)itemId, dataId, location);
		if (InventoryItemRetirement.IsRemoved((ItemId)itemId))
		{
			throw new InventoryPlanFailedException("unknown_item", $"Item {itemId} has been retired");
		}
		await using MySqlCommand cmd = new MySqlCommand("INSERT INTO `items_data` (`auto_id`,`data_id`,`item_id`,`item_count`,`item_data`,`location`,`slotId`,`row_version`) VALUES (@id,@did,@iid,@c,@d,@loc,@slot,1)", connection, tx);
		cmd.Parameters.AddWithValue("@id", autoId);
		cmd.Parameters.AddWithValue("@did", dataId);
		cmd.Parameters.AddWithValue("@iid", itemId);
		cmd.Parameters.AddWithValue("@c", itemCount);
		cmd.Parameters.AddWithValue("@d", ((object)itemData) ?? ((object)DBNull.Value));
		cmd.Parameters.AddWithValue("@loc", location);
		cmd.Parameters.AddWithValue("@slot", slotId);
		await cmd.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
	}
}
