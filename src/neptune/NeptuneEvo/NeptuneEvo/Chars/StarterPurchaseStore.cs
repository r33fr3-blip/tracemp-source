using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MySqlConnector;
using NeptuneEvo.Character;
using NeptuneEvo.Core;
using NeptuneEvo.Utils;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Chars;

public sealed class StarterPurchaseStore
{
	private readonly Func<string> connectionString;

	public StarterPurchaseStore(Func<string> connectionString)
	{
		this.connectionString = connectionString;
	}

	public Task<List<ItemLedger.MutationSnap>> ReadCurrentCouponsAsync(int uuid, IReadOnlyList<ItemLedger.MutationSnap> receipt, CancellationToken ct)
	{
		return ReadCurrentItemsAsync("warehouse_" + uuid, "warehouse", receipt, ct);
	}

	public async Task<List<ItemLedger.MutationSnap>> ReadCurrentItemsAsync(string dataId, string location, IReadOnlyList<ItemLedger.MutationSnap> receipt, CancellationToken ct)
	{
		List<ItemLedger.MutationSnap> result = new List<ItemLedger.MutationSnap>();
		int[] ids = (from s in receipt
			where s.AutoId > 0
			select s.AutoId).Distinct().ToArray();
		if (ids.Length == 0)
		{
			return result;
		}
		if (ids.Length > 64)
		{
			throw new InvalidOperationException("Invalid starter coupon receipt");
		}
		List<ItemLedger.MutationSnap> result2;
		await using (MySqlConnection c = new MySqlConnection(connectionString()))
		{
			await c.OpenAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
			List<ItemLedger.MutationSnap> list2;
			await using (MySqlCommand cmd = new MySqlCommand("SELECT auto_id,item_id,item_count,item_data,slotId,row_version FROM items_data WHERE data_id=@d AND location=@loc AND auto_id IN (" + string.Join(",", ids.Select((int _, int i) => "@i" + i)) + ")", c))
			{
				cmd.Parameters.AddWithValue("@d", dataId);
				cmd.Parameters.AddWithValue("@loc", location);
				for (int num = 0; num < ids.Length; num++)
				{
					cmd.Parameters.AddWithValue("@i" + num, ids[num]);
				}
				List<ItemLedger.MutationSnap> list;
				await using (MySqlDataReader rows = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(continueOnCapturedContext: false))
				{
					while (await rows.ReadAsync(ct).ConfigureAwait(continueOnCapturedContext: false))
					{
						result.Add(new ItemLedger.MutationSnap
						{
							AutoId = rows.GetInt32(0),
							DataId = dataId,
							Location = location,
							ItemId = rows.GetInt16(1),
							Count = rows.GetInt32(2),
							Data = (rows.IsDBNull(3) ? null : rows.GetString(3)),
							SlotId = rows.GetInt16(4),
							RowVersion = rows.GetUInt64(5)
						});
					}
					list = result;
				}
				list2 = list;
			}
			result2 = list2;
		}
		return result2;
	}

