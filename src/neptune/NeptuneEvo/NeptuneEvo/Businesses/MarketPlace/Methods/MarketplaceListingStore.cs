using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Runtime.ExceptionServices;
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
using NeptuneEvo.Fractions.SupplyRequests;
using NeptuneEvo.Inventory;
using NeptuneEvo.MoneySystem;
using NeptuneEvo.Utils;
using NeptuneEvo.Utils.Sync;
using NeptuneEvo.VehicleData.Models;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Redage.SDK;
using Redage.SDK.Models;

namespace NeptuneEvo.Businesses.MarketPlace.Methods;

public static class MarketplaceListingStore
{
	public enum ListingFailKind
	{
		None,
		NoBank,
		InsufficientFunds,
		OwnerMismatch,
		AlreadyListed,
		ClaimRejected,
		Unavailable,
		CommitFailed
	}

	public sealed class EstateCreateResult
	{
		public bool Ok;

		public int LotId;

		public string OperationKey = "";

		public string ListingKind = "";

		public string LotPayloadJson = "";

		public int ProfileVersion;

		public bool AlreadyDone;

		public bool BlockedByAuction;

		public ListingFailKind FailKind;

		public long FeeAmount;

		public long BankBalance;

		public List<ItemLedger.MutationSnap> ProjectionSnaps = new List<ItemLedger.MutationSnap>();
	}

	public sealed class ItemHoldStep
	{
		public int SqlId;

		public short Slot;

		public int Take;

		public int SlotCount;
	}

	public sealed class LotPayload
	{
		public int Type;

		public string Data = "";

		public long Cost;

		public string CreateDate = "";

		public string EndDate = "";

		public string Comment = "";

		public List<string> Photos = new List<string>();

		public int Owner;

		public List<int> Views = new List<int>();

		public List<int> Favourites = new List<int>();
	}

	private enum ClaimOutcome
	{
		Rejected,
		AlreadyDone,
		Claimed
	}

	private sealed class ListingClaim
	{
		public string OperationKey = "";

		public string ListingKind = "";

		public string? PropertyType;

		public int? PropertyId;

		public int SellerUuid;

		public long FeeAmount;

		public string? FeeDebitKey;

		public LotPayload Payload = new LotPayload();

		public string LotPayloadJson = "";

		public string PayloadHash = "";

		public string? ActionTokenHash;

		public string OutboxActionKey = "";
	}

	private sealed class ListingMeta
	{
		[JsonProperty("listing_kind")]
		public string ListingKind = "";

		[JsonProperty("property_type")]
		public string? PropertyType;

		[JsonProperty("property_id")]
		public int? PropertyId;

		[JsonProperty("seller_uuid")]
		public int SellerUuid;

		[JsonProperty("fee_amount")]
		public long FeeAmount;

		[JsonProperty("fee_debit_key")]
		public string? FeeDebitKey;

		[JsonProperty("action_token_hash")]
		public string? ActionTokenHash;

		[JsonProperty("outbox_action_key")]
		public string OutboxActionKey = "";

		[JsonProperty("lot_id")]
		public int LotId;

		[JsonProperty("item_effects_json")]
		public string? ItemEffectsJson;
	}

	public sealed class LotMutation
	{
		public long? Cost;

		public string? Comment;

		public List<string>? Photos;

		public string? Data;

		public int? AddHours;
	}

	public sealed class LotMutationResult
	{
		public bool Ok;

		public bool AlreadyDone;

		public int RowVersion;

		public LotLifecycleFail Fail;

		public int CurrentRowVersion = -1;

		public string OperationKey = "";

		public string LotPayloadJson = "";
	}

	public enum LotLifecycleFail : byte
	{
		None,
		NotFound,
		Busy,
		VersionConflict,
		WrongOwner,
		InvalidType,
		ClaimRejected,
		InsufficientFunds,
		DeleteConflict,
		OwnershipConflict
	}

	public sealed class LotLifecycleResult
	{
		public bool Ok;

		public bool AlreadyDone;

		public LotLifecycleFail Fail;

		public int CurrentRowVersion = -1;

		public string OperationKey = "";

		public string LotPayloadJson = "";

		public bool RestoreToStorage;
	}

	public const string StatusPending = "pending";

	public const string StatusCommitted = "committed";

	public const string StatusProjected = "projected";

	public const string StatusCompleted = "completed";

	public const string OpDomain = "market_listing";

	public const string OutboxPrefix = "marketplace:project_listing:";

	public const string MutationOutboxPrefix = "marketplace:project_lot_mutation:";

	public const string LifecycleOutboxPrefix = "marketplace:project_lot_lifecycle:";

	public const string LotSeqGate = "marketplace:lotseq";

	public const string MutationEdit = "edit";

	public const string MutationProlong = "prolong";

	public const string MutationDelete = "delete";

	public const string MutationExpire = "expire";

	public const string KindItem = "item";

	public const string KindClothes = "clothes";

	public const string KindVehicle = "vehicle";

	public const string ItemLocation = "marketStorage";

	private static readonly nLog Log = new nLog("MarketPlace.ListingStore");

	private static int _started;

	public static void Start()
	{
		if (Interlocked.Exchange(ref _started, 1) == 0)
		{
			EconomyEffects.Register("marketplace:project_listing:", HandleProjectOutboxAsync);
			EconomyEffects.Register("marketplace:project_lot_mutation:", HandleProjectMutationOutboxAsync);
			EconomyEffects.Register("marketplace:project_lot_lifecycle:", HandleProjectLifecycleOutboxAsync);
		}
	}

	public static string MakeCreateOperationKey(OwnershipAssetKind kind, int propertyId, int sellerUuid, string lotPayloadHash, int generation)
	{
		return $"market:create:{kind}:{propertyId}:{sellerUuid}:l{lotPayloadHash}:g{generation}";
	}

	public static string MakeListOperationKey(OwnershipAssetKind kind, int propertyId, int sellerUuid, string lotPayloadHash, int generation)
	{
		return $"market:list:{kind}:{propertyId}:{sellerUuid}:l{lotPayloadHash}:g{generation}";
	}

	public static string MakeFeeDebitKey(OwnershipAssetKind kind, int propertyId, int sellerUuid, string lotPayloadHash, int generation)
	{
		return $"market:list:fee:{kind}:{propertyId}:{sellerUuid}:l{lotPayloadHash}:g{generation}";
	}

	public static string MakeItemCreateOperationKey(string listingKind, int sellerUuid, int itemId, int count, string planHash, string lotPayloadHash, int generation)
	{
		return $"market:create:{listingKind}:{itemId}:{sellerUuid}:c{count}:p{planHash}:l{lotPayloadHash}:g{generation}";
	}

	public static string MakeVehicleCreateOperationKey(int vehicleId, int sellerUuid, string lotPayloadHash, int generation)
	{
		return string.Format("market:create:{0}:{1}:{2}:l{3}:g{4}", "vehicle", vehicleId, sellerUuid, lotPayloadHash, generation);
	}

	public static string MakeStorageCreateOperationKey(string listingKind, string propertyData, int sellerUuid, string lotPayloadHash, int generation)
	{
		return $"market:create:storage:{listingKind}:{propertyData}:{sellerUuid}:l{lotPayloadHash}:g{generation}";
	}

	public static string? ResolveListingKind(LotType lotType)
	{
		return lotType switch
		{
			LotType.Item => "item", 
			LotType.Clothes => "clothes", 
			LotType.Vehicle => "vehicle", 
			LotType.House => "house", 
			LotType.Business => "business", 
			LotType.Atm => "atm", 
			LotType.Service => "service", 
			_ => null, 
		};
	}

	private static bool TryLotTypeFromOwnershipKind(OwnershipAssetKind kind, out LotType lotType)
	{
		switch (kind)
		{
		case OwnershipAssetKind.house:
			lotType = LotType.House;
			return true;
		case OwnershipAssetKind.business:
			lotType = LotType.Business;
			return true;
		case OwnershipAssetKind.atm:
			lotType = LotType.Atm;
			return true;
		case OwnershipAssetKind.vehicle:
			lotType = LotType.Vehicle;
			return true;
		default:
			lotType = LotType.None;
			return false;
		}
	}

	public static string MakeFeeDebitKey(string operationKey)
	{
		return "market:list:fee:" + operationKey;
	}

	public static string MakeItemEffectKey(string operationKey)
	{
		return operationKey + ":items";
	}

	public static string SerializeLotPayload(LotPayload payload)
	{
		return JsonConvert.SerializeObject(payload);
	}

	public static async Task<int> ReadListingGenerationAsync(string listingKind, int subjectId, int sellerUuid)
	{
		if (string.IsNullOrEmpty(listingKind) || subjectId <= 0 || sellerUuid <= 0)
		{
			return 0;
		}
		using MySqlCommand cmd = new MySqlCommand("SELECT COUNT(*) FROM `economy_ops` WHERE `domain`=@dm AND `op_type`=@lk AND `external_id`=@pid AND `actor_uuid`=@su");
		cmd.Parameters.AddWithValue("@dm", "market_listing");
		cmd.Parameters.AddWithValue("@lk", listingKind);
		cmd.Parameters.AddWithValue("@pid", subjectId);
		cmd.Parameters.AddWithValue("@su", sellerUuid);
		using DataTable dataTable = await MySQL.QueryReadAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
		return (dataTable != null && dataTable.Rows.Count != 0) ? Convert.ToInt32(dataTable.Rows[0][0]) : 0;
	}

	private static ListingClaim BuildClaim(string operationKey, string listingKind, string? propertyType, int? propertyId, int sellerUuid, long feeAmount, string? feeDebitKey, LotPayload payload, string? actionTokenHash = null, string? outboxPrefix = null)
	{
		string text = SerializeLotPayload(payload);
		return new ListingClaim
		{
			ActionTokenHash = actionTokenHash,
			OperationKey = operationKey,
			ListingKind = listingKind,
			PropertyType = propertyType,
			PropertyId = propertyId,
			SellerUuid = sellerUuid,
			FeeAmount = feeAmount,
			FeeDebitKey = feeDebitKey,
			Payload = payload,
			LotPayloadJson = text,
			PayloadHash = EconomyOps.HashPayload(text),
			OutboxActionKey = (outboxPrefix ?? "marketplace:project_listing:") + operationKey
		};
	}

	private static ListingMeta MetaOf(ListingClaim claim)
	{
		return new ListingMeta
		{
			ListingKind = claim.ListingKind,
			PropertyType = claim.PropertyType,
			PropertyId = claim.PropertyId,
			SellerUuid = claim.SellerUuid,
			FeeAmount = claim.FeeAmount,
			FeeDebitKey = claim.FeeDebitKey,
			ActionTokenHash = claim.ActionTokenHash,
			OutboxActionKey = claim.OutboxActionKey
		};
	}

	private static ListingMeta? ParseMeta(string? resultJson)
	{
		if (string.IsNullOrWhiteSpace(resultJson))
		{
			return null;
		}
		try
		{
			return JsonConvert.DeserializeObject<ListingMeta>(resultJson);
		}
		catch
		{
			return null;
		}
	}

	private static bool MetaMatches(ListingMeta stored, ListingClaim claim)
	{
		if (stored.FeeAmount == claim.FeeAmount && string.Equals(stored.FeeDebitKey ?? "", claim.FeeDebitKey ?? "", StringComparison.Ordinal) && stored.SellerUuid == claim.SellerUuid && string.Equals(stored.ListingKind, claim.ListingKind, StringComparison.Ordinal))
		{
			return stored.PropertyId == claim.PropertyId;
		}
		return false;
	}

