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
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Utils;
using NeptuneEvo.Utils.Analytics;
using Redage.SDK;

namespace NeptuneEvo.Core;

public static class PlayersOnlineSync
{
	private sealed class OnlineSnapshot
	{
		public float UptimeSeconds;

		public List<PlayerWorldRecord> Players = new List<PlayerWorldRecord>();
	}

	private const int HeaderSize = 6;

	private const int PlayerSize = 32;

	internal const string FpsDataKeyPublic = "PlayersOnline.Fps";

	internal const string ViewPosKeyPublic = "PlayersOnline.ViewPos";

	internal const string ViewHeadingKeyPublic = "PlayersOnline.ViewHeading";

	internal const string ViewAtKeyPublic = "PlayersOnline.ViewAt";

	internal const double ViewTtlSecondsPublic = 1.5;

	private static readonly nLog Log = new nLog("Core.PlayersOnlineSync");

	private static readonly SemaphoreSlim PostGate = new SemaphoreSlim(1, 1);

	private static readonly HttpClient HttpClient = TraceHttp.CreateTelemetryClient();

	private static readonly DateTime StartedUtc = ServerTime.NowMsk;

	private static DateTime _lastFailLog = DateTime.MinValue;

	private static volatile bool _stopped;

	private static int _exportInFlight;

	private static int _tickBusy;

	private static OnlineSnapshot? _pendingSnapshot;

	private static long _lastEncodeMs;

	private static long _lastHttpMs;

	private static long _lastPublishTick;

	private static int _failStreak;

	private static long _retryAtTick;

	public static long LastEncodeMs => Interlocked.Read(in _lastEncodeMs);

	public static long LastHttpMs => Interlocked.Read(in _lastHttpMs);

	public static long LastPublishAgeMs
	{
		get
		{
			long num = Interlocked.Read(in _lastPublishTick);
			if (num > 0)
			{
				return Math.Max(0L, Environment.TickCount64 - num);
			}
			return 0L;
		}
	}

	public static void Stop()
	{
		_stopped = true;
		Interlocked.Exchange(ref _pendingSnapshot, null);
	}

	[CustomEvent("server.playersOnline.fps")]
	public static void OnClientFps(ExtPlayer player, int fps)
	{
		if (!InboundArgs.server_playersOnline_fpsArgs.TryParse(new object[1] { fps }, out var dto, out var _))
		{
			return;
		}
		fps = dto.A0;
		try
		{
			if (!(player == null) && player.Exists)
			{
				byte b = ClampToByte(fps);
				player.SetData("PlayersOnline.Fps", b);
				SessionData sessionData = player.GetSessionData();
				if (sessionData != null)
				{
					sessionData.LastClientHeartbeatAt = DateTime.UtcNow;
				}
				PlayerWorldSnapshotCache.SetFps(player.Value, b);
			}
		}
		catch
		{
		}
	}

	[CustomEvent("server.playersOnline.view")]
	public static void OnClientView(ExtPlayer player, float x, float y, float z, float heading)
	{
		if (!InboundArgs.server_playersOnline_viewArgs.TryParse(new object[4] { x, y, z, heading }, out var dto, out var _))
		{
			return;
		}
		x = dto.A0;
		y = dto.A1;
		z = dto.A2;
		heading = dto.A3;
		try
		{
			if (!(player == null) && player.Exists && !float.IsNaN(x) && !float.IsNaN(y) && !float.IsNaN(z) && !float.IsNaN(heading) && !float.IsInfinity(x) && !float.IsInfinity(y) && !float.IsInfinity(z) && !float.IsInfinity(heading))
			{
				player.SetData("PlayersOnline.ViewPos", new Vector3(x, y, z));
				player.SetData("PlayersOnline.ViewHeading", heading);
				player.SetData("PlayersOnline.ViewAt", ServerTime.NowMsk);
				uint num = UpdateData.GetPlayerDimension(player);
				if (num > 65535)
				{
					num = 65535u;
				}
				PlayerWorldSnapshotCache.SetView(player.Value, x, y, z, heading, (ushort)num);
			}
		}
		catch
		{
		}
	}

	public static void ClearViewData(ExtPlayer player)
	{
		try
		{
			if (!(player == null) && player.Exists)
			{
				if (player.HasData("PlayersOnline.ViewPos"))
				{
					player.ResetData("PlayersOnline.ViewPos");
				}
				if (player.HasData("PlayersOnline.ViewHeading"))
				{
					player.ResetData("PlayersOnline.ViewHeading");
				}
				if (player.HasData("PlayersOnline.ViewAt"))
				{
					player.ResetData("PlayersOnline.ViewAt");
				}
				PlayerWorldSnapshotCache.UpsertFromPlayer(player);
			}
		}
		catch
		{
		}
	}

