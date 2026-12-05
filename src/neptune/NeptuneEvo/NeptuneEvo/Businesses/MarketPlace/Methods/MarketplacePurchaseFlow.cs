using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using MySqlConnector;
using NeptuneEvo.Businesses.MarketPlace.Classes;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using NeptuneEvo.MoneySystem;
using Newtonsoft.Json;
using Redage.SDK;
using Redage.SDK.Models;

namespace NeptuneEvo.Businesses.MarketPlace.Methods;

public static class MarketplacePurchaseFlow
{
	private enum StepOutcome
	{
		Continue,
		Retry,
		Terminal
	}

	private static readonly nLog Log = new nLog("MarketPlace.PurchaseFlow");

	private static readonly TimeSpan RenewEvery = TimeSpan.FromSeconds(20.0);

	public static async Task DrainForWipeAsync(int targetUuid)
	{
		if (targetUuid <= 0)
		{
			return;
		}
		for (int pass = 0; pass < 32; pass++)
		{
			List<MarketplacePurchaseStore.PurchaseRow> list = await MarketplacePurchaseStore.ListInFlightForUuidAsync(targetUuid).ConfigureAwait(continueOnCapturedContext: false);
			if (list.Count == 0)
			{
				return;
			}
			bool progressed = false;
			foreach (MarketplacePurchaseStore.PurchaseRow purchase in list)
			{
				string before = purchase.Status;
				await PrepareWipeDrainStepAsync(purchase, targetUuid).ConfigureAwait(continueOnCapturedContext: false);
				await ResumeAsync(purchase).ConfigureAwait(continueOnCapturedContext: false);
				MarketplacePurchaseStore.PurchaseRow purchaseRow = await MarketplacePurchaseStore.FindByIdAsync(purchase.Id).ConfigureAwait(continueOnCapturedContext: false);
				if (purchaseRow == null || purchaseRow.Status == "completed" || purchaseRow.Status == "cancelled" || purchaseRow.Status == "refunded" || !string.Equals(before, purchaseRow.Status, StringComparison.Ordinal))
				{
					progressed = true;
				}
			}
			if (!progressed)
			{
				throw new InvalidOperationException($"wipe purchase drain stalled uuid={targetUuid}");
			}
		}
		if (!(await MarketplacePurchaseStore.HasInFlightForUuidAsync(targetUuid).ConfigureAwait(continueOnCapturedContext: false)))
		{
			return;
		}
		throw new InvalidOperationException($"wipe purchase drain incomplete uuid={targetUuid}");
	}

