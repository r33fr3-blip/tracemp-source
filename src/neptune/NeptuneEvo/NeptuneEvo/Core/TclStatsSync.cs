using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using NeptuneEvo.Organizations;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Utils;
using NeptuneEvo.Utils.Analytics;
using Newtonsoft.Json;
using Redage.SDK;
using Redage.SDK.Models;

namespace NeptuneEvo.Core;

public static class TclStatsSync
{
	private sealed class OrgStatsSnapshot
	{
		public int OrganizationId;

		public string Name = "";

		public string LogoUrl = "";

		public int Kills;

		public int Deaths;

		public int MembersOnline;

		public int MembersAlive;
	}

	private sealed class StatsSnapshot
	{
		public int ServerId;

		public string ServerTimeMsk = "";

		public bool TclModeEnabled;

		public int TclSessionSeconds;

		public int ActiveOrganizations;

		public int PlayersAlive;

		public List<OrgStatsSnapshot> Organizations = new List<OrgStatsSnapshot>();
	}

	private static readonly nLog Log = new nLog("Core.TclStatsSync");

	private static readonly SemaphoreSlim PostGate = new SemaphoreSlim(1, 1);

	private static readonly HttpClient HttpClient = TraceHttp.CreateClient(TimeSpan.FromSeconds(8.0));

	private static DateTime _lastFailLog = DateTime.MinValue;

	private static DateTime _lastSkipLog = DateTime.MinValue;

	private static volatile bool _stopped;

	private static int _exportInFlight;

	private static StatsSnapshot? _pendingSnapshot;

	public static void Stop()
	{
		_stopped = true;
		Interlocked.Exchange(ref _pendingSnapshot, null);
	}