	public static void Tick()
	{
		if (Interlocked.CompareExchange(ref _tickBusy, 1, 0) != 0)
		{
			return;
		}
		try
		{
			if (_stopped || Main.PlayersOnlineSettings == null || !Main.PlayersOnlineSettings.Enabled)
			{
				return;
			}
			string url = Main.PlayersOnlineSettings.SyncUrl?.Trim();
			if (string.IsNullOrEmpty(url))
			{
				return;
			}
			string key = Main.PlayersOnlineSettings.SyncKey?.Trim();
			if (string.IsNullOrEmpty(key) || Environment.TickCount64 < Interlocked.Read(in _retryAtTick))
			{
				return;
			}
			PlayerWorldSnapshotCache.RefreshShard();
			OnlineSnapshot snapshot = new OnlineSnapshot
			{
				UptimeSeconds = (float)(ServerTime.NowMsk - StartedUtc).TotalSeconds,
				Players = PlayerWorldSnapshotCache.CaptureImmutable()
			};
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
						OnlineSnapshot onlineSnapshot = Interlocked.Exchange(ref _pendingSnapshot, null);
						if (onlineSnapshot == null)
						{
							break;
						}
						snapshot = onlineSnapshot;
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
						Log.Write("PlayersOnlineSync PostSnapshotAsync: " + ex3.GetType().Name + ": " + ex3.Message, nLog.Type.Warn);
					}
				}
				finally
				{
					Interlocked.Exchange(ref _exportInFlight, 0);
					OnlineSnapshot late = Interlocked.Exchange(ref _pendingSnapshot, null);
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
						}, "players-online-sync", default, 0, TaskQueueWorkPolicy.SingleFlightJoin, "Tick", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\PlayersOnlineSync.cs", 215);
						if (taskQueueAdmitResult2 == TaskQueueAdmitResult.Rejected || taskQueueAdmitResult2 == TaskQueueAdmitResult.Coalesced)
						{
							Interlocked.Exchange(ref _exportInFlight, 0);
						}
					}
				}
			}, "players-online-sync", default, 0, TaskQueueWorkPolicy.SingleFlightJoin, "Tick", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\PlayersOnlineSync.cs", 179);
			if (taskQueueAdmitResult == TaskQueueAdmitResult.Rejected || taskQueueAdmitResult == TaskQueueAdmitResult.Coalesced)
			{
				Interlocked.Exchange(ref _exportInFlight, 0);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"PlayersOnlineSync Tick: {arg}");
		}
		finally
		{
			Interlocked.Exchange(ref _tickBusy, 0);
		}
	}

	private static void BackOff()
	{
		int num = Math.Min(Interlocked.Increment(ref _failStreak), 5);
		Interlocked.Exchange(ref _retryAtTick, Environment.TickCount64 + Math.Min(60000L, 2000L << num));
	}

	private static byte[] EncodeSnapshot(OnlineSnapshot snapshot)
	{
		long tickCount = Environment.TickCount64;
		using MemoryStream memoryStream = new MemoryStream(6 + snapshot.Players.Count * 32);
		using (BinaryWriter binaryWriter = new BinaryWriter(memoryStream, Encoding.UTF8, leaveOpen: true))
		{
			binaryWriter.Write((byte)80);
			binaryWriter.Write((byte)1);
			binaryWriter.Write(snapshot.UptimeSeconds);
			foreach (PlayerWorldRecord player in snapshot.Players)
			{
				binaryWriter.Write(player.Uuid);
				binaryWriter.Write(player.X);
				binaryWriter.Write(player.Y);
				binaryWriter.Write(player.Z);
				binaryWriter.Write(player.Heading);
				binaryWriter.Write(player.Dim);
				binaryWriter.Write(player.Dyn);
				binaryWriter.Write(player.VehId);
				binaryWriter.Write(player.Ping);
				binaryWriter.Write(player.Health);
				binaryWriter.Write(player.Armor);
				binaryWriter.Write(player.Fps);
				binaryWriter.Write(player.PacketLoss);
			}
			binaryWriter.Flush();
		}
		Interlocked.Exchange(ref _lastEncodeMs, Environment.TickCount64 - tickCount);
		return memoryStream.ToArray();
	}

	private static async Task PostSnapshotAsync(string baseUrl, string key, OnlineSnapshot snapshot)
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
			byte[] content = EncodeSnapshot(snapshot);
			string arg = (baseUrl.Contains("?") ? "&" : "?");
			string requestUri = $"{baseUrl}{arg}server={Main.ServerNumber}";
			using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, requestUri);
			string value = Guid.NewGuid().ToString("N");
			request.Headers.TryAddWithoutValidation("X-Request-ID", value);
			request.Headers.TryAddWithoutValidation("X-PlayersOnline-Key", key);
			request.Content = new ByteArrayContent(content);
			request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
			long httpStarted = Environment.TickCount64;
			HttpResponseMessage httpResponseMessage;
			try
			{
				using CancellationTokenSource cts = CancellationTokenSource.CreateLinkedTokenSource(new CancellationToken[1] { Admin.LifetimeToken });
				cts.CancelAfter(TimeSpan.FromSeconds(8.0));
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
			finally
			{
				Interlocked.Exchange(ref _lastHttpMs, Environment.TickCount64 - httpStarted);
			}
			using (httpResponseMessage)
			{
				if (httpResponseMessage.IsSuccessStatusCode)
				{
					Interlocked.Exchange(ref _failStreak, 0);
					return;
				}
				BackOff();
				DateTime nowMsk = ServerTime.NowMsk;
				if ((nowMsk - _lastFailLog).TotalMinutes >= 2.0)
				{
					_lastFailLog = nowMsk;
					Log.Write($"PlayersOnlineSync HTTP {(int)httpResponseMessage.StatusCode}", nLog.Type.Warn);
				}
			}
		}
		finally
		{
			PostGate.Release();
		}
	}

	private static void LogTransportFailure(string reason, string url, string requestId)
	{
		DateTime nowMsk = ServerTime.NowMsk;
		if (!((nowMsk - _lastFailLog).TotalMinutes < 2.0))
		{
			_lastFailLog = nowMsk;
			string text = (Uri.TryCreate(url, UriKind.Absolute, out Uri result) ? result.AbsolutePath : "invalid_route");
			Log.Write("PlayersOnlineSync failure=" + reason + " route=" + text + " request=" + requestId, nLog.Type.Warn);
		}
	}

	private static byte ClampToByte(int value)
	{
		if (value <= 0)
		{
			return 0;
		}
		if (value >= 255)
		{
			return byte.MaxValue;
		}
		return (byte)value;
	}
}
