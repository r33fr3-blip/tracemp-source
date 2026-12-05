using System;
using System.Data;
using System.Runtime.ExceptionServices;
using System.Threading;
using System.Threading.Tasks;
using Database;
using MySqlConnector;
using NeptuneEvo.Businesses.MarketPlace.Classes;
using NeptuneEvo.Core;
using NeptuneEvo.Inventory;
using NeptuneEvo.MoneySystem;
using NeptuneEvo.Utils;
using Newtonsoft.Json.Linq;
using Redage.SDK;
using Redage.SDK.Models;

namespace NeptuneEvo.Businesses.MarketPlace.Methods;

public static class Settlement
{
	public sealed class FinalizeResult
	{
		public bool Applied;

		public bool NewlyCompleted;

		public bool Deleted;

		public string? RemainingData;
	}

	private enum PreLedgerClose
	{
		None,
		Done,
		Failed
	}

	private static readonly nLog Log = new nLog("MarketPlace.Settlement");

	private static string SellerCreditKey(ulong purchaseId)
	{
		return $"marketplace:seller-credit:{purchaseId}";
	}

	public static async Task<(bool Ok, string? Error)> DebitBuyerAsync(MarketplacePurchaseStore.PurchaseRow purchase)
	{
		if (purchase.Amount < 0 || purchase.BuyerBankId <= 0)
		{
			return (Ok: false, Error: "invalid");
		}
		return await EconomyWriteCoordinator.RunAsync(new string[2]
		{
			MarketplacePurchaseStore.LotKey(purchase.LotId),
			EconomyWriteCoordinator.Bank(purchase.BuyerBankId)
		}, async () =>
		{
			MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
			(bool, string) result;
			await using (MySqlConnection connection = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase)))
			{
				await connection.OpenAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
				(bool, string) tuple;
				await using (MySqlTransaction tx = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
				{
					try
					{
						MarketplacePurchaseStore.PurchaseRow locked = await MarketplacePurchaseStore.LockByIdForUpdateAsync(connection, tx, purchase.Id).ConfigureAwait(continueOnCapturedContext: false);
						if (locked == null)
						{
							await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
							tuple = (false, "purchase");
						}
						else
						{
							string effectKey = $"marketplace:debit:{purchase.Id}";
							if (MarketplacePurchaseStore.HasDebitAck(locked))
							{
								await MarketplacePurchaseStore.MarkAcksInTxAsync(connection, tx, purchase.Id, true).ConfigureAwait(continueOnCapturedContext: false);
								if (locked.Status == "reserved" && !(await MarketplacePurchaseStore.TransitionOwnedInTxAsync(connection, tx, purchase.Id, "reserved", "money_settled").ConfigureAwait(continueOnCapturedContext: false)))
								{
									await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
									tuple = (false, "purchase");
								}
								else
								{
									await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
									await SyncBankAsync(purchase.BuyerBankId).ConfigureAwait(continueOnCapturedContext: false);
									tuple = (true, null);
								}
							}
							else if (Admin.IsServerStoping)
							{
								await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
								tuple = (false, "stopping");
							}
							else if (await ReadEffectAsync(connection, tx, purchase.Id, "debit").ConfigureAwait(continueOnCapturedContext: false) == "applied")
							{
								await MarketplacePurchaseStore.MarkAcksInTxAsync(connection, tx, purchase.Id, true).ConfigureAwait(continueOnCapturedContext: false);
								if (!(await MarketplacePurchaseStore.TransitionOwnedInTxAsync(connection, tx, purchase.Id, "reserved", "money_settled").ConfigureAwait(continueOnCapturedContext: false)))
								{
									await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
									tuple = (false, "purchase");
								}
								else
								{
									await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
									await SyncBankAsync(purchase.BuyerBankId).ConfigureAwait(continueOnCapturedContext: false);
									tuple = (true, null);
								}
							}
							else
							{
								await using (ServerBD db = ServerDb.OpenMain())
								{
									await Bank.SaveHeldAsync(db, purchase.BuyerBankId).ConfigureAwait(continueOnCapturedContext: false);
								}
								long generation = Bank.CaptureGenerationHeld(purchase.BuyerBankId);
								if (!(await EconomyMoneyDebit.TryDebitInTx(connection, tx, "bank", purchase.BuyerBankId, 0L, requireFunds: false).ConfigureAwait(continueOnCapturedContext: false)).Ok)
								{
									await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
									tuple = (false, "funds");
								}
								else
								{
									await UpsertEffectAsync(connection, tx, purchase, "debit", effectKey).ConfigureAwait(continueOnCapturedContext: false);
									if (!(await EconomyMoneyDebit.TryDebitInTx(connection, tx, "bank", purchase.BuyerBankId, purchase.Amount).ConfigureAwait(continueOnCapturedContext: false)).Ok)
									{
										await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
										tuple = (false, "funds");
									}
									else
									{
										await ApplyEffectAsync(connection, tx, purchase.Id, "debit").ConfigureAwait(continueOnCapturedContext: false);
										await MarketplacePurchaseStore.MarkAcksInTxAsync(connection, tx, purchase.Id, true).ConfigureAwait(continueOnCapturedContext: false);
										if (!(await MarketplacePurchaseStore.TransitionOwnedInTxAsync(connection, tx, purchase.Id, "reserved", "money_settled").ConfigureAwait(continueOnCapturedContext: false)))
										{
											await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
											tuple = (false, "purchase");
										}
										else
										{
											await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
											Bank.BankApplyCommittedOutcome bankApplyCommittedOutcome = Bank.ApplyCommittedBalanceDeltaHeld(purchase.BuyerBankId, generation, -purchase.Amount, out var actualGeneration);
											string code;
											switch (bankApplyCommittedOutcome)
											{
											case Bank.BankApplyCommittedOutcome.GenerationMismatch:
												code = "marketplace_bank_generation_mismatch";
												goto IL_118a;
											case Bank.BankApplyCommittedOutcome.MissingAccount:
												code = "marketplace_bank_missing_account";
												goto IL_118a;
											case Bank.BankApplyCommittedOutcome.Overdraft:
												code = "marketplace_bank_apply_overdraft";
												goto IL_118a;
											default:
												code = "marketplace_bank_apply_bad_args";
												goto IL_118a;
											case Bank.BankApplyCommittedOutcome.Applied:
												break;
												IL_118a:
												EconomyIntegrityDiagnostics.AlertImpossible(code, $"purchase={purchase.Id} bankId={purchase.BuyerBankId} expectedGen={generation} actualGen={actualGeneration} outcome={bankApplyCommittedOutcome}");
												await SyncBankAsync(purchase.BuyerBankId).ConfigureAwait(continueOnCapturedContext: false);
												break;
											}
											GameLog.Money($"bank({purchase.BuyerBankId})", "marketplace(escrow)", purchase.Amount, $"marketBuy({purchase.LotId})");
											tuple = (true, null);
										}
									}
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
				result = tuple;
			}
			return result;
		}).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static async Task<bool> PaySellerAsync(MarketplacePurchaseStore.PurchaseRow purchase)
	{
		string text = ((purchase.SellerTargetType == "bank") ? EconomyWriteCoordinator.Bank(purchase.SellerTargetId) : EconomyWriteCoordinator.Character(purchase.SellerTargetId));
		return await EconomyWriteCoordinator.RunAsync(new string[2]
		{
			MarketplacePurchaseStore.LotKey(purchase.LotId),
			text
		}, async () =>
		{
			MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
			bool result;
			await using (MySqlConnection connection = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase)))
			{
				await connection.OpenAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
				string effectKey = SellerCreditKey(purchase.Id);
				bool flag;
				await using (MySqlTransaction tx = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
				{
					try
					{
						string purchaseStatus;
						await using (MySqlCommand lockPurchase = new MySqlCommand("SELECT `status` FROM `economy_ops` WHERE `id`=@id LIMIT 1 FOR UPDATE", connection, tx))
						{
							lockPurchase.Parameters.AddWithValue("@id", purchase.Id);
							purchaseStatus = Convert.ToString(await lockPurchase.ExecuteScalarAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false)) ?? "";
						}
						switch (purchaseStatus)
						{
						case "seller_paid":
						case "completed":
						{
							bool flag2 = purchase.Amount <= 0;
							if (!flag2)
							{
								flag2 = await EconomyLedger.ReadStatusForUpdateInTx(connection, tx, effectKey).ConfigureAwait(continueOnCapturedContext: false) == "applied";
							}
							bool paid = flag2;
							await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
							flag = paid;
							break;
						}
						case "delivered":
							if (!(await HasDeliveryAckInTxAsync(connection, tx, purchase.Id).ConfigureAwait(continueOnCapturedContext: false)))
							{
								await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
								EconomyIntegrityDiagnostics.AlertImpossible("marketplace_seller_without_delivery", $"purchase={purchase.Id}");
								flag = false;
							}
							else
							{
								string creditStatus = await EconomyLedger.ReadStatusForUpdateInTx(connection, tx, effectKey).ConfigureAwait(continueOnCapturedContext: false);
								if (creditStatus == "applied")
								{
									await UpsertEffectAsync(connection, tx, purchase, "seller_credit", effectKey).ConfigureAwait(continueOnCapturedContext: false);
									await ApplyEffectAsync(connection, tx, purchase.Id, "seller_credit").ConfigureAwait(continueOnCapturedContext: false);
									ulong id2 = purchase.Id;
									bool? sellerCredit = true;
									await MarketplacePurchaseStore.MarkAcksInTxAsync(connection, tx, id2, null, null, null, sellerCredit).ConfigureAwait(continueOnCapturedContext: false);
									if (!(await MarketplacePurchaseStore.TransitionOwnedInTxAsync(connection, tx, purchase.Id, "delivered", "seller_paid").ConfigureAwait(continueOnCapturedContext: false)))
									{
										await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
										flag = false;
									}
									else
									{
										await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
										flag = true;
									}
								}
								else
								{
									switch (await TryClosePreLedgerSellerCreditInTxAsync(connection, tx, purchase, effectKey, "delivered").ConfigureAwait(continueOnCapturedContext: false))
									{
									case PreLedgerClose.Done:
										await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
										flag = true;
										break;
									case PreLedgerClose.Failed:
										await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
										flag = false;
										break;
									default:
										if (!(await RefreshSellerIdentityInTxAsync(connection, tx, purchase).ConfigureAwait(continueOnCapturedContext: false)) && !KeepStoredSellerTarget(purchase))
										{
											await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
											Log.Write($"seller identity retry purchase={purchase.Id} seller={purchase.SellerUuid}", nLog.Type.Warn);
											flag = false;
											break;
										}
										await UpsertEffectAsync(connection, tx, purchase, "seller_credit", effectKey).ConfigureAwait(continueOnCapturedContext: false);
										if (!(await EnsureSellerCreditPendingInTxAsync(connection, tx, purchase, effectKey, creditStatus).ConfigureAwait(continueOnCapturedContext: false)))
										{
											await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
											flag = false;
											break;
										}
										if (!(await MarketplacePurchaseStore.TransitionOwnedInTxAsync(connection, tx, purchase.Id, "delivered", "seller_credit_pending").ConfigureAwait(continueOnCapturedContext: false)))
										{
											await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
											flag = false;
											break;
										}
										await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
										goto end_IL_026e;
									}
								}
							}
							break;
						case "seller_credit_pending":
						{
							string creditStatus = await EconomyLedger.ReadStatusForUpdateInTx(connection, tx, effectKey).ConfigureAwait(continueOnCapturedContext: false);
							if (creditStatus == "applied")
							{
								await UpsertEffectAsync(connection, tx, purchase, "seller_credit", effectKey).ConfigureAwait(continueOnCapturedContext: false);
								await ApplyEffectAsync(connection, tx, purchase.Id, "seller_credit").ConfigureAwait(continueOnCapturedContext: false);
								ulong id = purchase.Id;
								bool? sellerCredit = true;
								await MarketplacePurchaseStore.MarkAcksInTxAsync(connection, tx, id, null, null, null, sellerCredit).ConfigureAwait(continueOnCapturedContext: false);
								if (!(await MarketplacePurchaseStore.TransitionOwnedInTxAsync(connection, tx, purchase.Id, "seller_credit_pending", "seller_paid").ConfigureAwait(continueOnCapturedContext: false)))
								{
									await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
									flag = false;
								}
								else
								{
									await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
									flag = true;
								}
							}
							else
							{
								switch (await TryClosePreLedgerSellerCreditInTxAsync(connection, tx, purchase, effectKey, "seller_credit_pending").ConfigureAwait(continueOnCapturedContext: false))
								{
								case PreLedgerClose.Done:
									await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
									flag = true;
									break;
								case PreLedgerClose.Failed:
									await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
									flag = false;
									break;
								default:
									if (!(await RefreshSellerIdentityInTxAsync(connection, tx, purchase).ConfigureAwait(continueOnCapturedContext: false)) && !KeepStoredSellerTarget(purchase))
									{
										await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
										Log.Write($"seller identity retry purchase={purchase.Id} seller={purchase.SellerUuid}", nLog.Type.Warn);
										flag = false;
										break;
									}
									await UpsertEffectAsync(connection, tx, purchase, "seller_credit", effectKey).ConfigureAwait(continueOnCapturedContext: false);
									if (!(await EnsureSellerCreditPendingInTxAsync(connection, tx, purchase, effectKey, creditStatus).ConfigureAwait(continueOnCapturedContext: false)))
									{
										await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
										flag = false;
										break;
									}
									await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
									goto end_IL_026e;
								}
							}
							break;
						}
						default:
							await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
							flag = false;
							break;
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
					goto IL_1bba;
					end_IL_026e:;
				}
				if (!((!(purchase.SellerTargetType == "bank")) ? (await EconomyLedger.DrainCharacterAsync(purchase.SellerTargetId).ConfigureAwait(continueOnCapturedContext: false)) : (await EconomyLedger.DrainBankAsync(purchase.SellerTargetId).ConfigureAwait(continueOnCapturedContext: false))))
				{
					result = false;
				}
				else
				{
					await using (MySqlTransaction finishTx = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted).ConfigureAwait(continueOnCapturedContext: false))
					{
						try
						{
							if (await MarketplacePurchaseStore.LockByIdForUpdateAsync(connection, finishTx, purchase.Id).ConfigureAwait(continueOnCapturedContext: false) == null)
							{
								await finishTx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
								flag = false;
							}
							else if (await EconomyLedger.ReadStatusForUpdateInTx(connection, finishTx, effectKey).ConfigureAwait(continueOnCapturedContext: false) != "applied")
							{
								await finishTx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
								flag = false;
							}
							else
							{
								await ApplyEffectAsync(connection, finishTx, purchase.Id, "seller_credit").ConfigureAwait(continueOnCapturedContext: false);
								ulong id3 = purchase.Id;
								bool? sellerCredit = true;
								await MarketplacePurchaseStore.MarkAcksInTxAsync(connection, finishTx, id3, null, null, null, sellerCredit).ConfigureAwait(continueOnCapturedContext: false);
								if (!(await MarketplacePurchaseStore.TransitionOwnedInTxAsync(connection, finishTx, purchase.Id, "seller_credit_pending", "seller_paid").ConfigureAwait(continueOnCapturedContext: false)))
								{
									await finishTx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
									flag = false;
								}
								else
								{
									await finishTx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
									flag = true;
								}
							}
						}
						catch
						{
							try
							{
								await finishTx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
							}
							catch
							{
							}
							throw;
						}
					}
					result = flag;
				}
				goto end_IL_0143;
				IL_1bba:
				result = flag;
				end_IL_0143:;
			}
			return result;
		}).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static async Task<bool> CompleteDeliveryAsync(MarketplacePurchaseStore.PurchaseRow purchase)
	{
		MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
		bool result;
		await using (MySqlConnection connection = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase)))
		{
			await connection.OpenAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			bool flag;
			await using (MySqlTransaction tx = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
			{
				try
				{
					if (await MarketplacePurchaseStore.LockByIdForUpdateAsync(connection, tx, purchase.Id).ConfigureAwait(continueOnCapturedContext: false) == null)
					{
						await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
						flag = false;
					}
					else
					{
						await UpsertEffectAsync(connection, tx, purchase, "delivery", $"marketplace:delivery:{purchase.Id}").ConfigureAwait(continueOnCapturedContext: false);
						await ApplyEffectAsync(connection, tx, purchase.Id, "delivery").ConfigureAwait(continueOnCapturedContext: false);
						ulong id = purchase.Id;
						bool? delivery = true;
						bool? profilePersist = true;
						await MarketplacePurchaseStore.MarkAcksInTxAsync(connection, tx, id, null, delivery, null, null, profilePersist).ConfigureAwait(continueOnCapturedContext: false);
						bool moved = await MarketplacePurchaseStore.TransitionOwnedInTxAsync(connection, tx, purchase.Id, "delivery_pending", "delivered").ConfigureAwait(continueOnCapturedContext: false);
						await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
						flag = moved;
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

	public static async Task<FinalizeResult> FinalizeLotAsync(MarketplacePurchaseStore.PurchaseRow purchase)
	{
		return await EconomyWriteCoordinator.RunAsync(new string[1] { MarketplacePurchaseStore.LotKey(purchase.LotId) }, async () =>
		{
			FinalizeResult result = new FinalizeResult();
			MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
			FinalizeResult result3;
			await using (MySqlConnection connection = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase)))
			{
				await connection.OpenAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
				FinalizeResult finalizeResult;
				await using (MySqlTransaction tx = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
				{
					try
					{
						MarketplacePurchaseStore.PurchaseRow live = await MarketplacePurchaseStore.LockByIdForUpdateAsync(connection, tx, purchase.Id).ConfigureAwait(continueOnCapturedContext: false);
						if (live == null)
						{
							await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
							finalizeResult = result;
						}
						else
						{
							string text = ((live.Amount > 0) ? (await EconomyLedger.ReadStatusForUpdateInTx(connection, tx, SellerCreditKey(purchase.Id)).ConfigureAwait(continueOnCapturedContext: false)) : "applied");
							string text2 = text;
							bool sellerAck = text2 == "applied";
							if (live.Status == "completed")
							{
								await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
								result.Applied = true;
								finalizeResult = result;
							}
							else
							{
								string data = null;
								await using (MySqlCommand select = new MySqlCommand("SELECT `data` FROM `e-dev_marketplace-items` WHERE `id`=@id AND `active_purchase_id`=@pid FOR UPDATE", connection, tx))
								{
									select.Parameters.AddWithValue("@id", purchase.LotId);
									select.Parameters.AddWithValue("@pid", purchase.Id);
									object obj = await select.ExecuteScalarAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
									if (obj != null && obj != DBNull.Value)
									{
										data = Convert.ToString(obj);
									}
								}
								if (!sellerAck)
								{
									sellerAck = await ReadEffectAsync(connection, tx, purchase.Id, "seller_credit").ConfigureAwait(continueOnCapturedContext: false) == "applied";
								}
								if (!sellerAck)
								{
									await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
									finalizeResult = result;
								}
								else
								{
									await UpsertEffectAsync(connection, tx, purchase, "lot_finalize", $"marketplace:lot-finalize:{purchase.Id}").ConfigureAwait(continueOnCapturedContext: false);
									if ((purchase.LotType == 4 || purchase.LotType == 6) && !InventoryItemRetirement.IsRemovedLotData(purchase.LotType, data))
									{
										string[] array = data?.Split("@@") ?? Array.Empty<string>();
										if (array.Length >= 3 && int.TryParse(array[1], out var result2) && result2 > purchase.Count)
										{
											array[1] = (result2 - purchase.Count).ToString();
											result.RemainingData = string.Join("@@", array);
											await using MySqlCommand select = new MySqlCommand("UPDATE `e-dev_marketplace-items` SET `data`=@data,`active_purchase_id`=NULL,`row_version`=`row_version`+1 WHERE `id`=@id AND `active_purchase_id`=@pid", connection, tx);
											select.Parameters.AddWithValue("@data", result.RemainingData);
											select.Parameters.AddWithValue("@id", purchase.LotId);
											select.Parameters.AddWithValue("@pid", purchase.Id);
											FinalizeResult finalizeResult2 = result;
											finalizeResult2.Applied = await select.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false) == 1;
										}
									}
									if (!result.Applied)
									{
										await using MySqlCommand select = new MySqlCommand("DELETE FROM `e-dev_marketplace-items` WHERE `id`=@id AND `active_purchase_id`=@pid", connection, tx);
										select.Parameters.AddWithValue("@id", purchase.LotId);
										select.Parameters.AddWithValue("@pid", purchase.Id);
										FinalizeResult finalizeResult2 = result;
										finalizeResult2.Applied = await select.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false) == 1;
										result.Deleted = result.Applied;
									}
									bool flag = live.Status == "completed";
									if (!flag)
									{
										flag = await ReadEffectAsync(connection, tx, purchase.Id, "lot_finalize").ConfigureAwait(continueOnCapturedContext: false) == "applied";
									}
									bool flag2 = flag;
									if (!result.Applied && !flag2)
									{
										await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
										finalizeResult = result;
									}
									else
									{
										await ApplyEffectAsync(connection, tx, purchase.Id, "lot_finalize").ConfigureAwait(continueOnCapturedContext: false);
										if (!(await MarketplacePurchaseStore.TransitionOwnedInTxAsync(connection, tx, purchase.Id, "seller_paid", "completed").ConfigureAwait(continueOnCapturedContext: false)))
										{
											await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
											result.Applied = false;
											finalizeResult = result;
										}
										else
										{
											await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
											result.Applied = true;
											result.NewlyCompleted = true;
											finalizeResult = result;
										}
									}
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
				result3 = finalizeResult;
			}
			return result3;
		}).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static async Task<bool> RefundAsync(MarketplacePurchaseStore.PurchaseRow purchase, string reason)
	{
		return await EconomyWriteCoordinator.RunAsync(new string[2]
		{
			MarketplacePurchaseStore.LotKey(purchase.LotId),
			EconomyWriteCoordinator.Bank(purchase.BuyerBankId)
		}, async () =>
		{
			MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
			bool result;
			await using (MySqlConnection connection = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase)))
			{
				await connection.OpenAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
				bool flag;
				await using (MySqlTransaction tx = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
				{
					try
					{
						if (await HasDeliveryAckInTxAsync(connection, tx, purchase.Id).ConfigureAwait(continueOnCapturedContext: false))
						{
							await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
							EconomyIntegrityDiagnostics.AlertImpossible("marketplace_refund_after_delivery", $"purchase={purchase.Id}");
							flag = false;
						}
						else if (!(await EconomyMoneyDebit.TryDebitInTx(connection, tx, "bank", purchase.BuyerBankId, 0L, requireFunds: false).ConfigureAwait(continueOnCapturedContext: false)).Ok)
						{
							await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
							flag = false;
						}
						else
						{
							string effectKey = $"marketplace:refund:{purchase.Id}";
							await UpsertEffectAsync(connection, tx, purchase, "refund", effectKey).ConfigureAwait(continueOnCapturedContext: false);
							if (!(await EconomyLedger.EnqueueInTransaction(connection, tx, effectKey, "bank", purchase.BuyerBankId, purchase.Amount, "marketplace_refund").ConfigureAwait(continueOnCapturedContext: false)))
							{
								await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
								flag = false;
							}
							else
							{
								await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
								if (!(await EconomyLedger.DrainBankAsync(purchase.BuyerBankId).ConfigureAwait(continueOnCapturedContext: false)))
								{
									flag = false;
								}
								else
								{
									bool flag2;
									await using (MySqlTransaction finishTx = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted).ConfigureAwait(continueOnCapturedContext: false))
									{
										string resolvedReason;
										bool quarantine;
										try
										{
											MarketplacePurchaseStore.PurchaseRow purchaseRow = await MarketplacePurchaseStore.LockByIdForUpdateAsync(connection, finishTx, purchase.Id).ConfigureAwait(continueOnCapturedContext: false);
											bool flag3;
											if (purchaseRow == null)
											{
												await finishTx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
												flag2 = false;
											}
											else
											{
												resolvedReason = FirstNonEmpty(purchaseRow.TerminalReason, purchaseRow.LastError, reason);
												quarantine = MarketplaceAtomicDelivery.ShouldQuarantineLot(resolvedReason);
												if (!(await EconomyMoneyDebit.TryDebitInTx(connection, finishTx, "bank", purchase.BuyerBankId, 0L, requireFunds: false).ConfigureAwait(continueOnCapturedContext: false)).Ok)
												{
													await finishTx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
													flag2 = false;
												}
												else
												{
													if (quarantine)
													{
														await using MySqlCommand lot = new MySqlCommand("DELETE FROM `e-dev_marketplace-items` WHERE `id`=@id AND `active_purchase_id`=@pid", connection, finishTx);
														lot.Parameters.AddWithValue("@id", purchase.LotId);
														lot.Parameters.AddWithValue("@pid", purchase.Id);
														if (await lot.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false) != 1)
														{
															await finishTx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
															flag3 = false;
															goto IL_0d4a;
														}
													}
													else
													{
														await using MySqlCommand lot = new MySqlCommand("UPDATE `e-dev_marketplace-items` SET `active_purchase_id`=NULL,`row_version`=`row_version`+1 WHERE `id`=@id AND `active_purchase_id`=@pid", connection, finishTx);
														lot.Parameters.AddWithValue("@id", purchase.LotId);
														lot.Parameters.AddWithValue("@pid", purchase.Id);
														if (await lot.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false) != 1)
														{
															await finishTx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
															flag3 = false;
															goto IL_0f9e;
														}
													}
													await using (MySqlCommand lot = new MySqlCommand("SELECT `status` FROM `economy_ledger` WHERE `entry_key`=@key LIMIT 1 FOR UPDATE", connection, finishTx))
													{
														lot.Parameters.AddWithValue("@key", effectKey);
														if (Convert.ToString(await lot.ExecuteScalarAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false)) != "applied")
														{
															await finishTx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
															flag3 = false;
															goto IL_11c8;
														}
													}
													await ApplyEffectAsync(connection, finishTx, purchase.Id, "refund").ConfigureAwait(continueOnCapturedContext: false);
													if (await MarketplacePurchaseStore.TransitionOwnedInTxAsync(connection, finishTx, purchase.Id, "refund_pending", "refunded", resolvedReason).ConfigureAwait(continueOnCapturedContext: false))
													{
														await finishTx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
														goto IL_14b0;
													}
													await finishTx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
													flag2 = false;
												}
											}
											goto end_IL_08bf;
											IL_0f9e:
											flag2 = flag3;
											goto end_IL_08bf;
											IL_0d4a:
											flag2 = flag3;
											goto end_IL_08bf;
											IL_11c8:
											flag2 = flag3;
											end_IL_08bf:;
										}
										catch
										{
											try
											{
												await finishTx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
											}
											catch
											{
											}
											throw;
										}
										goto end_IL_086a;
										IL_14b0:
										if (!quarantine)
										{
											await ReleaseRamReservationAsync(purchase).ConfigureAwait(continueOnCapturedContext: false);
										}
										else
										{
											await QuarantineRamLotAsync(purchase).ConfigureAwait(continueOnCapturedContext: false);
										}
										EconomyIntegrityDiagnostics.AlertOperational("marketplace_purchase_refunded", $"purchase={purchase.Id} lot={purchase.LotId} reason={resolvedReason}");
										flag2 = true;
										end_IL_086a:;
									}
									flag = flag2;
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
		}).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static async Task CancelReservationAsync(MarketplacePurchaseStore.PurchaseRow purchase, string reason)
	{
		await EconomyWriteCoordinator.RunAsync(new string[1] { MarketplacePurchaseStore.LotKey(purchase.LotId) }, async () =>
		{
			MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
			await using MySqlConnection connection = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase));
			await connection.OpenAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			await using MySqlTransaction tx = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			try
			{
				if (await MarketplacePurchaseStore.LockByIdForUpdateAsync(connection, tx, purchase.Id).ConfigureAwait(continueOnCapturedContext: false) == null)
				{
					await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
				}
				else
				{
					await using (MySqlCommand lot = new MySqlCommand("UPDATE `e-dev_marketplace-items` SET `active_purchase_id`=NULL,`row_version`=`row_version`+1 WHERE `id`=@id AND `active_purchase_id`=@pid", connection, tx))
					{
						lot.Parameters.AddWithValue("@id", purchase.LotId);
						lot.Parameters.AddWithValue("@pid", purchase.Id);
						if (await lot.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false) == 1)
						{
							goto end_IL_02fd;
						}
						await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
						goto end_IL_01d0;
						end_IL_02fd:;
					}
					if (await MarketplacePurchaseStore.TransitionOwnedInTxAsync(connection, tx, purchase.Id, "reserved", "cancelled", reason).ConfigureAwait(continueOnCapturedContext: false))
					{
						await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
						await ReleaseRamReservationAsync(purchase).ConfigureAwait(continueOnCapturedContext: false);
					}
					else
					{
						await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
					}
				}
				end_IL_01d0:;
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
		}).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static bool KeepStoredSellerTarget(MarketplacePurchaseStore.PurchaseRow purchase)
	{
		if (purchase.SellerTargetId > 0 && (purchase.SellerTargetType == "bank" || purchase.SellerTargetType == "character"))
		{
			return true;
		}
		if (purchase.SellerUuid <= 0)
		{
			return false;
		}
		purchase.SellerBankId = null;
		purchase.SellerIsCash = true;
		purchase.SellerTargetType = "character";
		purchase.SellerTargetId = purchase.SellerUuid;
		return true;
	}

	private static async Task<bool> RefreshSellerIdentityInTxAsync(MySqlConnection connection, MySqlTransaction tx, MarketplacePurchaseStore.PurchaseRow purchase)
	{
		if (purchase.SellerUuid <= 0)
		{
			return false;
		}
		int? sellerBankId;
		await using (MySqlCommand cmd = new MySqlCommand("SELECT `uuid`,`bank` FROM `characters` WHERE `uuid`=@uuid LIMIT 1", connection, tx))
		{
			cmd.Parameters.AddWithValue("@uuid", purchase.SellerUuid);
			bool result;
			await using (MySqlDataReader reader = await cmd.ExecuteReaderAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
			{
				if (!(await reader.ReadAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false)))
				{
					result = false;
					goto IL_02a3;
				}
				if (reader.IsDBNull(1))
				{
					sellerBankId = null;
				}
				else
				{
					int num = Convert.ToInt32(reader.GetValue(1));
					sellerBankId = ((num > 0) ? new int?(num) : ((int?)null));
				}
			}
			goto end_IL_0073;
			IL_02a3:
			return result;
			end_IL_0073:;
		}
		string targetType = (sellerBankId.HasValue ? "bank" : "character");
		int targetId = sellerBankId ?? purchase.SellerUuid;
		if (!(await MarketplacePurchaseStore.UpdateSellerTargetInTxAsync(connection, tx, purchase, sellerBankId, targetType, targetId).ConfigureAwait(continueOnCapturedContext: false)))
		{
			return false;
		}
		purchase.SellerBankId = sellerBankId;
		purchase.SellerIsCash = !sellerBankId.HasValue;
		purchase.SellerTargetType = targetType;
		purchase.SellerTargetId = targetId;
		return true;
	}

	private static async Task<bool> EnsureSellerCreditPendingInTxAsync(MySqlConnection connection, MySqlTransaction tx, MarketplacePurchaseStore.PurchaseRow purchase, string effectKey, string? creditStatus)
	{
		if (creditStatus == "applied")
		{
			return true;
		}
		if (!string.IsNullOrEmpty(creditStatus))
		{
			switch (creditStatus)
			{
			case "missing":
				break;
			case "pending":
				return true;
			case "rejected":
			case "orphaned":
			case "cancelled_by_wipe":
				if (!(await EconomyLedger.ReopenFailedAsPendingInTxAsync(connection, tx, effectKey, purchase.SellerTargetType, purchase.SellerTargetId, purchase.Amount, "marketplace_sale").ConfigureAwait(continueOnCapturedContext: false)))
				{
					Log.Write($"EnsureSellerCreditPending reopen failed purchase={purchase.Id} ledger={creditStatus}", nLog.Type.Warn);
					return false;
				}
				EconomyIntegrityDiagnostics.AlertOperational("marketplace_seller_credit_reopened", $"purchase={purchase.Id} seller={purchase.SellerUuid} was={creditStatus} amount={purchase.Amount}");
				return true;
			default:
				return false;
			}
		}
		return await EconomyLedger.EnqueueInTransaction(connection, tx, effectKey, purchase.SellerTargetType, purchase.SellerTargetId, purchase.Amount, "marketplace_sale", requireFunds: false, null, null, (purchase.SellerTargetType == "bank") ? "bank" : "cash").ConfigureAwait(continueOnCapturedContext: false);
	}

	public static async Task<bool> TryReopenUnpaidSellerCreditAsync(MarketplacePurchaseStore.PurchaseRow purchase)
	{
		if (purchase.Status != "seller_paid" && purchase.Status != "completed")
		{
			return false;
		}
		MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
		await using (MySqlConnection connection = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase)))
		{
			await connection.OpenAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			bool result;
			await using (MySqlTransaction tx = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
			{
				try
				{
					string status = "";
					bool locked = false;
					await using (MySqlCommand lockPurchase = new MySqlCommand("SELECT `status` FROM `economy_ops` WHERE `id`=@id LIMIT 1 FOR UPDATE", connection, tx))
					{
						lockPurchase.Parameters.AddWithValue("@id", purchase.Id);
						await using MySqlDataReader reader = await lockPurchase.ExecuteReaderAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
						if (await reader.ReadAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
						{
							locked = true;
							status = (reader.IsDBNull(0) ? "" : reader.GetString(0));
						}
					}
					MarketplacePurchaseStore.PurchaseRow live;
					if (!locked || (status != "seller_paid" && status != "completed"))
					{
						await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
						result = false;
					}
					else
					{
						live = await MarketplacePurchaseStore.FindByIdInTxAsync(connection, tx, purchase.Id).ConfigureAwait(continueOnCapturedContext: false);
						if (live == null)
						{
							await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
							result = false;
						}
						else if (await SellerCreditAlreadySettledInTxAsync(connection, tx, purchase.Id).ConfigureAwait(continueOnCapturedContext: false))
						{
							await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
							result = false;
						}
						else if (live.Amount <= 0 || live.SellerUuid <= 0)
						{
							await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
							EconomyIntegrityDiagnostics.AlertImpossible("marketplace_seller_burn_unrecoverable", $"purchase={purchase.Id} amount={live.Amount} seller={live.SellerUuid}");
							result = false;
						}
						else
						{
							live.SellerCreditApplied = false;
							if (await RefreshSellerIdentityInTxAsync(connection, tx, live).ConfigureAwait(continueOnCapturedContext: false))
							{
								goto IL_0a93;
							}
							bool flag = !KeepStoredSellerTarget(live);
							if (!flag)
							{
								flag = !(await MarketplacePurchaseStore.UpdateSellerTargetInTxAsync(connection, tx, live, live.SellerBankId, live.SellerTargetType, live.SellerTargetId).ConfigureAwait(continueOnCapturedContext: false));
							}
							if (!flag)
							{
								goto IL_0a93;
							}
							await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
							result = false;
						}
					}
					goto end_IL_023b;
					IL_0a93:
					bool flag2;
					await using (MySqlCommand lockPurchase = new MySqlCommand("UPDATE `economy_ops` SET `status`=@to,`last_error`=NULL,`terminal_reason`=NULL,`active_key`=@ak,`completed_at`=NULL,`next_attempt_at`=@now,`updated_at`=@now WHERE `id`=@id AND `status`=@from AND (`status` IN ('completed','seller_paid') OR (`lease_owner`=@owner AND `lease_until`>@now))", connection, tx))
					{
						lockPurchase.Parameters.AddWithValue("@to", "delivered");
						lockPurchase.Parameters.AddWithValue("@ak", "active");
						lockPurchase.Parameters.AddWithValue("@now", ServerTime.NowMsk);
						lockPurchase.Parameters.AddWithValue("@id", purchase.Id);
						lockPurchase.Parameters.AddWithValue("@from", status);
						lockPurchase.Parameters.AddWithValue("@owner", MarketplacePurchaseStore.ProcessLeaseOwner);
						if (await lockPurchase.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false) != 1)
						{
							await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
							flag2 = false;
							goto IL_0d27;
						}
					}
					await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
					EconomyIntegrityDiagnostics.AlertOperational("marketplace_seller_burn_reopened", $"purchase={purchase.Id} seller={live.SellerUuid} amount={live.Amount}");
					result = true;
					goto end_IL_023b;
					IL_0d27:
					result = flag2;
					end_IL_023b:;
				}
				catch (Exception ex)
				{
					Exception ex2 = ex;
					try
					{
						await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
					}
					catch
					{
					}
					if (IsRetryableMysql(ex2))
					{
						result = false;
						goto end_IL_0e1d;
					}
					ExceptionDispatchInfo.Capture((ex as Exception) ?? throw ex).Throw();
					goto end_IL_01ef;
					end_IL_0e1d:;
				}
				goto IL_0fa3;
				end_IL_01ef:;
			}
			goto end_IL_00d9;
			IL_0fa3:
			return result;
			end_IL_00d9:;
		}
		throw null;
	}

	private static async Task<bool> SellerCreditAlreadySettledInTxAsync(MySqlConnection connection, MySqlTransaction tx, ulong purchaseId)
	{
		string key = SellerCreditKey(purchaseId);
		await using (MySqlCommand ledger = new MySqlCommand("SELECT 1 FROM `economy_ledger` WHERE `entry_key`=@k LIMIT 1", connection, tx))
		{
			ledger.Parameters.AddWithValue("@k", key);
			if (await ledger.ExecuteScalarAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false) != null)
			{
				return true;
			}
		}
		await using (MySqlCommand ledger = new MySqlCommand("SELECT 1 FROM `economy_effects` WHERE `effect_key`=@k LIMIT 1", connection, tx))
		{
			ledger.Parameters.AddWithValue("@k", key);
			if (await ledger.ExecuteScalarAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false) != null)
			{
				return true;
			}
		}
		return false;
	}

	public static bool IsRetryableMysql(Exception ex)
	{
		for (Exception ex2 = ex; ex2 != null; ex2 = ex2.InnerException)
		{
			if (ex2 is MySqlException ex3 && (ex3.Number == 1213 || ex3.Number == 1205))
			{
				return true;
			}
			if (IsRetryableMysqlMessage(ex2.Message))
			{
				return true;
			}
		}
		return false;
	}

	public static bool IsRetryableMysqlMessage(string? message)
	{
		if (string.IsNullOrEmpty(message))
		{
			return false;
		}
		if (message.IndexOf("Deadlock found", StringComparison.OrdinalIgnoreCase) < 0)
		{
			return message.IndexOf("Lock wait timeout", StringComparison.OrdinalIgnoreCase) >= 0;
		}
		return true;
	}

	private static async Task<PreLedgerClose> TryClosePreLedgerSellerCreditInTxAsync(MySqlConnection connection, MySqlTransaction tx, MarketplacePurchaseStore.PurchaseRow purchase, string effectKey, string fromStatus)
	{
		if (await ReadEffectAsync(connection, tx, purchase.Id, "seller_credit").ConfigureAwait(continueOnCapturedContext: false) != "applied")
		{
			return PreLedgerClose.None;
		}
		await using (MySqlCommand orphan = new MySqlCommand("UPDATE `economy_ledger` SET `status`='orphaned', `last_error`=@e, `applied_at`=@now WHERE `entry_key`=@k AND `status`='pending'", connection, tx))
		{
			orphan.Parameters.AddWithValue("@e", "pre_ledger_seller_credit");
			orphan.Parameters.AddWithValue("@now", ServerTime.NowMsk);
			orphan.Parameters.AddWithValue("@k", effectKey);
			await orphan.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
		}
		ulong id = purchase.Id;
		bool? sellerCredit = true;
		await MarketplacePurchaseStore.MarkAcksInTxAsync(connection, tx, id, null, null, null, sellerCredit).ConfigureAwait(continueOnCapturedContext: false);
		if (!(await MarketplacePurchaseStore.TransitionOwnedInTxAsync(connection, tx, purchase.Id, fromStatus, "seller_paid").ConfigureAwait(continueOnCapturedContext: false)))
		{
			return PreLedgerClose.Failed;
		}
		return PreLedgerClose.Done;
	}

	private static async Task UpsertEffectAsync(MySqlConnection connection, MySqlTransaction tx, MarketplacePurchaseStore.PurchaseRow purchase, string type, string key)
	{
		string value = purchase.PayloadHash ?? "";
		string payloadJson = purchase.PayloadJson;
		await using (MySqlCommand upsert = new MySqlCommand("INSERT INTO `economy_effects` (`op_id`,`effect_type`,`effect_key`,`payload_hash`,`payload_json`,`asset_ref`,`status`,`created_at`,`claimed_at`) VALUES (@pid,@type,@key,@hash,@json,@type,'claimed',@now,@now) ON DUPLICATE KEY UPDATE `effect_key`=`effect_key`", connection, tx))
		{
			upsert.Parameters.AddWithValue("@pid", purchase.Id);
			upsert.Parameters.AddWithValue("@type", type);
			upsert.Parameters.AddWithValue("@key", key);
			upsert.Parameters.AddWithValue("@hash", value);
			upsert.Parameters.AddWithValue("@json", payloadJson);
			upsert.Parameters.AddWithValue("@now", ServerTime.NowMsk);
			await upsert.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
		}
		string existingKey;
		string existingType;
		ulong existingOpId;
		string existingStatus;
		await using (MySqlCommand upsert = new MySqlCommand("SELECT `effect_key`,`effect_type`,`op_id`,`status` FROM `economy_effects` WHERE `effect_key`=@key LIMIT 1 FOR UPDATE", connection, tx))
		{
			upsert.Parameters.AddWithValue("@key", key);
			await using MySqlDataReader reader = await upsert.ExecuteReaderAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			if (!(await reader.ReadAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false)))
			{
				throw new InvalidOperationException($"effect missing after upsert purchase={purchase.Id} type={type}");
			}
			existingKey = (reader.IsDBNull(0) ? "" : reader.GetString(0));
			existingType = (reader.IsDBNull(1) ? "" : reader.GetString(1));
			existingOpId = (reader.IsDBNull(2) ? 0 : Convert.ToUInt64(reader.GetValue(2)));
			existingStatus = (reader.IsDBNull(3) ? "" : reader.GetString(3));
		}
		if (existingOpId != purchase.Id || !string.Equals(existingKey, key, StringComparison.Ordinal) || !string.Equals(existingType, type, StringComparison.Ordinal))
		{
			EconomyIntegrityDiagnostics.AlertImpossible("marketplace_effect_payload_mismatch", $"purchase={purchase.Id} type={type} status={existingStatus}");
			throw new InvalidOperationException($"effect payload mismatch purchase={purchase.Id} type={type}");
		}
	}

	private static async Task<bool> HasDeliveryAckInTxAsync(MySqlConnection connection, MySqlTransaction tx, ulong purchaseId)
	{
		bool result;
		await using (MySqlCommand cmd = new MySqlCommand("SELECT `status`,`result_json` FROM `economy_ops` WHERE `id`=@id LIMIT 1 FOR UPDATE", connection, tx))
		{
			cmd.Parameters.AddWithValue("@id", purchaseId);
			bool flag;
			await using (MySqlDataReader reader = await cmd.ExecuteReaderAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
			{
				if (!(await reader.ReadAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false)))
				{
					flag = false;
				}
				else
				{
					string status = (reader.IsDBNull(0) ? "" : reader.GetString(0));
					string resultJson = (reader.IsDBNull(1) ? null : reader.GetString(1));
					await reader.DisposeAsync().ConfigureAwait(continueOnCapturedContext: false);
					switch (status)
					{
					case "delivered":
					case "seller_credit_pending":
					case "seller_paid":
					case "completed":
						flag = true;
						break;
					default:
						if (string.IsNullOrWhiteSpace(resultJson))
						{
							flag = false;
							break;
						}
						try
						{
							JObject jObject = JObject.Parse(resultJson);
							flag = jObject.Value<bool?>("DeliveryApplied") == true;
						}
						catch
						{
							flag = false;
						}
						break;
					}
				}
			}
			result = flag;
		}
		return result;
	}

	private static async Task<bool> IsPurchaseDebitAckedInTxAsync(MySqlConnection connection, MySqlTransaction tx, ulong purchaseId)
	{
		bool result;
		await using (MySqlCommand cmd = new MySqlCommand("SELECT `status`,`result_json` FROM `economy_ops` WHERE `id`=@id LIMIT 1 FOR UPDATE", connection, tx))
		{
			cmd.Parameters.AddWithValue("@id", purchaseId);
			bool flag;
			await using (MySqlDataReader reader = await cmd.ExecuteReaderAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
			{
				if (!(await reader.ReadAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false)))
				{
					flag = false;
				}
				else
				{
					string status = (reader.IsDBNull(0) ? "" : reader.GetString(0));
					string resultJson = (reader.IsDBNull(1) ? null : reader.GetString(1));
					await reader.DisposeAsync().ConfigureAwait(continueOnCapturedContext: false);
					switch (status)
					{
					case "money_settled":
					case "delivery_pending":
					case "delivered":
					case "seller_credit_pending":
					case "seller_paid":
					case "completed":
					case "refund_pending":
					case "refunded":
						flag = true;
						break;
					default:
						if (string.IsNullOrWhiteSpace(resultJson))
						{
							flag = false;
							break;
						}
						try
						{
							JObject jObject = JObject.Parse(resultJson);
							flag = jObject.Value<bool?>("DebitApplied") == true;
						}
						catch
						{
							flag = false;
						}
						break;
					}
				}
			}
			result = flag;
		}
		return result;
	}

	private static async Task<string?> ReadEffectAsync(MySqlConnection connection, MySqlTransaction tx, ulong purchaseId, string type)
	{
		string result;
		await using (MySqlCommand cmd = new MySqlCommand("SELECT `status` FROM `economy_effects` WHERE `op_id`=@pid AND `effect_type`=@type LIMIT 1 FOR UPDATE", connection, tx))
		{
			cmd.Parameters.AddWithValue("@pid", purchaseId);
			cmd.Parameters.AddWithValue("@type", type);
			object obj = await cmd.ExecuteScalarAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			result = ((obj == null || obj == DBNull.Value) ? null : Convert.ToString(obj));
		}
		return result;
	}

	private static async Task ApplyEffectAsync(MySqlConnection connection, MySqlTransaction tx, ulong purchaseId, string type)
	{
		await using MySqlCommand cmd = new MySqlCommand("UPDATE `economy_effects` SET `status`='applied',`applied_at`=@now WHERE `op_id`=@pid AND `effect_type`=@type AND `status` IN ('claimed','applied')", connection, tx);
		cmd.Parameters.AddWithValue("@now", ServerTime.NowMsk);
		cmd.Parameters.AddWithValue("@pid", purchaseId);
		cmd.Parameters.AddWithValue("@type", type);
		if (await cmd.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false) >= 1)
		{
			return;
		}
		await using MySqlCommand check = new MySqlCommand("SELECT `status` FROM `economy_effects` WHERE `op_id`=@pid AND `effect_type`=@type LIMIT 1", connection, tx);
		check.Parameters.AddWithValue("@pid", purchaseId);
		check.Parameters.AddWithValue("@type", type);
		if (!(Convert.ToString(await check.ExecuteScalarAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false)) == "applied"))
		{
			throw new InvalidOperationException($"apply effect failed purchase={purchaseId} type={type}");
		}
	}

	private static async Task SyncBankAsync(int bankId)
	{
		using MySqlCommand read = new MySqlCommand("SELECT `balance` FROM `money` WHERE `id`=@id LIMIT 1");
		read.Parameters.AddWithValue("@id", bankId);
		using DataTable dataTable = await MySQL.QueryReadAsync(read).ConfigureAwait(continueOnCapturedContext: false);
		if (dataTable != null && dataTable.Rows.Count > 0)
		{
			Bank.SyncBalanceFromSqlHeld(bankId, Convert.ToInt64(dataTable.Rows[0]["balance"]), Bank.GetOnlinePlayerByBankId(bankId));
		}
	}

	private static Task ReleaseRamReservationAsync(MarketplacePurchaseStore.PurchaseRow purchase)
	{
		return Trigger.RunOnMainThreadAsync(() =>
		{
			if (Manager.MarketItems.TryGetValue(purchase.LotId, out MarketItem value) && value?.ActivePurchaseId == purchase.Id)
			{
				value.ActivePurchaseId = null;
				value.RowVersion++;
			}
		}, "ReleaseRamReservationAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Methods\\Settlement.cs", 1192);
	}

	private static Task QuarantineRamLotAsync(MarketplacePurchaseStore.PurchaseRow purchase)
	{
		return Trigger.RunOnMainThreadAsync(() =>
		{
			if (Manager.MarketItems.TryRemove(purchase.LotId, out MarketItem value) && value != null)
			{
				Manager.ClearLotSchedule(value.Id);
				Manager.ClearInventoryListing(value);
				Manager.ClearLiveMarketProperty(value.Type, value.Data, value.Id);
			}
		}, "QuarantineRamLotAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Methods\\Settlement.cs", 1206);
	}

	private static string FirstNonEmpty(params string?[] values)
	{
		foreach (string text in values)
		{
			if (!string.IsNullOrEmpty(text))
			{
				return text;
			}
		}
		return "marketplace_buyer_refund";
	}
}