	public async Task<bool> PurchaseAsync(StarterPurchase purchase, Func<MySqlConnection, MySqlTransaction, CancellationToken, Task> coupon, Func<MySqlConnection, MySqlTransaction, CancellationToken, Task> cash, CancellationToken ct)
	{
		if (purchase.Uuid <= 0 || purchase.AccountId <= 0 || purchase.Price <= 0 || purchase.PackId < 0 || purchase.PackId > 2 || purchase.LevelReward <= 0 || purchase.TraceCoins < 0 || purchase.Cash < 0 || string.IsNullOrEmpty(purchase.Vehicle))
		{
			throw new ArgumentException("Invalid starter purchase");
		}
		using CancellationTokenSource budget = SqlExecutionScope.CreateBudget(ct);
		ct = budget.Token;
		using (SqlExecutionScope.Enter(ct))
		{
			bool result;
			await using (MySqlConnection c = new MySqlConnection(connectionString()))
			{
				await c.OpenAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
				bool flag;
				await using (MySqlTransaction tx = await c.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct).ConfigureAwait(continueOnCapturedContext: false))
				{
					try
					{
						await SqlTransactionTables.RequireInnoDbAsync(c, tx, ct, "characters", "accounts", "cases", "items_data", "economy_ops", "economy_ledger", "economy_effects").ConfigureAwait(continueOnCapturedContext: false);
						EconomyOpRow economyOpRow = await EconomyOps.ReadByKeyForUpdateAsync(c, tx, purchase.Key).ConfigureAwait(continueOnCapturedContext: false);
						if (economyOpRow != null && EconomyOps.IsTerminalSuccess(economyOpRow.Status))
						{
							await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
							flag = true;
						}
						else
						{
							List<int> packs = new List<int>();
							int level;
							await using (MySqlCommand read = new MySqlCommand("SELECT starter_packs,lvl,licenses,premium_tier,premium_until,premium_last_tc_hour FROM characters WHERE uuid=@u FOR UPDATE", c, tx))
							{
								read.Parameters.AddWithValue("@u", purchase.Uuid);
								await using MySqlDataReader reader = await read.ExecuteReaderAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
								if (!(await reader.ReadAsync(ct).ConfigureAwait(continueOnCapturedContext: false)))
								{
									throw new InvalidOperationException("Starter character missing");
								}
								packs = (reader.IsDBNull(0) ? new List<int>() : (JsonConvert.DeserializeObject<List<int>>(reader.GetString(0)) ?? new List<int>()));
								level = Math.Max(reader.GetInt32(1), purchase.BaseLevel);
								List<bool> list = CharacterJsonCodec.DeserializeBoolFlags(purchase.LicensesJson, 10, 10);
								List<bool> list2 = CharacterJsonCodec.DeserializeBoolFlags(reader.IsDBNull(2) ? null : reader.GetString(2), 10, 10);
								while (list.Count < list2.Count)
								{
									list.Add(item: false);
								}
								for (int i = 0; i < list2.Count; i++)
								{
									list[i] |= list2[i];
								}
								purchase.LicensesJson = CharacterJsonCodec.SerializeBoolFlags(list) ?? "[]";
								byte b = reader.GetByte(3);
								DateTime? dateTime = (reader.IsDBNull(4) ? ((DateTime?)null) : new DateTime?(reader.GetDateTime(4)));
								if (StarterRewardMerge.KeepExistingPremium(b, dateTime, purchase.PremiumTier, purchase.PremiumUntil))
								{
									purchase.PremiumTier = b;
									purchase.PremiumUntil = dateTime;
									purchase.PremiumLastTcHour = (reader.IsDBNull(5) ? ((DateTime?)null) : new DateTime?(reader.GetDateTime(5)));
								}
							}
							if (packs.Contains(purchase.PackId))
							{
								await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
								flag = true;
							}
							else
							{
								EconomyOpRow op = (await EconomyOps.EnsureInTransaction(c, tx, purchase.Key, "starterpack", "purchase", JsonConvert.SerializeObject(purchase), purchase.Uuid, 0, purchase.AccountId).ConfigureAwait(continueOnCapturedContext: false)) ?? throw new InvalidOperationException("Starter purchase conflict");
								if (!(await AccountCurrencyEngine.TryApplyInTxAsync(c, tx, purchase.Key + ":debit", "starterpack", "debit", purchase.AccountId, AccountCurrency.RubleCoins, -purchase.Price).ConfigureAwait(continueOnCapturedContext: false)))
								{
									await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
									flag = false;
								}
								else
								{
									if (!(await AccountCurrencyEngine.TryApplyInTxAsync(c, tx, purchase.Key + ":tc", "starterpack", "reward", purchase.AccountId, AccountCurrency.TraceCoins, purchase.TraceCoins).ConfigureAwait(continueOnCapturedContext: false)))
									{
										throw new InvalidOperationException("Starter TC credit failed");
									}
									await coupon(c, tx, ct).ConfigureAwait(continueOnCapturedContext: false);
									Dictionary<byte, byte> cases = new Dictionary<byte, byte>();
									await using (MySqlCommand read = new MySqlCommand("SELECT `cases` FROM `cases` WHERE uuid=@u FOR UPDATE", c, tx))
									{
										read.Parameters.AddWithValue("@u", purchase.Uuid);
										object obj = await read.ExecuteScalarAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
										if (obj != null && obj != DBNull.Value)
										{
											cases = JsonConvert.DeserializeObject<Dictionary<byte, byte>>(Convert.ToString(obj)) ?? new Dictionary<byte, byte>();
										}
									}
									foreach (KeyValuePair<byte, byte> @case in purchase.Cases)
									{
										cases.TryGetValue(@case.Key, out var value);
										int num = checked(value + @case.Value);
										if (num > 255)
										{
											throw new InvalidOperationException("Starter case capacity exceeded");
										}
										cases[@case.Key] = (byte)num;
									}
									await using (MySqlCommand read = new MySqlCommand("INSERT INTO `cases`(uuid,`cases`) VALUES(@u,@c) ON DUPLICATE KEY UPDATE `cases`=VALUES(`cases`)", c, tx))
									{
										read.Parameters.AddWithValue("@u", purchase.Uuid);
										read.Parameters.AddWithValue("@c", JsonConvert.SerializeObject(cases));
										await read.ExecuteNonQueryAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
									}
									packs.Add(purchase.PackId);
									await using (MySqlCommand read = new MySqlCommand("UPDATE characters SET lvl=@lvl,licenses=@licenses,starter_packs=@packs,premium_tier=@tier,premium_until=@until,premium_last_tc_hour=@last WHERE uuid=@u", c, tx))
									{
										read.Parameters.AddWithValue("@u", purchase.Uuid);
										read.Parameters.AddWithValue("@lvl", checked(level + purchase.LevelReward));
										read.Parameters.AddWithValue("@licenses", purchase.LicensesJson);
										read.Parameters.AddWithValue("@packs", JsonConvert.SerializeObject(packs));
										read.Parameters.AddWithValue("@last", ((object)purchase.PremiumLastTcHour) ?? DBNull.Value);
										read.Parameters.AddWithValue("@tier", purchase.PremiumTier);
										read.Parameters.AddWithValue("@until", ((object)purchase.PremiumUntil) ?? DBNull.Value);
										await read.ExecuteNonQueryAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
									}
									await cash(c, tx, ct).ConfigureAwait(continueOnCapturedContext: false);
									await EconomyEffects.EnqueueInTransaction(c, tx, op.Id, "starterpack", purchase.ProjectionKey, JsonConvert.SerializeObject(new
									{
										Uuid = purchase.Uuid,
										AccountId = purchase.AccountId,
										Coupon = purchase.CouponSnaps
									}), purchase.Key).ConfigureAwait(continueOnCapturedContext: false);
									if (!(await EconomyOps.MarkStatusInTransaction(c, tx, op.Id, op.Status, "completed").ConfigureAwait(continueOnCapturedContext: false)))
									{
										throw new InvalidOperationException("Starter receipt rejected");
									}
									await tx.CommitAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
									flag = true;
								}
							}
						}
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
				result = flag;
			}
			return result;
		}
	}
}
