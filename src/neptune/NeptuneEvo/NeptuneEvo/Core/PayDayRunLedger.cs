using System;
using System.Data;
using System.Threading;
using System.Threading.Tasks;
using MySqlConnector;
using NeptuneEvo.Utils;
using Redage.SDK;

namespace NeptuneEvo.Core;

public static class PayDayRunLedger
{
	public const string Domain = "payday";

	public const string OpTypeHour = "hour";

	public const string OpTypeDaily = "daily";

	public const string StatusPending = "pending";

	public const string StatusRunning = "running";

	public const string StatusCompleted = "completed";

	public const string StatusFailed = "failed";

	public const string StatusAbandoned = "cancelled";

	public static readonly string[] HourPhases = new string[9] { "prep", "lottery", "players", "family", "bonus", "business", "atm", "house", "finalize" };

	public static readonly TimeSpan RunningLeaseTtl = TimeSpan.FromMinutes(5.0);

	private const string SetLotteryDoneSql = "UPDATE `economy_ops` SET `result_json`=JSON_SET(COALESCE(`result_json`, JSON_OBJECT()),'$.lottery_done',1) WHERE `op_key`=@k AND `domain`='payday'";

	public static DateTime TruncateHour(DateTime dt)
	{
		return new DateTime(dt.Year, dt.Month, dt.Day, dt.Hour, 0, 0);
	}

	public static string HourScope(DateTime hourStart)
	{
		return $"hour:{TruncateHour(hourStart):yyyy-MM-ddTHH:mm:ss}";
	}

	public static string HourOpKey(DateTime hourStart)
	{
		return $"payday:hour:{TruncateHour(hourStart):yyyy-MM-ddTHH:mm:ss}";
	}

	public static string DailyOpKey(string jobKey, DateTime date)
	{
		return $"payday:daily:{jobKey}:{date.Date:yyyy-MM-dd}";
	}

	public static int PhaseIndex(string? phase)
	{
		if (string.IsNullOrEmpty(phase))
		{
			return -1;
		}
		int num = Array.IndexOf(HourPhases, phase);
		if (num >= 0)
		{
			return num;
		}
		return -1;
	}

	public static bool ShouldRunPhase(string? completedPhase, string targetPhase)
	{
		return PhaseIndex(targetPhase) > PhaseIndex(completedPhase);
	}

