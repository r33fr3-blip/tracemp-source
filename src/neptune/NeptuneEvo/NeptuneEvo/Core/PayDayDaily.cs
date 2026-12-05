using System;
using System.Threading;
using System.Threading.Tasks;
using MySqlConnector;
using NeptuneEvo.Fractions;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Houses;
using NeptuneEvo.Utils;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Core;

public static class PayDayDaily
{
	public const string JobHitman = "hitman";

	public const string JobMechanic = "mechanic";

	public const string JobFuel = "fuel";

	private static readonly (string JobKey, int CatchUpDays)[] Jobs = new (string, int)[3]
	{
		("hitman", 7),
		("mechanic", 1),
		("fuel", 1)
	};

	private static readonly int[] FuelFractionIds = new int[7] { 6, 7, 18, 8, 9, 14, 15 };

	private static int _running;

	public static void TryRunPending()
	{
		if (Interlocked.CompareExchange(ref _running, 1, 0) == 0 && Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 1;
			try
			{
				await PayDayRunLedger.AbandonStaleRunning(PayDayRunLedger.RunningLeaseTtl).ConfigureAwait(continueOnCapturedContext: false);
				DateTime today = ServerTime.NowMsk.Date;
				(string JobKey, int CatchUpDays)[] jobs = Jobs;
				for (int i = 0; i < jobs.Length; i++)
				{
					(string, int) tuple = jobs[i];
					string jobKey = tuple.Item1;
					int catchUpDays = tuple.Item2;
					for (int j = 1; j <= catchUpDays; j++)
					{
						await RunDateJob(jobKey, today.AddDays(-j)).ConfigureAwait(continueOnCapturedContext: false);
					}
				}
			}
			catch (Exception arg)
			{
				Main.Log.Write($"PayDayDaily.TryRunPending Exception: {arg}");
			}
			finally
			{
				Interlocked.Exchange(ref _running, 0);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "TryRunPending", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\PayDayDaily.cs", 44) != TaskQueueAdmitResult.Accepted)
		{
			Interlocked.Exchange(ref _running, 0);
		}
	}

	private static async Task RunDateJob(string jobKey, DateTime date)
	{
		if (await PayDayRunLedger.GetDailyStatus(jobKey, date).ConfigureAwait(continueOnCapturedContext: false) == "completed" || !(await PayDayRunLedger.TryClaimDailyJob(jobKey, date).ConfigureAwait(continueOnCapturedContext: false)))
		{
			return;
		}
		try
		{
			switch (jobKey)
			{
			case "hitman":
				await GangHitman.ProcessDailyRewardAsync(date).ConfigureAwait(continueOnCapturedContext: false);
				break;
			case "mechanic":
				await PersonalMechanicBilling.ProcessDailyChargesAsync(date).ConfigureAwait(continueOnCapturedContext: false);
				break;
			case "fuel":
				await ResetFractionFuelAsync(date).ConfigureAwait(continueOnCapturedContext: false);
				break;
			}
			await PayDayRunLedger.MarkDailyCompleted(jobKey, date).ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (Exception ex)
		{
			await PayDayRunLedger.MarkDailyFailed(jobKey, date, ex.Message).ConfigureAwait(continueOnCapturedContext: false);
			Main.Log.Write($"PayDayDaily job {jobKey} {date:yyyy-MM-dd} Exception: {ex}");
		}
	}

	public static async Task ResetFractionFuelAsync(DateTime? statDate = null)
	{
		DateTime date = (statDate ?? ServerTime.NowMsk).Date;
		string scope = $"daily:{date:yyyy-MM-dd}";
		string[] entityKeys = Array.ConvertAll(FuelFractionIds, EconomyWriteCoordinator.Fraction);
		await PayDayEffectStore.ExecuteAsync(scope, "fuel:reset", entityKeys, async (MySqlConnection conn, MySqlTransaction tx) =>
		{
			string text = string.Join(",", FuelFractionIds);
			EffectResult result;
			await using (MySqlCommand cmd = new MySqlCommand("UPDATE `fractions` SET `fuelleft`=`fuellimit` WHERE `id` IN (" + text + ")", conn, tx))
			{
				await cmd.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
				result = new EffectResult
				{
					Status = "applied",
					PayloadJson = JsonConvert.SerializeObject(FuelFractionIds)
				};
			}
			return result;
		}).ConfigureAwait(continueOnCapturedContext: false);
		await Trigger.RunOnMainThreadAsync(() =>
		{
			int[] fuelFractionIds = FuelFractionIds;
			for (int i = 0; i < fuelFractionIds.Length; i++)
			{
				FractionData fractionData = Manager.GetFractionData(fuelFractionIds[i]);
				if (fractionData != null)
				{
					fractionData.FuelLeft = fractionData.FuelLimit;
				}
			}
		}, "ResetFractionFuelAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\PayDayDaily.cs", 125).ConfigureAwait(continueOnCapturedContext: false);
	}
}
