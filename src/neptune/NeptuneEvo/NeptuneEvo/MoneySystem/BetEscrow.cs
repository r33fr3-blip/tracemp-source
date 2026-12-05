using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data;
using System.Threading;
using System.Threading.Tasks;
using Database;
using MySqlConnector;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Character.Save;
using NeptuneEvo.Core;
using NeptuneEvo.Database.Models;
using NeptuneEvo.Handles;
using NeptuneEvo.Utils;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Redage.SDK;
using Redage.SDK.Models;

namespace NeptuneEvo.MoneySystem;

public static class BetEscrow
{
	private sealed class SettlePayloadLoad
	{
		public string Payload = "";

		public long WinAmount;

		public long Commission;

		public long BetAmount;
	}

	private sealed class EscrowState
	{
		public string PayerTargetType = "";

		public int PayerTargetId;

		public string? WinnerTargetType;

		public int? WinnerTargetId;

		public string? SettleHash;

		public string? SettlePayload;
	}

	private sealed class EscrowRow
	{
		public ulong Id;

		public string EscrowKey = "";

		public string PayerTargetType = "";

		public int PayerTargetId;

		public string? WinnerTargetType;

		public int? WinnerTargetId;

		public long Amount;

		public string? PayloadJson;

		public string? SettlePayloadHash;

		public string? SettlePayload;

		public string Status = "held";

		public string? TerminalReason;

		public uint Attempts;

		public DateTime? HeldAt;

		public int PayerUuid;

		public bool NextAttemptDue(DateTime now)
		{
			return true;
		}
	}

	public const string StatusHeld = "held";

	public const string StatusSettlePending = "settle_pending";

	public const string StatusSettled = "settled";

	public const string StatusRefundPending = "refund_pending";

	public const string StatusRefunded = "refunded";

	public const string StatusDead = "dead";

	public const string OpDomain = "bet";

	public const string OpType = "escrow";

	private const int LeaseSeconds = 45;

	private const int MaxAttempts = 20;

	private const string SelectColumns = "`id`,`op_key`,`actor_uuid`,`payload_json`,`result_json`,`status`,`attempts`,`created_at`,`terminal_reason`";

	private static readonly nLog Log = new nLog("MoneySystem.BetEscrow");

	private static readonly ConcurrentDictionary<Guid, BetHold> Cache = new ConcurrentDictionary<Guid, BetHold>();

	private static readonly string LeaseOwner = $"{Environment.MachineName}:{Guid.NewGuid():N}";

	private static int _recoveryStarted;

	private static int _draining;

	public static string OpKeyOf(string escrowKey)
	{
		return "bet:" + escrowKey;
	}

	private static string EscrowKeyOf(string? opKey)
	{
		if (!string.IsNullOrEmpty(opKey))
		{
			if (!opKey.StartsWith("bet:", StringComparison.Ordinal))
			{
				return opKey;
			}
			return opKey.Substring(4);
		}
		return "";
	}