	public static async Task<string?> GetHourStatus(DateTime hourStart)
	{
		try
		{
			return await ReadStatus(HourOpKey(hourStart)).ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (Exception ex) when (!(ex is OperationCanceledException))
		{
			Main.Log.Write($"PayDayRunLedger.GetHourStatus Exception: {ex}");
			return null;
		}
	}

	public static async Task<bool> TryClaimHour(DateTime hourStart, bool withLottery)
	{
		_ = 1;
		try
		{
			DateTime dateTime = TruncateHour(hourStart);
			string opKey = HourOpKey(dateTime);
			DateTime now = ServerTime.NowMsk;
			string text = $"{{\"hour_start\":\"{dateTime:yyyy-MM-ddTHH:mm:ss}\"}}";
			using MySqlCommand insert = new MySqlCommand("INSERT IGNORE INTO `economy_ops` (`op_key`,`domain`,`op_type`,`status`,`payload_hash`,`payload_json`,`result_json`,`created_at`,`updated_at`) VALUES (@k,@dom,@ot,'running',@h,@p,JSON_OBJECT('with_lottery',@l,'lottery_done',0),@now,@now)");
			insert.Parameters.AddWithValue("@k", opKey);
			insert.Parameters.AddWithValue("@dom", "payday");
			insert.Parameters.AddWithValue("@ot", "hour");
			insert.Parameters.AddWithValue("@h", EconomyOps.HashPayload(text));
			insert.Parameters.AddWithValue("@p", text);
			insert.Parameters.AddWithValue("@l", withLottery ? 1 : 0);
			insert.Parameters.AddWithValue("@now", now);
			if (await MySQL.QueryAsyncAffected(insert).ConfigureAwait(continueOnCapturedContext: false) == 1)
			{
				return true;
			}
			using MySqlCommand update = new MySqlCommand("UPDATE `economy_ops` SET `status`='running', `result_json`=JSON_SET(COALESCE(`result_json`, JSON_OBJECT()),'$.with_lottery',@l), `updated_at`=@now, `completed_at`=NULL, `last_error`=NULL WHERE `op_key`=@k AND `domain`=@dom AND (`status` IN ('pending','failed','cancelled') OR (`status`='running' AND `updated_at` < @lease))");
			update.Parameters.AddWithValue("@k", opKey);
			update.Parameters.AddWithValue("@dom", "payday");
			update.Parameters.AddWithValue("@l", withLottery ? 1 : 0);
			update.Parameters.AddWithValue("@now", now);
			update.Parameters.AddWithValue("@lease", now - RunningLeaseTtl);
			return await MySQL.QueryAsyncAffected(update).ConfigureAwait(continueOnCapturedContext: false) == 1;
		}
		catch (Exception ex) when (!(ex is OperationCanceledException))
		{
			Main.Log.Write($"PayDayRunLedger.TryClaimHour Exception: {ex}");
			return false;
		}
	}

	public static async Task TouchHourLease(DateTime hourStart)
	{
		try
		{
			using MySqlCommand cmd = new MySqlCommand("UPDATE `economy_ops` SET `updated_at`=@now WHERE `op_key`=@k AND `domain`='payday' AND `status`='running'");
			cmd.Parameters.AddWithValue("@k", HourOpKey(hourStart));
			cmd.Parameters.AddWithValue("@now", ServerTime.NowMsk);
			await MySQL.QueryAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (Exception ex) when (!(ex is OperationCanceledException))
		{
			Main.Log.Write($"PayDayRunLedger.TouchHourLease Exception: {ex}");
		}
	}

	public static async Task MarkHourCompleted(DateTime hourStart)
	{
		try
		{
			await MarkTerminal(HourOpKey(hourStart), "completed", null, runningOnly: false).ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (Exception ex) when (!(ex is OperationCanceledException))
		{
			Main.Log.Write($"PayDayRunLedger.MarkHourCompleted Exception: {ex}");
		}
	}

	public static async Task MarkHourFailed(DateTime hourStart, string? error)
	{
		using CancellationTokenSource cleanupBudget = new CancellationTokenSource(10000);
		using (SqlExecutionScope.Enter(cleanupBudget.Token))
		{
			try
			{
				await MarkTerminal(HourOpKey(hourStart), "failed", TruncateError(error) ?? "", runningOnly: true).ConfigureAwait(continueOnCapturedContext: false);
			}
			catch (Exception arg)
			{
				Main.Log.Write($"PayDayRunLedger.MarkHourFailed Exception: {arg}");
			}
		}
	}

	public static async Task MarkHourAbandoned(DateTime hourStart, string? error = null)
	{
		try
		{
			await MarkTerminal(HourOpKey(hourStart), "cancelled", TruncateError(error) ?? "", runningOnly: true).ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (Exception arg)
		{
			Main.Log.Write($"PayDayRunLedger.MarkHourAbandoned Exception: {arg}");
		}
	}

	public static async Task SetPhase(DateTime hourStart, string? phase)
	{
		try
		{
			using MySqlCommand cmd = new MySqlCommand("UPDATE `economy_ops` SET `result_json`=IF(@p IS NULL, JSON_REMOVE(COALESCE(`result_json`, JSON_OBJECT()),'$.phase'), JSON_SET(COALESCE(`result_json`, JSON_OBJECT()),'$.phase',@p)), `updated_at`=@now WHERE `op_key`=@k AND `domain`='payday'");
			cmd.Parameters.AddWithValue("@k", HourOpKey(hourStart));
			cmd.Parameters.AddWithValue("@p", ((object)phase) ?? ((object)DBNull.Value));
			cmd.Parameters.AddWithValue("@now", ServerTime.NowMsk);
			await MySQL.QueryAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (Exception ex) when (!(ex is OperationCanceledException))
		{
			Main.Log.Write($"PayDayRunLedger.SetPhase Exception: {ex}");
		}
	}

	public static async Task<string?> GetPhase(DateTime hourStart)
	{
		try
		{
			using MySqlCommand cmd = new MySqlCommand("SELECT JSON_UNQUOTE(JSON_EXTRACT(`result_json`,'$.phase')) AS `phase` FROM `economy_ops` WHERE `op_key`=@k AND `domain`='payday' LIMIT 1");
			cmd.Parameters.AddWithValue("@k", HourOpKey(hourStart));
			using DataTable dataTable = await MySQL.QueryReadAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
			if (dataTable == null || dataTable.Rows.Count == 0 || dataTable.Rows[0]["phase"] == DBNull.Value)
			{
				return null;
			}
			return dataTable.Rows[0]["phase"]?.ToString();
		}
		catch (Exception ex) when (!(ex is OperationCanceledException))
		{
			Main.Log.Write($"PayDayRunLedger.GetPhase Exception: {ex}");
			return null;
		}
	}

	public static async Task SetLotteryDone(DateTime hourStart)
	{
		try
		{
			using MySqlCommand cmd = new MySqlCommand("UPDATE `economy_ops` SET `result_json`=JSON_SET(COALESCE(`result_json`, JSON_OBJECT()),'$.lottery_done',1) WHERE `op_key`=@k AND `domain`='payday'");
			cmd.Parameters.AddWithValue("@k", HourOpKey(hourStart));
			await MySQL.QueryAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (Exception ex) when (!(ex is OperationCanceledException))
		{
			Main.Log.Write($"PayDayRunLedger.SetLotteryDone Exception: {ex}");
		}
	}

	public static async Task SetLotteryDoneInTx(MySqlConnection conn, MySqlTransaction tx, DateTime hourStart)
	{
		await using MySqlCommand cmd = new MySqlCommand("UPDATE `economy_ops` SET `result_json`=JSON_SET(COALESCE(`result_json`, JSON_OBJECT()),'$.lottery_done',1) WHERE `op_key`=@k AND `domain`='payday'", conn, tx);
		cmd.Parameters.AddWithValue("@k", HourOpKey(hourStart));
		await cmd.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static async Task<bool> IsLotteryDone(DateTime hourStart)
	{
		try
		{
			using MySqlCommand cmd = new MySqlCommand("SELECT COALESCE(JSON_EXTRACT(`result_json`,'$.lottery_done') = 1, 0) AS `lottery_done` FROM `economy_ops` WHERE `op_key`=@k AND `domain`='payday' LIMIT 1");
			cmd.Parameters.AddWithValue("@k", HourOpKey(hourStart));
			using DataTable dataTable = await MySQL.QueryReadAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
			if (dataTable == null || dataTable.Rows.Count == 0)
			{
				return false;
			}
			return Convert.ToInt32(dataTable.Rows[0]["lottery_done"]) != 0;
		}
		catch (Exception ex) when (!(ex is OperationCanceledException))
		{
			Main.Log.Write($"PayDayRunLedger.IsLotteryDone Exception: {ex}");
			return false;
		}
	}

	public static async Task<string?> GetDailyStatus(string jobKey, DateTime date)
	{
		try
		{
			return await ReadStatus(DailyOpKey(jobKey, date)).ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (Exception arg)
		{
			Main.Log.Write($"PayDayRunLedger.GetDailyStatus Exception: {arg}");
			return null;
		}
	}

	public static async Task<bool> TryClaimDailyJob(string jobKey, DateTime date)
	{
		_ = 1;
		try
		{
			DateTime date2 = date.Date;
			string opKey = DailyOpKey(jobKey, date2);
			DateTime now = ServerTime.NowMsk;
			string text = $"{{\"job_key\":\"{jobKey}\",\"stat_date\":\"{date2:yyyy-MM-dd}\"}}";
			using MySqlCommand insert = new MySqlCommand("INSERT IGNORE INTO `economy_ops` (`op_key`,`domain`,`op_type`,`status`,`payload_hash`,`payload_json`,`created_at`,`updated_at`) VALUES (@k,@dom,@ot,'running',@h,@p,@now,@now)");
			insert.Parameters.AddWithValue("@k", opKey);
			insert.Parameters.AddWithValue("@dom", "payday");
			insert.Parameters.AddWithValue("@ot", "daily");
			insert.Parameters.AddWithValue("@h", EconomyOps.HashPayload(text));
			insert.Parameters.AddWithValue("@p", text);
			insert.Parameters.AddWithValue("@now", now);
			if (await MySQL.QueryAsyncAffected(insert).ConfigureAwait(continueOnCapturedContext: false) == 1)
			{
				return true;
			}
			using MySqlCommand update = new MySqlCommand("UPDATE `economy_ops` SET `status`='running', `updated_at`=@now, `completed_at`=NULL, `last_error`=NULL WHERE `op_key`=@k AND `domain`=@dom AND (`status` IN ('pending','failed','cancelled') OR (`status`='running' AND `updated_at` < @lease))");
			update.Parameters.AddWithValue("@k", opKey);
			update.Parameters.AddWithValue("@dom", "payday");
			update.Parameters.AddWithValue("@now", now);
			update.Parameters.AddWithValue("@lease", now - RunningLeaseTtl);
			return await MySQL.QueryAsyncAffected(update).ConfigureAwait(continueOnCapturedContext: false) == 1;
		}
		catch (Exception arg)
		{
			Main.Log.Write($"PayDayRunLedger.TryClaimDailyJob Exception: {arg}");
			return false;
		}
	}

	public static async Task MarkDailyCompleted(string jobKey, DateTime date)
	{
		try
		{
			await MarkTerminal(DailyOpKey(jobKey, date), "completed", null, runningOnly: false).ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (Exception arg)
		{
			Main.Log.Write($"PayDayRunLedger.MarkDailyCompleted Exception: {arg}");
		}
	}

	public static async Task MarkDailyFailed(string jobKey, DateTime date, string? error)
	{
		try
		{
			await MarkTerminal(DailyOpKey(jobKey, date), "failed", TruncateError(error) ?? "", runningOnly: false).ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (Exception arg)
		{
			Main.Log.Write($"PayDayRunLedger.MarkDailyFailed Exception: {arg}");
		}
	}

	public static async Task AbandonAllRunning()
	{
		try
		{
			using MySqlCommand cmd = new MySqlCommand("UPDATE `economy_ops` SET `status`='cancelled', `completed_at`=@now, `updated_at`=@now, `last_error`='boot' WHERE `domain`='payday' AND `status`='running'");
			cmd.Parameters.AddWithValue("@now", ServerTime.NowMsk);
			await MySQL.QueryAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (Exception arg)
		{
			Main.Log.Write($"PayDayRunLedger.AbandonAllRunning Exception: {arg}");
		}
	}

	public static async Task AbandonStaleRunning(TimeSpan maxAge)
	{
		try
		{
			DateTime nowMsk = ServerTime.NowMsk;
			using MySqlCommand cmd = new MySqlCommand("UPDATE `economy_ops` SET `status`='cancelled', `completed_at`=@now, `updated_at`=@now, `last_error`='stale' WHERE `domain`='payday' AND `status`='running' AND `updated_at` < @cutoff");
			cmd.Parameters.AddWithValue("@now", nowMsk);
			cmd.Parameters.AddWithValue("@cutoff", nowMsk - maxAge);
			await MySQL.QueryAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (Exception arg)
		{
			Main.Log.Write($"PayDayRunLedger.AbandonStaleRunning Exception: {arg}");
		}
	}

	private static async Task<string?> ReadStatus(string opKey)
	{
		using MySqlCommand cmd = new MySqlCommand("SELECT `status` FROM `economy_ops` WHERE `op_key`=@k AND `domain`='payday' LIMIT 1");
		cmd.Parameters.AddWithValue("@k", opKey);
		using DataTable dataTable = await MySQL.QueryReadAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
		if (dataTable == null || dataTable.Rows.Count == 0)
		{
			return null;
		}
		return dataTable.Rows[0]["status"]?.ToString();
	}

	private static async Task MarkTerminal(string opKey, string status, string? error, bool runningOnly)
	{
		using MySqlCommand cmd = new MySqlCommand("UPDATE `economy_ops` SET `status`=@st, `completed_at`=@now, `updated_at`=@now, `last_error`=IF(@err='', `last_error`, @err) WHERE `op_key`=@k AND `domain`='payday'" + (runningOnly ? " AND `status`='running'" : ""));
		cmd.Parameters.AddWithValue("@st", status);
		cmd.Parameters.AddWithValue("@now", ServerTime.NowMsk);
		cmd.Parameters.AddWithValue("@err", error ?? "");
		cmd.Parameters.AddWithValue("@k", opKey);
		await MySQL.QueryAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static string? TruncateError(string? error)
	{
		if (string.IsNullOrEmpty(error))
		{
			return error;
		}
		if (error.Length > 512)
		{
			return error.Substring(0, 512);
		}
		return error;
	}
}
