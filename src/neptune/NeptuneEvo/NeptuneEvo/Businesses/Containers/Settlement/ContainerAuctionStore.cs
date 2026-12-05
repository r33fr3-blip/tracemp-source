using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Database;
using GTANetworkAPI;
using Localization;
using MySqlConnector;
using NeptuneEvo.Accounts;
using NeptuneEvo.Accounts.Models;
using NeptuneEvo.Businesses.Containers.Classes;
using NeptuneEvo.Businesses.Containers.Data;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Character.Save;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Database.Models;
using NeptuneEvo.Handles;
using NeptuneEvo.Houses;
using NeptuneEvo.MoneySystem;
using NeptuneEvo.Players.Phone.Cars;
using NeptuneEvo.Utils;
using NeptuneEvo.VehicleData.Models;
using NeptuneEvo.VehicleModel;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Redage.SDK;
using Redage.SDK.Models;

namespace NeptuneEvo.Businesses.Containers.Settlement;

public static class ContainerAuctionStore
{
	public enum PlaceBetResult
	{
		Ok,
		Error,
		Inactive,
		InsufficientFunds,
		InvalidPayment
	}

	public enum PrizeSettleOutcome
	{
		Failed,
		Settled,
		AlreadySettled,
		WalletBlocked,
		CreditDead
	}

	public sealed class RoundRow
	{
		public ulong Id;

		public int ContainerId;

		public string Status = "active";

		public int? WinnerUuid;

		public string? WinnerLogin;

		public string? PrizeJson;

		public DateTime? FinishAt;
	}

	public sealed class BetRow
	{
		public ulong Id;

		public ulong RoundId;

		public int BetSeq;

		public int Uuid;

		public string Login = "";

		public string Name = "";

		public string PaymentType = "Wallet";

		public string PayerTargetType = "character";

		public int PayerTargetId;

		public long Price;

		public long Commission;

		public long NonRefDep;

		public long RefundableAmount;

		public string Status = "active";

		public int UpTime;

		public int Attempts;

		public DateTime? NextAttemptAt;

		public string? LastError;
	}

	private sealed class RoundPayload
	{
		[JsonProperty("serverRunId")]
		public string? ServerRunId;

		[JsonProperty("containerId")]
		public int ContainerId;

		[JsonProperty("auctionEndAt")]
		public DateTime? AuctionEndAt;

		[JsonProperty("winnerUuid")]
		public int? WinnerUuid;

		[JsonProperty("winnerLogin")]
		public string? WinnerLogin;

		[JsonProperty("prize")]
		public PrizeSnapshot? Prize;

		[JsonProperty("finishAt")]
		public DateTime? FinishAt;

		[JsonProperty("claimDeadlineAt")]
		public DateTime? ClaimDeadlineAt;

		[JsonProperty("vehicleAutoId")]
		public int? VehicleAutoId;

		[JsonProperty("vehicleGrantKey")]
		public string? VehicleGrantKey;

		[JsonProperty("bets")]
		public List<BetPayload> Bets = new List<BetPayload>();
	}

	private sealed class BetPayload
	{
		[JsonProperty("betSeq")]
		public int BetSeq;

		[JsonProperty("uuid")]
		public int Uuid;

		[JsonProperty("login")]
		public string Login = "";

		[JsonProperty("name")]
		public string Name = "";

		[JsonProperty("paymentType")]
		public string PaymentType = "Wallet";

		[JsonProperty("payerTargetType")]
		public string PayerTargetType = "character";

		[JsonProperty("payerTargetId")]
		public int PayerTargetId;

		[JsonProperty("price")]
		public long Price;

		[JsonProperty("commission")]
		public long Commission;

		[JsonProperty("nonRefDep")]
		public long NonRefDep;

		[JsonProperty("refundableAmount")]
		public long RefundableAmount;

		[JsonProperty("status")]
		public string Status = "active";

		[JsonProperty("attempts")]
		public int Attempts;

		[JsonProperty("nextAttemptAt")]
		public DateTime? NextAttemptAt;

		[JsonProperty("lastError")]
		public string? LastError;

		[JsonProperty("refundedAt")]
		public DateTime? RefundedAt;
	}

	private sealed class OpHeader
	{
		public ulong Id;

		public int ContainerId;

		public string Status = "";

		public string? ActiveKeyValue;

		public uint Revision;

		public RoundPayload Payload = new RoundPayload();

		public DateTime? ExpiresAt;

		public DateTime? NextAttemptAt;

		public DateTime? LeaseUntil;

		public uint Attempts;

		public string? ActiveKey => ActiveKeyValue;
	}

	public sealed class VehicleGrantResult
	{
		public bool Ok;

		public bool AlreadyApplied;

		public int VehicleAutoId;

		public string Number = "";

		public int KeySqlId;

		public int KeySlot = -1;

		public string Model = "";

		public int HomeId;

		public int WinnerUuid;

		public string KeyLocation = "inventory";

		public string Error = "";
	}

	private sealed class EffectSnap
	{
		public string Status = "";

		public string? PayloadJson;
	}

	private sealed class PrizeSnapshot
	{
		[JsonProperty("Model")]
		public string? Model { get; set; }

		[JsonProperty("Price")]
		public int Price { get; set; }

		[JsonProperty("Rarity")]
		public string? Rarity { get; set; }

		[JsonProperty("IsDonate")]
		public bool IsDonate { get; set; }

		[JsonProperty("Chance")]
		public int Chance { get; set; }
	}

	public const string StatusActive = "active";

	public const string StatusFinished = "finished";

	public const string StatusPrizePending = "prize_pending";

	public const string StatusPrizeClaimed = "prize_claimed";

	public const string StatusPrizeSold = "prize_sold";

	public const string StatusPrizeDead = "prize_dead";

	public const string StatusClosed = "closed";

	public const string StatusDead = "dead";

	public const string BetActive = "active";

	public const string BetOutbid = "outbid";

	public const string BetRefundPending = "refund_pending";

	public const string BetRefunded = "refunded";

	public const string BetWinner = "winner";

	public const string BetDead = "dead";

	public const string TargetAccount = "account";

	public const string Domain = "container_auction";

	public const string OpType = "round";

	public const string ActiveKey = "1";

	public const string DomainSql = "`domain`='container_auction'";

	private static readonly nLog Log = new nLog("Containers.AuctionStore");

	private static int _recoveryStarted;

	private static readonly string ServerRunId = Guid.NewGuid().ToString("N");

	public static bool IsTerminalSuccess(PrizeSettleOutcome outcome)
	{
		if (outcome != PrizeSettleOutcome.Settled)
		{
			return outcome == PrizeSettleOutcome.AlreadySettled;
		}
		return true;
	}

	public static bool IsRecoverTerminal(PrizeSettleOutcome outcome)
	{
		if (!IsTerminalSuccess(outcome))
		{
			return outcome == PrizeSettleOutcome.CreditDead;
		}
		return true;
	}

