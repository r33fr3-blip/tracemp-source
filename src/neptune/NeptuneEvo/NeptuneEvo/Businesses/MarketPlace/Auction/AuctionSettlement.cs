using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Database;
using MySqlConnector;
using NeptuneEvo.Businesses.MarketPlace.Auction.Classes;
using NeptuneEvo.Businesses.MarketPlace.Classes;
using NeptuneEvo.Businesses.MarketPlace.Enums;
using NeptuneEvo.Businesses.MarketPlace.Methods;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.Handles;
using NeptuneEvo.Inventory;
using NeptuneEvo.MoneySystem;
using NeptuneEvo.Organizations;
using NeptuneEvo.Utils;
using Newtonsoft.Json;
using Redage.SDK;
using Redage.SDK.Models;

namespace NeptuneEvo.Businesses.MarketPlace.Auction;

public static class AuctionSettlement
{
	private sealed class AuctionPeek
	{
		public List<BetData> Bets = new List<BetData>();

		public string Status = "active";

		public LotType Type;

		public string? Data;
	}

	private sealed class AuctionPeekFull
	{
		public int Id;

		public LotType Type;

		public string? Data;

		public List<BetData> Bets = new List<BetData>();

		public DateTime EndDate;
	}

	private sealed class SettlementPayload
	{
		public int AuctionId;

		public int WinnerUuid;

		public int BetSeq;

		public int BankId;

		public long Amount;

		public int LotType;

		public string? Data;

		public string PayloadHash = "";
	}

	private sealed class WipeBidAudit
	{
		public ulong WipeJobId;

		public int AuctionId;

		public int TargetUuid;

		public int BetSeq;

		public int BankId;

		public long Amount;

		public DateTime NewEnd;
	}

	public const string StatusActive = "active";

	public const string StatusSettling = "settling";

	public const string StatusCompleted = "completed";

	public const string StatusCancelled = "cancelled";

	public const string EffectScope = "marketplace_auction";

	public const string OutboxEstatePrefix = "marketplace:auction:estate:";

	private static readonly nLog Log = new nLog("MarketPlace.AuctionSettlement");

	private static int _handlersRegistered;

	private static int _recoveryRunning;

	private static int _recoveryTimerStarted;

	public static void RegisterOutboxHandlers()
	{
		if (Interlocked.Exchange(ref _handlersRegistered, 1) == 0)
		{
			EconomyEffects.Register("marketplace:auction:estate:", HandleEstateDeliveryAsync);
			StartRecoveryTimer();
		}
	}

	private static void StartRecoveryTimer()
	{
		if (Interlocked.Exchange(ref _recoveryTimerStarted, 1) == 0)
		{
			Timers.Start("auctionSettlementRecovery", 15000, KickSettlementRecovery);
		}
	}

	public static void KickSettlementRecovery()
	{
		if (!Admin.IsServerStoping && !WorldBootGate.ShouldPauseBackgroundWorkers && Interlocked.CompareExchange(ref _recoveryRunning, 1, 0) == 0 && Trigger.SetDurabilityTask(async (CancellationToken ct) =>
		{
			try
			{
				await RecoverSettlementsAsync().ConfigureAwait(continueOnCapturedContext: false);
			}
			catch (Exception arg)
			{
				Log.Write($"RecoverSettlementsAsync: {arg}", nLog.Type.Error);
			}
			finally
			{
				Interlocked.Exchange(ref _recoveryRunning, 0);
			}
		}, "auction-settlement-recovery", -1, default, 0, TaskQueueWorkPolicy.SingleFlightJoin, "KickSettlementRecovery", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Auction\\AuctionSettlement.cs", 89) != TaskQueueAdmitResult.Accepted)
		{
			Interlocked.Exchange(ref _recoveryRunning, 0);
		}
	}

	public static void KickSettlementRecovery(int auctionId, string status)
	{
		if (auctionId > 0 && (!(status != "settling") || !(status != "completed")))
		{
			KickSettlementRecovery();
		}
	}

	public static int ResolveCharacterBankId(int uuid)
	{
		if (uuid <= 0)
		{
			return 0;
		}
		if (Thread.CurrentThread.Name == "Main")
		{
			ExtPlayer playerByUUID = Main.GetPlayerByUUID(uuid);
			if (playerByUUID != null && Main.SafeEntityExists(playerByUUID))
			{
				CharacterData characterData = playerByUUID.GetCharacterData();
				if (characterData != null && characterData.Bank > 0 && Bank.AccountExists(characterData.Bank))
				{
					return characterData.Bank;
				}
			}
			return 0;
		}
		try
		{
			using MySqlCommand mySqlCommand = new MySqlCommand("SELECT `bank` FROM `characters` WHERE `uuid`=@uuid LIMIT 1");
			mySqlCommand.Parameters.AddWithValue("@uuid", uuid);
			using DataTable dataTable = MySQL.QueryRead(mySqlCommand);
			if (dataTable == null || dataTable.Rows.Count == 0)
			{
				return 0;
			}
			int num = Convert.ToInt32(dataTable.Rows[0]["bank"]);
			if (num <= 0)
			{
				return 0;
			}
			Bank.EnsureAccountLoaded(num);
			return Bank.AccountExists(num) ? num : 0;
		}
		catch (Exception arg)
		{
			Log.Write($"ResolveCharacterBankId uuid={uuid}: {arg}", nLog.Type.Error);
			return 0;
		}
	}

	public static bool MigrateBetsInPlace(AuctionItem item, out bool currentBetUnresolved)
	{
		currentBetUnresolved = false;
		if (item?.Bets == null)
		{
			return false;
		}
		bool result = false;
		for (int i = 0; i < item.Bets.Count; i++)
		{
			BetData betData = item.Bets[i];
			if (betData == null)
			{
				continue;
			}
			int num = i + 1;
			if (betData.BetSeq != num)
			{
				betData.BetSeq = num;
				result = true;
			}
			if (betData.BankId <= 0)
			{
				int num2 = ResolveCharacterBankId(betData.Author);
				if (num2 > 0)
				{
					betData.BankId = num2;
					result = true;
				}
			}
		}
		BetData currentBet = item.CurrentBet;
		if (currentBet != null && currentBet.BankId <= 0)
		{
			currentBetUnresolved = true;
		}
		return result;
	}

	public static void PersistMigratedAuction(AuctionItem item, int nextBetSeq)
	{
		using MySqlCommand mySqlCommand = new MySqlCommand();
		mySqlCommand.CommandText = "UPDATE `e-dev_marketplace-auction` SET `bets`=@bets, `next_bet_seq`=@seq WHERE `id`=@id AND `settlement_status`=@st";
		mySqlCommand.Parameters.AddWithValue("@bets", JsonConvert.SerializeObject(item.Bets));
		mySqlCommand.Parameters.AddWithValue("@seq", nextBetSeq);
		mySqlCommand.Parameters.AddWithValue("@id", item.Id);
		mySqlCommand.Parameters.AddWithValue("@st", "active");
		MySQL.Query(mySqlCommand);
	}

	public static void DurableCancelLegacyUnresolved(AuctionItem item)
	{
		BetData currentBet = item.CurrentBet;
		if (currentBet == null)
		{
			return;
		}
		int num = ((currentBet.BetSeq > 0) ? currentBet.BetSeq : item.Bets.Count);
		long amount = currentBet.NewBet;
		int author = currentBet.Author;
		int auctionId = item.Id;
		string betsJson = JsonConvert.SerializeObject(item.Bets);
		if (amount <= 0 || author <= 0)
		{
			return;
		}
		string creditKey = $"auction:legacy-refund:{auctionId}:{num}:{author}";
		EconomyGrants.ScheduleCharacterCredit(creditKey, async (CancellationToken ct) =>
		{
			using (SqlExecutionScope.Enter(ct))
			{
				return await EconomyWriteCoordinator.RunAsync(new string[2]
				{
					EconomyWriteCoordinator.Auction(auctionId),
					EconomyWriteCoordinator.Character(author)
				}, async () =>
				{
					MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
					bool result;
					await using (MySqlConnection connection = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase)))
					{
						await connection.OpenAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
						bool flag;
						await using (MySqlTransaction tx = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct).ConfigureAwait(continueOnCapturedContext: false))
						{
							try
							{
								await SqlTransactionTables.RequireInnoDbAsync(connection, tx, ct, "e-dev_marketplace-auction", "economy_ledger").ConfigureAwait(continueOnCapturedContext: false);
								await using MySqlCommand cmd = new MySqlCommand("UPDATE `e-dev_marketplace-auction` SET `settlement_status`=@st, `settlement_key`=@sk, `settlement_error`=@err, `settlement_version`=`settlement_version`+1, `bets`=@bets WHERE `id`=@id AND `settlement_status`=@active", connection, tx);
								cmd.Parameters.AddWithValue("@st", "cancelled");
								cmd.Parameters.AddWithValue("@sk", $"legacy-cancel:{auctionId}");
								cmd.Parameters.AddWithValue("@err", "current bet bank unresolved");
								cmd.Parameters.AddWithValue("@bets", betsJson);
								cmd.Parameters.AddWithValue("@id", auctionId);
								cmd.Parameters.AddWithValue("@active", "active");
								if (await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(continueOnCapturedContext: false) == 1 && !(await EconomyLedger.EnqueueInTransaction(connection, tx, creditKey, "character", author, amount, "auction_legacy_refund", requireFunds: false, null, null, "cash", ct).ConfigureAwait(continueOnCapturedContext: false)))
								{
									throw new InvalidOperationException($"Legacy auction refund enqueue failed auction={auctionId}");
								}
								await tx.CommitAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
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
							flag = await EconomyLedger.DrainCharacterAsync(author).ConfigureAwait(continueOnCapturedContext: false);
						}
						result = flag;
					}
					return result;
				}).ConfigureAwait(continueOnCapturedContext: false);
			}
		}, new DurableWorkOptions
		{
			OwnerUuid = author,
			MaxAttempts = int.MaxValue
		});
		string text = $"[Auction] legacy cancel #{auctionId}: current bet author={author} amount={amount} bank unresolved; cash refund queued";
		Log.Write(text, nLog.Type.Warn);
		Trigger.SendToAdmins(1, "!{#FFB833}[A] " + text, 0);
		Main.SendDiscordAlert(text);
	}

