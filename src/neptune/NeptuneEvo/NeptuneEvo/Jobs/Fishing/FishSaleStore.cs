using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MySqlConnector;
using NeptuneEvo.Chars;
using NeptuneEvo.Utils;

namespace NeptuneEvo.Jobs.Fishing;

public static class FishSaleStore
{
	public static async Task<FishSaleResult> SellAsync(MySqlConnection connection, string operationId, int uuid, short itemId, int amount, int price, DateTime window, int limit, Func<MySqlConnection, MySqlTransaction, CancellationToken, Task> enqueueReward, CancellationToken ct)
	{
		if (string.IsNullOrWhiteSpace(operationId) || operationId.Length > 191 || uuid <= 0 || amount <= 0 || price <= 0 || limit <= 0)
		{
			throw new ArgumentException("Invalid fish sale");
		}
		if (enqueueReward == null)
		{
			throw new ArgumentNullException("enqueueReward");
		}
		ct.ThrowIfCancellationRequested();
		await SqlTransactionTables.RequireInnoDbAsync(connection, ct, "fishing_sell_quota", "items_data").ConfigureAwait(continueOnCapturedContext: false);
		FishSaleResult result2;
		await using (MySqlTransaction tx = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct).ConfigureAwait(continueOnCapturedContext: false))
		{
			try
			{
				FishSaleResult fishSaleResult3;
				await using (MySqlCommand quota = new MySqlCommand("INSERT INTO fishing_sell_quota (item_id,window_start,sold) VALUES (@i,@w,0) ON DUPLICATE KEY UPDATE item_id=item_id", connection, tx))
				{
					quota.Parameters.AddWithValue("@i", itemId);
					quota.Parameters.AddWithValue("@w", window);
					await quota.ExecuteNonQueryAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
					FishSaleResult fishSaleResult2;
					await using (MySqlCommand readQuota = new MySqlCommand("SELECT sold FROM fishing_sell_quota WHERE item_id=@i AND window_start=@w FOR UPDATE", connection, tx))
					{
						readQuota.Parameters.AddWithValue("@i", itemId);
						readQuota.Parameters.AddWithValue("@w", window);
						int sold = Convert.ToInt32(await readQuota.ExecuteScalarAsync(ct).ConfigureAwait(continueOnCapturedContext: false));
						if (sold < 0 || amount > limit - sold)
						{
							throw new InvalidOperationException("fish_quota_exhausted");
						}
						string dataId = "char_" + uuid;
						List<ItemLedger.MutationSnap> rows = new List<ItemLedger.MutationSnap>();
						await using (MySqlCommand readItems = new MySqlCommand("SELECT auto_id,item_count,item_data,slotId,row_version FROM items_data WHERE data_id=@d AND location='inventory' AND item_id=@i AND slotId>=0 AND item_count>0 ORDER BY auto_id FOR UPDATE", connection, tx))
						{
							readItems.Parameters.AddWithValue("@d", dataId);
							readItems.Parameters.AddWithValue("@i", itemId);
							await using MySqlDataReader reader = await readItems.ExecuteReaderAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
							while (await reader.ReadAsync(ct).ConfigureAwait(continueOnCapturedContext: false))
							{
								rows.Add(new ItemLedger.MutationSnap
								{
									AutoId = reader.GetInt32(0),
									Count = reader.GetInt32(1),
									Data = (reader.IsDBNull(2) ? null : reader.GetString(2)),
									SlotId = reader.GetInt16(3),
									RowVersion = reader.GetUInt64(4),
									DataId = dataId,
									Location = "inventory",
									ItemId = itemId
								});
							}
						}
						if (((IEnumerable<ItemLedger.MutationSnap>)rows).Sum((Func<ItemLedger.MutationSnap, long>)((ItemLedger.MutationSnap mutationSnap) => mutationSnap.Count)) < amount)
						{
							throw new InvalidOperationException("fish_not_enough");
						}
						FishSaleResult result = new FishSaleResult
						{
							Sold = sold + amount
						};
						int remaining = amount;
						foreach (ItemLedger.MutationSnap row in rows)
						{
							if (remaining == 0)
							{
								break;
							}
							int num = Math.Min(remaining, row.Count);
							remaining -= num;
							row.Count -= num;
							row.Deleted = row.Count == 0;
							await using MySqlCommand readItems = new MySqlCommand(row.Deleted ? "DELETE FROM items_data WHERE auto_id=@id AND row_version=@v" : "UPDATE items_data SET item_count=@n,row_version=row_version+1 WHERE auto_id=@id AND row_version=@v", connection, tx);
							readItems.Parameters.AddWithValue("@id", row.AutoId);
							readItems.Parameters.AddWithValue("@v", row.RowVersion);
							readItems.Parameters.AddWithValue("@n", row.Count);
							if (await readItems.ExecuteNonQueryAsync(ct).ConfigureAwait(continueOnCapturedContext: false) != 1)
							{
								throw new InvalidOperationException("fish_item_conflict");
							}
							row.RowVersion++;
							result.Snaps.Add(row);
						}
						FishSaleResult fishSaleResult;
						await using (MySqlCommand consume = new MySqlCommand("UPDATE fishing_sell_quota SET sold=@s WHERE item_id=@i AND window_start=@w", connection, tx))
						{
							consume.Parameters.AddWithValue("@s", result.Sold);
							consume.Parameters.AddWithValue("@i", itemId);
							consume.Parameters.AddWithValue("@w", window);
							await consume.ExecuteNonQueryAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
							await enqueueReward(connection, tx, ct).ConfigureAwait(continueOnCapturedContext: false);
							ct.ThrowIfCancellationRequested();
							await tx.CommitAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
							fishSaleResult = result;
						}
						fishSaleResult2 = fishSaleResult;
					}
					fishSaleResult3 = fishSaleResult2;
				}
				result2 = fishSaleResult3;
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
		return result2;
	}
}
