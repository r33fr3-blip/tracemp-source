using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using MySqlConnector;
using NeptuneEvo.Utils;
using Redage.SDK;

namespace NeptuneEvo.Core;

public static class EconomyEffects
{
	public const string StatusPending = "pending";

	public const string StatusRunning = "running";

	public const string StatusApplied = "applied";

	public const string StatusCompleted = "applied";

	public const string StatusFailed = "failed";

	public const string StatusDead = "dead";

	private const int MaxAttempts = 20;

	private const int LeaseSeconds = 60;

	private static readonly nLog Log = new nLog("Core.EconomyEffects");

	private static readonly ConcurrentDictionary<string, Func<string, string?, Task<string?>>> Handlers = new ConcurrentDictionary<string, Func<string, string, Task<string>>>(StringComparer.Ordinal);

	private static readonly string ProcessOwner = $"ne:{Process.GetCurrentProcess().Id}:{Guid.NewGuid():N}";

	private static int _started;

	private static int _draining;

	private static readonly SemaphoreSlim DispatchSlots = new SemaphoreSlim(4, 4);

	private static readonly AsyncKeyedGate DispatchGates = new AsyncKeyedGate();

	private static readonly AsyncLocal<string?> AttemptOwner = new AsyncLocal<string>();

	private static string CurrentOwner => AttemptOwner.Value ?? ProcessOwner;

	public static void Register(string actionPrefix, Func<string?, Task> handler)
	{
		if (!string.IsNullOrEmpty(actionPrefix) && handler != null)
		{
			Handlers[actionPrefix] = async (string _, string? payload) =>
			{
				await handler(payload).ConfigureAwait(continueOnCapturedContext: false);
				return (string?)null;
			};
		}
	}

	public static void Register(string actionPrefix, Func<string, string?, Task> handler)
	{
		if (!string.IsNullOrEmpty(actionPrefix) && handler != null)
		{
			Handlers[actionPrefix] = async (string actionKey, string? payload) =>
			{
				await handler(actionKey, payload).ConfigureAwait(continueOnCapturedContext: false);
				return (string?)null;
			};
		}
	}

	public static void RegisterDeferred(string actionPrefix, Func<string?, Task<string?>> handler)
	{
		if (!string.IsNullOrEmpty(actionPrefix) && handler != null)
		{
			Handlers[actionPrefix] = (string _, string? payload) => handler(payload);
		}
	}

