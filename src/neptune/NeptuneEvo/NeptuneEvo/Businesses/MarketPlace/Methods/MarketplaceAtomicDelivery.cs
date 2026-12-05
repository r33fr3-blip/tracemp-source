using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using MySqlConnector;
using NeptuneEvo.Businesses.MarketPlace.Classes;
using NeptuneEvo.Businesses.MarketPlace.Enums;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.Database.Models;
using NeptuneEvo.Fractions.SupplyRequests;
using NeptuneEvo.Inventory;
using NeptuneEvo.Premium;
using NeptuneEvo.Utils;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Redage.SDK;
using Redage.SDK.Models;

namespace NeptuneEvo.Businesses.MarketPlace.Methods;

public static class MarketplaceAtomicDelivery
{
	public sealed class DeliveryPayload
	{
		public int BuyerUuid;

		public int ItemId;

		public string? ItemData;

		public int Count;

		public string DeliveryKey = "";

		public ulong? OperationId;

		public int ProfileVersion;

		public List<DeliveryStep> Steps = new List<DeliveryStep>();
	}

	public sealed class DeliveryStep
	{
		public bool IsNew;

		public int SqlId;

		public int Slot;

		public int CountDelta;

		public int NewCount;

		public string? ItemData;
	}

	public sealed class EstateDeliveryPayload
	{
		public int BuyerUuid;

		public int LotType;

		public string? PropertyData;

		public string DeliveryKey = "";

		public int ProfileVersion;
	}

	public sealed class DeliveryResult
	{
		public SetToEstateResult Status = SetToEstateResult.RetryableFailure;

		public string? FailureReason;

		public DeliveryPayload? Payload;

		public EstateDeliveryPayload? EstatePayload;

		public int ProfileVersion;

		public bool HydrateOffline;
	}

	private readonly struct EstateAvailability(SetToEstateResult status)
	{
		public readonly SetToEstateResult Status = status;
	}

	private sealed class EffectRow
	{
		public string Status = "";

		public string PayloadHash = "";

		public string? PayloadJson;
	}

	private static readonly nLog Log = new nLog("MarketPlace.AtomicDelivery");

	public const string AuctionDeliveryEffectType = "auction_delivery";

	public static async Task<string?> ValidatePurchaseLotInTxAsync(MySqlConnection connection, MySqlTransaction tx, int lotType, string? lotData, int count, int buyerUuid)
	{
		switch (lotType)
		{
		case 4:
		case 6:
			return ValidateItemLotData(lotData, count);
		case 1:
		case 2:
		case 3:
		case 7:
		{
			if (string.IsNullOrEmpty(lotData) || !int.TryParse(lotData, out var result) || result <= 0)
			{
				return "undeliverable";
			}
			if ((await VerifyEstateAvailableInTxAsync(connection, tx, (LotType)lotType, result).ConfigureAwait(continueOnCapturedContext: false)).Status != SetToEstateResult.Success)
			{
				return "undeliverable";
			}
			bool flag = lotType != 1;
			if (flag)
			{
				flag = !(await CanAcceptEstateCapacityInTxAsync(connection, tx, buyerUuid, (LotType)lotType).ConfigureAwait(continueOnCapturedContext: false));
			}
			if (flag)
			{
				return "storage_full";
			}
			return null;
		}
		default:
			return "invalid";
		}
	}

	public static string? ValidateItemLotData(string? lotData, int count)
	{
		string[] array = lotData?.Split("@@") ?? Array.Empty<string>();
		if (array.Length < 3 || !int.TryParse(array[0], out var result) || !int.TryParse(array[1], out var result2))
		{
			return "invalid";
		}
		ItemId itemId = InventoryItemRetirement.Resolve((ItemId)result);
		if (!Enum.IsDefined(typeof(ItemId), itemId) || itemId == ItemId.Debug || MaterialSupplyRules.IsCargo(itemId) || !NeptuneEvo.Chars.Repository.ItemsInfo.ContainsKey(itemId))
		{
			return "undeliverable";
		}
		if (result2 < count)
		{
			return "count";
		}
		return null;
	}

	public static bool ShouldQuarantineLot(string? reason)
	{
		switch (reason)
		{
		default:
			return reason == "undeliverable";
		case "estate_unavailable":
		case "invalid_lot_data":
		case "invalid_purchase":
		case "not_item":
		case "not_estate":
		case "missing_lot_data":
		case "invalid_item":
		case "missing_item_info":
		case "unsupported_lot_type":
			return true;
		}
	}

