using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using GTANetworkAPI;
using NeptuneEvo.Chars;
using NeptuneEvo.Handles;
using NeptuneEvo.Organizations;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Utils;
using NeptuneEvo.Utils.Analytics;
using Redage.SDK;

namespace NeptuneEvo.Core;

public static class TclMapSync
{
	private sealed class PlayerSnapshot
	{
		public uint Uuid;

		public float X;

		public float Y;

		public float Z;

		public ushort Dimension;
	}

	private sealed class OrganizationSnapshot
	{
		public int OrganizationId;

		public string? Name;

		public byte R;

		public byte G;

		public byte B;

		public byte A;

		public List<PlayerSnapshot> Players = new List<PlayerSnapshot>();
	}

	private sealed class MapSnapshot
	{
		public byte ServerId;

		public List<OrganizationSnapshot> Organizations = new List<OrganizationSnapshot>();

		public int PlayerCount;
	}

	private const byte Magic = 84;

	private const byte Version = 1;

	private const int HeaderSize = 12;

	private const int PlayerSize = 20;

	private const float CoordQuantum = 0.25f;

	private static readonly nLog Log = new nLog("Core.TclMapSync");

	private static readonly SemaphoreSlim PostGate = new SemaphoreSlim(1, 1);

	private static readonly HttpClient HttpClient = TraceHttp.CreateClient(TimeSpan.FromSeconds(2.0));

	private static DateTime _lastFailLog = DateTime.MinValue;

	private static DateTime _lastSkipLog = DateTime.MinValue;

	private static volatile bool _stopped;

	private static int _exportInFlight;

	private static int _tickBusy;

	private static MapSnapshot? _pendingSnapshot;

	private static int _failStreak;

	private static long _retryAtTick;

	public static void Stop()
	{
		_stopped = true;
		Interlocked.Exchange(ref _pendingSnapshot, null);
	}