	private static async Task PrepareWipeDrainStepAsync(MarketplacePurchaseStore.PurchaseRow purchase, int targetUuid)
	{
		if (purchase.BuyerUuid == targetUuid)
		{
			if (purchase.Status == "reserved")
			{
				if (!(await MarketplacePurchaseStore.ClaimLeaseAsync(purchase.Id).ConfigureAwait(continueOnCapturedContext: false)))
				{
					return;
				}
				try
				{
					await Settlement.CancelReservationAsync(purchase, "wipe_buyer").ConfigureAwait(continueOnCapturedContext: false);
				}
				finally
				{
					try
					{
						await MarketplacePurchaseStore.ReleaseLeaseAsync(purchase.Id).ConfigureAwait(continueOnCapturedContext: false);
					}
					catch
					{
					}
				}
			}
			else
			{
				if ((!(purchase.Status == "money_settled") && !(purchase.Status == "delivery_pending")) || !(await MarketplacePurchaseStore.ClaimLeaseAsync(purchase.Id).ConfigureAwait(continueOnCapturedContext: false)))
				{
					return;
				}
				try
				{
					await MarketplacePurchaseStore.TransitionAsync(purchase.Id, purchase.Status, "refund_pending", "wipe_buyer").ConfigureAwait(continueOnCapturedContext: false);
				}
				finally
				{
					try
					{
						await MarketplacePurchaseStore.ReleaseLeaseAsync(purchase.Id).ConfigureAwait(continueOnCapturedContext: false);
					}
					catch
					{
					}
				}
			}
		}
		else
		{
			if (purchase.SellerUuid != targetUuid || (!(purchase.Status == "reserved") && !(purchase.Status == "money_settled") && !(purchase.Status == "delivery_pending")) || !(await MarketplacePurchaseStore.ClaimLeaseAsync(purchase.Id).ConfigureAwait(continueOnCapturedContext: false)))
			{
				return;
			}
			try
			{
				if (!(purchase.Status == "reserved"))
				{
					await MarketplacePurchaseStore.TransitionAsync(purchase.Id, purchase.Status, "refund_pending", "wipe_seller").ConfigureAwait(continueOnCapturedContext: false);
				}
				else
				{
					await Settlement.CancelReservationAsync(purchase, "wipe_seller").ConfigureAwait(continueOnCapturedContext: false);
				}
			}
			finally
			{
				try
				{
					await MarketplacePurchaseStore.ReleaseLeaseAsync(purchase.Id).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch
				{
				}
			}
		}
	}

	public static async Task ResumeAsync(MarketplacePurchaseStore.PurchaseRow purchase)
	{
		if (purchase == null || purchase.Id == 0L || !(await MarketplacePurchaseStore.ClaimLeaseAsync(purchase.Id).ConfigureAwait(continueOnCapturedContext: false)))
		{
			return;
		}
		bool releaseOnExit = true;
		try
		{
			try
			{
				while (true)
				{
					MarketplacePurchaseStore.PurchaseRow purchaseRow = await MarketplacePurchaseStore.FindByIdAsync(purchase.Id).ConfigureAwait(continueOnCapturedContext: false);
					if (purchaseRow == null)
					{
						break;
					}
					purchase = purchaseRow;
					await EnsureAckFlagsConsistentAsync(purchase).ConfigureAwait(continueOnCapturedContext: false);
					if (!(await MarketplacePurchaseStore.ValidateImpossibleStateAsync(purchase).ConfigureAwait(continueOnCapturedContext: false)))
					{
						await MarketplacePurchaseStore.ScheduleRetryAsync(purchase.Id, purchase.Attempts, "impossible_state").ConfigureAwait(continueOnCapturedContext: false);
						releaseOnExit = false;
						break;
					}
					bool flag = purchase.Status == "seller_paid" || purchase.Status == "completed";
					if (flag)
					{
						flag = await Settlement.TryReopenUnpaidSellerCreditAsync(purchase).ConfigureAwait(continueOnCapturedContext: false);
					}
					if (flag)
					{
						continue;
					}
					if (purchase.Status == "completed" || purchase.Status == "cancelled" || purchase.Status == "refunded")
					{
						releaseOnExit = false;
						break;
					}
					if (purchase.Status == "dead")
					{
						if (await TryRecoverAppliedDeliveryAsync(purchase).ConfigureAwait(continueOnCapturedContext: false))
						{
							purchase = (await MarketplacePurchaseStore.FindByIdAsync(purchase.Id).ConfigureAwait(continueOnCapturedContext: false)) ?? purchase;
						}
						else
						{
							if (!(await TryRecoverDeadWithoutDeliveryAsync(purchase).ConfigureAwait(continueOnCapturedContext: false)))
							{
								releaseOnExit = false;
								break;
							}
							purchase = (await MarketplacePurchaseStore.FindByIdAsync(purchase.Id).ConfigureAwait(continueOnCapturedContext: false)) ?? purchase;
							if (purchase.Status == "cancelled" || purchase.Status == "refunded")
							{
								releaseOnExit = false;
								break;
							}
						}
					}
					switch (await RunOwnedStepAsync(purchase).ConfigureAwait(continueOnCapturedContext: false))
					{
					case StepOutcome.Terminal:
						releaseOnExit = false;
						goto end_IL_0131;
					case StepOutcome.Retry:
						await MarketplacePurchaseStore.ScheduleRetryAsync(purchase.Id, purchase.Attempts, "retry").ConfigureAwait(continueOnCapturedContext: false);
						releaseOnExit = false;
						goto end_IL_0131;
					}
					continue;
					end_IL_0131:
					break;
				}
			}
			catch (Exception ex)
			{
				bool flag2 = IsMysqlConflict(ex);
				if (!flag2)
				{
					Log.Write($"ResumeAsync purchase={purchase.Id}: {ex}");
				}
				try
				{
					await MarketplacePurchaseStore.ScheduleRetryAsync(purchase.Id, purchase.Attempts, Truncate(ex.Message), flag2).ConfigureAwait(continueOnCapturedContext: false);
					releaseOnExit = false;
				}
				catch (Exception ex2)
				{
					Log.Write($"ScheduleRetry purchase={purchase.Id}: {ex2.Message}");
				}
				goto end_IL_00fd;
			}
			end_IL_00fd:;
		}
		finally
		{
			if (releaseOnExit)
			{
				try
				{
					await MarketplacePurchaseStore.ReleaseLeaseAsync(purchase.Id).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch (Exception ex3)
				{
					Log.Write($"ReleaseLease purchase={purchase.Id}: {ex3.Message}");
				}
			}
		}
	}

	private static async Task<StepOutcome> RunOwnedStepAsync(MarketplacePurchaseStore.PurchaseRow purchase)
	{
		Task<StepOutcome> work = ExecuteNextStepAsync(purchase);
		while (!work.IsCompleted)
		{
			Task task = Task.Delay(RenewEvery);
			if (await Task.WhenAny(new Task[2] { work, task }).ConfigureAwait(continueOnCapturedContext: false) == work)
			{
				break;
			}
			if (!(await MarketplacePurchaseStore.TryRenewLeaseAsync(purchase.Id).ConfigureAwait(continueOnCapturedContext: false)))
			{
				try
				{
					await work.ConfigureAwait(continueOnCapturedContext: false);
				}
				catch
				{
				}
				return StepOutcome.Retry;
			}
		}
		return await work.ConfigureAwait(continueOnCapturedContext: false);
	}

	private static async Task<StepOutcome> ExecuteNextStepAsync(MarketplacePurchaseStore.PurchaseRow purchase)
	{
		if (purchase.Status == "reserved")
		{
			var (flag, error) = await Settlement.DebitBuyerAsync(purchase).ConfigureAwait(continueOnCapturedContext: false);
			if (!flag)
			{
				switch (error)
				{
				case "funds":
				case "invalid":
				case "epoch":
				case "stopping":
					await Settlement.CancelReservationAsync(purchase, error ?? "cancel").ConfigureAwait(continueOnCapturedContext: false);
					await NotifyPurchaseFailedAsync(purchase, error).ConfigureAwait(continueOnCapturedContext: false);
					return StepOutcome.Terminal;
				default:
					return StepOutcome.Retry;
				}
			}
			return StepOutcome.Continue;
		}
		if (purchase.Status == "money_settled")
		{
			if (!(await MarketplacePurchaseStore.TransitionAsync(purchase.Id, "money_settled", "delivery_pending").ConfigureAwait(continueOnCapturedContext: false)))
			{
				return StepOutcome.Retry;
			}
			return StepOutcome.Continue;
		}
		if (purchase.Status == "delivery_pending")
		{
			MarketplaceAtomicDelivery.DeliveryResult deliveryResult = await DeliverAsync(purchase).ConfigureAwait(continueOnCapturedContext: false);
			if (deliveryResult.Status == SetToEstateResult.Success)
			{
				return StepOutcome.Continue;
			}
			if (deliveryResult.Status == SetToEstateResult.PermanentFailure)
			{
				if (MarketplacePurchaseStore.HasDeliveryAck(purchase))
				{
					return (!(await TryRecoverAppliedDeliveryAsync(purchase).ConfigureAwait(continueOnCapturedContext: false))) ? StepOutcome.Retry : StepOutcome.Continue;
				}
				string error2 = (string.IsNullOrEmpty(deliveryResult.FailureReason) ? "permanent_delivery_failure" : deliveryResult.FailureReason);
				if (!(await MarketplacePurchaseStore.TransitionAsync(purchase.Id, "delivery_pending", "refund_pending", error2).ConfigureAwait(continueOnCapturedContext: false)))
				{
					return StepOutcome.Retry;
				}
				return StepOutcome.Continue;
			}
			return StepOutcome.Retry;
		}
		if (purchase.Status == "delivered" || purchase.Status == "seller_credit_pending")
		{
			if (!(await Settlement.PaySellerAsync(purchase).ConfigureAwait(continueOnCapturedContext: false)))
			{
				return StepOutcome.Retry;
			}
			return StepOutcome.Continue;
		}
		if (purchase.Status == "seller_paid")
		{
			Settlement.FinalizeResult finalized = await Settlement.FinalizeLotAsync(purchase).ConfigureAwait(continueOnCapturedContext: false);
			if (!finalized.Applied)
			{
				return StepOutcome.Retry;
			}
			await ApplyFinalizedLotToRamAsync(purchase, finalized).ConfigureAwait(continueOnCapturedContext: false);
			await NotifyCompletedAsync(purchase).ConfigureAwait(continueOnCapturedContext: false);
			if (finalized.NewlyCompleted)
			{
				MarketPlaceLogging.LogCompletedPurchase(purchase);
			}
			return StepOutcome.Terminal;
		}
		if (purchase.Status == "refund_pending")
		{
			string reason = FirstNonEmpty(purchase.TerminalReason, purchase.LastError, "marketplace_buyer_refund");
			if (!(await Settlement.RefundAsync(purchase, reason).ConfigureAwait(continueOnCapturedContext: false)))
			{
				return StepOutcome.Retry;
			}
			await NotifyRefundedAsync(purchase).ConfigureAwait(continueOnCapturedContext: false);
			return StepOutcome.Terminal;
		}
		return StepOutcome.Terminal;
	}

	private static async Task<MarketplaceAtomicDelivery.DeliveryResult> DeliverAsync(MarketplacePurchaseStore.PurchaseRow purchase)
	{
		if (purchase.LotType == 4 || purchase.LotType == 6)
		{
			return await MarketplaceAtomicDelivery.DeliverPurchaseItemAsync(purchase).ConfigureAwait(continueOnCapturedContext: false);
		}
		if (purchase.LotType == 2 || purchase.LotType == 3 || purchase.LotType == 7 || purchase.LotType == 1)
		{
			return await MarketplaceAtomicDelivery.DeliverPurchaseEstateAsync(purchase).ConfigureAwait(continueOnCapturedContext: false);
		}
		return new MarketplaceAtomicDelivery.DeliveryResult
		{
			Status = SetToEstateResult.PermanentFailure,
			FailureReason = "unsupported_lot_type"
		};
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

	private static async Task EnsureAckFlagsConsistentAsync(MarketplacePurchaseStore.PurchaseRow purchase)
	{
		if (purchase.DebitApplied == MarketplacePurchaseStore.HasDebitAck(purchase) && purchase.DeliveryApplied == MarketplacePurchaseStore.HasDeliveryAck(purchase))
		{
			return;
		}
		MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
		await using MySqlConnection connection = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase));
		await connection.OpenAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
		await using MySqlTransaction tx = await connection.BeginTransactionAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
		try
		{
			MarketplacePurchaseStore.PurchaseRow locked = await MarketplacePurchaseStore.LockByIdForUpdateAsync(connection, tx, purchase.Id).ConfigureAwait(continueOnCapturedContext: false);
			if (locked == null)
			{
				await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
				return;
			}
			if (!(await MarketplacePurchaseStore.EnsureAckFlagsInTxAsync(connection, tx, locked).ConfigureAwait(continueOnCapturedContext: false)))
			{
				await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
				return;
			}
			await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			purchase.DebitApplied = locked.DebitApplied;
			purchase.DeliveryApplied = locked.DeliveryApplied;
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

	private static async Task<bool> TryRecoverAppliedDeliveryAsync(MarketplacePurchaseStore.PurchaseRow purchase)
	{
		if (!MarketplacePurchaseStore.HasDeliveryAck(purchase))
		{
			return false;
		}
		string payloadJson = purchase.DeliveryPayloadJson;
		MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
		bool result;
		await using (MySqlConnection connection = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase)))
		{
			await connection.OpenAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			bool flag;
			await using (MySqlTransaction tx = await connection.BeginTransactionAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
			{
				try
				{
					MarketplacePurchaseStore.PurchaseRow purchaseRow = await MarketplacePurchaseStore.LockByIdForUpdateAsync(connection, tx, purchase.Id).ConfigureAwait(continueOnCapturedContext: false);
					if (purchaseRow == null || !MarketplacePurchaseStore.HasDeliveryAck(purchaseRow))
					{
						await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
						flag = false;
					}
					else if (!(await MarketplacePurchaseStore.EnsureAckFlagsInTxAsync(connection, tx, purchaseRow).ConfigureAwait(continueOnCapturedContext: false)))
					{
						await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
						flag = false;
					}
					else
					{
						if (await MarketplacePurchaseStore.ForceStatusInTxAsync(connection, tx, purchase.Id, "delivered", "applied_delivery_recover").ConfigureAwait(continueOnCapturedContext: false))
						{
							await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
							goto end_IL_0203;
						}
						await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
						flag = false;
					}
					goto end_IL_01d7;
					end_IL_0203:;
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
				if (!string.IsNullOrWhiteSpace(payloadJson))
				{
					try
					{
						MarketplaceAtomicDelivery.EstateDeliveryPayload estateDeliveryPayload = JsonConvert.DeserializeObject<MarketplaceAtomicDelivery.EstateDeliveryPayload>(payloadJson);
						if (estateDeliveryPayload != null && estateDeliveryPayload.LotType > 0 && !string.IsNullOrEmpty(estateDeliveryPayload.PropertyData))
						{
							await MarketStorageItems.HydrateCommittedEstateDeliveryAsync(purchase.BuyerUuid, estateDeliveryPayload).ConfigureAwait(continueOnCapturedContext: false);
						}
						else
						{
							MarketplaceAtomicDelivery.DeliveryPayload deliveryPayload = JsonConvert.DeserializeObject<MarketplaceAtomicDelivery.DeliveryPayload>(payloadJson);
							if (deliveryPayload != null)
							{
								await MarketStorageItems.HydrateCommittedDeliveryAsync(purchase.BuyerUuid, deliveryPayload).ConfigureAwait(continueOnCapturedContext: false);
							}
						}
					}
					catch (Exception ex)
					{
						Log.Write($"hydrate recovered delivery purchase={purchase.Id}: {ex.Message}");
					}
				}
				flag = true;
				end_IL_01d7:;
			}
			result = flag;
		}
		return result;
	}

	private static async Task<bool> TryRecoverDeadWithoutDeliveryAsync(MarketplacePurchaseStore.PurchaseRow purchase)
	{
		if (MarketplacePurchaseStore.HasDeliveryAck(purchase))
		{
			return false;
		}
		MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
		bool result;
		await using (MySqlConnection connection = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase)))
		{
			await connection.OpenAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			bool flag;
			await using (MySqlTransaction tx = await connection.BeginTransactionAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
			{
				try
				{
					MarketplacePurchaseStore.PurchaseRow locked = await MarketplacePurchaseStore.LockByIdForUpdateAsync(connection, tx, purchase.Id).ConfigureAwait(continueOnCapturedContext: false);
					if (locked == null)
					{
						await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
						flag = false;
					}
					else
					{
						await MarketplacePurchaseStore.EnsureAckFlagsInTxAsync(connection, tx, locked).ConfigureAwait(continueOnCapturedContext: false);
						if (MarketplacePurchaseStore.HasDeliveryAck(locked))
						{
							await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
							flag = false;
						}
						else if (MarketplacePurchaseStore.HasDebitAck(locked))
						{
							if (!(await MarketplacePurchaseStore.ForceStatusInTxAsync(connection, tx, purchase.Id, "refund_pending", "dead_without_delivery").ConfigureAwait(continueOnCapturedContext: false)))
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
							await using (MySqlCommand lot = new MySqlCommand("UPDATE `e-dev_marketplace-items` SET `active_purchase_id`=NULL,`row_version`=`row_version`+1 WHERE `id`=@id AND `active_purchase_id`=@pid", connection, tx))
							{
								lot.Parameters.AddWithValue("@id", purchase.LotId);
								lot.Parameters.AddWithValue("@pid", purchase.Id);
								await lot.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
							}
							if (!(await MarketplacePurchaseStore.ForceStatusInTxAsync(connection, tx, purchase.Id, "cancelled", "dead_without_debit").ConfigureAwait(continueOnCapturedContext: false)))
							{
								await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
								flag = false;
							}
							else
							{
								await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
								await Trigger.RunOnMainThreadAsync(() =>
								{
									if (Manager.MarketItems.TryGetValue(purchase.LotId, out MarketItem value) && value?.ActivePurchaseId == purchase.Id)
									{
										value.ActivePurchaseId = null;
										value.RowVersion++;
									}
								}, "TryRecoverDeadWithoutDeliveryAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Methods\\MarketplacePurchaseFlow.cs", 542).ConfigureAwait(continueOnCapturedContext: false);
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

	private static Task ApplyFinalizedLotToRamAsync(MarketplacePurchaseStore.PurchaseRow purchase, Settlement.FinalizeResult result)
	{
		return Trigger.RunOnMainThreadAsync(() =>
		{
			if (Manager.MarketItems.TryGetValue(purchase.LotId, out MarketItem value) && value != null)
			{
				if (result.Deleted)
				{
					if (Manager.MarketItems.TryRemove(purchase.LotId, out MarketItem _))
					{
						Manager.ClearLotSchedule(value.Id);
						Manager.ClearInventoryListing(value);
						Manager.ClearLiveMarketProperty(value.Type, value.Data, value.Id);
					}
				}
				else
				{
					string data = value.Data;
					value.Data = result.RemainingData;
					Manager.RetargetLiveMarketProperty(value.Type, data, value.Data, value.Id);
					Manager.RetargetInventoryListing(value, data);
					if (value.ActivePurchaseId == purchase.Id)
					{
						value.ActivePurchaseId = null;
					}
					value.RowVersion++;
				}
				Manager.UpdatePage(value.Type.ToString().ToLower());
			}
		}, "ApplyFinalizedLotToRamAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Methods\\MarketplacePurchaseFlow.cs", 563);
	}

	private static Task NotifyPurchaseFailedAsync(MarketplacePurchaseStore.PurchaseRow purchase, string? error)
	{
		string text = error switch
		{
			"epoch" => "Покупка устарела, попробуйте ещё раз", 
			"stopping" => "Покупка отменена: сервер останавливается", 
			"funds" => "Недостаточно средств на карте", 
			_ => "Не удалось списать средства с карты", 
		};
		return Trigger.RunOnMainThreadAsync(() =>
		{
			ExtPlayer playerByUUID = Main.GetPlayerByUUID(purchase.BuyerUuid);
			if (playerByUUID != null && Main.SafeEntityExists(playerByUUID))
			{
				Notify.Send(playerByUUID, NotifyType.Error, NotifyPosition.BottomCenter, text, 5000);
			}
		}, "NotifyPurchaseFailedAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Methods\\MarketplacePurchaseFlow.cs", 599);
	}

	private static async Task NotifyCompletedAsync(MarketplacePurchaseStore.PurchaseRow purchase)
	{
		bool flag = purchase.Amount <= 0;
		if (!flag)
		{
			flag = await EconomyLedger.ReadStatusByCreditKeyAsync($"marketplace:seller-credit:{purchase.Id}").ConfigureAwait(continueOnCapturedContext: false) == "applied";
		}
		bool sellerCreditApplied = flag;
		long? buyerBankBalance = null;
		if (purchase.Amount > 0 && purchase.BuyerBankId > 0)
		{
			buyerBankBalance = await ReadMoneyBalanceAsync(purchase.BuyerBankId).ConfigureAwait(continueOnCapturedContext: false);
		}
		long? sellerBankBalance = null;
		long? sellerCashBalance = null;
		if (sellerCreditApplied && purchase.Amount > 0)
		{
			if (purchase.SellerTargetType == "bank" && purchase.SellerTargetId > 0)
			{
				sellerBankBalance = await ReadMoneyBalanceAsync(purchase.SellerTargetId).ConfigureAwait(continueOnCapturedContext: false);
			}
			else if (purchase.SellerUuid > 0)
			{
				sellerCashBalance = await ReadCharacterMoneyAsync(purchase.SellerUuid).ConfigureAwait(continueOnCapturedContext: false);
			}
		}
		await Trigger.RunOnMainThreadAsync(() =>
		{
			ExtPlayer playerByUUID = Main.GetPlayerByUUID(purchase.BuyerUuid);
			if (playerByUUID != null && Main.SafeEntityExists(playerByUUID))
			{
				PushBuyerDebitHud(playerByUUID, purchase, buyerBankBalance);
				Manager.UpdateStorage(playerByUUID);
				Notify.Send(playerByUUID, NotifyType.Success, NotifyPosition.BottomCenter, $"Вы успешно купили лот #{purchase.LotId}", 3000);
				ClientEvents.client_marketPlace_setMarketPage(playerByUUID, "storage");
			}
			if (sellerCreditApplied)
			{
				ExtPlayer playerByUUID2 = Main.GetPlayerByUUID(purchase.SellerUuid);
				if (playerByUUID2 != null && Main.SafeEntityExists(playerByUUID2))
				{
					PushSellerCreditHud(playerByUUID2, purchase, sellerBankBalance, sellerCashBalance);
					Notify.Send(playerByUUID2, NotifyType.Success, NotifyPosition.BottomCenter, $"Лот #{purchase.LotId} куплен. Вам зачислено ${purchase.Amount}", 5000);
				}
			}
		}, "NotifyCompletedAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Methods\\MarketplacePurchaseFlow.cs", 627);
	}

	private static async Task<long?> ReadMoneyBalanceAsync(int bankId)
	{
		if (bankId <= 0)
		{
			return null;
		}
		try
		{
			MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
			long? result;
			await using (MySqlConnection connection = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase)))
			{
				await connection.OpenAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
				long? num;
				await using (MySqlCommand cmd = new MySqlCommand("SELECT `balance` FROM `money` WHERE `id`=@id LIMIT 1", connection))
				{
					cmd.Parameters.AddWithValue("@id", bankId);
					object obj = await cmd.ExecuteScalarAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
					num = ((obj != null && obj != DBNull.Value) ? new long?(Convert.ToInt64(obj)) : ((long?)null));
				}
				result = num;
			}
			return result;
		}
		catch (Exception arg)
		{
			Log.Write($"ReadMoneyBalanceAsync bank={bankId}: {arg}");
			return null;
		}
	}

	private static async Task<long?> ReadCharacterMoneyAsync(int uuid)
	{
		if (uuid <= 0)
		{
			return null;
		}
		try
		{
			MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
			long? result;
			await using (MySqlConnection connection = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase)))
			{
				await connection.OpenAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
				long? num;
				await using (MySqlCommand cmd = new MySqlCommand("SELECT `money` FROM `characters` WHERE `uuid`=@u LIMIT 1", connection))
				{
					cmd.Parameters.AddWithValue("@u", uuid);
					object obj = await cmd.ExecuteScalarAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
					num = ((obj != null && obj != DBNull.Value) ? new long?(Convert.ToInt64(obj)) : ((long?)null));
				}
				result = num;
			}
			return result;
		}
		catch (Exception arg)
		{
			Log.Write($"ReadCharacterMoneyAsync uuid={uuid}: {arg}");
			return null;
		}
	}

	private static void PushBuyerDebitHud(ExtPlayer buyer, MarketplacePurchaseStore.PurchaseRow purchase, long? bankBalance)
	{
		if (purchase.BuyerBankId <= 0)
		{
			return;
		}
		CharacterData characterData = buyer.GetCharacterData();
		if (characterData != null)
		{
			int buyerBankId = purchase.BuyerBankId;
			long num = bankBalance ?? Bank.GetBalance(buyerBankId);
			Bank.SyncBalanceFromSqlHeld(buyerBankId, num, buyer);
			if (characterData.Bank == buyerBankId)
			{
				characterData.BankMoney = num;
				ClientEvents.client_charStore_BankMoney(buyer, num);
			}
		}
	}

	private static void PushSellerCreditHud(ExtPlayer seller, MarketplacePurchaseStore.PurchaseRow purchase, long? bankBalance, long? cashBalance)
	{
		CharacterData characterData = seller.GetCharacterData();
		if (characterData == null)
		{
			return;
		}
		if (purchase.SellerTargetType == "bank" && purchase.SellerTargetId > 0)
		{
			int sellerTargetId = purchase.SellerTargetId;
			long num = bankBalance ?? Bank.GetBalance(sellerTargetId);
			Bank.SyncBalanceFromSqlHeld(sellerTargetId, num, seller);
			if (characterData.Bank == sellerTargetId)
			{
				characterData.BankMoney = num;
				ClientEvents.client_charStore_BankMoney(seller, num);
			}
		}
		else if (cashBalance.HasValue)
		{
			EconomyRamProjection.SyncMoneyFromSqlHeld(purchase.SellerUuid, cashBalance.Value);
		}
		else
		{
			ClientEvents.client_charStore_Money(seller, characterData.Money);
		}
	}

	private static Task NotifyRefundedAsync(MarketplacePurchaseStore.PurchaseRow purchase)
	{
		return Trigger.RunOnMainThreadAsync(() =>
		{
			ExtPlayer playerByUUID = Main.GetPlayerByUUID(purchase.BuyerUuid);
			if (playerByUUID != null && Main.SafeEntityExists(playerByUUID))
			{
				Notify.Send(playerByUUID, NotifyType.Alert, NotifyPosition.BottomCenter, $"Покупка лота #{purchase.LotId} отменена, средства возвращены", 5000);
			}
		}, "NotifyRefundedAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Methods\\MarketplacePurchaseFlow.cs", 750);
	}

	public static bool IsMysqlConflict(Exception ex)
	{
		for (Exception ex2 = ex; ex2 != null; ex2 = ex2.InnerException)
		{
			if (ex2 is MySqlException ex3 && (ex3.Number == 1062 || ex3.Number == 1213 || ex3.Number == 1205))
			{
				return true;
			}
			if (IsMysqlConflictMessage(ex2.Message))
			{
				return true;
			}
		}
		return false;
	}

	public static bool IsMysqlConflictMessage(string? message)
	{
		if (string.IsNullOrEmpty(message))
		{
			return false;
		}
		if (message.IndexOf("Deadlock found", StringComparison.OrdinalIgnoreCase) < 0 && message.IndexOf("Duplicate entry", StringComparison.OrdinalIgnoreCase) < 0 && message.IndexOf("Lock wait timeout", StringComparison.OrdinalIgnoreCase) < 0 && message.IndexOf("1213", StringComparison.Ordinal) < 0 && message.IndexOf("1205", StringComparison.Ordinal) < 0)
		{
			return message.IndexOf("1062", StringComparison.Ordinal) >= 0;
		}
		return true;
	}

	private static string? Truncate(string? value)
	{
		if (string.IsNullOrEmpty(value))
		{
			return value;
		}
		if (value.Length > 120)
		{
			return value.Substring(0, 120);
		}
		return value;
	}
}