	public static async Task<DeliveryResult> DeliverPurchaseItemAsync(MarketplacePurchaseStore.PurchaseRow purchase)
	{
		if (purchase == null || purchase.Id == 0L)
		{
			return Permanent("invalid_purchase");
		}
		if (purchase.LotType != 4 && purchase.LotType != 6)
		{
			return Permanent("not_item");
		}
		if (string.IsNullOrEmpty(purchase.LotData))
		{
			return Permanent("missing_lot_data");
		}
		string[] array = purchase.LotData.Split("@@");
		if (array.Length < 3 || !int.TryParse(array[0], out var result))
		{
			return Permanent("invalid_lot_data");
		}
		ItemId itemId = InventoryItemRetirement.Resolve((ItemId)result);
		if (!Enum.IsDefined(typeof(ItemId), itemId) || itemId == ItemId.Debug || MaterialSupplyRules.IsCargo(itemId))
		{
			return Permanent("invalid_item");
		}
		if (!NeptuneEvo.Chars.Repository.ItemsInfo.ContainsKey(itemId))
		{
			return Permanent("missing_item_info");
		}
		string text = array[2] ?? "";
		if (itemId == ItemId.shaver && string.IsNullOrEmpty(text))
		{
			text = "75";
		}
		if (BodyArmorCatalog.IsBodyArmor(itemId))
		{
			text = BodyArmorSerial.NormalizeItemData(text, itemId);
		}
		LotType lotType = (LotType)purchase.LotType;
		if (lotType != LotType.Item && lotType != LotType.Clothes)
		{
			lotType = MarketStorageItems.ResolveItemClothesLotType(itemId);
		}
		return await DeliverInternalAsync(purchase.BuyerUuid, lotType, itemId, purchase.Count, text, purchase.PurchaseKey, purchase.Id, purchase.OperationId, requirePurchaseLease: true, "delivery_pending", 0, 0).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static async Task<DeliveryResult> DeliverAuctionItemAsync(int buyerUuid, LotType lotType, ItemId itemId, int count, string itemData, string deliveryKey, int auctionId, int settlementVersion)
	{
		if (buyerUuid <= 0 || count <= 0 || string.IsNullOrEmpty(deliveryKey) || auctionId <= 0)
		{
			return Permanent("invalid_auction");
		}
		itemId = InventoryItemRetirement.Resolve(itemId);
		if (!Enum.IsDefined(typeof(ItemId), itemId) || itemId == ItemId.Debug)
		{
			return Permanent("invalid_item");
		}
		if (!NeptuneEvo.Chars.Repository.ItemsInfo.ContainsKey(itemId))
		{
			return Permanent("missing_item_info");
		}
		if (lotType != LotType.Item && lotType != LotType.Clothes)
		{
			lotType = MarketStorageItems.ResolveItemClothesLotType(itemId);
		}
		if (itemId == ItemId.shaver && string.IsNullOrEmpty(itemData))
		{
			itemData = "75";
		}
		if (BodyArmorCatalog.IsBodyArmor(itemId))
		{
			itemData = BodyArmorSerial.NormalizeItemData(itemData ?? "", itemId);
		}
		return await DeliverInternalAsync(buyerUuid, lotType, itemId, count, itemData ?? "", deliveryKey, 0uL, null, requirePurchaseLease: false, null, auctionId, settlementVersion).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static async Task<DeliveryResult> DeliverPurchaseEstateAsync(MarketplacePurchaseStore.PurchaseRow purchase)
	{
		if (purchase == null || purchase.Id == 0L)
		{
			return Permanent("invalid_purchase");
		}
		LotType lotType = (LotType)purchase.LotType;
		if (lotType != LotType.House && lotType != LotType.Business && lotType != LotType.Atm && lotType != LotType.Vehicle)
		{
			return Permanent("not_estate");
		}
		if (string.IsNullOrEmpty(purchase.LotData) || !int.TryParse(purchase.LotData, out var result) || result <= 0)
		{
			return Permanent("invalid_lot_data");
		}
		return await DeliverEstateInternalAsync(purchase.BuyerUuid, lotType, purchase.LotData, result, purchase.PurchaseKey, purchase.Id, requirePurchaseLease: true, "delivery_pending", 0, 0).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static async Task<DeliveryResult> DeliverAuctionEstateAsync(int buyerUuid, LotType lotType, string? propertyData, string deliveryKey, int auctionId, int settlementVersion)
	{
		if (buyerUuid <= 0 || auctionId <= 0 || string.IsNullOrEmpty(deliveryKey))
		{
			return Permanent("invalid_auction");
		}
		if (lotType != LotType.House && lotType != LotType.Business && lotType != LotType.Atm && lotType != LotType.Vehicle)
		{
			return Permanent("not_estate");
		}
		if (string.IsNullOrEmpty(propertyData) || !int.TryParse(propertyData, out var result) || result <= 0)
		{
			return Permanent("invalid_lot_data");
		}
		return await DeliverEstateInternalAsync(buyerUuid, lotType, propertyData, result, deliveryKey, 0uL, requirePurchaseLease: false, null, auctionId, settlementVersion).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static async Task<DeliveryResult> DeliverEstateInternalAsync(int buyerUuid, LotType lotType, string propertyData, int propertyId, string deliveryKey, ulong purchaseId, bool requirePurchaseLease, string? purchaseStatusFrom, int auctionId, int settlementVersion)
	{
		MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
		DeliveryResult result;
		await using (MySqlConnection connection = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase)))
		{
			await connection.OpenAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			DeliveryResult deliveryResult3;
			await using (MySqlTransaction tx = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
			{
				try
				{
					DeliveryResult deliveryResult2;
					if (purchaseId != 0L)
					{
						string status;
						string owner;
						DateTime? until;
						await using (MySqlCommand lockPurchase = new MySqlCommand("SELECT `status`,`lease_owner`,`lease_until` FROM `economy_ops` WHERE `id`=@id LIMIT 1 FOR UPDATE", connection, tx))
						{
							lockPurchase.Parameters.AddWithValue("@id", purchaseId);
							DeliveryResult deliveryResult;
							await using (MySqlDataReader reader = await lockPurchase.ExecuteReaderAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
							{
								if (!(await reader.ReadAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false)))
								{
									await reader.CloseAsync().ConfigureAwait(continueOnCapturedContext: false);
									await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
									deliveryResult = Retryable();
									goto IL_06c6;
								}
								status = reader.GetString(0);
								owner = (reader.IsDBNull(1) ? null : reader.GetString(1));
								until = (reader.IsDBNull(2) ? ((DateTime?)null) : new DateTime?(reader.GetDateTime(2)));
							}
							goto end_IL_038d;
							IL_06c6:
							deliveryResult2 = deliveryResult;
							goto IL_079f;
							end_IL_038d:;
						}
						switch (status)
						{
						case "delivered":
						case "seller_credit_pending":
						case "seller_paid":
						case "completed":
							await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
							deliveryResult3 = new DeliveryResult
							{
								Status = SetToEstateResult.Success
							};
							goto end_IL_033b;
						default:
							if (purchaseStatusFrom != null && status != purchaseStatusFrom)
							{
								await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
								deliveryResult3 = Retryable();
							}
							else if (requirePurchaseLease && (!string.Equals(owner, MarketplacePurchaseStore.ProcessLeaseOwner, StringComparison.Ordinal) || !until.HasValue || until.Value <= ServerTime.NowMsk))
							{
								await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
								deliveryResult3 = Retryable();
							}
							else
							{
								EffectRow existingDelivery = await ReadEffectAsync(connection, tx, purchaseId, "delivery").ConfigureAwait(continueOnCapturedContext: false);
								(bool, string) tuple = await ReadPurchaseDeliveryAckInTxAsync(connection, tx, purchaseId).ConfigureAwait(continueOnCapturedContext: false);
								if ((existingDelivery == null || !(existingDelivery.Status == "applied")) && !tuple.Item1)
								{
									break;
								}
								string payloadJson = tuple.Item2 ?? existingDelivery?.PayloadJson;
								bool flag = existingDelivery != null && existingDelivery.Status == "applied";
								if (flag)
								{
									flag = !(await VerifyCommittedEstateEffectIdentityAsync(existingDelivery, deliveryKey, buyerUuid).ConfigureAwait(continueOnCapturedContext: false));
								}
								if (flag)
								{
									await MarkPurchaseDeadInTx(connection, tx, purchaseId, "delivery_identity_mismatch").ConfigureAwait(continueOnCapturedContext: false);
									await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
									EconomyIntegrityDiagnostics.AlertImpossible("marketplace_delivery_identity_mismatch", $"purchase={purchaseId}");
									deliveryResult3 = Permanent("delivery_identity_mismatch");
								}
								else if ((status == "delivery_pending" || status == "dead") && !(await MarketplacePurchaseStore.ForceStatusInTxAsync(connection, tx, purchaseId, "delivered", "applied_delivery_replay").ConfigureAwait(continueOnCapturedContext: false)))
								{
									await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
									deliveryResult3 = Retryable();
								}
								else
								{
									bool? delivery = true;
									string deliveryPayloadJson = payloadJson;
									bool? profilePersist = true;
									await MarketplacePurchaseStore.MarkAcksInTxAsync(connection, tx, purchaseId, null, delivery, deliveryPayloadJson, null, profilePersist).ConfigureAwait(continueOnCapturedContext: false);
									await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
									EstateDeliveryPayload applied = DecodeEstatePayload(payloadJson);
									if (applied != null)
									{
										await MarketStorageItems.HydrateCommittedEstateDeliveryAsync(buyerUuid, applied).ConfigureAwait(continueOnCapturedContext: false);
									}
									deliveryResult3 = new DeliveryResult
									{
										Status = SetToEstateResult.Success,
										EstatePayload = applied,
										ProfileVersion = (applied?.ProfileVersion ?? 0)
									};
								}
							}
							goto end_IL_033b;
						}
						goto IL_16ec;
					}
					if (auctionId <= 0)
					{
						goto IL_16ec;
					}
					(bool DeliveryApplied, string? DeliveryPayloadJson) auctionAck = await ReadAuctionDeliveryAckInTxAsync(connection, tx, auctionId).ConfigureAwait(continueOnCapturedContext: false);
					if (auctionAck.DeliveryApplied)
					{
						await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
						EstateDeliveryPayload applied = DecodeEstatePayload(auctionAck.DeliveryPayloadJson);
						if (applied != null)
						{
							if (Enum.IsDefined(typeof(LotType), applied.LotType) && MarketplaceOwnership.TryResolveKind((LotType)applied.LotType, out var replayKind) && int.TryParse(applied.PropertyData, out var replayId) && replayId > 0)
							{
								await Trigger.RunOnMainThreadAsync(() =>
								{
									MarketplaceOwnership.ProjectSet(replayKind, replayId, buyerUuid, 0);
								}, "DeliverEstateInternalAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Methods\\MarketplaceAtomicDelivery.cs", 377).ConfigureAwait(continueOnCapturedContext: false);
							}
							else if (applied.ProfileVersion > 0)
							{
								await MarketStorageItems.HydrateCommittedEstateDeliveryAsync(buyerUuid, applied).ConfigureAwait(continueOnCapturedContext: false);
							}
						}
						deliveryResult3 = new DeliveryResult
						{
							Status = SetToEstateResult.Success,
							EstatePayload = applied,
							ProfileVersion = (applied?.ProfileVersion ?? 0)
						};
					}
					else
					{
						EffectRow existingDelivery = await LockOrCreateAuctionEffectAsync(connection, tx, deliveryKey, auctionId, settlementVersion, buyerUuid).ConfigureAwait(continueOnCapturedContext: false);
						if (!(existingDelivery.Status == "applied"))
						{
							goto IL_16ec;
						}
						await MarkAuctionDeliveryAckInTxAsync(connection, tx, auctionId, deliveryKey, existingDelivery.PayloadJson).ConfigureAwait(continueOnCapturedContext: false);
						await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
						EstateDeliveryPayload applied = DecodeEstatePayload(existingDelivery.PayloadJson);
						if (applied != null)
						{
							if (Enum.IsDefined(typeof(LotType), applied.LotType) && MarketplaceOwnership.TryResolveKind((LotType)applied.LotType, out var replayKind2) && int.TryParse(applied.PropertyData, out var replayId2) && replayId2 > 0)
							{
								await Trigger.RunOnMainThreadAsync(() =>
								{
									MarketplaceOwnership.ProjectSet(replayKind2, replayId2, buyerUuid, 0);
								}, "DeliverEstateInternalAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Methods\\MarketplaceAtomicDelivery.cs", 411).ConfigureAwait(continueOnCapturedContext: false);
							}
							else if (applied.ProfileVersion > 0)
							{
								await MarketStorageItems.HydrateCommittedEstateDeliveryAsync(buyerUuid, applied).ConfigureAwait(continueOnCapturedContext: false);
							}
						}
						deliveryResult3 = new DeliveryResult
						{
							Status = SetToEstateResult.Success,
							EstatePayload = applied,
							ProfileVersion = (applied?.ProfileVersion ?? 0)
						};
					}
					goto end_IL_033b;
					IL_16ec:
					EstateAvailability estateAvailability = await VerifyEstateAvailableInTxAsync(connection, tx, lotType, propertyId).ConfigureAwait(continueOnCapturedContext: false);
					OwnershipAssetKind ownershipKind;
					MarketProfileAppendResult profile;
					EstateDeliveryPayload purchasePayload;
					if (estateAvailability.Status == SetToEstateResult.PermanentFailure)
					{
						await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
						deliveryResult3 = Permanent("estate_unavailable");
					}
					else if (estateAvailability.Status == SetToEstateResult.RetryableFailure)
					{
						await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
						deliveryResult3 = Retryable();
					}
					else if (auctionId > 0 && MarketplaceOwnership.TryResolveKind(lotType, out ownershipKind))
					{
						string owner = $"market:auction_win:{ownershipKind}:{propertyId}:{auctionId}:{settlementVersion}";
						if (!(await PropertyOwnershipStore.TryApplyInTxAsync(connection, tx, owner, ownershipKind, propertyId, 0, buyerUuid, "market_auction_win").ConfigureAwait(continueOnCapturedContext: false)))
						{
							await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
							deliveryResult3 = Permanent("ownership");
						}
						else
						{
							EstateDeliveryPayload applied = new EstateDeliveryPayload
							{
								BuyerUuid = buyerUuid,
								LotType = (int)lotType,
								PropertyData = propertyData,
								DeliveryKey = deliveryKey,
								ProfileVersion = 0
							};
							string text = JsonConvert.SerializeObject(applied);
							string payloadHash = Hash(text);
							await ApplyAuctionEffectAsync(connection, tx, auctionId, deliveryKey, payloadHash, text).ConfigureAwait(continueOnCapturedContext: false);
							await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
							await EconomyEffects.DispatchCommittedSafeAsync(owner).ConfigureAwait(continueOnCapturedContext: false);
							await Trigger.RunOnMainThreadAsync(() =>
							{
								MarketplaceOwnership.ProjectSet(ownershipKind, propertyId, buyerUuid, 0);
							}, "DeliverEstateInternalAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Methods\\MarketplaceAtomicDelivery.cs", 476).ConfigureAwait(continueOnCapturedContext: false);
							deliveryResult3 = new DeliveryResult
							{
								Status = SetToEstateResult.Success,
								EstatePayload = applied,
								ProfileVersion = 0
							};
						}
					}
					else if (!(await CanAcceptEstateCapacityInTxAsync(connection, tx, buyerUuid, lotType).ConfigureAwait(continueOnCapturedContext: false)))
					{
						await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
						deliveryResult3 = Permanent("storage_full");
					}
					else
					{
						DateTime endDate = ServerTime.NowMsk.AddDays(4.0);
						profile = await MarketProfileSql.EnsureEstateDeliveryEntryInTxAsync(connection, tx, buyerUuid, deliveryKey, lotType, propertyData, endDate).ConfigureAwait(continueOnCapturedContext: false);
						purchasePayload = new EstateDeliveryPayload
						{
							BuyerUuid = buyerUuid,
							LotType = (int)lotType,
							PropertyData = propertyData,
							DeliveryKey = deliveryKey,
							ProfileVersion = profile.StorageVersion
						};
						string purchasePayloadJson = JsonConvert.SerializeObject(purchasePayload);
						string purchasePayloadHash = Hash(purchasePayloadJson);
						if (purchaseId == 0L)
						{
							if (auctionId > 0)
							{
								await ApplyAuctionEffectAsync(connection, tx, auctionId, deliveryKey, purchasePayloadHash, purchasePayloadJson).ConfigureAwait(continueOnCapturedContext: false);
							}
							goto IL_237a;
						}
						await UpsertEffectAsync(connection, tx, purchaseId, "delivery", $"marketplace:delivery:{purchaseId}", purchasePayloadHash, purchasePayloadJson).ConfigureAwait(continueOnCapturedContext: false);
						await ApplyEffectAsync(connection, tx, purchaseId, "delivery").ConfigureAwait(continueOnCapturedContext: false);
						await UpsertEffectAsync(connection, tx, purchaseId, "profile_persist", $"marketplace:profile_persist:{purchaseId}", purchasePayloadHash, purchasePayloadJson).ConfigureAwait(continueOnCapturedContext: false);
						await ApplyEffectAsync(connection, tx, purchaseId, "profile_persist").ConfigureAwait(continueOnCapturedContext: false);
						bool? profilePersist = true;
						string deliveryPayloadJson = purchasePayloadJson;
						bool? delivery = true;
						await MarketplacePurchaseStore.MarkAcksInTxAsync(connection, tx, purchaseId, null, profilePersist, deliveryPayloadJson, null, delivery).ConfigureAwait(continueOnCapturedContext: false);
						if (await MarketplacePurchaseStore.TransitionOwnedInTxAsync(connection, tx, purchaseId, "delivery_pending", "delivered").ConfigureAwait(continueOnCapturedContext: false))
						{
							goto IL_237a;
						}
						await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
						deliveryResult3 = Retryable();
					}
					goto end_IL_033b;
					IL_237a:
					await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
					await MarketStorageItems.HydrateCommittedEstateDeliveryAsync(buyerUuid, purchasePayload).ConfigureAwait(continueOnCapturedContext: false);
					deliveryResult3 = new DeliveryResult
					{
						Status = SetToEstateResult.Success,
						EstatePayload = purchasePayload,
						ProfileVersion = profile.StorageVersion
					};
					goto end_IL_033b;
					IL_079f:
					deliveryResult3 = deliveryResult2;
					end_IL_033b:;
				}
				catch (Exception arg)
				{
					try
					{
						await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
					}
					catch
					{
					}
					Log.Write($"DeliverEstate buyer={buyerUuid}: {arg}");
					deliveryResult3 = Retryable();
				}
			}
			result = deliveryResult3;
		}
		return result;
	}

	private static async Task<EstateAvailability> VerifyEstateAvailableInTxAsync(MySqlConnection connection, MySqlTransaction tx, LotType lotType, int propertyId)
	{
		EstateAvailability estateAvailability;
		EstateAvailability result;
		if (lotType == LotType.Vehicle)
		{
			await using (MySqlCommand vehCmd = new MySqlCommand("SELECT `owner_uuid` FROM `vehicles` WHERE `auto_id`=@id LIMIT 1 FOR UPDATE", connection, tx))
			{
				vehCmd.Parameters.AddWithValue("@id", propertyId);
				await using (MySqlDataReader vehReader = await vehCmd.ExecuteReaderAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
				{
					if (!(await vehReader.ReadAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false)))
					{
						estateAvailability = new EstateAvailability(SetToEstateResult.PermanentFailure);
					}
					else
					{
						int vehOwner = Convert.ToInt32(vehReader.GetValue(0));
						await vehReader.CloseAsync().ConfigureAwait(continueOnCapturedContext: false);
						estateAvailability = ((vehOwner == 0) ? new EstateAvailability(SetToEstateResult.Success) : new EstateAvailability(SetToEstateResult.PermanentFailure));
					}
				}
				result = estateAvailability;
			}
			return result;
		}
		string text = lotType switch
		{
			LotType.House => "houses", 
			LotType.Business => "businesses", 
			LotType.Atm => "atms", 
			_ => null, 
		};
		if (text == null)
		{
			return new EstateAvailability(SetToEstateResult.PermanentFailure);
		}
		await using (MySqlCommand lockCmd = new MySqlCommand("SELECT `owner_uuid` FROM `" + text + "` WHERE `id`=@id LIMIT 1 FOR UPDATE", connection, tx))
		{
			lockCmd.Parameters.AddWithValue("@id", propertyId);
			await using (MySqlDataReader reader = await lockCmd.ExecuteReaderAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
			{
				if (!(await reader.ReadAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false)))
				{
					estateAvailability = new EstateAvailability(SetToEstateResult.PermanentFailure);
				}
				else
				{
					int owner = Convert.ToInt32(reader.GetValue(0));
					await reader.CloseAsync().ConfigureAwait(continueOnCapturedContext: false);
					estateAvailability = ((owner == 0) ? new EstateAvailability(SetToEstateResult.Success) : new EstateAvailability(SetToEstateResult.PermanentFailure));
				}
			}
			result = estateAvailability;
		}
		return result;
	}

	private static async Task<bool> CanAcceptEstateCapacityInTxAsync(MySqlConnection connection, MySqlTransaction tx, int buyerUuid, LotType lotType)
	{
		if (lotType != LotType.House && lotType != LotType.Business && lotType != LotType.Atm)
		{
			return true;
		}
		MaxSlotsSnapshot limits = NeptuneEvo.Premium.Repository.GetMaxSlotsSnapshot(buyerUuid);
		if (!limits.IsKnown)
		{
			return false;
		}
		string storageJson = null;
		await using (MySqlCommand select = new MySqlCommand("SELECT `storage` FROM `e-dev_marketplace-profiles` WHERE `uuid`=@uuid LIMIT 1 FOR UPDATE", connection, tx))
		{
			select.Parameters.AddWithValue("@uuid", buyerUuid);
			object obj = await select.ExecuteScalarAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			if (obj != null && obj != DBNull.Value)
			{
				storageJson = Convert.ToString(obj);
			}
		}
		List<StorageItem> source = (string.IsNullOrWhiteSpace(storageJson) ? new List<StorageItem>() : (JsonConvert.DeserializeObject<List<StorageItem>>(storageJson) ?? new List<StorageItem>()));
		if (lotType == LotType.House)
		{
			return Enumerable.Count(source, (StorageItem x) => x != null && x.Type == LotType.House) < limits.MaxHouse;
		}
		return Enumerable.Count(source, (StorageItem x) => x != null && (x.Type == LotType.Business || x.Type == LotType.Atm)) < limits.MaxBiz;
	}

	private static async Task<bool> VerifyCommittedEstateEffectIdentityAsync(EffectRow effect, string deliveryKey, int buyerUuid)
	{
		EstateDeliveryPayload estateDeliveryPayload = DecodeEstatePayload(effect.PayloadJson);
		if (estateDeliveryPayload == null)
		{
			return false;
		}
		return estateDeliveryPayload.BuyerUuid == buyerUuid && string.Equals(estateDeliveryPayload.DeliveryKey, deliveryKey, StringComparison.Ordinal);
	}

	private static EstateDeliveryPayload? DecodeEstatePayload(string? json)
	{
		if (string.IsNullOrWhiteSpace(json))
		{
			return null;
		}
		try
		{
			return JsonConvert.DeserializeObject<EstateDeliveryPayload>(json);
		}
		catch
		{
			return null;
		}
	}

	private static async Task<DeliveryResult> DeliverInternalAsync(int buyerUuid, LotType lotType, ItemId itemId, int count, string itemData, string deliveryKey, ulong purchaseId, ulong? operationId, bool requirePurchaseLease, string? purchaseStatusFrom, int auctionId, int settlementVersion)
	{
		string locationName = $"marketStorage_{buyerUuid}";
		int maxSlots = Manager.Config.MaxSlotsInStorage;
		MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
		DeliveryResult result;
		await using (MySqlConnection connection = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase)))
		{
			await connection.OpenAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			DeliveryResult deliveryResult3;
			await using (MySqlTransaction tx = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
			{
				try
				{
					DeliveryResult deliveryResult2;
					if (purchaseId != 0L)
					{
						string status;
						string owner;
						DateTime? until;
						await using (MySqlCommand lockPurchase = new MySqlCommand("SELECT `status`,`lease_owner`,`lease_until` FROM `economy_ops` WHERE `id`=@id LIMIT 1 FOR UPDATE", connection, tx))
						{
							lockPurchase.Parameters.AddWithValue("@id", purchaseId);
							DeliveryResult deliveryResult;
							await using (MySqlDataReader reader = await lockPurchase.ExecuteReaderAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
							{
								if (!(await reader.ReadAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false)))
								{
									await reader.CloseAsync().ConfigureAwait(continueOnCapturedContext: false);
									await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
									deliveryResult = Retryable();
									goto IL_069c;
								}
								status = reader.GetString(0);
								owner = (reader.IsDBNull(1) ? null : reader.GetString(1));
								until = (reader.IsDBNull(2) ? ((DateTime?)null) : new DateTime?(reader.GetDateTime(2)));
							}
							goto end_IL_0363;
							IL_069c:
							deliveryResult2 = deliveryResult;
							goto IL_0775;
							end_IL_0363:;
						}
						string ackDeliveryJson;
						bool? delivery;
						string deliveryPayloadJson;
						bool? profilePersist;
						DeliveryPayload appliedPayload;
						switch (status)
						{
						case "delivered":
						case "seller_credit_pending":
						case "seller_paid":
						case "completed":
							await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
							deliveryResult3 = new DeliveryResult
							{
								Status = SetToEstateResult.Success
							};
							goto end_IL_0311;
						default:
							{
								if (purchaseStatusFrom != null && status != purchaseStatusFrom)
								{
									await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
									deliveryResult3 = Retryable();
								}
								else if (requirePurchaseLease && (!string.Equals(owner, MarketplacePurchaseStore.ProcessLeaseOwner, StringComparison.Ordinal) || !until.HasValue || until.Value <= ServerTime.NowMsk))
								{
									await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
									deliveryResult3 = Retryable();
								}
								else
								{
									EffectRow existingDelivery = await ReadEffectAsync(connection, tx, purchaseId, "delivery").ConfigureAwait(continueOnCapturedContext: false);
									(bool, string) tuple = await ReadPurchaseDeliveryAckInTxAsync(connection, tx, purchaseId).ConfigureAwait(continueOnCapturedContext: false);
									if ((existingDelivery == null || !(existingDelivery.Status == "applied")) && !tuple.Item1)
									{
										break;
									}
									ackDeliveryJson = tuple.Item2 ?? existingDelivery?.PayloadJson;
									bool flag = existingDelivery != null && existingDelivery.Status == "applied";
									if (flag)
									{
										flag = !(await VerifyCommittedEffectIdentityAsync(existingDelivery, deliveryKey, buyerUuid).ConfigureAwait(continueOnCapturedContext: false));
									}
									if (flag)
									{
										await MarkPurchaseDeadInTx(connection, tx, purchaseId, "delivery_identity_mismatch").ConfigureAwait(continueOnCapturedContext: false);
										await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
										EconomyIntegrityDiagnostics.AlertImpossible("marketplace_delivery_identity_mismatch", $"purchase={purchaseId}");
										deliveryResult3 = Permanent("delivery_identity_mismatch");
									}
									else if (status == "delivery_pending" || status == "dead")
									{
										if (await MarketplacePurchaseStore.ForceStatusInTxAsync(connection, tx, purchaseId, "delivered", "applied_delivery_replay").ConfigureAwait(continueOnCapturedContext: false))
										{
											goto IL_0ef5;
										}
										await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
										deliveryResult3 = Retryable();
									}
									else
									{
										if (!(status != "delivered") || !(status != "seller_credit_pending") || !(status != "seller_paid") || !(status != "completed"))
										{
											goto IL_0ef5;
										}
										await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
										deliveryResult3 = Retryable();
									}
								}
								goto end_IL_0311;
							}
							IL_0ef5:
							delivery = true;
							deliveryPayloadJson = ackDeliveryJson;
							profilePersist = true;
							await MarketplacePurchaseStore.MarkAcksInTxAsync(connection, tx, purchaseId, null, delivery, deliveryPayloadJson, null, profilePersist).ConfigureAwait(continueOnCapturedContext: false);
							await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
							appliedPayload = DecodePayload(ackDeliveryJson);
							if (appliedPayload != null)
							{
								await MarketStorageItems.HydrateCommittedDeliveryAsync(buyerUuid, appliedPayload).ConfigureAwait(continueOnCapturedContext: false);
							}
							deliveryResult3 = new DeliveryResult
							{
								Status = SetToEstateResult.Success,
								Payload = appliedPayload,
								ProfileVersion = (appliedPayload?.ProfileVersion ?? 0)
							};
							goto end_IL_0311;
						}
						goto IL_1679;
					}
					if (auctionId <= 0)
					{
						goto IL_1679;
					}
					(bool DeliveryApplied, string? DeliveryPayloadJson) auctionAck = await ReadAuctionDeliveryAckInTxAsync(connection, tx, auctionId).ConfigureAwait(continueOnCapturedContext: false);
					if (auctionAck.DeliveryApplied)
					{
						await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
						DeliveryPayload appliedPayload = DecodePayload(auctionAck.DeliveryPayloadJson);
						if (appliedPayload != null)
						{
							await MarketStorageItems.HydrateCommittedDeliveryAsync(buyerUuid, appliedPayload).ConfigureAwait(continueOnCapturedContext: false);
						}
						deliveryResult3 = new DeliveryResult
						{
							Status = SetToEstateResult.Success,
							Payload = appliedPayload,
							ProfileVersion = (appliedPayload?.ProfileVersion ?? 0)
						};
					}
					else
					{
						EffectRow existingDelivery = await LockOrCreateAuctionEffectAsync(connection, tx, deliveryKey, auctionId, settlementVersion, buyerUuid).ConfigureAwait(continueOnCapturedContext: false);
						if (!(existingDelivery.Status == "applied"))
						{
							goto IL_1679;
						}
						if (!(await VerifyCommittedEffectIdentityAsync(existingDelivery, deliveryKey, buyerUuid).ConfigureAwait(continueOnCapturedContext: false)))
						{
							await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
							EconomyIntegrityDiagnostics.AlertImpossible("auction_delivery_identity_mismatch", $"auction={auctionId} key={deliveryKey}");
							deliveryResult3 = Permanent("delivery_identity_mismatch");
						}
						else
						{
							await MarkAuctionDeliveryAckInTxAsync(connection, tx, auctionId, deliveryKey, existingDelivery.PayloadJson).ConfigureAwait(continueOnCapturedContext: false);
							await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
							DeliveryPayload appliedPayload = DecodePayload(existingDelivery.PayloadJson);
							if (appliedPayload != null)
							{
								await MarketStorageItems.HydrateCommittedDeliveryAsync(buyerUuid, appliedPayload).ConfigureAwait(continueOnCapturedContext: false);
							}
							deliveryResult3 = new DeliveryResult
							{
								Status = SetToEstateResult.Success,
								Payload = appliedPayload,
								ProfileVersion = (appliedPayload?.ProfileVersion ?? 0)
							};
						}
					}
					goto end_IL_0311;
					IL_1679:
					List<InventorySlotSnapshot> list = await LoadSlotsForUpdateAsync(connection, tx, locationName, "marketStorage").ConfigureAwait(continueOnCapturedContext: false);
					int configuredMax = ((maxSlots < 1) ? 300 : maxSlots);
					int num = -1;
					for (int i = 0; i < list.Count; i++)
					{
						if (list[i].SlotId > num)
						{
							num = list[i].SlotId;
						}
					}
					int maxSlots2 = MarketStorageItems.ResolveOverCapacityMaxSlots(configuredMax, list.Count, num, itemId, count);
					DeliveryPayload payload;
					MarketProfileAppendResult profile;
					if (!InventorySlotPlanner.TryPlan(list, itemId, count, itemData, maxSlots2, stack: true, 0, out List<InventorySlotPlanStep> steps) || steps.Count == 0)
					{
						await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
						deliveryResult3 = Retryable();
					}
					else
					{
						payload = new DeliveryPayload
						{
							BuyerUuid = buyerUuid,
							ItemId = (int)itemId,
							ItemData = itemData,
							Count = count,
							DeliveryKey = deliveryKey,
							OperationId = operationId
						};
						using (List<InventorySlotPlanStep>.Enumerator enumerator = steps.GetEnumerator())
						{
							InventorySlotPlanStep step;
							for (; enumerator.MoveNext(); payload.Steps.Add(new DeliveryStep
							{
								IsNew = step.IsNew,
								SqlId = step.SqlId,
								Slot = step.SlotId,
								CountDelta = step.CountDelta,
								NewCount = step.NewCount,
								ItemData = step.ItemData
							}))
							{
								step = enumerator.Current;
								if (step.IsNew)
								{
									step.SqlId = await Items.InsertItemInTxAsync(connection, tx, locationName, (short)itemId, step.NewCount, step.ItemData, "marketStorage", (short)step.SlotId).ConfigureAwait(continueOnCapturedContext: false);
									continue;
								}
								if (await Items.UpdateItemCountInTxAsync(connection, tx, step.SqlId, step.NewCount).ConfigureAwait(continueOnCapturedContext: false))
								{
									continue;
								}
								await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
								deliveryResult3 = Retryable();
								goto end_IL_0311;
							}
						}
						DateTime endDate = ServerTime.NowMsk.AddDays(4.0);
						List<int> sqlIds = (from s in payload.Steps
							select s.SqlId into id
							where id > 0
							select id).Distinct().ToList();
						profile = await MarketProfileSql.EnsureDeliveryEntriesInTxAsync(connection, tx, buyerUuid, deliveryKey, lotType, sqlIds, endDate).ConfigureAwait(continueOnCapturedContext: false);
						payload.ProfileVersion = profile.StorageVersion;
						string payloadJson = JsonConvert.SerializeObject(payload);
						string payloadHash = Hash(payloadJson);
						if (purchaseId == 0L)
						{
							if (auctionId > 0)
							{
								await ApplyAuctionEffectAsync(connection, tx, auctionId, deliveryKey, payloadHash, payloadJson).ConfigureAwait(continueOnCapturedContext: false);
							}
							goto IL_2102;
						}
						await UpsertEffectAsync(connection, tx, purchaseId, "delivery", $"marketplace:delivery:{purchaseId}", payloadHash, payloadJson).ConfigureAwait(continueOnCapturedContext: false);
						await ApplyEffectAsync(connection, tx, purchaseId, "delivery").ConfigureAwait(continueOnCapturedContext: false);
						await UpsertEffectAsync(connection, tx, purchaseId, "profile_persist", $"marketplace:profile_persist:{purchaseId}", payloadHash, payloadJson).ConfigureAwait(continueOnCapturedContext: false);
						await ApplyEffectAsync(connection, tx, purchaseId, "profile_persist").ConfigureAwait(continueOnCapturedContext: false);
						bool? profilePersist = true;
						string deliveryPayloadJson = payloadJson;
						bool? delivery = true;
						await MarketplacePurchaseStore.MarkAcksInTxAsync(connection, tx, purchaseId, null, profilePersist, deliveryPayloadJson, null, delivery).ConfigureAwait(continueOnCapturedContext: false);
						if (await MarketplacePurchaseStore.TransitionOwnedInTxAsync(connection, tx, purchaseId, "delivery_pending", "delivered").ConfigureAwait(continueOnCapturedContext: false))
						{
							goto IL_2102;
						}
						await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
						deliveryResult3 = Retryable();
					}
					goto end_IL_0311;
					IL_0775:
					deliveryResult3 = deliveryResult2;
					goto end_IL_0311;
					IL_2102:
					await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
					try
					{
						await MarketStorageItems.HydrateCommittedDeliveryAsync(buyerUuid, payload).ConfigureAwait(continueOnCapturedContext: false);
					}
					catch (Exception arg)
					{
						Log.Write($"DeliverInternal hydrate buyer={buyerUuid}: {arg}");
					}
					deliveryResult3 = new DeliveryResult
					{
						Status = SetToEstateResult.Success,
						Payload = payload,
						ProfileVersion = profile.StorageVersion,
						HydrateOffline = false
					};
					end_IL_0311:;
				}
				catch (Exception arg2)
				{
					try
					{
						await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
					}
					catch
					{
					}
					Log.Write($"DeliverInternal buyer={buyerUuid}: {arg2}");
					deliveryResult3 = Retryable();
				}
			}
			result = deliveryResult3;
		}
		return result;
	}

	public static string AuctionDeliveryAssetRef(int auctionId, int settlementVersion, int winnerUuid)
	{
		return $"auction:{auctionId}:v{settlementVersion}:w{winnerUuid}";
	}

	private static async Task<EffectRow> LockOrCreateAuctionEffectAsync(MySqlConnection connection, MySqlTransaction tx, string deliveryKey, int auctionId, int settlementVersion, int winnerUuid)
	{
		string assetRef = AuctionDeliveryAssetRef(auctionId, settlementVersion, winnerUuid);
		await using (MySqlCommand insert = new MySqlCommand("INSERT INTO `economy_effects` (`op_id`,`effect_type`,`effect_key`,`payload_hash`,`payload_json`,`asset_ref`,`status`,`created_at`,`claimed_at`) VALUES (0,@et,@key,'',NULL,@ar,'claimed',@now,@now)", connection, tx))
		{
			insert.Parameters.AddWithValue("@et", "auction_delivery");
			insert.Parameters.AddWithValue("@key", deliveryKey);
			insert.Parameters.AddWithValue("@ar", assetRef);
			insert.Parameters.AddWithValue("@now", ServerTime.NowMsk);
			try
			{
				await insert.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			}
			catch (MySqlException ex) when (ex.Number == 1062)
			{
			}
		}
		string status;
		string hash;
		string json;
		string rowAssetRef;
		await using (MySqlCommand insert = new MySqlCommand("SELECT `status`,`payload_hash`,`payload_json`,`asset_ref` FROM `economy_effects` WHERE `effect_key`=@key LIMIT 1 FOR UPDATE", connection, tx))
		{
			insert.Parameters.AddWithValue("@key", deliveryKey);
			await using MySqlDataReader reader = await insert.ExecuteReaderAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			if (!(await reader.ReadAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false)))
			{
				EconomyIntegrityDiagnostics.AlertImpossible("auction_delivery_key_conflict", "key=" + deliveryKey + " asset=" + assetRef);
				throw new InvalidOperationException("auction delivery effect missing key=" + deliveryKey);
			}
			status = reader.GetString(0);
			hash = (reader.IsDBNull(1) ? "" : reader.GetString(1));
			json = (reader.IsDBNull(2) ? null : reader.GetString(2));
			rowAssetRef = (reader.IsDBNull(3) ? "" : reader.GetString(3));
		}
		if (!string.Equals(rowAssetRef, assetRef, StringComparison.Ordinal))
		{
			EconomyIntegrityDiagnostics.AlertImpossible("auction_delivery_identity_mismatch", "key=" + deliveryKey);
			throw new InvalidOperationException("auction delivery identity mismatch key=" + deliveryKey);
		}
		return new EffectRow
		{
			Status = status,
			PayloadHash = hash,
			PayloadJson = json
		};
	}

	private static async Task ApplyAuctionEffectAsync(MySqlConnection connection, MySqlTransaction tx, int auctionId, string deliveryKey, string payloadHash, string payloadJson)
	{
		await using MySqlCommand cmd = new MySqlCommand("UPDATE `economy_effects` SET `status`='applied',`payload_hash`=@hash,`payload_json`=@json,`applied_at`=@now WHERE `effect_key`=@key AND `status` IN ('claimed','applied')", connection, tx);
		cmd.Parameters.AddWithValue("@hash", payloadHash);
		cmd.Parameters.AddWithValue("@json", payloadJson);
		cmd.Parameters.AddWithValue("@now", ServerTime.NowMsk);
		cmd.Parameters.AddWithValue("@key", deliveryKey);
		if (await cmd.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false) < 1)
		{
			throw new InvalidOperationException("apply auction delivery failed key=" + deliveryKey);
		}
		await MarkAuctionDeliveryAckInTxAsync(connection, tx, auctionId, deliveryKey, payloadJson).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static async Task MarkAuctionDeliveryAckInTxAsync(MySqlConnection connection, MySqlTransaction tx, int auctionId, string deliveryKey, string? payloadJson)
	{
		string current = null;
		await using (MySqlCommand read = new MySqlCommand("SELECT `settlement_payload_json` FROM `e-dev_marketplace-auction` WHERE `id`=@id LIMIT 1 FOR UPDATE", connection, tx))
		{
			read.Parameters.AddWithValue("@id", auctionId);
			object obj = await read.ExecuteScalarAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			current = ((obj == null || obj == DBNull.Value) ? null : Convert.ToString(obj));
		}
		JObject jObject;
		try
		{
			jObject = (string.IsNullOrWhiteSpace(current) ? new JObject() : JObject.Parse(current));
		}
		catch
		{
			jObject = new JObject();
		}
		jObject["DeliveryApplied"] = true;
		jObject["DeliveryKey"] = deliveryKey;
		if (!string.IsNullOrEmpty(payloadJson))
		{
			jObject["DeliveryPayloadJson"] = payloadJson;
		}
		await using MySqlCommand update = new MySqlCommand("UPDATE `e-dev_marketplace-auction` SET `settlement_payload_json`=@pj WHERE `id`=@id", connection, tx);
		update.Parameters.AddWithValue("@pj", jObject.ToString(Formatting.None));
		update.Parameters.AddWithValue("@id", auctionId);
		await update.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static async Task<bool> HasAuctionDeliveryAckAsync(int auctionId)
	{
		if (auctionId <= 0)
		{
			return false;
		}
		using MySqlCommand cmd = new MySqlCommand("SELECT `settlement_status`,`settlement_payload_json` FROM `e-dev_marketplace-auction` WHERE `id`=@id LIMIT 1");
		cmd.Parameters.AddWithValue("@id", auctionId);
		using DataTable dataTable = await MySQL.QueryReadAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
		if (dataTable == null || dataTable.Rows.Count == 0)
		{
			return false;
		}
		if (string.Equals(Convert.ToString(dataTable.Rows[0]["settlement_status"]), "completed", StringComparison.OrdinalIgnoreCase))
		{
			return true;
		}
		string text = ((dataTable.Rows[0]["settlement_payload_json"] == DBNull.Value) ? null : Convert.ToString(dataTable.Rows[0]["settlement_payload_json"]));
		if (string.IsNullOrWhiteSpace(text))
		{
			return false;
		}
		try
		{
			return JObject.Parse(text).Value<bool?>("DeliveryApplied") == true;
		}
		catch
		{
			return false;
		}
	}

	public static async Task<bool> HasAuctionDeliveryAckInTxAsync(MySqlConnection connection, MySqlTransaction tx, int auctionId)
	{
		return (await ReadAuctionDeliveryAckInTxAsync(connection, tx, auctionId).ConfigureAwait(continueOnCapturedContext: false)).Item1;
	}

	private static async Task<(bool DeliveryApplied, string? DeliveryPayloadJson)> ReadAuctionDeliveryAckInTxAsync(MySqlConnection connection, MySqlTransaction tx, int auctionId)
	{
		if (auctionId <= 0)
		{
			return (DeliveryApplied: false, DeliveryPayloadJson: null);
		}
		(bool, string?) result;
		await using (MySqlCommand cmd = new MySqlCommand("SELECT `settlement_status`,`settlement_payload_json` FROM `e-dev_marketplace-auction` WHERE `id`=@id LIMIT 1 FOR UPDATE", connection, tx))
		{
			cmd.Parameters.AddWithValue("@id", auctionId);
			(bool, string?) tuple;
			await using (MySqlDataReader reader = await cmd.ExecuteReaderAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
			{
				if (!(await reader.ReadAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false)))
				{
					tuple = (false, null);
				}
				else
				{
					string status = (reader.IsDBNull(0) ? "" : reader.GetString(0));
					string json = (reader.IsDBNull(1) ? null : reader.GetString(1));
					await reader.DisposeAsync().ConfigureAwait(continueOnCapturedContext: false);
					string item = null;
					bool flag = false;
					if (!string.IsNullOrWhiteSpace(json))
					{
						try
						{
							JObject jObject = JObject.Parse(json);
							flag = jObject.Value<bool?>("DeliveryApplied") == true;
							item = jObject.Value<string>("DeliveryPayloadJson");
						}
						catch
						{
						}
					}
					bool item2 = flag || string.Equals(status, "completed", StringComparison.OrdinalIgnoreCase);
					tuple = (item2, item);
				}
			}
			result = tuple;
		}
		return result;
	}

	private static async Task<(bool DeliveryApplied, string? DeliveryPayloadJson)> ReadPurchaseDeliveryAckInTxAsync(MySqlConnection connection, MySqlTransaction tx, ulong purchaseId)
	{
		(bool, string?) result;
		await using (MySqlCommand cmd = new MySqlCommand("SELECT `status`,`result_json` FROM `economy_ops` WHERE `id`=@id LIMIT 1", connection, tx))
		{
			cmd.Parameters.AddWithValue("@id", purchaseId);
			(bool, string?) tuple;
			await using (MySqlDataReader reader = await cmd.ExecuteReaderAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
			{
				if (!(await reader.ReadAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false)))
				{
					tuple = (false, null);
				}
				else
				{
					string status = (reader.IsDBNull(0) ? "" : reader.GetString(0));
					string resultJson = (reader.IsDBNull(1) ? null : reader.GetString(1));
					await reader.DisposeAsync().ConfigureAwait(continueOnCapturedContext: false);
					string item = null;
					bool item2 = false;
					if (!string.IsNullOrWhiteSpace(resultJson))
					{
						try
						{
							JObject jObject = JObject.Parse(resultJson);
							item2 = jObject.Value<bool?>("DeliveryApplied") == true;
							item = jObject.Value<string>("DeliveryPayloadJson");
						}
						catch
						{
						}
					}
					switch (status)
					{
					case "delivered":
					case "seller_credit_pending":
					case "seller_paid":
					case "completed":
						item2 = true;
						break;
					}
					tuple = (item2, item);
				}
			}
			result = tuple;
		}
		return result;
	}

	private static async Task<EffectRow?> ReadEffectAsync(MySqlConnection connection, MySqlTransaction tx, ulong purchaseId, string type)
	{
		EffectRow result;
		await using (MySqlCommand cmd = new MySqlCommand("SELECT `status`,`payload_hash`,`payload_json` FROM `economy_effects` WHERE `op_id`=@pid AND `effect_type`=@type LIMIT 1", connection, tx))
		{
			cmd.Parameters.AddWithValue("@pid", purchaseId);
			cmd.Parameters.AddWithValue("@type", type);
			EffectRow effectRow;
			await using (MySqlDataReader reader = await cmd.ExecuteReaderAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
			{
				effectRow = ((await reader.ReadAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false)) ? new EffectRow
				{
					Status = reader.GetString(0),
					PayloadHash = (reader.IsDBNull(1) ? "" : reader.GetString(1)),
					PayloadJson = (reader.IsDBNull(2) ? null : reader.GetString(2))
				} : null);
			}
			result = effectRow;
		}
		return result;
	}

	private static async Task UpsertEffectAsync(MySqlConnection connection, MySqlTransaction tx, ulong purchaseId, string type, string key, string hash, string json)
	{
		await using (MySqlCommand insert = new MySqlCommand("INSERT INTO `economy_effects` (`op_id`,`effect_type`,`effect_key`,`payload_hash`,`payload_json`,`asset_ref`,`status`,`created_at`,`claimed_at`) VALUES (@pid,@type,@key,@hash,@json,@type,'claimed',@now,@now)", connection, tx))
		{
			insert.Parameters.AddWithValue("@pid", purchaseId);
			insert.Parameters.AddWithValue("@type", type);
			insert.Parameters.AddWithValue("@key", key);
			insert.Parameters.AddWithValue("@hash", hash);
			insert.Parameters.AddWithValue("@json", json);
			insert.Parameters.AddWithValue("@now", ServerTime.NowMsk);
			try
			{
				await insert.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			}
			catch (MySqlException ex) when (ex.Number == 1062)
			{
				goto end_IL_005a;
			}
			return;
			end_IL_005a:;
		}
		await using MySqlCommand select = new MySqlCommand("SELECT `payload_hash`,`effect_key`,`effect_type` FROM `economy_effects` WHERE `op_id`=@pid AND `effect_type`=@type LIMIT 1 FOR UPDATE", connection, tx);
		select.Parameters.AddWithValue("@pid", purchaseId);
		select.Parameters.AddWithValue("@type", type);
		await using MySqlDataReader reader = await select.ExecuteReaderAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
		if (!(await reader.ReadAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false)))
		{
			throw new InvalidOperationException($"effect missing after duplicate purchase={purchaseId} type={type}");
		}
		string existingHash = (reader.IsDBNull(0) ? "" : reader.GetString(0));
		string existingKey = (reader.IsDBNull(1) ? "" : reader.GetString(1));
		string existingType = (reader.IsDBNull(2) ? "" : reader.GetString(2));
		await reader.DisposeAsync().ConfigureAwait(continueOnCapturedContext: false);
		if (!string.Equals(existingHash, hash, StringComparison.Ordinal) || !string.Equals(existingKey, key, StringComparison.Ordinal) || !string.Equals(existingType, type, StringComparison.Ordinal))
		{
			EconomyIntegrityDiagnostics.AlertImpossible("marketplace_effect_payload_mismatch", $"purchase={purchaseId} type={type}");
			throw new InvalidOperationException($"effect payload mismatch purchase={purchaseId} type={type}");
		}
	}

	private static async Task ApplyEffectAsync(MySqlConnection connection, MySqlTransaction tx, ulong purchaseId, string type)
	{
		await using MySqlCommand cmd = new MySqlCommand("UPDATE `economy_effects` SET `status`='applied',`applied_at`=@now WHERE `op_id`=@pid AND `effect_type`=@type AND `status` IN ('claimed','applied')", connection, tx);
		cmd.Parameters.AddWithValue("@now", ServerTime.NowMsk);
		cmd.Parameters.AddWithValue("@pid", purchaseId);
		cmd.Parameters.AddWithValue("@type", type);
		await cmd.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static async Task<List<InventorySlotSnapshot>> LoadSlotsForUpdateAsync(MySqlConnection connection, MySqlTransaction tx, string dataId, string location)
	{
		List<ItemLedger.SlotSnap> list = await ItemLedger.LoadSlotsForUpdateAsync(connection, tx, dataId, location).ConfigureAwait(continueOnCapturedContext: false);
		List<InventorySlotSnapshot> list2 = new List<InventorySlotSnapshot>(list.Count);
		foreach (ItemLedger.SlotSnap item in list)
		{
			list2.Add(new InventorySlotSnapshot
			{
				SqlId = item.AutoId,
				ItemId = (ItemId)item.ItemId,
				Count = item.Count,
				Data = item.Data,
				SlotId = item.SlotId,
				Price = item.Price
			});
		}
		return list2;
	}

	private static Task<bool> VerifyCommittedEffectIdentityAsync(EffectRow effect, string deliveryKey, int buyerUuid)
	{
		DeliveryPayload deliveryPayload = DecodePayload(effect.PayloadJson);
		if (deliveryPayload == null || deliveryPayload.Steps == null || deliveryPayload.Steps.Count == 0)
		{
			return Task.FromResult(result: false);
		}
		if (!string.Equals(deliveryPayload.DeliveryKey, deliveryKey, StringComparison.Ordinal))
		{
			return Task.FromResult(result: false);
		}
		if (deliveryPayload.BuyerUuid != buyerUuid)
		{
			return Task.FromResult(result: false);
		}
		if (deliveryPayload.Count <= 0)
		{
			return Task.FromResult(result: false);
		}
		string b = Hash(JsonConvert.SerializeObject(deliveryPayload));
		if (!string.IsNullOrEmpty(effect.PayloadHash) && !string.Equals(effect.PayloadHash, b, StringComparison.OrdinalIgnoreCase) && !string.Equals(effect.PayloadHash, Hash(effect.PayloadJson ?? ""), StringComparison.OrdinalIgnoreCase))
		{
			return Task.FromResult(result: false);
		}
		return Task.FromResult(result: true);
	}

	private static async Task MarkPurchaseDeadInTx(MySqlConnection connection, MySqlTransaction tx, ulong purchaseId, string reason)
	{
		await using MySqlCommand cmd = new MySqlCommand("UPDATE `economy_ops` SET `status`='dead',`active_key`=NULL,`terminal_reason`=@r,`last_error`=@r,`updated_at`=@now,`completed_at`=@now,`lease_owner`=NULL,`lease_until`=NULL,`next_attempt_at`=NULL WHERE `id`=@id AND `status` NOT IN ('completed','cancelled','refunded','dead')", connection, tx);
		cmd.Parameters.AddWithValue("@r", reason);
		cmd.Parameters.AddWithValue("@now", ServerTime.NowMsk);
		cmd.Parameters.AddWithValue("@id", purchaseId);
		await cmd.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static DeliveryPayload? DecodePayload(string? json)
	{
		if (string.IsNullOrWhiteSpace(json))
		{
			return null;
		}
		try
		{
			return JsonConvert.DeserializeObject<DeliveryPayload>(json);
		}
		catch
		{
			return null;
		}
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

	private static DeliveryResult Permanent(string reason)
	{
		return new DeliveryResult
		{
			Status = SetToEstateResult.PermanentFailure,
			FailureReason = reason
		};
	}

	private static DeliveryResult Retryable()
	{
		return new DeliveryResult
		{
			Status = SetToEstateResult.RetryableFailure
		};
	}
}