	private static async Task WriteMetaInTxAsync(MySqlConnection connection, MySqlTransaction tx, string operationKey, ListingMeta meta)
	{
		await using MySqlCommand cmd = new MySqlCommand("UPDATE `economy_ops` SET `result_json`=@rj, `updated_at`=@now WHERE `op_key`=@k", connection, tx);
		cmd.Parameters.AddWithValue("@rj", JsonConvert.SerializeObject(meta));
		cmd.Parameters.AddWithValue("@now", ServerTime.NowMsk);
		cmd.Parameters.AddWithValue("@k", operationKey);
		await cmd.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static async Task StoreLotIdInTxAsync(MySqlConnection connection, MySqlTransaction tx, string operationKey, int lotId, bool promote)
	{
		EconomyOpRow economyOpRow = await EconomyOps.ReadByKeyForUpdateAsync(connection, tx, operationKey).ConfigureAwait(continueOnCapturedContext: false);
		if (economyOpRow == null)
		{
			return;
		}
		ListingMeta listingMeta = ParseMeta(economyOpRow.ResultJson) ?? new ListingMeta();
		if (listingMeta.LotId == lotId && (!promote || !(economyOpRow.Status == "pending")))
		{
			return;
		}
		listingMeta.LotId = lotId;
		DateTime nowMsk = ServerTime.NowMsk;
		await using MySqlCommand cmd = new MySqlCommand("UPDATE `economy_ops` SET `result_json`=@rj, `updated_at`=@now" + (promote ? ", `status`=IF(`status`='pending','committed',`status`), `committed_at`=IFNULL(`committed_at`,@now)" : "") + " WHERE `op_key`=@k", connection, tx);
		cmd.Parameters.AddWithValue("@rj", JsonConvert.SerializeObject(listingMeta));
		cmd.Parameters.AddWithValue("@now", nowMsk);
		cmd.Parameters.AddWithValue("@k", operationKey);
		await cmd.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static async Task<string?> ReadLatestListingOperationKeyAsync(string listingKind, int propertyId, int sellerUuid)
	{
		if (string.IsNullOrEmpty(listingKind) || propertyId <= 0 || sellerUuid <= 0)
		{
			return null;
		}
		using MySqlCommand cmd = new MySqlCommand("SELECT `listing_operation_key` FROM `e-dev_marketplace-items` WHERE `owner`=@su AND `data`=@d AND `listing_operation_key` IS NOT NULL AND `listing_operation_key`<>'' ORDER BY `id` DESC LIMIT 1");
		cmd.Parameters.AddWithValue("@su", sellerUuid);
		cmd.Parameters.AddWithValue("@d", propertyId.ToString());
		using DataTable dataTable = await MySQL.QueryReadAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
		if (dataTable == null || dataTable.Rows.Count == 0)
		{
			return null;
		}
		return Convert.ToString(dataTable.Rows[0][0]);
	}

	private static async Task<(string Status, string? PayloadJson, ListingMeta? Meta)> ReadListingAsync(string operationKey)
	{
		using MySqlCommand cmd = new MySqlCommand("SELECT `status`,`payload_json`,`result_json` FROM `economy_ops` WHERE `op_key`=@k AND `domain`=@dm LIMIT 1");
		cmd.Parameters.AddWithValue("@k", operationKey);
		cmd.Parameters.AddWithValue("@dm", "market_listing");
		using DataTable dataTable = await MySQL.QueryReadAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
		if (dataTable == null || dataTable.Rows.Count == 0)
		{
			return (Status: "", PayloadJson: null, Meta: null);
		}
		DataRow dataRow = dataTable.Rows[0];
		return (Status: Convert.ToString(dataRow["status"]) ?? "", PayloadJson: (dataRow["payload_json"] == DBNull.Value) ? null : Convert.ToString(dataRow["payload_json"]), Meta: ParseMeta((dataRow["result_json"] == DBNull.Value) ? null : Convert.ToString(dataRow["result_json"])));
	}

	private static async Task<(ClaimOutcome Outcome, EstateCreateResult Done)> ClaimListingInTxAsync(MySqlConnection connection, MySqlTransaction tx, ListingClaim claim)
	{
		EconomyOpRow row = await EconomyOps.EnsureInTransaction(connection, tx, claim.OperationKey, "market_listing", claim.ListingKind, claim.LotPayloadJson, claim.SellerUuid, 0, claim.PropertyId).ConfigureAwait(continueOnCapturedContext: false);
		if (row == null)
		{
			return (Outcome: ClaimOutcome.Rejected, Done: new EstateCreateResult());
		}
		ListingMeta meta = ParseMeta(row.ResultJson);
		if (meta == null)
		{
			meta = MetaOf(claim);
			await WriteMetaInTxAsync(connection, tx, claim.OperationKey, meta).ConfigureAwait(continueOnCapturedContext: false);
		}
		else if (!MetaMatches(meta, claim))
		{
			return (Outcome: ClaimOutcome.Rejected, Done: new EstateCreateResult());
		}
		if (row.Status == "committed" || row.Status == "projected" || row.Status == "completed")
		{
			return (Outcome: ClaimOutcome.AlreadyDone, Done: new EstateCreateResult
			{
				Ok = true,
				LotId = meta.LotId,
				OperationKey = claim.OperationKey,
				ListingKind = claim.ListingKind,
				LotPayloadJson = (row.PayloadJson ?? ""),
				AlreadyDone = true
			});
		}
		return (Outcome: ClaimOutcome.Claimed, Done: new EstateCreateResult());
	}

	private static async Task<int> EnsureLotInTxAsync(MySqlConnection connection, MySqlTransaction tx, string operationKey, LotPayload lotPayload)
	{
		MySqlCommand existingLot = new MySqlCommand("SELECT `id` FROM `e-dev_marketplace-items` WHERE `listing_operation_key`=@k LIMIT 1", connection, tx);
		object obj = null;
		int num = 0;
		int result = default;
		try
		{
			existingLot.Parameters.AddWithValue("@k", operationKey);
			object obj2 = await existingLot.ExecuteScalarAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			if (obj2 != null && obj2 != DBNull.Value)
			{
				result = Convert.ToInt32(obj2);
				num = 1;
			}
		}
		catch (Exception obj3)
		{
			obj = obj3;
		}
		if (existingLot != null)
		{
			await existingLot.DisposeAsync();
		}
		object obj4 = obj;
		if (obj4 != null)
		{
			ExceptionDispatchInfo.Capture((Exception)obj4).Throw();
		}
		if (num == 1)
		{
			return result;
		}
		int lotId;
		await using (MySqlCommand existingLot2 = new MySqlCommand("SELECT COALESCE(MAX(`id`),0) FROM `e-dev_marketplace-items`", connection, tx))
		{
			lotId = Convert.ToInt32(await existingLot2.ExecuteScalarAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false)) + 1;
		}
		await using (MySqlCommand insertLot = new MySqlCommand("INSERT INTO `e-dev_marketplace-items` (`id`,`listing_operation_key`,`owner`,`type`,`data`,`cost`,`createDate`,`endDate`,`views`,`favourites`,`comment`,`photos`) VALUES (@id,@lok,@owner,@type,@data,@cost,@createDate,@endDate,@views,@favourites,@comment,@photos)", connection, tx))
		{
			insertLot.Parameters.AddWithValue("@id", lotId);
			insertLot.Parameters.AddWithValue("@lok", operationKey);
			insertLot.Parameters.AddWithValue("@owner", lotPayload.Owner);
			insertLot.Parameters.AddWithValue("@type", lotPayload.Type);
			insertLot.Parameters.AddWithValue("@data", InventoryItemRetirement.ResolveLotData(lotPayload.Type, lotPayload.Data) ?? "");
			insertLot.Parameters.AddWithValue("@cost", lotPayload.Cost);
			insertLot.Parameters.AddWithValue("@createDate", lotPayload.CreateDate);
			insertLot.Parameters.AddWithValue("@endDate", lotPayload.EndDate);
			insertLot.Parameters.AddWithValue("@views", JsonConvert.SerializeObject(lotPayload.Views ?? new List<int>()));
			insertLot.Parameters.AddWithValue("@favourites", JsonConvert.SerializeObject(lotPayload.Favourites ?? new List<int>()));
			insertLot.Parameters.AddWithValue("@comment", TruncateComment(lotPayload.Comment));
			insertLot.Parameters.AddWithValue("@photos", JsonConvert.SerializeObject(lotPayload.Photos ?? new List<string>()));
			await insertLot.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			num = lotId;
		}
		return num;
	}

	private static async Task<bool> CommitListingInTxAsync(MySqlConnection connection, MySqlTransaction tx, ListingClaim claim, int lotId, string? itemEffectsJson, int profileVersion = 0)
	{
		ListingMeta listingMeta = MetaOf(claim);
		listingMeta.LotId = lotId;
		listingMeta.ItemEffectsJson = itemEffectsJson;
		await using (MySqlCommand commitListing = new MySqlCommand("UPDATE `economy_ops` SET `status`='committed', `result_json`=@rj, `updated_at`=@now, `committed_at`=@now WHERE `op_key`=@k AND `status`='pending'", connection, tx))
		{
			commitListing.Parameters.AddWithValue("@rj", JsonConvert.SerializeObject(listingMeta));
			commitListing.Parameters.AddWithValue("@now", ServerTime.NowMsk);
			commitListing.Parameters.AddWithValue("@k", claim.OperationKey);
			if (await commitListing.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false) != 1)
			{
				return false;
			}
		}
		string value = claim.Payload?.Data ?? "";
		string payloadJson = "{\"operation_key\":\"" + EscapeJson(claim.OperationKey) + "\"," + $"\"lot_id\":{lotId}," + "\"listing_kind\":\"" + EscapeJson(claim.ListingKind) + "\",\"property_type\":\"" + EscapeJson(claim.PropertyType ?? "") + "\"," + $"\"property_id\":{claim.PropertyId.GetValueOrDefault()}," + $"\"from_owner\":{claim.SellerUuid}," + $"\"seller_uuid\":{claim.SellerUuid}," + "\"property_data\":\"" + EscapeJson(value) + "\"," + $"\"profile_version\":{profileVersion}," + "\"to_owner\":0}";
		await EconomyEffects.EnqueueInTransaction(connection, tx, "marketplace_listing", claim.OperationKey, claim.OutboxActionKey, payloadJson).ConfigureAwait(continueOnCapturedContext: false);
		return true;
	}

	private static EstateCreateResult FailListing(ListingFailKind kind, long feeAmount = 0L, long bankBalance = 0L)
	{
		return new EstateCreateResult
		{
			FailKind = kind,
			FeeAmount = feeAmount,
			BankBalance = bankBalance
		};
	}

	private static async Task ProjectBankFeeHudAsync(int bankId)
	{
		if (bankId <= 0)
		{
			return;
		}
		using MySqlCommand read = new MySqlCommand("SELECT `balance` FROM `money` WHERE `id`=@id LIMIT 1");
		read.Parameters.AddWithValue("@id", bankId);
		using DataTable dataTable = await MySQL.QueryReadAsync(read).ConfigureAwait(continueOnCapturedContext: false);
		if (dataTable != null && dataTable.Rows.Count != 0)
		{
			Bank.SyncBalanceFromSqlHeld(bankId, Convert.ToInt64(dataTable.Rows[0]["balance"]), Bank.GetOnlinePlayerByBankId(bankId));
		}
	}

	private static async Task ProjectCharacterFeeHudAsync(int uuid)
	{
		if (uuid <= 0)
		{
			return;
		}
		using MySqlCommand read = new MySqlCommand("SELECT `money` FROM `characters` WHERE `uuid`=@u LIMIT 1");
		read.Parameters.AddWithValue("@u", uuid);
		using DataTable dataTable = await MySQL.QueryReadAsync(read).ConfigureAwait(continueOnCapturedContext: false);
		if (dataTable != null && dataTable.Rows.Count != 0)
		{
			EconomyRamProjection.SyncMoneyFromSqlHeld(uuid, Convert.ToInt64(dataTable.Rows[0]["money"]));
		}
	}

	private static EstateCreateResult MapOwnershipFail(OwnershipCommitReason reason, long feeAmount)
	{
		return reason switch
		{
			OwnershipCommitReason.DebitFailed => FailListing(ListingFailKind.InsufficientFunds, feeAmount, 0L), 
			OwnershipCommitReason.OwnerMismatch => FailListing(ListingFailKind.OwnerMismatch, 0L, 0L), 
			OwnershipCommitReason.NotFound => FailListing(ListingFailKind.Unavailable, 0L, 0L), 
			_ => FailListing(ListingFailKind.CommitFailed, feeAmount, 0L), 
		};
	}

	private static async Task<EstateCreateResult?> TryEscrowPropertyForListingInTxAsync(MySqlConnection connection, MySqlTransaction tx, OwnershipAssetKind kind, int propertyId, int sellerUuid, long feeAmount, int bankId, string listOpKey, string? feeDebitKey, LotType lotType)
	{
		if (await HasActiveLotForPropertyInTxAsync(connection, tx, lotType, propertyId.ToString()).ConfigureAwait(continueOnCapturedContext: false))
		{
			return FailListing(ListingFailKind.AlreadyListed, 0L, 0L);
		}
		string text = PropertyOwnershipStore.TableName(kind);
		string text2 = PropertyOwnershipStore.IdColumn(kind);
		int liveOwner;
		await using (MySqlCommand lockCmd = new MySqlCommand("SELECT `owner_uuid` FROM `" + text + "` WHERE `" + text2 + "`=@id FOR UPDATE", connection, tx))
		{
			lockCmd.Parameters.AddWithValue("@id", propertyId);
			EstateCreateResult result;
			await using (MySqlDataReader reader = await lockCmd.ExecuteReaderAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
			{
				if (!(await reader.ReadAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false)))
				{
					result = FailListing(ListingFailKind.Unavailable, 0L, 0L);
					goto IL_033f;
				}
				liveOwner = Convert.ToInt32(reader.GetValue(0));
			}
			goto end_IL_013c;
			IL_033f:
			return result;
			end_IL_013c:;
		}
		if (liveOwner == sellerUuid)
		{
			PropertyEconomyDebitSpec? buyerDebit = ((feeAmount > 0) ? new PropertyEconomyDebitSpec?(new PropertyEconomyDebitSpec(feeDebitKey, "bank", bankId, feeAmount)) : ((PropertyEconomyDebitSpec?)null));
			OwnershipCommitResult ownershipCommitResult = await PropertyOwnershipStore.TryApplyDetailedInTxAsync(connection, tx, listOpKey, kind, propertyId, sellerUuid, 0, "market_list", null, null, buyerDebit).ConfigureAwait(continueOnCapturedContext: false);
			if (ownershipCommitResult.Ok)
			{
				return null;
			}
			return MapOwnershipFail(ownershipCommitResult.Reason, feeAmount);
		}
		if (liveOwner == 0)
		{
			if (feeAmount > 0)
			{
				EconomyMoneyDebitOutcome economyMoneyDebitOutcome = await EconomyMoneyDebit.TryDebitInTx(connection, tx, "bank", bankId, feeAmount).ConfigureAwait(continueOnCapturedContext: false);
				if (!economyMoneyDebitOutcome.Ok)
				{
					return FailListing(ListingFailKind.InsufficientFunds, feeAmount, economyMoneyDebitOutcome.BalanceAfter);
				}
			}
			return null;
		}
		return FailListing(ListingFailKind.OwnerMismatch, 0L, 0L);
	}

