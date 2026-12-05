using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using MySqlConnector;
using NeptuneEvo.Core;
using NeptuneEvo.Minigames;
using NeptuneEvo.Utils;
using Newtonsoft.Json;
using Redage.SDK;
using Redage.SDK.Models;

namespace NeptuneEvo.Database.Models;

public static class MinigamesLogger
{
	public sealed class CrashBetLog
	{
		[JsonProperty("u")]
		public int U;

		[JsonProperty("a")]
		public int A;

		[JsonProperty("m", NullValueHandling = NullValueHandling.Include)]
		public double? M;

		[JsonProperty("p")]
		public int P;

		[JsonProperty("r")]
		public string R = "";
	}

	public sealed class RouletteBetLog
	{
		[JsonProperty("u")]
		public int U;

		[JsonProperty("a")]
		public int A;

		[JsonProperty("m")]
		public int M;

		[JsonProperty("p")]
		public int P;

		[JsonProperty("r")]
		public string R = "";

		[JsonProperty("pd")]
		public bool Pd;
	}

	private sealed class LogRow
	{
		public long ReservedBytes;

		public string Kind = "";

		public string Game = "";

		public int? GameId;

		public double? Outcome;

		public int? Bank;

		public int? Sum;

		public int? BetsCount;

		public bool? Rig;

		public string? BetsJson;

		public string? Scope;

		public int? PlayerUuid;

		public string? Message;

		public DateTime? StartedAt;

		public DateTime? EndedAt;

		public DateTime CreatedAt;
	}

	private static readonly nLog Log = new nLog("Database.MinigamesLogger");

	private const int FlushIntervalMs = 2000;

	private const int FlushThreshold = 500;

	private const int MaxQueueSize = 20000;

	private const int MaxBatchRows = 500;

	private const long MaxBatchBytes = 1048576L;

	private static long _lostOnSqlFailure;

	private static readonly ConcurrentQueue<LogRow> Queue = new ConcurrentQueue<LogRow>();

	private static int _queueLen;

	private static readonly object QueueAdmission = new object();

	private static long _queuedBytes;

	private static long _rejected;

	private const long QueueByteCapacity = 33554432L;

	private static int _workerStarted;

	private static readonly SemaphoreSlim Signal = new SemaphoreSlim(0, int.MaxValue);

	public static long LostOnSqlFailure => Interlocked.Read(in _lostOnSqlFailure);

	public static long RejectedCount => Interlocked.Read(in _rejected);

	private static string GetConnectionString()
	{
		return MySQL.GetConnectionString(Settings.ReadAsync("mainDB", new MysqlSettings()), "trace_mainlogs");
	}

	public static Task InitAsync()
	{
		EnsureWorker();
		return LoadAndPrefillHistoryAsync();
	}

