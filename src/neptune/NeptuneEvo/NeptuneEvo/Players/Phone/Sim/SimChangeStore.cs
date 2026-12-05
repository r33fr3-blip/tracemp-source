using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MySqlConnector;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.Utils;
using Redage.SDK;

namespace NeptuneEvo.Players.Phone.Sim;

public static class SimChangeStore
{
	public static async Task<List<ItemLedger.MutationSnap>> ChangeInTransactionAsync(MySqlConnection connection, MySqlTransaction transaction, int uuid, int expectedSim, int newSim, int itemSqlId, string location, short slot)
	{
		if (uuid <= 0 || (expectedSim != -1 && expectedSim <= 0) || (newSim != -1 && newSim <= 0) || expectedSim == newSim || newSim == uuid || (newSim != -1 && (itemSqlId <= 0 || location != "inventory" || slot < 0 || slot >= 35)))
		{
			throw new InventoryPlanFailedException("invalid_sim", "Invalid SIM change request");
		}
		if (transaction.Connection != connection)
		{
			throw new ArgumentException("SIM change transaction connection mismatch");
		}
		string dataId = "char_" + uuid;
		EconomyWriteCoordinator.AssertHeld(EconomyWriteCoordinator.Character(uuid), InventoryWriteChannel.BagKey(dataId));
		if (newSim != -1)
		{
			EconomyWriteCoordinator.AssertHeld("sim:" + newSim);
		}
		CancellationToken ct = SqlExecutionScope.CurrentToken;
		await SqlTransactionTables.RequireInnoDbAsync(connection, transaction, ct, "characters", "items_data").ConfigureAwait(continueOnCapturedContext: false);
		await using (MySqlCommand actor = new MySqlCommand("SELECT `sim` FROM `characters` WHERE `uuid`=@u AND `IsDelete`=0 FOR UPDATE", connection, transaction))
		{
			actor.Parameters.AddWithValue("@u", uuid);
			object obj = await actor.ExecuteScalarAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
			if (obj == null || ((obj == DBNull.Value) ? (-1) : Convert.ToInt32(obj)) != expectedSim)
			{
				throw new InventoryPlanFailedException("sim_changed", "SIM change source is stale");
			}
		}
		await using (MySqlCommand actor = new MySqlCommand("SELECT 1 FROM `economy_ops` WHERE `domain`='wipe' AND `external_id`=@u AND `status` IN (@p,@r,@f,@d) LIMIT 1", connection, transaction))
		{
			actor.Parameters.AddWithValue("@u", uuid);
			actor.Parameters.AddWithValue("@p", "pending");
			actor.Parameters.AddWithValue("@r", "running");
			actor.Parameters.AddWithValue("@f", "failed");
			actor.Parameters.AddWithValue("@d", "dead");
			if (await actor.ExecuteScalarAsync(ct).ConfigureAwait(continueOnCapturedContext: false) != null)
			{
				throw new InventoryPlanFailedException("character_wipe", "SIM change target is being wiped");
			}
		}
		List<ItemLedger.MutationSnap> snaps;
		if (newSim == -1)
		{
			snaps = await ItemLedger.CommitPlanAsync(connection, transaction, dataId, "inventory", ItemId.SimCard, 1, expectedSim.ToString(CultureInfo.InvariantCulture), 35, stack: false, 0).ConfigureAwait(continueOnCapturedContext: false);
		}
		else
		{
			await using (MySqlCommand actor = new MySqlCommand("SELECT 1 FROM `characters` WHERE `sim`=@s AND `uuid`<>@u LIMIT 1", connection, transaction))
			{
				actor.Parameters.AddWithValue("@s", newSim);
				actor.Parameters.AddWithValue("@u", uuid);
				if (await actor.ExecuteScalarAsync(ct).ConfigureAwait(continueOnCapturedContext: false) != null)
				{
					throw new InventoryPlanFailedException("sim_assigned", "SIM number is already installed");
				}
			}
			ItemLedger.SlotSnap source = (await ItemLedger.LoadSlotsForUpdateAsync(connection, transaction, dataId, location, includeInvalidSlots: false, includeRamOccupancy: false).ConfigureAwait(continueOnCapturedContext: false)).SingleOrDefault((ItemLedger.SlotSnap row) => row.AutoId == itemSqlId && row.SlotId == slot);
			if (source == null || source.ItemId != 271 || source.Count != 1 || !int.TryParse(source.Data, NumberStyles.None, CultureInfo.InvariantCulture, out var result) || result != newSim)
			{
				throw new InventoryPlanFailedException("sim_item_changed", "SIM inventory source is stale");
			}
			if (expectedSim == -1)
			{
				snaps = await ItemLedger.DeleteSqlIdAsync(connection, transaction, itemSqlId).ConfigureAwait(continueOnCapturedContext: false);
				if (snaps.Count != 1)
				{
					throw new InventoryPlanFailedException("sim_item_changed", "SIM inventory source disappeared");
				}
			}
			else
			{
				await using MySqlCommand actor = new MySqlCommand("UPDATE `items_data` SET `item_data`=@d,`row_version`=`row_version`+1 WHERE `auto_id`=@i AND `row_version`=@v", connection, transaction);
				actor.Parameters.AddWithValue("@d", expectedSim.ToString(CultureInfo.InvariantCulture));
				actor.Parameters.AddWithValue("@i", itemSqlId);
				actor.Parameters.AddWithValue("@v", source.RowVersion);
				if (await actor.ExecuteNonQueryAsync(ct).ConfigureAwait(continueOnCapturedContext: false) != 1)
				{
					throw new InventoryPlanFailedException("sim_item_changed", "SIM inventory source version changed");
				}
				snaps = new List<ItemLedger.MutationSnap>
				{
					new ItemLedger.MutationSnap
					{
						AutoId = itemSqlId,
						DataId = dataId,
						Location = location,
						SlotId = slot,
						ItemId = source.ItemId,
						Count = 1,
						Data = expectedSim.ToString(CultureInfo.InvariantCulture),
						Price = source.Price,
						RowVersion = source.RowVersion + 1
					}
				};
			}
		}
		List<ItemLedger.MutationSnap> result2;
		await using (MySqlCommand update = new MySqlCommand("UPDATE `characters` SET `sim`=@s WHERE `uuid`=@u", connection, transaction))
		{
			update.Parameters.AddWithValue("@s", newSim);
			update.Parameters.AddWithValue("@u", uuid);
			if (await update.ExecuteNonQueryAsync(ct).ConfigureAwait(continueOnCapturedContext: false) != 1)
			{
				throw new InventoryPlanFailedException("sim_changed", "SIM change target disappeared");
			}
			result2 = snaps;
		}
		return result2;
	}
}