	public static async Task<EstateCreateResult> TryCommitCreateEstateAsync(OwnershipAssetKind kind, int propertyId, int sellerUuid, int bankId, long feeAmount, LotPayload lotPayload)
	{
		if (propertyId <= 0 || sellerUuid <= 0 || lotPayload == null)
		{
			return FailListing(ListingFailKind.Unavailable, 0L, 0L);
		}
		if (feeAmount < 0)
		{
			return FailListing(ListingFailKind.CommitFailed, 0L, 0L);
		}
		if (feeAmount > 0 && bankId <= 0)
		{
			return FailListing(ListingFailKind.NoBank, feeAmount, 0L);
		}
		string listingKind = kind.ToString();
		int generation = await ReadListingGenerationAsync(listingKind, propertyId, sellerUuid).ConfigureAwait(continueOnCapturedContext: false);
		string lotPayloadHash = EconomyOps.HashPayload(SerializeLotPayload(lotPayload));
		string operationKey = MakeCreateOperationKey(kind, propertyId, sellerUuid, lotPayloadHash, generation);
		string listOpKey = MakeListOperationKey(kind, propertyId, sellerUuid, lotPayloadHash, generation);
		string feeDebitKey = ((feeAmount > 0) ? MakeFeeDebitKey(kind, propertyId, sellerUuid, lotPayloadHash, generation) : null);
		ListingClaim claim = BuildClaim(operationKey, listingKind, listingKind, propertyId, sellerUuid, feeAmount, feeDebitKey, lotPayload);
		List<string> list = new List<string>
		{
			PropertyOwnershipStore.AssetGate(kind, propertyId),
			"marketplace:lotseq"
		};
		if (feeAmount > 0)
		{
			list.Add(EconomyWriteCoordinator.Bank(bankId));
		}
		EstateCreateResult result = await EconomyWriteCoordinator.RunAsync(list, async () =>
		{
			MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
			EstateCreateResult result2;
			await using (MySqlConnection connection = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase)))
			{
				await connection.OpenAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
				EstateCreateResult estateCreateResult;
				await using (MySqlTransaction tx = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
				{
					try
					{
						var (claimOutcome, done) = await ClaimListingInTxAsync(connection, tx, claim).ConfigureAwait(continueOnCapturedContext: false);
						switch (claimOutcome)
						{
						case ClaimOutcome.Rejected:
							await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
							estateCreateResult = FailListing(ListingFailKind.ClaimRejected, 0L, 0L);
							break;
						case ClaimOutcome.AlreadyDone:
							await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
							estateCreateResult = done;
							break;
						default:
						{
							if (!TryLotTypeFromOwnershipKind(kind, out var auctionLotType))
							{
								await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
								estateCreateResult = FailListing(ListingFailKind.Unavailable, 0L, 0L);
							}
							else if (await HasActiveAuctionForPropertyInTxAsync(connection, tx, auctionLotType, propertyId.ToString()).ConfigureAwait(continueOnCapturedContext: false))
							{
								await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
								estateCreateResult = new EstateCreateResult
								{
									BlockedByAuction = true
								};
							}
							else
							{
								EstateCreateResult escrow = await TryEscrowPropertyForListingInTxAsync(connection, tx, kind, propertyId, sellerUuid, feeAmount, bankId, listOpKey, feeDebitKey, auctionLotType).ConfigureAwait(continueOnCapturedContext: false);
								if (escrow != null)
								{
									await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
									estateCreateResult = escrow;
								}
								else
								{
									int profileVersion = 0;
									if (TryLotTypeFromOwnershipKind(kind, out var lotType))
									{
										profileVersion = await MarketProfileSql.RemoveStorageEntryIfPresentInTxAsync(connection, tx, sellerUuid, lotType, propertyId.ToString()).ConfigureAwait(continueOnCapturedContext: false);
									}
									int lotId = await EnsureLotInTxAsync(connection, tx, operationKey, lotPayload).ConfigureAwait(continueOnCapturedContext: false);
									if (!(await CommitListingInTxAsync(connection, tx, claim, lotId, null, profileVersion).ConfigureAwait(continueOnCapturedContext: false)))
									{
										await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
										estateCreateResult = FailListing(ListingFailKind.CommitFailed, feeAmount, 0L);
									}
									else
									{
										await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
										estateCreateResult = new EstateCreateResult
										{
											Ok = true,
											LotId = lotId,
											OperationKey = operationKey,
											ListingKind = listingKind,
											LotPayloadJson = claim.LotPayloadJson,
											ProfileVersion = profileVersion,
											AlreadyDone = false
										};
									}
								}
							}
							break;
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
				result2 = estateCreateResult;
			}
			return result2;
		}).ConfigureAwait(continueOnCapturedContext: false);
		if (result.Ok)
		{
			await Trigger.RunOnMainThreadAsync(() =>
			{
				MarketplaceOwnership.ProjectClear(kind, propertyId, sellerUuid);
			}, "TryCommitCreateEstateAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Methods\\MarketplaceListingStore.cs", 722).ConfigureAwait(continueOnCapturedContext: false);
			if (feeAmount > 0)
			{
				await ProjectBankFeeHudAsync(bankId).ConfigureAwait(continueOnCapturedContext: false);
			}
			await EconomyEffects.DispatchCommittedSafeAsync(listOpKey).ConfigureAwait(continueOnCapturedContext: false);
			await EconomyEffects.DispatchCommittedSafeAsync(operationKey).ConfigureAwait(continueOnCapturedContext: false);
		}
		return result;
	}

	public static string MakeServiceCreateOperationKey(int sellerUuid, string lotPayloadHash, int generation)
	{
		return $"market:create:service:{sellerUuid}:l{lotPayloadHash}:g{generation}";
	}

	public static async Task<EstateCreateResult> TryCommitCreateServiceAsync(int sellerUuid, int bankId, long feeAmount, LotPayload lotPayload)
	{
		if (sellerUuid <= 0 || lotPayload == null)
		{
			return FailListing(ListingFailKind.Unavailable, 0L, 0L);
		}
		if (string.IsNullOrWhiteSpace(lotPayload.Data))
		{
			return FailListing(ListingFailKind.Unavailable, 0L, 0L);
		}
		if (feeAmount < 0)
		{
			return FailListing(ListingFailKind.CommitFailed, 0L, 0L);
		}
		if (feeAmount > 0 && bankId <= 0)
		{
			return FailListing(ListingFailKind.NoBank, feeAmount, 0L);
		}
		int generation = await ReadListingGenerationAsync("service", sellerUuid, sellerUuid).ConfigureAwait(continueOnCapturedContext: false);
		string lotPayloadHash = EconomyOps.HashPayload(SerializeLotPayload(lotPayload));
		string operationKey = MakeServiceCreateOperationKey(sellerUuid, lotPayloadHash, generation);
		ListingClaim claim = BuildClaim(operationKey, "service", null, sellerUuid, sellerUuid, feeAmount, (feeAmount > 0) ? MakeFeeDebitKey(operationKey) : null, lotPayload);
		List<string> list = new List<string> { "marketplace:lotseq" };
		if (feeAmount > 0)
		{
			list.Add(EconomyWriteCoordinator.Bank(bankId));
		}
		EstateCreateResult result = await EconomyWriteCoordinator.RunAsync(list, async () =>
		{
			MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
			EstateCreateResult result2;
			await using (MySqlConnection connection = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase)))
			{
				await connection.OpenAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
				EstateCreateResult estateCreateResult;
				await using (MySqlTransaction tx = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
				{
					try
					{
						var (claimOutcome, done) = await ClaimListingInTxAsync(connection, tx, claim).ConfigureAwait(continueOnCapturedContext: false);
						switch (claimOutcome)
						{
						case ClaimOutcome.Rejected:
							await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
							estateCreateResult = FailListing(ListingFailKind.ClaimRejected, 0L, 0L);
							break;
						case ClaimOutcome.AlreadyDone:
							await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
							estateCreateResult = done;
							break;
						default:
						{
							if (feeAmount > 0)
							{
								EconomyMoneyDebitOutcome debit = await EconomyMoneyDebit.TryDebitInTx(connection, tx, "bank", bankId, feeAmount).ConfigureAwait(continueOnCapturedContext: false);
								if (!debit.Ok)
								{
									await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
									estateCreateResult = FailListing(ListingFailKind.InsufficientFunds, feeAmount, debit.BalanceAfter);
									break;
								}
							}
							int lotId = await EnsureLotInTxAsync(connection, tx, operationKey, lotPayload).ConfigureAwait(continueOnCapturedContext: false);
							if (!(await CommitListingInTxAsync(connection, tx, claim, lotId, null).ConfigureAwait(continueOnCapturedContext: false)))
							{
								await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
								estateCreateResult = FailListing(ListingFailKind.CommitFailed, feeAmount, 0L);
							}
							else
							{
								await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
								estateCreateResult = new EstateCreateResult
								{
									Ok = true,
									LotId = lotId,
									OperationKey = operationKey,
									ListingKind = "service",
									LotPayloadJson = claim.LotPayloadJson,
									AlreadyDone = false
								};
							}
							break;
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
				result2 = estateCreateResult;
			}
			return result2;
		}).ConfigureAwait(continueOnCapturedContext: false);
		if (result.Ok)
		{
			if (feeAmount > 0)
			{
				await ProjectBankFeeHudAsync(bankId).ConfigureAwait(continueOnCapturedContext: false);
			}
			await EconomyEffects.DispatchCommittedSafeAsync(operationKey).ConfigureAwait(continueOnCapturedContext: false);
		}
		return result;
	}

	public static async Task<EstateCreateResult> TryCommitCreateItemAsync(LotType lotType, int sellerUuid, int itemId, string itemData, int count, int bankId, long feeAmount, LotPayload lotPayload)
	{
		if (sellerUuid <= 0 || count <= 0 || lotPayload == null)
		{
			return FailListing(ListingFailKind.Unavailable, 0L, 0L);
		}
		if (lotType != LotType.Item && lotType != LotType.Clothes)
		{
			return FailListing(ListingFailKind.Unavailable, 0L, 0L);
		}
		if (!Enum.IsDefined(typeof(ItemId), itemId) || itemId == 0)
		{
			return FailListing(ListingFailKind.Unavailable, 0L, 0L);
		}
		if (MaterialSupplyRules.IsCargo((ItemId)itemId))
		{
			return FailListing(ListingFailKind.Unavailable, 0L, 0L);
		}
		if (feeAmount < 0)
		{
			return FailListing(ListingFailKind.CommitFailed, 0L, 0L);
		}
		if (feeAmount > 0 && bankId <= 0)
		{
			return FailListing(ListingFailKind.NoBank, feeAmount, 0L);
		}
		string listingKind = ((lotType == LotType.Clothes) ? "clothes" : "item");
		string dataId = $"marketStorage_{sellerUuid}";
		int generation = await ReadListingGenerationAsync(listingKind, itemId, sellerUuid).ConfigureAwait(continueOnCapturedContext: false);
		List<string> list = new List<string> { "marketplace:lotseq" };
		if (feeAmount > 0)
		{
			list.Add(EconomyWriteCoordinator.Bank(bankId));
		}
		EstateCreateResult result = (await EconomyWriteCoordinator.RunAsync(list, async () =>
		{
			MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
			(EstateCreateResult, string) result2;
			await using (MySqlConnection connection = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase)))
			{
				await connection.OpenAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
				(EstateCreateResult, string) tuple;
				await using (MySqlTransaction tx = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
				{
					try
					{
						if (!TryPlanItemHold(await ItemLedger.LoadSlotsForUpdateAsync(connection, tx, dataId, "marketStorage").ConfigureAwait(continueOnCapturedContext: false), itemId, itemData, count, out List<ItemHoldStep> steps))
						{
							await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
							tuple = (FailListing(ListingFailKind.Unavailable, 0L, 0L), null);
						}
						else
						{
							string lotPayloadHash = EconomyOps.HashPayload(SerializeLotPayload(lotPayload));
							string operationKey = MakeItemCreateOperationKey(listingKind, sellerUuid, itemId, count, HashPlan(steps), lotPayloadHash, generation);
							ListingClaim claim = BuildClaim(operationKey, listingKind, null, itemId, sellerUuid, feeAmount, (feeAmount > 0) ? MakeFeeDebitKey(operationKey) : null, lotPayload);
							var (claimOutcome, done) = await ClaimListingInTxAsync(connection, tx, claim).ConfigureAwait(continueOnCapturedContext: false);
							switch (claimOutcome)
							{
							case ClaimOutcome.Rejected:
								await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
								tuple = (FailListing(ListingFailKind.ClaimRejected, 0L, 0L), null);
								break;
							case ClaimOutcome.AlreadyDone:
								await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
								tuple = (done, null);
								break;
							default:
							{
								if (feeAmount > 0)
								{
									EconomyMoneyDebitOutcome debit = await EconomyMoneyDebit.TryDebitInTx(connection, tx, "bank", bankId, feeAmount).ConfigureAwait(continueOnCapturedContext: false);
									if (!debit.Ok)
									{
										await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
										tuple = (FailListing(ListingFailKind.InsufficientFunds, feeAmount, debit.BalanceAfter), null);
										break;
									}
								}
								List<ItemLedger.MutationSnap> snaps = new List<ItemLedger.MutationSnap>();
								foreach (ItemHoldStep item in steps)
								{
									ItemLedger.LedgerResult ledgerResult = await ItemLedger.ConsumeFromSlotAsync(connection, tx, dataId, "marketStorage", item.Slot, item.Take).ConfigureAwait(continueOnCapturedContext: false);
									if (!ledgerResult.Ok)
									{
										throw new InventoryPlanFailedException("stale_slot", ledgerResult.FailReason ?? "consume failed");
									}
									snaps.AddRange(ledgerResult.Snaps);
								}
								int lotId = await EnsureLotInTxAsync(connection, tx, operationKey, lotPayload).ConfigureAwait(continueOnCapturedContext: false);
								if (!(await CommitListingInTxAsync(connection, tx, claim, lotId, JsonConvert.SerializeObject(snaps)).ConfigureAwait(continueOnCapturedContext: false)))
								{
									throw new InvalidOperationException("listing commit lost claim key=" + operationKey);
								}
								await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
								tuple = (new EstateCreateResult
								{
									Ok = true,
									LotId = lotId,
									OperationKey = operationKey,
									ListingKind = listingKind,
									LotPayloadJson = claim.LotPayloadJson,
									AlreadyDone = false,
									ProjectionSnaps = snaps
								}, null);
								break;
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
				result2 = tuple;
			}
			return result2;
		}).ConfigureAwait(continueOnCapturedContext: false)).Item1;
		if (result.Ok)
		{
			if (feeAmount > 0)
			{
				await ProjectBankFeeHudAsync(bankId).ConfigureAwait(continueOnCapturedContext: false);
			}
			if (result.ProjectionSnaps != null && result.ProjectionSnaps.Count > 0)
			{
				await InventoryDomainService.ApplyLocalProjectionAsync(result.ProjectionSnaps).ConfigureAwait(continueOnCapturedContext: false);
			}
			await EconomyEffects.DispatchCommittedSafeAsync(result.OperationKey).ConfigureAwait(continueOnCapturedContext: false);
		}
		return result;
	}

	public static async Task<EstateCreateResult> TryCommitCreateVehicleAsync(int vehicleId, int sellerUuid, int bankId, long feeAmount, LotPayload lotPayload)
	{
		if (vehicleId <= 0 || sellerUuid <= 0 || lotPayload == null)
		{
			return FailListing(ListingFailKind.Unavailable, 0L, 0L);
		}
		if (feeAmount < 0)
		{
			return FailListing(ListingFailKind.CommitFailed, 0L, 0L);
		}
		if (feeAmount > 0 && bankId <= 0)
		{
			return FailListing(ListingFailKind.NoBank, feeAmount, 0L);
		}
		if (!MarketplaceOwnership.TryReadLive(OwnershipAssetKind.vehicle, vehicleId, out var ownerUuid) || ownerUuid != sellerUuid)
		{
			return FailListing(ListingFailKind.OwnerMismatch, 0L, 0L);
		}
		int generation = await ReadListingGenerationAsync("vehicle", vehicleId, sellerUuid).ConfigureAwait(continueOnCapturedContext: false);
		string lotPayloadHash = EconomyOps.HashPayload(SerializeLotPayload(lotPayload));
		string operationKey = MakeVehicleCreateOperationKey(vehicleId, sellerUuid, lotPayloadHash, generation);
		string listOpKey = MakeListOperationKey(OwnershipAssetKind.vehicle, vehicleId, sellerUuid, lotPayloadHash, generation);
		string feeDebitKey = ((feeAmount > 0) ? MakeFeeDebitKey(OwnershipAssetKind.vehicle, vehicleId, sellerUuid, lotPayloadHash, generation) : null);
		ListingClaim claim = BuildClaim(operationKey, "vehicle", OwnershipAssetKind.vehicle.ToString(), vehicleId, sellerUuid, feeAmount, feeDebitKey, lotPayload);
		List<string> list = new List<string>
		{
			PropertyOwnershipStore.AssetGate(OwnershipAssetKind.vehicle, vehicleId),
			"marketplace:lotseq"
		};
		if (feeAmount > 0)
		{
			list.Add(EconomyWriteCoordinator.Bank(bankId));
		}
		EstateCreateResult result = await EconomyWriteCoordinator.RunAsync(list, async () =>
		{
			MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
			EstateCreateResult result2;
			await using (MySqlConnection connection = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase)))
			{
				await connection.OpenAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
				EstateCreateResult estateCreateResult;
				await using (MySqlTransaction tx = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
				{
					try
					{
						var (claimOutcome, done) = await ClaimListingInTxAsync(connection, tx, claim).ConfigureAwait(continueOnCapturedContext: false);
						switch (claimOutcome)
						{
						case ClaimOutcome.Rejected:
							await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
							estateCreateResult = FailListing(ListingFailKind.ClaimRejected, 0L, 0L);
							break;
						case ClaimOutcome.AlreadyDone:
							await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
							estateCreateResult = done;
							break;
						default:
							if (await HasActiveAuctionForPropertyInTxAsync(connection, tx, LotType.Vehicle, vehicleId.ToString()).ConfigureAwait(continueOnCapturedContext: false))
							{
								await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
								estateCreateResult = new EstateCreateResult
								{
									BlockedByAuction = true
								};
							}
							else
							{
								EstateCreateResult escrow = await TryEscrowPropertyForListingInTxAsync(connection, tx, OwnershipAssetKind.vehicle, vehicleId, sellerUuid, feeAmount, bankId, listOpKey, feeDebitKey, LotType.Vehicle).ConfigureAwait(continueOnCapturedContext: false);
								if (escrow != null)
								{
									await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
									estateCreateResult = escrow;
								}
								else
								{
									int profileVersion = await MarketProfileSql.RemoveStorageEntryIfPresentInTxAsync(connection, tx, sellerUuid, LotType.Vehicle, vehicleId.ToString()).ConfigureAwait(continueOnCapturedContext: false);
									int lotId = await EnsureLotInTxAsync(connection, tx, operationKey, lotPayload).ConfigureAwait(continueOnCapturedContext: false);
									if (!(await CommitListingInTxAsync(connection, tx, claim, lotId, null, profileVersion).ConfigureAwait(continueOnCapturedContext: false)))
									{
										await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
										estateCreateResult = FailListing(ListingFailKind.CommitFailed, feeAmount, 0L);
									}
									else
									{
										await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
										estateCreateResult = new EstateCreateResult
										{
											Ok = true,
											LotId = lotId,
											OperationKey = operationKey,
											ListingKind = "vehicle",
											LotPayloadJson = claim.LotPayloadJson,
											ProfileVersion = profileVersion,
											AlreadyDone = false
										};
									}
								}
							}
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
				}
				result2 = estateCreateResult;
			}
			return result2;
		}).ConfigureAwait(continueOnCapturedContext: false);
		if (result.Ok)
		{
			if (feeAmount > 0)
			{
				await ProjectBankFeeHudAsync(bankId).ConfigureAwait(continueOnCapturedContext: false);
			}
			await EconomyEffects.DispatchCommittedSafeAsync(listOpKey).ConfigureAwait(continueOnCapturedContext: false);
			await EconomyEffects.DispatchCommittedSafeAsync(result.OperationKey).ConfigureAwait(continueOnCapturedContext: false);
		}
		return result;
	}

	public static async Task<EstateCreateResult> TryCommitCreateFromStorageAsync(LotType lotType, string propertyData, int sellerUuid, int bankId, long feeAmount, LotPayload lotPayload)
	{
		string listingKind = ResolveListingKind(lotType);
		if (listingKind == null || string.IsNullOrEmpty(propertyData) || sellerUuid <= 0 || lotPayload == null)
		{
			return FailListing(ListingFailKind.Unavailable, 0L, 0L);
		}
		if (feeAmount < 0)
		{
			return FailListing(ListingFailKind.CommitFailed, 0L, 0L);
		}
		if (feeAmount > 0 && bankId <= 0)
		{
			return FailListing(ListingFailKind.NoBank, feeAmount, 0L);
		}
		if (!int.TryParse(propertyData, out var propertyId) || propertyId <= 0)
		{
			return FailListing(ListingFailKind.Unavailable, 0L, 0L);
		}
		string propertyType = ((listingKind == "vehicle") ? null : listingKind);
		int generation = await ReadListingGenerationAsync(listingKind, propertyId, sellerUuid).ConfigureAwait(continueOnCapturedContext: false);
		string lotPayloadHash = EconomyOps.HashPayload(SerializeLotPayload(lotPayload));
		string operationKey = MakeStorageCreateOperationKey(listingKind, propertyData, sellerUuid, lotPayloadHash, generation);
		ListingClaim claim = BuildClaim(operationKey, listingKind, propertyType, propertyId, sellerUuid, feeAmount, (feeAmount > 0) ? MakeFeeDebitKey(operationKey) : null, lotPayload);
		List<string> list = new List<string> { "marketplace:lotseq" };
		if (feeAmount > 0)
		{
			list.Add(EconomyWriteCoordinator.Bank(bankId));
		}
		EstateCreateResult result = await EconomyWriteCoordinator.RunAsync(list, async () =>
		{
			MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
			EstateCreateResult result2;
			await using (MySqlConnection connection = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase)))
			{
				await connection.OpenAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
				EstateCreateResult estateCreateResult;
				await using (MySqlTransaction tx = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
				{
					try
					{
						var (claimOutcome, done) = await ClaimListingInTxAsync(connection, tx, claim).ConfigureAwait(continueOnCapturedContext: false);
						switch (claimOutcome)
						{
						case ClaimOutcome.Rejected:
							await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
							estateCreateResult = FailListing(ListingFailKind.ClaimRejected, 0L, 0L);
							break;
						case ClaimOutcome.AlreadyDone:
							await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
							estateCreateResult = done;
							break;
						default:
						{
							bool flag = Manager.IsEstateStorageType(lotType);
							if (flag)
							{
								flag = await HasActiveAuctionForPropertyInTxAsync(connection, tx, lotType, propertyData).ConfigureAwait(continueOnCapturedContext: false);
							}
							if (flag)
							{
								await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
								estateCreateResult = new EstateCreateResult
								{
									BlockedByAuction = true
								};
							}
							else
							{
								MarketProfileAppendResult removed = await MarketProfileSql.RemoveStorageEntryInTxAsync(connection, tx, sellerUuid, lotType, propertyData).ConfigureAwait(continueOnCapturedContext: false);
								if (removed == null)
								{
									await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
									estateCreateResult = FailListing(ListingFailKind.Unavailable, 0L, 0L);
								}
								else
								{
									if (feeAmount > 0)
									{
										EconomyMoneyDebitOutcome debit = await EconomyMoneyDebit.TryDebitInTx(connection, tx, "bank", bankId, feeAmount).ConfigureAwait(continueOnCapturedContext: false);
										if (!debit.Ok)
										{
											await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
											estateCreateResult = FailListing(ListingFailKind.InsufficientFunds, feeAmount, debit.BalanceAfter);
											break;
										}
									}
									int lotId = await EnsureLotInTxAsync(connection, tx, operationKey, lotPayload).ConfigureAwait(continueOnCapturedContext: false);
									if (!(await CommitListingInTxAsync(connection, tx, claim, lotId, null, removed.StorageVersion).ConfigureAwait(continueOnCapturedContext: false)))
									{
										throw new InvalidOperationException("listing commit lost claim key=" + operationKey);
									}
									await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
									estateCreateResult = new EstateCreateResult
									{
										Ok = true,
										LotId = lotId,
										OperationKey = operationKey,
										ListingKind = listingKind,
										LotPayloadJson = claim.LotPayloadJson,
										ProfileVersion = removed.StorageVersion,
										AlreadyDone = false
									};
								}
							}
							break;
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
				result2 = estateCreateResult;
			}
			return result2;
		}).ConfigureAwait(continueOnCapturedContext: false);
		if (result.Ok)
		{
			if (feeAmount > 0)
			{
				await ProjectBankFeeHudAsync(bankId).ConfigureAwait(continueOnCapturedContext: false);
			}
			await EconomyEffects.DispatchCommittedSafeAsync(operationKey).ConfigureAwait(continueOnCapturedContext: false);
		}
		return result;
	}

	public static async Task<LotMutationResult> TryCommitLotMutationAsync(string mutationKind, int lotId, int sellerUuid, int expectedRowVersion, int bankId, long feeAmount, LotMutation mutation)
	{
		if (mutationKind != "edit" && mutationKind != "prolong")
		{
			return new LotMutationResult
			{
				Fail = LotLifecycleFail.InvalidType
			};
		}
		if (lotId <= 0 || sellerUuid <= 0 || expectedRowVersion < 0 || mutation == null)
		{
			return new LotMutationResult
			{
				Fail = LotLifecycleFail.NotFound
			};
		}
		if (feeAmount < 0 || (feeAmount > 0 && bankId <= 0))
		{
			return new LotMutationResult
			{
				Fail = LotLifecycleFail.InsufficientFunds
			};
		}
		List<string> list = new List<string> { "marketplace:lotseq" };
		if (feeAmount > 0)
		{
			list.Add(EconomyWriteCoordinator.Bank(bankId));
		}
		LotMutationResult result = await EconomyWriteCoordinator.RunAsync(list, async () =>
		{
			MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
			LotMutationResult result3;
			await using (MySqlConnection connection = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase)))
			{
				await connection.OpenAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
				LotMutationResult lotMutationResult;
				await using (MySqlTransaction tx = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
				{
					try
					{
						var (payload, lockFail, dbRowVersion) = await TryLockLotPayloadAsync(connection, tx, lotId, sellerUuid, expectedRowVersion, requireOwner: true).ConfigureAwait(continueOnCapturedContext: false);
						if (payload == null)
						{
							await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
							lotMutationResult = new LotMutationResult
							{
								Fail = lockFail,
								CurrentRowVersion = dbRowVersion
							};
						}
						else
						{
							string text = ResolveListingKind((LotType)payload.Type);
							if (text == null)
							{
								await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
								lotMutationResult = new LotMutationResult
								{
									Fail = LotLifecycleFail.InvalidType
								};
							}
							else
							{
								if (mutation.Cost.HasValue)
								{
									payload.Cost = mutation.Cost.Value;
								}
								if (mutation.Comment != null)
								{
									payload.Comment = mutation.Comment;
								}
								if (mutation.Photos != null)
								{
									payload.Photos = mutation.Photos;
								}
								if (mutation.Data != null)
								{
									payload.Data = mutation.Data;
								}
								if (mutation.AddHours.HasValue)
								{
									payload.EndDate = (DateTime.TryParse(payload.EndDate, out var result2) ? result2 : ServerTime.NowMsk).AddHours(mutation.AddHours.Value).ToString("s");
								}
								string operationKey = $"market:{mutationKind}:{lotId}:{sellerUuid}:v{expectedRowVersion}:h{EconomyOps.HashPayload(SerializeLotPayload(payload))}";
								ListingClaim claim = BuildClaim(operationKey, text, null, lotId, sellerUuid, feeAmount, (feeAmount > 0) ? MakeFeeDebitKey(operationKey) : null, payload, EconomyOps.HashPayload(operationKey + "|" + SerializeLotPayload(payload)), "marketplace:project_lot_mutation:");
								var (claimOutcome, done) = await ClaimListingInTxAsync(connection, tx, claim).ConfigureAwait(continueOnCapturedContext: false);
								LotMutationResult lotMutationResult2;
								switch (claimOutcome)
								{
								case ClaimOutcome.Rejected:
									await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
									lotMutationResult = new LotMutationResult
									{
										Fail = LotLifecycleFail.ClaimRejected
									};
									break;
								case ClaimOutcome.AlreadyDone:
									await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
									lotMutationResult = new LotMutationResult
									{
										Ok = true,
										AlreadyDone = true,
										RowVersion = expectedRowVersion + 1,
										OperationKey = operationKey,
										LotPayloadJson = done.LotPayloadJson
									};
									break;
								default:
									{
										if (feeAmount > 0 && !(await EconomyMoneyDebit.TryDebitInTx(connection, tx, "bank", bankId, feeAmount).ConfigureAwait(continueOnCapturedContext: false)).Ok)
										{
											await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
											lotMutationResult = new LotMutationResult
											{
												Fail = LotLifecycleFail.InsufficientFunds
											};
										}
										else
										{
											await using (MySqlCommand update = new MySqlCommand("UPDATE `e-dev_marketplace-items` SET `cost`=@cost,`comment`=@comment,`photos`=@photos,`data`=@data,`endDate`=@endDate,`row_version`=`row_version`+1 WHERE `id`=@id AND `row_version`=@v AND `active_purchase_id` IS NULL", connection, tx))
											{
												update.Parameters.AddWithValue("@cost", payload.Cost);
												update.Parameters.AddWithValue("@comment", TruncateComment(payload.Comment));
												update.Parameters.AddWithValue("@photos", JsonConvert.SerializeObject(payload.Photos ?? new List<string>()));
												update.Parameters.AddWithValue("@data", InventoryItemRetirement.ResolveLotData(payload.Type, payload.Data) ?? "");
												update.Parameters.AddWithValue("@endDate", payload.EndDate);
												update.Parameters.AddWithValue("@id", lotId);
												update.Parameters.AddWithValue("@v", expectedRowVersion);
												if (await update.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false) != 1)
												{
													await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
													lotMutationResult2 = new LotMutationResult
													{
														Fail = LotLifecycleFail.DeleteConflict
													};
													goto IL_0bbc;
												}
											}
											if (!(await CommitListingInTxAsync(connection, tx, claim, lotId, null).ConfigureAwait(continueOnCapturedContext: false)))
											{
												throw new InvalidOperationException("lot mutation lost claim key=" + operationKey);
											}
											await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
											lotMutationResult = new LotMutationResult
											{
												Ok = true,
												RowVersion = expectedRowVersion + 1,
												OperationKey = operationKey,
												LotPayloadJson = claim.LotPayloadJson
											};
										}
										break;
									}
									IL_0bbc:
									lotMutationResult = lotMutationResult2;
									break;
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
				result3 = lotMutationResult;
			}
			return result3;
		}).ConfigureAwait(continueOnCapturedContext: false);
		if (result.Ok)
		{
			if (feeAmount > 0)
			{
				await ProjectBankFeeHudAsync(bankId).ConfigureAwait(continueOnCapturedContext: false);
			}
			await EconomyEffects.DispatchCommittedSafeAsync(result.OperationKey).ConfigureAwait(continueOnCapturedContext: false);
		}
		return result;
	}

	public static async Task<LotLifecycleResult> TryCommitDeleteLotAsync(int lotId, int actorUuid, int expectedRowVersion, long feeAmount, bool restoreToStorage, bool feeFromCharacter = true, int feeBankId = 0, string mutationKind = "delete", LotPayload? expectedPayload = null)
	{
		if (mutationKind != "delete" && mutationKind != "expire")
		{
			return new LotLifecycleResult
			{
				Fail = LotLifecycleFail.InvalidType
			};
		}
		if (lotId <= 0 || expectedRowVersion < 0)
		{
			return new LotLifecycleResult
			{
				Fail = LotLifecycleFail.NotFound
			};
		}
		if (mutationKind == "delete" && actorUuid <= 0)
		{
			return new LotLifecycleResult
			{
				Fail = LotLifecycleFail.WrongOwner
			};
		}
		if (feeAmount < 0)
		{
			return new LotLifecycleResult
			{
				Fail = LotLifecycleFail.InsufficientFunds
			};
		}
		if (feeAmount > 0 && !feeFromCharacter && feeBankId <= 0)
		{
			return new LotLifecycleResult
			{
				Fail = LotLifecycleFail.InsufficientFunds
			};
		}
		if (((feeAmount > 0) & feeFromCharacter) && actorUuid <= 0)
		{
			return new LotLifecycleResult
			{
				Fail = LotLifecycleFail.WrongOwner
			};
		}
		int num = ((actorUuid > 0) ? actorUuid : 0);
		string operationKey = $"market:{mutationKind}:{lotId}:{num}:v{expectedRowVersion}";
		if (expectedPayload != null)
		{
			operationKey = operationKey + ":" + EconomyOps.HashPayload(JsonConvert.SerializeObject(new { expectedPayload.Owner, expectedPayload.Type, expectedPayload.Data, expectedPayload.CreateDate }));
		}
		List<string> list = new List<string> { "marketplace:lotseq" };
		int num2 = expectedPayload?.Owner ?? actorUuid;
		if (restoreToStorage && num2 > 0)
		{
			list.AddRange(InventoryWriteChannel.OrderedBagKeys($"marketStorage_{num2}", $"warehouse_{num2}"));
		}
		if (feeAmount > 0)
		{
			list.Add(feeFromCharacter ? EconomyWriteCoordinator.Character(actorUuid) : EconomyWriteCoordinator.Bank(feeBankId));
		}
		LotLifecycleResult result = await EconomyWriteCoordinator.RunAsync(list, async () =>
		{
			MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
			LotLifecycleResult result2;
			await using (MySqlConnection connection = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase)))
			{
				await connection.OpenAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
				LotLifecycleResult lotLifecycleResult;
				await using (MySqlTransaction tx = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
				{
					try
					{
						if (!((expectedPayload != null) & restoreToStorage) || (expectedPayload.Type != 4 && expectedPayload.Type != 6))
						{
							goto IL_047e;
						}
						EconomyOpRow receipt = await EconomyOps.ReadByKeyForUpdateAsync(connection, tx, operationKey).ConfigureAwait(continueOnCapturedContext: false);
						if (receipt == null || (!(receipt.Status == "committed") && !(receipt.Status == "projected") && !(receipt.Status == "completed")))
						{
							goto IL_047e;
						}
						LotPayload lotPayload = JsonConvert.DeserializeObject<LotPayload>(receipt.PayloadJson ?? "");
						ListingMeta listingMeta = ParseMeta(receipt.ResultJson);
						if (receipt.Domain != "market_listing" || listingMeta == null || listingMeta.LotId != lotId || lotPayload == null || !LifecycleIdentityMatches(lotPayload, expectedPayload))
						{
							throw new InvalidOperationException("item return receipt mismatch key=" + operationKey);
						}
						await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
						lotLifecycleResult = new LotLifecycleResult
						{
							Ok = true,
							AlreadyDone = true,
							OperationKey = operationKey,
							LotPayloadJson = (receipt.PayloadJson ?? ""),
							RestoreToStorage = true
						};
						goto end_IL_0228;
						IL_047e:
						var (payload, lockFail, dbRowVersion) = await TryLockLotPayloadAsync(connection, tx, lotId, (mutationKind == "delete") ? actorUuid : 0, expectedRowVersion, mutationKind == "delete").ConfigureAwait(continueOnCapturedContext: false);
						if (payload == null)
						{
							await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
							lotLifecycleResult = new LotLifecycleResult
							{
								Fail = lockFail,
								CurrentRowVersion = dbRowVersion
							};
						}
						else if (expectedPayload != null && (!LifecycleIdentityMatches(payload, expectedPayload) || payload.EndDate != expectedPayload.EndDate))
						{
							await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
							lotLifecycleResult = new LotLifecycleResult
							{
								Fail = LotLifecycleFail.VersionConflict,
								CurrentRowVersion = dbRowVersion
							};
						}
						else
						{
							if (restoreToStorage && (payload.Type == 4 || payload.Type == 6))
							{
								if (expectedPayload == null)
								{
									operationKey = operationKey + ":" + EconomyOps.HashPayload(JsonConvert.SerializeObject(new { payload.Owner, payload.Type, payload.Data, payload.CreateDate }));
								}
								List<string> list2 = new List<string> { "e-dev_marketplace-items", "items_data", "e-dev_marketplace-profiles", "economy_ops", "economy_effects" };
								if (feeAmount > 0)
								{
									list2.Add(feeFromCharacter ? "characters" : "money");
								}
								await SqlTransactionTables.RequireInnoDbAsync(connection, tx, SqlExecutionScope.CurrentToken, list2.ToArray()).ConfigureAwait(continueOnCapturedContext: false);
							}
							string text = ResolveListingKind((LotType)payload.Type);
							if (text == null)
							{
								await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
								lotLifecycleResult = new LotLifecycleResult
								{
									Fail = LotLifecycleFail.InvalidType
								};
							}
							else
							{
								ListingClaim claim = BuildClaim(operationKey, text, null, lotId, payload.Owner, feeAmount, (feeAmount > 0) ? MakeFeeDebitKey(operationKey) : null, payload, EconomyOps.HashPayload(operationKey + "|" + (restoreToStorage ? "restore" : "remove")), "marketplace:project_lot_lifecycle:");
								var (claimOutcome, done) = await ClaimListingInTxAsync(connection, tx, claim).ConfigureAwait(continueOnCapturedContext: false);
								LotLifecycleResult lotLifecycleResult2;
								switch (claimOutcome)
								{
								case ClaimOutcome.Rejected:
									await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
									lotLifecycleResult = new LotLifecycleResult
									{
										Fail = LotLifecycleFail.ClaimRejected
									};
									break;
								case ClaimOutcome.AlreadyDone:
									await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
									lotLifecycleResult = new LotLifecycleResult
									{
										Ok = true,
										AlreadyDone = true,
										OperationKey = operationKey,
										LotPayloadJson = done.LotPayloadJson,
										RestoreToStorage = restoreToStorage
									};
									break;
								default:
									{
										bool storageReturn = restoreToStorage && (payload.Type == 2 || payload.Type == 3 || payload.Type == 7);
										int profileVersion = 0;
										List<ItemLedger.MutationSnap> returnSnaps = null;
										MarketplaceAtomicDelivery.DeliveryPayload itemDelivery = null;
										if (storageReturn)
										{
											profileVersion = await RestoreEstateInTxAsync(connection, tx, operationKey, payload).ConfigureAwait(continueOnCapturedContext: false);
											if (profileVersion < 0)
											{
												await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
												lotLifecycleResult = new LotLifecycleResult
												{
													Fail = LotLifecycleFail.OwnershipConflict
												};
												break;
											}
										}
										else if (restoreToStorage && (payload.Type == 4 || payload.Type == 6))
										{
											(List<ItemLedger.MutationSnap>, MarketplaceAtomicDelivery.DeliveryPayload) tuple3 = await RestoreItemInTxAsync(connection, tx, operationKey, payload).ConfigureAwait(continueOnCapturedContext: false);
											returnSnaps = tuple3.Item1;
											itemDelivery = tuple3.Item2;
											storageReturn = true;
											profileVersion = itemDelivery?.ProfileVersion ?? 0;
										}
										if (feeAmount > 0)
										{
											string targetType = (feeFromCharacter ? "character" : "bank");
											int targetId = (feeFromCharacter ? actorUuid : feeBankId);
											if (!(await EconomyMoneyDebit.TryDebitInTx(connection, tx, targetType, targetId, feeAmount).ConfigureAwait(continueOnCapturedContext: false)).Ok)
											{
												await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
												lotLifecycleResult = new LotLifecycleResult
												{
													Fail = LotLifecycleFail.InsufficientFunds
												};
												break;
											}
										}
										await using (MySqlCommand delete = new MySqlCommand("DELETE FROM `e-dev_marketplace-items` WHERE `id`=@id AND `row_version`=@v AND `active_purchase_id` IS NULL", connection, tx))
										{
											delete.Parameters.AddWithValue("@id", lotId);
											delete.Parameters.AddWithValue("@v", expectedRowVersion);
											if (await delete.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false) != 1)
											{
												await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
												lotLifecycleResult2 = new LotLifecycleResult
												{
													Fail = LotLifecycleFail.DeleteConflict
												};
												goto IL_1117;
											}
										}
										if (!(await CommitListingInTxAsync(connection, tx, claim, lotId, JsonConvert.SerializeObject(new
										{
											restore = restoreToStorage,
											storage_return = storageReturn,
											storage_return_version = profileVersion,
											mode = mutationKind,
											item_return_snaps = returnSnaps,
											item_return_delivery = itemDelivery,
											lot_row_version = expectedRowVersion
										}), profileVersion).ConfigureAwait(continueOnCapturedContext: false)))
										{
											throw new InvalidOperationException("lot lifecycle lost claim key=" + operationKey);
										}
										await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
										lotLifecycleResult = new LotLifecycleResult
										{
											Ok = true,
											OperationKey = operationKey,
											LotPayloadJson = claim.LotPayloadJson,
											RestoreToStorage = restoreToStorage
										};
										break;
									}
									IL_1117:
									lotLifecycleResult = lotLifecycleResult2;
									break;
								}
							}
						}
						end_IL_0228:;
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
				result2 = lotLifecycleResult;
			}
			return result2;
		}, 5000, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
		if (result.Ok)
		{
			if (feeAmount > 0)
			{
				if (!feeFromCharacter)
				{
					await ProjectBankFeeHudAsync(feeBankId).ConfigureAwait(continueOnCapturedContext: false);
				}
				else
				{
					await ProjectCharacterFeeHudAsync(actorUuid).ConfigureAwait(continueOnCapturedContext: false);
				}
			}
			await EconomyEffects.DispatchCommittedSafeAsync(result.OperationKey).ConfigureAwait(continueOnCapturedContext: false);
		}
		return result;
	}

	private static bool LifecycleIdentityMatches(LotPayload current, LotPayload expected)
	{
		if (current.Owner == expected.Owner && current.Type == expected.Type && InventoryItemRetirement.ResolveLotData(current.Type, current.Data) == InventoryItemRetirement.ResolveLotData(expected.Type, expected.Data))
		{
			return current.CreateDate == expected.CreateDate;
		}
		return false;
	}

	private static async Task<(List<ItemLedger.MutationSnap> Snaps, MarketplaceAtomicDelivery.DeliveryPayload? Delivery)> RestoreItemInTxAsync(MySqlConnection connection, MySqlTransaction tx, string operationKey, LotPayload payload)
	{
		string[] parts = payload.Data?.Split("@@") ?? Array.Empty<string>();
		if (payload.Owner <= 0 || parts.Length < 3 || !int.TryParse(parts[0], out var result) || !int.TryParse(parts[1], out var count) || count <= 0)
		{
			throw new InventoryPlanFailedException("invalid_item", "item return invalid key=" + operationKey);
		}
		ItemId itemId = InventoryItemRetirement.Resolve((ItemId)result);
		if (!Enum.IsDefined(typeof(ItemId), itemId) || itemId == ItemId.Debug || !NeptuneEvo.Chars.Repository.ItemsInfo.ContainsKey(itemId))
		{
			throw new InventoryPlanFailedException("invalid_item", "item return invalid key=" + operationKey);
		}
		string dataId = $"marketStorage_{payload.Owner}";
		string location = "marketStorage";
		int val = ((Manager.Config.MaxSlotsInStorage < 1) ? 300 : Manager.Config.MaxSlotsInStorage);
		ItemLedger.CommitPlanResult planned = await ItemLedger.TryCommitPlanAsync(connection, tx, dataId, location, itemId, count, parts[2], Math.Max(val, 512), stack: true, 0).ConfigureAwait(continueOnCapturedContext: false);
		if (!planned.Ok && planned.Reason == "no_free_slot")
		{
			dataId = $"warehouse_{payload.Owner}";
			location = "warehouse";
			val = ((NeptuneEvo.Chars.Repository.InventoryMaxSlots.TryGetValue(location, out var value) && value > 0) ? value : 200);
			planned = await ItemLedger.TryCommitPlanAsync(connection, tx, dataId, location, itemId, count, parts[2], Math.Max(val, 512), stack: true, 0).ConfigureAwait(continueOnCapturedContext: false);
		}
		if (!planned.Ok)
		{
			throw new InventoryPlanFailedException(planned.Reason, "item return failed key=" + operationKey);
		}
		if (location != "marketStorage")
		{
			return (Snaps: planned.Snaps, Delivery: null);
		}
		MarketProfileAppendResult marketProfileAppendResult = await MarketProfileSql.EnsureDeliveryEntriesInTxAsync(connection, tx, payload.Owner, operationKey, (LotType)payload.Type, planned.Snaps.Select((ItemLedger.MutationSnap snap) => snap.AutoId).Distinct().ToList(), ServerTime.NowMsk.AddDays(4.0)).ConfigureAwait(continueOnCapturedContext: false);
		MarketplaceAtomicDelivery.DeliveryPayload item = new MarketplaceAtomicDelivery.DeliveryPayload
		{
			BuyerUuid = payload.Owner,
			ItemId = (int)itemId,
			ItemData = parts[2],
			Count = count,
			DeliveryKey = operationKey,
			ProfileVersion = marketProfileAppendResult.StorageVersion,
			Steps = planned.Snaps.Select((ItemLedger.MutationSnap snap) => new MarketplaceAtomicDelivery.DeliveryStep
			{
				SqlId = snap.AutoId,
				Slot = snap.SlotId,
				NewCount = snap.Count,
				ItemData = snap.Data
			}).ToList()
		};
		return (Snaps: planned.Snaps, Delivery: item);
	}

	private static async Task<int> RestoreEstateInTxAsync(MySqlConnection connection, MySqlTransaction tx, string operationKey, LotPayload payload)
	{
		if (!int.TryParse(payload.Data, out var result) || result <= 0 || payload.Owner <= 0 || !MarketplaceOwnership.TryResolveKind((LotType)payload.Type, out var kind))
		{
			return -1;
		}
		int result2;
		await using (MySqlCommand ownerRead = new MySqlCommand("SELECT `owner_uuid` FROM `" + PropertyOwnershipStore.TableName(kind) + "` WHERE `" + PropertyOwnershipStore.IdColumn(kind) + "`=@id LIMIT 1 FOR UPDATE", connection, tx))
		{
			ownerRead.Parameters.AddWithValue("@id", result);
			object obj = await ownerRead.ExecuteScalarAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			if (obj == null || obj == DBNull.Value)
			{
				result2 = -1;
			}
			else
			{
				int num = Convert.ToInt32(obj);
				result2 = ((num != payload.Owner) ? ((num == 0) ? (await MarketProfileSql.EnsureEstateDeliveryEntryInTxAsync(connection, tx, payload.Owner, operationKey, (LotType)payload.Type, payload.Data, ServerTime.NowMsk.AddDays(4.0)).ConfigureAwait(continueOnCapturedContext: false)).StorageVersion : (-1)) : 0);
			}
		}
		return result2;
	}

	private static async Task<int> RestoreLegacyEstateLifecycleAsync(string operationKey, LotPayload payload)
	{
		return await EconomyWriteCoordinator.RunAsync(new string[1] { "marketplace:lotseq" }, async () =>
		{
			MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
			int result;
			await using (MySqlConnection connection = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase)))
			{
				await connection.OpenAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
				int num2;
				await using (MySqlTransaction tx = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
				{
					int num;
					await using (MySqlCommand read = new MySqlCommand("SELECT `result_json` FROM `economy_ops` WHERE `op_key`=@key AND `domain`=@domain LIMIT 1 FOR UPDATE", connection, tx))
					{
						read.Parameters.AddWithValue("@key", operationKey);
						read.Parameters.AddWithValue("@domain", "market_listing");
						ListingMeta meta = ParseMeta(Convert.ToString(await read.ExecuteScalarAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false)));
						if (meta == null)
						{
							throw new InvalidOperationException("legacy lifecycle metadata missing key=" + operationKey);
						}
						JObject effects = (string.IsNullOrEmpty(meta.ItemEffectsJson) ? new JObject() : JObject.Parse(meta.ItemEffectsJson));
						int profileVersion = effects.Value<int?>("storage_return_version").GetValueOrDefault();
						if (effects.Value<bool?>("storage_return") != true)
						{
							if (!(await HasActiveLotForPropertyInTxAsync(connection, tx, (LotType)payload.Type, payload.Data).ConfigureAwait(continueOnCapturedContext: false)))
							{
								profileVersion = await RestoreEstateInTxAsync(connection, tx, operationKey, payload).ConfigureAwait(continueOnCapturedContext: false);
							}
							if (profileVersion < 0)
							{
								throw new InvalidOperationException("legacy lifecycle ownership conflict key=" + operationKey);
							}
							effects["storage_return"] = true;
							effects["storage_return_version"] = profileVersion;
							meta.ItemEffectsJson = effects.ToString(Formatting.None);
							await WriteMetaInTxAsync(connection, tx, operationKey, meta).ConfigureAwait(continueOnCapturedContext: false);
						}
						await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
						num = profileVersion;
					}
					num2 = num;
				}
				result = num2;
			}
			return result;
		}).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static async Task<LotLifecycleResult> TryCommitExpireLotAsync(int lotId, int expectedRowVersion, bool restoreToStorage = false, LotPayload? expectedPayload = null)
	{
		return await TryCommitDeleteLotAsync(lotId, 0, expectedRowVersion, 0L, restoreToStorage, feeFromCharacter: true, 0, "expire", expectedPayload).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static async Task<(LotPayload? payload, LotLifecycleFail fail, int dbRowVersion)> TryLockLotPayloadAsync(MySqlConnection connection, MySqlTransaction tx, int lotId, int sellerUuid, int expectedRowVersion, bool requireOwner)
	{
		(LotPayload?, LotLifecycleFail NotFound, int) result;
		await using (MySqlCommand cmd = new MySqlCommand("SELECT `owner`,`type`,`data`,`cost`,`createDate`,`endDate`,`views`,`favourites`,`comment`,`photos`,`row_version`,`active_purchase_id` FROM `e-dev_marketplace-items` WHERE `id`=@id LIMIT 1 FOR UPDATE", connection, tx))
		{
			cmd.Parameters.AddWithValue("@id", lotId);
			(LotPayload?, LotLifecycleFail NotFound, int) tuple;
			await using (MySqlDataReader reader = await cmd.ExecuteReaderAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
			{
				if (!(await reader.ReadAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false)))
				{
					tuple = (null, NotFound: LotLifecycleFail.NotFound, -1);
				}
				else
				{
					int owner = reader.GetInt32(0);
					int type = reader.GetInt32(1);
					string data = (reader.IsDBNull(2) ? "" : reader.GetString(2));
					long cost = reader.GetInt64(3);
					string createDate = ReadMysqlDateTimeString(reader, 4);
					string endDate = ReadMysqlDateTimeString(reader, 5);
					string views = (reader.IsDBNull(6) ? "[]" : reader.GetString(6));
					string favourites = (reader.IsDBNull(7) ? "[]" : reader.GetString(7));
					string comment = (reader.IsDBNull(8) ? "" : reader.GetString(8));
					string photos = (reader.IsDBNull(9) ? "[]" : reader.GetString(9));
					int rowVersion = reader.GetInt32(10);
					bool busy = !reader.IsDBNull(11);
					await reader.CloseAsync().ConfigureAwait(continueOnCapturedContext: false);
					if (busy)
					{
						tuple = (null, NotFound: LotLifecycleFail.Busy, rowVersion);
					}
					else if (requireOwner && owner != sellerUuid)
					{
						tuple = (null, NotFound: LotLifecycleFail.WrongOwner, rowVersion);
					}
					else if (rowVersion != expectedRowVersion)
					{
						tuple = (null, NotFound: LotLifecycleFail.VersionConflict, rowVersion);
					}
					else
					{
						tuple = (Enum.IsDefined(typeof(LotType), type) ? (new LotPayload
						{
							Type = type,
							Data = data,
							Cost = cost,
							CreateDate = createDate,
							EndDate = endDate,
							Comment = comment,
							Photos = (JsonConvert.DeserializeObject<List<string>>(photos) ?? new List<string>()),
							Owner = owner,
							Views = (JsonConvert.DeserializeObject<List<int>>(views) ?? new List<int>()),
							Favourites = (JsonConvert.DeserializeObject<List<int>>(favourites) ?? new List<int>())
						}, NotFound: LotLifecycleFail.None, rowVersion) : (null, NotFound: LotLifecycleFail.InvalidType, rowVersion));
					}
				}
			}
			result = tuple;
		}
		return result;
	}

	private static async Task<LotPayload?> ReadLotPayloadForUpdateAnyOwnerAsync(MySqlConnection connection, MySqlTransaction tx, int lotId, int expectedRowVersion)
	{
		return (await TryLockLotPayloadAsync(connection, tx, lotId, 0, expectedRowVersion, requireOwner: false).ConfigureAwait(continueOnCapturedContext: false)).Item1;
	}

	private static async Task<LotPayload?> ReadLotPayloadForUpdateAsync(MySqlConnection connection, MySqlTransaction tx, int lotId, int sellerUuid, int expectedRowVersion)
	{
		return (await TryLockLotPayloadAsync(connection, tx, lotId, sellerUuid, expectedRowVersion, requireOwner: true).ConfigureAwait(continueOnCapturedContext: false)).Item1;
	}

	private static string ReadMysqlDateTimeString(MySqlDataReader reader, int ordinal)
	{
		if (reader.IsDBNull(ordinal))
		{
			return "";
		}
		object value = reader.GetValue(ordinal);
		if (!(value is DateTime dateTime))
		{
			if (value is string result)
			{
				return result;
			}
			return Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";
		}
		return dateTime.ToString("s");
	}

	private static async Task HandleProjectMutationOutboxAsync(string? payloadJson)
	{
		if (string.IsNullOrWhiteSpace(payloadJson))
		{
			return;
		}
		try
		{
			JObject jObject = JObject.Parse(payloadJson);
			string operationKey = jObject.Value<string>("operation_key") ?? "";
			int lotId = jObject.Value<int?>("lot_id").GetValueOrDefault();
			if (string.IsNullOrWhiteSpace(operationKey) || lotId <= 0)
			{
				return;
			}
			var (a, lotPayload, _) = await ReadListingAsync(operationKey).ConfigureAwait(continueOnCapturedContext: false);
			if (!string.Equals(a, "projected", StringComparison.OrdinalIgnoreCase) && !string.Equals(a, "completed", StringComparison.OrdinalIgnoreCase))
			{
				await Trigger.RunOnMainThreadAsync(() => ProjectLotMutation(lotId, lotPayload), "HandleProjectMutationOutboxAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Methods\\MarketplaceListingStore.cs", 1872).ConfigureAwait(continueOnCapturedContext: false);
				await MarkProjectedAsync(operationKey).ConfigureAwait(continueOnCapturedContext: false);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"HandleProjectMutationOutboxAsync Exception: {arg}");
			throw;
		}
	}

	private static async Task HandleProjectLifecycleOutboxAsync(string? payloadJson)
	{
		if (string.IsNullOrWhiteSpace(payloadJson))
		{
			return;
		}
		try
		{
			JObject json = JObject.Parse(payloadJson);
			string operationKey = json.Value<string>("operation_key") ?? "";
			int lotId = json.Value<int?>("lot_id").GetValueOrDefault();
			if (string.IsNullOrWhiteSpace(operationKey) || lotId <= 0)
			{
				return;
			}
			(string, string, ListingMeta) tuple = await ReadListingAsync(operationKey).ConfigureAwait(continueOnCapturedContext: false);
			string item = tuple.Item1;
			string lotPayload = tuple.Item2;
			string text = tuple.Item3?.ItemEffectsJson;
			if (string.Equals(item, "projected", StringComparison.OrdinalIgnoreCase) || string.Equals(item, "completed", StringComparison.OrdinalIgnoreCase))
			{
				return;
			}
			bool restore = true;
			bool storageReturn = false;
			List<ItemLedger.MutationSnap> itemReturnSnaps = null;
			MarketplaceAtomicDelivery.DeliveryPayload itemReturnDelivery = null;
			int lotRowVersion = -1;
			int num = json.Value<int?>("profile_version").GetValueOrDefault();
			if (!string.IsNullOrWhiteSpace(text))
			{
				try
				{
					JObject jObject = JObject.Parse(text);
					restore = jObject.Value<bool?>("restore") ?? true;
					storageReturn = jObject.Value<bool?>("storage_return") == true;
					num = jObject.Value<int?>("storage_return_version") ?? num;
					JToken? jToken = jObject["item_return_snaps"];
					itemReturnSnaps = ((jToken != null && jToken.Type == JTokenType.Array) ? jObject["item_return_snaps"].ToObject<List<ItemLedger.MutationSnap>>() : null);
					JToken? jToken2 = jObject["item_return_delivery"];
					itemReturnDelivery = ((jToken2 != null && jToken2.Type == JTokenType.Object) ? jObject["item_return_delivery"].ToObject<MarketplaceAtomicDelivery.DeliveryPayload>() : null);
					lotRowVersion = jObject.Value<int?>("lot_row_version") ?? (-1);
				}
				catch (Exception innerException)
				{
					throw new InvalidOperationException("invalid lifecycle effects key=" + operationKey, innerException);
				}
			}
			LotPayload payload = JsonConvert.DeserializeObject<LotPayload>(lotPayload ?? "");
			if (payload == null)
			{
				throw new InvalidOperationException("lot lifecycle payload missing key=" + operationKey);
			}
			if (restore && itemReturnSnaps == null && (payload.Type == 4 || payload.Type == 6))
			{
				throw new InvalidOperationException("legacy item return requires reconciliation before retry key=" + operationKey);
			}
			if (restore && !storageReturn && (payload.Type == 2 || payload.Type == 3 || payload.Type == 7))
			{
				num = await RestoreLegacyEstateLifecycleAsync(operationKey, payload).ConfigureAwait(continueOnCapturedContext: false);
				storageReturn = true;
			}
			if (itemReturnSnaps != null)
			{
				if (!storageReturn || itemReturnSnaps.Count == 0 || lotRowVersion < 0)
				{
					throw new InvalidOperationException("item lifecycle effects incomplete key=" + operationKey);
				}
				await InventoryDomainService.ApplyLocalProjectionAsync(itemReturnSnaps).ConfigureAwait(continueOnCapturedContext: false);
				if (itemReturnDelivery != null)
				{
					if (itemReturnDelivery.BuyerUuid != payload.Owner || itemReturnDelivery.DeliveryKey != operationKey)
					{
						throw new InvalidOperationException("item lifecycle delivery mismatch key=" + operationKey);
					}
					await Manager.RefreshCommittedStorageAsync(payload.Owner, itemReturnDelivery).ConfigureAwait(continueOnCapturedContext: false);
				}
			}
			else if (storageReturn && num > 0)
			{
				await MarketStorageItems.HydrateCommittedEstateDeliveryAsync(payload.Owner, new MarketplaceAtomicDelivery.EstateDeliveryPayload
				{
					BuyerUuid = payload.Owner,
					LotType = payload.Type,
					PropertyData = payload.Data,
					DeliveryKey = operationKey,
					ProfileVersion = num
				}).ConfigureAwait(continueOnCapturedContext: false);
			}
			if (!(await Trigger.RunOnMainThreadAsync(() => (itemReturnSnaps == null) ? ProjectLotLifecycle(lotId, lotPayload, restore && !storageReturn) : Manager.ProjectCommittedItemReturn(lotId, payload, lotRowVersion), SqlExecutionScope.CurrentToken, "HandleProjectLifecycleOutboxAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Methods\\MarketplaceListingStore.cs", 1965).ConfigureAwait(continueOnCapturedContext: false)))
			{
				throw new InvalidOperationException("lot lifecycle projection deferred key=" + operationKey);
			}
			await MarkProjectedAsync(operationKey).ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (Exception arg)
		{
			Log.Write($"HandleProjectLifecycleOutboxAsync Exception: {arg}");
			throw;
		}
	}

	public static bool ProjectLotLifecycle(int lotId, string? lotPayloadJson, bool restoreToStorage)
	{
		if (lotId <= 0)
		{
			return false;
		}
		if (!Manager.MarketItems.TryGetValue(lotId, out MarketItem value) || value == null)
		{
			if (!restoreToStorage)
			{
				return true;
			}
			if (string.IsNullOrWhiteSpace(lotPayloadJson))
			{
				return true;
			}
			LotPayload lotPayload;
			try
			{
				lotPayload = JsonConvert.DeserializeObject<LotPayload>(lotPayloadJson);
			}
			catch
			{
				return false;
			}
			if (lotPayload == null)
			{
				return true;
			}
			value = new MarketItem
			{
				Id = lotId,
				Owner = lotPayload.Owner,
				Type = (LotType)lotPayload.Type,
				Data = InventoryItemRetirement.ResolveLotData(lotPayload.Type, lotPayload.Data),
				Cost = lotPayload.Cost,
				Comment = (lotPayload.Comment ?? ""),
				Photos = (lotPayload.Photos ?? new List<string>())
			};
			if (DateTime.TryParse(lotPayload.CreateDate, out var result))
			{
				value.CreateDate = result;
			}
			if (DateTime.TryParse(lotPayload.EndDate, out var result2))
			{
				value.EndDate = result2;
			}
			if (!Manager.MarketItems.TryAdd(lotId, value))
			{
				return true;
			}
			Manager.NoteLiveMarketProperty(value.Type, value.Data, value.Id);
			Manager.NoteInventoryListing(value);
		}
		LotDeleteMode mode = ((!restoreToStorage) ? LotDeleteMode.RemoveOnly : LotDeleteMode.RestoreToStorage);
		return Manager.DeleteMarketLot(value, mode);
	}

	public static bool ProjectLotMutation(int lotId, string? lotPayloadJson, int rowVersion = -1)
	{
		if (lotId <= 0 || string.IsNullOrWhiteSpace(lotPayloadJson))
		{
			return false;
		}
		if (!Manager.MarketItems.TryGetValue(lotId, out MarketItem value) || value == null)
		{
			return TryProjectLot(lotId, lotPayloadJson);
		}
		LotPayload lotPayload;
		try
		{
			lotPayload = JsonConvert.DeserializeObject<LotPayload>(lotPayloadJson);
		}
		catch
		{
			return false;
		}
		if (lotPayload == null)
		{
			return false;
		}
		if (InventoryItemRetirement.IsRemovedLotData(lotPayload.Type, lotPayload.Data))
		{
			return Manager.DeleteMarketLot(value, LotDeleteMode.RemoveOnly);
		}
		string data = value.Data;
		value.Cost = lotPayload.Cost;
		value.Comment = lotPayload.Comment ?? "";
		value.Photos = lotPayload.Photos ?? new List<string>();
		value.Data = InventoryItemRetirement.ResolveLotData(lotPayload.Type, lotPayload.Data);
		Manager.RetargetLiveMarketProperty(value.Type, data, value.Data, value.Id);
		Manager.RetargetInventoryListing(value, data);
		if (DateTime.TryParse(lotPayload.EndDate, out var result))
		{
			value.EndDate = result;
			Manager.NoteLotSchedule(value);
		}
		if (rowVersion > 0)
		{
			value.RowVersion = rowVersion;
		}
		Manager.UpdateItem("main", value.Type, value.Id);
		return true;
	}

	public static void ProjectStorageEntryRemoved(int uuid, LotType lotType, string propertyData, int profileVersion)
	{
		if (uuid <= 0 || string.IsNullOrEmpty(propertyData) || profileVersion <= 0)
		{
			return;
		}
		using (PlayerSyncLocks.AcquireCharacterLock(uuid))
		{
			if (Manager.TryGetUserProfile(uuid, out UserProfile profile) && profile != null && profile.StorageVersion < profileVersion)
			{
				StorageItem storageItem = profile.Storage.FirstOrDefault((StorageItem x) => x.Type == lotType && x.Data == propertyData);
				if (storageItem != null)
				{
					profile.RemoveItem(storageItem, updateStorage: false, persist: false);
				}
				profile.StorageVersion = profileVersion;
			}
		}
	}

	private static async Task<int> ReadVehicleOwnerForUpdateAsync(MySqlConnection connection, MySqlTransaction tx, int vehicleId)
	{
		int result;
		await using (MySqlCommand cmd = new MySqlCommand("SELECT `owner_uuid` FROM `vehicles` WHERE `auto_id`=@id LIMIT 1 FOR UPDATE", connection, tx))
		{
			cmd.Parameters.AddWithValue("@id", vehicleId);
			object obj = await cmd.ExecuteScalarAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			result = ((obj == null || obj == DBNull.Value) ? (-1) : Convert.ToInt32(obj));
		}
		return result;
	}

	private static bool TryPlanItemHold(List<ItemLedger.SlotSnap> slots, int itemId, string? itemData, int count, out List<ItemHoldStep> steps)
	{
		steps = new List<ItemHoldStep>();
		if (slots == null || count <= 0)
		{
			return false;
		}
		int num = count;
		foreach (ItemLedger.SlotSnap item in slots.OrderBy((ItemLedger.SlotSnap s) => s.AutoId))
		{
			if (num <= 0)
			{
				break;
			}
			if (item.ItemId == itemId && item.Count >= 1 && item.SlotId >= 0 && string.Equals(item.Data ?? "", itemData ?? "", StringComparison.Ordinal))
			{
				int num2 = Math.Min(num, item.Count);
				steps.Add(new ItemHoldStep
				{
					SqlId = item.AutoId,
					Slot = item.SlotId,
					Take = num2,
					SlotCount = item.Count
				});
				num -= num2;
			}
		}
		if (num != 0 || steps.Count == 0)
		{
			steps = new List<ItemHoldStep>();
			return false;
		}
		return true;
	}

	private static string HashPlan(List<ItemHoldStep> steps)
	{
		string s = string.Join("|", steps.Select((ItemHoldStep itemHoldStep) => $"{itemHoldStep.SqlId}:{itemHoldStep.SlotCount}:{itemHoldStep.Take}"));
		using SHA256 sHA = SHA256.Create();
		byte[] array = sHA.ComputeHash(Encoding.UTF8.GetBytes(s));
		StringBuilder stringBuilder = new StringBuilder(24);
		for (int num = 0; num < 12; num++)
		{
			stringBuilder.Append(array[num].ToString("x2"));
		}
		return stringBuilder.ToString();
	}

	public static bool TryProjectEstateResult(EstateCreateResult result)
	{
		if (result == null || !result.Ok || result.LotId <= 0)
		{
			return false;
		}
		return TryProjectLot(result.LotId, result.LotPayloadJson, result.OperationKey);
	}

	public static void ProjectVehicleCleared(int vehicleId)
	{
		if (vehicleId > 0)
		{
			NeptuneEvo.VehicleData.Models.VehicleData vehicleToAutoId = VehicleManager.GetVehicleToAutoId(vehicleId);
			if (vehicleToAutoId != null && !VehicleManager.IsVehicleClearedForMarketplace(vehicleToAutoId))
			{
				int ownerUuid = vehicleToAutoId.OwnerUuid;
				MarketplaceOwnership.ProjectClear(OwnershipAssetKind.vehicle, vehicleId, ownerUuid);
			}
		}
	}

	public static bool TryProjectLot(int lotId, string? lotPayloadJson, string? operationKey = null)
	{
		if (lotId <= 0 || string.IsNullOrWhiteSpace(lotPayloadJson))
		{
			return false;
		}
		if (Manager.MarketItems.ContainsKey(lotId))
		{
			Manager.NoteAllocatedLotId(lotId);
			return true;
		}
		LotPayload lotPayload;
		try
		{
			lotPayload = JsonConvert.DeserializeObject<LotPayload>(lotPayloadJson);
		}
		catch
		{
			return false;
		}
		if (lotPayload == null || !Enum.IsDefined(typeof(LotType), lotPayload.Type))
		{
			return false;
		}
		if (!DateTime.TryParse(lotPayload.CreateDate, out var result))
		{
			result = ServerTime.NowMsk;
		}
		if (!DateTime.TryParse(lotPayload.EndDate, out var result2))
		{
			result2 = result.AddHours(1.0);
		}
		return Manager.TryProjectLot(new MarketItem
		{
			Id = lotId,
			Type = (LotType)lotPayload.Type,
			Data = InventoryItemRetirement.ResolveLotData(lotPayload.Type, lotPayload.Data),
			Cost = lotPayload.Cost,
			CreateDate = result,
			EndDate = result2,
			Comment = (lotPayload.Comment ?? ""),
			Photos = (lotPayload.Photos ?? new List<string>()),
			Owner = lotPayload.Owner,
			Views = (lotPayload.Views ?? new List<int>()),
			Favourites = (lotPayload.Favourites ?? new List<int>())
		});
	}

	public static async Task<bool> TryForwardCompleteOrphanAsync(string propertyType, int propertyId, int sellerUuid)
	{
		if (propertyId <= 0 || sellerUuid <= 0)
		{
			return false;
		}
		if (!Enum.TryParse<OwnershipAssetKind>(propertyType, ignoreCase: true, out var kind))
		{
			return false;
		}
		string operationKey = await ReadLatestListingOperationKeyAsync(propertyType, propertyId, sellerUuid).ConfigureAwait(continueOnCapturedContext: false);
		if (string.IsNullOrEmpty(operationKey))
		{
			return false;
		}
		var (text, payloadJson, listingMeta) = await ReadListingAsync(operationKey).ConfigureAwait(continueOnCapturedContext: false);
		if (string.IsNullOrEmpty(text))
		{
			return false;
		}
		int lotId = listingMeta?.LotId ?? 0;
		if (string.IsNullOrWhiteSpace(payloadJson))
		{
			return false;
		}
		if (text == "pending")
		{
			LotPayload payload = JsonConvert.DeserializeObject<LotPayload>(payloadJson);
			if (payload == null)
			{
				return false;
			}
			long feeAmount = listingMeta?.FeeAmount ?? 0;
			string feeDebitKey = listingMeta?.FeeDebitKey;
			int bankId = 0;
			if (feeAmount > 0)
			{
				bankId = await ReadCharacterBankIdAsync(sellerUuid).ConfigureAwait(continueOnCapturedContext: false);
				if (bankId <= 0)
				{
					EconomyIntegrityDiagnostics.AlertOperational("market_orphan_fee_bank_missing", $"op={operationKey} seller={sellerUuid} fee={feeAmount}");
					return false;
				}
			}
			EstateCreateResult estateCreateResult = await TryCommitCreateEstateAsync(kind, propertyId, sellerUuid, bankId, feeAmount, payload).ConfigureAwait(continueOnCapturedContext: false);
			if (!estateCreateResult.Ok)
			{
				EconomyIntegrityDiagnostics.AlertOperational("market_orphan_forward_failed", $"op={operationKey} seller={sellerUuid} fee={feeAmount} bank={bankId} feeKey={feeDebitKey}");
				return false;
			}
			lotId = estateCreateResult.LotId;
			payloadJson = estateCreateResult.LotPayloadJson;
		}
		else
		{
			lotId = await EnsureLotRowAsync(operationKey, lotId, payloadJson).ConfigureAwait(continueOnCapturedContext: false);
			if (lotId <= 0)
			{
				return false;
			}
		}
		await Trigger.RunOnMainThreadAsync(() =>
		{
			MarketplaceOwnership.ProjectClear(kind, propertyId, sellerUuid);
			TryProjectLot(lotId, payloadJson, operationKey);
		}, "TryForwardCompleteOrphanAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Methods\\MarketplaceListingStore.cs", 2280).ConfigureAwait(continueOnCapturedContext: false);
		await MarkProjectedAsync(operationKey).ConfigureAwait(continueOnCapturedContext: false);
		return true;
	}

	private static async Task<int> EnsureLotRowAsync(string operationKey, int lotId, string payloadJson)
	{
		bool flag = lotId > 0;
		if (flag)
		{
			flag = await LotRowExistsAsync(lotId).ConfigureAwait(continueOnCapturedContext: false);
		}
		if (flag)
		{
			return lotId;
		}
		LotPayload payload = JsonConvert.DeserializeObject<LotPayload>(payloadJson);
		if (payload == null)
		{
			return 0;
		}
		return await EconomyWriteCoordinator.RunAsync(new string[1] { "marketplace:lotseq" }, async () =>
		{
			MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
			int result;
			await using (MySqlConnection connection = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase)))
			{
				await connection.OpenAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
				int num2;
				await using (MySqlTransaction tx = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
				{
					try
					{
						int num;
						await using (MySqlCommand existingLot = new MySqlCommand("SELECT `id` FROM `e-dev_marketplace-items` WHERE `listing_operation_key`=@k LIMIT 1", connection, tx))
						{
							existingLot.Parameters.AddWithValue("@k", operationKey);
							object obj = await existingLot.ExecuteScalarAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
							if (obj != null && obj != DBNull.Value)
							{
								int id = Convert.ToInt32(obj);
								await StoreLotIdInTxAsync(connection, tx, operationKey, id, promote: false).ConfigureAwait(continueOnCapturedContext: false);
								await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
								num = id;
								goto IL_047d;
							}
						}
						int newLotId;
						if (lotId > 0)
						{
							newLotId = lotId;
						}
						else
						{
							await using MySqlCommand existingLot = new MySqlCommand("SELECT COALESCE(MAX(`id`),0) FROM `e-dev_marketplace-items`", connection, tx);
							newLotId = Convert.ToInt32(await existingLot.ExecuteScalarAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false)) + 1;
						}
						await using (MySqlCommand existingLot = new MySqlCommand("INSERT INTO `e-dev_marketplace-items` (`id`,`listing_operation_key`,`owner`,`type`,`data`,`cost`,`createDate`,`endDate`,`views`,`favourites`,`comment`,`photos`) VALUES (@id,@lok,@owner,@type,@data,@cost,@createDate,@endDate,@views,@favourites,@comment,@photos)", connection, tx))
						{
							existingLot.Parameters.AddWithValue("@id", newLotId);
							existingLot.Parameters.AddWithValue("@lok", operationKey);
							existingLot.Parameters.AddWithValue("@owner", payload.Owner);
							existingLot.Parameters.AddWithValue("@type", payload.Type);
							existingLot.Parameters.AddWithValue("@data", InventoryItemRetirement.ResolveLotData(payload.Type, payload.Data) ?? "");
							existingLot.Parameters.AddWithValue("@cost", payload.Cost);
							existingLot.Parameters.AddWithValue("@createDate", payload.CreateDate);
							existingLot.Parameters.AddWithValue("@endDate", payload.EndDate);
							existingLot.Parameters.AddWithValue("@views", JsonConvert.SerializeObject(payload.Views ?? new List<int>()));
							existingLot.Parameters.AddWithValue("@favourites", JsonConvert.SerializeObject(payload.Favourites ?? new List<int>()));
							existingLot.Parameters.AddWithValue("@comment", TruncateComment(payload.Comment));
							existingLot.Parameters.AddWithValue("@photos", JsonConvert.SerializeObject(payload.Photos ?? new List<string>()));
							await existingLot.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
						}
						await StoreLotIdInTxAsync(connection, tx, operationKey, newLotId, promote: true).ConfigureAwait(continueOnCapturedContext: false);
						await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
						num2 = newLotId;
						goto end_IL_01d8;
						IL_047d:
						num2 = num;
						end_IL_01d8:;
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
				result = num2;
			}
			return result;
		}).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static async Task RequireApplyListingItemSnapsAsync(string operationKey, string listingKind, ListingMeta? meta)
	{
		if (string.Equals(listingKind, "item", StringComparison.Ordinal) || string.Equals(listingKind, "clothes", StringComparison.Ordinal))
		{
			string text = meta?.ItemEffectsJson;
			if (string.IsNullOrWhiteSpace(text))
			{
				throw new InvalidOperationException("listing item snaps missing key=" + operationKey);
			}
			string text2 = text.TrimStart();
			if (text2.Length == 0 || text2[0] != '[')
			{
				throw new InvalidOperationException("listing item snaps not array key=" + operationKey);
			}
			List<ItemLedger.MutationSnap> list;
			try
			{
				list = JsonConvert.DeserializeObject<List<ItemLedger.MutationSnap>>(text);
			}
			catch (Exception innerException)
			{
				throw new InvalidOperationException("listing item snaps corrupt key=" + operationKey, innerException);
			}
			if (list == null || list.Count == 0)
			{
				throw new InvalidOperationException("listing item snaps empty key=" + operationKey);
			}
			await InventoryDomainService.ApplyLocalProjectionAsync(list).ConfigureAwait(continueOnCapturedContext: false);
		}
	}

	private static async Task HandleProjectOutboxAsync(string? payloadJson)
	{
		if (string.IsNullOrWhiteSpace(payloadJson))
		{
			return;
		}
		try
		{
			JObject jObject = JObject.Parse(payloadJson);
			string operationKey = jObject.Value<string>("operation_key") ?? "";
			int lotId = jObject.Value<int?>("lot_id").GetValueOrDefault();
			string listingKind = jObject.Value<string>("listing_kind") ?? "";
			string propertyType = jObject.Value<string>("property_type") ?? "";
			int propertyId = jObject.Value<int?>("property_id").GetValueOrDefault();
			int sellerUuid = jObject.Value<int?>("seller_uuid").GetValueOrDefault();
			int fromOwner = jObject.Value<int?>("from_owner").GetValueOrDefault(sellerUuid);
			int profileVersion = jObject.Value<int?>("profile_version").GetValueOrDefault();
			string propertyData = jObject.Value<string>("property_data") ?? "";
			if (string.IsNullOrWhiteSpace(operationKey) || lotId <= 0)
			{
				return;
			}
			var (a, lotPayload, meta) = await ReadListingAsync(operationKey).ConfigureAwait(continueOnCapturedContext: false);
			if (string.Equals(a, "projected", StringComparison.OrdinalIgnoreCase) || string.Equals(a, "completed", StringComparison.OrdinalIgnoreCase))
			{
				return;
			}
			await RequireApplyListingItemSnapsAsync(operationKey, listingKind, meta).ConfigureAwait(continueOnCapturedContext: false);
			await Trigger.RunOnMainThreadAsync(() =>
			{
				if (Enum.TryParse<OwnershipAssetKind>(propertyType, ignoreCase: true, out var result) && propertyId > 0 && fromOwner > 0)
				{
					MarketplaceOwnership.ProjectClear(result, propertyId, fromOwner);
				}
				else if (listingKind == "vehicle" && propertyId > 0)
				{
					ProjectVehicleCleared(propertyId);
				}
				if (sellerUuid > 0 && profileVersion > 0 && !string.IsNullOrEmpty(propertyData) && Enum.TryParse<LotType>(listingKind, ignoreCase: true, out var result2))
				{
					ProjectStorageEntryRemoved(sellerUuid, result2, propertyData, profileVersion);
				}
				TryProjectLot(lotId, lotPayload, operationKey);
			}, "HandleProjectOutboxAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Methods\\MarketplaceListingStore.cs", 2434).ConfigureAwait(continueOnCapturedContext: false);
			await MarkProjectedAsync(operationKey).ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (Exception arg)
		{
			Log.Write($"HandleProjectOutboxAsync Exception: {arg}");
			throw;
		}
	}

	private static async Task MarkProjectedAsync(string operationKey)
	{
		using MySqlCommand cmd = new MySqlCommand("UPDATE `economy_ops` SET `status`='projected', `updated_at`=@now WHERE `op_key`=@k AND `status` IN ('committed','projected')");
		cmd.Parameters.AddWithValue("@now", ServerTime.NowMsk);
		cmd.Parameters.AddWithValue("@k", operationKey);
		await MySQL.QueryAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
		using MySqlCommand done = new MySqlCommand("UPDATE `economy_ops` SET `status`='completed', `completed_at`=@now, `updated_at`=@now WHERE `op_key`=@k AND `status`='projected'");
		done.Parameters.AddWithValue("@now", ServerTime.NowMsk);
		done.Parameters.AddWithValue("@k", operationKey);
		await MySQL.QueryAsync(done).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static async Task<bool> LotRowExistsAsync(int lotId)
	{
		using MySqlCommand cmd = new MySqlCommand("SELECT 1 FROM `e-dev_marketplace-items` WHERE `id`=@id LIMIT 1");
		cmd.Parameters.AddWithValue("@id", lotId);
		using DataTable dataTable = await MySQL.QueryReadAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
		return dataTable != null && dataTable.Rows.Count > 0;
	}

	public static async Task<bool> HasActiveLotForPropertyAsync(LotType lotType, string propertyData)
	{
		if (string.IsNullOrEmpty(propertyData))
		{
			return false;
		}
		using MySqlCommand cmd = new MySqlCommand("SELECT 1 FROM `e-dev_marketplace-items` WHERE `type`=@t AND `data`=@d LIMIT 1");
		cmd.Parameters.AddWithValue("@t", (int)lotType);
		cmd.Parameters.AddWithValue("@d", propertyData);
		using DataTable dataTable = await MySQL.ReadAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
		return dataTable.Rows.Count > 0;
	}

	public static async Task<bool> HasActiveAuctionForPropertyAsync(LotType lotType, string propertyData)
	{
		if (string.IsNullOrEmpty(propertyData))
		{
			return false;
		}
		using MySqlCommand cmd = new MySqlCommand("SELECT 1 FROM `e-dev_marketplace-auction` WHERE `type`=@t AND `data`=@d AND `settlement_status` IN (@active,@settling) LIMIT 1");
		cmd.Parameters.AddWithValue("@t", (int)lotType);
		cmd.Parameters.AddWithValue("@d", propertyData);
		cmd.Parameters.AddWithValue("@active", "active");
		cmd.Parameters.AddWithValue("@settling", "settling");
		using DataTable dataTable = await MySQL.ReadAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
		return dataTable.Rows.Count > 0;
	}

	public static async Task<bool> HasBlockingMarketPresenceAsync(LotType lotType, string propertyData)
	{
		bool flag = await HasActiveLotForPropertyAsync(lotType, propertyData).ConfigureAwait(continueOnCapturedContext: false);
		if (!flag)
		{
			flag = await HasActiveAuctionForPropertyAsync(lotType, propertyData).ConfigureAwait(continueOnCapturedContext: false);
		}
		return flag;
	}

	public static async Task<bool> HasActiveLotForPropertyInTxAsync(MySqlConnection connection, MySqlTransaction tx, LotType lotType, string propertyData)
	{
		if (string.IsNullOrEmpty(propertyData))
		{
			return false;
		}
		bool result;
		await using (MySqlCommand cmd = new MySqlCommand("SELECT 1 FROM `e-dev_marketplace-items` WHERE `type`=@t AND `data`=@d LIMIT 1 FOR UPDATE", connection, tx))
		{
			cmd.Parameters.AddWithValue("@t", (int)lotType);
			cmd.Parameters.AddWithValue("@d", propertyData);
			object obj = await cmd.ExecuteScalarAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			result = obj != null && obj != DBNull.Value;
		}
		return result;
	}

	public static async Task<bool> HasActiveAuctionForPropertyInTxAsync(MySqlConnection connection, MySqlTransaction tx, LotType lotType, string propertyData)
	{
		if (string.IsNullOrEmpty(propertyData))
		{
			return false;
		}
		bool result;
		await using (MySqlCommand cmd = new MySqlCommand("SELECT 1 FROM `e-dev_marketplace-auction` WHERE `type`=@t AND `data`=@d AND `settlement_status` IN (@active,@settling) LIMIT 1 FOR UPDATE", connection, tx))
		{
			cmd.Parameters.AddWithValue("@t", (int)lotType);
			cmd.Parameters.AddWithValue("@d", propertyData);
			cmd.Parameters.AddWithValue("@active", "active");
			cmd.Parameters.AddWithValue("@settling", "settling");
			object obj = await cmd.ExecuteScalarAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			result = obj != null && obj != DBNull.Value;
		}
		return result;
	}

	private static async Task<int> ReadCharacterBankIdAsync(int uuid)
	{
		if (uuid <= 0)
		{
			return 0;
		}
		using MySqlCommand cmd = new MySqlCommand("SELECT `bank` FROM `characters` WHERE `uuid`=@u LIMIT 1");
		cmd.Parameters.AddWithValue("@u", uuid);
		using DataTable dataTable = await MySQL.QueryReadAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
		if (dataTable == null || dataTable.Rows.Count == 0 || dataTable.Rows[0][0] == DBNull.Value)
		{
			return 0;
		}
		return Convert.ToInt32(dataTable.Rows[0][0]);
	}

	private static string TruncateComment(string? comment)
	{
		if (string.IsNullOrEmpty(comment))
		{
			return string.Empty;
		}
		comment = comment.Trim();
		if (comment.Length <= 200)
		{
			return comment;
		}
		return comment.Substring(0, 200);
	}

	private static string EscapeJson(string value)
	{
		return value.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("\"", "\\\"", StringComparison.Ordinal);
	}
}