	private static void EnsureWorker()
	{
		if (Interlocked.CompareExchange(ref _workerStarted, 1, 0) == 0 && Trigger.SetLifecycleTask(WorkerLoopAsync, -1, Admin.LifetimeToken, 0, TaskQueueWorkPolicy.DropTelemetry, "EnsureWorker", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Database\\Models\\MinigamesLogger.cs", 91) != TaskQueueAdmitResult.Accepted)
		{
			Interlocked.Exchange(ref _workerStarted, 0);
			Log.Write("MinigamesLogger SetLifecycleTask admit rejected");
		}
	}

	private static void Enqueue(Func<LogRow> build, long estimate = 16384L)
	{
		EnsureWorker();
		lock (QueueAdmission)
		{
			if (_queueLen >= 20000 || estimate > 33554432 - _queuedBytes || estimate > 524288)
			{
				Interlocked.Increment(ref _rejected);
				return;
			}
			LogRow logRow = build();
			logRow.ReservedBytes = estimate;
			_queuedBytes += estimate;
			_queueLen++;
			Queue.Enqueue(logRow);
		}
		if (Volatile.Read(in _queueLen) >= 500)
		{
			TrySignal();
		}
	}

	private static void TrySignal()
	{
		try
		{
			Signal.Release();
		}
		catch (SemaphoreFullException)
		{
		}
	}

	public static void EnqueueCrashRound(int gameId, double point, int bank, int sum, bool rig, DateTime? startedAt, DateTime endedAt, List<CrashBetLog> bets)
	{
		Enqueue(() => new LogRow
		{
			Kind = "round",
			Game = "crash",
			GameId = gameId,
			Outcome = point,
			Bank = bank,
			Sum = sum,
			BetsCount = (bets?.Count ?? 0),
			Rig = rig,
			BetsJson = SerializeBets(bets),
			StartedAt = startedAt,
			EndedAt = endedAt,
			CreatedAt = ServerTime.NowMsk
		}, 1024 + (long)(bets?.Count ?? 0) * 256L + (bets?.Sum((Func<CrashBetLog, long>)((CrashBetLog bet) => (bet?.R?.Length).GetValueOrDefault())) ?? 0) * 12);
	}

	public static void EnqueueRouletteRound(int gameId, int winX, int bank, int sum, bool rig, DateTime? startedAt, DateTime endedAt, List<RouletteBetLog> bets)
	{
		Enqueue(() => new LogRow
		{
			Kind = "round",
			Game = "roulette",
			GameId = gameId,
			Outcome = winX,
			Bank = bank,
			Sum = sum,
			BetsCount = (bets?.Count ?? 0),
			Rig = rig,
			BetsJson = SerializeBets(bets),
			StartedAt = startedAt,
			EndedAt = endedAt,
			CreatedAt = ServerTime.NowMsk
		}, 1024 + (long)(bets?.Count ?? 0) * 256L + (bets?.Sum((Func<RouletteBetLog, long>)((RouletteBetLog bet) => (bet?.R?.Length).GetValueOrDefault())) ?? 0) * 12);
	}

	public static void EnqueueError(string game, string scope, int? playerUuid, string message)
	{
		string g = NormalizeGame(game);
		if (g != null)
		{
			Enqueue(() => new LogRow
			{
				Kind = "error",
				Game = g,
				Scope = (string.IsNullOrEmpty(scope) ? string.Empty : scope.Substring(0, Math.Min(scope.Length, 256))),
				PlayerUuid = playerUuid,
				Message = TrimMessage(message),
				CreatedAt = ServerTime.NowMsk
			}, 16384L);
		}
	}

	private static string? NormalizeGame(string game)
	{
		if (string.IsNullOrEmpty(game))
		{
			return null;
		}
		if (game == "crash" || game == "roulette")
		{
			return game;
		}
		return null;
	}

	private static string SerializeBets<T>(List<T>? bets)
	{
		if (bets == null || bets.Count == 0)
		{
			return "[]";
		}
		try
		{
			return JsonConvert.SerializeObject(bets);
		}
		catch
		{
			return "[]";
		}
	}

	private static string TrimMessage(string message)
	{
		if (string.IsNullOrEmpty(message))
		{
			return string.Empty;
		}
		if (message.Length <= 4000)
		{
			return message;
		}
		return message.Substring(0, 4000);
	}

	private static async Task WorkerLoopAsync(CancellationToken ct)
	{
		while (!ct.IsCancellationRequested)
		{
			try
			{
				await Signal.WaitAsync(2000, ct).ConfigureAwait(continueOnCapturedContext: false);
				while (Signal.CurrentCount > 0)
				{
					try
					{
						await Signal.WaitAsync(0, ct).ConfigureAwait(continueOnCapturedContext: false);
					}
					catch
					{
						break;
					}
				}
				await FlushAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
			}
			catch (OperationCanceledException)
			{
				break;
			}
			catch
			{
				try
				{
					await Task.Delay(TimeSpan.FromSeconds(30.0), ct).ConfigureAwait(continueOnCapturedContext: false);
					goto end_IL_01cd;
				}
				catch (OperationCanceledException)
				{
				}
				catch
				{
					goto end_IL_01cd;
				}
				break;
				end_IL_01cd:;
			}
		}
		try
		{
			await FlushAsync().ConfigureAwait(continueOnCapturedContext: false);
		}
		catch
		{
		}
	}

	private static async Task FlushAsync(CancellationToken ct = default(CancellationToken))
	{
		if (_queueLen <= 0)
		{
			return;
		}
		List<LogRow> rows = new List<LogRow>(Math.Min(500, _queueLen));
		long bytes = 0L;
		LogRow result;
		LogRow result2;
		while (rows.Count < 500 && Queue.TryPeek(out result) && bytes + result.ReservedBytes <= 1048576 && Queue.TryDequeue(out result2))
		{
			lock (QueueAdmission)
			{
				_queueLen--;
				_queuedBytes -= result2.ReservedBytes;
			}
			rows.Add(result2);
			bytes += result2.ReservedBytes;
		}
		if (rows.Count == 0)
		{
			return;
		}
		try
		{
			using CancellationTokenSource budget = SqlExecutionScope.CreateBudget(ct);
			using (SqlExecutionScope.Enter(budget.Token))
			{
				await using MySqlConnection connection = new MySqlConnection(GetConnectionString());
				await connection.OpenAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
				await InsertLogsAsync(connection, rows).ConfigureAwait(continueOnCapturedContext: false);
			}
		}
		catch
		{
			Interlocked.Add(ref _lostOnSqlFailure, rows.Count);
			Log.Write($"Minigame telemetry batch unconfirmed rows={rows.Count} bytes={bytes}", nLog.Type.Warn);
			throw;
		}
	}

	private static async Task InsertLogsAsync(MySqlConnection connection, List<LogRow> rows)
	{
		StringBuilder stringBuilder = new StringBuilder("INSERT INTO `minigame_logs` (`kind`,`game`,`game_id`,`outcome`,`bank`,`sum`,`bets_count`,`rig`,`bets_json`,`scope`,`player_uuid`,`message`,`started_at`,`ended_at`,`created_at`) VALUES ");
		await using MySqlCommand cmd = new MySqlCommand
		{
			Connection = connection
		};
		for (int i = 0; i < rows.Count; i++)
		{
			if (i > 0)
			{
				stringBuilder.Append(',');
			}
			stringBuilder.Append("(@k").Append(i).Append(",@g")
				.Append(i)
				.Append(",@gi")
				.Append(i)
				.Append(",@o")
				.Append(i)
				.Append(",@b")
				.Append(i)
				.Append(",@su")
				.Append(i)
				.Append(",@bc")
				.Append(i)
				.Append(",@r")
				.Append(i)
				.Append(",@bj")
				.Append(i)
				.Append(",@s")
				.Append(i)
				.Append(",@u")
				.Append(i)
				.Append(",@m")
				.Append(i)
				.Append(",@sa")
				.Append(i)
				.Append(",@ea")
				.Append(i)
				.Append(",@c")
				.Append(i)
				.Append(')');
			LogRow logRow = rows[i];
			cmd.Parameters.AddWithValue("@k" + i, logRow.Kind);
			cmd.Parameters.AddWithValue("@g" + i, logRow.Game);
			cmd.Parameters.AddWithValue("@gi" + i, ((object)logRow.GameId) ?? DBNull.Value);
			cmd.Parameters.AddWithValue("@o" + i, ((object)logRow.Outcome) ?? DBNull.Value);
			cmd.Parameters.AddWithValue("@b" + i, ((object)logRow.Bank) ?? DBNull.Value);
			cmd.Parameters.AddWithValue("@su" + i, ((object)logRow.Sum) ?? DBNull.Value);
			cmd.Parameters.AddWithValue("@bc" + i, ((object)logRow.BetsCount) ?? DBNull.Value);
			cmd.Parameters.AddWithValue("@r" + i, logRow.Rig.HasValue ? ((object)(logRow.Rig.Value ? 1 : 0)) : DBNull.Value);
			cmd.Parameters.AddWithValue("@bj" + i, ((object)logRow.BetsJson) ?? ((object)DBNull.Value));
			cmd.Parameters.AddWithValue("@s" + i, ((object)logRow.Scope) ?? ((object)DBNull.Value));
			cmd.Parameters.AddWithValue("@u" + i, ((object)logRow.PlayerUuid) ?? DBNull.Value);
			cmd.Parameters.AddWithValue("@m" + i, ((object)logRow.Message) ?? ((object)DBNull.Value));
			cmd.Parameters.AddWithValue("@sa" + i, ((object)logRow.StartedAt) ?? DBNull.Value);
			cmd.Parameters.AddWithValue("@ea" + i, ((object)logRow.EndedAt) ?? DBNull.Value);
			cmd.Parameters.AddWithValue("@c" + i, logRow.CreatedAt);
		}
		cmd.CommandText = stringBuilder.ToString();
		await cmd.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static async Task<List<(int gameId, double point)>> LoadCrashHistoryAsync(int limit)
	{
		List<(int gameId, double point)> result = new List<(int, double)>();
		try
		{
			await using MySqlConnection connection = new MySqlConnection(GetConnectionString());
			await connection.OpenAsync().ConfigureAwait(continueOnCapturedContext: false);
			await using MySqlCommand cmd = new MySqlCommand("SELECT `game_id`, `outcome` FROM `minigame_logs` WHERE `kind`='round' AND `game`='crash' AND `game_id` IS NOT NULL ORDER BY `id` DESC LIMIT @lim", connection);
			cmd.Parameters.AddWithValue("@lim", limit);
			await using MySqlDataReader reader = await cmd.ExecuteReaderAsync().ConfigureAwait(continueOnCapturedContext: false);
			while (await reader.ReadAsync().ConfigureAwait(continueOnCapturedContext: false))
			{
				int @int = reader.GetInt32(0);
				double item = (reader.IsDBNull(1) ? 0.0 : reader.GetDouble(1));
				result.Add((@int, item));
			}
		}
		catch
		{
		}
		result.Reverse();
		return result;
	}

	public static async Task<List<(int gameId, int winX)>> LoadRouletteHistoryAsync(int limit)
	{
		List<(int gameId, int winX)> result = new List<(int, int)>();
		try
		{
			await using MySqlConnection connection = new MySqlConnection(GetConnectionString());
			await connection.OpenAsync().ConfigureAwait(continueOnCapturedContext: false);
			await using MySqlCommand cmd = new MySqlCommand("SELECT `game_id`, `outcome` FROM `minigame_logs` WHERE `kind`='round' AND `game`='roulette' AND `game_id` IS NOT NULL ORDER BY `id` DESC LIMIT @lim", connection);
			cmd.Parameters.AddWithValue("@lim", limit);
			await using MySqlDataReader reader = await cmd.ExecuteReaderAsync().ConfigureAwait(continueOnCapturedContext: false);
			while (await reader.ReadAsync().ConfigureAwait(continueOnCapturedContext: false))
			{
				int @int = reader.GetInt32(0);
				int item = ((!reader.IsDBNull(1)) ? Convert.ToInt32(reader.GetDouble(1), CultureInfo.InvariantCulture) : 0);
				result.Add((@int, item));
			}
		}
		catch
		{
		}
		result.Reverse();
		return result;
	}

	private static async Task LoadAndPrefillHistoryAsync()
	{
		_ = 1;
		try
		{
			List<(int gameId, double point)> crash = await LoadCrashHistoryAsync(50).ConfigureAwait(continueOnCapturedContext: false);
			List<(int, int)> items = await LoadRouletteHistoryAsync(15).ConfigureAwait(continueOnCapturedContext: false);
			NeptuneEvo.Minigames.Repository.PrefillCrashHistory(crash);
			NeptuneEvo.Minigames.Repository.PrefillRouletteHistory(items);
		}
		catch
		{
		}
	}
}
