using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Runtime.ExceptionServices;
using System.Threading;
using System.Threading.Tasks;
using MySqlConnector;
using NeptuneEvo.Chars;
using NeptuneEvo.Core;
using NeptuneEvo.Utils;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Businesses.GunShop;

public sealed class GunShopPurchaseStore
{
	private static readonly nLog Log = new nLog("GunShop.PurchaseStore");

	private readonly Func<string> connectionString;

	public GunShopPurchaseStore(Func<string> connectionString)
	{
		this.connectionString = connectionString;
	}

	public async Task<GunShopPurchaseResult> PurchaseAsync(GunShopPurchase purchase, CancellationToken ct, Action<string>? fault = null)
	{
		if (!Guid.TryParseExact(purchase.Id, "N", out var _) || purchase.Uuid <= 0 || purchase.BusinessId < 0 || purchase.CashBankId <= 0 || (purchase.Card && purchase.BankId <= 0) || purchase.Count <= 0 || purchase.Price <= 0 || purchase.Slots <= 0 || purchase.Slots > 10000 || purchase.Cost < 0 || purchase.Tax < 0 || string.IsNullOrEmpty(purchase.ProductName) || purchase.ProductName.Length > 50 || purchase.Lines.Count == 0 || purchase.Lines.Count > purchase.Slots || purchase.Lines.Any((InventoryDomainService.WarehouseGrantLine line) => line.Count <= 0 || (line.Data != null && line.Data.Length > 4096)))
		{
			throw new ArgumentException("Invalid gun shop purchase");
		}
		string payload = EconomyOps.NormalizePayloadJson(JsonConvert.SerializeObject(purchase));
		bool commitAttempted = false;
		GunShopPurchaseResult gunShopPurchaseResult3;
		GunShopPurchaseResult result3 = default;
		try
		{
			MySqlConnection connection = new MySqlConnection(connectionString());
			object obj = null;
			int num = 0;
			try
			{
				await connection.OpenAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
				await using (MySqlTransaction tx = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct).ConfigureAwait(continueOnCapturedContext: false))
				{
					using (SqlExecutionScope.Enter(ct))
					{
						try
						{
							await SqlTransactionTables.RequireInnoDbAsync(connection, tx, ct, "businesses", "businesshistory", "characters", "money", "items_data", "economy_ops", "economy_effects").ConfigureAwait(continueOnCapturedContext: false);
							List<Product> products;
							GunShopPurchaseResult gunShopPurchaseResult2;
							await using (MySqlCommand read = new MySqlCommand("SELECT type,cash_bank_id,products FROM businesses WHERE id=@id FOR UPDATE", connection, tx))
							{
								read.Parameters.AddWithValue("@id", purchase.BusinessId);
								GunShopPurchaseResult gunShopPurchaseResult;
								await using (MySqlDataReader reader = await read.ExecuteReaderAsync(ct).ConfigureAwait(continueOnCapturedContext: false))
								{
									if (!(await reader.ReadAsync(ct).ConfigureAwait(continueOnCapturedContext: false)) || reader.GetInt32(0) != 6 || reader.GetInt32(1) != purchase.CashBankId)
									{
										gunShopPurchaseResult = new GunShopPurchaseResult
										{
											Error = "business_changed"
										};
										goto IL_078f;
									}
									products = JsonConvert.DeserializeObject<List<Product>>(reader.GetString(2)) ?? throw new InvalidOperationException("Gun shop stock missing");
								}
								goto end_IL_053e;
								IL_078f:
								gunShopPurchaseResult2 = gunShopPurchaseResult;
								goto IL_0868;
								end_IL_053e:;
							}
							gunShopPurchaseResult2 = null;
							EconomyOpRow economyOpRow = await EconomyOps.ReadByKeyForUpdateAsync(connection, tx, purchase.Key).ConfigureAwait(continueOnCapturedContext: false);
							if (economyOpRow != null)
							{
								RequireReceipt(economyOpRow, purchase, payload);
								if (!EconomyOps.IsTerminalSuccess(economyOpRow.Status))
								{
									throw new InvalidOperationException("Incomplete gun shop purchase receipt");
								}
								gunShopPurchaseResult2 = ReadResult(economyOpRow);
								await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
								gunShopPurchaseResult3 = gunShopPurchaseResult2;
							}
							else
							{
								Product product = products.SingleOrDefault((Product product2) => product2.Name == purchase.ProductName);
								if (product == null || product.Lefts < purchase.Count)
								{
									gunShopPurchaseResult3 = new GunShopPurchaseResult
									{
										Error = "insufficient_stock"
									};
								}
								else
								{
									product.Lefts -= purchase.Count;
									if (purchase.Card)
									{
										await using MySqlCommand read = new MySqlCommand("SELECT bank FROM characters WHERE uuid=@uuid FOR UPDATE", connection, tx);
										read.Parameters.AddWithValue("@uuid", purchase.Uuid);
										object obj2 = await read.ExecuteScalarAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
										if (obj2 == null || obj2 == DBNull.Value || Convert.ToInt32(obj2) != purchase.BankId)
										{
											gunShopPurchaseResult2 = new GunShopPurchaseResult
											{
												Error = "bank_changed"
											};
											goto IL_0c2d;
										}
									}
									EconomyOpRow operation = (await EconomyOps.EnsureInTransaction(connection, tx, purchase.Key, "gun_shop", "purchase", payload, purchase.Uuid, 0, purchase.BusinessId).ConfigureAwait(continueOnCapturedContext: false)) ?? throw new InvalidOperationException("Gun shop receipt conflict");
									RequireReceipt(operation, purchase, payload);
									if (EconomyOps.IsTerminalSuccess(operation.Status))
									{
										gunShopPurchaseResult3 = ReadResult(operation);
									}
									else
									{
										if (operation.Status != "pending")
										{
											throw new InvalidOperationException("Gun shop receipt is incomplete");
										}
										fault?.Invoke("before_debit");
										EconomyMoneyDebitOutcome economyMoneyDebitOutcome = await EconomyMoneyDebit.TryDebitInTx(connection, tx, purchase.Card ? "bank" : "character", purchase.Card ? purchase.BankId : purchase.Uuid, purchase.Price).ConfigureAwait(continueOnCapturedContext: false);
										if (!economyMoneyDebitOutcome.Ok)
										{
											gunShopPurchaseResult3 = new GunShopPurchaseResult
											{
												Error = "insufficient_money"
											};
										}
										else
										{
											fault?.Invoke("after_debit");
											GunShopPurchaseResult result2 = new GunShopPurchaseResult
											{
												Ok = true,
												BuyerBalance = economyMoneyDebitOutcome.BalanceAfter
											};
											foreach (InventoryDomainService.WarehouseGrantLine line in purchase.Lines)
											{
												ItemLedger.CommitPlanResult commitPlanResult = await ItemLedger.TryCommitPlanAsync(connection, tx, $"char_{purchase.Uuid}", "inventory", line.ItemId, line.Count, line.Data, purchase.Slots, stack: true, 0, initializeFoodData: true).ConfigureAwait(continueOnCapturedContext: false);
												if (commitPlanResult.Ok)
												{
													result2.Snaps.AddRange(commitPlanResult.Snaps);
													fault?.Invoke("after_grant");
													continue;
												}
												gunShopPurchaseResult3 = new GunShopPurchaseResult
												{
													Error = commitPlanResult.Reason
												};
												goto end_IL_0448;
											}
											await using (MySqlCommand read = new MySqlCommand("UPDATE businesses SET products=@products WHERE id=@id", connection, tx))
											{
												read.Parameters.AddWithValue("@id", purchase.BusinessId);
												read.Parameters.AddWithValue("@products", JsonConvert.SerializeObject(products));
												await read.ExecuteNonQueryAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
											}
											fault?.Invoke("after_stock");
											EconomyMoneyDebitOutcome economyMoneyDebitOutcome2 = await EconomyMoneyDebit.TryCreditInTx(connection, tx, "bank", purchase.CashBankId, purchase.Price).ConfigureAwait(continueOnCapturedContext: false);
											if (!economyMoneyDebitOutcome2.Ok)
											{
												throw new InvalidOperationException("Gun shop profit account missing");
											}
											result2.BusinessBalance = economyMoneyDebitOutcome2.BalanceAfter;
											if (purchase.Card && purchase.BankId == purchase.CashBankId)
											{
												result2.BuyerBalance = economyMoneyDebitOutcome2.BalanceAfter;
											}
											await using (MySqlCommand read = new MySqlCommand("INSERT INTO businesshistory(bizid,date,uuid,item,price,count,cost,tax,profit) VALUES(@business,@date,@uuid,@item,@price,@count,@cost,@tax,@profit)", connection, tx))
											{
												read.Parameters.AddWithValue("@business", purchase.BusinessId);
												read.Parameters.AddWithValue("@date", ServerTime.NowMsk);
												read.Parameters.AddWithValue("@uuid", purchase.Uuid);
												read.Parameters.AddWithValue("@item", purchase.ProductName);
												read.Parameters.AddWithValue("@price", purchase.Price);
												read.Parameters.AddWithValue("@count", purchase.Count);
												read.Parameters.AddWithValue("@cost", purchase.Cost);
												read.Parameters.AddWithValue("@tax", purchase.Tax);
												read.Parameters.AddWithValue("@profit", Math.Max((long)purchase.Price - (long)purchase.Cost - purchase.Tax, 0L));
												await read.ExecuteNonQueryAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
											}
											await InventoryDomainService.EnqueueProjectionInTransactionAsync(connection, tx, purchase.Key, result2.Snaps, refreshFromSql: true).ConfigureAwait(continueOnCapturedContext: false);
											await EconomyOps.MarkCommittedInTx(connection, tx, operation.Id, JsonConvert.SerializeObject(result2)).ConfigureAwait(continueOnCapturedContext: false);
											fault?.Invoke("before_commit");
											ct.ThrowIfCancellationRequested();
											commitAttempted = true;
											await tx.CommitAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
											fault?.Invoke("after_commit");
											gunShopPurchaseResult3 = result2;
										}
									}
								}
							}
							goto end_IL_0448;
							IL_0868:
							gunShopPurchaseResult3 = gunShopPurchaseResult2;
							goto end_IL_0448;
							IL_0c2d:
							gunShopPurchaseResult3 = gunShopPurchaseResult2;
							end_IL_0448:;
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
				}
				result3 = gunShopPurchaseResult3;
				num = 1;
			}
			catch (Exception obj5)
			{
				obj = obj5;
			}
			if (connection != null)
			{
				await connection.DisposeAsync();
			}
			object obj6 = obj;
			if (obj6 != null)
			{
				ExceptionDispatchInfo.Capture((Exception)obj6).Throw();
			}
			if (num == 1)
			{
				return result3;
			}
			result3 = null;
		}
		catch (Exception ex)
		{
			if (!commitAttempted)
			{
				throw;
			}
			Log.Write("Gun shop commit confirmation receipt=" + purchase.Key + ": " + ex.GetType().Name);
		}
		while (true)
		{
			using CancellationTokenSource recovery = new CancellationTokenSource(5000);
			using (SqlExecutionScope.Enter(recovery.Token))
			{
				try
				{
					await using (MySqlConnection connection2 = new MySqlConnection(connectionString()))
					{
						await connection2.OpenAsync(recovery.Token).ConfigureAwait(continueOnCapturedContext: false);
						await using (MySqlTransaction tx = await connection2.BeginTransactionAsync(IsolationLevel.ReadCommitted, recovery.Token).ConfigureAwait(continueOnCapturedContext: false))
						{
							EconomyOpRow economyOpRow2 = await EconomyOps.ReadByKeyForUpdateAsync(connection2, tx, purchase.Key).ConfigureAwait(continueOnCapturedContext: false);
							if (economyOpRow2 == null)
							{
								gunShopPurchaseResult3 = new GunShopPurchaseResult
								{
									Error = "rolled_back"
								};
							}
							else
							{
								RequireReceipt(economyOpRow2, purchase, payload);
								if (!EconomyOps.IsTerminalSuccess(economyOpRow2.Status))
								{
									throw new InvalidOperationException("Gun shop receipt is incomplete");
								}
								gunShopPurchaseResult3 = ReadResult(economyOpRow2);
							}
						}
						result3 = gunShopPurchaseResult3;
					}
					return result3;
				}
				catch (Exception ex2)
				{
					Log.Write("Gun shop confirmation pending receipt=" + purchase.Key + ": " + ex2.GetType().Name);
					await Task.Delay(1000).ConfigureAwait(continueOnCapturedContext: false);
				}
			}
		}
	}

	private static void RequireReceipt(EconomyOpRow receipt, GunShopPurchase purchase, string? payload)
	{
		if (receipt.Domain != "gun_shop" || receipt.OpType != "purchase" || receipt.ActorUuid != purchase.Uuid || receipt.PayloadHash != EconomyOps.HashPayload(payload))
		{
			throw new InvalidOperationException("Gun shop receipt identity mismatch");
		}
	}

	private static GunShopPurchaseResult ReadResult(EconomyOpRow receipt)
	{
		return JsonConvert.DeserializeObject<GunShopPurchaseResult>(receipt.ResultJson ?? "") ?? throw new InvalidOperationException("Gun shop receipt result missing");
	}
}