	public static void StartRecovery()
	{
		if (Interlocked.Exchange(ref _recoveryStarted, 1) != 0)
		{
			return;
		}
		Timers.Start("containerAuctionRecovery", 10000, () =>
		{
			if (Trigger.SetBulkTask(async (CancellationToken ct) =>
			{
				try
				{
					await RecoverOnceAsync().ConfigureAwait(continueOnCapturedContext: false);
				}
				catch (Exception arg)
				{
					Log.Write($"RecoverOnceAsync: {arg}");
				}
			}, "container_auction_recovery", default, 60000, TaskQueueWorkPolicy.SingleFlightJoin, "StartRecovery", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\Containers\\Settlement\\ContainerAuctionStore.cs", 175) != TaskQueueAdmitResult.Accepted)
			{
				Log.Write("ContainerAuctionStore admit rejected");
			}
		}, isnapitask: true);
	}

	public static async Task<ulong?> CreateRoundAsync(int containerId, DateTime auctionEndAt)
	{
		if (containerId <= 0)
		{
			return null;
		}
		return await EconomyWriteCoordinator.RunAsync(new string[1] { EconomyWriteCoordinator.Container(containerId) }, async () =>
		{
			MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
			ulong? result;
			await using (MySqlConnection connection = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase)))
			{
				await connection.OpenAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
				ulong? num;
				await using (MySqlTransaction tx = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
				{
					try
					{
						OpHeader opHeader = await ReadActiveRoundForUpdateAsync(connection, tx, containerId).ConfigureAwait(continueOnCapturedContext: false);
						if (opHeader == null)
						{
							goto IL_03a5;
						}
						foreach (BetPayload bet in opHeader.Payload.Bets)
						{
							if (bet.Status == "active")
							{
								bet.Status = "refund_pending";
							}
						}
						if (await PersistRoundInTxAsync(connection, tx, opHeader, "closed", clearActiveKey: true, "superseded_by_new_round", complete: true).ConfigureAwait(continueOnCapturedContext: false))
						{
							goto IL_03a5;
						}
						await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
						num = null;
						goto end_IL_01bf;
						IL_03a5:
						DateTime nowMsk = ServerTime.NowMsk;
						string text = SerializePayload(new RoundPayload
						{
							ServerRunId = ServerRunId,
							ContainerId = containerId,
							AuctionEndAt = auctionEndAt
						});
						string value = $"container_auction:round:{containerId}:{nowMsk:yyyyMMddHHmmss}:{Guid.NewGuid():N}";
						ulong roundId;
						await using (MySqlCommand insert = new MySqlCommand("INSERT INTO `economy_ops` (`op_key`,`domain`,`op_type`,`status`,`active_key`,`external_id`,`revision`,`payload_hash`,`payload_json`,`expires_at`,`created_at`,`updated_at`) VALUES (@k,@d,@ot,@st,@ak,@cid,0,@h,@p,@end,@now,@now)", connection, tx))
						{
							insert.Parameters.AddWithValue("@k", value);
							insert.Parameters.AddWithValue("@d", "container_auction");
							insert.Parameters.AddWithValue("@ot", "round");
							insert.Parameters.AddWithValue("@st", "active");
							insert.Parameters.AddWithValue("@ak", "1");
							insert.Parameters.AddWithValue("@cid", containerId);
							insert.Parameters.AddWithValue("@h", EconomyOps.HashPayload(text));
							insert.Parameters.AddWithValue("@p", text);
							insert.Parameters.AddWithValue("@end", auctionEndAt);
							insert.Parameters.AddWithValue("@now", nowMsk);
							await insert.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
							roundId = (ulong)insert.LastInsertedId;
						}
						if (roundId == 0L)
						{
							await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
							num = null;
						}
						else
						{
							await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
							num = roundId;
						}
						end_IL_01bf:;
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
						Log.Write($"CreateRoundAsync container={containerId}: {arg}");
						num = null;
					}
				}
				result = num;
			}
			return result;
		}).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static async Task<PlaceBetResult> PlaceBetAsync(Container container, ExtPlayer player, long bet, string paymentType)
	{
		if (container == null || player == null || bet <= 0)
		{
			return PlaceBetResult.Error;
		}
		CharacterData characterData = player.GetCharacterData();
		AccountData accountData = player.GetAccountData();
		if (characterData == null || accountData == null || container.Settings == null)
		{
			return PlaceBetResult.Error;
		}
		if (CharacterWipeJobs.IsMutationBlocked(characterData.UUID))
		{
			return PlaceBetResult.Error;
		}
		bool isDonate = container.Settings.IsDonate;
		string resolvedPayment = (isDonate ? "TraceCoins" : paymentType);
		if (resolvedPayment != "Wallet" && resolvedPayment != "Card" && resolvedPayment != "TraceCoins")
		{
			return PlaceBetResult.InvalidPayment;
		}
		long commission = (long)((double)bet * 0.1);
		long totalBet = bet + container.NonRefDep + commission;
		int uuid = characterData.UUID;
		string login = accountData.Login ?? "";
		string name = characterData.FirstName + "_" + characterData.LastName;
		int containerId = container.Id;
		ulong roundId = container.DurableRoundId.GetValueOrDefault();
		if (roundId == 0L)
		{
			return PlaceBetResult.Inactive;
		}
		List<string> list = new List<string> { EconomyWriteCoordinator.Container(containerId) };
		string payerType;
		int payerId;
		if (resolvedPayment == "Card")
		{
			payerType = "bank";
			payerId = characterData.Bank;
			if (payerId <= 0 || !NeptuneEvo.MoneySystem.Bank.AccountExists(payerId))
			{
				return PlaceBetResult.Error;
			}
			list.Add(EconomyWriteCoordinator.Bank(payerId));
		}
		else if (resolvedPayment == "TraceCoins")
		{
			payerType = "account";
			payerId = (int)((accountData.AccountId > 0) ? accountData.AccountId : 0);
			if (payerId <= 0)
			{
				return PlaceBetResult.Error;
			}
		}
		else
		{
			payerType = "character";
			payerId = uuid;
			list.Add(EconomyWriteCoordinator.Character(uuid));
		}
		return await EconomyWriteCoordinator.RunAsync(list, async () =>
		{
			if (payerType == "character")
			{
				await Money.FlushMoneyHeldAsync(payerId).ConfigureAwait(continueOnCapturedContext: false);
			}
			else if (payerType == "bank")
			{
				await using ServerBD db = ServerDb.OpenMain();
				await NeptuneEvo.MoneySystem.Bank.SaveHeldAsync(db, payerId).ConfigureAwait(continueOnCapturedContext: false);
			}
			long sessionId = ((payerType == "character") ? EconomyRamProjection.CaptureSession(payerId) : 0);
			long bankGen = ((payerType == "bank") ? NeptuneEvo.MoneySystem.Bank.CaptureGenerationHeld(payerId) : 0);
			MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
			PlaceBetResult result;
			await using (MySqlConnection connection = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase)))
			{
				await connection.OpenAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
				PlaceBetResult placeBetResult;
				await using (MySqlTransaction tx = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
				{
					try
					{
						OpHeader round = await ReadRoundForUpdateAsync(connection, tx, roundId).ConfigureAwait(continueOnCapturedContext: false);
						if (round == null || round.Status != "active" || !string.Equals(round.ActiveKey, "1", StringComparison.Ordinal))
						{
							await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
							placeBetResult = PlaceBetResult.Inactive;
						}
						else
						{
							BetPayload prev = null;
							int num = 0;
							foreach (BetPayload bet2 in round.Payload.Bets)
							{
								num = Math.Max(num, bet2.BetSeq);
								if (bet2.Status == "active")
								{
									prev = bet2;
								}
							}
							int betSeq = num + 1;
							DateTime now = ServerTime.NowMsk;
							string operationKey = $"container_auction:bet:{roundId}:{betSeq}";
							if (!(await DebitPayerInTx(connection, tx, payerType, payerId, totalBet, operationKey).ConfigureAwait(continueOnCapturedContext: false)))
							{
								await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
								placeBetResult = PlaceBetResult.InsufficientFunds;
							}
							else
							{
								if (prev != null)
								{
									prev.Status = "refund_pending";
								}
								long nonRefDep = container.NonRefDep;
								BetPayload item = new BetPayload
								{
									BetSeq = betSeq,
									Uuid = uuid,
									Login = login,
									Name = name,
									PaymentType = resolvedPayment,
									PayerTargetType = payerType,
									PayerTargetId = payerId,
									Price = bet,
									Commission = commission,
									NonRefDep = nonRefDep,
									RefundableAmount = bet + commission + nonRefDep,
									Status = "active"
								};
								round.Payload.Bets.Add(item);
								string payload = JsonConvert.SerializeObject(new
								{
									containerId = containerId,
									roundId = roundId,
									betSeq = betSeq,
									uuid = uuid,
									bet = bet,
									commission = commission,
									totalBet = totalBet,
									paymentType = resolvedPayment
								});
								await InsertEffectInTx(connection, tx, roundId, "bet_debit", $"container:{roundId}:bet:{betSeq}:debit", betSeq.ToString(), payload, now).ConfigureAwait(continueOnCapturedContext: false);
								if (!(await PersistRoundInTxAsync(connection, tx, round, "active", clearActiveKey: false).ConfigureAwait(continueOnCapturedContext: false)))
								{
									await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
									placeBetResult = PlaceBetResult.Error;
								}
								else
								{
									await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
									if (payerType == "character")
									{
										if (sessionId > 0 && !EconomyRamProjection.ApplyCommittedMoneyDelta(payerId, sessionId, -totalBet))
										{
											using MySqlCommand read = new MySqlCommand("SELECT `money` FROM `characters` WHERE `uuid`=@u LIMIT 1");
											read.Parameters.AddWithValue("@u", payerId);
											using DataTable dataTable = await MySQL.QueryReadAsync(read).ConfigureAwait(continueOnCapturedContext: false);
											if (dataTable != null && dataTable.Rows.Count > 0)
											{
												EconomyRamProjection.SyncMoneyFromSqlHeld(payerId, Convert.ToInt64(dataTable.Rows[0]["money"]));
											}
										}
									}
									else if (!(payerType == "bank"))
									{
										await SyncTraceCoinsAsync(login, payerId).ConfigureAwait(continueOnCapturedContext: false);
									}
									else
									{
										NeptuneEvo.MoneySystem.Bank.BankApplyCommittedOutcome bankApplyCommittedOutcome = NeptuneEvo.MoneySystem.Bank.ApplyCommittedBalanceDeltaHeld(payerId, bankGen, -totalBet, out var actualGeneration);
										string code;
										switch (bankApplyCommittedOutcome)
										{
										case NeptuneEvo.MoneySystem.Bank.BankApplyCommittedOutcome.GenerationMismatch:
											code = "container_bet_bank_generation_mismatch";
											goto IL_0ca2;
										case NeptuneEvo.MoneySystem.Bank.BankApplyCommittedOutcome.MissingAccount:
											code = "container_bet_bank_missing_account";
											goto IL_0ca2;
										case NeptuneEvo.MoneySystem.Bank.BankApplyCommittedOutcome.Overdraft:
											code = "container_bet_bank_apply_overdraft";
											goto IL_0ca2;
										default:
											code = "container_bet_bank_apply_bad_args";
											goto IL_0ca2;
										case NeptuneEvo.MoneySystem.Bank.BankApplyCommittedOutcome.Applied:
											break;
											IL_0ca2:
											EconomyIntegrityDiagnostics.AlertImpossible(code, $"round={roundId} bankId={payerId} expectedGen={bankGen} actualGen={actualGeneration} outcome={bankApplyCommittedOutcome}");
											await SyncBankAsync(payerId).ConfigureAwait(continueOnCapturedContext: false);
											break;
										}
									}
									int upTime = 0;
									DateTime? newEnd = null;
									await Trigger.RunOnMainThreadAsync(() =>
									{
										if (ServerTime.NowMsk.AddSeconds(Config.TIME_RULE_TO_ADD_BY_BET) >= container.FinishAuctionTime)
										{
											container.FinishAuctionTime = container.FinishAuctionTime.AddSeconds(Config.TIME_ADD_AUCTION_BY_BET);
											upTime = Config.TIME_ADD_AUCTION_BY_BET;
											newEnd = container.FinishAuctionTime;
											container.UpdateMenuByType("waitSeconds", (container.FinishAuctionTime - ServerTime.NowMsk).TotalSeconds.ToString(CultureInfo.InvariantCulture));
										}
										BetData item2 = new BetData(uuid, login, name, bet, commission, resolvedPayment, nonRefDep)
										{
											UpTime = upTime
										};
										container.Bets.Add(item2);
										container.UpdateMenuByType("bets", JsonConvert.SerializeObject(container.Bets));
										container.UpdateMenuByType("currentBet", container.GetCurrentPrice().ToString());
										ClientEvents.client_containers_stateInRange(container.Position, 250f, container.Id, true, container.GetCurrentPrice());
									}, "PlaceBetAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\Containers\\Settlement\\ContainerAuctionStore.cs", 465).ConfigureAwait(continueOnCapturedContext: false);
									if (newEnd.HasValue)
									{
										await EconomyWriteCoordinator.RunAsync(new string[1] { EconomyWriteCoordinator.Container(containerId) }, async () =>
										{
											MysqlSettings mysqlSettings2 = Settings.ReadAsync("mainDB", new MysqlSettings());
											await using MySqlConnection conn = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings2, mysqlSettings2.DataBase));
											await conn.OpenAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
											await using MySqlTransaction endTx = await conn.BeginTransactionAsync(IsolationLevel.ReadCommitted, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
											try
											{
												OpHeader opHeader = await ReadRoundForUpdateAsync(conn, endTx, roundId).ConfigureAwait(continueOnCapturedContext: false);
												if (opHeader == null || opHeader.Status != "active")
												{
													await endTx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
												}
												else
												{
													opHeader.Payload.AuctionEndAt = newEnd.Value;
													opHeader.ExpiresAt = newEnd.Value;
													await PersistRoundInTxAsync(conn, endTx, opHeader, "active", clearActiveKey: false).ConfigureAwait(continueOnCapturedContext: false);
													await endTx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
												}
											}
											catch
											{
												try
												{
													await endTx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
												}
												catch
												{
												}
												throw;
											}
										}).ConfigureAwait(continueOnCapturedContext: false);
									}
									if (prev != null)
									{
										await RefundBetAsync(ToBetRow(roundId, prev)).ConfigureAwait(continueOnCapturedContext: false);
									}
									placeBetResult = PlaceBetResult.Ok;
								}
							}
						}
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
						Log.Write($"PlaceBetAsync container={containerId} uuid={uuid}: {arg}");
						placeBetResult = PlaceBetResult.Error;
					}
				}
				result = placeBetResult;
			}
			return result;
		}).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static async Task<bool> FinishRoundAsync(Container container, PrizeData? prize)
	{
		if (container == null)
		{
			return false;
		}
		ulong roundId = container.DurableRoundId.GetValueOrDefault();
		if (roundId == 0L)
		{
			return true;
		}
		int id = container.Id;
		return await EconomyWriteCoordinator.RunAsync(new string[1] { EconomyWriteCoordinator.Container(id) }, async () =>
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
						OpHeader round = await ReadRoundForUpdateAsync(connection, tx, roundId).ConfigureAwait(continueOnCapturedContext: false);
						if (round == null)
						{
							await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
							flag = false;
						}
						else if (round.Status != "active")
						{
							await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
							flag = true;
						}
						else
						{
							BetPayload betPayload = null;
							foreach (BetPayload item in round.Payload.Bets.OrderByDescending((BetPayload x) => x.BetSeq))
							{
								if (item.Status == "active")
								{
									betPayload = item;
									break;
								}
							}
							DateTime nowMsk = ServerTime.NowMsk;
							string nextStatus = ((betPayload == null) ? "closed" : "prize_pending");
							round.Payload.FinishAt = nowMsk;
							round.Payload.ClaimDeadlineAt = null;
							if (betPayload != null)
							{
								betPayload.Status = "winner";
								round.Payload.WinnerUuid = betPayload.Uuid;
								round.Payload.WinnerLogin = betPayload.Login;
							}
							if (prize != null)
							{
								round.Payload.Prize = new PrizeSnapshot
								{
									Model = prize.Model,
									Price = prize.Price,
									Rarity = prize.Rarity,
									IsDonate = prize.IsDonate,
									Chance = prize.Chance
								};
							}
							await InsertEffectInTx(connection, tx, roundId, "round_finalize", $"container:{roundId}:finalize", "round", JsonConvert.SerializeObject(new
							{
								roundId = roundId,
								winnerUuid = betPayload?.Uuid,
								nextStatus = nextStatus
							}), nowMsk).ConfigureAwait(continueOnCapturedContext: false);
							if (!(await PersistRoundInTxAsync(connection, tx, round, nextStatus, clearActiveKey: true, null, nextStatus == "closed").ConfigureAwait(continueOnCapturedContext: false)))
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
						Log.Write($"FinishRoundAsync round={roundId}: {arg}");
						flag = false;
					}
				}
				result = flag;
			}
			return result;
		}).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static async Task<PrizeSettleOutcome> SettlePrizeAsync(ulong roundId, int containerId, int winnerUuid, string winnerLogin, long price, bool isDonate)
	{
		if (roundId == 0L || winnerUuid <= 0 || price < 0)
		{
			return PrizeSettleOutcome.Failed;
		}
		string effectType = (isDonate ? "prize_tracecoins" : "prize_cash");
		string effectKey = $"container:{roundId}:{effectType}";
		string moneyKey = (isDonate ? $"container:prize:tc:{roundId}:{winnerUuid}:{price}" : $"container:prize:{roundId}:{winnerUuid}:{price}");
		string payload = JsonConvert.SerializeObject(new { winnerUuid, price, isDonate, containerId });
		if (await IsRoundPrizeSettledAsync(roundId).ConfigureAwait(continueOnCapturedContext: false))
		{
			if (!isDonate && price > 0)
			{
				string a = await EconomyLedger.ReadStatusByCreditKeyAsync(moneyKey).ConfigureAwait(continueOnCapturedContext: false);
				if (string.Equals(a, "applied", StringComparison.Ordinal))
				{
					await MarkRoundSoldAsync(roundId).ConfigureAwait(continueOnCapturedContext: false);
					return PrizeSettleOutcome.AlreadySettled;
				}
				if (!string.Equals(a, "pending", StringComparison.Ordinal))
				{
					return await EconomyWriteCoordinator.RunAsync(new string[1] { EconomyWriteCoordinator.Character(winnerUuid) }, async () =>
					{
						MysqlSettings mysqlSettings2 = Settings.ReadAsync("mainDB", new MysqlSettings());
						PrizeSettleOutcome result2;
						await using (MySqlConnection deadConn = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings2, mysqlSettings2.DataBase)))
						{
							await deadConn.OpenAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
							PrizeSettleOutcome prizeSettleOutcome2;
							await using (MySqlTransaction deadTx = await deadConn.BeginTransactionAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
							{
								try
								{
									if (await TryMarkPrizeDeadVerifiedInTx(deadConn, deadTx, roundId).ConfigureAwait(continueOnCapturedContext: false))
									{
										await deadTx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
										prizeSettleOutcome2 = PrizeSettleOutcome.CreditDead;
									}
									else
									{
										await deadTx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
										prizeSettleOutcome2 = PrizeSettleOutcome.Failed;
									}
								}
								catch
								{
									try
									{
										await deadTx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
									}
									catch
									{
									}
									throw;
								}
							}
							result2 = prizeSettleOutcome2;
						}
						return result2;
					}).ConfigureAwait(continueOnCapturedContext: false);
				}
				if (EconomyWipeBarrier.IsWalletBlocked(winnerUuid))
				{
					return PrizeSettleOutcome.WalletBlocked;
				}
				if (!(await EconomyWriteCoordinator.RunAsync(new string[1] { EconomyWriteCoordinator.Character(winnerUuid) }, async () =>
				{
					if (EconomyWipeBarrier.IsWalletBlocked(winnerUuid))
					{
						return false;
					}
					MysqlSettings mysqlSettings2 = Settings.ReadAsync("mainDB", new MysqlSettings());
					bool result2;
					await using (MySqlConnection earlyConn = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings2, mysqlSettings2.DataBase)))
					{
						await earlyConn.OpenAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
						bool flag;
						await using (MySqlTransaction earlyTx = await earlyConn.BeginTransactionAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
						{
							try
							{
								if (string.Equals(await EconomyLedger.ReadStatusForUpdateInTx(earlyConn, earlyTx, moneyKey).ConfigureAwait(continueOnCapturedContext: false), "applied", StringComparison.Ordinal))
								{
									await earlyTx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
									using MySqlCommand syncApplied = new MySqlCommand("SELECT `money` FROM `characters` WHERE `uuid`=@u LIMIT 1");
									syncApplied.Parameters.AddWithValue("@u", winnerUuid);
									using DataTable dataTable = await MySQL.QueryReadAsync(syncApplied).ConfigureAwait(continueOnCapturedContext: false);
									if (dataTable != null && dataTable.Rows.Count > 0)
									{
										EconomyRamProjection.SyncMoneyFromSqlHeld(winnerUuid, Convert.ToInt64(dataTable.Rows[0]["money"]));
									}
									flag = true;
								}
								else
								{
									await Money.FlushMoneyHeldAsync(winnerUuid).ConfigureAwait(continueOnCapturedContext: false);
									if (!(await EconomyLedger.TryApplyCharacterCreditByKeyInTx(earlyConn, earlyTx, moneyKey).ConfigureAwait(continueOnCapturedContext: false)))
									{
										await earlyTx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
										flag = false;
									}
									else
									{
										await earlyTx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
										using MySqlCommand sync = new MySqlCommand("SELECT `money` FROM `characters` WHERE `uuid`=@u LIMIT 1");
										sync.Parameters.AddWithValue("@u", winnerUuid);
										using DataTable dataTable2 = await MySQL.QueryReadAsync(sync).ConfigureAwait(continueOnCapturedContext: false);
										if (dataTable2 != null && dataTable2.Rows.Count > 0)
										{
											EconomyRamProjection.SyncMoneyFromSqlHeld(winnerUuid, Convert.ToInt64(dataTable2.Rows[0]["money"]));
										}
										flag = true;
									}
								}
							}
							catch
							{
								try
								{
									await earlyTx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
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
				}).ConfigureAwait(continueOnCapturedContext: false)))
				{
					return EconomyWipeBarrier.IsWalletBlocked(winnerUuid) ? PrizeSettleOutcome.WalletBlocked : PrizeSettleOutcome.Failed;
				}
				await MarkRoundSoldAsync(roundId).ConfigureAwait(continueOnCapturedContext: false);
				return PrizeSettleOutcome.Settled;
			}
			await MarkRoundSoldAsync(roundId).ConfigureAwait(continueOnCapturedContext: false);
			return PrizeSettleOutcome.AlreadySettled;
		}
		if (isDonate)
		{
			if (EconomyWipeBarrier.IsWalletBlocked(winnerUuid))
			{
				return PrizeSettleOutcome.WalletBlocked;
			}
			int accountId = (await EconomyTraceCoins.ResolveAccountIdByUuidAsync(winnerUuid).ConfigureAwait(continueOnCapturedContext: false)).GetValueOrDefault();
			if (accountId <= 0)
			{
				accountId = (await EconomyTraceCoins.ResolveAccountIdByLoginAsync(winnerLogin).ConfigureAwait(continueOnCapturedContext: false)).GetValueOrDefault();
			}
			if (accountId <= 0)
			{
				return PrizeSettleOutcome.Failed;
			}
			MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
			PrizeSettleOutcome result;
			await using (MySqlConnection connection = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase)))
			{
				await connection.OpenAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
				PrizeSettleOutcome prizeSettleOutcome;
				await using (MySqlTransaction tx = await connection.BeginTransactionAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
				{
					try
					{
						EconomyOpRow economyOpRow = await EconomyOps.ReadByKeyForUpdateAsync(connection, tx, moneyKey).ConfigureAwait(continueOnCapturedContext: false);
						bool priorDone = economyOpRow != null && EconomyOps.IsTerminalSuccess(economyOpRow.Status);
						if (await EconomyTraceCoins.TryApplyByAccountIdInTxAsync(connection, tx, moneyKey, "container_auction", "prize_tracecoins", accountId, (int)price).ConfigureAwait(continueOnCapturedContext: false))
						{
							goto IL_0ba5;
						}
						EconomyOpRow economyOpRow2 = await EconomyOps.ReadByKeyForUpdateAsync(connection, tx, moneyKey).ConfigureAwait(continueOnCapturedContext: false);
						if (economyOpRow2 != null && EconomyOps.IsTerminalSuccess(economyOpRow2.Status))
						{
							priorDone = true;
							goto IL_0ba5;
						}
						await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
						prizeSettleOutcome = PrizeSettleOutcome.Failed;
						goto end_IL_0950;
						IL_0ba5:
						await InsertEffectInTx(connection, tx, roundId, effectType, effectKey, "prize", payload, ServerTime.NowMsk).ConfigureAwait(continueOnCapturedContext: false);
						await using (MySqlCommand upd = new MySqlCommand("UPDATE `economy_ops` SET `status`=@st,`updated_at`=@now,`completed_at`=@now WHERE `id`=@id AND `domain`='container_auction' AND `status` IN (@pending,@finished,@sold)", connection, tx))
						{
							upd.Parameters.AddWithValue("@st", "prize_sold");
							upd.Parameters.AddWithValue("@now", ServerTime.NowMsk);
							upd.Parameters.AddWithValue("@id", roundId);
							upd.Parameters.AddWithValue("@pending", "prize_pending");
							upd.Parameters.AddWithValue("@finished", "finished");
							upd.Parameters.AddWithValue("@sold", "prize_sold");
							await upd.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
						}
						await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
						await SyncTraceCoinsAsync(winnerLogin, accountId).ConfigureAwait(continueOnCapturedContext: false);
						prizeSettleOutcome = ((!priorDone) ? PrizeSettleOutcome.Settled : PrizeSettleOutcome.AlreadySettled);
						end_IL_0950:;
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
				result = prizeSettleOutcome;
			}
			return result;
		}
		if (EconomyWipeBarrier.IsWalletBlocked(winnerUuid))
		{
			return PrizeSettleOutcome.WalletBlocked;
		}
		return await EconomyWriteCoordinator.RunAsync(new string[1] { EconomyWriteCoordinator.Character(winnerUuid) }, async () =>
		{
			if (EconomyWipeBarrier.IsWalletBlocked(winnerUuid))
			{
				return PrizeSettleOutcome.WalletBlocked;
			}
			MysqlSettings mysqlSettings2 = Settings.ReadAsync("mainDB", new MysqlSettings());
			PrizeSettleOutcome result2;
			await using (MySqlConnection conn = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings2, mysqlSettings2.DataBase)))
			{
				await conn.OpenAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
				PrizeSettleOutcome prizeSettleOutcome2;
				await using (MySqlTransaction tx2 = await conn.BeginTransactionAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
				{
					try
					{
						bool alreadyApplied;
						long sessionId;
						bool appliedThisSettle;
						if (price == 0L)
						{
							await InsertEffectInTx(conn, tx2, roundId, effectType, effectKey, "prize", payload, ServerTime.NowMsk).ConfigureAwait(continueOnCapturedContext: false);
							await using (MySqlCommand upd2 = new MySqlCommand("UPDATE `economy_ops` SET `status`=@st,`updated_at`=@now,`completed_at`=@now WHERE `id`=@id AND `domain`='container_auction' AND `status` IN (@pending,@finished,@sold)", conn, tx2))
							{
								upd2.Parameters.AddWithValue("@st", "prize_sold");
								upd2.Parameters.AddWithValue("@now", ServerTime.NowMsk);
								upd2.Parameters.AddWithValue("@id", roundId);
								upd2.Parameters.AddWithValue("@pending", "prize_pending");
								upd2.Parameters.AddWithValue("@finished", "finished");
								upd2.Parameters.AddWithValue("@sold", "prize_sold");
								await upd2.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
							}
							await tx2.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
							prizeSettleOutcome2 = PrizeSettleOutcome.Settled;
						}
						else if (!(await EconomyLedger.EnqueueInTransaction(conn, tx2, moneyKey, "character", winnerUuid, price, "container_prize_cash").ConfigureAwait(continueOnCapturedContext: false)))
						{
							await tx2.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
							prizeSettleOutcome2 = PrizeSettleOutcome.Failed;
						}
						else
						{
							string a2 = await EconomyLedger.ReadStatusForUpdateInTx(conn, tx2, moneyKey).ConfigureAwait(continueOnCapturedContext: false);
							alreadyApplied = string.Equals(a2, "applied", StringComparison.Ordinal);
							bool flag = string.Equals(a2, "pending", StringComparison.Ordinal);
							if (!alreadyApplied && !flag)
							{
								if (await TryMarkPrizeDeadVerifiedInTx(conn, tx2, roundId).ConfigureAwait(continueOnCapturedContext: false))
								{
									await tx2.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
									prizeSettleOutcome2 = PrizeSettleOutcome.CreditDead;
								}
								else
								{
									await tx2.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
									prizeSettleOutcome2 = PrizeSettleOutcome.Failed;
								}
							}
							else
							{
								sessionId = 0L;
								appliedThisSettle = false;
								if (!flag || price <= 0)
								{
									goto IL_0a7f;
								}
								sessionId = EconomyRamProjection.CaptureSession(winnerUuid);
								await Money.FlushMoneyHeldAsync(winnerUuid).ConfigureAwait(continueOnCapturedContext: false);
								if (await EconomyLedger.TryApplyCharacterCreditByKeyInTx(conn, tx2, moneyKey).ConfigureAwait(continueOnCapturedContext: false))
								{
									appliedThisSettle = true;
									goto IL_0a7f;
								}
								await tx2.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
								prizeSettleOutcome2 = (EconomyWipeBarrier.IsWalletBlocked(winnerUuid) ? PrizeSettleOutcome.WalletBlocked : PrizeSettleOutcome.Failed);
							}
						}
						goto end_IL_022c;
						IL_0a7f:
						await InsertEffectInTx(conn, tx2, roundId, effectType, effectKey, "prize", payload, ServerTime.NowMsk).ConfigureAwait(continueOnCapturedContext: false);
						await using (MySqlCommand upd2 = new MySqlCommand("UPDATE `economy_ops` SET `status`=@st,`updated_at`=@now,`completed_at`=@now WHERE `id`=@id AND `domain`='container_auction' AND `status` IN (@pending,@finished,@sold)", conn, tx2))
						{
							upd2.Parameters.AddWithValue("@st", "prize_sold");
							upd2.Parameters.AddWithValue("@now", ServerTime.NowMsk);
							upd2.Parameters.AddWithValue("@id", roundId);
							upd2.Parameters.AddWithValue("@pending", "prize_pending");
							upd2.Parameters.AddWithValue("@finished", "finished");
							upd2.Parameters.AddWithValue("@sold", "prize_sold");
							await upd2.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
						}
						await tx2.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
						if (appliedThisSettle | alreadyApplied)
						{
							using MySqlCommand upd2 = new MySqlCommand("SELECT `money` FROM `characters` WHERE `uuid`=@u LIMIT 1");
							upd2.Parameters.AddWithValue("@u", winnerUuid);
							using DataTable dataTable = await MySQL.QueryReadAsync(upd2).ConfigureAwait(continueOnCapturedContext: false);
							if (dataTable != null && dataTable.Rows.Count > 0)
							{
								EconomyRamProjection.SyncMoneyFromSqlHeld(winnerUuid, Convert.ToInt64(dataTable.Rows[0]["money"]));
							}
							else if (appliedThisSettle && sessionId > 0)
							{
								EconomyRamProjection.ApplyCommittedMoneyDelta(winnerUuid, sessionId, price);
							}
						}
						prizeSettleOutcome2 = ((!alreadyApplied) ? PrizeSettleOutcome.Settled : PrizeSettleOutcome.AlreadySettled);
						end_IL_022c:;
					}
					catch
					{
						try
						{
							await tx2.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
						}
						catch
						{
						}
						throw;
					}
				}
				result2 = prizeSettleOutcome2;
			}
			return result2;
		}).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static async Task<bool> TryMarkPrizeDeadVerifiedInTx(MySqlConnection conn, MySqlTransaction tx, ulong roundId)
	{
		int deadUpdated;
		await using (MySqlCommand dead = new MySqlCommand("UPDATE `economy_ops` SET `status`=@st,`updated_at`=@now,`completed_at`=@now WHERE `id`=@id AND `domain`='container_auction' AND `status` IN (@pending,@finished,@sold)", conn, tx))
		{
			dead.Parameters.AddWithValue("@st", "prize_dead");
			dead.Parameters.AddWithValue("@now", ServerTime.NowMsk);
			dead.Parameters.AddWithValue("@id", roundId);
			dead.Parameters.AddWithValue("@pending", "prize_pending");
			dead.Parameters.AddWithValue("@finished", "finished");
			dead.Parameters.AddWithValue("@sold", "prize_sold");
			deadUpdated = await dead.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
		}
		string roundStatus = null;
		await using (MySqlCommand dead = new MySqlCommand("SELECT `status` FROM `economy_ops` WHERE `id`=@id AND `domain`='container_auction' LIMIT 1", conn, tx))
		{
			dead.Parameters.AddWithValue("@id", roundId);
			object obj = await dead.ExecuteScalarAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			if (obj != null && obj != DBNull.Value)
			{
				roundStatus = Convert.ToString(obj);
			}
		}
		if (string.Equals(roundStatus, "prize_dead", StringComparison.Ordinal) || string.Equals(roundStatus, "closed", StringComparison.Ordinal))
		{
			return true;
		}
		EconomyIntegrityDiagnostics.AlertImpossible("container_prize_dead_update_miss", string.Format("round={0} affected={1} status={2}", roundId, deadUpdated, roundStatus ?? "missing"));
		return false;
	}

	private static async Task MarkRoundSoldAsync(ulong roundId)
	{
		using MySqlCommand upd = new MySqlCommand("UPDATE `economy_ops` SET `status`=@st,`updated_at`=@now,`completed_at`=@now WHERE `id`=@id AND `domain`='container_auction' AND `status` IN (@pending,@finished,@sold)");
		upd.Parameters.AddWithValue("@st", "prize_sold");
		upd.Parameters.AddWithValue("@now", ServerTime.NowMsk);
		upd.Parameters.AddWithValue("@id", roundId);
		upd.Parameters.AddWithValue("@pending", "prize_pending");
		upd.Parameters.AddWithValue("@finished", "finished");
		upd.Parameters.AddWithValue("@sold", "prize_sold");
		await MySQL.QueryAsync(upd).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static Task<VehicleGrantResult> GrantVehiclePrizeAsync(ulong roundId, int winnerUuid, string model)
	{
		IReadOnlyList<string> bagKeys = InventoryWriteChannel.OrderedBagKeys($"char_{winnerUuid}", $"warehouse_{winnerUuid}");
		Func<CancellationToken, Task<VehicleGrantResult>> work = (CancellationToken _) => GrantVehiclePrizeInnerAsync(roundId, winnerUuid, model);
		string operationKey = $"container:{roundId}:prize_vehicle";
		return InventoryWriteChannel.RunAsync(bagKeys, work, default, operationKey);
	}

	private static async Task<VehicleGrantResult> GrantVehiclePrizeInnerAsync(ulong roundId, int winnerUuid, string model)
	{
		VehicleGrantResult result = new VehicleGrantResult
		{
			Model = (model ?? ""),
			WinnerUuid = winnerUuid
		};
		if (roundId == 0L || winnerUuid <= 0 || string.IsNullOrEmpty(model))
		{
			result.Error = ((roundId == 0L) ? "no_round" : "invalid_args");
			return result;
		}
		string effectKey = $"container:{roundId}:prize_vehicle";
		string grantKey = effectKey;
		string locationName = $"char_{winnerUuid}";
		MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
		VehicleGrantResult result2;
		await using (MySqlConnection connection = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase)))
		{
			await connection.OpenAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			VehicleGrantResult vehicleGrantResult;
			await using (MySqlTransaction tx = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
			{
				try
				{
					OpHeader round = await ReadRoundForUpdateAsync(connection, tx, roundId).ConfigureAwait(continueOnCapturedContext: false);
					if (round == null)
					{
						await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
						result.Error = "round_missing";
						vehicleGrantResult = result;
					}
					else
					{
						int? winnerUuid2 = round.Payload.WinnerUuid;
						int? vehicleAutoId = round.Payload.VehicleAutoId;
						string status = round.Status;
						PrizeSnapshot prize = round.Payload.Prize;
						if (!winnerUuid2.HasValue || winnerUuid2.Value != winnerUuid)
						{
							await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
							result.Error = "winner_mismatch";
							vehicleGrantResult = result;
						}
						else if (prize != null && !string.IsNullOrEmpty(prize.Model) && !string.Equals(prize.Model, model, StringComparison.OrdinalIgnoreCase))
						{
							await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
							result.Error = "model_mismatch";
							vehicleGrantResult = result;
						}
						else
						{
							EffectSnap effectSnap = await ReadEffectInTxAsync(connection, tx, effectKey).ConfigureAwait(continueOnCapturedContext: false);
							if (string.Equals(status, "prize_claimed", StringComparison.Ordinal) || (vehicleAutoId.HasValue && vehicleAutoId.Value > 0) || (effectSnap != null && string.Equals(effectSnap.Status, "applied", StringComparison.Ordinal)))
							{
								if (effectSnap != null)
								{
									ApplyPayloadToResult(result, effectSnap.PayloadJson, vehicleAutoId);
								}
								if (result.VehicleAutoId <= 0 && vehicleAutoId.HasValue && vehicleAutoId.Value > 0)
								{
									result.VehicleAutoId = vehicleAutoId.Value;
								}
								if (result.VehicleAutoId > 0 && (string.IsNullOrEmpty(result.Number) || string.IsNullOrEmpty(result.Model)))
								{
									Vehicles vehicles = await LoadVehicleRowInTxAsync(connection, tx, result.VehicleAutoId).ConfigureAwait(continueOnCapturedContext: false);
									if (vehicles != null)
									{
										result.VehicleAutoId = vehicles.AutoId;
										if (string.IsNullOrEmpty(result.Number))
										{
											result.Number = vehicles.Number;
										}
										if (string.IsNullOrEmpty(result.Model))
										{
											result.Model = vehicles.Model;
										}
										if (result.HomeId <= 0)
										{
											result.HomeId = vehicles.HomeId;
										}
									}
								}
								if (result.VehicleAutoId <= 0)
								{
									await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
									result.Error = "vehicle_ack_missing";
									result.Ok = false;
									vehicleGrantResult = result;
								}
								else
								{
									result.AlreadyApplied = true;
									result.Ok = true;
									if (!string.Equals(status, "prize_claimed", StringComparison.Ordinal))
									{
										await MarkRoundClaimedInTxAsync(connection, tx, round, result.VehicleAutoId, grantKey).ConfigureAwait(continueOnCapturedContext: false);
									}
									await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
									vehicleGrantResult = result;
								}
							}
							else if (!string.Equals(status, "prize_pending", StringComparison.Ordinal))
							{
								await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
								result.Error = "bad_status";
								vehicleGrantResult = result;
							}
							else if (!string.IsNullOrEmpty(round.Payload.VehicleGrantKey) && !string.Equals(round.Payload.VehicleGrantKey, grantKey, StringComparison.Ordinal))
							{
								await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
								result.Error = "grant_busy";
								vehicleGrantResult = result;
							}
							else
							{
								round.Payload.VehicleGrantKey = grantKey;
								if (!(await PersistRoundInTxAsync(connection, tx, round, "prize_pending", clearActiveKey: true).ConfigureAwait(continueOnCapturedContext: false)))
								{
									await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
									result.Error = "grant_busy";
									vehicleGrantResult = result;
								}
								else
								{
									string number = VehicleManager.GenerateNumber();
									int autoId;
									await using (MySqlCommand ins = new MySqlCommand("INSERT INTO `vehicles` (`number`,`owner_uuid`,`model`,`health`,`fuel`,`components`,`position`,`rotation`,`keynum`,`dirt`,`mileage`,`impounded`,`home_id`) VALUES (@n,@u,@m,1000,100,'{}','','',0,0,0,0,@h)", connection, tx))
									{
										ins.Parameters.AddWithValue("@n", number);
										ins.Parameters.AddWithValue("@u", winnerUuid);
										ins.Parameters.AddWithValue("@m", model);
										ins.Parameters.AddWithValue("@h", 0);
										await ins.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
										autoId = (int)ins.LastInsertedId;
									}
									string keyData = $"{autoId}_0";
									string dataId = locationName;
									string keyLocation = "inventory";
									List<ItemLedger.MutationSnap> keySnaps = null;
									try
									{
										ItemLedger.CommitPlanResult commitPlanResult = await ItemLedger.TryCommitPlanAsync(connection, tx, dataId, keyLocation, ItemId.CarKey, 1, keyData, 35, stack: false, 0).ConfigureAwait(continueOnCapturedContext: false);
										if (commitPlanResult.Ok)
										{
											keySnaps = commitPlanResult.Snaps;
										}
									}
									catch (MySqlException ex) when (ex.ErrorCode == MySqlErrorCode.DuplicateKeyEntry)
									{
										keySnaps = null;
									}
									if (keySnaps == null || keySnaps.Count == 0)
									{
										dataId = $"warehouse_{winnerUuid}";
										keyLocation = "warehouse";
										try
										{
											ItemLedger.CommitPlanResult commitPlanResult2 = await ItemLedger.TryCommitPlanAsync(connection, tx, dataId, keyLocation, ItemId.CarKey, 1, keyData, 10000, stack: false, 0).ConfigureAwait(continueOnCapturedContext: false);
											if (commitPlanResult2.Ok)
											{
												keySnaps = commitPlanResult2.Snaps;
											}
										}
										catch (MySqlException ex2) when (ex2.ErrorCode == MySqlErrorCode.DuplicateKeyEntry)
										{
											keySnaps = null;
										}
									}
									if (keySnaps == null || keySnaps.Count == 0)
									{
										await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
										result.Error = "inventory_full";
										vehicleGrantResult = result;
									}
									else
									{
										ItemLedger.MutationSnap mutationSnap = keySnaps[0];
										short keySlot = mutationSnap.SlotId;
										int keySqlId = mutationSnap.AutoId;
										string payload = BuildVehiclePayload(winnerUuid, model, autoId, number, keySqlId, keySlot, keyLocation);
										await UpsertVehicleEffectAppliedInTxAsync(connection, tx, roundId, effectKey, payload, autoId).ConfigureAwait(continueOnCapturedContext: false);
										await MarkRoundClaimedInTxAsync(connection, tx, round, autoId, grantKey).ConfigureAwait(continueOnCapturedContext: false);
										await InventoryDomainService.EnqueueProjectionInTransactionAsync(connection, tx, grantKey, keySnaps, refreshFromSql: true).ConfigureAwait(continueOnCapturedContext: false);
										await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
										result.Ok = true;
										result.VehicleAutoId = autoId;
										result.Number = number;
										result.KeySqlId = keySqlId;
										result.KeySlot = keySlot;
										result.KeyLocation = keyLocation;
										try
										{
											if (keySnaps.Count > 0)
											{
												await InventoryDomainService.ApplyLocalProjectionAsync(keySnaps).ConfigureAwait(continueOnCapturedContext: false);
											}
										}
										catch (Exception arg)
										{
											Log.Write($"GrantVehiclePrize project key round={roundId}: {arg}");
										}
										vehicleGrantResult = result;
									}
								}
							}
						}
					}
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
					Log.Write($"GrantVehiclePrize round={roundId}: {arg2}");
					result.Error = "exception";
					vehicleGrantResult = result;
				}
			}
			result2 = vehicleGrantResult;
		}
		return result2;
	}

	private static async Task<EffectSnap?> ReadEffectInTxAsync(MySqlConnection connection, MySqlTransaction tx, string effectKey)
	{
		EffectSnap result;
		await using (MySqlCommand cmd = new MySqlCommand("SELECT `status`,`payload_json` FROM `economy_effects` WHERE `effect_key`=@k LIMIT 1 FOR UPDATE", connection, tx))
		{
			cmd.Parameters.AddWithValue("@k", effectKey);
			EffectSnap effectSnap;
			await using (MySqlDataReader reader = await cmd.ExecuteReaderAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
			{
				effectSnap = ((await reader.ReadAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false)) ? new EffectSnap
				{
					Status = (reader.IsDBNull(0) ? "" : reader.GetString(0)),
					PayloadJson = (reader.IsDBNull(1) ? null : reader.GetString(1))
				} : null);
			}
			result = effectSnap;
		}
		return result;
	}

	private static async Task UpsertVehicleEffectAppliedInTxAsync(MySqlConnection connection, MySqlTransaction tx, ulong roundId, string effectKey, string payload, int vehicleAutoId)
	{
		await InsertEffectInTx(connection, tx, roundId, "prize_vehicle", effectKey, "vehicle", payload, ServerTime.NowMsk, vehicleAutoId.ToString()).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static async Task MarkRoundClaimedInTxAsync(MySqlConnection connection, MySqlTransaction tx, OpHeader round, int? vehicleAutoId, string grantKey)
	{
		round.Payload.VehicleGrantKey = grantKey;
		if (vehicleAutoId.HasValue && vehicleAutoId.Value > 0)
		{
			round.Payload.VehicleAutoId = vehicleAutoId.Value;
		}
		await PersistRoundInTxAsync(connection, tx, round, "prize_claimed", clearActiveKey: true, null, complete: true).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static async Task<Vehicles?> LoadVehicleRowInTxAsync(MySqlConnection connection, MySqlTransaction tx, int autoId)
	{
		Vehicles result;
		await using (MySqlCommand cmd = new MySqlCommand("SELECT `auto_id`,`number`,`owner_uuid`,`model`,`health`,`fuel`,`home_id` FROM `vehicles` WHERE `auto_id`=@id LIMIT 1", connection, tx))
		{
			cmd.Parameters.AddWithValue("@id", autoId);
			Vehicles vehicles;
			await using (MySqlDataReader reader = await cmd.ExecuteReaderAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
			{
				vehicles = ((await reader.ReadAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false)) ? new Vehicles
				{
					AutoId = reader.GetInt32(0),
					Number = reader.GetString(1),
					OwnerUuid = reader.GetInt32(2),
					Model = reader.GetString(3),
					Health = reader.GetInt32(4),
					Fuel = reader.GetInt32(5),
					HomeId = reader.GetInt32(6),
					Components = "{}"
				} : null);
			}
			result = vehicles;
		}
		return result;
	}

	private static string BuildVehiclePayload(int winnerUuid, string model, int vehicleAutoId, string number, int keySqlId, int keySlot, string keyLocation)
	{
		return JsonConvert.SerializeObject(new { winnerUuid, model, vehicleAutoId, number, keySqlId, keySlot, keyLocation });
	}

	private static void ApplyPayloadToResult(VehicleGrantResult result, string? payloadJson, int? vehicleAutoId)
	{
		if (vehicleAutoId.HasValue && vehicleAutoId.Value > 0)
		{
			result.VehicleAutoId = vehicleAutoId.Value;
		}
		if (string.IsNullOrWhiteSpace(payloadJson))
		{
			return;
		}
		try
		{
			JObject jObject = JObject.Parse(payloadJson);
			if (result.VehicleAutoId <= 0)
			{
				result.VehicleAutoId = jObject.Value<int?>("vehicleAutoId").GetValueOrDefault();
			}
			result.Number = jObject.Value<string>("number") ?? result.Number;
			result.Model = jObject.Value<string>("model") ?? result.Model;
			result.KeySqlId = jObject.Value<int?>("keySqlId").GetValueOrDefault();
			result.KeySlot = jObject.Value<int?>("keySlot") ?? (-1);
			result.HomeId = jObject.Value<int?>("homeId") ?? result.HomeId;
			result.KeyLocation = jObject.Value<string>("keyLocation") ?? result.KeyLocation;
		}
		catch
		{
		}
	}

	public static void HydrateVehiclePrizeOnMainThread(ExtPlayer? player, VehicleGrantResult grant, string? prizeName = null)
	{
		if (grant == null || grant.VehicleAutoId <= 0 || string.IsNullOrEmpty(grant.Number))
		{
			return;
		}
		CharacterData characterData = player?.GetCharacterData();
		int num = ((grant.WinnerUuid > 0) ? grant.WinnerUuid : (characterData?.UUID ?? 0));
		if (num <= 0)
		{
			return;
		}
		NeptuneEvo.VehicleData.Models.VehicleData vehicleData = VehicleManager.GetVehicleToAutoId(grant.VehicleAutoId);
		if (vehicleData == null)
		{
			Color color = new Color(225, 225, 225);
			vehicleData = new NeptuneEvo.VehicleData.Models.VehicleData
			{
				SqlId = grant.VehicleAutoId,
				Number = grant.Number,
				OwnerUuid = num,
				Model = grant.Model,
				Health = 1000,
				Fuel = 100,
				HomeId = 0,
				Components = new VehicleCustomization
				{
					PrimColor = color,
					SecColor = color
				},
				Dirt = 0f,
				Mileage = 0
			};
			vehicleData.ComponentsJson = JsonConvert.SerializeObject(vehicleData.Components);
		}
		else
		{
			VehicleManager.EnsureComponentsLoaded(vehicleData);
		}
		VehicleManager.UpsertVehicle(vehicleData);
		NeptuneEvo.Core.GameLog.Money("system", $"player({num})", 1L, $"Container({grant.Model}), {grant.Number}, #{grant.VehicleAutoId})");
		VehicleManager.PersonalVehicleAssignResult personalVehicleAssignResult = VehicleManager.AssignPersonalVehicleToOwner(num, vehicleData, player, player != null);
		grant.HomeId = vehicleData.HomeId;
		if (player == null || characterData == null)
		{
			return;
		}
		if (string.Equals(grant.KeyLocation, "warehouse", StringComparison.Ordinal))
		{
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoSpaceInventoryThenSclad), 3000);
		}
		string text = (string.IsNullOrEmpty(prizeName) ? grant.Model : prizeName);
		Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Выигрыш в контейнере! " + text + " " + grant.Number, 3000);
		if (AirAutoRoom.isAirCar(grant.Model ?? ""))
		{
			return;
		}
		switch (personalVehicleAssignResult)
		{
		case VehicleManager.PersonalVehicleAssignResult.GarageAssigned:
		{
			Garage garage = ((vehicleData.HomeId <= 0) ? null : HouseManager.Houses.FirstOrDefault((House h) => h.ID == vehicleData.HomeId)?.GetGarageData());
			if (garage != null && (garage.Type == -1 || garage.Type == 6))
			{
				garage.GetVehicleFromGarage(grant.Number);
			}
			EventSys.SendCoolMsg(player, "Транспорт", "Покупка транспорта", LangFunc.GetText(LangType.Ru, DataName.VehSoonGarage), "", 12000);
			break;
		}
		case VehicleManager.PersonalVehicleAssignResult.Impounded:
			Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.HouseBuyVehiclesImpounded, 1), 6000);
			NeptuneEvo.Players.Phone.Cars.Repository.SyncAfterHouseOwnershipLost(player);
			break;
		case VehicleManager.PersonalVehicleAssignResult.NoHouse:
			EventSys.SendCoolMsg(player, "Транспорт", "Покупка транспорта", LangFunc.GetText(LangType.Ru, DataName.VehWhenHome), "", 12000);
			break;
		}
	}

	public static async Task RecoverOnceAsync()
	{
		await HydrateActiveRoundsAsync().ConfigureAwait(continueOnCapturedContext: false);
		await RecoverOrphanActiveBetsAsync().ConfigureAwait(continueOnCapturedContext: false);
		DateTime now = ServerTime.NowMsk;
		using (MySqlCommand refundCmd = new MySqlCommand("SELECT `id`,`external_id`,`payload_json` FROM `economy_ops` WHERE `domain`='container_auction' AND (`next_attempt_at` IS NULL OR `next_attempt_at`<=@now) AND JSON_SEARCH(`payload_json`,'one',@st,NULL,'$.bets[*].status') IS NOT NULL ORDER BY `id` LIMIT 32"))
		{
			refundCmd.Parameters.AddWithValue("@st", "refund_pending");
			refundCmd.Parameters.AddWithValue("@now", now);
			using DataTable refundTable = await MySQL.QueryReadAsync(refundCmd).ConfigureAwait(continueOnCapturedContext: false);
			if (refundTable != null)
			{
				foreach (DataRow row in refundTable.Rows)
				{
					if (row == null)
					{
						continue;
					}
					try
					{
						ulong roundId = Convert.ToUInt64(row["id"]);
						RoundPayload roundPayload = ParsePayload(Convert.ToString(row["payload_json"]));
						foreach (BetPayload item in roundPayload.Bets.Where((BetPayload b) => b.Status == "refund_pending"))
						{
							if (!item.NextAttemptAt.HasValue || !(item.NextAttemptAt.Value > now))
							{
								await RefundBetAsync(ToBetRow(roundId, item)).ConfigureAwait(continueOnCapturedContext: false);
							}
						}
					}
					catch (Exception ex)
					{
						Log.Write("recover refund bet: " + ex.Message);
					}
				}
			}
		}
		using (MySqlCommand refundCmd = new MySqlCommand("SELECT `id`,`external_id`,`expires_at` FROM `economy_ops` WHERE `domain`='container_auction' AND `status`=@st AND `active_key`=@ak AND `expires_at` IS NOT NULL AND `expires_at`<=@now ORDER BY `id` LIMIT 16"))
		{
			refundCmd.Parameters.AddWithValue("@st", "active");
			refundCmd.Parameters.AddWithValue("@ak", "1");
			refundCmd.Parameters.AddWithValue("@now", now);
			using DataTable refundTable = await MySQL.QueryReadAsync(refundCmd).ConfigureAwait(continueOnCapturedContext: false);
			if (refundTable != null)
			{
				foreach (DataRow row2 in refundTable.Rows)
				{
					if (row2 == null)
					{
						continue;
					}
					try
					{
						int num = Convert.ToInt32(row2["external_id"]);
						if (!Manager.Containers.TryGetValue(num, out Container container) || container == null)
						{
							await RefundAllActiveBetsAndCloseAsync(Convert.ToUInt64(row2["id"]), num).ConfigureAwait(continueOnCapturedContext: false);
							continue;
						}
						await Trigger.RunOnMainThreadAsync(() =>
						{
							if (container.IsAuctionStarted)
							{
								container.FinishAuction();
							}
						}, "RecoverOnceAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\Containers\\Settlement\\ContainerAuctionStore.cs", 1492).ConfigureAwait(continueOnCapturedContext: false);
					}
					catch (Exception ex2)
					{
						Log.Write("recover active round: " + ex2.Message);
					}
				}
			}
		}
		using MySqlCommand roundCmd = new MySqlCommand("SELECT `id`,`external_id`,`status`,`payload_json` FROM `economy_ops` WHERE `domain`='container_auction' AND `status` IN (@pending,@sold,@claimed,@dead) AND (`next_attempt_at` IS NULL OR `next_attempt_at`<=@now) AND (`lease_until` IS NULL OR `lease_until`<=@now) ORDER BY `id` LIMIT 16");
		roundCmd.Parameters.AddWithValue("@pending", "prize_pending");
		roundCmd.Parameters.AddWithValue("@sold", "prize_sold");
		roundCmd.Parameters.AddWithValue("@claimed", "prize_claimed");
		roundCmd.Parameters.AddWithValue("@dead", "prize_dead");
		roundCmd.Parameters.AddWithValue("@now", now);
		using DataTable roundTable = await MySQL.QueryReadAsync(roundCmd).ConfigureAwait(continueOnCapturedContext: false);
		if (roundTable == null)
		{
			return;
		}
		foreach (DataRow row3 in roundTable.Rows)
		{
			if (row3 != null)
			{
				try
				{
					RoundPayload roundPayload2 = ParsePayload(Convert.ToString(row3["payload_json"]));
					await RecoverRoundAsync(new RoundRow
					{
						Id = Convert.ToUInt64(row3["id"]),
						ContainerId = Convert.ToInt32(row3["external_id"]),
						Status = (Convert.ToString(row3["status"]) ?? ""),
						WinnerUuid = roundPayload2.WinnerUuid,
						WinnerLogin = roundPayload2.WinnerLogin,
						PrizeJson = ((roundPayload2.Prize == null) ? null : JsonConvert.SerializeObject(roundPayload2.Prize))
					}).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch (Exception ex3)
				{
					Log.Write("recover round: " + ex3.Message);
				}
			}
		}
	}

	private static async Task RecoverRoundAsync(RoundRow round)
	{
		if (round.Status == "prize_claimed" || round.Status == "prize_dead")
		{
			await CloseRecoveredRoundAsync(round.Id).ConfigureAwait(continueOnCapturedContext: false);
		}
		else if (round.Status == "prize_sold")
		{
			if (!round.WinnerUuid.HasValue || string.IsNullOrEmpty(round.PrizeJson))
			{
				EconomyIntegrityDiagnostics.AlertImpossible("container_prize_sold_recover_payload", $"round={round.Id}");
				await ScheduleRoundRetryAsync(round.Id, "sold_recover_payload").ConfigureAwait(continueOnCapturedContext: false);
				return;
			}
			PrizeSnapshot prizeSnapshot = JsonConvert.DeserializeObject<PrizeSnapshot>(round.PrizeJson);
			if (prizeSnapshot == null)
			{
				EconomyIntegrityDiagnostics.AlertImpossible("container_prize_sold_recover_payload", $"round={round.Id}");
				await ScheduleRoundRetryAsync(round.Id, "sold_recover_payload").ConfigureAwait(continueOnCapturedContext: false);
			}
			else if (!IsRecoverTerminal(await SettlePrizeAsync(round.Id, round.ContainerId, round.WinnerUuid.Value, round.WinnerLogin ?? "", prizeSnapshot.Price, prizeSnapshot.IsDonate).ConfigureAwait(continueOnCapturedContext: false)))
			{
				await ScheduleRoundRetryAsync(round.Id, "sold_recover_settle").ConfigureAwait(continueOnCapturedContext: false);
			}
			else
			{
				await CloseRecoveredRoundAsync(round.Id).ConfigureAwait(continueOnCapturedContext: false);
			}
		}
		else
		{
			if (round.Status != "prize_pending" || !round.WinnerUuid.HasValue || string.IsNullOrEmpty(round.PrizeJson))
			{
				return;
			}
			PrizeSnapshot prizeSnapshot2 = JsonConvert.DeserializeObject<PrizeSnapshot>(round.PrizeJson);
			if (prizeSnapshot2 == null || string.IsNullOrEmpty(prizeSnapshot2.Model))
			{
				await ScheduleRoundRetryAsync(round.Id, "grant_no_model").ConfigureAwait(continueOnCapturedContext: false);
				return;
			}
			int winnerUuid = round.WinnerUuid.Value;
			string model = prizeSnapshot2.Model;
			ExtPlayer winnerPlayer = null;
			await Trigger.RunOnMainThreadAsync(() =>
			{
				winnerPlayer = Main.GetPlayerByUUID(winnerUuid);
			}, "RecoverRoundAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\Containers\\Settlement\\ContainerAuctionStore.cs", 1596).ConfigureAwait(continueOnCapturedContext: false);
			VehicleGrantResult grant = null;
			try
			{
				grant = await GrantVehiclePrizeAsync(round.Id, winnerUuid, model).ConfigureAwait(continueOnCapturedContext: false);
			}
			catch (Exception arg)
			{
				Log.Write($"recover grant round={round.Id}: {arg}");
			}
			if (grant == null || !grant.Ok)
			{
				await ScheduleRoundRetryAsync(round.Id, grant?.Error ?? "grant_failed").ConfigureAwait(continueOnCapturedContext: false);
				return;
			}
			bool winnerOnline = false;
			await Trigger.RunOnMainThreadAsync(() =>
			{
				winnerOnline = Main.GetPlayerByUUID(winnerUuid) != null;
			}, "RecoverRoundAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\Containers\\Settlement\\ContainerAuctionStore.cs", 1618).ConfigureAwait(continueOnCapturedContext: false);
			if (!grant.AlreadyApplied || winnerOnline)
			{
				await Trigger.RunOnMainThreadAsync(() =>
				{
					HydrateVehiclePrizeOnMainThread(Main.GetPlayerByUUID(winnerUuid), grant);
				}, "RecoverRoundAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\Containers\\Settlement\\ContainerAuctionStore.cs", 1632).ConfigureAwait(continueOnCapturedContext: false);
			}
			else
			{
				await Trigger.RunOnMainThreadAsync(() =>
				{
					HydrateVehiclePrizeOnMainThread(null, grant);
				}, "RecoverRoundAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\Containers\\Settlement\\ContainerAuctionStore.cs", 1625).ConfigureAwait(continueOnCapturedContext: false);
			}
		}
	}

	private static async Task CloseRecoveredRoundAsync(ulong roundId)
	{
		using MySqlCommand close = new MySqlCommand("UPDATE `economy_ops` SET `status`=@st,`updated_at`=@now,`completed_at`=@now WHERE `id`=@id AND `domain`='container_auction' AND `status` IN (@sold,@dead,@claimed)");
		close.Parameters.AddWithValue("@st", "closed");
		close.Parameters.AddWithValue("@now", ServerTime.NowMsk);
		close.Parameters.AddWithValue("@id", roundId);
		close.Parameters.AddWithValue("@sold", "prize_sold");
		close.Parameters.AddWithValue("@dead", "prize_dead");
		close.Parameters.AddWithValue("@claimed", "prize_claimed");
		await MySQL.QueryAsync(close).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static async Task HydrateActiveRoundsAsync()
	{
		using MySqlCommand cmd = new MySqlCommand("SELECT `id`,`external_id`,`expires_at`,`payload_json` FROM `economy_ops` WHERE `domain`='container_auction' AND `status`=@st AND `active_key`=@ak");
		cmd.Parameters.AddWithValue("@st", "active");
		cmd.Parameters.AddWithValue("@ak", "1");
		using DataTable table = await MySQL.QueryReadAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
		if (table == null)
		{
			return;
		}
		foreach (DataRow row in table.Rows)
		{
			if (row == null)
			{
				continue;
			}
			ulong roundId = Convert.ToUInt64(row["id"]);
			int num = Convert.ToInt32(row["external_id"]);
			RoundPayload roundPayload = ParsePayload(Convert.ToString(row["payload_json"]));
			DateTime? endAt = ((row["expires_at"] == DBNull.Value) ? roundPayload.AuctionEndAt : new DateTime?(Convert.ToDateTime(row["expires_at"])));
			if (!string.Equals(roundPayload.ServerRunId, ServerRunId, StringComparison.Ordinal))
			{
				await RefundAllActiveBetsAndCloseAsync(roundId, num, "server_restart").ConfigureAwait(continueOnCapturedContext: false);
				continue;
			}
			if (!Manager.Containers.TryGetValue(num, out Container container) || container == null)
			{
				await RefundAllActiveBetsAndCloseAsync(roundId, num).ConfigureAwait(continueOnCapturedContext: false);
				continue;
			}
			List<BetData> bets = (from b in roundPayload.Bets.Where((BetPayload b) =>
				{
					switch (b.Status)
					{
					case "active":
					case "winner":
					case "outbid":
					case "refund_pending":
					case "refunded":
						return true;
					default:
						return false;
					}
				})
				orderby b.BetSeq
				select new BetData(b.Uuid, b.Login, b.Name, b.Price, b.Commission, b.PaymentType, b.NonRefDep)).ToList();
			await Trigger.RunOnMainThreadAsync(() =>
			{
				container.DurableRoundId = roundId;
				container.IsAuctionStarted = true;
				container.WinPrize = null;
				if (endAt.HasValue)
				{
					container.FinishAuctionTime = endAt.Value;
				}
				container.Bets = bets;
				ClientEvents.client_containers_stateInRange(container.Position, 250f, container.Id, true, container.GetCurrentPrice());
			}, "HydrateActiveRoundsAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\Containers\\Settlement\\ContainerAuctionStore.cs", 1692).ConfigureAwait(continueOnCapturedContext: false);
		}
	}

	private static async Task RecoverOrphanActiveBetsAsync()
	{
		using MySqlCommand cmd = new MySqlCommand("SELECT `id`,`payload_json` FROM `economy_ops` WHERE `domain`='container_auction' AND `status` IN (@closed,@dead,@finished) AND JSON_SEARCH(`payload_json`,'one',@active,NULL,'$.bets[*].status') IS NOT NULL ORDER BY `id` LIMIT 64");
		cmd.Parameters.AddWithValue("@active", "active");
		cmd.Parameters.AddWithValue("@closed", "closed");
		cmd.Parameters.AddWithValue("@dead", "dead");
		cmd.Parameters.AddWithValue("@finished", "finished");
		using DataTable table = await MySQL.QueryReadAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
		if (table == null)
		{
			return;
		}
		foreach (DataRow row in table.Rows)
		{
			if (row == null)
			{
				continue;
			}
			try
			{
				ulong roundId = Convert.ToUInt64(row["id"]);
				RoundPayload roundPayload = ParsePayload(Convert.ToString(row["payload_json"]));
				foreach (BetPayload bet in roundPayload.Bets.Where((BetPayload b) => b.Status == "active"))
				{
					await MarkBetStatusAsync(roundId, bet.BetSeq, "active", "refund_pending").ConfigureAwait(continueOnCapturedContext: false);
					bet.Status = "refund_pending";
					await RefundBetAsync(ToBetRow(roundId, bet)).ConfigureAwait(continueOnCapturedContext: false);
				}
			}
			catch (Exception ex)
			{
				Log.Write("recover orphan bet: " + ex.Message);
			}
		}
	}

	private static async Task RefundAllActiveBetsAndCloseAsync(ulong roundId, int containerId, string reason = "missing_container")
	{
		OpHeader opHeader = await LoadRoundAsync(roundId).ConfigureAwait(continueOnCapturedContext: false);
		if (opHeader != null)
		{
			foreach (BetPayload bet in opHeader.Payload.Bets.Where((BetPayload b) =>
			{
				string status = b.Status;
				return (status == "active" || status == "refund_pending") ? true : false;
			}))
			{
				if (bet.Status == "active")
				{
					await MarkBetStatusAsync(roundId, bet.BetSeq, "active", "refund_pending").ConfigureAwait(continueOnCapturedContext: false);
				}
				bet.Status = "refund_pending";
				await RefundBetAsync(ToBetRow(roundId, bet)).ConfigureAwait(continueOnCapturedContext: false);
			}
		}
		using MySqlCommand close = new MySqlCommand("UPDATE `economy_ops` SET `status`=@st,`active_key`=NULL,`updated_at`=@now,`completed_at`=@now,`terminal_reason`=@reason WHERE `id`=@id AND `domain`='container_auction'");
		close.Parameters.AddWithValue("@st", "closed");
		close.Parameters.AddWithValue("@now", ServerTime.NowMsk);
		close.Parameters.AddWithValue("@id", roundId);
		close.Parameters.AddWithValue("@reason", reason);
		await MySQL.QueryAsync(close).ConfigureAwait(continueOnCapturedContext: false);
		Log.Write($"closed container round={roundId} container={containerId} reason={reason}", nLog.Type.Warn);
	}

	private static async Task ScheduleRoundRetryAsync(ulong roundId, string error)
	{
		using MySqlCommand cmd = new MySqlCommand("UPDATE `economy_ops` SET `attempts`=`attempts`+1,`next_attempt_at`=@next,`last_error`=@e,`updated_at`=@now WHERE `id`=@id AND `domain`='container_auction'");
		cmd.Parameters.AddWithValue("@next", ServerTime.NowMsk.AddSeconds(30.0));
		cmd.Parameters.AddWithValue("@e", error);
		cmd.Parameters.AddWithValue("@now", ServerTime.NowMsk);
		cmd.Parameters.AddWithValue("@id", roundId);
		await MySQL.QueryAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static async Task RefundBetAsync(BetRow bet)
	{
		if (bet == null || bet.RefundableAmount <= 0)
		{
			if (bet != null)
			{
				await MarkBetStatusAsync(bet.RoundId, bet.BetSeq, "refund_pending", "refunded").ConfigureAwait(continueOnCapturedContext: false);
			}
		}
		else
		{
			if (bet.Status != "refund_pending" && bet.Status != "outbid")
			{
				return;
			}
			if (bet.Status == "outbid")
			{
				await MarkBetStatusAsync(bet.RoundId, bet.BetSeq, "outbid", "refund_pending").ConfigureAwait(continueOnCapturedContext: false);
			}
			if (bet.PaymentType != "TraceCoins" && bet.PayerTargetType != "account")
			{
				bool flag = !(await PayerTargetExistsAsync(bet).ConfigureAwait(continueOnCapturedContext: false));
				if (flag)
				{
					flag = !(await TryRefreshPayerIdentityAsync(bet).ConfigureAwait(continueOnCapturedContext: false));
				}
				if (flag)
				{
					EconomyIntegrityDiagnostics.AlertOperational("container_bet_refund_identity_gone", $"bet={bet.RoundId}:{bet.BetSeq} uuid={bet.Uuid} type={bet.PayerTargetType} id={bet.PayerTargetId}");
					await MarkBetStatusAsync(bet.RoundId, bet.BetSeq, "refund_pending", "dead").ConfigureAwait(continueOnCapturedContext: false);
					return;
				}
			}
			string refundKey = $"container:refund:{bet.RoundId}:{bet.BetSeq}:{bet.RefundableAmount}";
			string effectKey = $"container:{bet.RoundId}:bet:{bet.BetSeq}:refund";
			string payload = JsonConvert.SerializeObject(new { bet.BetSeq, bet.RefundableAmount });
			if (string.Equals(bet.Status, "refunded", StringComparison.Ordinal))
			{
				return;
			}
			bool ok = false;
			if (bet.PaymentType == "TraceCoins" || bet.PayerTargetType == "account")
			{
				int num = ((!(bet.PayerTargetType == "account")) ? (await EconomyTraceCoins.ResolveAccountIdByLoginAsync(bet.Login).ConfigureAwait(continueOnCapturedContext: false)).GetValueOrDefault() : bet.PayerTargetId);
				int accountId = num;
				if (accountId <= 0)
				{
					accountId = (await EconomyTraceCoins.ResolveAccountIdByLoginAsync(bet.Login).ConfigureAwait(continueOnCapturedContext: false)).GetValueOrDefault();
					if (accountId <= 0)
					{
						EconomyIntegrityDiagnostics.AlertOperational("container_bet_refund_identity_gone", $"bet={bet.RoundId}:{bet.BetSeq} login={bet.Login}");
						await MarkBetStatusAsync(bet.RoundId, bet.BetSeq, "refund_pending", "dead").ConfigureAwait(continueOnCapturedContext: false);
						return;
					}
					bet.PayerTargetType = "account";
					bet.PayerTargetId = accountId;
					await PersistPayerIdentityAsync(bet).ConfigureAwait(continueOnCapturedContext: false);
				}
				MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
				await using MySqlConnection connection = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase));
				await connection.OpenAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
				await using MySqlTransaction tx = await connection.BeginTransactionAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
				try
				{
					if (!(await EconomyTraceCoins.TryApplyByAccountIdInTxAsync(connection, tx, refundKey, "container_auction", "bet_refund", accountId, (int)bet.RefundableAmount).ConfigureAwait(continueOnCapturedContext: false)))
					{
						await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
						await ScheduleBetRetryAsync(bet, "refund_failed").ConfigureAwait(continueOnCapturedContext: false);
						return;
					}
					await InsertEffectInTx(connection, tx, bet.RoundId, "bet_refund", effectKey, bet.BetSeq.ToString(), payload, ServerTime.NowMsk).ConfigureAwait(continueOnCapturedContext: false);
					if (!(await MarkBetStatusInTxAsync(connection, tx, bet.RoundId, bet.BetSeq, "refund_pending", "refunded").ConfigureAwait(continueOnCapturedContext: false)))
					{
						await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
						return;
					}
					await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
					ok = true;
					await SyncTraceCoinsAsync(bet.Login, accountId).ConfigureAwait(continueOnCapturedContext: false);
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
			else
			{
				ok = await NeptuneEvo.Character.Save.Repository.CreditTargetAsync(refundKey, "container_auction", "bet_refund", bet.PayerTargetType, bet.PayerTargetId, bet.RefundableAmount, "container_bet_refund").ConfigureAwait(continueOnCapturedContext: false);
				if (!ok && await TryRefreshPayerIdentityAsync(bet).ConfigureAwait(continueOnCapturedContext: false))
				{
					ok = await NeptuneEvo.Character.Save.Repository.CreditTargetAsync(refundKey, "container_auction", "bet_refund", bet.PayerTargetType, bet.PayerTargetId, bet.RefundableAmount, "container_bet_refund").ConfigureAwait(continueOnCapturedContext: false);
				}
				if (ok)
				{
					MysqlSettings mysqlSettings2 = Settings.ReadAsync("mainDB", new MysqlSettings());
					await using MySqlConnection connection = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings2, mysqlSettings2.DataBase));
					await connection.OpenAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
					await using MySqlTransaction tx = await connection.BeginTransactionAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
					try
					{
						await InsertEffectInTx(connection, tx, bet.RoundId, "bet_refund", effectKey, bet.BetSeq.ToString(), payload, ServerTime.NowMsk).ConfigureAwait(continueOnCapturedContext: false);
						await MarkBetStatusInTxAsync(connection, tx, bet.RoundId, bet.BetSeq, "refund_pending", "refunded").ConfigureAwait(continueOnCapturedContext: false);
						await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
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
			if (!ok)
			{
				await ScheduleBetRetryAsync(bet, "refund_failed").ConfigureAwait(continueOnCapturedContext: false);
			}
		}
	}

	private static async Task<bool> PayerTargetExistsAsync(BetRow bet)
	{
		if (bet == null || bet.PayerTargetId <= 0 || string.IsNullOrEmpty(bet.PayerTargetType))
		{
			return false;
		}
		if (bet.PayerTargetType == "bank")
		{
			using (MySqlCommand cmd = new MySqlCommand("SELECT 1 FROM `money` WHERE `id`=@id LIMIT 1"))
			{
				cmd.Parameters.AddWithValue("@id", bet.PayerTargetId);
				using DataTable dataTable = await MySQL.QueryReadAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
				return dataTable != null && dataTable.Rows.Count > 0;
			}
		}
		if (bet.PayerTargetType == "character")
		{
			using (MySqlCommand cmd = new MySqlCommand("SELECT 1 FROM `characters` WHERE `uuid`=@u LIMIT 1"))
			{
				cmd.Parameters.AddWithValue("@u", bet.PayerTargetId);
				using DataTable dataTable2 = await MySQL.QueryReadAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
				return dataTable2 != null && dataTable2.Rows.Count > 0;
			}
		}
		return false;
	}

	private static async Task<bool> TryRefreshPayerIdentityAsync(BetRow bet)
	{
		if (bet == null || bet.Uuid <= 0)
		{
			return false;
		}
		if (bet.PaymentType == "Card" || bet.PayerTargetType == "bank")
		{
			using (MySqlCommand cmd = new MySqlCommand("SELECT `bank` FROM `characters` WHERE `uuid`=@u LIMIT 1"))
			{
				cmd.Parameters.AddWithValue("@u", bet.Uuid);
				using DataTable table = await MySQL.QueryReadAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
				if (table == null || table.Rows.Count == 0)
				{
					return false;
				}
				int num = Convert.ToInt32(table.Rows[0]["bank"]);
				if (num <= 0)
				{
					return false;
				}
				bet.PayerTargetType = "bank";
				bet.PayerTargetId = num;
				await PersistPayerIdentityAsync(bet).ConfigureAwait(continueOnCapturedContext: false);
				return true;
			}
		}
		using MySqlCommand exists = new MySqlCommand("SELECT `uuid` FROM `characters` WHERE `uuid`=@u LIMIT 1");
		exists.Parameters.AddWithValue("@u", bet.Uuid);
		using DataTable existsTable = await MySQL.QueryReadAsync(exists).ConfigureAwait(continueOnCapturedContext: false);
		if (existsTable == null || existsTable.Rows.Count == 0)
		{
			return false;
		}
		bet.PayerTargetType = "character";
		bet.PayerTargetId = bet.Uuid;
		await PersistPayerIdentityAsync(bet).ConfigureAwait(continueOnCapturedContext: false);
		return true;
	}

	private static async Task PersistPayerIdentityAsync(BetRow bet)
	{
		await MutateBetAsync(bet.RoundId, bet.BetSeq, (BetPayload b) =>
		{
			b.PayerTargetType = bet.PayerTargetType;
			b.PayerTargetId = bet.PayerTargetId;
		}).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static async Task<bool> IsRoundPrizeSettledAsync(ulong roundId)
	{
		using MySqlCommand cmd = new MySqlCommand("SELECT `status` FROM `economy_ops` WHERE `id`=@id AND `domain`=@d LIMIT 1");
		cmd.Parameters.AddWithValue("@id", roundId);
		cmd.Parameters.AddWithValue("@d", "container_auction");
		using DataTable dataTable = await MySQL.QueryReadAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
		if (dataTable == null || dataTable.Rows.Count == 0)
		{
			return false;
		}
		string a = Convert.ToString(dataTable.Rows[0]["status"]);
		return string.Equals(a, "prize_sold", StringComparison.Ordinal) || string.Equals(a, "prize_claimed", StringComparison.Ordinal) || string.Equals(a, "closed", StringComparison.Ordinal);
	}

	private static async Task ScheduleBetRetryAsync(BetRow bet, string error)
	{
		await MutateBetAsync(bet.RoundId, bet.BetSeq, (BetPayload b) =>
		{
			b.Attempts++;
			b.NextAttemptAt = ServerTime.NowMsk.AddSeconds(30.0);
			b.LastError = error ?? "";
		}, null, bumpRoundAttempt: true, error).ConfigureAwait(continueOnCapturedContext: false);
		Log.Write($"bet refund retry round={bet.RoundId} seq={bet.BetSeq} err={error}", nLog.Type.Warn);
	}

	public static async Task DrainForWipeAsync(int uuid)
	{
		if (uuid <= 0)
		{
			return;
		}
		for (int pass = 0; pass < 32; pass++)
		{
			List<BetRow> list = await ListOpenBetsForUuidAsync(uuid).ConfigureAwait(continueOnCapturedContext: false);
			if (list.Count == 0)
			{
				return;
			}
			bool progressed = false;
			foreach (BetRow bet in list)
			{
				string before = bet.Status;
				if (bet.Status == "active")
				{
					await MarkBetStatusAsync(bet.RoundId, bet.BetSeq, "active", "refund_pending").ConfigureAwait(continueOnCapturedContext: false);
					bet.Status = "refund_pending";
				}
				if (bet.Status == "refund_pending" || bet.Status == "outbid")
				{
					await RefundBetAsync(bet).ConfigureAwait(continueOnCapturedContext: false);
				}
				BetRow betRow = await LoadBetAsync(bet.RoundId, bet.BetSeq).ConfigureAwait(continueOnCapturedContext: false);
				if (betRow == null || betRow.Status == "refunded" || betRow.Status == "dead" || !string.Equals(before, betRow.Status, StringComparison.Ordinal))
				{
					progressed = true;
				}
			}
			if (!progressed)
			{
				throw new InvalidOperationException($"wipe container drain stalled uuid={uuid}");
			}
		}
		if (!(await HasInFlightForUuidAsync(uuid).ConfigureAwait(continueOnCapturedContext: false)))
		{
			return;
		}
		throw new InvalidOperationException($"wipe container drain incomplete uuid={uuid}");
	}

	public static async Task<bool> HasInFlightForUuidAsync(int uuid)
	{
		if (uuid <= 0)
		{
			return false;
		}
		return (await ListOpenBetsForUuidAsync(uuid).ConfigureAwait(continueOnCapturedContext: false)).Count > 0;
	}

	private static async Task<List<BetRow>> ListOpenBetsForUuidAsync(int uuid)
	{
		List<BetRow> list = new List<BetRow>();
		using MySqlCommand cmd = new MySqlCommand("SELECT `id`,`payload_json` FROM `economy_ops` WHERE `domain`='container_auction' AND (JSON_SEARCH(`payload_json`,'one',@active,NULL,'$.bets[*].status') IS NOT NULL OR JSON_SEARCH(`payload_json`,'one',@pending,NULL,'$.bets[*].status') IS NOT NULL OR JSON_SEARCH(`payload_json`,'one',@outbid,NULL,'$.bets[*].status') IS NOT NULL) ORDER BY `id` ASC LIMIT 256");
		cmd.Parameters.AddWithValue("@active", "active");
		cmd.Parameters.AddWithValue("@pending", "refund_pending");
		cmd.Parameters.AddWithValue("@outbid", "outbid");
		using DataTable dataTable = await MySQL.QueryReadAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
		if (dataTable == null)
		{
			return list;
		}
		foreach (DataRow row in dataTable.Rows)
		{
			if (row == null)
			{
				continue;
			}
			ulong roundId = Convert.ToUInt64(row["id"]);
			foreach (BetPayload bet in ParsePayload(Convert.ToString(row["payload_json"])).Bets)
			{
				if (bet.Uuid == uuid)
				{
					bool flag;
					switch (bet.Status)
					{
					case "active":
					case "refund_pending":
					case "outbid":
						flag = true;
						break;
					default:
						flag = false;
						break;
					}
					if (flag)
					{
						list.Add(ToBetRow(roundId, bet));
					}
				}
			}
		}
		return (from b in list
			orderby b.RoundId, b.BetSeq
			select b).Take(64).ToList();
	}

	private static async Task<BetRow?> LoadBetAsync(ulong roundId, int betSeq)
	{
		BetPayload betPayload = (await LoadRoundAsync(roundId).ConfigureAwait(continueOnCapturedContext: false))?.Payload.Bets.FirstOrDefault((BetPayload b) => b.BetSeq == betSeq);
		return (betPayload == null) ? null : ToBetRow(roundId, betPayload);
	}

	private static async Task MarkBetStatusAsync(ulong roundId, int betSeq, string from, string to)
	{
		await MutateBetAsync(roundId, betSeq, (BetPayload b) =>
		{
			if (string.Equals(b.Status, from, StringComparison.Ordinal))
			{
				b.Status = to;
				if (to == "refunded")
				{
					b.RefundedAt = ServerTime.NowMsk;
				}
			}
		}, from).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static async Task<bool> MarkBetStatusInTxAsync(MySqlConnection connection, MySqlTransaction tx, ulong roundId, int betSeq, string from, string to)
	{
		OpHeader opHeader = await ReadRoundForUpdateAsync(connection, tx, roundId).ConfigureAwait(continueOnCapturedContext: false);
		if (opHeader == null)
		{
			return false;
		}
		BetPayload betPayload = opHeader.Payload.Bets.FirstOrDefault((BetPayload b) => b.BetSeq == betSeq);
		if (betPayload == null || !string.Equals(betPayload.Status, from, StringComparison.Ordinal))
		{
			return false;
		}
		betPayload.Status = to;
		if (to == "refunded")
		{
			betPayload.RefundedAt = ServerTime.NowMsk;
		}
		return await PersistRoundInTxAsync(connection, tx, opHeader, opHeader.Status, opHeader.Status != "active").ConfigureAwait(continueOnCapturedContext: false);
	}

	private static async Task MutateBetAsync(ulong roundId, int betSeq, Action<BetPayload> mutate, string? requireFromStatus = null, bool bumpRoundAttempt = false, string? lastError = null)
	{
		if (roundId == 0L || betSeq <= 0)
		{
			return;
		}
		int containerId = 0;
		OpHeader opHeader = await LoadRoundAsync(roundId).ConfigureAwait(continueOnCapturedContext: false);
		if (opHeader != null)
		{
			containerId = opHeader.ContainerId;
		}
		await EconomyWriteCoordinator.RunAsync((containerId <= 0) ? Array.Empty<string>() : new string[1] { EconomyWriteCoordinator.Container(containerId) }, async () =>
		{
			MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
			await using MySqlConnection connection = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase));
			await connection.OpenAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			await using MySqlTransaction tx = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			try
			{
				OpHeader opHeader2 = await ReadRoundForUpdateAsync(connection, tx, roundId).ConfigureAwait(continueOnCapturedContext: false);
				if (opHeader2 == null)
				{
					await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
				}
				else
				{
					BetPayload betPayload = opHeader2.Payload.Bets.FirstOrDefault((BetPayload b) => b.BetSeq == betSeq);
					if (betPayload == null)
					{
						await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
					}
					else if (requireFromStatus != null && !string.Equals(betPayload.Status, requireFromStatus, StringComparison.Ordinal))
					{
						await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
					}
					else
					{
						mutate(betPayload);
						if (bumpRoundAttempt)
						{
							opHeader2.Attempts++;
							opHeader2.NextAttemptAt = ServerTime.NowMsk.AddSeconds(30.0);
						}
						await PersistRoundInTxAsync(connection, tx, opHeader2, opHeader2.Status, opHeader2.Status != "active", null, complete: false, lastError).ConfigureAwait(continueOnCapturedContext: false);
						await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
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
		}).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static async Task<bool> DebitPayerInTx(MySqlConnection connection, MySqlTransaction tx, string payerType, int payerId, long amount, string operationKey)
	{
		if (amount <= 0)
		{
			return true;
		}
		switch (payerType)
		{
		case "bank":
		case "character":
			return (await EconomyMoneyDebit.TryDebitInTx(connection, tx, payerType, payerId, amount).ConfigureAwait(continueOnCapturedContext: false)).Ok;
		case "account":
			if (amount > int.MaxValue || string.IsNullOrWhiteSpace(operationKey))
			{
				return false;
			}
			return await EconomyTraceCoins.TryApplyByAccountIdInTxAsync(connection, tx, operationKey + ":tc_debit", "container_auction", "place_bet_debit", payerId, -(int)amount).ConfigureAwait(continueOnCapturedContext: false);
		default:
			return false;
		}
	}

	private static async Task InsertEffectInTx(MySqlConnection connection, MySqlTransaction tx, ulong roundId, string effectType, string effectKey, string assetRef, string payload, DateTime now, string? assetRefOverride = null)
	{
		await using MySqlCommand effect = new MySqlCommand("INSERT INTO `economy_effects` (`op_id`,`effect_type`,`effect_key`,`payload_hash`,`payload_json`,`asset_ref`,`status`,`created_at`,`applied_at`) VALUES (@oid,@et,@ek,@h,@p,@ar,'applied',@now,@now) ON DUPLICATE KEY UPDATE `status`='applied',`applied_at`=@now,`payload_hash`=@h,`payload_json`=@p,`asset_ref`=@ar", connection, tx);
		effect.Parameters.AddWithValue("@oid", roundId);
		effect.Parameters.AddWithValue("@et", effectType);
		effect.Parameters.AddWithValue("@ek", effectKey);
		effect.Parameters.AddWithValue("@h", EconomyOps.HashPayload(payload));
		effect.Parameters.AddWithValue("@p", payload);
		effect.Parameters.AddWithValue("@ar", assetRefOverride ?? assetRef);
		effect.Parameters.AddWithValue("@now", now);
		await effect.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static async Task SyncBankAsync(int bankId)
	{
		using MySqlCommand read = new MySqlCommand("SELECT `balance` FROM `money` WHERE `id`=@id LIMIT 1");
		read.Parameters.AddWithValue("@id", bankId);
		using DataTable dataTable = await MySQL.QueryReadAsync(read).ConfigureAwait(continueOnCapturedContext: false);
		if (dataTable != null && dataTable.Rows.Count > 0)
		{
			NeptuneEvo.MoneySystem.Bank.SyncBalanceFromSqlHeld(bankId, Convert.ToInt64(dataTable.Rows[0]["balance"]), NeptuneEvo.MoneySystem.Bank.GetOnlinePlayerByBankId(bankId));
		}
	}

	private static async Task SyncTraceCoinsAsync(string login, int accountId)
	{
		using MySqlCommand read = new MySqlCommand("SELECT `TraceCoins` FROM `accounts` WHERE `id`=@id LIMIT 1");
		read.Parameters.AddWithValue("@id", accountId);
		using DataTable table = await MySQL.QueryReadAsync(read).ConfigureAwait(continueOnCapturedContext: false);
		if (table == null || table.Rows.Count == 0)
		{
			return;
		}
		int balance = Convert.ToInt32(table.Rows[0]["TraceCoins"]);
		List<ExtPlayer> online = NeptuneEvo.Character.Repository.GetPlayers().Where((ExtPlayer p) =>
		{
			AccountData accountData = p.GetAccountData();
			return accountData != null && string.Equals(accountData.Login, login, StringComparison.OrdinalIgnoreCase);
		}).ToList();
		if (online.Count == 0)
		{
			return;
		}
		await Trigger.RunOnMainThreadAsync(() =>
		{
			foreach (ExtPlayer item in online)
			{
				AccountData accountData = item.GetAccountData();
				if (accountData != null)
				{
					accountData.TraceCoins = balance;
					ClientEvents.client_accountStore_TraceCoins(item, balance);
				}
			}
		}, "SyncTraceCoinsAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\Containers\\Settlement\\ContainerAuctionStore.cs", 2292).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static async Task<OpHeader?> ReadActiveRoundForUpdateAsync(MySqlConnection connection, MySqlTransaction tx, int containerId)
	{
		OpHeader result;
		await using (MySqlCommand cmd = new MySqlCommand("SELECT `id`,`external_id`,`status`,`revision`,`payload_json`,`expires_at`,`next_attempt_at`,`lease_until`,`attempts`,`active_key` FROM `economy_ops` WHERE `domain`='container_auction' AND `external_id`=@cid AND `active_key`=@ak FOR UPDATE", connection, tx))
		{
			cmd.Parameters.AddWithValue("@cid", containerId);
			cmd.Parameters.AddWithValue("@ak", "1");
			result = await ReadHeaderAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
		}
		return result;
	}

	private static async Task<OpHeader?> ReadRoundForUpdateAsync(MySqlConnection connection, MySqlTransaction tx, ulong roundId)
	{
		OpHeader result;
		await using (MySqlCommand cmd = new MySqlCommand("SELECT `id`,`external_id`,`status`,`revision`,`payload_json`,`expires_at`,`next_attempt_at`,`lease_until`,`attempts`,`active_key` FROM `economy_ops` WHERE `id`=@id AND `domain`='container_auction' FOR UPDATE", connection, tx))
		{
			cmd.Parameters.AddWithValue("@id", roundId);
			result = await ReadHeaderAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
		}
		return result;
	}

	private static async Task<OpHeader?> LoadRoundAsync(ulong roundId)
	{
		using MySqlCommand cmd = new MySqlCommand("SELECT `id`,`external_id`,`status`,`revision`,`payload_json`,`expires_at`,`next_attempt_at`,`lease_until`,`attempts`,`active_key` FROM `economy_ops` WHERE `id`=@id AND `domain`='container_auction' LIMIT 1");
		cmd.Parameters.AddWithValue("@id", roundId);
		using DataTable dataTable = await MySQL.QueryReadAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
		if (dataTable == null || dataTable.Rows.Count == 0)
		{
			return null;
		}
		return ReadHeaderRow(dataTable.Rows[0]);
	}

	private static async Task<OpHeader?> ReadHeaderAsync(MySqlCommand cmd)
	{
		OpHeader result;
		await using (MySqlDataReader reader = await cmd.ExecuteReaderAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
		{
			result = ((await reader.ReadAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false)) ? new OpHeader
			{
				Id = Convert.ToUInt64(reader.GetValue(0)),
				ContainerId = ((!reader.IsDBNull(1)) ? Convert.ToInt32(reader.GetValue(1)) : 0),
				Status = (reader.IsDBNull(2) ? "" : reader.GetString(2)),
				Revision = ((!reader.IsDBNull(3)) ? Convert.ToUInt32(reader.GetValue(3)) : 0u),
				Payload = ParsePayload(reader.IsDBNull(4) ? null : reader.GetString(4)),
				ExpiresAt = (reader.IsDBNull(5) ? ((DateTime?)null) : new DateTime?(reader.GetDateTime(5))),
				NextAttemptAt = (reader.IsDBNull(6) ? ((DateTime?)null) : new DateTime?(reader.GetDateTime(6))),
				LeaseUntil = (reader.IsDBNull(7) ? ((DateTime?)null) : new DateTime?(reader.GetDateTime(7))),
				Attempts = ((!reader.IsDBNull(8)) ? Convert.ToUInt32(reader.GetValue(8)) : 0u),
				ActiveKeyValue = (reader.IsDBNull(9) ? null : reader.GetString(9))
			} : null);
		}
		return result;
	}

	private static OpHeader ReadHeaderRow(DataRow row)
	{
		return new OpHeader
		{
			Id = Convert.ToUInt64(row["id"]),
			ContainerId = ((row["external_id"] != DBNull.Value) ? Convert.ToInt32(row["external_id"]) : 0),
			Status = (Convert.ToString(row["status"]) ?? ""),
			Revision = ((row["revision"] != DBNull.Value) ? Convert.ToUInt32(row["revision"]) : 0u),
			Payload = ParsePayload(Convert.ToString(row["payload_json"])),
			ExpiresAt = ((row["expires_at"] == DBNull.Value) ? ((DateTime?)null) : new DateTime?(Convert.ToDateTime(row["expires_at"]))),
			NextAttemptAt = ((row["next_attempt_at"] == DBNull.Value) ? ((DateTime?)null) : new DateTime?(Convert.ToDateTime(row["next_attempt_at"]))),
			LeaseUntil = ((row["lease_until"] == DBNull.Value) ? ((DateTime?)null) : new DateTime?(Convert.ToDateTime(row["lease_until"]))),
			Attempts = ((row["attempts"] != DBNull.Value) ? Convert.ToUInt32(row["attempts"]) : 0u),
			ActiveKeyValue = ((row.Table.Columns.Contains("active_key") && row["active_key"] != DBNull.Value) ? Convert.ToString(row["active_key"]) : null)
		};
	}

	private static async Task<bool> PersistRoundInTxAsync(MySqlConnection connection, MySqlTransaction tx, OpHeader round, string status, bool clearActiveKey, string? terminalReason = null, bool complete = false, string? lastError = null)
	{
		DateTime nowMsk = ServerTime.NowMsk;
		uint nextRev = round.Revision + 1;
		if (round.Payload.AuctionEndAt.HasValue)
		{
			round.ExpiresAt = round.Payload.AuctionEndAt;
		}
		string text = SerializePayload(round.Payload);
		bool result;
		await using (MySqlCommand cmd = new MySqlCommand("UPDATE `economy_ops` SET `status`=@st,`active_key`=@ak,`revision`=@rev,`payload_json`=@p,`payload_hash`=@h,`expires_at`=@exp,`updated_at`=@now,`terminal_reason`=COALESCE(@tr,`terminal_reason`),`last_error`=COALESCE(@le,`last_error`),`next_attempt_at`=@na,`attempts`=@att,`completed_at`=IF(@complete,@now,`completed_at`) WHERE `id`=@id AND `domain`='container_auction' AND `revision`=@prev", connection, tx))
		{
			cmd.Parameters.AddWithValue("@st", status);
			cmd.Parameters.AddWithValue("@ak", (clearActiveKey || status != "active") ? ((IConvertible)DBNull.Value) : ((IConvertible)"1"));
			cmd.Parameters.AddWithValue("@rev", nextRev);
			cmd.Parameters.AddWithValue("@p", text);
			cmd.Parameters.AddWithValue("@h", EconomyOps.HashPayload(text));
			cmd.Parameters.AddWithValue("@exp", ((object)round.ExpiresAt) ?? ((object)round.Payload.AuctionEndAt) ?? DBNull.Value);
			cmd.Parameters.AddWithValue("@now", nowMsk);
			cmd.Parameters.AddWithValue("@tr", ((object)terminalReason) ?? ((object)DBNull.Value));
			cmd.Parameters.AddWithValue("@le", ((object)lastError) ?? ((object)DBNull.Value));
			cmd.Parameters.AddWithValue("@na", ((object)round.NextAttemptAt) ?? DBNull.Value);
			cmd.Parameters.AddWithValue("@att", round.Attempts);
			MySqlParameterCollection parameters = cmd.Parameters;
			bool flag = complete;
			if (!flag)
			{
				bool flag2;
				switch (status)
				{
				case "closed":
				case "prize_claimed":
				case "prize_sold":
				case "prize_dead":
					flag2 = true;
					break;
				default:
					flag2 = false;
					break;
				}
				flag = flag2;
			}
			parameters.AddWithValue("@complete", flag ? 1 : 0);
			cmd.Parameters.AddWithValue("@id", round.Id);
			cmd.Parameters.AddWithValue("@prev", round.Revision);
			if (await cmd.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false) != 1)
			{
				result = false;
			}
			else
			{
				round.Revision = nextRev;
				round.Status = status;
				result = true;
			}
		}
		return result;
	}

	private static BetRow ToBetRow(ulong roundId, BetPayload bet)
	{
		return new BetRow
		{
			Id = (ulong)bet.BetSeq,
			RoundId = roundId,
			BetSeq = bet.BetSeq,
			Uuid = bet.Uuid,
			Login = (bet.Login ?? ""),
			Name = (bet.Name ?? ""),
			PaymentType = (bet.PaymentType ?? "Wallet"),
			PayerTargetType = (bet.PayerTargetType ?? "character"),
			PayerTargetId = bet.PayerTargetId,
			Price = bet.Price,
			Commission = bet.Commission,
			NonRefDep = bet.NonRefDep,
			RefundableAmount = bet.RefundableAmount,
			Status = (bet.Status ?? "active"),
			Attempts = bet.Attempts,
			NextAttemptAt = bet.NextAttemptAt,
			LastError = bet.LastError
		};
	}

	private static RoundPayload ParsePayload(string? json)
	{
		if (string.IsNullOrWhiteSpace(json))
		{
			return new RoundPayload();
		}
		try
		{
			return JsonConvert.DeserializeObject<RoundPayload>(json) ?? new RoundPayload();
		}
		catch
		{
			return new RoundPayload();
		}
	}

	private static string SerializePayload(RoundPayload payload)
	{
		return JsonConvert.SerializeObject(payload);
	}
}