	public static void Tick()
	{
		if (Interlocked.CompareExchange(ref _tickBusy, 1, 0) != 0)
		{
			return;
		}
		try
		{
			if (_stopped || Main.TclSettings == null || !Main.TclSettings.TclMapSyncEnabled || Environment.TickCount64 < Interlocked.Read(in _retryAtTick))
			{
				return;
			}
			string url = Main.TclSettings.TclMapSyncUrl?.Trim();
			if (string.IsNullOrEmpty(url))
			{
				LogSkip("empty TclMapSyncUrl");
				return;
			}
			string key = Main.TclSettings.TclSyncKey?.Trim();
			if (string.IsNullOrEmpty(key))
			{
				LogSkip("empty TclSyncKey");
				return;
			}
			MapSnapshot snapshot = BuildSnapshot();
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
						await PostPayloadAsync(url, key, snapshot);
						MapSnapshot mapSnapshot = Interlocked.Exchange(ref _pendingSnapshot, null);
						if (mapSnapshot == null)
						{
							break;
						}
						snapshot = mapSnapshot;
					}
				}
				catch (OperationCanceledException)
				{
				}
				catch (HttpRequestException)
				{
				}
				catch (Exception ex3)
				{
					DateTime nowMsk = ServerTime.NowMsk;
					if ((nowMsk - _lastFailLog).TotalMinutes >= 2.0)
					{
						_lastFailLog = nowMsk;
						Log.Write("TclMapSync PostPayloadAsync: " + ex3.GetType().Name + ": " + ex3.Message, nLog.Type.Warn);
					}
				}
				finally
				{
					Interlocked.Exchange(ref _exportInFlight, 0);
					MapSnapshot late = Interlocked.Exchange(ref _pendingSnapshot, null);
					if (late != null && !_stopped && Interlocked.CompareExchange(ref _exportInFlight, 1, 0) == 0)
					{
						TaskQueueAdmitResult taskQueueAdmitResult2 = Trigger.SetBulkTask(async (CancellationToken cancellationToken) =>
						{
							try
							{
								if (!_stopped)
								{
									await PostPayloadAsync(url, key, late);
								}
							}
							catch
							{
							}
							finally
							{
								Interlocked.Exchange(ref _exportInFlight, 0);
							}
						}, "tcl-map-sync", default, 0, TaskQueueWorkPolicy.SingleFlightJoin, "Tick", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\TclMapSync.cs", 140);
						if (taskQueueAdmitResult2 == TaskQueueAdmitResult.Rejected || taskQueueAdmitResult2 == TaskQueueAdmitResult.Coalesced)
						{
							Interlocked.Exchange(ref _exportInFlight, 0);
						}
					}
				}
			}, "tcl-map-sync", default, 0, TaskQueueWorkPolicy.SingleFlightJoin, "Tick", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\TclMapSync.cs", 104);
			if (taskQueueAdmitResult == TaskQueueAdmitResult.Rejected || taskQueueAdmitResult == TaskQueueAdmitResult.Coalesced)
			{
				Interlocked.Exchange(ref _exportInFlight, 0);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"TclMapSync Tick: {arg}");
		}
		finally
		{
			Interlocked.Exchange(ref _tickBusy, 0);
		}
	}

	private static void LogSkip(string reason)
	{
		DateTime nowMsk = ServerTime.NowMsk;
		if (!((nowMsk - _lastSkipLog).TotalMinutes < 2.0))
		{
			_lastSkipLog = nowMsk;
			Log.Write("TclMapSync skip: " + reason, nLog.Type.Warn);
		}
	}

	private static MapSnapshot BuildSnapshot()
	{
		MapSnapshot mapSnapshot = new MapSnapshot
		{
			ServerId = (byte)Math.Clamp((int)Main.ServerNumber, 0, 255)
		};
		List<int> obj = Main.TclSettings.FamilyOrganizationIds ?? new List<int>();
		List<int> list = new List<int>();
		HashSet<int> hashSet = new HashSet<int>();
		foreach (int item in obj)
		{
			if (hashSet.Add(item))
			{
				list.Add(item);
			}
		}
		Dictionary<int, List<PlayerSnapshot>> dictionary = new Dictionary<int, List<PlayerSnapshot>>();
		foreach (int item2 in list)
		{
			dictionary[item2] = new List<PlayerSnapshot>();
		}
		PlayerWorldSnapshotCache.RefreshShard();
		foreach (PlayerWorldRecord item3 in PlayerWorldSnapshotCache.GetLiveView())
		{
			try
			{
				if (item3.LoggedIn && item3.AdminLvl < 1 && item3.OrganizationId > 0 && dictionary.TryGetValue(item3.OrganizationId, out var value))
				{
					value.Add(new PlayerSnapshot
					{
						Uuid = item3.Uuid,
						X = RoundCoord(item3.X),
						Y = RoundCoord(item3.Y),
						Z = RoundCoord(item3.Z),
						Dimension = item3.Dim
					});
				}
			}
			catch
			{
			}
		}
		int num = 0;
		foreach (int item4 in list)
		{
			OrganizationData organizationData = Manager.GetOrganizationData(item4);
			Color color = organizationData?.Color ?? new Color(128, 128, 128, 255);
			List<PlayerSnapshot> list2 = dictionary[item4];
			num += list2.Count;
			mapSnapshot.Organizations.Add(new OrganizationSnapshot
			{
				OrganizationId = item4,
				Name = (organizationData?.Name ?? $"#{item4}"),
				R = (byte)Math.Clamp(color.Red, 0, 255),
				G = (byte)Math.Clamp(color.Green, 0, 255),
				B = (byte)Math.Clamp(color.Blue, 0, 255),
				A = (byte)Math.Clamp(color.Alpha, 0, 255),
				Players = list2
			});
		}
		mapSnapshot.PlayerCount = num;
		return mapSnapshot;
	}

	private static void ResolvePosition(ExtPlayer player, out Vector3 pos, out ushort dim)
	{
		pos = player.Position;
		uint num = UpdateData.GetPlayerDimension(player);
		if (num > 65535)
		{
			num = 65535u;
		}
		dim = (ushort)num;
		if (!player.IsInVehicle || player.Vehicle == null)
		{
			return;
		}
		try
		{
			Vehicle vehicle = player.Vehicle;
			if (vehicle.Exists)
			{
				pos = vehicle.Position;
			}
		}
		catch
		{
		}
	}

	private static float RoundCoord(float value)
	{
		return (float)(Math.Round(value / 0.25f) * 0.25);
	}

	private static byte[] BuildBinary(MapSnapshot snapshot, uint unixUtcSec)
	{
		int num = snapshot.Organizations.Count;
		if (num > 255)
		{
			num = 255;
		}
		using MemoryStream memoryStream = new MemoryStream(12 + snapshot.PlayerCount * 20 + num * 64);
		using (BinaryWriter binaryWriter = new BinaryWriter(memoryStream, Encoding.UTF8, leaveOpen: true))
		{
			binaryWriter.Write((byte)84);
			binaryWriter.Write((byte)1);
			binaryWriter.Write(snapshot.ServerId);
			binaryWriter.Write((byte)num);
			binaryWriter.Write((ushort)Math.Min(snapshot.PlayerCount, 65535));
			binaryWriter.Write(unixUtcSec);
			binaryWriter.Write((ushort)0);
			int num2 = 0;
			foreach (OrganizationSnapshot organization in snapshot.Organizations)
			{
				if (num2 >= num)
				{
					break;
				}
				byte[] array = Encoding.UTF8.GetBytes(organization.Name ?? "");
				if (array.Length > 65535)
				{
					Array.Resize(ref array, 65535);
				}
				binaryWriter.Write(organization.OrganizationId);
				binaryWriter.Write(organization.R);
				binaryWriter.Write(organization.G);
				binaryWriter.Write(organization.B);
				binaryWriter.Write(organization.A);
				binaryWriter.Write((ushort)array.Length);
				binaryWriter.Write(array);
				binaryWriter.Write((ushort)Math.Min(organization.Players.Count, 65535));
				int num3 = 0;
				foreach (PlayerSnapshot player in organization.Players)
				{
					if (num3 >= 65535)
					{
						break;
					}
					binaryWriter.Write(player.Uuid);
					binaryWriter.Write(player.X);
					binaryWriter.Write(player.Y);
					binaryWriter.Write(player.Z);
					binaryWriter.Write(player.Dimension);
					binaryWriter.Write((ushort)0);
					num3++;
				}
				num2++;
			}
			binaryWriter.Flush();
		}
		return memoryStream.ToArray();
	}

	private static async Task PostPayloadAsync(string baseUrl, string key, MapSnapshot snapshot)
	{
		if (_stopped || Admin.IsServerStoping || !(await PostGate.WaitAsync(0).ConfigureAwait(continueOnCapturedContext: false)))
		{
			return;
		}
		try
		{
			await PostPayloadCoreAsync(baseUrl, key, snapshot).ConfigureAwait(continueOnCapturedContext: false);
		}
		finally
		{
			PostGate.Release();
		}
	}

	private static async Task PostPayloadCoreAsync(string baseUrl, string key, MapSnapshot snapshot)
	{
		if (_stopped || Admin.IsServerStoping)
		{
			return;
		}
		uint unixUtcSec = (uint)DateTimeOffset.UtcNow.ToUnixTimeSeconds();
		byte[] content = BuildBinary(snapshot, unixUtcSec);
		string arg = (baseUrl.Contains("?") ? "&" : "?");
		string requestUri = $"{baseUrl}{arg}server={snapshot.ServerId}";
		using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, requestUri);
		request.Headers.TryAddWithoutValidation("X-Tcl-Key", key);
		request.Content = new ByteArrayContent(content);
		request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
		HttpResponseMessage httpResponseMessage;
		try
		{
			using CancellationTokenSource cts = CancellationTokenSource.CreateLinkedTokenSource(new CancellationToken[1] { Admin.LifetimeToken });
			cts.CancelAfter(TimeSpan.FromSeconds(2.0));
			httpResponseMessage = await HttpClient.SendAsync(request, cts.Token).ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (OperationCanceledException)
		{
			BackOff();
			return;
		}
		catch (HttpRequestException)
		{
			BackOff();
			return;
		}
		using (httpResponseMessage)
		{
			if (httpResponseMessage.IsSuccessStatusCode)
			{
				Interlocked.Exchange(ref _failStreak, 0);
			}
			else
			{
				BackOff();
			}
			if (!httpResponseMessage.IsSuccessStatusCode)
			{
				Log.Write($"TclMapSync HTTP {(int)httpResponseMessage.StatusCode} {httpResponseMessage.ReasonPhrase}", nLog.Type.Warn);
			}
		}
	}

	private static void BackOff()
	{
		int num = Math.Min(Interlocked.Increment(ref _failStreak), 5);
		Interlocked.Exchange(ref _retryAtTick, Environment.TickCount64 + Math.Min(60000L, 2000L << num));
	}
}
