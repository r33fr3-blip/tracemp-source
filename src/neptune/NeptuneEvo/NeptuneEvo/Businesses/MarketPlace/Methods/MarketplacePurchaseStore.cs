using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using MySqlConnector;
using NeptuneEvo.Businesses.MarketPlace.Classes;
using NeptuneEvo.Core;
using NeptuneEvo.Utils;
using NeptuneEvo.Utils.Sync;
using Newtonsoft.Json;
using Redage.SDK;
using Redage.SDK.Models;

namespace NeptuneEvo.Businesses.MarketPlace.Methods;

public static class MarketplacePurchaseStore
{
	public sealed class PurchaseRow
	{
		public ulong Id;

		public ulong? OperationId;

		public string PurchaseKey = "";

		public int LotId;

		public int LotVersion;

		public int BuyerUuid;

		public int SellerUuid;

		public int BuyerBankId;

		public int? SellerBankId;

		public bool SellerIsCash;

		public string SellerTargetType = "";

		public int SellerTargetId;

		public long Amount;

		public int Count;

		public int LotType;

		public string? LotData;

		public string PayloadHash = "";

		public string PayloadJson = "";

		public string? ResultJson;

		public string Status = "reserved";

		public string? TerminalReason;

		public string? LastError;

		public uint Attempts;

		public bool DebitApplied;

		public bool DeliveryApplied;

		public string? DeliveryPayloadJson;

		public bool SellerCreditApplied;

		public bool ProfilePersistApplied;
	}

	public sealed class ReserveResult
	{
		public PurchaseRow? Purchase;

		public string? Error;
	}

	private sealed class PurchasePayload
	{
		public int LotId;

		public int LotVersion;

		public int BuyerUuid;

		public int SellerUuid;

		public int BuyerBankId;

		public long Amount;

		public int Count;

		public int LotType;

		public string? LotData;

		public string? ListingOperationKey;
	}

	private sealed class PurchaseState
	{
		public int? SellerBankId;

		public bool SellerIsCash;

		public string SellerTargetType = "";

		public int SellerTargetId;

		public bool DebitApplied;

		public bool DeliveryApplied;

		public string? DeliveryPayloadJson;

		public bool SellerCreditApplied;

		public bool ProfilePersistApplied;
	}

	public const string StatusReserved = "reserved";

	public const string StatusMoneySettled = "money_settled";

	public const string StatusDeliveryPending = "delivery_pending";

	public const string StatusDelivered = "delivered";

	public const string StatusSellerCreditPending = "seller_credit_pending";

	public const string StatusSellerPaid = "seller_paid";

	public const string StatusCompleted = "completed";

	public const string StatusRefundPending = "refund_pending";

	public const string StatusRefunded = "refunded";

	public const string StatusCancelled = "cancelled";

	public const string StatusDead = "dead";

	public const string OpDomain = "market_purchase";

	public const string OpType = "purchase";

	public const string ActiveKey = "active";

	public const string DomainSql = "`domain`='market_purchase'";

	public const string EconomicallyOpenStatusSql = "(`status` IN ('reserved','money_settled','delivery_pending','delivered','seller_credit_pending','seller_paid','refund_pending') OR (`status`='dead' AND COALESCE(JSON_EXTRACT(`result_json`,'$.DeliveryApplied'), false) = true AND COALESCE(JSON_EXTRACT(`result_json`,'$.SellerCreditApplied'), false) <> true) OR (`status`='dead' AND COALESCE(JSON_EXTRACT(`result_json`,'$.DebitApplied'), false) = true AND COALESCE(JSON_EXTRACT(`result_json`,'$.DeliveryApplied'), false) <> true))";

	private const string SelectColumns = "`id`,`op_key`,`payload_hash`,`payload_json`,`result_json`,`status`,`attempts`,`actor_uuid`,`peer_uuid`,`external_id`,`terminal_reason`,`last_error`";

	private static readonly nLog Log = new nLog("MarketPlace.PurchaseStore");

	private static readonly string LeaseOwner = $"{Environment.MachineName}:{Guid.NewGuid():N}";

	private const int LeaseSeconds = 45;

	private const int MaxAttempts = 20;

	private static readonly ConcurrentDictionary<ulong, byte> ReportedDeadPurchases = new ConcurrentDictionary<ulong, byte>();

	private static int _recoveryStarted;

	private static int _recoveryBusy;

	private const int RecoveryDrainConcurrency = 4;

	private static readonly SemaphoreSlim RecoveryDrainGate = new SemaphoreSlim(4);

	public static string ProcessLeaseOwner => LeaseOwner;

