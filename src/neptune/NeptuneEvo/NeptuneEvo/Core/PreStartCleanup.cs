using System;
using System.Threading.Tasks;
using MySqlConnector;
using NeptuneEvo.Utils;
using Redage.SDK;

namespace NeptuneEvo.Core;

public static class PreStartCleanup
{
	private static readonly nLog Log = new nLog("Core.PreStartCleanup");

	private const int OrphanItemsCleanupBatchSize = 10000;

	public static async Task PerformPreStartCleanup()
	{
		try
		{
			Log.Write("Starting cleanup for main database...");
			MemoryProbe.Checkpoint("PreStartCleanup.deletes.begin");
			int mainSuccessCount = 0;
			int mainErrorCount = 0;
			DateTime value = ServerTime.NowMsk.AddDays(-14.0);
			DateTime value2 = ServerTime.NowMsk.AddDays(-30.0);
			DateTime value3 = ServerTime.NowMsk.AddMonths(-2);
			(string, DateTime?, string)[] array = new (string, DateTime?, string)[10]
			{
				("DELETE FROM phonemessage WHERE Date < @cutoff", value, "phonemessage"),
				("DELETE FROM businesshistory WHERE Date < @cutoff", value2, "businesshistory"),
				("DELETE FROM fractionlogs WHERE time < @cutoff", value, "fractionlogs"),
				("DELETE FROM orglogs WHERE time < @cutoff", value, "orglogs"),
				("DELETE FROM reports WHERE closed IS NOT NULL AND closed < @cutoff", value3, "reports"),
				("DELETE FROM `items_data` WHERE `data_id` REGEXP 'vehicle_(ARMY|B|EMS|FIB|GOV|LSSD|NEWS|PD)[0-9]{2,4}$'", null, "items_data"),
				("DELETE FROM `items_data` WHERE `data_id` LIKE '%vehicle_VZH%'", null, "vehicle_VZH"),
				("DELETE FROM `items_data` WHERE `data_id` LIKE '%tayniki_%'", null, "tayniki_"),
				("DELETE FROM `resource_vehicle_cargo` WHERE `auto_id`>0 AND `iron`<=0 AND `sand`<=0 AND `wood`<=0 AND `chips`<=0", null, "resource_vehicle_cargo"),
				("DELETE FROM `item_drops` WHERE `id`>0 AND `status` IN ('picked','expired')", null, "item_drops")
			};
			(string deleteQuery, DateTime? cutoff, string tableName)[] array2 = array;
			for (int i = 0; i < array2.Length; i++)
			{
				var (commandText, dateTime, tableName) = array2[i];
				try
				{
					MySqlCommand mySqlCommand = new MySqlCommand(commandText);
					if (dateTime.HasValue)
					{
						mySqlCommand.Parameters.AddWithValue("@cutoff", dateTime.Value);
					}
					int num = await MySQL.QueryAsyncAffected(mySqlCommand);
					Log.Write($"PreStartCleanup {tableName} deleted={num}");
					mainSuccessCount++;
				}
				catch (Exception ex)
				{
					Log.Write("Error processing main DB table '" + tableName + "': " + ex.Message, nLog.Type.Warn);
					mainErrorCount++;
				}
			}
			Log.Write($"Main DB cleanup finished. Success: {mainSuccessCount}, Errors: {mainErrorCount}.");
			MemoryProbe.Checkpoint("PreStartCleanup.deletes.done");
		}
		catch (Exception ex2)
		{
			Log.Write("CRITICAL ERROR IN PerformPreStartCleanup: " + ex2.Message + "\n" + ex2.StackTrace, nLog.Type.Error);
		}
	}

	public static async Task PerformOrphanItemsCleanup()
	{
		MemoryProbe.Checkpoint("PreStartCleanup.orphanVehicles.begin");
		await CleanupOrphanVehicleItems();
		MemoryProbe.Checkpoint("PreStartCleanup.orphanVehicles.done");
		await CleanupOrphanBackpackItems();
		MemoryProbe.Checkpoint("PreStartCleanup.orphanBackpacks.done");
	}

	private static async Task CleanupOrphanVehicleItems()
	{
		try
		{
			DateTime started = DateTime.Now;
			long totalDeleted = 0L;
			int batches = 0;
			string sql = "DELETE FROM `items_data` WHERE `auto_id` IN (SELECT `auto_id` FROM (SELECT i.`auto_id` FROM `items_data` i LEFT JOIN `vehicles` v ON v.`auto_id` = CAST(SUBSTRING(i.`data_id`, 9) AS UNSIGNED) LEFT JOIN `orgvehicles` ov ON ov.`number` = SUBSTRING(i.`data_id`, 9) WHERE i.`data_id` LIKE 'vehicle\\_%' AND v.`auto_id` IS NULL AND ov.`number` IS NULL " + $"LIMIT {10000}" + ") t)";
			while (true)
			{
				int num;
				try
				{
					num = await MySQL.QueryAsyncAffected(new MySqlCommand(sql));
				}
				catch (Exception ex)
				{
					Log.Write("CleanupOrphanVehicleItems batch error: " + ex.Message, nLog.Type.Warn);
					break;
				}
				if (num <= 0)
				{
					break;
				}
				totalDeleted += num;
				batches++;
				Log.Write($"CleanupOrphanVehicleItems batch #{batches}: deleted {num} (total {totalDeleted})");
			}
			Log.Write($"CleanupOrphanVehicleItems done. Batches: {batches}, deleted: {totalDeleted}, elapsed: {DateTime.Now - started}");
		}
		catch (Exception ex2)
		{
			Log.Write("CleanupOrphanVehicleItems Exception: " + ex2.Message, nLog.Type.Warn);
		}
	}

	private static async Task CleanupOrphanBackpackItems()
	{
		try
		{
			DateTime started = DateTime.Now;
			long totalDeleted = 0L;
			int batches = 0;
			string sql = "DELETE FROM `items_data` WHERE `auto_id` IN (SELECT `auto_id` FROM (SELECT i.`auto_id` FROM `items_data` i LEFT JOIN `items_data` b ON b.`auto_id` = CAST(SUBSTRING(i.`data_id`, 10) AS UNSIGNED) AND b.`item_id` = -5 WHERE i.`data_id` LIKE 'backpack\\_%' AND b.`auto_id` IS NULL " + $"LIMIT {10000}" + ") t)";
			while (true)
			{
				int num;
				try
				{
					num = await MySQL.QueryAsyncAffected(new MySqlCommand(sql));
				}
				catch (Exception ex)
				{
					Log.Write("CleanupOrphanBackpackItems batch error: " + ex.Message, nLog.Type.Warn);
					break;
				}
				if (num <= 0)
				{
					break;
				}
				totalDeleted += num;
				batches++;
				Log.Write($"CleanupOrphanBackpackItems batch #{batches}: deleted {num} (total {totalDeleted})");
			}
			Log.Write($"CleanupOrphanBackpackItems done. Batches: {batches}, deleted: {totalDeleted}, elapsed: {DateTime.Now - started}");
		}
		catch (Exception ex2)
		{
			Log.Write("CleanupOrphanBackpackItems Exception: " + ex2.Message, nLog.Type.Warn);
		}
	}
}