	public static void Start()
	{
		if (Interlocked.Exchange(ref _started, 1) != 0)
		{
			return;
		}
		try
		{
			ResetExpiredRunningOnBootAsync().ConfigureAwait(continueOnCapturedContext: false).GetAwaiter().GetResult();
		}
		catch (Exception arg)
		{
			Log.Write($"ResetExpiredRunningOnBootAsync: {arg}");
		}
		Timers.Start("economyEffects", 2000, () =>
		{
			if (!Admin.IsServerStoping && !WorldBootGate.ShouldPauseBackgroundWorkers && Trigger.SetBulkTask(async (CancellationToken ct) =>
			{
				if (Interlocked.CompareExchange(ref _draining, 1, 0) != 0)
				{
					return;
				}
				try
				{
					await DrainOnceAsync().ConfigureAwait(continueOnCapturedContext: false);
				}
				catch (Exception arg2)
				{
					Log.Write($"DrainOnceAsync Exception: {arg2}");
				}
				finally
				{
					Interlocked.Exchange(ref _draining, 0);
				}
			}, "economy_effects_drain", default, 60000, TaskQueueWorkPolicy.SingleFlightJoin, "Start", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\EconomyEffects.cs", 80) != TaskQueueAdmitResult.Accepted)
			{
				Log.Write("EconomyEffects admit rejected");
			}
		});
	}

	private static async Task ResetExpiredRunningOnBootAsync()
	{
		using MySqlCommand cmd = new MySqlCommand("UPDATE `economy_effects` SET `status`='pending', `lease_owner`=NULL, `lease_until`=NULL WHERE `status`='running' AND (`lease_until` IS NULL OR `lease_until`<=@now)");
		cmd.Parameters.AddWithValue("@now", ServerTime.NowMsk);
		int num = await MySQL.ExecuteAsync(cmd, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
		if (num > 0)
		{
			Log.Write($"effects boot reset running→pending count={num}");
		}
	}

	public static async Task FlushForShutdownAsync(TimeSpan budget)
	{
		Stopwatch sw = Stopwatch.StartNew();
		while (sw.Elapsed < budget && await HasDueEffectsAsync().ConfigureAwait(continueOnCapturedContext: false))
		{
			if (Interlocked.CompareExchange(ref _draining, 1, 0) != 0)
			{
				await Task.Delay(25).ConfigureAwait(continueOnCapturedContext: false);
				continue;
			}
			try
			{
				await DrainOnceAsync().ConfigureAwait(continueOnCapturedContext: false);
			}
			finally
			{
				Interlocked.Exchange(ref _draining, 0);
			}
		}
		bool stillDue = await HasDueEffectsAsync().ConfigureAwait(continueOnCapturedContext: false);
		if (DispatchSlots.CurrentCount == 4)
		{
			await ReleaseOurRunningAsync().ConfigureAwait(continueOnCapturedContext: false);
		}
		if (stillDue)
		{
			throw new TimeoutException($"shutdown economy effects drain incomplete elapsed={sw.ElapsedMilliseconds}ms");
		}
	}

	private static async Task<bool> HasDueEffectsAsync()
	{
		DateTime nowMsk = ServerTime.NowMsk;
		using MySqlCommand cmd = new MySqlCommand("SELECT 1 FROM `economy_effects` WHERE (  (`status`='pending' AND (`next_attempt_at` IS NULL OR `next_attempt_at`<=@now))  OR (`status`='failed' AND `next_attempt_at` IS NOT NULL AND `next_attempt_at`<=@now)  OR (`status`='running' AND (`lease_until` IS NULL OR `lease_until`<=@now))) LIMIT 1");
		cmd.Parameters.AddWithValue("@now", nowMsk);
		using DataTable dataTable = await MySQL.ReadAsync(cmd, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
		return dataTable.Rows.Count > 0;
	}

	private static async Task ReleaseOurRunningAsync()
	{
		int held = 0;
		try
		{
			for (; held < 4; held++)
			{
				if (!DispatchSlots.Wait(0))
				{
					break;
				}
			}
			if (held != 4)
			{
				return;
			}
			using MySqlCommand cmd = new MySqlCommand("UPDATE `economy_effects` SET `status`='pending', `lease_owner`=NULL, `lease_until`=NULL WHERE `status`='running' AND `lease_owner` LIKE @owner");
			cmd.Parameters.AddWithValue("@owner", ProcessOwner + ":%");
			int num = await MySQL.ExecuteAsync(cmd, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			if (num > 0)
			{
				Log.Write($"effects shutdown release running→pending count={num}");
			}
		}
		finally
		{
			if (held > 0)
			{
				DispatchSlots.Release(held);
			}
		}
	}

	public static async Task DispatchCommittedSafeAsync(string effectKey)
	{
		try
		{
			await DispatchCommittedByEffectKeyAsync(effectKey).ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (Exception ex)
		{
			Log.Write("DispatchCommittedSafeAsync effect=" + effectKey + ": " + ex.Message);
		}
	}

	public static async Task<long> CountUnfinishedByEffectKeyAsync(string effectKey)
	{
		if (string.IsNullOrWhiteSpace(effectKey))
		{
			return 0L;
		}
		using MySqlCommand cmd = new MySqlCommand("SELECT COUNT(*) FROM `economy_effects` WHERE (`effect_key`=@ek OR `asset_ref`=@ek) AND `status` NOT IN ('applied')");
		cmd.Parameters.AddWithValue("@ek", effectKey);
		using DataTable dataTable = await MySQL.ReadAsync(cmd, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
		if (dataTable.Rows.Count != 1)
		{
			throw new InvalidOperationException("Outbox count result is missing");
		}
		return Convert.ToInt64(dataTable.Rows[0][0]);
	}

	public static async Task DispatchCommittedByEffectKeyAsync(string effectKey)
	{
		if (string.IsNullOrWhiteSpace(effectKey))
		{
			return;
		}
		using MySqlCommand select = new MySqlCommand("SELECT `id`,`effect_key`,`payload_json`,`status`,`attempts` FROM `economy_effects` WHERE `effect_key`=@ek OR `asset_ref`=@ek ORDER BY `id` ASC");
		select.Parameters.AddWithValue("@ek", effectKey);
		using DataTable rows = await MySQL.ReadAsync(select, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
		if (rows.Rows.Count == 0)
		{
			return;
		}
		foreach (DataRow row in rows.Rows)
		{
			if (row != null)
			{
				await ProcessRowAsync(row).ConfigureAwait(continueOnCapturedContext: false);
			}
		}
	}

	public static async Task EnqueueInTransaction(MySqlConnection conn, MySqlTransaction tx, ulong opId, string effectType, string effectKey, string? payloadJson, string? assetRef = null)
	{
		if (string.IsNullOrEmpty(effectKey))
		{
			throw new ArgumentException("effectKey required", "effectKey");
		}
		await using (MySqlCommand insert = new MySqlCommand("INSERT IGNORE INTO `economy_effects` (`op_id`,`effect_type`,`effect_key`,`payload_hash`,`payload_json`,`asset_ref`,`status`,`attempts`,`lease_owner`,`lease_until`,`next_attempt_at`,`created_at`) VALUES (@op,@et,@ek,'',@p,@ar,'pending',0,NULL,NULL,@now,@now)", conn, tx))
		{
			insert.Parameters.AddWithValue("@op", opId);
			insert.Parameters.AddWithValue("@et", effectType ?? "");
			insert.Parameters.AddWithValue("@ek", effectKey);
			insert.Parameters.AddWithValue("@p", ((object)payloadJson) ?? ((object)DBNull.Value));
			insert.Parameters.AddWithValue("@ar", ((object)assetRef) ?? ((object)DBNull.Value));
			insert.Parameters.AddWithValue("@now", ServerTime.NowMsk);
			if (await insert.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false) == 1)
			{
				return;
			}
		}
		await using MySqlCommand select = new MySqlCommand("SELECT `payload_json`,`status` FROM `economy_effects` WHERE `effect_key`=@ek LIMIT 1", conn, tx);
		select.Parameters.AddWithValue("@ek", effectKey);
		string existingPayload = null;
		string existingStatus = null;
		await using (MySqlDataReader reader = await select.ExecuteReaderAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
		{
			if (await reader.ReadAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
			{
				existingPayload = (reader.IsDBNull(0) ? null : reader.GetString(0));
				existingStatus = (reader.IsDBNull(1) ? null : reader.GetString(1));
			}
		}
		if (!string.Equals(existingPayload ?? "", payloadJson ?? "", StringComparison.Ordinal))
		{
			if (string.Equals(existingStatus, "applied", StringComparison.OrdinalIgnoreCase))
			{
				EconomyIntegrityDiagnostics.AlertImpossible("effects.payload_mismatch", "effect=" + effectKey);
				throw new InvalidOperationException("effect_key payload mismatch: " + effectKey);
			}
			await using MySqlCommand update = new MySqlCommand("UPDATE `economy_effects` SET `payload_json`=@p, `payload_hash`='', `next_attempt_at`=@now WHERE `effect_key`=@ek AND `status` <> 'applied'", conn, tx);
			update.Parameters.AddWithValue("@p", ((object)payloadJson) ?? ((object)DBNull.Value));
			update.Parameters.AddWithValue("@ek", effectKey);
			update.Parameters.AddWithValue("@now", ServerTime.NowMsk);
			await update.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
		}
	}

	public static Task EnqueueInTransaction(MySqlConnection conn, MySqlTransaction tx, string effectScope, string effectKey, string actionKey, string? payloadJson)
	{
		return EnqueueInTransaction(conn, tx, 0uL, effectScope ?? "legacy", actionKey, payloadJson, effectKey);
	}

	private static async Task DrainOnceAsync()
	{
		DateTime nowMsk = ServerTime.NowMsk;
		using MySqlCommand claim = new MySqlCommand("SELECT `id`,`effect_key`,`payload_json`,`attempts` FROM `economy_effects` WHERE (  (`status`='pending' AND (`next_attempt_at` IS NULL OR `next_attempt_at`<=@now))  OR (`status`='failed' AND `next_attempt_at` IS NOT NULL AND `next_attempt_at`<=@now)  OR (`status`='running' AND (`lease_until` IS NULL OR `lease_until`<=@now))) ORDER BY `id` ASC LIMIT 32");
		claim.Parameters.AddWithValue("@now", nowMsk);
		using DataTable rows = await MySQL.ReadAsync(claim, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
		if (rows.Rows.Count == 0)
		{
			return;
		}
		List<Task> list = new List<Task>();
		foreach (DataRow row in rows.Rows)
		{
			if (row != null)
			{
				list.Add(ProcessRowAsync(row));
			}
		}
		await Task.WhenAll(list).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static async Task<(string ActionKey, string? Payload, uint Attempts, bool Reclaimed)?> ClaimAsync(ulong id, string owner, string connectionString, CancellationToken cancellationToken)
	{
		using CancellationTokenSource budget = SqlExecutionScope.CreateBudget(cancellationToken);
		(string ActionKey, string? Payload, uint Attempts, bool Reclaimed)? result;
		await using (MySqlConnection connection = new MySqlConnection(connectionString))
		{
			await connection.OpenAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
			(string ActionKey, string? Payload, uint Attempts, bool Reclaimed)? tuple2;
			await using (MySqlTransaction transaction = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, budget.Token).ConfigureAwait(continueOnCapturedContext: false))
			{
				await SqlTransactionTables.RequireInnoDbAsync(connection, transaction, budget.Token, "economy_effects").ConfigureAwait(continueOnCapturedContext: false);
				string priorStatus;
				await using (MySqlCommand prior = new MySqlCommand("SELECT `status` FROM `economy_effects` WHERE `id`=@id FOR UPDATE", connection, transaction))
				{
					prior.Parameters.AddWithValue("@id", id);
					priorStatus = Convert.ToString(await prior.ExecuteScalarAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false));
				}
				DateTime nowMsk = ServerTime.NowMsk;
				(string ActionKey, string? Payload, uint Attempts, bool Reclaimed)? tuple;
				await using (MySqlCommand prior = new MySqlCommand("UPDATE `economy_effects` SET `status`='running',`attempts`=`attempts`+1,`lease_owner`=@owner,`lease_until`=@lease WHERE `id`=@id AND ((`status`='pending' AND (`next_attempt_at` IS NULL OR `next_attempt_at`<=@now)) OR (`status`='failed' AND `next_attempt_at` IS NOT NULL AND `next_attempt_at`<=@now) OR (`status`='running' AND (`lease_until` IS NULL OR `lease_until`<=@now)))", connection, transaction))
				{
					prior.Parameters.AddWithValue("@id", id);
					prior.Parameters.AddWithValue("@owner", owner);
					prior.Parameters.AddWithValue("@lease", nowMsk.AddSeconds(60.0));
					prior.Parameters.AddWithValue("@now", nowMsk);
					if (await prior.ExecuteNonQueryAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false) != 1)
					{
						tuple = null;
						goto IL_05d2;
					}
				}
				(string ActionKey, string? Payload, uint Attempts, bool Reclaimed) claimed;
				await using (MySqlCommand prior = new MySqlCommand("SELECT `effect_key`,`payload_json`,`attempts` FROM `economy_effects` WHERE `id`=@id AND `lease_owner`=@owner AND `status`='running'", connection, transaction))
				{
					prior.Parameters.AddWithValue("@id", id);
					prior.Parameters.AddWithValue("@owner", owner);
					await using MySqlDataReader reader = await prior.ExecuteReaderAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
					if (!(await reader.ReadAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false)))
					{
						throw new InvalidOperationException("Outbox claim is missing");
					}
					claimed = (ActionKey: reader.GetString(0), Payload: reader.IsDBNull(1) ? null : reader.GetString(1), Attempts: reader.GetUInt32(2), Reclaimed: priorStatus == "running");
				}
				budget.Token.ThrowIfCancellationRequested();
				await transaction.CommitAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
				tuple2 = claimed;
				goto end_IL_01c9;
				IL_05d2:
				tuple2 = tuple;
				end_IL_01c9:;
			}
			result = tuple2;
		}
		return result;
	}

	private static async Task ProcessRowAsync(DataRow row)
	{
		string idKey = Convert.ToString(row["id"]) ?? "";
		await DispatchSlots.WaitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
		try
		{
			using IDisposable gate = await DispatchGates.TryAcquireAsync(idKey, 30000, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			if (gate == null)
			{
				return;
			}
			AttemptOwner.Value = ProcessOwner + ":" + Guid.NewGuid().ToString("N");
			if (row == null)
			{
				return;
			}
			ulong id = Convert.ToUInt64(row["id"]);
			(string, string, uint, bool)? tuple = await ClaimAsync(id, CurrentOwner, MySQL.GetMainConnectionString(), SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			if (!tuple.HasValue)
			{
				return;
			}
			(string, string, uint, bool) value = tuple.Value;
			var (actionKey, payload, attempts, _) = value;
			if (value.Item4)
			{
				Log.Write($"[effects_lease_reclaimed] id={id} action={actionKey}");
			}
			try
			{
				var (flag, text) = await RunOwnedAsync(id, () => DispatchAsync(actionKey, payload)).ConfigureAwait(continueOnCapturedContext: false);
				if (!flag)
				{
					Log.Write($"effect id={id} lost lease during handler; skip completion", nLog.Type.Warn);
					EconomyIntegrityDiagnostics.AlertImpossible("effects_lost_lease_before_commit", $"outbox={id}");
					return;
				}
				using CancellationTokenSource completionBudget = new CancellationTokenSource(10000);
				using (SqlExecutionScope.Enter(completionBudget.Token))
				{
					if (text != null)
					{
						await new EconomyEffectDeferralStore(MySQL.GetMainConnectionString).DeferAsync(id, CurrentOwner, text, ServerTime.NowMsk.AddSeconds(30.0), completionBudget.Token).ConfigureAwait(continueOnCapturedContext: false);
						return;
					}
					using MySqlCommand done = new MySqlCommand("UPDATE `economy_effects` SET `status`='applied', `applied_at`=@now, `last_error`=NULL, `lease_owner`=NULL, `lease_until`=NULL WHERE `id`=@id AND `lease_owner`=@owner AND `status`='running'");
					done.Parameters.AddWithValue("@now", ServerTime.NowMsk);
					done.Parameters.AddWithValue("@id", id);
					done.Parameters.AddWithValue("@owner", CurrentOwner);
					if (await MySQL.ExecuteAsync(done, completionBudget.Token).ConfigureAwait(continueOnCapturedContext: false) != 1)
					{
						Log.Write($"effect id={id} completed without lease ownership", nLog.Type.Warn);
						EconomyIntegrityDiagnostics.AlertImpossible("effects_lost_lease_before_commit", $"outbox={id}");
					}
				}
			}
			catch (Exception ex) when (ex is EconomyEffectDeferredException || (ex is OperationCanceledException && Admin.LifetimeToken.IsCancellationRequested))
			{
				using CancellationTokenSource completionBudget = new CancellationTokenSource(10000);
				using (SqlExecutionScope.Enter(completionBudget.Token))
				{
					await new EconomyEffectDeferralStore(MySQL.GetMainConnectionString).DeferAsync(id, CurrentOwner, ex.Message, ServerTime.NowMsk.AddSeconds(30.0), completionBudget.Token).ConfigureAwait(continueOnCapturedContext: false);
				}
			}
			catch (Exception ex2)
			{
				using CancellationTokenSource completionBudget = new CancellationTokenSource(10000);
				using (SqlExecutionScope.Enter(completionBudget.Token))
				{
					if (!(await StillOwnsAsync(id).ConfigureAwait(continueOnCapturedContext: false)))
					{
						Log.Write($"effect id={id} lost lease after error; skip fail: {ex2.Message}", nLog.Type.Warn);
						return;
					}
					if (attempts >= 20)
					{
						using MySqlCommand dead = new MySqlCommand("UPDATE `economy_effects` SET `status`='dead', `next_attempt_at`=NULL, `last_error`=@err, `lease_owner`=NULL, `lease_until`=NULL WHERE `id`=@id AND `lease_owner`=@owner AND `status`='running'");
						dead.Parameters.AddWithValue("@err", Truncate(ex2.Message) ?? "");
						dead.Parameters.AddWithValue("@id", id);
						dead.Parameters.AddWithValue("@owner", CurrentOwner);
						if (await MySQL.ExecuteAsync(dead, completionBudget.Token).ConfigureAwait(continueOnCapturedContext: false) == 1)
						{
							AlertDead(id, actionKey, ex2.Message);
							EconomyIntegrityDiagnostics.AlertImpossible("effects_dead", $"id={id} action={actionKey}");
						}
						return;
					}
					DateTime dateTime = ServerTime.NowMsk.AddSeconds(Math.Min(300.0, 5.0 * Math.Pow(2.0, Math.Min(attempts - 1, 6u))));
					using MySqlCommand done = new MySqlCommand("UPDATE `economy_effects` SET `status`='failed', `next_attempt_at`=@next, `last_error`=@err, `lease_owner`=NULL, `lease_until`=NULL WHERE `id`=@id AND `lease_owner`=@owner AND `status`='running'");
					done.Parameters.AddWithValue("@next", dateTime);
					done.Parameters.AddWithValue("@err", Truncate(ex2.Message) ?? "");
					done.Parameters.AddWithValue("@id", id);
					done.Parameters.AddWithValue("@owner", CurrentOwner);
					await MySQL.ExecuteAsync(done, completionBudget.Token).ConfigureAwait(continueOnCapturedContext: false);
					Log.Write($"effect id={id} action={actionKey}: {ex2.Message}");
				}
			}
		}
		finally
		{
			AttemptOwner.Value = null;
			DispatchSlots.Release();
		}
	}

	private static void AlertDead(ulong id, string actionKey, string error)
	{
		string text = $"effect #{id} dead action={actionKey} after {20} attempts: {error}";
		Log.Write(text, nLog.Type.Error);
		Main.SendDiscordAlert("[EconomyEffects] " + text);
		try
		{
			Trigger.SendToAdmins(1, "!{#FF0000}[A][EO] " + text, 0);
		}
		catch (Exception ex)
		{
			Log.Write($"AlertDead id={id}: {ex.Message}");
		}
	}

	private static async Task<string?> DispatchAsync(string actionKey, string? payload)
	{
		Func<string, string, Task<string>> func = null;
		int num = -1;
		foreach (KeyValuePair<string, Func<string, string, Task<string>>> handler in Handlers)
		{
			if (actionKey.StartsWith(handler.Key, StringComparison.Ordinal) && handler.Key.Length > num)
			{
				func = handler.Value;
				num = handler.Key.Length;
			}
		}
		if (func == null)
		{
			throw new InvalidOperationException("No effects handler for effect_key=" + actionKey);
		}
		return await func(actionKey, payload).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static async Task<(bool Owned, string? DeferredReason)> RunOwnedAsync(ulong id, Func<Task<string?>> work)
	{
		using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(Admin.LifetimeToken, SqlExecutionScope.CurrentToken);
		timeout.CancelAfter(TimeSpan.FromSeconds(120.0));
		Task<string?> task;
		using (SqlExecutionScope.Enter(timeout.Token))
		{
			task = work();
		}
		bool owns = true;
		while (!task.IsCompleted && await Task.WhenAny(new Task[2]
		{
			task,
			Task.Delay(TimeSpan.FromSeconds(20.0))
		}).ConfigureAwait(continueOnCapturedContext: false) != task)
		{
			using CancellationTokenSource maintenance = CancellationTokenSource.CreateLinkedTokenSource(new CancellationToken[1] { Admin.LifetimeToken });
			maintenance.CancelAfter(10000);
			using (SqlExecutionScope.Enter(maintenance.Token))
			{
				_ = 1;
				try
				{
					bool flag = owns;
					owns = flag & await TryRenewLeaseAsync(id).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch (Exception ex)
				{
					Log.Write($"Lease renewal id={id}: {ex.GetType().Name}", nLog.Type.Warn);
					timeout.Cancel();
					owns = false;
				}
				if (!owns)
				{
					timeout.Cancel();
				}
			}
		}
		return (Owned: owns, DeferredReason: await task.ConfigureAwait(continueOnCapturedContext: false));
	}

	private static async Task<bool> TryRenewLeaseAsync(ulong id)
	{
		using MySqlCommand cmd = new MySqlCommand("UPDATE `economy_effects` SET `lease_until`=@lease WHERE `id`=@id AND `lease_owner`=@owner AND `status`='running'");
		cmd.Parameters.AddWithValue("@lease", ServerTime.NowMsk.AddSeconds(60.0));
		cmd.Parameters.AddWithValue("@id", id);
		cmd.Parameters.AddWithValue("@owner", CurrentOwner);
		return await MySQL.ExecuteAsync(cmd, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false) == 1;
	}

	private static async Task<bool> StillOwnsAsync(ulong id)
	{
		using MySqlCommand cmd = new MySqlCommand("SELECT 1 FROM `economy_effects` WHERE `id`=@id AND `lease_owner`=@owner AND `status`='running' LIMIT 1");
		cmd.Parameters.AddWithValue("@id", id);
		cmd.Parameters.AddWithValue("@owner", CurrentOwner);
		using DataTable dataTable = await MySQL.ReadAsync(cmd, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
		return dataTable.Rows.Count > 0;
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
}
