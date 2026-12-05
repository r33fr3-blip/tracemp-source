using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using MySqlConnector;
using Redage.SDK;

namespace NeptuneEvo.Utils;

public static class LatestSqlWrites
{
	private sealed class Write
	{
		public string Sql = "";

		public Dictionary<string, object?> Parameters = new Dictionary<string, object>();

		public int Bytes;
	}

	private static readonly LatestWriteBuffer<Write> Pending = new LatestWriteBuffer<Write>(8192, 33554432L, 4, (Write w) => w.Bytes);

	private static readonly nLog Log = new nLog("LatestSqlWrites");

	private static readonly Timer Retry = new Timer((object? _) =>
	{
		Schedule();
	}, null, 250, 250);

	private static int draining;

	public static int PendingCount => Pending.Count;

	public static string Metrics => $"sqlSnapshotPending={Pending.Count} sqlSnapshotRejected={Pending.Rejected} sqlSnapshotFailed={Pending.Failed}";

	public static void Put(string key, string sql, params (string Name, object? Value)[] parameters)
	{
		Write write = new Write
		{
			Sql = sql,
			Bytes = Encoding.UTF8.GetByteCount(sql) + 128
		};
		for (int i = 0; i < parameters.Length; i++)
		{
			(string, object) tuple = parameters[i];
			write.Parameters.Add(tuple.Item1, tuple.Item2);
			write.Bytes += ((tuple.Item2 is string s) ? Encoding.UTF8.GetByteCount(s) : 32);
		}
		if (!Pending.TrySet(key, write))
		{
			Log.Write("Snapshot admission rejected key=" + key + "; " + Metrics, nLog.Type.Error);
		}
		Schedule();
	}

	private static async Task ApplyAsync(Write w, CancellationToken token)
	{
		using CancellationTokenSource budget = SqlExecutionScope.CreateBudget(token);
		using MySqlCommand cmd = new MySqlCommand(w.Sql);
		foreach (KeyValuePair<string, object> parameter in w.Parameters)
		{
			cmd.Parameters.AddWithValue(parameter.Key, parameter.Value ?? DBNull.Value);
		}
		await MySQL.ExecuteAsync(cmd, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static async Task FlushAsync(int budgetMs = 10000)
	{
		using CancellationTokenSource budget = SqlExecutionScope.CreateBudget(default, budgetMs);
		while (Pending.Count > 0)
		{
			budget.Token.ThrowIfCancellationRequested();
			if (Interlocked.CompareExchange(ref draining, 1, 0) == 0)
			{
				try
				{
					await Pending.DrainAsync(ApplyAsync, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
				}
				finally
				{
					Interlocked.Exchange(ref draining, 0);
				}
			}
			if (Pending.Count > 0)
			{
				await Task.Delay(25, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
			}
		}
	}

	private static void Schedule()
	{
		if (Pending.Count != 0 && Interlocked.CompareExchange(ref draining, 1, 0) == 0 && Trigger.SetDurabilityTask(async (CancellationToken ct) =>
		{
			try
			{
				await Pending.DrainAsync(ApplyAsync, ct).ConfigureAwait(continueOnCapturedContext: false);
			}
			finally
			{
				Interlocked.Exchange(ref draining, 0);
			}
		}, "latest-sql-snapshots", -1, default, 60000, TaskQueueWorkPolicy.MustRun, "Schedule", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Utils\\LatestSqlWrites.cs", 43) != TaskQueueAdmitResult.Accepted)
		{
			Interlocked.Exchange(ref draining, 0);
		}
	}
}