	public static void StartRecovery()
	{
		if (Interlocked.Exchange(ref _recoveryStarted, 1) != 0)
		{
			return;
		}
		Timers.Start("marketplacePurchaseRecovery", 10000, () =>
		{
			if (!Admin.IsServerStoping && Volatile.Read(in _recoveryBusy) == 0 && Trigger.SetDurabilityTask(async (CancellationToken ct) =>
			{
				try
				{
					await RecoverOnceAsync().ConfigureAwait(continueOnCapturedContext: false);
				}
				catch (Exception arg)
				{
					Log.Write($"RecoverOnceAsync: {arg}");
				}
			}, "marketplace-purchase-recovery", -1, default, 0, TaskQueueWorkPolicy.SingleFlightJoin, "StartRecovery", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Methods\\MarketplacePurchaseStore.cs", 135) != TaskQueueAdmitResult.Accepted)
			{
				Log.Write("MarketplacePurchaseStore admit rejected");
			}
		}, isnapitask: true);
	}

	public static string LotKey(int lotId)
	{
		return $"marketplace:lot:{lotId}";
	}

	public static async Task<ReserveResult> ReserveAsync(int lotId, int buyerUuid, int buyerBankId, int count)
	{
		if (lotId <= 0 || buyerUuid <= 0 || buyerBankId <= 0 || count <= 0)
		{
			return new ReserveResult
			{
				Error = "invalid"
			};
		}
		int unreadLotId = 0;
		ulong unreadPurchaseId = 0uL;
		ReserveResult result = await EconomyWriteCoordinator.RunAsync(new string[1] { LotKey(lotId) }, async () =>
		{
			MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
			ReserveResult result2;
			await using (MySqlConnection connection = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase)))
			{
				await connection.OpenAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
				ReserveResult reserveResult;
				await using (MySqlTransaction tx = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
				{
					int sellerUuid = 0;
					int lotType = 0;
					int lotVersion = 0;
					long cost = 0L;
					string lotData = null;
					string listingOperationKey = null;
					ulong? activePurchaseId = null;
					bool lotFound = false;
					await using (MySqlCommand lot = new MySqlCommand("SELECT `owner`,`type`,`data`,`cost`,`row_version`,`active_purchase_id`,`listing_operation_key` FROM `e-dev_marketplace-items` WHERE `id`=@id FOR UPDATE", connection, tx))
					{
						lot.Parameters.AddWithValue("@id", lotId);
						await using MySqlDataReader reader = await lot.ExecuteReaderAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
						lotFound = await reader.ReadAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
						if (lotFound)
						{
							sellerUuid = reader.GetInt32(0);
							lotType = reader.GetInt32(1);
							lotData = (reader.IsDBNull(2) ? null : reader.GetString(2));
							cost = reader.GetInt64(3);
							lotVersion = reader.GetInt32(4);
							activePurchaseId = (reader.IsDBNull(5) ? ((ulong?)null) : new ulong?(Convert.ToUInt64(reader.GetValue(5))));
							listingOperationKey = (reader.IsDBNull(6) ? null : reader.GetString(6));
						}
					}
					if (!lotFound)
					{
						reserveResult = new ReserveResult
						{
							Error = "not_found"
						};
					}
					else if (sellerUuid == buyerUuid)
					{
						reserveResult = new ReserveResult
						{
							Error = "own_lot"
						};
					}
					else if (cost < 0 || (cost > 0 && count > long.MaxValue / cost))
					{
						reserveResult = new ReserveResult
						{
							Error = "invalid"
						};
					}
					else
					{
						string deliverError = await MarketplaceAtomicDelivery.ValidatePurchaseLotInTxAsync(connection, tx, lotType, lotData, count, buyerUuid).ConfigureAwait(continueOnCapturedContext: false);
						ReserveResult reserveResult2;
						switch (deliverError)
						{
						case "invalid":
							if (lotType == 4 || lotType == 6)
							{
								goto case "undeliverable";
							}
							goto default;
						case "undeliverable":
						{
							await using (MySqlCommand lot = new MySqlCommand("DELETE FROM `e-dev_marketplace-items` WHERE `id`=@id AND `active_purchase_id` IS NULL", connection, tx))
							{
								lot.Parameters.AddWithValue("@id", lotId);
								await lot.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
							}
							await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
							await Trigger.RunOnMainThreadAsync(() =>
							{
								if (Manager.MarketItems.TryRemove(lotId, out MarketItem value2) && value2 != null)
								{
									Manager.ClearLotSchedule(value2.Id);
									Manager.ClearInventoryListing(value2);
									Manager.ClearLiveMarketProperty(value2.Type, value2.Data, value2.Id);
								}
							}, "ReserveAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Methods\\MarketplacePurchaseStore.cs", 217).ConfigureAwait(continueOnCapturedContext: false);
							reserveResult = new ReserveResult
							{
								Error = deliverError
							};
							break;
						}
						default:
							await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
							reserveResult = new ReserveResult
							{
								Error = deliverError
							};
							break;
						case null:
							{
								if (activePurchaseId.HasValue)
								{
									PurchaseRow active = await FindByIdInTxAsync(connection, tx, activePurchaseId.Value).ConfigureAwait(continueOnCapturedContext: false);
									await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
									reserveResult = ((active != null && active.BuyerUuid == buyerUuid && active.SellerUuid == sellerUuid && active.LotVersion == lotVersion && active.Count == count && active.Amount == checked(cost * count)) ? new ReserveResult
									{
										Purchase = active
									} : new ReserveResult
									{
										Error = "lot_busy"
									});
								}
								else
								{
									long num = checked(cost * count);
									PurchasePayload value = new PurchasePayload
									{
										LotId = lotId,
										LotVersion = lotVersion,
										BuyerUuid = buyerUuid,
										SellerUuid = sellerUuid,
										BuyerBankId = buyerBankId,
										Amount = num,
										Count = count,
										LotType = lotType,
										LotData = BuildDeliveryData(lotType, lotData, count),
										ListingOperationKey = listingOperationKey
									};
									string payloadJson = JsonConvert.SerializeObject(value);
									string text = Hash(payloadJson);
									string purchaseKey = $"mpbuy:{lotId}:v{lotVersion}:b{buyerUuid}:s{sellerUuid}:c{count}:a{num}:p{text}";
									int? sellerBankId = await ReadSellerBankAsync(connection, tx, sellerUuid).ConfigureAwait(continueOnCapturedContext: false);
									string targetType = (sellerBankId.HasValue ? "bank" : "character");
									int targetId = sellerBankId ?? sellerUuid;
									EconomyOpRow economyOpRow = await EconomyOps.EnsureInTransaction(connection, tx, purchaseKey, "market_purchase", "purchase", payloadJson, buyerUuid, sellerUuid, lotId, "reserved", "active").ConfigureAwait(continueOnCapturedContext: false);
									if (economyOpRow == null)
									{
										reserveResult = new ReserveResult
										{
											Error = "integrity"
										};
									}
									else
									{
										ulong purchaseId = economyOpRow.Id;
										if (!string.Equals(economyOpRow.Status, "reserved", StringComparison.Ordinal))
										{
											PurchaseRow active = await FindByIdInTxAsync(connection, tx, purchaseId).ConfigureAwait(continueOnCapturedContext: false);
											await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
											reserveResult = ((active != null) ? new ReserveResult
											{
												Purchase = active
											} : new ReserveResult
											{
												Error = "integrity"
											});
										}
										else
										{
											await WriteStateInTxAsync(connection, tx, purchaseId, new PurchaseState
											{
												SellerBankId = sellerBankId,
												SellerIsCash = !sellerBankId.HasValue,
												SellerTargetType = targetType,
												SellerTargetId = targetId
											}).ConfigureAwait(continueOnCapturedContext: false);
											await using (MySqlCommand lot = new MySqlCommand("UPDATE `e-dev_marketplace-items` SET `active_purchase_id`=@pid,`row_version`=`row_version`+1 WHERE `id`=@id AND `row_version`=@v AND `active_purchase_id` IS NULL", connection, tx))
											{
												lot.Parameters.AddWithValue("@pid", purchaseId);
												lot.Parameters.AddWithValue("@id", lotId);
												lot.Parameters.AddWithValue("@v", lotVersion);
												if (await lot.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false) != 1)
												{
													reserveResult2 = new ReserveResult
													{
														Error = "lot_busy"
													};
													goto IL_130a;
												}
											}
											await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
											await Trigger.RunOnMainThreadAsync(() =>
											{
												if (Manager.MarketItems.TryGetValue(lotId, out MarketItem value2) && value2 != null)
												{
													value2.ActivePurchaseId = purchaseId;
													value2.RowVersion = lotVersion + 1;
												}
											}, "ReserveAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Methods\\MarketplacePurchaseStore.cs", 308).ConfigureAwait(continueOnCapturedContext: false);
											PurchaseRow purchaseRow = await FindByIdAsync(purchaseId).ConfigureAwait(continueOnCapturedContext: false);
											if (purchaseRow == null)
											{
												unreadLotId = lotId;
												unreadPurchaseId = purchaseId;
												reserveResult = new ReserveResult
												{
													Error = "integrity"
												};
											}
											else
											{
												reserveResult = new ReserveResult
												{
													Purchase = purchaseRow
												};
											}
										}
									}
								}
								break;
							}
							IL_130a:
							reserveResult = reserveResult2;
							break;
						}
					}
				}
				result2 = reserveResult;
			}
			return result2;
		}).ConfigureAwait(continueOnCapturedContext: false);
		if (unreadPurchaseId != 0L)
		{
			await AbortUnreadReservationAsync(unreadLotId, unreadPurchaseId).ConfigureAwait(continueOnCapturedContext: false);
		}
		return result;
	}