	public static void EnqueueCancelActiveAuction(int auctionId, string reason, string? notifyMessage = null, bool refundCurrentBet = true, AuctionCancelMode mode = AuctionCancelMode.SettlingIfNeeded)
	{
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			if (await CancelActiveAuctionAsync(auctionId, reason, notifyMessage, refundCurrentBet, mode).ConfigureAwait(continueOnCapturedContext: false) == AuctionCancelResult.Error)
			{
				throw new InvalidOperationException($"auction cancel failed id={auctionId} reason={reason}");
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "EnqueueCancelActiveAuction", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Auction\\AuctionSettlement.cs", 277) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("AuctionSettlement admit rejected");
		}
	}

	public static async Task<AuctionCancelResult> CancelActiveAuctionAsync(int auctionId, string reason, string? notifyMessage = null, bool refundCurrentBet = true, AuctionCancelMode mode = AuctionCancelMode.SettlingIfNeeded)
	{
		if (auctionId <= 0)
		{
			return AuctionCancelResult.Error;
		}
		try
		{
			AuctionPeek peek = await PeekAuctionRowAsync(auctionId).ConfigureAwait(continueOnCapturedContext: false);
			if (peek == null)
			{
				return AuctionCancelResult.NotFound;
			}
			if (mode == AuctionCancelMode.ActiveOnly)
			{
				if (peek.Status != "active")
				{
					return AuctionCancelResult.NotActive;
				}
			}
			else if (peek.Status != "active" && peek.Status != "settling")
			{
				return AuctionCancelResult.NotActive;
			}
			bool doRefund = refundCurrentBet;
			bool flag = doRefund && peek.Status == "settling";
			if (flag)
			{
				flag = await HasAppliedDeliveryForAuctionAsync(auctionId).ConfigureAwait(continueOnCapturedContext: false);
			}
			if (flag)
			{
				doRefund = false;
			}
			BetData betData = ((peek.Bets.Count == 0) ? null : peek.Bets[peek.Bets.Count - 1]);
			int bankId = betData?.BankId ?? 0;
			List<string> list = new List<string> { EconomyWriteCoordinator.Auction(auctionId) };
			if (doRefund && betData != null && betData.NewBet > 0 && bankId > 0)
			{
				list.Add(EconomyWriteCoordinator.Bank(bankId));
			}
			BetData refundBet = null;
			AuctionCancelResult auctionCancelResult = await EconomyWriteCoordinator.RunAsync(list, () => ExecuteCancelTxAsync(auctionId, reason, doRefund, bankId, mode)).ConfigureAwait(continueOnCapturedContext: false);
			if (auctionCancelResult != AuctionCancelResult.Ok)
			{
				return auctionCancelResult;
			}
			if (doRefund && bankId > 0)
			{
				await EconomyLedger.DrainBankAsync(bankId).ConfigureAwait(continueOnCapturedContext: false);
			}
			await Trigger.RunOnMainThreadAsync(() =>
			{
				lock (Manager.GetAuctionLotLock(auctionId))
				{
					if (AuctionManager.AuctionItems.TryRemove(auctionId, out AuctionItem value) && value != null)
					{
						refundBet = value.CurrentBet;
					}
				}
				AuctionManager.ClearLiveAuctionProperty(peek.Type, peek.Data, auctionId);
				Manager.UpdatePage("auction");
				if (!string.IsNullOrEmpty(notifyMessage) && refundBet != null && refundBet.Author > 0)
				{
					ExtPlayer playerByUUID = Main.GetPlayerByUUID(refundBet.Author);
					if (playerByUUID != null && Main.SafeEntityExists(playerByUUID))
					{
						Notify.Send(playerByUUID, NotifyType.Info, NotifyPosition.BottomCenter, notifyMessage, 3000);
					}
				}
			}, "CancelActiveAuctionAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Auction\\AuctionSettlement.cs", 336).ConfigureAwait(continueOnCapturedContext: false);
			return AuctionCancelResult.Ok;
		}
		catch (Exception arg)
		{
			Log.Write($"CancelActiveAuctionAsync id={auctionId}: {arg}", nLog.Type.Error);
			return AuctionCancelResult.Error;
		}
	}

