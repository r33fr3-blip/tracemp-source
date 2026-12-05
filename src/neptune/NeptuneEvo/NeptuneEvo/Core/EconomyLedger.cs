using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Database;
using MySqlConnector;
using NeptuneEvo.Database.Models;
using NeptuneEvo.Handles;
using NeptuneEvo.MoneySystem;
using NeptuneEvo.Utils;
using Redage.SDK;
using Redage.SDK.Models;

namespace NeptuneEvo.Core;

public static class EconomyLedger
{
	private enum ClaimResult
	{
		Claimed,
		Skip
	}

	private sealed class CreditRow
	{
		public ulong Id;

		public string TargetType = "";

		public int TargetId;

		public long Amount;

		public bool RequireFunds;

		public string Reason = "";

		public int Attempts;

		public EconomyOutboxAction? SuccessAction;

		public EconomyOutboxAction? RejectAction;
	}

	public const string TargetCharacter = "character";

	public const string TargetBank = "bank";

	public const string TargetAccount = "account";

	public const string CurrencyCash = "cash";

	public const string CurrencyBank = "bank";

	public const string CurrencyTraceCoins = "TraceCoins";

	public const string CurrencyRubleCoins = "RubleCoins";

	private const int DrainBatch = 256;

	private const int TargetParallelism = 8;

	private const int MaxPassesPerTarget = 16;

	private const int MaxTargetMissingAttempts = 20;

	private static readonly nLog Log = new nLog("Core.EconomyLedger");

	private static int _started;

	private static int _draining;

	public static async Task<string> ReadStatusForUpdateInTx(MySqlConnection conn, MySqlTransaction tx, string entryKey)
	{
		if (string.IsNullOrEmpty(entryKey))
		{
			return "missing";
		}
		string result;
		await using (MySqlCommand cmd = new MySqlCommand("SELECT `status` FROM `economy_ledger` WHERE `entry_key`=@k LIMIT 1 FOR UPDATE", conn, tx))
		{
			cmd.Parameters.AddWithValue("@k", entryKey);
			object obj = await cmd.ExecuteScalarAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			result = ((obj != null && obj != DBNull.Value) ? NormalizeCreditStatus(Convert.ToString(obj) ?? "") : "missing");
		}
		return result;
	}

	public static string ClaimKey(string key)
	{
		return "claim:" + key;
	}

