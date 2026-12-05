using System;
using System.Data;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MySqlConnector;
using NeptuneEvo.Core;
using NeptuneEvo.Utils;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Chars;

public sealed class DonateSlotStore
{
	private readonly Func<string> connectionString;

	public DonateSlotStore(Func<string> connectionString)
	{
		this.connectionString = connectionString;
	}

	private static string Fingerprint(DonateSlotPurchase p)
	{
		return JsonConvert.SerializeObject(new
		{
			AccountId = p.AccountId,
			ActorUuid = p.ActorUuid,
			Slot = p.Slot,
			Price = p.Price,
			Recipients = p.Recipients.OrderBy((int x) => x)
		});
	}

	private static async Task<bool> IsCompleted(MySqlConnection c, MySqlTransaction tx, DonateSlotPurchase p)
	{
		EconomyOpRow economyOpRow = await EconomyOps.ReadByKeyForUpdateAsync(c, tx, p.Key).ConfigureAwait(continueOnCapturedContext: false);
		if (economyOpRow == null)
		{
			return false;
		}
		DonateSlotPurchase p2 = JsonConvert.DeserializeObject<DonateSlotPurchase>(economyOpRow.PayloadJson ?? "") ?? throw new InvalidOperationException("Slot receipt missing");
		if (economyOpRow.ActorUuid != p.ActorUuid || Fingerprint(p2) != Fingerprint(p))
		{
			throw new InvalidOperationException("Slot receipt identity mismatch");
		}
		return EconomyOps.IsTerminalSuccess(economyOpRow.Status);
	}

	public async Task<bool> PurchaseAsync(DonateSlotPurchase p, CancellationToken ct)
	{
		if (!Guid.TryParseExact(p.Id, "N", out var _) || p.AccountId <= 0 || p.ActorUuid < 0 || p.Slot < 0 || p.Slot > 2 || p.Price <= 0 || p.Recipients.Length > 3 || p.Recipients.Any((int x) => x <= 0) || p.Recipients.Distinct().Count() != p.Recipients.Length || (p.ActorUuid > 0 && (p.Recipients.Length != 1 || p.Recipients[0] != p.ActorUuid)))
		{
			throw new ArgumentException("Invalid slot purchase");
		}
		using CancellationTokenSource budget = SqlExecutionScope.CreateBudget(ct);
		ct = budget.Token;
		using (SqlExecutionScope.Enter(ct))
		{
			bool result2;
			await using (MySqlConnection c = new MySqlConnection(connectionString()))
			{
				await c.OpenAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
				bool flag;
				await using (MySqlTransaction tx = await c.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct).ConfigureAwait(continueOnCapturedContext: false))
				{
					try
					{
						await SqlTransactionTables.RequireInnoDbAsync(c, tx, ct, "accounts", "characters", "economy_ops", "economy_ledger", "economy_effects").ConfigureAwait(continueOnCapturedContext: false);
						if (await IsCompleted(c, tx, p).ConfigureAwait(continueOnCapturedContext: false))
						{
							await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
							flag = true;
						}
						else
						{
							foreach (int item in p.Recipients.OrderBy((int x) => x))
							{
								bool flag2;
								await using (MySqlCommand read = new MySqlCommand("SELECT uuid FROM characters WHERE uuid=@u FOR UPDATE", c, tx))
								{
									read.Parameters.AddWithValue("@u", item);
									if (await read.ExecuteScalarAsync(ct).ConfigureAwait(continueOnCapturedContext: false) == null)
									{
										await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
										flag2 = false;
										goto IL_0792;
									}
								}
								continue;
								IL_0792:
								flag = flag2;
								goto end_IL_0394;
							}
							int[] slots;
							await using (MySqlCommand read = new MySqlCommand("SELECT character1,character2,character3 FROM accounts WHERE id=@a FOR UPDATE", c, tx))
							{
								read.Parameters.AddWithValue("@a", p.AccountId);
								await using MySqlDataReader rows = await read.ExecuteReaderAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
								if (!(await rows.ReadAsync(ct).ConfigureAwait(continueOnCapturedContext: false)))
								{
									throw new InvalidOperationException("Slot account missing");
								}
								slots = new int[3]
								{
									rows.GetInt32(0),
									rows.GetInt32(1),
									rows.GetInt32(2)
								};
							}
							if (await IsCompleted(c, tx, p).ConfigureAwait(continueOnCapturedContext: false))
							{
								await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
								flag = true;
							}
							else if (slots[p.Slot] != -2 || p.Recipients.Any((int x) => !slots.Contains(x)) || (p.ActorUuid == 0 && !(from x in slots.Where((int x) => x > 0).Distinct()
								orderby x
								select x).SequenceEqual(p.Recipients.OrderBy((int x) => x))))
							{
								await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
								flag = false;
							}
							else
							{
								EconomyOpRow op = (await EconomyOps.EnsureInTransaction(c, tx, p.Key, "donate", "slot", JsonConvert.SerializeObject(p), p.ActorUuid, 0, p.AccountId).ConfigureAwait(continueOnCapturedContext: false)) ?? throw new InvalidOperationException("Slot receipt conflict");
								if (!(await AccountCurrencyEngine.TryApplyInTxAsync(c, tx, p.Key + ":debit", "donate", "slot_debit", p.AccountId, AccountCurrency.RubleCoins, -p.Price).ConfigureAwait(continueOnCapturedContext: false)))
								{
									await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
									flag = false;
								}
								else
								{
									await using (MySqlCommand read = new MySqlCommand("UPDATE accounts SET character" + (p.Slot + 1) + "=-1 WHERE id=@a", c, tx))
									{
										read.Parameters.AddWithValue("@a", p.AccountId);
										await read.ExecuteNonQueryAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
									}
									foreach (int item2 in p.Recipients.OrderBy((int x) => x))
									{
										await using MySqlCommand read = new MySqlCommand("UPDATE characters SET premium_last_tc_hour=IF(premium_tier>=4 AND premium_until>@now,premium_last_tc_hour,NULL),premium_until=IF(premium_tier>=4 AND premium_until>@now,DATE_ADD(premium_until,INTERVAL 7 DAY),DATE_ADD(@now,INTERVAL 30 DAY)),premium_tier=4 WHERE uuid=@u", c, tx);
										read.Parameters.AddWithValue("@u", item2);
										read.Parameters.AddWithValue("@now", ServerTime.NowMsk);
										await read.ExecuteNonQueryAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
									}
									await EconomyEffects.EnqueueInTransaction(c, tx, op.Id, "donate_slot", p.ProjectionKey, JsonConvert.SerializeObject(p), p.Key).ConfigureAwait(continueOnCapturedContext: false);
									if (!(await EconomyOps.MarkStatusInTransaction(c, tx, op.Id, op.Status, "completed").ConfigureAwait(continueOnCapturedContext: false)))
									{
										throw new InvalidOperationException("Slot receipt completion failed");
									}
									await tx.CommitAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
									flag = true;
								}
							}
						}
						end_IL_0394:;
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
				result2 = flag;
			}
			return result2;
		}
	}
}