	private static async Task<AuctionCancelResult> ExecuteCancelTxAsync(int auctionId, string reason, bool refundCurrentBet, int expectedBankId, AuctionCancelMode mode)
	{
		EconomyWriteCoordinator.AssertHeld(EconomyWriteCoordinator.Auction(auctionId));
		if (refundCurrentBet && expectedBankId > 0)
		{
			EconomyWriteCoordinator.AssertHeld(EconomyWriteCoordinator.Bank(expectedBankId));
		}
		MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
		AuctionCancelResult result;
		await using (MySqlConnection connection = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase)))
		{
			await connection.OpenAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			AuctionCancelResult auctionCancelResult3;
			await using (MySqlTransaction tx = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
			{
				try
				{
					List<BetData> bets;
					string status;
					AuctionCancelResult auctionCancelResult2;
					await using (MySqlCommand select = new MySqlCommand("SELECT `bets`,`settlement_status` FROM `e-dev_marketplace-auction` WHERE `id`=@id FOR UPDATE", connection, tx))
					{
						select.Parameters.AddWithValue("@id", auctionId);
						AuctionCancelResult auctionCancelResult;
						await using (MySqlDataReader reader = await select.ExecuteReaderAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
						{
							if (!(await reader.ReadAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false)))
							{
								await reader.CloseAsync().ConfigureAwait(continueOnCapturedContext: false);
								await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
								auctionCancelResult = AuctionCancelResult.NotFound;
								goto IL_05be;
							}
							bets = JsonConvert.DeserializeObject<List<BetData>>(reader.IsDBNull(0) ? "[]" : reader.GetString(0)) ?? new List<BetData>();
							status = (reader.IsDBNull(1) ? "active" : reader.GetString(1));
						}
						goto end_IL_0293;
						IL_05be:
						auctionCancelResult2 = auctionCancelResult;
						goto IL_0690;
						end_IL_0293:;
					}
					if (mode == AuctionCancelMode.ActiveOnly)
					{
						if (!(status != "active"))
						{
							goto IL_07ed;
						}
						await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
						auctionCancelResult3 = AuctionCancelResult.NotActive;
					}
					else
					{
						if (!(status != "active") || !(status != "settling"))
						{
							goto IL_07ed;
						}
						await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
						auctionCancelResult3 = AuctionCancelResult.NotActive;
					}
					goto end_IL_024c;
					IL_07ed:
					bool doRefund = refundCurrentBet;
					bool flag = status == "settling";
					if (flag)
					{
						flag = await HasAppliedDeliveryForAuctionInTxAsync(connection, tx, auctionId).ConfigureAwait(continueOnCapturedContext: false);
					}
					bool deliveryApplied = flag;
					if (doRefund & deliveryApplied)
					{
						doRefund = false;
					}
					BetData betData = ((bets.Count == 0) ? null : bets[bets.Count - 1]);
					if (!doRefund || betData == null || betData.NewBet <= 0)
					{
						goto IL_0b5b;
					}
					if (betData.BankId <= 0 || betData.BetSeq <= 0)
					{
						await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
						auctionCancelResult3 = AuctionCancelResult.Error;
					}
					else if (betData.BankId != expectedBankId)
					{
						await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
						auctionCancelResult3 = AuctionCancelResult.Error;
					}
					else
					{
						string creditKey = $"auction:{auctionId}:refund:{ComputeRefundHash(auctionId, betData)}";
						if (await EconomyLedger.EnqueueInTransaction(connection, tx, creditKey, "bank", betData.BankId, betData.NewBet, "auction_" + reason).ConfigureAwait(continueOnCapturedContext: false))
						{
							goto IL_0b5b;
						}
						await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
						auctionCancelResult3 = AuctionCancelResult.Error;
					}
					goto end_IL_024c;
					IL_0b5b:
					bool flag2 = !deliveryApplied;
					string commandText;
					if (mode != AuctionCancelMode.ActiveOnly)
					{
						commandText = (flag2 ? "UPDATE `e-dev_marketplace-auction` SET `settlement_status`=@st, `settlement_key`=@sk, `settlement_error`=@err, `settlement_version`=`settlement_version`+1, `settlement_payload_json`=NULL WHERE `id`=@id AND `settlement_status` IN (@active,@settling)" : "UPDATE `e-dev_marketplace-auction` SET `settlement_status`=@st, `settlement_key`=@sk, `settlement_error`=@err, `settlement_version`=`settlement_version`+1 WHERE `id`=@id AND `settlement_status` IN (@active,@settling)");
					}
					else
					{
						commandText = (flag2 ? "UPDATE `e-dev_marketplace-auction` SET `settlement_status`=@st, `settlement_key`=@sk, `settlement_error`=@err, `settlement_version`=`settlement_version`+1, `settlement_payload_json`=NULL WHERE `id`=@id AND `settlement_status`=@active" : "UPDATE `e-dev_marketplace-auction` SET `settlement_status`=@st, `settlement_key`=@sk, `settlement_error`=@err, `settlement_version`=`settlement_version`+1 WHERE `id`=@id AND `settlement_status`=@active");
					}
					await using (MySqlCommand select = new MySqlCommand(commandText, connection, tx))
					{
						select.Parameters.AddWithValue("@st", "cancelled");
						select.Parameters.AddWithValue("@sk", $"cancel:{auctionId}:{reason}");
						select.Parameters.AddWithValue("@err", reason ?? "");
						select.Parameters.AddWithValue("@id", auctionId);
						select.Parameters.AddWithValue("@active", "active");
						if (mode != AuctionCancelMode.ActiveOnly)
						{
							select.Parameters.AddWithValue("@settling", "settling");
						}
						if (await select.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false) != 1)
						{
							await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
							auctionCancelResult2 = AuctionCancelResult.NotActive;
							goto IL_0e42;
						}
					}
					await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
					auctionCancelResult3 = AuctionCancelResult.Ok;
					goto end_IL_024c;
					IL_0e42:
					auctionCancelResult3 = auctionCancelResult2;
					goto end_IL_024c;
					IL_0690:
					auctionCancelResult3 = auctionCancelResult2;
					end_IL_024c:;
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
			result = auctionCancelResult3;
		}
		return result;
	}

	public static void EnqueueCancelAuctionsForProperty(LotType type, string? data, string reason = "property")
	{
		foreach (AuctionItem item in AuctionManager.FindAuctionsByProperty(type, data))
		{
			EnqueueCancelActiveAuction(item.Id, reason, $"Возврат ставки аукциона #{item.Id} (отмена)", refundCurrentBet: true, AuctionCancelMode.ActiveOnly);
		}
	}

	public static async Task PrepareWipeAuctionsAsync(ulong wipeJobId, int targetUuid, CharacterWipeJobs.WipePayload payload)
	{
		if (targetUuid <= 0 || payload == null)
		{
			return;
		}
		foreach (int item in payload.OwnBidAuctionIds.Distinct())
		{
			await StripTargetBidAsync(wipeJobId, item, targetUuid).ConfigureAwait(continueOnCapturedContext: false);
		}
		foreach (int item2 in payload.AssetAuctionIds.Distinct())
		{
			await CancelActiveAuctionAsync(item2, "wipe_asset", $"Возврат ставки аукциона #{item2} (очистка владельца)").ConfigureAwait(continueOnCapturedContext: false);
		}
	}

	private static async Task StripTargetBidAsync(ulong wipeJobId, int auctionId, int targetUuid)
	{
		AuctionPeek auctionPeek = await PeekAuctionRowAsync(auctionId).ConfigureAwait(continueOnCapturedContext: false);
		BetData current = ((auctionPeek?.Bets == null || auctionPeek.Bets.Count == 0) ? null : auctionPeek.Bets[auctionPeek.Bets.Count - 1]);
		if (current == null || current.Author != targetUuid)
		{
			return;
		}
		string key = EconomyWriteCoordinator.Auction(auctionId);
		string effectKey = $"wipe-bid:{wipeJobId}:{auctionId}:{current.BetSeq}";
		EffectExecutionResult effectExecutionResult = await PayDayEffectStore.ExecuteAsync("marketplace_auction", effectKey, new string[1] { key }, async (MySqlConnection connection, MySqlTransaction tx) =>
		{
			EconomyWriteCoordinator.AssertHeld(key);
			List<BetData> bets;
			await using (MySqlCommand select = new MySqlCommand("SELECT `bets`,`settlement_status` FROM `e-dev_marketplace-auction` WHERE `id`=@id FOR UPDATE", connection, tx))
			{
				select.Parameters.AddWithValue("@id", auctionId);
				EffectResult result;
				await using (MySqlDataReader reader = await select.ExecuteReaderAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
				{
					if (!(await reader.ReadAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false)))
					{
						result = new EffectResult
						{
							Status = "skipped"
						};
						goto IL_02e9;
					}
					if ((reader.IsDBNull(1) ? "active" : reader.GetString(1)) != "active")
					{
						result = new EffectResult
						{
							Status = "skipped"
						};
						goto IL_02e9;
					}
					bets = JsonConvert.DeserializeObject<List<BetData>>(reader.IsDBNull(0) ? "[]" : reader.GetString(0)) ?? new List<BetData>();
				}
				goto end_IL_007d;
				IL_02e9:
				return result;
				end_IL_007d:;
			}
			EffectResult effectResult = null;
			BetData betData = ((bets.Count == 0) ? null : bets[bets.Count - 1]);
			if (betData == null || betData.Author != targetUuid || betData.BetSeq != current.BetSeq)
			{
				return new EffectResult
				{
					Status = "skipped"
				};
			}
			bets.Clear();
			WipeBidAudit wipeBidAudit = new WipeBidAudit
			{
				WipeJobId = wipeJobId,
				AuctionId = auctionId,
				TargetUuid = targetUuid,
				BetSeq = betData.BetSeq,
				BankId = betData.BankId,
				Amount = betData.NewBet,
				NewEnd = DateTime.Now.AddHours(Manager.Config.App.AuctionTime)
			};
			string auditJson = JsonConvert.SerializeObject(wipeBidAudit);
			await using (MySqlCommand select = new MySqlCommand("UPDATE `e-dev_marketplace-auction` SET `bets`=@bets, `endDate`=@end, `next_bet_seq`=@seq, `settlement_key`=@key, `settlement_error`=@error, `settlement_version`=`settlement_version`+1 WHERE `id`=@id AND `settlement_status`=@st", connection, tx))
			{
				select.Parameters.AddWithValue("@bets", JsonConvert.SerializeObject(bets));
				select.Parameters.AddWithValue("@end", wipeBidAudit.NewEnd.ToString("s"));
				select.Parameters.AddWithValue("@seq", 0);
				select.Parameters.AddWithValue("@key", effectKey);
				select.Parameters.AddWithValue("@error", "wipe_target_bid_removed_without_refund");
				select.Parameters.AddWithValue("@id", auctionId);
				select.Parameters.AddWithValue("@st", "active");
				if (await select.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false) != 1)
				{
					return new EffectResult
					{
						Status = "skipped"
					};
				}
			}
			return new EffectResult
			{
				Status = "applied",
				PayloadJson = auditJson
			};
		}).ConfigureAwait(continueOnCapturedContext: false);
		if (effectExecutionResult.Status != "applied" || string.IsNullOrEmpty(effectExecutionResult.PayloadJson))
		{
			return;
		}
		WipeBidAudit applied = JsonConvert.DeserializeObject<WipeBidAudit>(effectExecutionResult.PayloadJson);
		if (applied == null)
		{
			return;
		}
		await Trigger.RunOnMainThreadAsync(() =>
		{
			lock (Manager.GetAuctionLotLock(auctionId))
			{
				if (AuctionManager.AuctionItems.TryGetValue(auctionId, out AuctionItem value) && value != null)
				{
					value.Bets = new List<BetData>();
					value.EndDate = applied.NewEnd;
					AuctionManager.NoteAuctionSchedule(value);
				}
			}
			Manager.UpdatePage("auction");
		}, "StripTargetBidAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Auction\\AuctionSettlement.cs", 624).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static void BeginFinish(int auctionId)
	{
		if (auctionId > 0 && Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			try
			{
				await BeginFinishAsync(auctionId).ConfigureAwait(continueOnCapturedContext: false);
			}
			catch (Exception arg)
			{
				Log.Write($"BeginFinish auction={auctionId}: {arg}", nLog.Type.Error);
				AuctionItem.ReleaseFinishGuard(auctionId);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "BeginFinish", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Auction\\AuctionSettlement.cs", 644) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("AuctionSettlement admit rejected");
		}
	}

	public static async Task BeginFinishAsync(int auctionId)
	{
		AuctionPeekFull auctionPeekFull;
		lock (Manager.GetAuctionLotLock(auctionId))
		{
			if (!AuctionManager.AuctionItems.TryGetValue(auctionId, out AuctionItem value) || value == null)
			{
				AuctionItem.ReleaseFinishGuard(auctionId);
				return;
			}
			if (InventoryItemRetirement.IsRemovedLotData((int)value.Type, value.Data))
			{
				AuctionItem.ReleaseFinishGuard(auctionId);
				EnqueueCancelActiveAuction(auctionId, "item_retired", "Аукцион отменён: предмет удалён. Ставка возвращена.");
				return;
			}
			if (Manager.TryGetLotByTypeData(value.Type, value.Data, out MarketItem _))
			{
				AuctionItem.ReleaseFinishGuard(auctionId);
				EnqueueCancelAuctionsForProperty(value.Type, value.Data, "market_conflict");
				return;
			}
			if (value.CurrentBet == null)
			{
				AuctionItem.ReleaseFinishGuard(auctionId);
				return;
			}
			auctionPeekFull = new AuctionPeekFull
			{
				Id = value.Id,
				Type = value.Type,
				Data = value.Data,
				Bets = value.Bets.ToList(),
				EndDate = value.EndDate
			};
		}
		BetData betData = ((auctionPeekFull.Bets.Count == 0) ? null : auctionPeekFull.Bets[auctionPeekFull.Bets.Count - 1]);
		if (betData == null || betData.BankId <= 0 || betData.BetSeq <= 0)
		{
			AuctionItem.ReleaseFinishGuard(auctionId);
			EnqueueCancelActiveAuction(auctionId, "invalid_bet", "Аукцион отменён: ставка недействительна.");
			return;
		}
		SettlementPayload payload = new SettlementPayload
		{
			AuctionId = auctionId,
			WinnerUuid = betData.Author,
			BetSeq = betData.BetSeq,
			BankId = betData.BankId,
			Amount = betData.NewBet,
			LotType = (int)auctionPeekFull.Type,
			Data = auctionPeekFull.Data
		};
		payload.PayloadHash = ComputePayloadHash(payload);
		string effectKey = $"finish:{auctionId}:{payload.PayloadHash}";
		string actionKey = string.Format("{0}{1}:{2}", "marketplace:auction:estate:", auctionId, payload.PayloadHash);
		JsonConvert.SerializeObject(payload);
		List<string> settlementKeys = GetSettlementKeys(payload);
		try
		{
			if ((await PayDayEffectStore.ExecuteAsync("marketplace_auction", effectKey, settlementKeys, async (MySqlConnection conn, MySqlTransaction tx) =>
			{
				EconomyWriteCoordinator.AssertHeld(settlementKeys.ToArray());
				List<BetData> bets;
				string status;
				int typeInt;
				string data;
				await using (MySqlCommand select = new MySqlCommand("SELECT `bets`,`settlement_status`,`type`,`data` FROM `e-dev_marketplace-auction` WHERE `id`=@id FOR UPDATE", conn, tx))
				{
					select.Parameters.AddWithValue("@id", auctionId);
					EffectResult result;
					await using (MySqlDataReader reader = await select.ExecuteReaderAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
					{
						if (!(await reader.ReadAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false)))
						{
							result = new EffectResult
							{
								Status = "skipped"
							};
							goto IL_0303;
						}
						bets = JsonConvert.DeserializeObject<List<BetData>>(reader.IsDBNull(0) ? "[]" : reader.GetString(0)) ?? new List<BetData>();
						status = (reader.IsDBNull(1) ? "active" : reader.GetString(1));
						typeInt = reader.GetInt32(2);
						data = (reader.IsDBNull(3) ? null : reader.GetString(3));
					}
					goto end_IL_007d;
					IL_0303:
					return result;
					end_IL_007d:;
				}
				EffectResult effectResult = null;
				if (status == "settling" || status == "completed")
				{
					string payloadJson = await ReadSettlementPayloadInTxAsync(conn, tx, auctionId).ConfigureAwait(continueOnCapturedContext: false);
					if (!TryValidatePayload(payloadJson, out SettlementPayload payload2) || !SettlementIdentityMatches(payload2, payload))
					{
						return new EffectResult
						{
							Status = "skipped"
						};
					}
					return new EffectResult
					{
						Status = "applied",
						PayloadJson = payloadJson,
						OutboxActions = 
						{
							new EconomyOutboxAction
							{
								ActionKey = actionKey,
								PayloadJson = payloadJson
							}
						}
					};
				}
				if (status != "active")
				{
					return new EffectResult
					{
						Status = "skipped"
					};
				}
				BetData betData2 = ((bets.Count == 0) ? null : bets[bets.Count - 1]);
				if (betData2 == null || betData2.Author != payload.WinnerUuid || betData2.BetSeq != payload.BetSeq || betData2.BankId != payload.BankId)
				{
					return new EffectResult
					{
						Status = "skipped"
					};
				}
				payload.LotType = typeInt;
				payload.Data = data;
				payload.Amount = betData2.NewBet;
				string fixedJson = JsonConvert.SerializeObject(payload);
				await using (MySqlCommand select = new MySqlCommand("UPDATE `e-dev_marketplace-auction` SET `settlement_status`=@st, `settlement_key`=@sk, `settlement_payload_json`=@pj, `settlement_error`=NULL, `settlement_version`=`settlement_version`+1 WHERE `id`=@id AND `settlement_status`=@active", conn, tx))
				{
					select.Parameters.AddWithValue("@st", "settling");
					select.Parameters.AddWithValue("@sk", effectKey);
					select.Parameters.AddWithValue("@pj", fixedJson);
					select.Parameters.AddWithValue("@id", auctionId);
					select.Parameters.AddWithValue("@active", "active");
					if (await select.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false) != 1)
					{
						return new EffectResult
						{
							Status = "skipped"
						};
					}
				}
				return new EffectResult
				{
					Status = "applied",
					PayloadJson = fixedJson,
					OutboxActions = 
					{
						new EconomyOutboxAction
						{
							ActionKey = actionKey,
							PayloadJson = fixedJson
						}
					}
				};
			}).ConfigureAwait(continueOnCapturedContext: false)).Status == "skipped")
			{
				AuctionItem.ReleaseFinishGuard(auctionId);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"BeginFinishAsync effect auction={auctionId}: {arg}", nLog.Type.Error);
			AuctionItem.ReleaseFinishGuard(auctionId);
			throw;
		}
	}

	private static async Task HandleEstateDeliveryAsync(string? payloadJson)
	{
		if (string.IsNullOrEmpty(payloadJson))
		{
			throw new InvalidOperationException("estate delivery payload empty");
		}
		if (!TryValidatePayload(payloadJson, out SettlementPayload payload) || payload == null)
		{
			throw new InvalidOperationException("estate delivery payload hash invalid");
		}
		if (payload.AuctionId <= 0 || payload.WinnerUuid <= 0)
		{
			throw new InvalidOperationException("estate delivery identity invalid");
		}
		if (InventoryItemRetirement.IsRemovedLotData(payload.LotType, payload.Data))
		{
			if (await CancelActiveAuctionAsync(payload.AuctionId, "item_retired", "Аукцион отменён: предмет удалён. Ставка возвращена.").ConfigureAwait(continueOnCapturedContext: false) == AuctionCancelResult.Error)
			{
				throw new InvalidOperationException($"retired auction cancel failed id={payload.AuctionId}");
			}
			AuctionItem.ReleaseFinishGuard(payload.AuctionId);
			return;
		}
		if (MarketProfilePersistenceQueue.IsPurging(payload.WinnerUuid) || MarketProfilePersistenceQueue.IsResurrectBlocked(payload.WinnerUuid))
		{
			throw new InvalidOperationException($"estate delivery winner purging auction={payload.AuctionId}");
		}
		if (await Manager.GetOrCreateUserProfileAsync(payload.WinnerUuid).ConfigureAwait(continueOnCapturedContext: false) == null)
		{
			if (await CharacterExistsAsync(payload.WinnerUuid).ConfigureAwait(continueOnCapturedContext: false))
			{
				throw new InvalidOperationException($"estate delivery winner profile warm failed auction={payload.AuctionId}");
			}
			await CancelActiveAuctionAsync(payload.AuctionId, "winner_missing", "Аукцион отменён: победитель недоступен. Ставка возвращена.").ConfigureAwait(continueOnCapturedContext: false);
			AuctionItem.ReleaseFinishGuard(payload.AuctionId);
			return;
		}
		LotType lotType = (LotType)payload.LotType;
		List<string> list = new List<string>
		{
			EconomyWriteCoordinator.Auction(payload.AuctionId),
			EconomyWriteCoordinator.Character(payload.WinnerUuid)
		};
		if (Manager.IsEstateStorageType(lotType) && !string.IsNullOrEmpty(payload.Data))
		{
			int result2;
			int result3;
			int result4;
			if (lotType == LotType.House && int.TryParse(payload.Data, out var result))
			{
				list.Add(EconomyWriteCoordinator.House(result));
			}
			else if (lotType == LotType.Business && int.TryParse(payload.Data, out result2))
			{
				list.Add(EconomyWriteCoordinator.Business(result2));
			}
			else if (lotType == LotType.Atm && int.TryParse(payload.Data, out result3))
			{
				list.Add(EconomyWriteCoordinator.Atm(result3));
			}
			else if (lotType == LotType.Vehicle && int.TryParse(payload.Data, out result4))
			{
				list.Add(EconomyWriteCoordinator.Vehicle(result4));
			}
		}
		if (payload.BankId > 0)
		{
			list.Add(EconomyWriteCoordinator.Bank(payload.BankId));
		}
		SetToEstateResult transferResult = SetToEstateResult.RetryableFailure;
		await EconomyWriteCoordinator.RunAsync(list, async () =>
		{
			string text = await ReadSettlementStatusAsync(payload.AuctionId).ConfigureAwait(continueOnCapturedContext: false);
			if (text == null)
			{
				await CleanupCompletedAuctionMemoryAsync(payload).ConfigureAwait(continueOnCapturedContext: false);
				transferResult = SetToEstateResult.Success;
			}
			else if (text == "completed" || text == "cancelled")
			{
				if (text == "completed")
				{
					await CleanupCompletedAuctionMemoryAsync(payload).ConfigureAwait(continueOnCapturedContext: false);
				}
			}
			else
			{
				if (text != "settling")
				{
					throw new InvalidOperationException($"auction {payload.AuctionId} not settling");
				}
				if (lotType == LotType.Item || lotType == LotType.Clothes)
				{
					if (string.IsNullOrEmpty(payload.Data))
					{
						transferResult = SetToEstateResult.PermanentFailure;
					}
					else
					{
						string[] parts = payload.Data.Split("@@");
						if (parts.Length < 3 || !int.TryParse(parts[0], out var itemIdValue) || !int.TryParse(parts[1], out var itemCount) || itemCount <= 0)
						{
							transferResult = SetToEstateResult.PermanentFailure;
						}
						else
						{
							int settlementVersion = await ReadSettlementVersionAsync(payload.AuctionId).ConfigureAwait(continueOnCapturedContext: false);
							string deliveryKey = $"auction:{payload.AuctionId}:{payload.PayloadHash}";
							transferResult = (await MarketplaceAtomicDelivery.DeliverAuctionItemAsync(payload.WinnerUuid, lotType, (ItemId)itemIdValue, itemCount, parts[2] ?? "", deliveryKey, payload.AuctionId, settlementVersion).ConfigureAwait(continueOnCapturedContext: false)).Status;
						}
					}
				}
				else
				{
					int num = await ReadSettlementVersionAsync(payload.AuctionId).ConfigureAwait(continueOnCapturedContext: false);
					string text2 = $"auction:{payload.AuctionId}:{payload.PayloadHash}";
					if (lotType == LotType.Warehouse)
					{
						transferResult = await FamilyWarehouseTax.DeliverAsync(payload.WinnerUuid, payload.Data, text2, payload.AuctionId, num).ConfigureAwait(continueOnCapturedContext: false);
					}
					else
					{
						transferResult = (await MarketplaceAtomicDelivery.DeliverAuctionEstateAsync(payload.WinnerUuid, lotType, payload.Data, text2, payload.AuctionId, num).ConfigureAwait(continueOnCapturedContext: false)).Status;
					}
				}
				if (transferResult == SetToEstateResult.RetryableFailure)
				{
					throw new InvalidOperationException($"estate delivery retryable auction={payload.AuctionId}");
				}
				if (transferResult == SetToEstateResult.PermanentFailure)
				{
					if (await HasAppliedAuctionDeliveryAsync($"auction:{payload.AuctionId}:{payload.PayloadHash}").ConfigureAwait(continueOnCapturedContext: false))
					{
						await MarkCompletedAndCloseAsync(payload).ConfigureAwait(continueOnCapturedContext: false);
					}
					else
					{
						await CancelActiveAuctionAsync(payload.AuctionId, "transfer_fail", "Аукцион отменён: имущество недоступно. Ставка возвращена.").ConfigureAwait(continueOnCapturedContext: false);
						AuctionItem.ReleaseFinishGuard(payload.AuctionId);
					}
				}
				else
				{
					await MarkCompletedAndCloseAsync(payload).ConfigureAwait(continueOnCapturedContext: false);
				}
			}
		}).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static async Task<bool> CharacterExistsAsync(int uuid)
	{
		using MySqlCommand cmd = new MySqlCommand("SELECT 1 FROM `characters` WHERE `uuid`=@u LIMIT 1");
		cmd.Parameters.AddWithValue("@u", uuid);
		using DataTable dataTable = await MySQL.QueryReadAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
		return dataTable != null && dataTable.Rows.Count > 0;
	}

	private static bool IsAlreadyDeliveredToWinner(int winnerUuid, LotType lotType, string? data)
	{
		if (!Manager.TryGetUserProfile(winnerUuid, out UserProfile profile) || profile?.Storage == null)
		{
			return false;
		}
		return profile.Storage.Any((StorageItem s) => s != null && s.Type == lotType && s.Data == data);
	}

	private static async Task<bool> HasAppliedAuctionDeliveryAsync(string deliveryKey)
	{
		if (string.IsNullOrEmpty(deliveryKey))
		{
			return false;
		}
		if (deliveryKey.StartsWith("auction:", StringComparison.Ordinal))
		{
			string[] array = deliveryKey.Split(':');
			int result = default;
			bool flag = array.Length >= 2 && int.TryParse(array[1], out result);
			if (flag)
			{
				flag = await MarketplaceAtomicDelivery.HasAuctionDeliveryAckAsync(result).ConfigureAwait(continueOnCapturedContext: false);
			}
			if (flag)
			{
				return true;
			}
		}
		using MySqlCommand cmd = new MySqlCommand("SELECT `status` FROM `economy_effects` WHERE `effect_key`=@key LIMIT 1");
		cmd.Parameters.AddWithValue("@key", deliveryKey);
		using DataTable dataTable = await MySQL.QueryReadAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
		if (dataTable == null || dataTable.Rows.Count == 0)
		{
			return false;
		}
		return string.Equals(Convert.ToString(dataTable.Rows[0]["status"]), "applied", StringComparison.Ordinal);
	}

	private static async Task<bool> HasAppliedDeliveryForAuctionAsync(int auctionId)
	{
		return await MarketplaceAtomicDelivery.HasAuctionDeliveryAckAsync(auctionId).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static async Task<bool> HasAppliedDeliveryForAuctionInTxAsync(MySqlConnection connection, MySqlTransaction tx, int auctionId)
	{
		return await MarketplaceAtomicDelivery.HasAuctionDeliveryAckInTxAsync(connection, tx, auctionId).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static async Task MarkCompletedAndCloseAsync(SettlementPayload payload)
	{
		List<string> keys = GetSettlementKeys(payload);
		string effectKey = $"cleanup:{payload.AuctionId}:{payload.PayloadHash}";
		await PayDayEffectStore.ExecuteAsync("marketplace_auction", effectKey, keys, async (MySqlConnection connection, MySqlTransaction tx) =>
		{
			EconomyWriteCoordinator.AssertHeld(keys.ToArray());
			await using (MySqlCommand update = new MySqlCommand("UPDATE `e-dev_marketplace-auction` SET `settlement_status`=@st, `settlement_error`=NULL, `settlement_version`=`settlement_version`+1 WHERE `id`=@id AND `settlement_status`=@settling", connection, tx))
			{
				update.Parameters.AddWithValue("@st", "completed");
				update.Parameters.AddWithValue("@id", payload.AuctionId);
				update.Parameters.AddWithValue("@settling", "settling");
				if (await update.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false) != 1)
				{
					string liveStatus = null;
					await using (MySqlCommand check = new MySqlCommand("SELECT `settlement_status` FROM `e-dev_marketplace-auction` WHERE `id`=@id LIMIT 1", connection, tx))
					{
						check.Parameters.AddWithValue("@id", payload.AuctionId);
						object obj = await check.ExecuteScalarAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
						liveStatus = ((obj == null || obj == DBNull.Value) ? null : Convert.ToString(obj));
					}
					if (liveStatus != null && !(liveStatus == "completed"))
					{
						throw new InvalidOperationException($"auction cleanup status cas miss auction={payload.AuctionId} status={liveStatus}");
					}
					return new EffectResult
					{
						Status = "applied",
						PayloadJson = JsonConvert.SerializeObject(payload)
					};
				}
			}
			return new EffectResult
			{
				Status = "applied",
				PayloadJson = JsonConvert.SerializeObject(payload)
			};
		}).ConfigureAwait(continueOnCapturedContext: false);
		await CleanupCompletedAuctionMemoryAsync(payload).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static async Task CleanupCompletedAuctionMemoryAsync(SettlementPayload payload)
	{
		await Trigger.RunOnMainThreadAsync(() =>
		{
			lock (Manager.GetAuctionLotLock(payload.AuctionId))
			{
				AuctionManager.AuctionItems.TryRemove(payload.AuctionId, out AuctionItem _);
			}
			AuctionManager.ClearLiveAuctionProperty((LotType)payload.LotType, payload.Data, payload.AuctionId);
			AuctionItem.ReleaseFinishGuard(payload.AuctionId);
			Manager.UpdatePage("auction");
			ExtPlayer playerByUUID = Main.GetPlayerByUUID(payload.WinnerUuid);
			if (playerByUUID != null && Main.SafeEntityExists(playerByUUID))
			{
				Manager.UpdateStorage(playerByUUID);
				Notify.Send(playerByUUID, NotifyType.Success, NotifyPosition.BottomCenter, $"Вы победили в аукционе #{payload.AuctionId}", 3000);
			}
		}, "CleanupCompletedAuctionMemoryAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Auction\\AuctionSettlement.cs", 1103).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static async Task RecoverSettlementsAsync()
	{
		using MySqlCommand cmd = new MySqlCommand("SELECT `id`,`settlement_status`,`endDate`,`settlement_payload_json`,`bets`,`type`,`data` FROM `e-dev_marketplace-auction` WHERE `settlement_status` IN (@settling,@active,@completed)");
		cmd.Parameters.AddWithValue("@settling", "settling");
		cmd.Parameters.AddWithValue("@active", "active");
		cmd.Parameters.AddWithValue("@completed", "completed");
		using DataTable table = await MySQL.QueryReadAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
		if (table == null || table.Rows.Count == 0)
		{
			return;
		}
		foreach (DataRow row in table.Rows)
		{
			if (row == null)
			{
				continue;
			}
			int id = Convert.ToInt32(row["id"]);
			string text = row["settlement_status"]?.ToString() ?? "active";
			if (text == "completed")
			{
				try
				{
					await Trigger.RunOnMainThreadAsync(() =>
					{
						lock (Manager.GetAuctionLotLock(id))
						{
							AuctionManager.AuctionItems.TryRemove(id, out AuctionItem _);
						}
						AuctionManager.ClearLiveAuctionProperty((LotType)Convert.ToInt32(row["type"]), (row["data"] == DBNull.Value) ? null : row["data"]?.ToString(), id);
						AuctionItem.ReleaseFinishGuard(id);
						Manager.UpdatePage("auction");
					}, "RecoverSettlementsAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Auction\\AuctionSettlement.cs", 1145).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch (Exception arg)
				{
					Log.Write($"recover completed #{id}: {arg}", nLog.Type.Error);
				}
			}
			else if (InventoryItemRetirement.IsRemovedLotData(Convert.ToInt32(row["type"]), (row["data"] == DBNull.Value) ? null : row["data"]?.ToString()))
			{
				if (await CancelActiveAuctionAsync(id, "item_retired", "Аукцион отменён: предмет удалён. Ставка возвращена.").ConfigureAwait(continueOnCapturedContext: false) == AuctionCancelResult.Error)
				{
					Log.Write($"retired auction cancel failed id={id}", nLog.Type.Error);
				}
				AuctionItem.ReleaseFinishGuard(id);
			}
			else if (text == "settling")
			{
				string text2 = ((row["settlement_payload_json"] == DBNull.Value) ? null : row["settlement_payload_json"]?.ToString());
				if (string.IsNullOrEmpty(text2))
				{
					text2 = TryRebuildSettlementPayloadJson(row);
					if (string.IsNullOrEmpty(text2))
					{
						Log.Write($"settling auction #{id} missing reconstructable payload", nLog.Type.Error);
						EconomyIntegrityDiagnostics.AlertImpossible("auction_settling_no_payload", $"auction={id}");
						await CancelActiveAuctionAsync(id, "payload_missing", "Аукцион отменён: ошибка выдачи. Ставка возвращена.").ConfigureAwait(continueOnCapturedContext: false);
						continue;
					}
				}
				else if (!TryValidateSettlementSnapshot(row, text2))
				{
					EconomyIntegrityDiagnostics.AlertImpossible("auction_settling_payload_contradiction", $"auction={id}");
					await CancelActiveAuctionAsync(id, "payload_contradiction", "Аукцион отменён: ошибка выдачи. Ставка возвращена.").ConfigureAwait(continueOnCapturedContext: false);
					continue;
				}
				try
				{
					await HandleEstateDeliveryAsync(text2).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch (Exception arg2)
				{
					Log.Write($"recover settling #{id}: {arg2}", nLog.Type.Error);
				}
			}
			else
			{
				if (Convert.ToDateTime(row["endDate"]) > DateTime.Now)
				{
					continue;
				}
				await Trigger.RunOnMainThreadAsync(() =>
				{
					if (AuctionManager.AuctionItems.TryGetValue(id, out AuctionItem value) && value != null)
					{
						value.TryFinish();
					}
					else
					{
						BeginFinish(id);
					}
				}, "RecoverSettlementsAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Auction\\AuctionSettlement.cs", 1224).ConfigureAwait(continueOnCapturedContext: false);
			}
		}
	}

	private static string? TryRebuildSettlementPayloadJson(DataRow row)
	{
		try
		{
			int auctionId = Convert.ToInt32(row["id"]);
			List<BetData> list = JsonConvert.DeserializeObject<List<BetData>>((row["bets"] == DBNull.Value) ? "[]" : (row["bets"]?.ToString() ?? "[]")) ?? new List<BetData>();
			BetData betData = ((list.Count == 0) ? null : list[list.Count - 1]);
			if (betData == null || betData.Author <= 0 || betData.BankId <= 0 || betData.BetSeq <= 0)
			{
				return null;
			}
			SettlementPayload settlementPayload = new SettlementPayload
			{
				AuctionId = auctionId,
				WinnerUuid = betData.Author,
				BetSeq = betData.BetSeq,
				BankId = betData.BankId,
				Amount = betData.NewBet,
				LotType = Convert.ToInt32(row["type"]),
				Data = ((row["data"] == DBNull.Value) ? null : row["data"]?.ToString())
			};
			settlementPayload.PayloadHash = ComputePayloadHash(settlementPayload);
			return JsonConvert.SerializeObject(settlementPayload);
		}
		catch (Exception ex)
		{
			Log.Write("TryRebuildSettlementPayloadJson: " + ex.Message, nLog.Type.Warn);
			return null;
		}
	}

	private static bool TryValidateSettlementSnapshot(DataRow row, string payloadJson)
	{
		if (!TryValidatePayload(payloadJson, out SettlementPayload payload))
		{
			return false;
		}
		if (TryValidatePayload(TryRebuildSettlementPayloadJson(row), out SettlementPayload payload2))
		{
			return SettlementIdentityMatches(payload, payload2);
		}
		return false;
	}

	private static bool SettlementIdentityMatches(SettlementPayload current, SettlementPayload expected)
	{
		if (current.AuctionId == expected.AuctionId && current.WinnerUuid == expected.WinnerUuid && current.BetSeq == expected.BetSeq && current.BankId == expected.BankId && current.Amount == expected.Amount && current.LotType == expected.LotType)
		{
			return InventoryItemRetirement.ResolveLotData(current.LotType, current.Data) == InventoryItemRetirement.ResolveLotData(expected.LotType, expected.Data);
		}
		return false;
	}

	private static bool TryValidatePayload(string? payloadJson, out SettlementPayload? payload)
	{
		payload = null;
		if (string.IsNullOrEmpty(payloadJson))
		{
			return false;
		}
		try
		{
			payload = JsonConvert.DeserializeObject<SettlementPayload>(payloadJson);
			return payload != null && payload.AuctionId > 0 && payload.WinnerUuid > 0 && payload.BankId > 0 && payload.BetSeq > 0 && payload.Amount > 0 && !string.IsNullOrEmpty(payload.PayloadHash) && string.Equals(payload.PayloadHash, ComputePayloadHash(payload), StringComparison.Ordinal);
		}
		catch
		{
			payload = null;
			return false;
		}
	}

	private static async Task<string?> ReadSettlementPayloadInTxAsync(MySqlConnection connection, MySqlTransaction tx, int auctionId)
	{
		string result;
		await using (MySqlCommand cmd = new MySqlCommand("SELECT `settlement_payload_json` FROM `e-dev_marketplace-auction` WHERE `id`=@id LIMIT 1", connection, tx))
		{
			cmd.Parameters.AddWithValue("@id", auctionId);
			object obj = await cmd.ExecuteScalarAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			result = ((obj == null || obj == DBNull.Value) ? null : obj.ToString());
		}
		return result;
	}

	private static async Task<string?> ReadSettlementStatusAsync(int auctionId)
	{
		using MySqlCommand cmd = new MySqlCommand("SELECT `settlement_status` FROM `e-dev_marketplace-auction` WHERE `id`=@id LIMIT 1");
		cmd.Parameters.AddWithValue("@id", auctionId);
		using DataTable dataTable = await MySQL.QueryReadAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
		if (dataTable == null || dataTable.Rows.Count == 0)
		{
			return null;
		}
		return dataTable.Rows[0]["settlement_status"]?.ToString();
	}

	private static async Task<int> ReadSettlementVersionAsync(int auctionId)
	{
		using MySqlCommand cmd = new MySqlCommand("SELECT `settlement_version` FROM `e-dev_marketplace-auction` WHERE `id`=@id LIMIT 1");
		cmd.Parameters.AddWithValue("@id", auctionId);
		using DataTable dataTable = await MySQL.QueryReadAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
		if (dataTable == null || dataTable.Rows.Count == 0)
		{
			return 0;
		}
		return Convert.ToInt32(dataTable.Rows[0]["settlement_version"]);
	}

	public static async Task<PlaceBetResult> PlaceBetAsync(ExtPlayer player, int lotId, int multiplayer)
	{
		if (player == null || lotId <= 0 || multiplayer <= 0)
		{
			return PlaceBetResult.Error;
		}
		(bool, int, int) tuple = await Trigger.RunOnMainThreadAsync(() =>
		{
			if (!Main.SafeEntityExists(player))
			{
				return (Ok: false, Uuid: 0, BankId: 0);
			}
			CharacterData characterData = player.GetCharacterData();
			return (characterData == null) ? (Ok: false, Uuid: 0, BankId: 0) : (Ok: true, Uuid: player.GetUUID(), BankId: characterData.Bank);
		}, "PlaceBetAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Auction\\AuctionSettlement.cs", 1346).ConfigureAwait(continueOnCapturedContext: false);
		if (!tuple.Item1)
		{
			return PlaceBetResult.Error;
		}
		int uuid = tuple.Item2;
		int bankId = tuple.Item3;
		if (bankId <= 0 || !Bank.AccountExists(bankId))
		{
			return PlaceBetResult.InvalidBank;
		}
		int outbidBankId = 0;
		LotType type;
		lock (Manager.GetAuctionLotLock(lotId))
		{
			if (!AuctionManager.AuctionItems.TryGetValue(lotId, out AuctionItem value) || value == null)
			{
				return PlaceBetResult.NotFound;
			}
			if (InventoryItemRetirement.IsRemovedLotData((int)value.Type, value.Data))
			{
				return PlaceBetResult.Inactive;
			}
			BetData currentBet = value.CurrentBet;
			if (currentBet != null && currentBet.Author == uuid)
			{
				return PlaceBetResult.OwnBet;
			}
			if (currentBet != null && currentBet.BankId <= 0)
			{
				return PlaceBetResult.Inactive;
			}
			outbidBankId = currentBet?.BankId ?? 0;
			type = value.Type;
		}
		try
		{
			List<string> list = new List<string>
			{
				EconomyWriteCoordinator.Auction(lotId),
				EconomyWriteCoordinator.Bank(bankId)
			};
			if (outbidBankId > 0 && outbidBankId != bankId)
			{
				list.Add(EconomyWriteCoordinator.Bank(outbidBankId));
			}
			return await EconomyWriteCoordinator.RunAsync(list, async () =>
			{
				if (Admin.IsServerStoping)
				{
					return PlaceBetResult.Error;
				}
				if (!(await EconomyLedger.DrainBankAsync(bankId).ConfigureAwait(continueOnCapturedContext: false)))
				{
					return PlaceBetResult.Error;
				}
				PlaceBetResult result = await ExecutePlaceBetTxAsync(player, lotId, multiplayer, uuid, bankId, outbidBankId, type).ConfigureAwait(continueOnCapturedContext: false);
				if (result == PlaceBetResult.Ok && outbidBankId > 0)
				{
					try
					{
						if (!(await EconomyLedger.DrainBankAsync(outbidBankId).ConfigureAwait(continueOnCapturedContext: false)))
						{
							Log.Write($"Auction refund pending lot={lotId} bank={outbidBankId}", nLog.Type.Warn);
						}
					}
					catch (Exception arg2)
					{
						Log.Write($"Auction refund pending lot={lotId} bank={outbidBankId}: {arg2}", nLog.Type.Error);
					}
				}
				return result;
			}).ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (Exception arg)
		{
			Log.Write($"PlaceBetAsync lot={lotId} uuid={uuid}: {arg}", nLog.Type.Error);
			return PlaceBetResult.Error;
		}
	}

	private static async Task<AuctionPeek?> PeekActiveAuctionAsync(int lotId)
	{
		return await PeekAuctionRowAsync(lotId).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static async Task<AuctionPeek?> PeekAuctionRowAsync(int lotId)
	{
		using MySqlCommand cmd = new MySqlCommand("SELECT `bets`,`settlement_status`,`type`,`data` FROM `e-dev_marketplace-auction` WHERE `id`=@id LIMIT 1");
		cmd.Parameters.AddWithValue("@id", lotId);
		using DataTable dataTable = await MySQL.QueryReadAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
		if (dataTable == null || dataTable.Rows.Count == 0)
		{
			return null;
		}
		return new AuctionPeek
		{
			Bets = (JsonConvert.DeserializeObject<List<BetData>>(dataTable.Rows[0]["bets"]?.ToString() ?? "[]") ?? new List<BetData>()),
			Status = (dataTable.Rows[0]["settlement_status"]?.ToString() ?? "active"),
			Type = (LotType)Convert.ToInt32(dataTable.Rows[0]["type"]),
			Data = ((dataTable.Rows[0]["data"] == DBNull.Value) ? null : dataTable.Rows[0]["data"]?.ToString())
		};
	}

	private static async Task<PlaceBetResult> ExecutePlaceBetTxAsync(ExtPlayer player, int lotId, int multiplayer, int uuid, int bankId, int expectedOutbidBankId, LotType type)
	{
		EconomyWriteCoordinator.AssertHeld(EconomyWriteCoordinator.Auction(lotId), EconomyWriteCoordinator.Bank(bankId));
		if (expectedOutbidBankId > 0)
		{
			EconomyWriteCoordinator.AssertHeld(EconomyWriteCoordinator.Bank(expectedOutbidBankId));
		}
		Bank.Data data = Bank.Get(bankId);
		if (data != null && data.IsSave)
		{
			await using ServerBD db = ServerDb.OpenMain();
			await Bank.SaveHeldAsync(db, bankId).ConfigureAwait(continueOnCapturedContext: false);
		}
		MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
		PlaceBetResult result;
		await using (MySqlConnection connection = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase)))
		{
			await connection.OpenAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			PlaceBetResult placeBetResult3;
			await using (MySqlTransaction tx = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
			{
				try
				{
					List<BetData> bets;
					DateTime sqlEndDate;
					long sqlCost;
					long sqlBetStep;
					int nextSeq;
					PlaceBetResult placeBetResult2;
					await using (MySqlCommand select = new MySqlCommand("SELECT `bets`,`endDate`,`cost`,`betStep`,`next_bet_seq`,`settlement_status` FROM `e-dev_marketplace-auction` WHERE `id`=@id FOR UPDATE", connection, tx))
					{
						select.Parameters.AddWithValue("@id", lotId);
						PlaceBetResult placeBetResult;
						await using (MySqlDataReader reader = await select.ExecuteReaderAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
						{
							if (!(await reader.ReadAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false)))
							{
								await reader.CloseAsync().ConfigureAwait(continueOnCapturedContext: false);
								await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
								placeBetResult = PlaceBetResult.NotFound;
								goto IL_0925;
							}
							if ((reader.IsDBNull(5) ? "active" : reader.GetString(5)) != "active")
							{
								await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
								placeBetResult = PlaceBetResult.Inactive;
								goto IL_0925;
							}
							bets = JsonConvert.DeserializeObject<List<BetData>>(reader.IsDBNull(0) ? "[]" : reader.GetString(0)) ?? new List<BetData>();
							sqlEndDate = reader.GetDateTime(1);
							sqlCost = reader.GetInt64(2);
							sqlBetStep = reader.GetInt64(3);
							nextSeq = ((!reader.IsDBNull(4)) ? reader.GetInt32(4) : 0);
						}
						goto end_IL_0500;
						IL_0925:
						placeBetResult2 = placeBetResult;
						goto IL_09f8;
						end_IL_0500:;
					}
					bool flag = type == LotType.Warehouse;
					if (flag)
					{
						flag = !(await FamilyWarehouseTax.CanBidAsync(connection, tx, uuid).ConfigureAwait(continueOnCapturedContext: false));
					}
					BetData sqlLast;
					long cost;
					bool firstBet;
					int prevBetSeq;
					int prevBankId;
					long prevAmount;
					int prevAuthor;
					if (flag)
					{
						await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
						placeBetResult3 = PlaceBetResult.Inactive;
					}
					else
					{
						sqlLast = ((bets.Count == 0) ? null : bets[bets.Count - 1]);
						if (sqlLast != null && sqlLast.Author == uuid)
						{
							await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
							placeBetResult3 = PlaceBetResult.OwnBet;
						}
						else
						{
							cost = checked((sqlLast?.NewBet ?? sqlCost) + sqlBetStep * multiplayer);
							if (cost <= 0)
							{
								await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
								placeBetResult3 = PlaceBetResult.Error;
							}
							else
							{
								firstBet = sqlLast == null;
								prevBetSeq = 0;
								prevBankId = 0;
								prevAmount = 0L;
								prevAuthor = 0;
								if (sqlLast == null)
								{
									goto IL_0e95;
								}
								if (sqlLast.BankId <= 0 || sqlLast.BetSeq <= 0)
								{
									await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
									placeBetResult3 = PlaceBetResult.Inactive;
								}
								else
								{
									if (sqlLast.BankId == expectedOutbidBankId)
									{
										prevBetSeq = sqlLast.BetSeq;
										prevBankId = sqlLast.BankId;
										prevAmount = sqlLast.NewBet;
										prevAuthor = sqlLast.Author;
										goto IL_0e95;
									}
									await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
									placeBetResult3 = PlaceBetResult.Error;
								}
							}
						}
					}
					goto end_IL_0499;
					IL_12a9:
					DateTime newEndDate;
					int betSeq;
					await using (MySqlCommand select = new MySqlCommand("UPDATE `e-dev_marketplace-auction` SET `bets`=@bets, `endDate`=@end, `next_bet_seq`=@seq WHERE `id`=@id AND `settlement_status`=@st AND `next_bet_seq`=@prevSeq", connection, tx))
					{
						select.Parameters.AddWithValue("@bets", JsonConvert.SerializeObject(bets));
						select.Parameters.AddWithValue("@end", newEndDate.ToString("s"));
						select.Parameters.AddWithValue("@seq", betSeq);
						select.Parameters.AddWithValue("@id", lotId);
						select.Parameters.AddWithValue("@st", "active");
						select.Parameters.AddWithValue("@prevSeq", nextSeq);
						if (await select.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false) != 1)
						{
							await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
							placeBetResult2 = PlaceBetResult.Inactive;
							goto IL_1566;
						}
					}
					await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
					long newBalance;
					Bank.SyncBalanceFromSqlHeld(bankId, newBalance, player);
					await Trigger.RunOnMainThreadAsync(() =>
					{
						lock (Manager.GetAuctionLotLock(lotId))
						{
							if (AuctionManager.AuctionItems.TryGetValue(lotId, out AuctionItem value) && value != null)
							{
								value.Bets = bets;
								value.EndDate = newEndDate;
								AuctionManager.NoteAuctionSchedule(value);
							}
						}
						if (player != null && Main.SafeEntityExists(player))
						{
							MarketPlaceLogging.LogBet(player, lotId, type.ToString(), cost, multiplayer);
							Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Вы успешно поставили {Wallet.Format(cost)}$ на аукционе #{lotId}", 3000);
						}
						if (prevAuthor > 0 && prevAmount > 0)
						{
							ExtPlayer playerByUUID = Main.GetPlayerByUUID(prevAuthor);
							if (playerByUUID != null && Main.SafeEntityExists(playerByUUID))
							{
								Notify.Send(playerByUUID, NotifyType.Info, NotifyPosition.BottomCenter, $"Вашу ставку на аукционе #{lotId} перебили!", 3000);
							}
						}
						Manager.UpdateItem("auction", type, lotId);
						Manager.GetPlayersInLot("auction", lotId).ForEach((ExtPlayer x) =>
						{
							Requests.On(x, "auction", lotId.ToString());
						});
					}, "ExecutePlaceBetTxAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Auction\\AuctionSettlement.cs", 1681).ConfigureAwait(continueOnCapturedContext: false);
					placeBetResult3 = PlaceBetResult.Ok;
					goto end_IL_0499;
					IL_0e95:
					if (nextSeq < bets.Count)
					{
						nextSeq = bets.Count;
					}
					betSeq = checked(nextSeq + 1);
					EconomyMoneyDebitOutcome economyMoneyDebitOutcome = await EconomyMoneyDebit.TryDebitInTx(connection, tx, "bank", bankId, cost).ConfigureAwait(continueOnCapturedContext: false);
					if (!economyMoneyDebitOutcome.Ok)
					{
						await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
						placeBetResult3 = PlaceBetResult.InsufficientFunds;
					}
					else
					{
						newBalance = economyMoneyDebitOutcome.BalanceAfter;
						newEndDate = sqlEndDate;
						if (firstBet)
						{
							newEndDate = DateTime.Now.AddHours(Manager.Config.App.AuctionTime);
						}
						int upTime = 0;
						if (DateTime.Now.AddSeconds(Manager.Config.App.TimeRuleToAddByBet) >= newEndDate)
						{
							newEndDate = newEndDate.AddSeconds(Manager.Config.App.TimeRuleToAddByBet);
							upTime = Manager.Config.App.TimeRuleToAddByBet;
						}
						bets.Add(new BetData
						{
							Author = uuid,
							Bet = sqlBetStep * multiplayer,
							NewBet = cost,
							Date = DateTime.Now,
							UpTime = upTime,
							BetSeq = betSeq,
							BankId = bankId
						});
						if (prevBetSeq <= 0 || prevBankId <= 0 || prevAmount <= 0)
						{
							goto IL_12a9;
						}
						string creditKey = $"auction:{lotId}:refund:{ComputeRefundHash(lotId, sqlLast)}";
						if (await EconomyLedger.EnqueueInTransaction(connection, tx, creditKey, "bank", prevBankId, prevAmount, "auction_outbid").ConfigureAwait(continueOnCapturedContext: false))
						{
							goto IL_12a9;
						}
						await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
						placeBetResult3 = PlaceBetResult.Error;
					}
					goto end_IL_0499;
					IL_09f8:
					placeBetResult3 = placeBetResult2;
					goto end_IL_0499;
					IL_1566:
					placeBetResult3 = placeBetResult2;
					end_IL_0499:;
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
			result = placeBetResult3;
		}
		return result;
	}

	private static List<string> GetSettlementKeys(SettlementPayload payload)
	{
		List<string> list = new List<string>
		{
			EconomyWriteCoordinator.Auction(payload.AuctionId),
			EconomyWriteCoordinator.Character(payload.WinnerUuid),
			EconomyWriteCoordinator.Bank(payload.BankId)
		};
		if (!string.IsNullOrEmpty(payload.Data) && int.TryParse(payload.Data, out var result))
		{
			switch ((LotType)payload.LotType)
			{
			case LotType.House:
				list.Add(EconomyWriteCoordinator.House(result));
				break;
			case LotType.Business:
				list.Add(EconomyWriteCoordinator.Business(result));
				break;
			case LotType.Atm:
				list.Add(EconomyWriteCoordinator.Atm(result));
				break;
			}
		}
		return list;
	}

	private static string ComputePayloadHash(SettlementPayload payload)
	{
		return ComputeHash(JsonConvert.SerializeObject(new object[7] { payload.AuctionId, payload.WinnerUuid, payload.BetSeq, payload.BankId, payload.Amount, payload.LotType, payload.Data }));
	}

	private static string ComputeRefundHash(int auctionId, BetData bet)
	{
		return ComputeHash(JsonConvert.SerializeObject(new object[5] { auctionId, bet.BetSeq, bet.Author, bet.BankId, bet.NewBet }));
	}

	private static string ComputeHash(string value)
	{
		using SHA256 sHA = SHA256.Create();
		return BitConverter.ToString(sHA.ComputeHash(Encoding.UTF8.GetBytes(value))).Replace("-", "").ToLowerInvariant();
	}
}