	public static void StartRecovery()
	{
		if (Interlocked.Exchange(ref _recoveryStarted, 1) != 0)
		{
			return;
		}
		Timers.Start("betEscrowRecovery", 10000, () =>
		{
			if (!Admin.IsServerStoping && !WorldBootGate.ShouldPauseBackgroundWorkers && Interlocked.CompareExchange(ref _draining, 1, 0) == 0)
			{
				TaskQueueAdmitResult taskQueueAdmitResult = Trigger.SetDurabilityTask(async (CancellationToken ct) =>
				{
					try
					{
						await RecoverOnceAsync().ConfigureAwait(continueOnCapturedContext: false);
					}
					catch (Exception arg)
					{
						Log.Write($"RecoverOnceAsync: {arg}");
					}
					finally
					{
						Interlocked.Exchange(ref _draining, 0);
					}
				}, "bet-escrow-recovery", -1, default, 0, TaskQueueWorkPolicy.MustRun, "StartRecovery", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\MoneySystem\\BetEscrow.cs", 78);
				if (taskQueueAdmitResult == TaskQueueAdmitResult.Rejected || taskQueueAdmitResult == TaskQueueAdmitResult.Coalesced)
				{
					Interlocked.Exchange(ref _draining, 0);
				}
			}
		});
	}

	public static async Task<(bool Ok, Guid HoldId)> TryHoldAsync(ExtPlayer player, long amount, BetCurrency currency = BetCurrency.Wallet)
	{
		Guid holdId = Guid.Empty;
		try
		{
			if (player == null || amount <= 0)
			{
				return (Ok: false, HoldId: Guid.Empty);
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return (Ok: false, HoldId: Guid.Empty);
			}
			string targetType;
			int targetId;
			string text;
			if (currency == BetCurrency.Bank)
			{
				targetType = "bank";
				targetId = characterData.Bank;
				if (targetId <= 0 || !Bank.AccountExists(targetId))
				{
					return (Ok: false, HoldId: Guid.Empty);
				}
				text = EconomyWriteCoordinator.Bank(targetId);
			}
			else
			{
				targetType = "character";
				targetId = characterData.UUID;
				text = EconomyWriteCoordinator.Character(targetId);
			}
			if (CharacterWipeJobs.IsMutationBlocked(characterData.UUID) || EconomyWipeBarrier.IsWalletBlocked(characterData.UUID))
			{
				return (Ok: false, HoldId: Guid.Empty);
			}
			holdId = Guid.NewGuid();
			string escrowKey = holdId.ToString("N");
			string payload = JsonConvert.SerializeObject(new
			{
				uuid = characterData.UUID,
				amount = amount,
				currency = currency.ToString(),
				targetType = targetType,
				targetId = targetId
			});
			string operationKey = OpKeyOf(escrowKey);
			return (await EconomyWriteCoordinator.RunAsync(new string[1] { text }, async () =>
			{
				if (currency == BetCurrency.Wallet)
				{
					await Money.FlushMoneyHeldAsync(targetId).ConfigureAwait(continueOnCapturedContext: false);
				}
				else
				{
					await using ServerBD db = ServerDb.OpenMain();
					await Bank.SaveHeldAsync(db, targetId).ConfigureAwait(continueOnCapturedContext: false);
				}
				long sessionId = ((currency == BetCurrency.Wallet) ? EconomyRamProjection.CaptureSession(targetId) : 0);
				long bankGen = ((currency == BetCurrency.Bank) ? Bank.CaptureGenerationHeld(targetId) : 0);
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
							EconomyOpRow economyOpRow = await EconomyOps.EnsureInTransaction(connection, tx, operationKey, "bet", "escrow", payload, characterData.UUID, 0, null, "held").ConfigureAwait(continueOnCapturedContext: false);
							if (economyOpRow == null || economyOpRow.Status != "held")
							{
								await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
								flag = false;
							}
							else
							{
								ulong escrowId = economyOpRow.Id;
								DateTime now = ServerTime.NowMsk;
								await WriteStateInTxAsync(connection, tx, escrowId, new EscrowState
								{
									PayerTargetType = targetType,
									PayerTargetId = targetId
								}).ConfigureAwait(continueOnCapturedContext: false);
								string value = $"betescrow:{escrowId}:hold";
								await using (MySqlCommand effect = new MySqlCommand("INSERT INTO `economy_effects` (`op_id`,`effect_type`,`effect_key`,`payload_hash`,`payload_json`,`asset_ref`,`status`,`created_at`,`applied_at`) VALUES (@eid,'hold',@ek,@h,@p,'hold','applied',@now,@now)", connection, tx))
								{
									effect.Parameters.AddWithValue("@eid", escrowId);
									effect.Parameters.AddWithValue("@ek", value);
									effect.Parameters.AddWithValue("@h", EconomyOps.HashPayload(payload));
									effect.Parameters.AddWithValue("@p", payload);
									effect.Parameters.AddWithValue("@now", now);
									await effect.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
								}
								if (!(await EconomyMoneyDebit.TryDebitInTx(connection, tx, targetType, targetId, amount).ConfigureAwait(continueOnCapturedContext: false)).Ok)
								{
									await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
									flag = false;
								}
								else
								{
									await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
									try
									{
										if (currency == BetCurrency.Wallet)
										{
											if (sessionId > 0 && !EconomyRamProjection.ApplyCommittedMoneyDelta(targetId, sessionId, -amount))
											{
												using MySqlCommand effect = new MySqlCommand("SELECT `money` FROM `characters` WHERE `uuid`=@u LIMIT 1");
												effect.Parameters.AddWithValue("@u", targetId);
												using DataTable dataTable = await MySQL.QueryReadAsync(effect).ConfigureAwait(continueOnCapturedContext: false);
												if (dataTable != null && dataTable.Rows.Count > 0)
												{
													EconomyRamProjection.SyncMoneyFromSqlHeld(targetId, Convert.ToInt64(dataTable.Rows[0]["money"]));
												}
											}
										}
										else
										{
											Bank.BankApplyCommittedOutcome bankApplyCommittedOutcome = Bank.ApplyCommittedBalanceDeltaHeld(targetId, bankGen, -amount, out var actualGeneration);
											string code;
											switch (bankApplyCommittedOutcome)
											{
											case Bank.BankApplyCommittedOutcome.GenerationMismatch:
												code = "bet_escrow_bank_generation_mismatch";
												goto IL_0b40;
											case Bank.BankApplyCommittedOutcome.MissingAccount:
												code = "bet_escrow_bank_missing_account";
												goto IL_0b40;
											case Bank.BankApplyCommittedOutcome.Overdraft:
												code = "bet_escrow_bank_apply_overdraft";
												goto IL_0b40;
											default:
												code = "bet_escrow_bank_apply_bad_args";
												goto IL_0b40;
											case Bank.BankApplyCommittedOutcome.Applied:
												break;
												IL_0b40:
												EconomyIntegrityDiagnostics.AlertImpossible(code, $"escrow={escrowId} bankId={targetId} expectedGen={bankGen} actualGen={actualGeneration} outcome={bankApplyCommittedOutcome}");
												await SyncBankAsync(targetId).ConfigureAwait(continueOnCapturedContext: false);
												break;
											}
										}
										Cache[holdId] = new BetHold
										{
											Id = holdId,
											EscrowId = escrowId,
											OperationId = escrowId,
											Uuid = characterData.UUID,
											Amount = amount,
											Currency = currency,
											TargetId = targetId,
											TargetType = targetType
										};
										NeptuneEvo.Core.GameLog.Money($"player({characterData.UUID})", "betEscrow", amount, "betHold");
									}
									catch (Exception arg2)
									{
										Log.Write($"TryHoldAsync post-commit: {arg2}");
										EconomyIntegrityDiagnostics.AlertOperational("bet_escrow_hold_post_commit", $"escrow={escrowId} uuid={characterData.UUID}");
									}
									flag = true;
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
			}).ConfigureAwait(continueOnCapturedContext: false)) ? (Ok: true, HoldId: holdId) : (Ok: false, HoldId: Guid.Empty);
		}
		catch (Exception arg)
		{
			Log.Write($"TryHoldAsync Exception: {arg}");
			return (Ok: false, HoldId: Guid.Empty);
		}
	}

	public static async Task<bool> ReleaseAsync(Guid holdId, ExtPlayer? onlinePlayer = null)
	{
		_ = 1;
		try
		{
			if (holdId == Guid.Empty)
			{
				return false;
			}
			EscrowRow escrowRow = await LoadByKeyAsync(holdId.ToString("N")).ConfigureAwait(continueOnCapturedContext: false);
			BetHold value;
			if (escrowRow == null)
			{
				return Cache.TryRemove(holdId, out value);
			}
			return await RefundEscrowAsync(escrowRow, "release").ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (Exception arg)
		{
			Log.Write($"ReleaseAsync Exception: {arg}");
			return false;
		}
	}

	public static async Task<bool> SettleToWinnerAsync(Guid loserHoldId, ExtPlayer winner, long betAmount, long commissionPercent = 10L)
	{
		_ = 7;
		try
		{
			if (winner == null || betAmount <= 0 || loserHoldId == Guid.Empty)
			{
				return false;
			}
			CharacterData winnerData = winner.GetCharacterData();
			if (winnerData == null)
			{
				return false;
			}
			if (CharacterWipeJobs.IsMutationBlocked(winnerData.UUID) || EconomyWipeBarrier.IsWalletBlocked(winnerData.UUID))
			{
				return false;
			}
			EscrowRow row = await LoadByKeyAsync(loserHoldId.ToString("N")).ConfigureAwait(continueOnCapturedContext: false);
			if (row == null)
			{
				return false;
			}
			if (row.Status != "held" && row.Status != "settle_pending")
			{
				if (row.Status == "settled")
				{
					return !IsBurnTerminal(row);
				}
				return false;
			}
			if (row.Amount <= 0)
			{
				return false;
			}
			if (betAmount != row.Amount)
			{
				EconomyIntegrityDiagnostics.AlertOperational("bet_escrow_settle_amount_mismatch", $"escrow={row.Id} caller={betAmount} row={row.Amount}");
			}
			_ = row.Amount;
			if (row.PayerTargetType == "character" && (CharacterWipeJobs.IsMutationBlocked(row.PayerTargetId) || EconomyWipeBarrier.IsWalletBlocked(row.PayerTargetId)))
			{
				return false;
			}
			if (!(await ClaimLeaseAsync(row.Id).ConfigureAwait(continueOnCapturedContext: false)))
			{
				return false;
			}
			ulong escrowId = row.Id;
			bool result;
			try
			{
				row = await LoadByIdAsync(escrowId).ConfigureAwait(continueOnCapturedContext: false);
				long amount;
				long commission;
				long winAmount;
				string settlePayload;
				string settleOpKey;
				if (row == null)
				{
					result = false;
				}
				else if (row.Status == "settled")
				{
					result = !IsBurnTerminal(row);
				}
				else if (row.Status != "held" && row.Status != "settle_pending")
				{
					result = false;
				}
				else if (row.Amount <= 0)
				{
					result = false;
				}
				else
				{
					amount = row.Amount;
					commission = amount * commissionPercent / 100;
					if (commission < 0)
					{
						commission = 0L;
					}
					winAmount = amount - commission;
					if (winAmount < 0)
					{
						winAmount = 0L;
					}
					settlePayload = JsonConvert.SerializeObject(new
					{
						loser = row.EscrowKey,
						winnerUuid = winnerData.UUID,
						betAmount = amount,
						winAmount = winAmount,
						commission = commission
					});
					settleOpKey = "betescrow:settle:" + row.EscrowKey;
					string settleHash = EconomyOps.HashPayload(settlePayload);
					string winnerType = "character";
					int uUID = winnerData.UUID;
					if (!(row.Status == "held"))
					{
						goto IL_06ac;
					}
					if (!(await TransitionToSettlePendingAsync(row.Id, winnerType, uUID, settleHash, settlePayload).ConfigureAwait(continueOnCapturedContext: false)))
					{
						row = await LoadByIdAsync(escrowId).ConfigureAwait(continueOnCapturedContext: false);
						if (row != null && !(row.Status != "settle_pending"))
						{
							goto IL_06ac;
						}
						result = false;
					}
					else
					{
						row = await LoadByIdAsync(escrowId).ConfigureAwait(continueOnCapturedContext: false);
						if (row != null)
						{
							goto IL_06ac;
						}
						result = false;
					}
				}
				goto end_IL_030b;
				IL_06ac:
				result = await CompleteSettlePendingAsync(row, settleOpKey, settlePayload, winAmount, commission, amount).ConfigureAwait(continueOnCapturedContext: false);
				end_IL_030b:;
			}
			finally
			{
				try
				{
					await ReleaseLeaseAsync(escrowId).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch
				{
				}
			}
			return result;
		}
		catch (Exception arg)
		{
			Log.Write($"SettleToWinnerAsync Exception: {arg}");
			return false;
		}
	}

	private static async Task<bool> CompleteSettlePendingAsync(EscrowRow row, string? settleOpKey, string? settlePayload, long winAmount, long commission, long betAmount)
	{
		if (row.Status == "settled")
		{
			return !IsBurnTerminal(row);
		}
		if (row.Status != "settle_pending")
		{
			return false;
		}
		string winnerTargetType = row.WinnerTargetType;
		int? winnerId = row.WinnerTargetId;
		if (string.IsNullOrEmpty(winnerTargetType) || !winnerId.HasValue)
		{
			EconomyIntegrityDiagnostics.AlertImpossible("bet_escrow_settle_missing_winner", $"escrow={row.Id}");
			return false;
		}
		if (string.IsNullOrEmpty(settleOpKey))
		{
			settleOpKey = "betescrow:settle:" + row.EscrowKey;
		}
		if (string.IsNullOrEmpty(settlePayload))
		{
			SettlePayloadLoad settlePayloadLoad = TryLoadSettlePayload(row);
			if (settlePayloadLoad == null)
			{
				return false;
			}
			settlePayload = settlePayloadLoad.Payload;
			winAmount = settlePayloadLoad.WinAmount;
			commission = settlePayloadLoad.Commission;
			betAmount = settlePayloadLoad.BetAmount;
		}
		else if (!string.IsNullOrEmpty(row.SettlePayloadHash) && !string.Equals(row.SettlePayloadHash, EconomyOps.HashPayload(settlePayload), StringComparison.Ordinal))
		{
			EconomyIntegrityDiagnostics.AlertImpossible("bet_escrow_settle_payload_mismatch", $"escrow={row.Id}");
			return false;
		}
		string text = await EconomyLedger.ReadStatusByCreditKeyAsync(settleOpKey).ConfigureAwait(continueOnCapturedContext: false);
		bool flag;
		if (text != "applied")
		{
			if (!(text == "missing") && !(text == "pending"))
			{
				EconomyIntegrityDiagnostics.AlertOperational("bet_escrow_settle_credit_terminal", $"escrow={row.Id} status={text}");
				return false;
			}
			if (!(await EnsureWinnerIdentityCurrentAsync(row).ConfigureAwait(continueOnCapturedContext: false)))
			{
				EconomyIntegrityDiagnostics.AlertOperational("bet_escrow_settle_identity_gone", $"escrow={row.Id}");
				await TransitionStatusAsync(row.Id, "settle_pending", "dead", "identity_gone").ConfigureAwait(continueOnCapturedContext: false);
				return false;
			}
			winnerTargetType = row.WinnerTargetType;
			winnerId = row.WinnerTargetId;
			if (string.IsNullOrEmpty(winnerTargetType) || !winnerId.HasValue)
			{
				return false;
			}
			bool creditOk = await NeptuneEvo.Character.Save.Repository.CreditTargetAsync(settleOpKey, "bet_escrow", "settle", winnerTargetType, winnerId.Value, winAmount, "betSettle", settlePayload).ConfigureAwait(continueOnCapturedContext: false);
			flag = !creditOk;
			if (flag)
			{
				flag = await TryRefreshEscrowWinnerAsync(row).ConfigureAwait(continueOnCapturedContext: false);
			}
			if (flag)
			{
				winnerTargetType = row.WinnerTargetType;
				winnerId = row.WinnerTargetId;
				if (string.IsNullOrEmpty(winnerTargetType) || !winnerId.HasValue)
				{
					return false;
				}
				creditOk = await NeptuneEvo.Character.Save.Repository.CreditTargetAsync(settleOpKey, "bet_escrow", "settle", winnerTargetType, winnerId.Value, winAmount, "betSettle", settlePayload).ConfigureAwait(continueOnCapturedContext: false);
			}
			if (!creditOk)
			{
				EconomyIntegrityDiagnostics.AlertOperational("bet_escrow_settle_credit_retry", $"escrow={row.Id}");
				return false;
			}
		}
		if (!(await ApplyEffectAsync(row.Id, "settle", $"betescrow:{row.Id}:settle", settlePayload).ConfigureAwait(continueOnCapturedContext: false)))
		{
			return false;
		}
		flag = !(await TransitionStatusAsync(row.Id, "settle_pending", "settled").ConfigureAwait(continueOnCapturedContext: false));
		if (flag)
		{
			flag = !(await IsStatusAsync(row.Id, "settled").ConfigureAwait(continueOnCapturedContext: false));
		}
		if (flag)
		{
			return false;
		}
		if (Guid.TryParse(row.EscrowKey, out var result))
		{
			Cache.TryRemove(result, out BetHold _);
		}
		NeptuneEvo.Core.GameLog.Money($"player({row.PayerUuid})", $"player({winnerId.Value})", betAmount, "betSettle");
		if (commission > 0)
		{
			NeptuneEvo.Core.GameLog.Money($"player({winnerId.Value})", "server", commission, "betCommission");
		}
		return true;
	}

	private static SettlePayloadLoad? TryLoadSettlePayload(EscrowRow row)
	{
		if (string.IsNullOrEmpty(row.SettlePayload))
		{
			EconomyIntegrityDiagnostics.AlertImpossible("bet_escrow_settle_payload_missing", $"escrow={row.Id}");
			return null;
		}
		if (!string.IsNullOrEmpty(row.SettlePayloadHash) && !string.Equals(row.SettlePayloadHash, EconomyOps.HashPayload(row.SettlePayload), StringComparison.Ordinal))
		{
			EconomyIntegrityDiagnostics.AlertImpossible("bet_escrow_settle_payload_mismatch", $"escrow={row.Id}");
			return null;
		}
		try
		{
			JObject jObject = JsonConvert.DeserializeObject<JObject>(row.SettlePayload);
			if (jObject == null)
			{
				return null;
			}
			return new SettlePayloadLoad
			{
				Payload = row.SettlePayload,
				WinAmount = ((jObject["winAmount"] != null) ? ((long)jObject["winAmount"]) : row.Amount),
				Commission = ((jObject["commission"] != null) ? ((long)jObject["commission"]) : 0),
				BetAmount = ((jObject["betAmount"] != null) ? ((long)jObject["betAmount"]) : row.Amount)
			};
		}
		catch
		{
			return null;
		}
	}

	public static async Task<bool> BurnAsync(Guid holdId)
	{
		_ = 6;
		try
		{
			EscrowRow row = await LoadByKeyAsync(holdId.ToString("N")).ConfigureAwait(continueOnCapturedContext: false);
			BetHold value;
			if (row == null)
			{
				return Cache.TryRemove(holdId, out value);
			}
			if (row.Status == "settled")
			{
				return IsBurnTerminal(row);
			}
			if (row.Status != "held")
			{
				return false;
			}
			if (!(await ClaimLeaseAsync(row.Id).ConfigureAwait(continueOnCapturedContext: false)))
			{
				return false;
			}
			bool result;
			try
			{
				row = (await LoadByIdAsync(row.Id).ConfigureAwait(continueOnCapturedContext: false)) ?? row;
				if (row.Status == "settled")
				{
					result = IsBurnTerminal(row);
				}
				else if (row.Status != "held")
				{
					result = false;
				}
				else
				{
					bool flag = !(await TransitionStatusAsync(row.Id, "held", "settled", "burn").ConfigureAwait(continueOnCapturedContext: false));
					if (flag)
					{
						flag = !(await IsBurnSettledAsync(row.Id).ConfigureAwait(continueOnCapturedContext: false));
					}
					if (flag)
					{
						result = false;
					}
					else if (!(await ApplyEffectAsync(row.Id, "burn", $"betescrow:{row.Id}:burn", row.PayloadJson ?? "{}").ConfigureAwait(continueOnCapturedContext: false)))
					{
						result = false;
					}
					else
					{
						if (Guid.TryParse(row.EscrowKey, out var result2))
						{
							Cache.TryRemove(result2, out value);
						}
						NeptuneEvo.Core.GameLog.Money($"player({row.PayerUuid})", "server", row.Amount, "betBurn");
						result = true;
					}
				}
			}
			finally
			{
				try
				{
					await ReleaseLeaseAsync(row.Id).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch
				{
				}
			}
			return result;
		}
		catch (Exception arg)
		{
			Log.Write($"BurnAsync Exception: {arg}");
			return false;
		}
	}

	public static async Task<bool> TryBurnOrReleaseEachAsync(IEnumerable<Guid> holds)
	{
		if (holds == null)
		{
			return true;
		}
		bool allBurned = true;
		foreach (Guid holdId in holds)
		{
			if (holdId == Guid.Empty)
			{
				continue;
			}
			try
			{
				if (!(await BurnAsync(holdId).ConfigureAwait(continueOnCapturedContext: false)))
				{
					allBurned = false;
					if (!(await ReleaseAsync(holdId).ConfigureAwait(continueOnCapturedContext: false)))
					{
						Log.Write($"TryBurnOrReleaseEachAsync Release failed hold={holdId}", nLog.Type.Warn);
					}
				}
			}
			catch (Exception arg)
			{
				allBurned = false;
				Log.Write($"TryBurnOrReleaseEachAsync hold={holdId}: {arg}");
				try
				{
					if (!(await ReleaseAsync(holdId).ConfigureAwait(continueOnCapturedContext: false)))
					{
						Log.Write($"TryBurnOrReleaseEachAsync Release failed hold={holdId}", nLog.Type.Warn);
					}
				}
				catch (Exception arg2)
				{
					Log.Write($"TryBurnOrReleaseEachAsync Release Exception hold={holdId}: {arg2}");
				}
			}
		}
		return allBurned;
	}

	public static bool TryBurnOrReleaseEach(IEnumerable<Guid> holds)
	{
		try
		{
			if (Trigger.IsOnMainThread)
			{
				Log.Write("TryBurnOrReleaseEach refused on Main", nLog.Type.Warn);
				return false;
			}
			return TryBurnOrReleaseEachAsync(holds).GetAwaiter().GetResult();
		}
		catch (Exception arg)
		{
			Log.Write($"TryBurnOrReleaseEach Exception: {arg}");
			return false;
		}
	}

	public static async Task<int> ReleaseByUuidAsync(int uuid, ExtPlayer? onlinePlayer = null)
	{
		if (uuid <= 0)
		{
			return 0;
		}
		int released = 0;
		using MySqlCommand cmd = new MySqlCommand("SELECT `op_key` FROM `economy_ops` WHERE `domain`=@d AND `actor_uuid`=@u AND `status` IN ('held','refund_pending')");
		cmd.Parameters.AddWithValue("@d", "bet");
		cmd.Parameters.AddWithValue("@u", uuid);
		using DataTable table = await MySQL.QueryReadAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
		if (table != null)
		{
			foreach (DataRow row in table.Rows)
			{
				if (row != null)
				{
					bool flag = Guid.TryParse(EscrowKeyOf(Convert.ToString(row["op_key"])), out var result);
					if (flag)
					{
						flag = await ReleaseAsync(result, onlinePlayer).ConfigureAwait(continueOnCapturedContext: false);
					}
					if (flag)
					{
						released++;
					}
				}
			}
		}
		foreach (KeyValuePair<Guid, BetHold> item in Cache)
		{
			if (item.Value.Uuid == uuid)
			{
				Cache.TryRemove(item.Key, out BetHold _);
			}
		}
		return released;
	}

	public static async Task<bool> HasInFlightForUuidAsync(int uuid)
	{
		if (uuid <= 0)
		{
			return false;
		}
		using MySqlCommand cmd = new MySqlCommand("SELECT 1 FROM `economy_ops` WHERE `domain`=@d AND `status` IN ('held','settle_pending','refund_pending') AND (`actor_uuid`=@u OR `peer_uuid`=@u) LIMIT 1");
		cmd.Parameters.AddWithValue("@d", "bet");
		cmd.Parameters.AddWithValue("@u", uuid);
		using DataTable dataTable = await MySQL.QueryReadAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
		return dataTable != null && dataTable.Rows.Count > 0;
	}

	public static async Task DrainForWipeAsync(int uuid, int personalBankId, IReadOnlyList<int>? propertyBankIds)
	{
		if (uuid <= 0)
		{
			return;
		}
		for (int pass = 0; pass < 32; pass++)
		{
			List<EscrowRow> list = await ListInFlightForWipeAsync(uuid).ConfigureAwait(continueOnCapturedContext: false);
			if (list.Count == 0)
			{
				return;
			}
			bool progressed = false;
			foreach (EscrowRow row in list)
			{
				string before = row.Status;
				if (row.Status == "held" || row.Status == "refund_pending")
				{
					if (!(await RefundEscrowAsync(row, "wipe").ConfigureAwait(continueOnCapturedContext: false)))
					{
						continue;
					}
				}
				else
				{
					if (!(row.Status == "settle_pending") || !(await ClaimLeaseAsync(row.Id).ConfigureAwait(continueOnCapturedContext: false)))
					{
						continue;
					}
					try
					{
						if (!(await CompleteSettlePendingAsync(row, null, null, 0L, 0L, row.Amount).ConfigureAwait(continueOnCapturedContext: false)))
						{
							continue;
						}
					}
					finally
					{
						try
						{
							await ReleaseLeaseAsync(row.Id).ConfigureAwait(continueOnCapturedContext: false);
						}
						catch
						{
						}
					}
				}
				EscrowRow escrowRow = await LoadByIdAsync(row.Id).ConfigureAwait(continueOnCapturedContext: false);
				if (escrowRow == null || escrowRow.Status == "settled" || escrowRow.Status == "refunded" || escrowRow.Status == "dead" || !string.Equals(before, escrowRow.Status, StringComparison.Ordinal))
				{
					progressed = true;
				}
			}
			if (!progressed)
			{
				throw new InvalidOperationException($"wipe escrow drain stalled uuid={uuid}");
			}
		}
		if (!(await HasInFlightForWipeAsync(uuid).ConfigureAwait(continueOnCapturedContext: false)))
		{
			return;
		}
		throw new InvalidOperationException($"wipe escrow drain incomplete uuid={uuid}");
	}

	private static async Task<List<EscrowRow>> ListInFlightForWipeAsync(int uuid)
	{
		List<EscrowRow> result = new List<EscrowRow>();
		using MySqlCommand cmd = new MySqlCommand("SELECT `id`,`op_key`,`actor_uuid`,`payload_json`,`result_json`,`status`,`attempts`,`created_at`,`terminal_reason` FROM `economy_ops` WHERE `domain`=@d AND ((`actor_uuid`=@u AND `status` IN ('held','refund_pending','settle_pending')) OR (`peer_uuid`=@u AND `status`='settle_pending')) ORDER BY `id` ASC");
		cmd.Parameters.AddWithValue("@d", "bet");
		cmd.Parameters.AddWithValue("@u", uuid);
		using DataTable dataTable = await MySQL.QueryReadAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
		if (dataTable != null)
		{
			foreach (DataRow row in dataTable.Rows)
			{
				if (row != null)
				{
					result.Add(ReadEscrow(row));
				}
			}
		}
		return result;
	}

	private static async Task<bool> HasInFlightForWipeAsync(int uuid)
	{
		return (await ListInFlightForWipeAsync(uuid).ConfigureAwait(continueOnCapturedContext: false)).Count > 0;
	}

	private static async Task<EscrowRow?> LoadByIdAsync(ulong id)
	{
		using MySqlCommand cmd = new MySqlCommand("SELECT `id`,`op_key`,`actor_uuid`,`payload_json`,`result_json`,`status`,`attempts`,`created_at`,`terminal_reason` FROM `economy_ops` WHERE `id`=@id AND `domain`=@d LIMIT 1");
		cmd.Parameters.AddWithValue("@id", id);
		cmd.Parameters.AddWithValue("@d", "bet");
		using DataTable dataTable = await MySQL.QueryReadAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
		if (dataTable == null || dataTable.Rows.Count == 0)
		{
			return null;
		}
		return ReadEscrow(dataTable.Rows[0]);
	}

	private static async Task<bool> RefundEscrowAsync(EscrowRow row, string reason, bool alreadyLeased = false)
	{
		if (row.Status == "refunded")
		{
			return true;
		}
		if (row.Status == "settled" || row.Status == "settle_pending" || row.Status == "dead")
		{
			return false;
		}
		bool flag = !alreadyLeased;
		if (flag)
		{
			flag = !(await ClaimLeaseAsync(row.Id).ConfigureAwait(continueOnCapturedContext: false));
		}
		if (flag)
		{
			return false;
		}
		bool result;
		try
		{
			row = (await LoadByIdAsync(row.Id).ConfigureAwait(continueOnCapturedContext: false)) ?? row;
			if (row.Status == "refunded")
			{
				result = true;
			}
			else if (row.Status == "settled" || row.Status == "settle_pending" || row.Status == "dead")
			{
				result = false;
			}
			else
			{
				if (!(row.Status == "held"))
				{
					goto IL_0427;
				}
				flag = !(await TransitionStatusAsync(row.Id, "held", "refund_pending", reason).ConfigureAwait(continueOnCapturedContext: false));
				if (flag)
				{
					flag = !(await IsStatusAsync(row.Id, "refund_pending").ConfigureAwait(continueOnCapturedContext: false));
				}
				if (!flag)
				{
					row = (await LoadByIdAsync(row.Id).ConfigureAwait(continueOnCapturedContext: false)) ?? row;
					goto IL_0427;
				}
				result = false;
			}
			goto end_IL_0180;
			IL_0427:
			if (row.Status != "refund_pending")
			{
				result = false;
			}
			else
			{
				string refundKey = "betescrow:refund:" + row.EscrowKey;
				if (!(await EnsurePayerIdentityCurrentAsync(row).ConfigureAwait(continueOnCapturedContext: false)))
				{
					EconomyIntegrityDiagnostics.AlertOperational("bet_escrow_refund_identity_gone", $"escrow={row.Id} uuid={row.PayerUuid}");
					await TransitionStatusAsync(row.Id, "refund_pending", "dead", "identity_gone").ConfigureAwait(continueOnCapturedContext: false);
					result = false;
				}
				else
				{
					bool creditOk = await NeptuneEvo.Character.Save.Repository.CreditTargetAsync(refundKey, "bet_escrow", "refund", row.PayerTargetType, row.PayerTargetId, row.Amount, "betRelease", row.PayloadJson).ConfigureAwait(continueOnCapturedContext: false);
					if (!creditOk && await TryRefreshEscrowPayerAsync(row).ConfigureAwait(continueOnCapturedContext: false))
					{
						creditOk = await NeptuneEvo.Character.Save.Repository.CreditTargetAsync(refundKey, "bet_escrow", "refund", row.PayerTargetType, row.PayerTargetId, row.Amount, "betRelease", row.PayloadJson).ConfigureAwait(continueOnCapturedContext: false);
					}
					if (!creditOk)
					{
						EconomyIntegrityDiagnostics.AlertOperational("bet_escrow_refund_retry", $"escrow={row.Id}");
						result = false;
					}
					else if (!(await ApplyEffectAsync(row.Id, "refund", $"betescrow:{row.Id}:refund", row.PayloadJson ?? "{}").ConfigureAwait(continueOnCapturedContext: false)))
					{
						result = false;
					}
					else
					{
						flag = !(await TransitionStatusAsync(row.Id, "refund_pending", "refunded", reason).ConfigureAwait(continueOnCapturedContext: false));
						if (flag)
						{
							flag = !(await IsStatusAsync(row.Id, "refunded").ConfigureAwait(continueOnCapturedContext: false));
						}
						if (flag)
						{
							result = false;
						}
						else
						{
							if (Guid.TryParse(row.EscrowKey, out var result2))
							{
								Cache.TryRemove(result2, out BetHold _);
							}
							NeptuneEvo.Core.GameLog.Money("server", $"player({row.PayerUuid})", row.Amount, "betRelease");
							result = true;
						}
					}
				}
			}
			end_IL_0180:;
		}
		finally
		{
			if (!alreadyLeased)
			{
				try
				{
					await ReleaseLeaseAsync(row.Id).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch
				{
				}
			}
		}
		return result;
	}

	public static async Task RecoverOnceAsync()
	{
		DateTime nowMsk = ServerTime.NowMsk;
		DateTime dateTime = nowMsk.AddHours(-6.0);
		using MySqlCommand cmd = new MySqlCommand("SELECT `id`,`op_key`,`actor_uuid`,`payload_json`,`result_json`,`status`,`attempts`,`created_at`,`terminal_reason` FROM `economy_ops` WHERE `domain`=@d AND ( `status` IN ('settle_pending','refund_pending') OR  (`status`='held' AND `created_at` IS NOT NULL AND `created_at`<=@expireBefore)) AND (`next_attempt_at` IS NULL OR `next_attempt_at`<=@now) AND (`lease_until` IS NULL OR `lease_until`<=@now) ORDER BY `id` ASC LIMIT 32");
		cmd.Parameters.AddWithValue("@d", "bet");
		cmd.Parameters.AddWithValue("@now", nowMsk);
		cmd.Parameters.AddWithValue("@expireBefore", dateTime);
		using DataTable table = await MySQL.QueryReadAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
		if (table == null)
		{
			return;
		}
		foreach (DataRow row2 in table.Rows)
		{
			if (row2 == null)
			{
				continue;
			}
			EscrowRow row = ReadEscrow(row2);
			if (!(await ClaimLeaseAsync(row.Id).ConfigureAwait(continueOnCapturedContext: false)))
			{
				continue;
			}
			try
			{
				row = (await LoadByIdAsync(row.Id).ConfigureAwait(continueOnCapturedContext: false)) ?? row;
				if (row.Status == "held")
				{
					if (IsExpiredHold(row))
					{
						if (!(await RefundEscrowAsync(row, "expired", alreadyLeased: true).ConfigureAwait(continueOnCapturedContext: false)))
						{
							await ScheduleRetryAsync(row).ConfigureAwait(continueOnCapturedContext: false);
						}
						goto end_IL_025d;
					}
					continue;
				}
				if (row.Status == "refund_pending")
				{
					if (!(await RefundEscrowAsync(row, "recover", alreadyLeased: true).ConfigureAwait(continueOnCapturedContext: false)))
					{
						await ScheduleRetryAsync(row).ConfigureAwait(continueOnCapturedContext: false);
					}
				}
				else if (row.Status == "settle_pending" && !(await CompleteSettlePendingAsync(row, null, null, 0L, 0L, row.Amount).ConfigureAwait(continueOnCapturedContext: false)))
				{
					await ScheduleRetryAsync(row).ConfigureAwait(continueOnCapturedContext: false);
				}
				end_IL_025d:;
			}
			catch (Exception ex)
			{
				Log.Write($"recover escrow={row.Id}: {ex.Message}");
				await ScheduleRetryAsync(row).ConfigureAwait(continueOnCapturedContext: false);
			}
			finally
			{
				await ReleaseLeaseAsync(row.Id).ConfigureAwait(continueOnCapturedContext: false);
			}
		}
	}

	private static bool IsExpiredHold(EscrowRow row)
	{
		if (row.HeldAt.HasValue)
		{
			return row.HeldAt.Value.AddHours(6.0) < ServerTime.NowMsk;
		}
		return false;
	}

	private static EscrowState ReadState(string? resultJson)
	{
		if (string.IsNullOrWhiteSpace(resultJson))
		{
			return new EscrowState();
		}
		try
		{
			return JsonConvert.DeserializeObject<EscrowState>(resultJson) ?? new EscrowState();
		}
		catch
		{
			return new EscrowState();
		}
	}

	private static EscrowRow ReadEscrow(DataRow row)
	{
		string text = ((row["payload_json"] != DBNull.Value) ? Convert.ToString(row["payload_json"]) : null);
		long amount = 0L;
		if (!string.IsNullOrEmpty(text))
		{
			try
			{
				JObject jObject = JsonConvert.DeserializeObject<JObject>(text);
				if (jObject?["amount"] != null)
				{
					amount = (long)jObject["amount"];
				}
			}
			catch
			{
			}
		}
		EscrowState escrowState = ReadState((row["result_json"] != DBNull.Value) ? Convert.ToString(row["result_json"]) : null);
		return new EscrowRow
		{
			Id = Convert.ToUInt64(row["id"]),
			EscrowKey = EscrowKeyOf(Convert.ToString(row["op_key"])),
			PayerTargetType = escrowState.PayerTargetType,
			PayerTargetId = escrowState.PayerTargetId,
			WinnerTargetType = escrowState.WinnerTargetType,
			WinnerTargetId = escrowState.WinnerTargetId,
			Amount = amount,
			PayloadJson = text,
			SettlePayloadHash = escrowState.SettleHash,
			SettlePayload = escrowState.SettlePayload,
			Status = (Convert.ToString(row["status"]) ?? "held"),
			TerminalReason = ((row.Table.Columns.Contains("terminal_reason") && row["terminal_reason"] != DBNull.Value) ? Convert.ToString(row["terminal_reason"]) : null),
			Attempts = ((row["attempts"] != DBNull.Value) ? Convert.ToUInt32(row["attempts"]) : 0u),
			HeldAt = ((row["created_at"] != DBNull.Value) ? new DateTime?(Convert.ToDateTime(row["created_at"])) : ((DateTime?)null)),
			PayerUuid = ((row["actor_uuid"] != DBNull.Value) ? Convert.ToInt32(row["actor_uuid"]) : 0)
		};
	}

	private static EscrowState StateOf(EscrowRow row)
	{
		return new EscrowState
		{
			PayerTargetType = row.PayerTargetType,
			PayerTargetId = row.PayerTargetId,
			WinnerTargetType = row.WinnerTargetType,
			WinnerTargetId = row.WinnerTargetId,
			SettleHash = row.SettlePayloadHash,
			SettlePayload = row.SettlePayload
		};
	}

	private static async Task WriteStateInTxAsync(MySqlConnection connection, MySqlTransaction tx, ulong id, EscrowState state)
	{
		await using MySqlCommand cmd = new MySqlCommand("UPDATE `economy_ops` SET `result_json`=@rj, `updated_at`=@now WHERE `id`=@id", connection, tx);
		cmd.Parameters.AddWithValue("@rj", JsonConvert.SerializeObject(state));
		cmd.Parameters.AddWithValue("@now", ServerTime.NowMsk);
		cmd.Parameters.AddWithValue("@id", id);
		await cmd.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static async Task WriteStateAsync(ulong id, EscrowState state)
	{
		using MySqlCommand cmd = new MySqlCommand("UPDATE `economy_ops` SET `result_json`=@rj, `updated_at`=@now WHERE `id`=@id");
		cmd.Parameters.AddWithValue("@rj", JsonConvert.SerializeObject(state));
		cmd.Parameters.AddWithValue("@now", ServerTime.NowMsk);
		cmd.Parameters.AddWithValue("@id", id);
		await MySQL.QueryAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static async Task<EscrowRow?> LoadByKeyAsync(string escrowKey)
	{
		using MySqlCommand cmd = new MySqlCommand("SELECT `id`,`op_key`,`actor_uuid`,`payload_json`,`result_json`,`status`,`attempts`,`created_at`,`terminal_reason` FROM `economy_ops` WHERE `op_key`=@k LIMIT 1");
		cmd.Parameters.AddWithValue("@k", OpKeyOf(escrowKey));
		using DataTable dataTable = await MySQL.QueryReadAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
		if (dataTable == null || dataTable.Rows.Count == 0)
		{
			return null;
		}
		return ReadEscrow(dataTable.Rows[0]);
	}

	private static async Task<bool> TransitionToSettlePendingAsync(ulong id, string winnerType, int winnerId, string settleHash, string settlePayload)
	{
		string text = EconomyWriteCoordinator.Character(winnerId);
		return await EconomyWriteCoordinator.RunAsync(new string[1] { text }, async () =>
		{
			MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
			bool result;
			await using (MySqlConnection connection = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase)))
			{
				await connection.OpenAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
				bool flag3;
				await using (MySqlTransaction tx = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
				{
					try
					{
						string status;
						string resultJson;
						bool flag2;
						await using (MySqlCommand lockRow = new MySqlCommand("SELECT `status`,`result_json` FROM `economy_ops` WHERE `id`=@id AND `domain`=@d FOR UPDATE", connection, tx))
						{
							lockRow.Parameters.AddWithValue("@id", id);
							lockRow.Parameters.AddWithValue("@d", "bet");
							bool flag;
							await using (MySqlDataReader reader = await lockRow.ExecuteReaderAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
							{
								if (!(await reader.ReadAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false)))
								{
									await reader.CloseAsync().ConfigureAwait(continueOnCapturedContext: false);
									await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
									flag = false;
									goto IL_05e0;
								}
								status = reader.GetString(0);
								resultJson = (reader.IsDBNull(1) ? null : reader.GetString(1));
								await reader.CloseAsync().ConfigureAwait(continueOnCapturedContext: false);
							}
							goto end_IL_0247;
							IL_05e0:
							flag2 = flag;
							goto IL_06b2;
							end_IL_0247:;
						}
						if (status == "settle_pending")
						{
							if (!string.Equals(ReadState(resultJson).SettleHash, settleHash, StringComparison.Ordinal))
							{
								EconomyIntegrityDiagnostics.AlertImpossible("bet_escrow_settle_pending_mismatch", $"escrow={id}");
								await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
								flag3 = false;
							}
							else
							{
								await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
								flag3 = true;
							}
						}
						else if (status != "held")
						{
							await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
							flag3 = false;
						}
						else
						{
							EscrowState escrowState = ReadState(resultJson);
							escrowState.WinnerTargetType = winnerType;
							escrowState.WinnerTargetId = winnerId;
							escrowState.SettleHash = settleHash;
							escrowState.SettlePayload = settlePayload;
							await using (MySqlCommand upd = new MySqlCommand("UPDATE `economy_ops` SET `status`=@to, `peer_uuid`=@wu, `result_json`=@rj, `updated_at`=@now, `next_attempt_at`=@now WHERE `id`=@id AND `status`=@from", connection, tx))
							{
								upd.Parameters.AddWithValue("@to", "settle_pending");
								upd.Parameters.AddWithValue("@from", "held");
								upd.Parameters.AddWithValue("@wu", winnerId);
								upd.Parameters.AddWithValue("@rj", JsonConvert.SerializeObject(escrowState));
								upd.Parameters.AddWithValue("@now", ServerTime.NowMsk);
								upd.Parameters.AddWithValue("@id", id);
								if (await upd.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false) != 1)
								{
									await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
									flag2 = false;
								}
								else
								{
									await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
									flag2 = true;
								}
							}
							flag3 = flag2;
						}
						goto end_IL_01fc;
						IL_06b2:
						flag3 = flag2;
						end_IL_01fc:;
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
				result = flag3;
			}
			return result;
		}).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static async Task<bool> TransitionStatusAsync(ulong id, string from, string to, string? reason = null)
	{
		bool flag = to == "settled" || to == "refunded" || to == "dead";
		using MySqlCommand cmd = new MySqlCommand("UPDATE `economy_ops` SET `status`=@to, `updated_at`=@now, `terminal_reason`=IF(@tr IS NULL, `terminal_reason`, @tr), `completed_at`=IF(@term,@now,`completed_at`), `lease_owner`=IF(@term,NULL,`lease_owner`), `lease_until`=IF(@term,NULL,`lease_until`), `next_attempt_at`=IF(@term,NULL,@now) WHERE `id`=@id AND `status`=@from");
		cmd.Parameters.AddWithValue("@to", to);
		cmd.Parameters.AddWithValue("@from", from);
		cmd.Parameters.AddWithValue("@now", ServerTime.NowMsk);
		cmd.Parameters.AddWithValue("@tr", ((object)reason) ?? ((object)DBNull.Value));
		cmd.Parameters.AddWithValue("@term", flag ? 1 : 0);
		cmd.Parameters.AddWithValue("@id", id);
		return await MySQL.QueryAsyncAffected(cmd).ConfigureAwait(continueOnCapturedContext: false) == 1;
	}

	private static bool IsBurnTerminal(EscrowRow row)
	{
		if (row.Status == "settled")
		{
			return string.Equals(row.TerminalReason, "burn", StringComparison.Ordinal);
		}
		return false;
	}

	private static async Task<bool> IsBurnSettledAsync(ulong id)
	{
		using MySqlCommand cmd = new MySqlCommand("SELECT 1 FROM `economy_ops` WHERE `id`=@id AND `status`=@st AND `terminal_reason`='burn' LIMIT 1");
		cmd.Parameters.AddWithValue("@id", id);
		cmd.Parameters.AddWithValue("@st", "settled");
		using DataTable dataTable = await MySQL.QueryReadAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
		return dataTable != null && dataTable.Rows.Count > 0;
	}

	private static async Task<bool> IsStatusAsync(ulong id, string status)
	{
		using MySqlCommand cmd = new MySqlCommand("SELECT 1 FROM `economy_ops` WHERE `id`=@id AND `status`=@st LIMIT 1");
		cmd.Parameters.AddWithValue("@id", id);
		cmd.Parameters.AddWithValue("@st", status);
		using DataTable dataTable = await MySQL.QueryReadAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
		return dataTable != null && dataTable.Rows.Count > 0;
	}

	private static async Task<bool> ApplyEffectAsync(ulong escrowId, string type, string effectKey, string payloadJson)
	{
		DateTime nowMsk = ServerTime.NowMsk;
		string hash = EconomyOps.HashPayload(payloadJson);
		using MySqlCommand insert = new MySqlCommand("INSERT INTO `economy_effects` (`op_id`,`effect_type`,`effect_key`,`payload_hash`,`payload_json`,`asset_ref`,`status`,`created_at`,`applied_at`) VALUES (@eid,@t,@ek,@h,@p,@t,'applied',@now,@now)");
		insert.Parameters.AddWithValue("@eid", escrowId);
		insert.Parameters.AddWithValue("@t", type);
		insert.Parameters.AddWithValue("@ek", effectKey);
		insert.Parameters.AddWithValue("@h", hash);
		insert.Parameters.AddWithValue("@p", payloadJson);
		insert.Parameters.AddWithValue("@now", nowMsk);
		try
		{
			await MySQL.QueryAsync(insert).ConfigureAwait(continueOnCapturedContext: false);
			return true;
		}
		catch (MySqlException ex) when (ex.Number == 1062)
		{
			using MySqlCommand select = new MySqlCommand("SELECT `payload_hash`,`effect_key` FROM `economy_effects` WHERE `op_id`=@eid AND `effect_type`=@t LIMIT 1");
			select.Parameters.AddWithValue("@eid", escrowId);
			select.Parameters.AddWithValue("@t", type);
			using DataTable dataTable = await MySQL.QueryReadAsync(select).ConfigureAwait(continueOnCapturedContext: false);
			if (dataTable == null || dataTable.Rows.Count == 0)
			{
				return false;
			}
			string? a = Convert.ToString(dataTable.Rows[0]["payload_hash"]) ?? "";
			string a2 = Convert.ToString(dataTable.Rows[0]["effect_key"]) ?? "";
			if (!string.Equals(a, hash, StringComparison.Ordinal) || !string.Equals(a2, effectKey, StringComparison.Ordinal))
			{
				EconomyIntegrityDiagnostics.AlertImpossible("bet_escrow_effect_mismatch", $"escrow={escrowId} type={type}");
				return false;
			}
			return true;
		}
	}

	private static async Task<bool> ClaimLeaseAsync(ulong id)
	{
		DateTime nowMsk = ServerTime.NowMsk;
		using MySqlCommand cmd = new MySqlCommand("UPDATE `economy_ops` SET `lease_owner`=@o, `lease_until`=@lease, `updated_at`=@now WHERE `id`=@id AND (`lease_until` IS NULL OR `lease_until`<=@now OR `lease_owner`=@o)");
		cmd.Parameters.AddWithValue("@o", LeaseOwner);
		cmd.Parameters.AddWithValue("@lease", nowMsk.AddSeconds(45.0));
		cmd.Parameters.AddWithValue("@now", nowMsk);
		cmd.Parameters.AddWithValue("@id", id);
		return await MySQL.QueryAsyncAffected(cmd).ConfigureAwait(continueOnCapturedContext: false) == 1;
	}

	private static async Task ReleaseLeaseAsync(ulong id)
	{
		using MySqlCommand cmd = new MySqlCommand("UPDATE `economy_ops` SET `lease_owner`=NULL, `lease_until`=NULL WHERE `id`=@id AND `lease_owner`=@o");
		cmd.Parameters.AddWithValue("@id", id);
		cmd.Parameters.AddWithValue("@o", LeaseOwner);
		await MySQL.QueryAsyncAffected(cmd).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static async Task ScheduleRetryAsync(EscrowRow row)
	{
		using (MySqlCommand bump = new MySqlCommand("UPDATE `economy_ops` SET `attempts`=`attempts`+1, `updated_at`=@now WHERE `id`=@id"))
		{
			bump.Parameters.AddWithValue("@now", ServerTime.NowMsk);
			bump.Parameters.AddWithValue("@id", row.Id);
			await MySQL.QueryAsyncAffected(bump).ConfigureAwait(continueOnCapturedContext: false);
		}
		uint num = (await LoadByIdAsync(row.Id).ConfigureAwait(continueOnCapturedContext: false))?.Attempts ?? (row.Attempts + 1);
		if (num >= 20)
		{
			using (MySqlCommand bump = new MySqlCommand("UPDATE `economy_ops` SET `status`='dead', `terminal_reason`='max_attempts', `lease_owner`=NULL, `lease_until`=NULL, `next_attempt_at`=NULL, `updated_at`=@now, `completed_at`=@now WHERE `id`=@id AND `status` NOT IN ('settled','refunded','dead')"))
			{
				bump.Parameters.AddWithValue("@now", ServerTime.NowMsk);
				bump.Parameters.AddWithValue("@id", row.Id);
				if (await MySQL.QueryAsyncAffected(bump).ConfigureAwait(continueOnCapturedContext: false) == 1)
				{
					EconomyIntegrityDiagnostics.AlertOperational("bet_escrow_dead", $"escrow={row.Id}");
				}
				return;
			}
		}
		DateTime dateTime = ServerTime.NowMsk.AddSeconds(Math.Min(300.0, 5.0 * Math.Pow(2.0, Math.Min(num, 6u))));
		using MySqlCommand cmd = new MySqlCommand("UPDATE `economy_ops` SET `next_attempt_at`=@n, `updated_at`=@now, `lease_owner`=NULL, `lease_until`=NULL WHERE `id`=@id");
		cmd.Parameters.AddWithValue("@n", dateTime);
		cmd.Parameters.AddWithValue("@now", ServerTime.NowMsk);
		cmd.Parameters.AddWithValue("@id", row.Id);
		await MySQL.QueryAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static async Task SyncBankAsync(int bankId)
	{
		using MySqlCommand cmd = new MySqlCommand("SELECT `balance` FROM `money` WHERE `id`=@id LIMIT 1");
		cmd.Parameters.AddWithValue("@id", bankId);
		using DataTable dataTable = await MySQL.QueryReadAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
		if (dataTable != null && dataTable.Rows.Count > 0)
		{
			Bank.SyncBalanceFromSqlHeld(bankId, Convert.ToInt64(dataTable.Rows[0]["balance"]), Bank.GetOnlinePlayerByBankId(bankId));
		}
	}

	private static async Task<bool> EnsurePayerIdentityCurrentAsync(EscrowRow row)
	{
		if (await TargetExistsAsync(row.PayerTargetType, row.PayerTargetId).ConfigureAwait(continueOnCapturedContext: false))
		{
			return true;
		}
		return await TryRefreshEscrowPayerAsync(row).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static async Task<bool> EnsureWinnerIdentityCurrentAsync(EscrowRow row)
	{
		if (string.IsNullOrEmpty(row.WinnerTargetType) || !row.WinnerTargetId.HasValue)
		{
			return false;
		}
		if (await TargetExistsAsync(row.WinnerTargetType, row.WinnerTargetId.Value).ConfigureAwait(continueOnCapturedContext: false))
		{
			return true;
		}
		return await TryRefreshEscrowWinnerAsync(row).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static async Task<bool> TargetExistsAsync(string targetType, int targetId)
	{
		if (targetId <= 0)
		{
			return false;
		}
		if (string.Equals(targetType, "bank", StringComparison.Ordinal))
		{
			using (MySqlCommand cmd = new MySqlCommand("SELECT 1 FROM `money` WHERE `id`=@id LIMIT 1"))
			{
				cmd.Parameters.AddWithValue("@id", targetId);
				using DataTable dataTable = await MySQL.QueryReadAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
				return dataTable != null && dataTable.Rows.Count > 0;
			}
		}
		if (string.Equals(targetType, "character", StringComparison.Ordinal))
		{
			using (MySqlCommand cmd = new MySqlCommand("SELECT 1 FROM `characters` WHERE `uuid`=@u LIMIT 1"))
			{
				cmd.Parameters.AddWithValue("@u", targetId);
				using DataTable dataTable2 = await MySQL.QueryReadAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
				return dataTable2 != null && dataTable2.Rows.Count > 0;
			}
		}
		return false;
	}

	private static async Task<bool> TryRefreshEscrowPayerAsync(EscrowRow row)
	{
		if (row.PayerUuid <= 0)
		{
			return false;
		}
		int num;
		string payerTargetType;
		if (string.Equals(row.PayerTargetType, "bank", StringComparison.Ordinal))
		{
			using MySqlCommand cmd = new MySqlCommand("SELECT `bank` FROM `characters` WHERE `uuid`=@u LIMIT 1");
			cmd.Parameters.AddWithValue("@u", row.PayerUuid);
			using DataTable dataTable = await MySQL.QueryReadAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
			if (dataTable == null || dataTable.Rows.Count == 0)
			{
				return false;
			}
			num = Convert.ToInt32(dataTable.Rows[0]["bank"]);
			if (num <= 0)
			{
				return false;
			}
			payerTargetType = "bank";
		}
		else
		{
			using MySqlCommand cmd = new MySqlCommand("SELECT `uuid` FROM `characters` WHERE `uuid`=@u LIMIT 1");
			cmd.Parameters.AddWithValue("@u", row.PayerUuid);
			using DataTable dataTable2 = await MySQL.QueryReadAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
			if (dataTable2 == null || dataTable2.Rows.Count == 0)
			{
				return false;
			}
			payerTargetType = "character";
			num = row.PayerUuid;
		}
		row.PayerTargetType = payerTargetType;
		row.PayerTargetId = num;
		await WriteStateAsync(row.Id, StateOf(row)).ConfigureAwait(continueOnCapturedContext: false);
		return true;
	}

	private static async Task<bool> TryRefreshEscrowWinnerAsync(EscrowRow row)
	{
		if (string.IsNullOrEmpty(row.WinnerTargetType) || !row.WinnerTargetId.HasValue)
		{
			return false;
		}
		int winnerUuid = 0;
		if (!string.IsNullOrEmpty(row.SettlePayload))
		{
			try
			{
				JObject jObject = JsonConvert.DeserializeObject<JObject>(row.SettlePayload);
				if (jObject?["winnerUuid"] != null)
				{
					winnerUuid = (int)jObject["winnerUuid"];
				}
			}
			catch
			{
			}
		}
		if (winnerUuid <= 0 && string.Equals(row.WinnerTargetType, "character", StringComparison.Ordinal))
		{
			winnerUuid = row.WinnerTargetId.Value;
		}
		if (winnerUuid <= 0)
		{
			return false;
		}
		int num;
		string winnerTargetType;
		if (string.Equals(row.WinnerTargetType, "bank", StringComparison.Ordinal))
		{
			using MySqlCommand cmd = new MySqlCommand("SELECT `bank` FROM `characters` WHERE `uuid`=@u LIMIT 1");
			cmd.Parameters.AddWithValue("@u", winnerUuid);
			using DataTable dataTable = await MySQL.QueryReadAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
			if (dataTable == null || dataTable.Rows.Count == 0)
			{
				return false;
			}
			num = Convert.ToInt32(dataTable.Rows[0]["bank"]);
			if (num <= 0)
			{
				return false;
			}
			winnerTargetType = "bank";
		}
		else
		{
			using MySqlCommand cmd = new MySqlCommand("SELECT `uuid` FROM `characters` WHERE `uuid`=@u LIMIT 1");
			cmd.Parameters.AddWithValue("@u", winnerUuid);
			using DataTable dataTable2 = await MySQL.QueryReadAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
			if (dataTable2 == null || dataTable2.Rows.Count == 0)
			{
				return false;
			}
			winnerTargetType = "character";
			num = winnerUuid;
		}
		row.WinnerTargetType = winnerTargetType;
		row.WinnerTargetId = num;
		await WriteStateAsync(row.Id, StateOf(row)).ConfigureAwait(continueOnCapturedContext: false);
		return true;
	}
}