	public static async Task<bool> TryClaimAppliedInTransaction(MySqlConnection conn, MySqlTransaction tx, string entryKey, ulong opId, string targetType, int targetId, long amount, string currency, string reason, string? payloadJson)
	{
		bool result;
		await using (MySqlCommand cmd = BuildClaimApplied(entryKey, opId, targetType, targetId, amount, currency, reason, payloadJson))
		{
			cmd.Connection = conn;
			cmd.Transaction = tx;
			result = await cmd.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false) == 1;
		}
		return result;
	}

	private static MySqlCommand BuildClaimApplied(string entryKey, ulong opId, string targetType, int targetId, long amount, string currency, string reason, string? payloadJson)
	{
		if (string.IsNullOrEmpty(entryKey))
		{
			throw new ArgumentException("entryKey is required", "entryKey");
		}
		if (targetType != "character" && targetType != "bank" && targetType != "account")
		{
			throw new ArgumentException("unknown target type " + targetType, "targetType");
		}
		if (targetId <= 0)
		{
			throw new ArgumentException($"invalid target id {targetId}", "targetId");
		}
		DateTime nowMsk = ServerTime.NowMsk;
		MySqlCommand mySqlCommand = new MySqlCommand("INSERT IGNORE INTO `economy_ledger` (`entry_key`,`op_id`,`target_type`,`target_id`,`amount`,`currency`,`reason`,`payload_hash`,`payload_json`,`status`,`attempts`,`created_at`,`applied_at`) VALUES (@k,@oid,@tt,@ti,@a,@cur,@r,@h,@p,'applied',0,@now,@now)");
		mySqlCommand.Parameters.AddWithValue("@k", entryKey);
		mySqlCommand.Parameters.AddWithValue("@oid", (opId == 0L) ? DBNull.Value : ((object)opId));
		mySqlCommand.Parameters.AddWithValue("@tt", targetType);
		mySqlCommand.Parameters.AddWithValue("@ti", targetId);
		mySqlCommand.Parameters.AddWithValue("@a", amount);
		mySqlCommand.Parameters.AddWithValue("@cur", currency);
		mySqlCommand.Parameters.AddWithValue("@r", Truncate64(reason) ?? "");
		mySqlCommand.Parameters.AddWithValue("@h", EconomyOps.HashPayload(payloadJson));
		mySqlCommand.Parameters.AddWithValue("@p", ((object)payloadJson) ?? ((object)DBNull.Value));
		mySqlCommand.Parameters.AddWithValue("@now", nowMsk);
		return mySqlCommand;
	}

	private static string NormalizeCreditStatus(string status)
	{
		switch (status)
		{
		case "pending":
		case "applied":
		case "rejected":
		case "cancelled_by_wipe":
		case "orphaned":
			return status;
		default:
			if (!string.IsNullOrEmpty(status))
			{
				return status;
			}
			return "missing";
		}
	}

	public static async Task<bool> EnqueueInTransaction(MySqlConnection conn, MySqlTransaction tx, string creditKey, string targetType, int targetId, long amount, string reason, bool requireFunds = false, EconomyOutboxAction? onApplied = null, EconomyOutboxAction? onRejected = null, string currency = "cash", CancellationToken cancellationToken = default(CancellationToken))
	{
		using CancellationTokenSource budget = SqlExecutionScope.CreateBudget(cancellationToken);
		if (string.IsNullOrEmpty(creditKey))
		{
			throw new ArgumentException("creditKey is required", "creditKey");
		}
		if (targetType != "character" && targetType != "bank")
		{
			throw new ArgumentException("unknown target type " + targetType, "targetType");
		}
		if (targetId <= 0)
		{
			throw new ArgumentException($"invalid target id {targetId}", "targetId");
		}
		EconomyWriteCoordinator.AssertHeld((targetType == "character") ? EconomyWriteCoordinator.Character(targetId) : EconomyWriteCoordinator.Bank(targetId));
		bool result;
		await using (MySqlCommand cmd = new MySqlCommand("INSERT IGNORE INTO `economy_ledger` (`entry_key`,`target_type`,`target_id`,`amount`,`currency`,`require_funds`,`reason`,`success_effect_key`,`success_payload_json`,`reject_effect_key`,`reject_payload_json`,`status`,`attempts`,`created_at`) VALUES (@k,@tt,@ti,@a,@cur,@rf,@r,@sak,@sp,@rak,@rp,'pending',0,@now)", conn, tx))
		{
			cmd.Parameters.AddWithValue("@cur", currency);
			cmd.Parameters.AddWithValue("@k", creditKey);
			cmd.Parameters.AddWithValue("@tt", targetType);
			cmd.Parameters.AddWithValue("@ti", targetId);
			cmd.Parameters.AddWithValue("@a", amount);
			cmd.Parameters.AddWithValue("@rf", requireFunds ? 1 : 0);
			cmd.Parameters.AddWithValue("@r", reason ?? "");
			cmd.Parameters.AddWithValue("@sak", ((object)onApplied?.ActionKey) ?? ((object)DBNull.Value));
			cmd.Parameters.AddWithValue("@sp", ((object)onApplied?.PayloadJson) ?? ((object)DBNull.Value));
			cmd.Parameters.AddWithValue("@rak", ((object)onRejected?.ActionKey) ?? ((object)DBNull.Value));
			cmd.Parameters.AddWithValue("@rp", ((object)onRejected?.PayloadJson) ?? ((object)DBNull.Value));
			cmd.Parameters.AddWithValue("@now", ServerTime.NowMsk);
			if (await cmd.ExecuteNonQueryAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false) == 1)
			{
				result = true;
			}
			else
			{
				bool flag2;
				await using (MySqlCommand existing = new MySqlCommand("SELECT `id`,`target_type`,`target_id`,`amount`,`require_funds`,`reason` FROM `economy_ledger` WHERE `entry_key`=@k LIMIT 1", conn, tx))
				{
					existing.Parameters.AddWithValue("@k", creditKey);
					bool flag;
					await using (MySqlDataReader reader = await existing.ExecuteReaderAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false))
					{
						if (!(await reader.ReadAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false)))
						{
							Log.Write("EnqueueInTransaction duplicate key=" + creditKey + " but row missing", nLog.Type.Warn);
							flag = false;
						}
						else if (!string.Equals(reader.GetString(1), targetType, StringComparison.Ordinal) || reader.GetInt32(2) != targetId || reader.GetInt64(3) != amount || reader.GetInt32(4) != 0 != requireFunds || !string.Equals(reader.IsDBNull(5) ? "" : reader.GetString(5), reason ?? "", StringComparison.Ordinal))
						{
							EconomyIntegrityDiagnostics.AlertImpossible("ledger_entry_key_payload_mismatch", $"credit={reader.GetUInt64(0)}");
							flag = false;
						}
						else
						{
							flag = true;
						}
					}
					flag2 = flag;
				}
				result = flag2;
			}
		}
		return result;
	}

	public static async Task<bool> ReopenFailedAsPendingInTxAsync(MySqlConnection conn, MySqlTransaction tx, string creditKey, string targetType, int targetId, long amount, string reason)
	{
		if (string.IsNullOrEmpty(creditKey))
		{
			return false;
		}
		if (targetType != "character" && targetType != "bank")
		{
			return false;
		}
		if (targetId <= 0)
		{
			return false;
		}
		EconomyWriteCoordinator.AssertHeld((targetType == "character") ? EconomyWriteCoordinator.Character(targetId) : EconomyWriteCoordinator.Bank(targetId));
		bool result;
		await using (MySqlCommand cmd = new MySqlCommand("UPDATE `economy_ledger` SET `status`='pending', `applied_at`=NULL, `attempts`=0, `target_type`=@tt, `target_id`=@ti, `amount`=@a, `reason`=@r, `last_error`=CONCAT('reopened:', COALESCE(`last_error`,'')) WHERE `entry_key`=@k AND `status` IN ('rejected','orphaned','cancelled_by_wipe')", conn, tx))
		{
			cmd.Parameters.AddWithValue("@k", creditKey);
			cmd.Parameters.AddWithValue("@tt", targetType);
			cmd.Parameters.AddWithValue("@ti", targetId);
			cmd.Parameters.AddWithValue("@a", amount);
			cmd.Parameters.AddWithValue("@r", reason ?? "");
			result = await cmd.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false) == 1;
		}
		return result;
	}

	public static async Task<bool> EnqueueAsync(string creditKey, string targetType, int targetId, long amount, string reason, bool requireFunds = false)
	{
		string text = ((targetType == "character") ? EconomyWriteCoordinator.Character(targetId) : EconomyWriteCoordinator.Bank(targetId));
		return await EconomyWriteCoordinator.RunAsync(new string[1] { text }, async () =>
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
						if (!(await EnqueueInTransaction(connection, tx, creditKey, targetType, targetId, amount, reason, requireFunds).ConfigureAwait(continueOnCapturedContext: false)))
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

	public static async Task<bool> EnqueueAndDrainAsync(string creditKey, string targetType, int targetId, long amount, string reason, bool requireFunds = false)
	{
		if (!(await EnqueueAsync(creditKey, targetType, targetId, amount, reason, requireFunds).ConfigureAwait(continueOnCapturedContext: false)))
		{
			return false;
		}
		if (targetType == "character")
		{
			await DrainCharacterAsync(targetId).ConfigureAwait(continueOnCapturedContext: false);
		}
		else if (targetType == "bank")
		{
			await DrainBankAsync(targetId).ConfigureAwait(continueOnCapturedContext: false);
		}
		return true;
	}

	public static async Task<string> ReadStatusByCreditKeyAsync(string creditKey, CancellationToken cancellationToken = default(CancellationToken))
	{
		if (string.IsNullOrEmpty(creditKey))
		{
			return "missing";
		}
		using CancellationTokenSource budget = SqlExecutionScope.CreateBudget(cancellationToken);
		using MySqlCommand cmd = new MySqlCommand("SELECT `status` FROM `economy_ledger` WHERE `entry_key`=@k LIMIT 1");
		cmd.Parameters.AddWithValue("@k", creditKey);
		using DataTable dataTable = await MySQL.ReadAsync(cmd, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
		if (dataTable == null || dataTable.Rows.Count == 0)
		{
			return "missing";
		}
		return NormalizeCreditStatus(Convert.ToString(dataTable.Rows[0]["status"]) ?? "");
	}

	public static async Task<bool> TryApplyCharacterCreditByKeyInTx(MySqlConnection conn, MySqlTransaction tx, string entryKey)
	{
		if (string.IsNullOrEmpty(entryKey))
		{
			return false;
		}
		CreditRow credit;
		await using (MySqlCommand load = new MySqlCommand("SELECT `id`,`target_type`,`target_id`,`amount`,`require_funds`,`reason`,`attempts`,`success_effect_key`,`success_payload_json`,`reject_effect_key`,`reject_payload_json`,`status` FROM `economy_ledger` WHERE `entry_key`=@k LIMIT 1 FOR UPDATE", conn, tx))
		{
			load.Parameters.AddWithValue("@k", entryKey);
			bool result;
			await using (MySqlDataReader reader = await load.ExecuteReaderAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
			{
				if (!(await reader.ReadAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false)))
				{
					result = false;
					goto IL_0421;
				}
				string a = NormalizeCreditStatus(reader.GetString(11));
				if (string.Equals(a, "applied", StringComparison.Ordinal))
				{
					result = true;
					goto IL_0421;
				}
				if (!string.Equals(a, "pending", StringComparison.Ordinal))
				{
					result = false;
					goto IL_0421;
				}
				credit = new CreditRow
				{
					Id = Convert.ToUInt64(reader.GetValue(0)),
					TargetType = reader.GetString(1),
					TargetId = reader.GetInt32(2),
					Amount = reader.GetInt64(3),
					RequireFunds = (reader.GetInt32(4) != 0),
					Reason = (reader.IsDBNull(5) ? "" : reader.GetString(5)),
					Attempts = reader.GetInt32(6),
					SuccessAction = ((reader.IsDBNull(7) || string.IsNullOrEmpty(reader.GetString(7))) ? null : new EconomyOutboxAction
					{
						ActionKey = reader.GetString(7),
						PayloadJson = (reader.IsDBNull(8) ? null : reader.GetString(8))
					}),
					RejectAction = ((reader.IsDBNull(9) || string.IsNullOrEmpty(reader.GetString(9))) ? null : new EconomyOutboxAction
					{
						ActionKey = reader.GetString(9),
						PayloadJson = (reader.IsDBNull(10) ? null : reader.GetString(10))
					})
				};
			}
			goto end_IL_0086;
			IL_0421:
			return result;
			end_IL_0086:;
		}
		if (!string.Equals(credit.TargetType, "character", StringComparison.Ordinal) || credit.TargetId <= 0)
		{
			return false;
		}
		EconomyWriteCoordinator.AssertHeld(EconomyWriteCoordinator.Character(credit.TargetId));
		if (await CharacterWipeJobs.IsWalletPhaseBlockedInTransactionAsync(conn, tx, credit.TargetId, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
		{
			return false;
		}
		string commandText = (credit.RequireFunds ? "UPDATE `characters` SET `money`=`money`+@a WHERE `uuid`=@u AND `money`+@a>=0" : "UPDATE `characters` SET `money`=GREATEST(0, `money`+@a) WHERE `uuid`=@u");
		int affected;
		await using (MySqlCommand load = new MySqlCommand(commandText, conn, tx))
		{
			load.Parameters.AddWithValue("@a", credit.Amount);
			load.Parameters.AddWithValue("@u", credit.TargetId);
			affected = await load.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
		}
		if (affected == 0)
		{
			await MarkRejectedInTx(conn, tx, credit, credit.RequireFunds ? "insufficient cash or missing character" : "character not found").ConfigureAwait(continueOnCapturedContext: false);
			return false;
		}
		if (!(await TreasuryBalance.TryApplyInTx(conn, tx, credit.SuccessAction).ConfigureAwait(continueOnCapturedContext: false)))
		{
			return false;
		}
		await MarkAppliedInTx(conn, tx, credit).ConfigureAwait(continueOnCapturedContext: false);
		return true;
	}

	public static async Task<bool> TryClaimAppliedAsync(string entryKey, ulong opId, string targetType, int targetId, long amount, string currency, string reason, string? payloadJson)
	{
		using MySqlCommand cmd = BuildClaimApplied(entryKey, opId, targetType, targetId, amount, currency, reason, payloadJson);
		return await MySQL.QueryAsyncAffected(cmd).ConfigureAwait(continueOnCapturedContext: false) == 1;
	}

	public static async Task CancelPendingForTargetInTransaction(MySqlConnection conn, MySqlTransaction tx, string targetType, int targetId)
	{
		if (targetId <= 0)
		{
			return;
		}
		if (targetType != "character" && targetType != "bank")
		{
			throw new ArgumentException("unknown target type " + targetType, "targetType");
		}
		await using MySqlCommand cancel = new MySqlCommand("UPDATE `economy_ledger` SET `status`='cancelled_by_wipe', `applied_at`=@now, `last_error`='aclear' WHERE `status`='pending' AND `target_type`=@tt AND `target_id`=@ti", conn, tx);
		cancel.Parameters.AddWithValue("@now", ServerTime.NowMsk);
		cancel.Parameters.AddWithValue("@tt", targetType);
		cancel.Parameters.AddWithValue("@ti", targetId);
		await cancel.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static async Task CancelPendingForWipeInTx(MySqlConnection conn, MySqlTransaction tx, IReadOnlyList<(string Type, int Id)> targets)
	{
		foreach (var (targetType, num) in targets)
		{
			if (num > 0)
			{
				await CancelPendingForTargetInTransaction(conn, tx, targetType, num).ConfigureAwait(continueOnCapturedContext: false);
			}
		}
	}

	public static void Start()
	{
		if (Interlocked.Exchange(ref _started, 1) != 0)
		{
			return;
		}
		Timers.Start("economyLedger", 1000, () =>
		{
			if (!Admin.IsServerStoping && !WorldBootGate.ShouldPauseBackgroundWorkers && Interlocked.CompareExchange(ref _draining, 1, 0) == 0 && Trigger.SetDurabilityTask(async (CancellationToken ct) =>
			{
				try
				{
					await DrainOnceAsync().ConfigureAwait(continueOnCapturedContext: false);
				}
				catch (Exception arg)
				{
					Log.Write($"DrainOnceAsync Exception: {arg}");
				}
				finally
				{
					Interlocked.Exchange(ref _draining, 0);
				}
			}, "economy_ledger_drain", -1, default, 60000, TaskQueueWorkPolicy.MustRun, "Start", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\EconomyLedger.cs", 369) != TaskQueueAdmitResult.Accepted && Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				try
				{
					await DrainOnceAsync().ConfigureAwait(continueOnCapturedContext: false);
				}
				catch (Exception arg)
				{
					Log.Write($"DrainOnceAsync Exception: {arg}");
				}
				finally
				{
					Interlocked.Exchange(ref _draining, 0);
				}
			}, -1, default, 60000, TaskQueueWorkPolicy.ExecuteAll, "Start", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\EconomyLedger.cs", 377) != TaskQueueAdmitResult.Accepted)
			{
				Interlocked.Exchange(ref _draining, 0);
				Log.Write("EconomyLedger admit rejected");
			}
		});
	}

	public static Task<bool> DrainCharacterAsync(int uuid)
	{
		if (uuid > 0)
		{
			return DrainTargetAsync("character", uuid);
		}
		return Task.FromResult(result: true);
	}

	public static Task<bool> DrainBankAsync(int bankId)
	{
		if (bankId > 0)
		{
			return DrainTargetAsync("bank", bankId);
		}
		return Task.FromResult(result: true);
	}

	private static async Task DrainOnceAsync()
	{
		using MySqlCommand cmd = new MySqlCommand("SELECT DISTINCT `target_type`,`target_id` FROM `economy_ledger` WHERE `status`='pending' ORDER BY `target_type`,`target_id` LIMIT @lim");
		cmd.Parameters.AddWithValue("@lim", 256);
		using DataTable rows = await MySQL.QueryReadAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
		if (rows == null || rows.Rows.Count == 0)
		{
			return;
		}
		List<(string Type, int Id)> targets = (from DataRow r in rows.Rows
			select (Type: r["target_type"]?.ToString() ?? "", Id: Convert.ToInt32(r["target_id"])) into t
			where t.Id > 0 && (t.Type == "character" || t.Type == "bank")
			select t).ToList();
		for (int i = 0; i < targets.Count; i += 8)
		{
			await Task.WhenAll(from t in targets.Skip(i).Take(8)
				select DrainTargetAsync(t.Type, t.Id)).ConfigureAwait(continueOnCapturedContext: false);
		}
	}

	private static async Task<bool> DrainTargetAsync(string targetType, int targetId)
	{
		for (int pass = 0; pass < 16; pass++)
		{
			List<CreditRow> list = await LoadPendingAsync(targetType, targetId).ConfigureAwait(continueOnCapturedContext: false);
			if (list.Count == 0)
			{
				return true;
			}
			foreach (CreditRow credit in list)
			{
				bool done;
				try
				{
					bool flag = ((!(targetType == "character")) ? (await ApplyBankCreditAsync(credit).ConfigureAwait(continueOnCapturedContext: false)) : (await ApplyCharacterCreditAsync(credit).ConfigureAwait(continueOnCapturedContext: false)));
					done = flag;
				}
				catch (Exception ex)
				{
					done = false;
					await NoteFailureAsync(credit.Id, ex.Message).ConfigureAwait(continueOnCapturedContext: false);
					Log.Write($"credit id={credit.Id} {targetType}:{targetId} reason={credit.Reason}: {ex}");
				}
				if (!done)
				{
					return false;
				}
			}
		}
		return (await LoadPendingAsync(targetType, targetId).ConfigureAwait(continueOnCapturedContext: false)).Count == 0;
	}

	private static async Task<List<CreditRow>> LoadPendingAsync(string targetType, int targetId)
	{
		using MySqlCommand cmd = new MySqlCommand("SELECT `id`,`target_type`,`target_id`,`amount`,`require_funds`,`reason`,`attempts`,`success_effect_key`,`success_payload_json`,`reject_effect_key`,`reject_payload_json` FROM `economy_ledger` WHERE `status`='pending' AND `target_type`=@tt AND `target_id`=@ti ORDER BY `id` ASC LIMIT 64");
		cmd.Parameters.AddWithValue("@tt", targetType);
		cmd.Parameters.AddWithValue("@ti", targetId);
		using DataTable dataTable = await MySQL.QueryReadAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
		List<CreditRow> list = new List<CreditRow>();
		if (dataTable == null)
		{
			return list;
		}
		foreach (DataRow row in dataTable.Rows)
		{
			if (row != null)
			{
				list.Add(new CreditRow
				{
					Id = Convert.ToUInt64(row["id"]),
					TargetType = (row["target_type"]?.ToString() ?? ""),
					TargetId = Convert.ToInt32(row["target_id"]),
					Amount = Convert.ToInt64(row["amount"]),
					RequireFunds = (Convert.ToInt32(row["require_funds"]) != 0),
					Reason = (row["reason"]?.ToString() ?? ""),
					Attempts = Convert.ToInt32(row["attempts"]),
					SuccessAction = ReadAction(row, "success_effect_key", "success_payload_json"),
					RejectAction = ReadAction(row, "reject_effect_key", "reject_payload_json")
				});
			}
		}
		return list;
	}

	private static async Task<bool> ApplyCharacterCreditAsync(CreditRow credit)
	{
		int uuid = credit.TargetId;
		return await EconomyWriteCoordinator.RunAsync(new string[1] { EconomyWriteCoordinator.Character(uuid) }, async () =>
		{
			if (EconomyWipeBarrier.IsWalletBlocked(uuid))
			{
				return false;
			}
			MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
			bool result;
			await using (MySqlConnection connection = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase)))
			{
				await connection.OpenAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
				bool flag2;
				await using (MySqlTransaction tx = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
				{
					try
					{
						bool flag;
						if (await ClaimPendingInTx(connection, tx, credit).ConfigureAwait(continueOnCapturedContext: false) == ClaimResult.Skip)
						{
							await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
							long existingMoney;
							await using (MySqlCommand moneyCmd = new MySqlCommand("SELECT `money` FROM `characters` WHERE `uuid`=@u LIMIT 1", connection))
							{
								moneyCmd.Parameters.AddWithValue("@u", uuid);
								object obj = await moneyCmd.ExecuteScalarAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
								if (obj == null || obj == DBNull.Value)
								{
									flag = true;
									goto IL_0501;
								}
								existingMoney = Convert.ToInt64(obj);
							}
							EconomyRamProjection.SyncMoneyFromSqlHeld(uuid, existingMoney);
							flag2 = true;
						}
						else
						{
							long sessionId = EconomyRamProjection.CaptureSession(uuid);
							await Money.FlushMoneyHeldAsync(uuid).ConfigureAwait(continueOnCapturedContext: false);
							string commandText = (credit.RequireFunds ? "UPDATE `characters` SET `money`=`money`+@a WHERE `uuid`=@u AND `money`+@a>=0" : "UPDATE `characters` SET `money`=GREATEST(0, `money`+@a) WHERE `uuid`=@u");
							int affected;
							await using (MySqlCommand moneyCmd = new MySqlCommand(commandText, connection, tx))
							{
								moneyCmd.Parameters.AddWithValue("@a", credit.Amount);
								moneyCmd.Parameters.AddWithValue("@u", uuid);
								affected = await moneyCmd.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
							}
							if (affected == 0)
							{
								await MarkRejectedInTx(connection, tx, credit, credit.RequireFunds ? "insufficient cash or missing character" : "character not found").ConfigureAwait(continueOnCapturedContext: false);
								await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
								flag2 = true;
							}
							else
							{
								long sqlMoney;
								await using (MySqlCommand moneyCmd = new MySqlCommand("SELECT `money` FROM `characters` WHERE `uuid`=@u LIMIT 1", connection, tx))
								{
									moneyCmd.Parameters.AddWithValue("@u", uuid);
									object obj2 = await moneyCmd.ExecuteScalarAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
									if (obj2 == null || obj2 == DBNull.Value)
									{
										await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
										await NoteFailureAsync(credit.Id, "character money missing after update").ConfigureAwait(continueOnCapturedContext: false);
										flag = false;
										goto IL_0b33;
									}
									sqlMoney = Convert.ToInt64(obj2);
								}
								if (!(await TreasuryBalance.TryApplyInTx(connection, tx, credit.SuccessAction).ConfigureAwait(continueOnCapturedContext: false)))
								{
									await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
									await NoteFailureAsync(credit.Id, "treasury balance not stored").ConfigureAwait(continueOnCapturedContext: false);
									flag2 = false;
								}
								else
								{
									await MarkAppliedInTx(connection, tx, credit).ConfigureAwait(continueOnCapturedContext: false);
									await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
									if (!EconomyRamProjection.SyncMoneyFromSqlHeld(uuid, sqlMoney) && sessionId > 0)
									{
										long num = EconomyRamProjection.CaptureSession(uuid);
										if (num > 0 && num != sessionId)
										{
											EconomyIntegrityDiagnostics.AlertImpossible("ledger_character_generation_mismatch", $"credit={credit.Id} uuid={uuid} expectedSession={sessionId} liveSession={num}");
										}
									}
									flag2 = true;
								}
							}
						}
						goto end_IL_0279;
						IL_0501:
						flag2 = flag;
						goto end_IL_0279;
						IL_0b33:
						flag2 = flag;
						end_IL_0279:;
					}
					catch (Exception ex)
					{
						try
						{
							await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
						}
						catch
						{
						}
						await NoteFailureAsync(credit.Id, ex.Message).ConfigureAwait(continueOnCapturedContext: false);
						Log.Write($"ApplyCharacterCreditAsync credit={credit.Id} uuid={uuid}: {ex}");
						flag2 = false;
					}
				}
				result = flag2;
			}
			return result;
		}).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static async Task<bool> ApplyBankCreditAsync(CreditRow credit)
	{
		int bankId = credit.TargetId;
		NeptuneEvo.MoneySystem.Bank.EnsureAccountLoaded(bankId);
		if (!NeptuneEvo.MoneySystem.Bank.AccountExists(bankId))
		{
			await NoteFailureAsync(credit.Id, $"bank account {bankId} not loaded").ConfigureAwait(continueOnCapturedContext: false);
			if (credit.Attempts + 1 < 20)
			{
				return false;
			}
			return await OrphanAsync(credit, $"bank account {bankId} missing").ConfigureAwait(continueOnCapturedContext: false);
		}
		if (credit.Amount < 0 && Admin.IsServerStoping)
		{
			return false;
		}
		return await EconomyWriteCoordinator.RunAsync(new string[1] { EconomyWriteCoordinator.Bank(bankId) }, async () =>
		{
			MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
			bool result;
			await using (MySqlConnection connection = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase)))
			{
				await connection.OpenAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
				bool flag2;
				await using (MySqlTransaction tx = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
				{
					try
					{
						bool flag;
						if (await ClaimPendingInTx(connection, tx, credit).ConfigureAwait(continueOnCapturedContext: false) == ClaimResult.Skip)
						{
							await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
							long existingBalance;
							await using (MySqlCommand balCmd = new MySqlCommand("SELECT `balance` FROM `money` WHERE `id`=@id LIMIT 1", connection))
							{
								balCmd.Parameters.AddWithValue("@id", bankId);
								object obj = await balCmd.ExecuteScalarAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
								if (obj == null || obj == DBNull.Value)
								{
									flag = true;
									goto IL_04d5;
								}
								existingBalance = Convert.ToInt64(obj);
							}
							ExtPlayer onlinePlayerByBankId = NeptuneEvo.MoneySystem.Bank.GetOnlinePlayerByBankId(bankId);
							NeptuneEvo.MoneySystem.Bank.SyncBalanceFromSqlHeld(bankId, existingBalance, onlinePlayerByBankId);
							flag2 = true;
						}
						else
						{
							await using (ServerBD db = ServerDb.OpenMain())
							{
								await NeptuneEvo.MoneySystem.Bank.SaveHeldAsync(db, bankId).ConfigureAwait(continueOnCapturedContext: false);
							}
							string commandText = (credit.RequireFunds ? "UPDATE `money` SET `balance`=`balance`+@a WHERE `id`=@id AND `balance`+@a>=0" : "UPDATE `money` SET `balance`=GREATEST(0, `balance`+@a) WHERE `id`=@id");
							int affected;
							await using (MySqlCommand balCmd = new MySqlCommand(commandText, connection, tx))
							{
								balCmd.Parameters.AddWithValue("@a", credit.Amount);
								balCmd.Parameters.AddWithValue("@id", bankId);
								affected = await balCmd.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
							}
							if (affected == 0)
							{
								await MarkRejectedInTx(connection, tx, credit, credit.RequireFunds ? "insufficient balance or missing account" : "bank account not found").ConfigureAwait(continueOnCapturedContext: false);
								await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
								flag2 = true;
							}
							else
							{
								long sqlBalance;
								await using (MySqlCommand balCmd = new MySqlCommand("SELECT `balance` FROM `money` WHERE `id`=@id LIMIT 1", connection, tx))
								{
									balCmd.Parameters.AddWithValue("@id", bankId);
									object obj2 = await balCmd.ExecuteScalarAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
									if (obj2 == null || obj2 == DBNull.Value)
									{
										await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
										await NoteFailureAsync(credit.Id, "bank balance missing after update").ConfigureAwait(continueOnCapturedContext: false);
										flag = false;
										goto IL_0bd8;
									}
									sqlBalance = Convert.ToInt64(obj2);
								}
								await MarkAppliedInTx(connection, tx, credit).ConfigureAwait(continueOnCapturedContext: false);
								await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
								ExtPlayer onlinePlayerByBankId2 = NeptuneEvo.MoneySystem.Bank.GetOnlinePlayerByBankId(bankId);
								NeptuneEvo.MoneySystem.Bank.SyncBalanceFromSqlHeld(bankId, sqlBalance, onlinePlayerByBankId2);
								flag2 = true;
							}
						}
						goto end_IL_024d;
						IL_04d5:
						flag2 = flag;
						goto end_IL_024d;
						IL_0bd8:
						flag2 = flag;
						end_IL_024d:;
					}
					catch (Exception ex)
					{
						try
						{
							await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
						}
						catch
						{
						}
						await NoteFailureAsync(credit.Id, ex.Message).ConfigureAwait(continueOnCapturedContext: false);
						Log.Write($"ApplyBankCreditAsync credit={credit.Id} bank={bankId}: {ex}");
						flag2 = false;
					}
				}
				result = flag2;
			}
			return result;
		}).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static async Task<bool> FinishClaimOrAbortAsync(MySqlConnection connection, MySqlTransaction tx, ClaimResult claim)
	{
		if (claim == ClaimResult.Claimed)
		{
			return true;
		}
		await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
		return false;
	}

	private static async Task<bool> RejectAsync(CreditRow credit, string reason)
	{
		string text = ((credit.TargetType == "character") ? EconomyWriteCoordinator.Character(credit.TargetId) : EconomyWriteCoordinator.Bank(credit.TargetId));
		return await EconomyWriteCoordinator.RunAsync(new string[1] { text }, async () =>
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
						ClaimResult claim = await ClaimPendingInTx(connection, tx, credit).ConfigureAwait(continueOnCapturedContext: false);
						if (!(await FinishClaimOrAbortAsync(connection, tx, claim).ConfigureAwait(continueOnCapturedContext: false)))
						{
							flag = claim != ClaimResult.Skip;
						}
						else
						{
							await MarkRejectedInTx(connection, tx, credit, reason).ConfigureAwait(continueOnCapturedContext: false);
							await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
							flag = true;
						}
					}
					catch (Exception ex)
					{
						try
						{
							await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
						}
						catch
						{
						}
						await NoteFailureAsync(credit.Id, ex.Message).ConfigureAwait(continueOnCapturedContext: false);
						Log.Write($"RejectAsync credit={credit.Id} target={credit.TargetId}: {ex}");
						flag = false;
					}
				}
				result = flag;
			}
			return result;
		}).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static async Task<bool> OrphanAsync(CreditRow credit, string reason)
	{
		string text = ((credit.TargetType == "character") ? EconomyWriteCoordinator.Character(credit.TargetId) : EconomyWriteCoordinator.Bank(credit.TargetId));
		return await EconomyWriteCoordinator.RunAsync(new string[1] { text }, async () =>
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
						ClaimResult claim = await ClaimPendingInTx(connection, tx, credit).ConfigureAwait(continueOnCapturedContext: false);
						if (!(await FinishClaimOrAbortAsync(connection, tx, claim).ConfigureAwait(continueOnCapturedContext: false)))
						{
							flag = claim != ClaimResult.Skip;
						}
						else
						{
							await using (MySqlCommand cmd = new MySqlCommand("UPDATE `economy_ledger` SET `status`='orphaned', `applied_at`=@now, `last_error`=@e WHERE `id`=@id", connection, tx))
							{
								cmd.Parameters.AddWithValue("@now", ServerTime.NowMsk);
								cmd.Parameters.AddWithValue("@e", Truncate(reason) ?? "");
								cmd.Parameters.AddWithValue("@id", credit.Id);
								await cmd.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
							}
							await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
							AlertOrphaned(credit, reason);
							flag = true;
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
						Log.Write($"OrphanAsync credit={credit.Id} target={credit.TargetId}: {arg}");
						flag = false;
					}
				}
				result = flag;
			}
			return result;
		}).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static void AlertOrphaned(CreditRow credit, string reason)
	{
		string text = $"credit #{credit.Id} orphaned {credit.TargetType}:{credit.TargetId} " + $"amount={credit.Amount} reason={credit.Reason} ({reason})";
		Log.Write(text, nLog.Type.Error);
		Main.SendDiscordAlert("[EconomyLedger] " + text);
		try
		{
			Trigger.SendToAdmins(1, "!{#FF0000}[A][EC] " + text, 0);
		}
		catch (Exception ex)
		{
			Log.Write($"AlertOrphaned credit={credit.Id}: {ex.Message}");
		}
	}

	private static async Task<ClaimResult> ClaimPendingInTx(MySqlConnection conn, MySqlTransaction tx, CreditRow credit)
	{
		ClaimResult result;
		await using (MySqlCommand cmd = new MySqlCommand("SELECT `status`,`target_type`,`target_id` FROM `economy_ledger` WHERE `id`=@id FOR UPDATE", conn, tx))
		{
			cmd.Parameters.AddWithValue("@id", credit.Id);
			ClaimResult claimResult;
			await using (MySqlDataReader reader = await cmd.ExecuteReaderAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
			{
				if (!(await reader.ReadAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false)))
				{
					claimResult = ClaimResult.Skip;
				}
				else if (reader.GetString(0) != "pending")
				{
					claimResult = ClaimResult.Skip;
				}
				else
				{
					credit.TargetType = reader.GetString(1);
					credit.TargetId = reader.GetInt32(2);
					claimResult = ClaimResult.Claimed;
				}
			}
			result = claimResult;
		}
		return result;
	}

	private static async Task MarkAppliedInTx(MySqlConnection conn, MySqlTransaction tx, CreditRow credit)
	{
		await using (MySqlCommand cmd = new MySqlCommand("UPDATE `economy_ledger` SET `status`='applied', `applied_at`=@now, `last_error`=NULL WHERE `id`=@id", conn, tx))
		{
			cmd.Parameters.AddWithValue("@now", ServerTime.NowMsk);
			cmd.Parameters.AddWithValue("@id", credit.Id);
			await cmd.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
		}
		await EnqueueOutcomeAction(conn, tx, credit, credit.SuccessAction).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static async Task MarkRejectedInTx(MySqlConnection conn, MySqlTransaction tx, CreditRow credit, string reason)
	{
		await using (MySqlCommand cmd = new MySqlCommand("UPDATE `economy_ledger` SET `status`='rejected', `applied_at`=@now, `last_error`=@e WHERE `id`=@id", conn, tx))
		{
			cmd.Parameters.AddWithValue("@now", ServerTime.NowMsk);
			cmd.Parameters.AddWithValue("@e", Truncate(reason) ?? "");
			cmd.Parameters.AddWithValue("@id", credit.Id);
			await cmd.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
		}
		await EnqueueOutcomeAction(conn, tx, credit, credit.RejectAction).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static Task EnqueueOutcomeAction(MySqlConnection conn, MySqlTransaction tx, CreditRow credit, EconomyOutboxAction? action)
	{
		if (action == null || string.IsNullOrEmpty(action.ActionKey) || TreasuryBalance.IsInline(action))
		{
			return Task.CompletedTask;
		}
		return EconomyEffects.EnqueueInTransaction(conn, tx, 0uL, "credit_outcome", action.ActionKey, action.PayloadJson);
	}

	private static async Task NoteFailureAsync(ulong creditId, string? error)
	{
		try
		{
			using MySqlCommand cmd = new MySqlCommand("UPDATE `economy_ledger` SET `attempts`=`attempts`+1, `last_error`=@e WHERE `id`=@id AND `status`='pending'");
			cmd.Parameters.AddWithValue("@e", Truncate(error) ?? "");
			cmd.Parameters.AddWithValue("@id", creditId);
			await MySQL.QueryAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (Exception ex)
		{
			Log.Write($"NoteFailureAsync credit={creditId}: {ex.Message}");
		}
	}

	private static string? Truncate64(string? value)
	{
		if (string.IsNullOrEmpty(value))
		{
			return value;
		}
		if (value.Length > 64)
		{
			return value.Substring(0, 64);
		}
		return value;
	}

	private static string? Truncate(string? value)
	{
		if (string.IsNullOrEmpty(value))
		{
			return value;
		}
		if (value.Length > 512)
		{
			return value.Substring(0, 512);
		}
		return value;
	}

	private static EconomyOutboxAction? ReadAction(DataRow row, string keyColumn, string payloadColumn)
	{
		string text = ((row[keyColumn] == DBNull.Value) ? null : row[keyColumn]?.ToString());
		if (string.IsNullOrEmpty(text))
		{
			return null;
		}
		return new EconomyOutboxAction
		{
			ActionKey = text,
			PayloadJson = ((row[payloadColumn] == DBNull.Value) ? null : row[payloadColumn]?.ToString())
		};
	}
}
