using System;
using System.Threading;
using GTANetworkAPI;
using NeptuneEvo.Core;
using NeptuneEvo.Utils;
using Redage.SDK;

namespace NeptuneEvo.Identity;

public class IdentityBootstrap : Script
{
	private static readonly nLog Log = new nLog("Identity.Bootstrap");

	private static DateTime _lastHealth = DateTime.MinValue;

	private const string HealthCoalesceKey = "identity.health";

	public static IdentitySettings LoadedSettings { get; private set; } = new IdentitySettings();

	public static void Init()
	{
		LoadedSettings = Settings.ReadAsync("identitySettings", new IdentitySettings());
		IdentityClient.Configure(LoadedSettings);
		Settings.Save("identitySettings", LoadedSettings);
		if (!LoadedSettings.Enabled)
		{
			Log.Write("Identity disabled in identitySettings");
			return;
		}
		EnqueueHealthRefresh();
		Log.Write($"Identity client → {LoadedSettings.BaseUrl} failClosed={LoadedSettings.FailClosed}");
	}

	public static void OnTick()
	{
		if (LoadedSettings.Enabled && !Admin.IsServerStoping)
		{
			DateTime nowMsk = ServerTime.NowMsk;
			if ((nowMsk - _lastHealth).TotalSeconds >= 15.0)
			{
				_lastHealth = nowMsk;
				EnqueueHealthRefresh();
			}
		}
	}

	private static void EnqueueHealthRefresh()
	{
		TaskQueueAdmitResult taskQueueAdmitResult = Trigger.SetBulkTask(async (CancellationToken ct) =>
		{
			await IdentityClient.RefreshHealthAsync().ConfigureAwait(continueOnCapturedContext: false);
		}, "identity.health", default, 0, TaskQueueWorkPolicy.SingleFlightJoin, "EnqueueHealthRefresh", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Identity\\IdentityBootstrap.cs", 49);
		if (taskQueueAdmitResult != TaskQueueAdmitResult.Accepted && taskQueueAdmitResult != TaskQueueAdmitResult.Coalesced)
		{
			Log.Write($"IdentityBootstrap RefreshHealth SetBulkTask admit={taskQueueAdmitResult}");
		}
	}
}