	public static async Task AbortUnreadReservationAsync(int lotId, ulong purchaseId)
	{
		await EconomyWriteCoordinator.RunAsync(new string[1] { LotKey(lotId) }, async () =>
		{
			MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
			await using MySqlConnection connection = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase));
			await connection.OpenAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			await using MySqlTransaction tx = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			await using (MySqlCommand lot = new MySqlCommand("UPDATE `e-dev_marketplace-items` SET `active_purchase_id`=NULL,`row_version`=`row_version`+1 WHERE `id`=@id AND `active_purchase_id`=@pid", connection, tx))
			{
				lot.Parameters.AddWithValue("@id", lotId);
				lot.Parameters.AddWithValue("@pid", purchaseId);
				await lot.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			}
			await ForceStatusInTxAsync(connection, tx, purchaseId, "cancelled", "unread_reservation").ConfigureAwait(continueOnCapturedContext: false);
			await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
		}).ConfigureAwait(continueOnCapturedContext: false);
		await Trigger.RunOnMainThreadAsync(() =>
		{
			if (Manager.MarketItems.TryGetValue(lotId, out MarketItem value) && value != null && value.ActivePurchaseId == purchaseId)
			{
				value.ActivePurchaseId = null;
				value.RowVersion++;
			}
		}, "AbortUnreadReservationAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Methods\\MarketplacePurchaseStore.cs", 353).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static async Task<PurchaseRow?> FindByIdAsync(ulong id)
	{
		using MySqlCommand cmd = new MySqlCommand("SELECT `id`,`op_key`,`payload_hash`,`payload_json`,`result_json`,`status`,`attempts`,`actor_uuid`,`peer_uuid`,`external_id`,`terminal_reason`,`last_error` FROM `economy_ops` WHERE `id`=@id AND `domain`='market_purchase' LIMIT 1");
		cmd.Parameters.AddWithValue("@id", id);
		using DataTable dataTable = await MySQL.QueryReadAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
		return (dataTable == null || dataTable.Rows.Count == 0) ? null : Read(dataTable.Rows[0]);
	}

	public static async Task<List<PurchaseRow>> ListInFlightForUuidAsync(int uuid)
	{
		List<PurchaseRow> result = new List<PurchaseRow>();
		if (uuid <= 0)
		{
			return result;
		}
		using MySqlCommand cmd = new MySqlCommand("SELECT `id`,`op_key`,`payload_hash`,`payload_json`,`result_json`,`status`,`attempts`,`actor_uuid`,`peer_uuid`,`external_id`,`terminal_reason`,`last_error` FROM `economy_ops` WHERE `domain`='market_purchase' AND (`actor_uuid`=@u OR `peer_uuid`=@u) AND (`status` IN ('reserved','money_settled','delivery_pending','delivered','seller_credit_pending','seller_paid','refund_pending') OR (`status`='dead' AND COALESCE(JSON_EXTRACT(`result_json`,'$.DeliveryApplied'), false) = true AND COALESCE(JSON_EXTRACT(`result_json`,'$.SellerCreditApplied'), false) <> true) OR (`status`='dead' AND COALESCE(JSON_EXTRACT(`result_json`,'$.DebitApplied'), false) = true AND COALESCE(JSON_EXTRACT(`result_json`,'$.DeliveryApplied'), false) <> true)) ORDER BY `id` ASC");
		cmd.Parameters.AddWithValue("@u", uuid);
		using DataTable dataTable = await MySQL.QueryReadAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
		if (dataTable == null)
		{
			return result;
		}
		foreach (DataRow row in dataTable.Rows)
		{
			if (row != null)
			{
				result.Add(Read(row));
			}
		}
		return result;
	}

	public static async Task<List<(PurchaseRow Purchase, DateTime At)>> ListRecentCompletedPurchasesAsync(int days, int limit)
	{
		List<(PurchaseRow Purchase, DateTime At)> result = new List<(PurchaseRow, DateTime)>();
		if (days <= 0 || limit <= 0)
		{
			return result;
		}
		using MySqlCommand cmd = new MySqlCommand("SELECT `id`,`op_key`,`payload_hash`,`payload_json`,`result_json`,`status`,`attempts`,`actor_uuid`,`peer_uuid`,`external_id`,`terminal_reason`,`last_error`, COALESCE(`completed_at`,`updated_at`,`created_at`) AS `history_at` FROM `economy_ops` WHERE `domain`='market_purchase' AND `status` IN ('completed','seller_paid','delivered','seller_credit_pending') AND COALESCE(`completed_at`,`updated_at`,`created_at`) >= @since ORDER BY COALESCE(`completed_at`,`updated_at`,`id`) DESC LIMIT @k");
		cmd.Parameters.AddWithValue("@since", ServerTime.NowMsk.AddDays(-days));
		cmd.Parameters.AddWithValue("@k", limit);
		using DataTable dataTable = await MySQL.QueryReadAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
		if (dataTable == null)
		{
			return result;
		}
		foreach (DataRow row in dataTable.Rows)
		{
			if (row != null)
			{
				DateTime item = ((row["history_at"] == DBNull.Value) ? ServerTime.NowMsk : Convert.ToDateTime(row["history_at"]));
				result.Add((Read(row), item));
			}
		}
		return result;
	}

	public static async Task<List<(PurchaseRow Purchase, DateTime At)>> ListDeliveredForHistoryAsync(int uuid, int limit)
	{
		List<(PurchaseRow Purchase, DateTime At)> result = new List<(PurchaseRow, DateTime)>();
		if (uuid <= 0 || limit <= 0)
		{
			return result;
		}
		using MySqlCommand cmd = new MySqlCommand("SELECT `id`,`op_key`,`payload_hash`,`payload_json`,`result_json`,`status`,`attempts`,`actor_uuid`,`peer_uuid`,`external_id`,`terminal_reason`,`last_error`, COALESCE(`completed_at`,`updated_at`,`created_at`) AS `history_at` FROM `economy_ops` WHERE `domain`='market_purchase' AND `status` IN ('delivered','seller_credit_pending','seller_paid','completed') AND (`actor_uuid`=@u OR `peer_uuid`=@u) ORDER BY COALESCE(`completed_at`,`updated_at`,`created_at`) DESC, `id` DESC LIMIT @k");
		cmd.Parameters.AddWithValue("@u", uuid);
		cmd.Parameters.AddWithValue("@k", limit);
		using DataTable dataTable = await MySQL.ReadAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
		if (dataTable == null)
		{
			return result;
		}
		foreach (DataRow row in dataTable.Rows)
		{
			if (row != null)
			{
				DateTime item = ((row["history_at"] == DBNull.Value) ? ServerTime.NowMsk : Convert.ToDateTime(row["history_at"]));
				result.Add((Read(row), item));
			}
		}
		return result;
	}

	public static async Task<bool> HasInFlightForUuidAsync(int uuid)
	{
		if (uuid <= 0)
		{
			return false;
		}
		using MySqlCommand cmd = new MySqlCommand("SELECT 1 FROM `economy_ops` WHERE `domain`='market_purchase' AND (`actor_uuid`=@u OR `peer_uuid`=@u) AND (`status` IN ('reserved','money_settled','delivery_pending','delivered','seller_credit_pending','seller_paid','refund_pending') OR (`status`='dead' AND COALESCE(JSON_EXTRACT(`result_json`,'$.DeliveryApplied'), false) = true AND COALESCE(JSON_EXTRACT(`result_json`,'$.SellerCreditApplied'), false) <> true) OR (`status`='dead' AND COALESCE(JSON_EXTRACT(`result_json`,'$.DebitApplied'), false) = true AND COALESCE(JSON_EXTRACT(`result_json`,'$.DeliveryApplied'), false) <> true)) LIMIT 1");
		cmd.Parameters.AddWithValue("@u", uuid);
		using DataTable dataTable = await MySQL.QueryReadAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
		return dataTable != null && dataTable.Rows.Count > 0;
	}

	public static async Task<bool> TransitionAsync(ulong id, string fromStatus, string toStatus, string? error = null)
	{
		int num;
		switch (toStatus)
		{
		default:
			num = ((toStatus == "dead") ? 1 : 0);
			break;
		case "completed":
		case "cancelled":
		case "refunded":
			num = 1;
			break;
		}
		bool flag = (byte)num != 0;
		using MySqlCommand cmd = new MySqlCommand("UPDATE `economy_ops` SET `status`=@to,`last_error`=@e,`updated_at`=@now,`completed_at`=IF(@to='completed',@now,`completed_at`),`cancelled_at`=IF(@to IN ('cancelled','refunded'),@now,`cancelled_at`),`active_key`=IF(@terminal,NULL,`active_key`),`lease_owner`=IF(@terminal,NULL,`lease_owner`),`lease_until`=IF(@terminal,NULL,`lease_until`),`terminal_reason`=IF(@terminal AND @e IS NOT NULL,@e,`terminal_reason`),`next_attempt_at`=IF(@terminal,NULL,@now) WHERE `id`=@id AND `status`=@from AND `lease_owner`=@owner AND `lease_until`>@now");
		cmd.Parameters.AddWithValue("@to", toStatus);
		cmd.Parameters.AddWithValue("@from", fromStatus);
		cmd.Parameters.AddWithValue("@e", ((object)error) ?? ((object)DBNull.Value));
		cmd.Parameters.AddWithValue("@now", ServerTime.NowMsk);
		cmd.Parameters.AddWithValue("@id", id);
		cmd.Parameters.AddWithValue("@owner", LeaseOwner);
		cmd.Parameters.AddWithValue("@terminal", flag ? 1 : 0);
		return await MySQL.QueryAsyncAffected(cmd).ConfigureAwait(continueOnCapturedContext: false) == 1;
	}

	public static async Task<bool> TransitionOwnedInTxAsync(MySqlConnection connection, MySqlTransaction tx, ulong id, string fromStatus, string toStatus, string? error = null)
	{
		int num;
		switch (toStatus)
		{
		default:
			num = ((toStatus == "dead") ? 1 : 0);
			break;
		case "completed":
		case "cancelled":
		case "refunded":
			num = 1;
			break;
		}
		bool flag = (byte)num != 0;
		bool result;
		await using (MySqlCommand cmd = new MySqlCommand("UPDATE `economy_ops` SET `status`=@to,`last_error`=@e,`updated_at`=@now,`completed_at`=IF(@to='completed',@now,`completed_at`),`cancelled_at`=IF(@to IN ('cancelled','refunded'),@now,`cancelled_at`),`active_key`=IF(@terminal,NULL,`active_key`),`lease_owner`=IF(@terminal,NULL,`lease_owner`),`lease_until`=IF(@terminal,NULL,`lease_until`),`terminal_reason`=IF(@terminal AND @e IS NOT NULL,@e,`terminal_reason`),`next_attempt_at`=IF(@terminal,NULL,@now) WHERE `id`=@id AND `status`=@from AND `lease_owner`=@owner AND `lease_until`>@now", connection, tx))
		{
			cmd.Parameters.AddWithValue("@to", toStatus);
			cmd.Parameters.AddWithValue("@from", fromStatus);
			cmd.Parameters.AddWithValue("@e", ((object)error) ?? ((object)DBNull.Value));
			cmd.Parameters.AddWithValue("@now", ServerTime.NowMsk);
			cmd.Parameters.AddWithValue("@id", id);
			cmd.Parameters.AddWithValue("@owner", LeaseOwner);
			cmd.Parameters.AddWithValue("@terminal", flag ? 1 : 0);
			result = await cmd.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false) == 1;
		}
		return result;
	}

	public static async Task<bool> ForceStatusInTxAsync(MySqlConnection connection, MySqlTransaction tx, ulong id, string toStatus, string? error = null)
	{
		string text;
		switch (toStatus)
		{
		case "delivered":
			text = "('delivery_pending','dead')";
			break;
		case "refund_pending":
			text = "('dead')";
			break;
		case "cancelled":
			text = "('dead','reserved')";
			break;
		default:
			return false;
		}
		int num;
		switch (toStatus)
		{
		default:
			num = ((toStatus == "dead") ? 1 : 0);
			break;
		case "completed":
		case "cancelled":
		case "refunded":
			num = 1;
			break;
		}
		bool flag = (byte)num != 0;
		bool result;
		await using (MySqlCommand cmd = new MySqlCommand("UPDATE `economy_ops` SET `status`=@to,`last_error`=@e,`updated_at`=@now,`completed_at`=IF(@to='completed',COALESCE(`completed_at`,@now),`completed_at`),`cancelled_at`=IF(@to IN ('cancelled','refunded'),COALESCE(`cancelled_at`,@now),`cancelled_at`),`active_key`=IF(@terminal,NULL,COALESCE(`active_key`,@ak)),`lease_owner`=IF(@terminal,NULL,`lease_owner`),`lease_until`=IF(@terminal,NULL,`lease_until`),`terminal_reason`=IF(@terminal AND @e IS NOT NULL,@e,IF(@terminal,`terminal_reason`,@e)),`next_attempt_at`=IF(@terminal,NULL,@now) WHERE `id`=@id AND `status` IN " + text, connection, tx))
		{
			cmd.Parameters.AddWithValue("@to", toStatus);
			cmd.Parameters.AddWithValue("@e", ((object)error) ?? ((object)DBNull.Value));
			cmd.Parameters.AddWithValue("@now", ServerTime.NowMsk);
			cmd.Parameters.AddWithValue("@ak", "active");
			cmd.Parameters.AddWithValue("@id", id);
			cmd.Parameters.AddWithValue("@terminal", flag ? 1 : 0);
			result = await cmd.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false) == 1;
		}
		return result;
	}

	public static async Task<bool> UpdateSellerTargetInTxAsync(MySqlConnection connection, MySqlTransaction tx, PurchaseRow purchase, int? sellerBankId, string targetType, int targetId)
	{
		PurchaseState purchaseState = StateOf(purchase);
		purchaseState.SellerBankId = sellerBankId;
		purchaseState.SellerIsCash = !sellerBankId.HasValue;
		purchaseState.SellerTargetType = targetType;
		purchaseState.SellerTargetId = targetId;
		return await WriteStateInTxAsync(connection, tx, purchase.Id, purchaseState).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static async Task<bool> ClaimLeaseAsync(ulong id)
	{
		using MySqlCommand cmd = new MySqlCommand("UPDATE `economy_ops` SET `lease_owner`=@owner,`lease_until`=@until,`attempts`=`attempts`+1 WHERE `id`=@id AND `domain`='market_purchase' AND (`status` IN ('reserved','money_settled','delivery_pending','delivered','seller_credit_pending','seller_paid','refund_pending') OR (`status`='dead' AND COALESCE(JSON_EXTRACT(`result_json`,'$.DeliveryApplied'), false) = true AND COALESCE(JSON_EXTRACT(`result_json`,'$.SellerCreditApplied'), false) <> true) OR (`status`='dead' AND COALESCE(JSON_EXTRACT(`result_json`,'$.DebitApplied'), false) = true AND COALESCE(JSON_EXTRACT(`result_json`,'$.DeliveryApplied'), false) <> true)) AND (`lease_until` IS NULL OR `lease_until`<=@now OR `lease_owner`=@owner) AND (`next_attempt_at` IS NULL OR `next_attempt_at`<=@now)");
		cmd.Parameters.AddWithValue("@owner", LeaseOwner);
		cmd.Parameters.AddWithValue("@until", ServerTime.NowMsk.AddSeconds(45.0));
		cmd.Parameters.AddWithValue("@now", ServerTime.NowMsk);
		cmd.Parameters.AddWithValue("@id", id);
		return await MySQL.QueryAsyncAffected(cmd).ConfigureAwait(continueOnCapturedContext: false) == 1;
	}

	public static async Task<bool> TryRenewLeaseAsync(ulong id)
	{
		using MySqlCommand cmd = new MySqlCommand("UPDATE `economy_ops` SET `lease_until`=@until WHERE `id`=@id AND `lease_owner`=@owner AND `lease_until`>@now AND (`status` IN ('reserved','money_settled','delivery_pending','delivered','seller_credit_pending','seller_paid','refund_pending') OR (`status`='dead' AND COALESCE(JSON_EXTRACT(`result_json`,'$.DeliveryApplied'), false) = true AND COALESCE(JSON_EXTRACT(`result_json`,'$.SellerCreditApplied'), false) <> true) OR (`status`='dead' AND COALESCE(JSON_EXTRACT(`result_json`,'$.DebitApplied'), false) = true AND COALESCE(JSON_EXTRACT(`result_json`,'$.DeliveryApplied'), false) <> true))");
		cmd.Parameters.AddWithValue("@until", ServerTime.NowMsk.AddSeconds(45.0));
		cmd.Parameters.AddWithValue("@now", ServerTime.NowMsk);
		cmd.Parameters.AddWithValue("@id", id);
		cmd.Parameters.AddWithValue("@owner", LeaseOwner);
		return await MySQL.QueryAsyncAffected(cmd).ConfigureAwait(continueOnCapturedContext: false) == 1;
	}

	public static async Task ReleaseLeaseAsync(ulong id)
	{
		using MySqlCommand cmd = new MySqlCommand("UPDATE `economy_ops` SET `lease_owner`=NULL,`lease_until`=NULL WHERE `id`=@id AND `lease_owner`=@owner AND (`status` IN ('reserved','money_settled','delivery_pending','delivered','seller_credit_pending','seller_paid','refund_pending') OR (`status`='dead' AND COALESCE(JSON_EXTRACT(`result_json`,'$.DeliveryApplied'), false) = true AND COALESCE(JSON_EXTRACT(`result_json`,'$.SellerCreditApplied'), false) <> true) OR (`status`='dead' AND COALESCE(JSON_EXTRACT(`result_json`,'$.DebitApplied'), false) = true AND COALESCE(JSON_EXTRACT(`result_json`,'$.DeliveryApplied'), false) <> true))");
		cmd.Parameters.AddWithValue("@id", id);
		cmd.Parameters.AddWithValue("@owner", LeaseOwner);
		await MySQL.QueryAsyncAffected(cmd).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static async Task<bool> ScheduleRetryAsync(ulong id, uint attempts, string? error, bool forceRetry = false)
	{
		bool flag = forceRetry || Settlement.IsRetryableMysqlMessage(error) || MarketplacePurchaseFlow.IsMysqlConflictMessage(error);
		if (attempts >= 20 && !flag)
		{
			PurchaseRow purchaseRow = await FindByIdAsync(id).ConfigureAwait(continueOnCapturedContext: false);
			bool num = purchaseRow != null && HasDeliveryAck(purchaseRow);
			bool flag2 = purchaseRow != null && HasDebitAck(purchaseRow);
			if (!num & flag2)
			{
				using (MySqlCommand refundPending = new MySqlCommand("UPDATE `economy_ops` SET `status`='refund_pending',`terminal_reason`=@e,`last_error`=@e,`updated_at`=@now,`active_key`=COALESCE(`active_key`,@ak),`lease_owner`=NULL,`lease_until`=NULL,`next_attempt_at`=@now WHERE `id`=@id AND `domain`='market_purchase' AND `lease_owner`=@owner AND `status` NOT IN ('completed','cancelled','refunded','dead','refund_pending')"))
				{
					refundPending.Parameters.AddWithValue("@e", error ?? "dead_without_delivery");
					refundPending.Parameters.AddWithValue("@now", ServerTime.NowMsk);
					refundPending.Parameters.AddWithValue("@ak", "active");
					refundPending.Parameters.AddWithValue("@id", id);
					refundPending.Parameters.AddWithValue("@owner", LeaseOwner);
					bool flag3 = await MySQL.QueryAsyncAffected(refundPending).ConfigureAwait(continueOnCapturedContext: false) == 1;
					if (flag3)
					{
						EconomyIntegrityDiagnostics.AlertOperational("marketplace_purchase_refund_pending", string.Format("purchase={0} attempts={1} reason={2}", id, attempts, error ?? "dead_without_delivery"));
					}
					return flag3;
				}
			}
			using MySqlCommand dead = new MySqlCommand("UPDATE `economy_ops` SET `status`='dead',`active_key`=NULL,`terminal_reason`=@e,`last_error`=@e,`updated_at`=@now,`completed_at`=@now,`lease_owner`=NULL,`lease_until`=NULL,`next_attempt_at`=NULL WHERE `id`=@id AND `domain`='market_purchase' AND `lease_owner`=@owner AND `status` NOT IN ('completed','cancelled','refunded','dead')");
			dead.Parameters.AddWithValue("@e", error ?? "max_attempts");
			dead.Parameters.AddWithValue("@now", ServerTime.NowMsk);
			dead.Parameters.AddWithValue("@id", id);
			dead.Parameters.AddWithValue("@owner", LeaseOwner);
			bool flag4 = await MySQL.QueryAsyncAffected(dead).ConfigureAwait(continueOnCapturedContext: false) == 1;
			if (flag4)
			{
				EconomyIntegrityDiagnostics.AlertOperational("marketplace_purchase_dead", string.Format("purchase={0} attempts={1} reason={2}", id, attempts, error ?? "max_attempts"));
			}
			return flag4;
		}
		double num2 = Math.Min(300.0, 5.0 * Math.Pow(2.0, Math.Min(attempts, 6u)));
		if (flag)
		{
			num2 = Math.Max(num2, 2.0);
		}
		double num3 = 0.75 + ThreadSafeRandom.NextDouble() * 0.5;
		DateTime dateTime = ServerTime.NowMsk.AddSeconds(num2 * num3);
		using MySqlCommand cmd = new MySqlCommand("UPDATE `economy_ops` SET `next_attempt_at`=@next,`last_error`=@e,`updated_at`=@now,`lease_owner`=NULL,`lease_until`=NULL WHERE `id`=@id AND `lease_owner`=@owner");
		cmd.Parameters.AddWithValue("@next", dateTime);
		cmd.Parameters.AddWithValue("@e", ((object)error) ?? ((object)DBNull.Value));
		cmd.Parameters.AddWithValue("@now", ServerTime.NowMsk);
		cmd.Parameters.AddWithValue("@id", id);
		cmd.Parameters.AddWithValue("@owner", LeaseOwner);
		return await MySQL.QueryAsyncAffected(cmd).ConfigureAwait(continueOnCapturedContext: false) == 1;
	}

	public static async Task RecoverOnceAsync()
	{
		if (Interlocked.CompareExchange(ref _recoveryBusy, 1, 0) != 0)
		{
			return;
		}
		try
		{
			await ReopenRecentBurnedCompletedAsync().ConfigureAwait(continueOnCapturedContext: false);
			using MySqlCommand cmd = new MySqlCommand("SELECT `id`,`op_key`,`payload_hash`,`payload_json`,`result_json`,`status`,`attempts`,`actor_uuid`,`peer_uuid`,`external_id`,`terminal_reason`,`last_error` FROM `economy_ops` WHERE `domain`='market_purchase' AND (`status` IN ('reserved','money_settled','delivery_pending','delivered','seller_credit_pending','seller_paid','refund_pending') OR (`status`='dead' AND COALESCE(JSON_EXTRACT(`result_json`,'$.DeliveryApplied'), false) = true AND COALESCE(JSON_EXTRACT(`result_json`,'$.SellerCreditApplied'), false) <> true) OR (`status`='dead' AND COALESCE(JSON_EXTRACT(`result_json`,'$.DebitApplied'), false) = true AND COALESCE(JSON_EXTRACT(`result_json`,'$.DeliveryApplied'), false) <> true)) AND (`next_attempt_at` IS NULL OR `next_attempt_at`<=@now) AND (`lease_until` IS NULL OR `lease_until`<=@now) ORDER BY FIELD(`status`,'seller_credit_pending','delivered','seller_paid','delivery_pending','money_settled','reserved','refund_pending','dead'), `id` LIMIT 64");
			cmd.Parameters.AddWithValue("@now", ServerTime.NowMsk);
			using DataTable table = await MySQL.QueryReadAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
			if (table == null)
			{
				return;
			}
			await ReportDeadPurchasesAsync().ConfigureAwait(continueOnCapturedContext: false);
			List<Task> resumes = new List<Task>();
			foreach (DataRow row in table.Rows)
			{
				if (row != null)
				{
					PurchaseRow purchase = Read(row);
					await RecoveryDrainGate.WaitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
					resumes.Add(ResumeRecoveredAsync(purchase));
				}
			}
			if (resumes.Count > 0)
			{
				await Task.WhenAll(resumes).ConfigureAwait(continueOnCapturedContext: false);
			}
		}
		finally
		{
			Interlocked.Exchange(ref _recoveryBusy, 0);
		}
	}

	private static async Task ResumeRecoveredAsync(PurchaseRow purchase)
	{
		try
		{
			await MarketplacePurchaseFlow.ResumeAsync(purchase).ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (Exception ex)
		{
			Log.Write($"recover purchase={purchase.Id}: {ex.Message}");
		}
		finally
		{
			RecoveryDrainGate.Release();
		}
	}

	private static async Task ReopenRecentBurnedCompletedAsync()
	{
		using MySqlCommand cmd = new MySqlCommand("SELECT `id`,`op_key`,`payload_hash`,`payload_json`,`result_json`,`status`,`attempts`,`actor_uuid`,`peer_uuid`,`external_id`,`terminal_reason`,`last_error` FROM `economy_ops` WHERE `domain`='market_purchase' AND `status` IN ('completed','seller_paid') AND NOT EXISTS (SELECT 1 FROM `economy_ledger` l WHERE l.`entry_key`=CONCAT('marketplace:seller-credit:',`economy_ops`.`id`)) AND NOT EXISTS (SELECT 1 FROM `economy_effects` e WHERE e.`effect_key`=CONCAT('marketplace:seller-credit:',`economy_ops`.`id`)) ORDER BY `id` DESC LIMIT 8");
		using DataTable table = await MySQL.QueryReadAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
		if (table == null)
		{
			return;
		}
		foreach (DataRow row in table.Rows)
		{
			if (row != null)
			{
				PurchaseRow purchase = Read(row);
				try
				{
					await Settlement.TryReopenUnpaidSellerCreditAsync(purchase).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch (Exception ex)
				{
					Log.Write($"reopen burned purchase={purchase.Id}: {ex.Message}");
				}
			}
		}
	}

	public static async Task<bool> ValidateImpossibleStateAsync(PurchaseRow purchase)
	{
		using MySqlCommand cmd = new MySqlCommand("SELECT `active_purchase_id` FROM `e-dev_marketplace-items` WHERE `id`=@lot LIMIT 1");
		cmd.Parameters.AddWithValue("@lot", purchase.LotId);
		using DataTable dataTable = await MySQL.QueryReadAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
		DataRow dataRow = ((dataTable != null && dataTable.Rows.Count > 0) ? dataTable.Rows[0] : null);
		ulong num = ((dataRow == null || dataRow[0] == DBNull.Value) ? 0 : Convert.ToUInt64(dataRow[0]));
		bool flag = purchase.DeliveryApplied || purchase.Status == "delivered" || purchase.Status == "seller_credit_pending" || purchase.Status == "seller_paid" || purchase.Status == "completed";
		bool num2 = purchase.SellerCreditApplied || purchase.Status == "seller_paid" || purchase.Status == "completed";
		bool flag2 = purchase.ProfilePersistApplied | flag;
		bool result = true;
		if (purchase.Status == "reserved" && num != purchase.Id)
		{
			EconomyIntegrityDiagnostics.AlertImpossible("marketplace_reservation_without_active_purchase", $"purchase={purchase.Id} lot={purchase.LotId}");
			result = false;
		}
		if ((purchase.Status == "delivered" || purchase.Status == "seller_credit_pending" || purchase.Status == "seller_paid" || purchase.Status == "completed") && !flag)
		{
			EconomyIntegrityDiagnostics.AlertImpossible("marketplace_delivered_without_ack", $"purchase={purchase.Id} lot={purchase.LotId}");
			result = false;
		}
		if ((purchase.Status == "delivered" || purchase.Status == "seller_credit_pending" || purchase.Status == "seller_paid" || purchase.Status == "completed") && (purchase.LotType == 4 || purchase.LotType == 6) && !flag2)
		{
			EconomyIntegrityDiagnostics.AlertImpossible("marketplace_delivered_without_profile_persist", $"purchase={purchase.Id} lot={purchase.LotId}");
			result = false;
		}
		if (num2 && !flag)
		{
			EconomyIntegrityDiagnostics.AlertImpossible("marketplace_seller_paid_without_delivery", $"purchase={purchase.Id} lot={purchase.LotId}");
			result = false;
		}
		return result;
	}

	private static async Task ReportDeadPurchasesAsync()
	{
		using MySqlCommand cmd = new MySqlCommand("SELECT `id`,`external_id` FROM `economy_ops` WHERE `domain`='market_purchase' AND `status`='dead'");
		using DataTable dataTable = await MySQL.QueryReadAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
		DataRowCollection dataRowCollection = dataTable?.Rows;
		if (dataRowCollection == null)
		{
			return;
		}
		foreach (DataRow item in dataRowCollection)
		{
			if (item != null)
			{
				ulong num = Convert.ToUInt64(item["id"]);
				if (ReportedDeadPurchases.TryAdd(num, 0))
				{
					EconomyIntegrityDiagnostics.AlertOperational("marketplace_purchase_dead", string.Format("purchase={0} lot={1}", num, (item["external_id"] != DBNull.Value) ? Convert.ToInt32(item["external_id"]) : 0));
				}
			}
		}
	}

	private static string? BuildDeliveryData(int lotType, string? data, int count)
	{
		if (lotType != 4 && lotType != 6)
		{
			return data;
		}
		string[] array = data?.Split("@@") ?? Array.Empty<string>();
		if (array.Length >= 3)
		{
			return $"{array[0]}@@{count}@@{array[2]}";
		}
		return data;
	}

	private static string Hash(string value)
	{
		using SHA256 sHA = SHA256.Create();
		byte[] array = sHA.ComputeHash(Encoding.UTF8.GetBytes(value));
		StringBuilder stringBuilder = new StringBuilder(array.Length * 2);
		byte[] array2 = array;
		foreach (byte b in array2)
		{
			stringBuilder.Append(b.ToString("x2"));
		}
		return stringBuilder.ToString();
	}

	private static async Task<int?> ReadSellerBankAsync(MySqlConnection connection, MySqlTransaction tx, int sellerUuid)
	{
		int? result;
		await using (MySqlCommand cmd = new MySqlCommand("SELECT `uuid`,`bank` FROM `characters` WHERE `uuid`=@uuid LIMIT 1", connection, tx))
		{
			cmd.Parameters.AddWithValue("@uuid", sellerUuid);
			int? num;
			await using (MySqlDataReader reader = await cmd.ExecuteReaderAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
			{
				if (!(await reader.ReadAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false)))
				{
					throw new InvalidOperationException($"seller {sellerUuid} not found");
				}
				if (reader.IsDBNull(1))
				{
					num = null;
				}
				else
				{
					int num2 = Convert.ToInt32(reader.GetValue(1));
					num = ((num2 > 0) ? new int?(num2) : ((int?)null));
				}
			}
			result = num;
		}
		return result;
	}

	private static async Task<bool> WriteStateInTxAsync(MySqlConnection connection, MySqlTransaction tx, ulong id, PurchaseState state)
	{
		bool result;
		await using (MySqlCommand cmd = new MySqlCommand("UPDATE `economy_ops` SET `result_json`=@rj,`updated_at`=@now WHERE `id`=@id", connection, tx))
		{
			cmd.Parameters.AddWithValue("@rj", JsonConvert.SerializeObject(state));
			cmd.Parameters.AddWithValue("@now", ServerTime.NowMsk);
			cmd.Parameters.AddWithValue("@id", id);
			switch (await cmd.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
			{
			case 1:
				result = true;
				break;
			default:
				result = false;
				break;
			case 0:
			{
				bool flag;
				await using (MySqlCommand exists = new MySqlCommand("SELECT 1 FROM `economy_ops` WHERE `id`=@id LIMIT 1", connection, tx))
				{
					exists.Parameters.AddWithValue("@id", id);
					object obj = await exists.ExecuteScalarAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
					flag = obj != null && obj != DBNull.Value;
				}
				result = flag;
				break;
			}
			}
		}
		return result;
	}

	public static async Task<PurchaseRow?> FindByIdInTxAsync(MySqlConnection connection, MySqlTransaction tx, ulong id)
	{
		PurchaseRow result;
		await using (MySqlCommand cmd = new MySqlCommand("SELECT `id`,`op_key`,`payload_hash`,`payload_json`,`result_json`,`status`,`attempts`,`actor_uuid`,`peer_uuid`,`external_id`,`terminal_reason`,`last_error` FROM `economy_ops` WHERE `id`=@id AND `domain`='market_purchase' LIMIT 1", connection, tx))
		{
			cmd.Parameters.AddWithValue("@id", id);
			PurchaseRow purchaseRow;
			await using (MySqlDataReader reader = await cmd.ExecuteReaderAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
			{
				purchaseRow = ((await reader.ReadAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false)) ? Read(reader) : null);
			}
			result = purchaseRow;
		}
		return result;
	}

	public static async Task<PurchaseRow?> LockByIdForUpdateAsync(MySqlConnection connection, MySqlTransaction tx, ulong id)
	{
		PurchaseRow result;
		await using (MySqlCommand cmd = new MySqlCommand("SELECT `id`,`op_key`,`payload_hash`,`payload_json`,`result_json`,`status`,`attempts`,`actor_uuid`,`peer_uuid`,`external_id`,`terminal_reason`,`last_error` FROM `economy_ops` WHERE `id`=@id AND `domain`='market_purchase' LIMIT 1 FOR UPDATE", connection, tx))
		{
			cmd.Parameters.AddWithValue("@id", id);
			PurchaseRow purchaseRow;
			await using (MySqlDataReader reader = await cmd.ExecuteReaderAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
			{
				purchaseRow = ((await reader.ReadAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false)) ? Read(reader) : null);
			}
			result = purchaseRow;
		}
		return result;
	}

	public static async Task<bool> EnsureAckFlagsInTxAsync(MySqlConnection connection, MySqlTransaction tx, PurchaseRow purchase)
	{
		bool wantDebit = HasDebitAck(purchase);
		bool wantDelivery = HasDeliveryAck(purchase);
		if (wantDebit == purchase.DebitApplied && wantDelivery == purchase.DeliveryApplied)
		{
			return true;
		}
		if (!(await MarkAcksInTxAsync(connection, tx, purchase.Id, (wantDebit && !purchase.DebitApplied) ? new bool?(true) : ((bool?)null), (wantDelivery && !purchase.DeliveryApplied) ? new bool?(true) : ((bool?)null)).ConfigureAwait(continueOnCapturedContext: false)))
		{
			return false;
		}
		if (wantDebit)
		{
			purchase.DebitApplied = true;
		}
		if (wantDelivery)
		{
			purchase.DeliveryApplied = true;
		}
		return true;
	}

	public static async Task<bool> MarkAcksInTxAsync(MySqlConnection connection, MySqlTransaction tx, ulong id, bool? debit = null, bool? delivery = null, string? deliveryPayloadJson = null, bool? sellerCredit = null, bool? profilePersist = null)
	{
		PurchaseRow purchaseRow = await FindByIdInTxAsync(connection, tx, id).ConfigureAwait(continueOnCapturedContext: false);
		if (purchaseRow == null)
		{
			return false;
		}
		PurchaseState purchaseState = StateOf(purchaseRow);
		if (debit == true)
		{
			purchaseState.DebitApplied = true;
		}
		if (delivery == true)
		{
			purchaseState.DeliveryApplied = true;
		}
		if (deliveryPayloadJson != null)
		{
			purchaseState.DeliveryPayloadJson = deliveryPayloadJson;
		}
		if (sellerCredit == true)
		{
			purchaseState.SellerCreditApplied = true;
		}
		if (profilePersist == true)
		{
			purchaseState.ProfilePersistApplied = true;
		}
		return await WriteStateInTxAsync(connection, tx, id, purchaseState).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static bool HasDeliveryAck(PurchaseRow purchase)
	{
		if (!purchase.DeliveryApplied && !(purchase.Status == "delivered") && !(purchase.Status == "seller_credit_pending") && !(purchase.Status == "seller_paid"))
		{
			return purchase.Status == "completed";
		}
		return true;
	}

	public static bool HasDebitAck(PurchaseRow purchase)
	{
		if (!purchase.DebitApplied && !(purchase.Status == "money_settled") && !(purchase.Status == "delivery_pending") && !HasDeliveryAck(purchase) && !(purchase.Status == "refund_pending"))
		{
			return purchase.Status == "refunded";
		}
		return true;
	}

	private static PurchaseState StateOf(PurchaseRow purchase)
	{
		return new PurchaseState
		{
			SellerBankId = purchase.SellerBankId,
			SellerIsCash = purchase.SellerIsCash,
			SellerTargetType = purchase.SellerTargetType,
			SellerTargetId = purchase.SellerTargetId,
			DebitApplied = purchase.DebitApplied,
			DeliveryApplied = purchase.DeliveryApplied,
			DeliveryPayloadJson = purchase.DeliveryPayloadJson,
			SellerCreditApplied = purchase.SellerCreditApplied,
			ProfilePersistApplied = purchase.ProfilePersistApplied
		};
	}

	private static PurchaseRow Read(DataRow row)
	{
		return Read((string column) => row[column]);
	}

	private static PurchaseRow Read(IDataRecord row)
	{
		return Read((string column) => row[column]);
	}

	private static PurchaseRow Read(Func<string, object> value)
	{
		ulong num = Convert.ToUInt64(value("id"));
		string text = ((value("payload_json") == DBNull.Value) ? "" : (Convert.ToString(value("payload_json")) ?? ""));
		string text2 = ((value("result_json") == DBNull.Value) ? null : Convert.ToString(value("result_json")));
		PurchasePayload purchasePayload = Deserialize<PurchasePayload>(text) ?? new PurchasePayload();
		PurchaseState purchaseState = Deserialize<PurchaseState>(text2) ?? new PurchaseState();
		PurchaseRow purchaseRow = new PurchaseRow
		{
			Id = num,
			OperationId = num,
			PurchaseKey = (Convert.ToString(value("op_key")) ?? ""),
			LotId = purchasePayload.LotId,
			LotVersion = purchasePayload.LotVersion,
			BuyerUuid = purchasePayload.BuyerUuid,
			SellerUuid = purchasePayload.SellerUuid,
			BuyerBankId = purchasePayload.BuyerBankId,
			SellerBankId = purchaseState.SellerBankId,
			SellerIsCash = purchaseState.SellerIsCash,
			SellerTargetType = purchaseState.SellerTargetType,
			SellerTargetId = purchaseState.SellerTargetId,
			Amount = purchasePayload.Amount,
			Count = purchasePayload.Count,
			LotType = purchasePayload.LotType,
			LotData = purchasePayload.LotData,
			PayloadHash = (Convert.ToString(value("payload_hash")) ?? ""),
			PayloadJson = text,
			ResultJson = text2,
			Status = (Convert.ToString(value("status")) ?? "reserved"),
			TerminalReason = TryReadString(value, "terminal_reason"),
			LastError = TryReadString(value, "last_error"),
			Attempts = ((value("attempts") != DBNull.Value) ? Convert.ToUInt32(value("attempts")) : 0u),
			DebitApplied = purchaseState.DebitApplied,
			DeliveryApplied = purchaseState.DeliveryApplied,
			DeliveryPayloadJson = purchaseState.DeliveryPayloadJson,
			SellerCreditApplied = purchaseState.SellerCreditApplied,
			ProfilePersistApplied = purchaseState.ProfilePersistApplied
		};
		HydratePurchase(purchaseRow, ReadInt(value, "actor_uuid"), ReadInt(value, "peer_uuid"), ReadInt(value, "external_id"));
		return purchaseRow;
	}

	private static int ReadInt(Func<string, object> value, string column)
	{
		object obj = value(column);
		if (obj == null || obj == DBNull.Value)
		{
			return 0;
		}
		return Convert.ToInt32(obj);
	}

	private static string? TryReadString(Func<string, object> value, string column)
	{
		try
		{
			object obj = value(column);
			if (obj == null || obj == DBNull.Value)
			{
				return null;
			}
			string text = Convert.ToString(obj);
			return string.IsNullOrEmpty(text) ? null : text;
		}
		catch
		{
			return null;
		}
	}

	private static void HydratePurchase(PurchaseRow row, int actorUuid, int peerUuid, int externalId)
	{
		if (row.LotId <= 0 && externalId > 0)
		{
			row.LotId = externalId;
		}
		if (row.BuyerUuid <= 0 && actorUuid > 0)
		{
			row.BuyerUuid = actorUuid;
		}
		if (row.SellerUuid <= 0 && peerUuid > 0)
		{
			row.SellerUuid = peerUuid;
		}
		if (TryParsePurchaseKey(row.PurchaseKey, out var lotId, out var lotVersion, out var buyerUuid, out var sellerUuid, out var count, out var amount))
		{
			if (row.LotId <= 0)
			{
				row.LotId = lotId;
			}
			if (row.LotVersion <= 0)
			{
				row.LotVersion = lotVersion;
			}
			if (row.BuyerUuid <= 0)
			{
				row.BuyerUuid = buyerUuid;
			}
			if (row.SellerUuid <= 0)
			{
				row.SellerUuid = sellerUuid;
			}
			if (row.Count <= 0)
			{
				row.Count = count;
			}
			if (row.Amount <= 0)
			{
				row.Amount = amount;
			}
		}
	}

	private static bool TryParsePurchaseKey(string key, out int lotId, out int lotVersion, out int buyerUuid, out int sellerUuid, out int count, out long amount)
	{
		lotId = 0;
		lotVersion = 0;
		buyerUuid = 0;
		sellerUuid = 0;
		count = 0;
		amount = 0L;
		if (string.IsNullOrEmpty(key))
		{
			return false;
		}
		string[] array = key.Split(':');
		if (array.Length < 7 || array[0] != "mpbuy")
		{
			return false;
		}
		if (!int.TryParse(array[1], out lotId) || lotId <= 0)
		{
			return false;
		}
		if (array[2].Length < 2 || array[2][0] != 'v' || !int.TryParse(array[2].Substring(1), out lotVersion))
		{
			return false;
		}
		if (array[3].Length < 2 || array[3][0] != 'b' || !int.TryParse(array[3].Substring(1), out buyerUuid) || buyerUuid <= 0)
		{
			return false;
		}
		if (array[4].Length < 2 || array[4][0] != 's' || !int.TryParse(array[4].Substring(1), out sellerUuid) || sellerUuid <= 0)
		{
			return false;
		}
		if (array[5].Length < 2 || array[5][0] != 'c' || !int.TryParse(array[5].Substring(1), out count) || count <= 0)
		{
			return false;
		}
		if (array[6].Length < 2 || array[6][0] != 'a' || !long.TryParse(array[6].Substring(1), out amount) || amount < 0)
		{
			return false;
		}
		return true;
	}

	private static T? Deserialize<T>(string? json) where T : class
	{
		if (string.IsNullOrWhiteSpace(json))
		{
			return null;
		}
		try
		{
			return JsonConvert.DeserializeObject<T>(json);
		}
		catch
		{
			return null;
		}
	}
}