	public static void Tick()
	{
		try
		{
			if (_stopped || Main.TclSettings == null || !Main.TclSettings.TclStatsSyncEnabled)
			{
				return;
			}
			string url = Main.TclSettings.TclStatsSyncUrl?.Trim();
			if (string.IsNullOrEmpty(url))
			{
				LogSkip("empty TclStatsSyncUrl");
				return;
			}
			string key = Main.TclSettings.TclSyncKey?.Trim();
			if (string.IsNullOrEmpty(key))
			{
				LogSkip("empty TclSyncKey");
				return;
			}
			StatsSnapshot snapshot = BuildSnapshot();
			if (Interlocked.CompareExchange(ref _exportInFlight, 1, 0) != 0)
			{
				_pendingSnapshot = snapshot;
				return;
			}
			TaskQueueAdmitResult taskQueueAdmitResult = Trigger.SetBulkTask(async (CancellationToken ct) =>
			{
				try
				{
					while (!_stopped)
					{
						await PostSnapshotAsync(url, key, snapshot);
						StatsSnapshot statsSnapshot = Interlocked.Exchange(ref _pendingSnapshot, null);
						if (statsSnapshot == null)
						{
							break;
						}
						snapshot = statsSnapshot;
					}
				}
				catch (Exception ex)
				{
					DateTime nowMsk = ServerTime.NowMsk;
					if ((nowMsk - _lastFailLog).TotalMinutes >= 2.0)
					{
						_lastFailLog = nowMsk;
						Log.Write("TclStatsSync PostSnapshotAsync: " + ex.GetType().Name + ": " + ex.Message, nLog.Type.Warn);
					}
				}
				finally
				{
					Interlocked.Exchange(ref _exportInFlight, 0);
					StatsSnapshot late = Interlocked.Exchange(ref _pendingSnapshot, null);
					if (late != null && !_stopped && Interlocked.CompareExchange(ref _exportInFlight, 1, 0) == 0)
					{
						TaskQueueAdmitResult taskQueueAdmitResult2 = Trigger.SetBulkTask(async (CancellationToken cancellationToken) =>
						{
							try
							{
								if (!_stopped)
								{
									await PostSnapshotAsync(url, key, late);
								}
							}
							catch
							{
							}
							finally
							{
								Interlocked.Exchange(ref _exportInFlight, 0);
							}
						}, "tcl-stats-sync", default, 0, TaskQueueWorkPolicy.SingleFlightJoin, "Tick", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\TclStatsSync.cs", 114);
						if (taskQueueAdmitResult2 == TaskQueueAdmitResult.Rejected || taskQueueAdmitResult2 == TaskQueueAdmitResult.Coalesced)
						{
							Interlocked.Exchange(ref _exportInFlight, 0);
						}
					}
				}
			}, "tcl-stats-sync", default, 0, TaskQueueWorkPolicy.SingleFlightJoin, "Tick", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\TclStatsSync.cs", 84);
			if (taskQueueAdmitResult == TaskQueueAdmitResult.Rejected || taskQueueAdmitResult == TaskQueueAdmitResult.Coalesced)
			{
				Interlocked.Exchange(ref _exportInFlight, 0);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"TclStatsSync Tick: {arg}");
		}
	}

	private static void LogSkip(string reason)
	{
		DateTime nowMsk = ServerTime.NowMsk;
		if (!((nowMsk - _lastSkipLog).TotalMinutes < 2.0))
		{
			_lastSkipLog = nowMsk;
			Log.Write("TclStatsSync skip: " + reason, nLog.Type.Warn);
		}
	}

	private static StatsSnapshot BuildSnapshot()
	{
		TclSettings tclSettings = Main.TclSettings;
		bool flag = tclSettings?.TclModeEnabled ?? false;
		List<int> obj = tclSettings?.FamilyOrganizationIds ?? new List<int>();
		List<int> list = new List<int>();
		HashSet<int> hashSet = new HashSet<int>();
		foreach (int item in obj)
		{
			if (hashSet.Add(item))
			{
				list.Add(item);
			}
		}
		Dictionary<int, int> dictionary = new Dictionary<int, int>();
		Dictionary<int, int> dictionary2 = new Dictionary<int, int>();
		foreach (int item2 in list)
		{
			dictionary[item2] = 0;
			dictionary2[item2] = 0;
		}
		PlayerWorldSnapshotCache.RefreshShard();
		foreach (PlayerWorldRecord item3 in PlayerWorldSnapshotCache.GetLiveView())
		{
			try
			{
				if (item3.LoggedIn && item3.OrganizationId > 0 && dictionary.ContainsKey(item3.OrganizationId))
				{
					dictionary[item3.OrganizationId]++;
					if (item3.IsAlive)
					{
						dictionary2[item3.OrganizationId]++;
					}
				}
			}
			catch
			{
			}
		}
		StatsSnapshot statsSnapshot = new StatsSnapshot
		{
			ServerId = Main.ServerNumber,
			ServerTimeMsk = ServerTime.FormatRoundTripMsk(ServerTime.NowMsk),
			TclModeEnabled = flag,
			TclSessionSeconds = (flag ? TclSessionStats.GetSessionSeconds() : 0)
		};
		int num = 0;
		int num2 = 0;
		foreach (int item4 in list)
		{
			int num3 = dictionary[item4];
			int num4 = dictionary2[item4];
			if (num3 > 0)
			{
				num++;
			}
			num2 += num4;
			OrganizationData organizationData = Manager.GetOrganizationData(item4);
			statsSnapshot.Organizations.Add(new OrgStatsSnapshot
			{
				OrganizationId = item4,
				Name = (organizationData?.Name ?? $"#{item4}"),
				LogoUrl = (organizationData?.LogoUrl ?? ""),
				Kills = (flag ? TclSessionStats.GetKills(item4) : 0),
				Deaths = (flag ? TclSessionStats.GetDeaths(item4) : 0),
				MembersOnline = num3,
				MembersAlive = num4
			});
		}
		statsSnapshot.ActiveOrganizations = num;
		statsSnapshot.PlayersAlive = num2;
		return statsSnapshot;
	}

	private static async Task PostSnapshotAsync(string url, string key, StatsSnapshot snapshot)
	{
		if (_stopped || Admin.IsServerStoping)
		{
			return;
		}
		await PostGate.WaitAsync(Admin.LifetimeToken).ConfigureAwait(continueOnCapturedContext: false);
		try
		{
			if (_stopped || Admin.IsServerStoping)
			{
				return;
			}
			string content = JsonConvert.SerializeObject(new
			{
				serverId = snapshot.ServerId,
				serverTimeMsk = snapshot.ServerTimeMsk,
				summary = new
				{
					activeOrganizations = snapshot.ActiveOrganizations,
					playersAlive = snapshot.PlayersAlive,
					tclSessionSeconds = snapshot.TclSessionSeconds
				},
				organizations = snapshot.Organizations.ConvertAll((OrgStatsSnapshot o) => new
				{
					organizationId = o.OrganizationId,
					name = o.Name,
					logoUrl = o.LogoUrl,
					kills = o.Kills,
					deaths = o.Deaths,
					membersOnline = o.MembersOnline,
					membersAlive = o.MembersAlive
				})
			});
			using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, url);
			request.Headers.TryAddWithoutValidation("X-Tcl-Key", key);
			request.Content = new StringContent(content, Encoding.UTF8, "application/json");
			using CancellationTokenSource cts = CancellationTokenSource.CreateLinkedTokenSource(new CancellationToken[1] { Admin.LifetimeToken });
			cts.CancelAfter(TimeSpan.FromSeconds(8.0));
			HttpResponseMessage httpResponseMessage = await HttpClient.SendAsync(request, cts.Token).ConfigureAwait(continueOnCapturedContext: false);
			if (!httpResponseMessage.IsSuccessStatusCode)
			{
				Log.Write($"TclStatsSync HTTP {(int)httpResponseMessage.StatusCode} {httpResponseMessage.ReasonPhrase}", nLog.Type.Warn);
			}
		}
		catch (OperationCanceledException)
		{
		}
		finally
		{
			PostGate.Release();
		}
	}
}
