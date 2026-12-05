using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Text.RegularExpressions;
using System.Threading;
using NeptuneEvo.Utils;
using Redage.SDK;

namespace NeptuneEvo.Core;

public static class ServerBootCoordinator
{
	private sealed class DeferredHandler
	{
		public string Id = "";

		public Action Action = () =>
		{
		};

		public ServerBootHandlerStage Stage;

		public int Priority;
	}

	private static readonly nLog Log = new nLog("Core.ServerBootCoordinator");

	private static readonly object Sync = new object();

	private static readonly List<DeferredHandler> Deferred = new List<DeferredHandler>();

	private static readonly HashSet<string> DeferredIds = new HashSet<string>(StringComparer.Ordinal);

	private const string ExpectedResource = "NeptuneEvo";

	private const int ResourceStartExTimeoutMs = 1800000;

	private const int BootDeadlineMs = 2700000;

	private const int NetworkReadyTimeoutMs = 1800000;

	private const int NetworkPollMs = 100;

	private const int DefaultGamePort = 22005;

	private static ServerBootPhase _phase;

	private static long _startedAt;

	private static string _failure = "";

	private static Action? _deferredBoot;

	private static Timer? _resourceStartExTimer;

	private static Timer? _bootDeadlineTimer;

	private static Timer? _networkPollTimer;

	private static int _resourceStartExSeen;

	private static int _handlerCount;

	private static string _handlerOrderHash = "";

	private static int _gamePort = 22005;

	private static int _networkReleaseArmed;

	private static List<DeferredHandler>? _resourceQueue;

	private static int _resourceIndex;

	public static ServerBootPhase Phase
	{
		get
		{
			lock (Sync)
			{
				return _phase;
			}
		}
	}

	public static string Failure
	{
		get
		{
			lock (Sync)
			{
				return _failure;
			}
		}
	}

	public static int DeferredHandlerCount
	{
		get
		{
			lock (Sync)
			{
				return _handlerCount;
			}
		}
	}

	public static string HandlerOrderHash
	{
		get
		{
			lock (Sync)
			{
				return _handlerOrderHash;
			}
		}
	}

	public static bool IsCancelled
	{
		get
		{
			lock (Sync)
			{
				return _phase == ServerBootPhase.Failed || _phase == ServerBootPhase.Stopping;
			}
		}
	}

	public static bool BeginBootstrap()
	{
		lock (Sync)
		{
			if (_phase != ServerBootPhase.Cold)
			{
				return false;
			}
			_phase = ServerBootPhase.Bootstrap;
			_startedAt = Environment.TickCount64;
			_failure = "";
			_deferredBoot = null;
			_resourceStartExSeen = 0;
			_handlerCount = 0;
			_handlerOrderHash = "";
			Deferred.Clear();
			DeferredIds.Clear();
			Interlocked.Exchange(ref _networkReleaseArmed, 0);
			_gamePort = ReadGamePortFromConf();
		}
		LogPhase(ServerBootPhase.Bootstrap);
		return true;
	}

	public static void WaitForEngine(Action deferredBoot)
	{
		if (deferredBoot == null)
		{
			throw new ArgumentNullException("deferredBoot");
		}
		lock (Sync)
		{
			if (_phase != ServerBootPhase.Bootstrap)
			{
				throw new InvalidOperationException($"boot phase {_phase}");
			}
			_phase = ServerBootPhase.WaitingForEngine;
			_deferredBoot = deferredBoot;
			ArmResourceStartExTimerLocked();
		}
		LogPhase(ServerBootPhase.WaitingForEngine);
		MemoryProbe.Checkpoint("resource.returned");
	}

	public static void ReleaseAfterResourceStart(string resourceName)
	{
		Action action = null;
		lock (Sync)
		{
			if (!string.Equals(resourceName, "NeptuneEvo", StringComparison.OrdinalIgnoreCase))
			{
				Log.Write("ignored ResourceStartEx resource=" + resourceName + " expected=NeptuneEvo", nLog.Type.Warn);
				return;
			}
			if (_phase != ServerBootPhase.WaitingForEngine)
			{
				if (_resourceStartExSeen > 0)
				{
					Log.Write($"duplicate ResourceStartEx resource={resourceName} phase={_phase}", nLog.Type.Warn);
				}
				return;
			}
			_resourceStartExSeen++;
			action = _deferredBoot;
			DisarmResourceStartExTimerLocked();
			ArmBootDeadlineTimerLocked();
			_phase = ServerBootPhase.WaitingForNetwork;
		}
		if (action != null)
		{
			Log.Write($"resource={resourceName} lifecycle complete handlers={DeferredHandlerCount}");
			LogPhase(ServerBootPhase.WaitingForNetwork);
			MemoryProbe.Checkpoint("waitingForNetwork");
			MainThreadLagTracker.SetBootQuiet(quiet: true);
			MainThreadFreezeWatchdog.SetBusySuppress(suppress: true);
			ArmNetworkPoll(action);
		}
	}

	private static void ArmNetworkPoll(Action deferredBoot)
	{
		DisarmNetworkPollTimer();
		long armedAt = Environment.TickCount64;
		_networkPollTimer = new Timer((object? _) =>
		{
			try
			{
				bool flag = false;
				lock (Sync)
				{
					if (_phase != ServerBootPhase.WaitingForNetwork)
					{
						return;
					}
					if (Environment.TickCount64 - armedAt >= 1800000)
					{
						flag = true;
					}
				}
				if (flag)
				{
					Fail($"networkReadyTimeout waitedMs={Environment.TickCount64 - armedAt} limitMs={1800000} port={_gamePort}");
				}
				else if (IsGamePortListening(_gamePort) && Interlocked.CompareExchange(ref _networkReleaseArmed, 1, 0) == 0)
				{
					DisarmNetworkPollTimer();
					Log.Write($"network.ready port={_gamePort}");
					MemoryProbe.Checkpoint("network.ready");
					Trigger.SetMainTask(() =>
					{
						RunDeferredBoot(deferredBoot);
					}, "ArmNetworkPoll", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\ServerBootCoordinator.cs", 223);
				}
			}
			catch (Exception arg)
			{
				Log.Write($"network poll Exception: {arg}", nLog.Type.Error);
			}
		}, null, 100, 100);
	}

	private static bool IsGamePortListening(int port)
	{
		try
		{
			IPGlobalProperties iPGlobalProperties = IPGlobalProperties.GetIPGlobalProperties();
			if (iPGlobalProperties.GetActiveUdpListeners().Any((IPEndPoint ep) => ep.Port == port))
			{
				return true;
			}
			if (iPGlobalProperties.GetActiveTcpListeners().Any((IPEndPoint ep) => ep.Port == port))
			{
				return true;
			}
		}
		catch
		{
		}
		return false;
	}

	private static int ReadGamePortFromConf()
	{
		try
		{
			string[] array = new string[3]
			{
				Path.Combine(Directory.GetCurrentDirectory(), "conf.json"),
				Path.Combine(AppDomain.CurrentDomain.BaseDirectory ?? ".", "conf.json"),
				Path.Combine(AppDomain.CurrentDomain.BaseDirectory ?? ".", "..", "..", "..", "..", "conf.json")
			};
			foreach (string path in array)
			{
				if (File.Exists(path))
				{
					Match match = Regex.Match(File.ReadAllText(path), "\"port\"\\s*:\\s*(\\d+)", RegexOptions.IgnoreCase);
					if (match.Success && int.TryParse(match.Groups[1].Value, out var result) && result > 0 && result < 65536)
					{
						return result;
					}
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("ReadGamePortFromConf Exception: " + ex.Message, nLog.Type.Warn);
		}
		return 22005;
	}

	public static bool DeferResourceStart(string id, Action action)
	{
		return DeferResourceStart(id, action, ClassifyStage(id), 100);
	}

	public static bool DeferResourceStart(string id, Action action, ServerBootHandlerStage stage, int priority)
	{
		if (action == null)
		{
			return true;
		}
		if (string.IsNullOrEmpty(id))
		{
			throw new ArgumentException("id required", "id");
		}
		lock (Sync)
		{
			if (_phase == ServerBootPhase.ResourceHandlers || _phase == ServerBootPhase.Ready)
			{
				return false;
			}
			if (_phase == ServerBootPhase.Failed || _phase == ServerBootPhase.Stopping)
			{
				return true;
			}
			if (!DeferredIds.Add(id))
			{
				string text = "duplicate resourceStart id=" + id;
				_phase = ServerBootPhase.Failed;
				_failure = text;
				DisarmAllTimersLocked();
				Log.Write(text, nLog.Type.Error);
				MemoryProbe.Checkpoint("server.failed");
				WorldBootGate.Fail(text);
				return true;
			}
			Deferred.Add(new DeferredHandler
			{
				Id = id,
				Action = action,
				Stage = stage,
				Priority = priority
			});
			return true;
		}
	}

	public static void ThrowIfCancelled(string stage)
	{
		if (!IsCancelled)
		{
			return;
		}
		throw new InvalidOperationException("boot cancelled before " + stage + ": " + Failure);
	}

	public static void RunResourceStarts()
	{
		while (!RunNextResourceStart())
		{
		}
	}

	public static bool RunNextResourceStart()
	{
		ThrowIfCancelled("resources");
		if (_resourceQueue == null)
		{
			lock (Sync)
			{
				if (_phase != ServerBootPhase.CoreInitializing && _phase != ServerBootPhase.ResourceHandlers)
				{
					throw new InvalidOperationException($"resource handlers phase {_phase}");
				}
				if (_phase == ServerBootPhase.CoreInitializing)
				{
					_phase = ServerBootPhase.ResourceHandlers;
					Deferred.Sort(CompareHandlers);
					_resourceQueue = new List<DeferredHandler>(Deferred);
					_resourceIndex = 0;
					_handlerCount = _resourceQueue.Count;
					_handlerOrderHash = ComputeOrderHash(_resourceQueue);
					Deferred.Clear();
					DeferredIds.Clear();
					LogPhase(ServerBootPhase.ResourceHandlers);
					Log.Write($"resourceStarts count={_resourceQueue.Count} orderHash={_handlerOrderHash} deadlineMs={2700000}");
				}
			}
		}
		if (_resourceQueue == null || _resourceIndex >= _resourceQueue.Count)
		{
			return true;
		}
		DeferredHandler deferredHandler = _resourceQueue[_resourceIndex++];
		ThrowIfCancelled("resources");
		MainThreadFlightTracker.TouchMainHeartbeat();
		try
		{
			deferredHandler.Action();
		}
		catch (Exception exception)
		{
			Fail("resourceStart:" + deferredHandler.Id, exception);
			return true;
		}
		MainThreadFlightTracker.TouchMainHeartbeat();
		MainThreadDispatcher.PumpFromMain(16, 64);
		return _resourceIndex >= _resourceQueue.Count;
	}

	public static void Complete()
	{
		lock (Sync)
		{
			if (_phase != ServerBootPhase.ResourceHandlers)
			{
				throw new InvalidOperationException($"complete phase {_phase}");
			}
			if (!string.IsNullOrEmpty(_failure))
			{
				throw new InvalidOperationException("complete after failure: " + _failure);
			}
			_phase = ServerBootPhase.Ready;
			DisarmAllTimersLocked();
		}
		LogPhase(ServerBootPhase.Ready);
		MemoryProbe.Checkpoint("server.ready");
		MainThreadFlightTracker.TouchMainHeartbeat();
	}

	public static void ReleaseBootQuiet()
	{
		MainThreadLagTracker.SetBootQuiet(quiet: false);
		MainThreadFreezeWatchdog.SetBusySuppress(suppress: false);
		MainThreadFlightTracker.TouchMainHeartbeat();
	}

	public static void Stage(string stage)
	{
		ThrowIfCancelled(stage);
		long num = ((_startedAt == 0L) ? 0 : Math.Max(0L, Environment.TickCount64 - _startedAt));
		Log.Write($"stage={stage} phase={Phase} elapsed={num}ms");
		MemoryProbe.Checkpoint("boot." + stage);
	}

	public static void Fail(string stage, Exception exception)
	{
		lock (Sync)
		{
			if (_phase == ServerBootPhase.Stopping || _phase == ServerBootPhase.Failed)
			{
				return;
			}
			_phase = ServerBootPhase.Failed;
			_failure = stage + ": " + exception.GetType().Name + ": " + exception.Message;
			DisarmAllTimersLocked();
		}
		Log.Write($"Server boot failed stage={stage}: {exception}", nLog.Type.Error);
		MemoryProbe.Checkpoint("server.failed");
		MainThreadLagTracker.SetBootQuiet(quiet: false);
		MainThreadFreezeWatchdog.SetBusySuppress(suppress: false);
		WorldBootGate.Fail(_failure);
	}

	public static void Fail(string reason)
	{
		lock (Sync)
		{
			if (_phase == ServerBootPhase.Stopping || _phase == ServerBootPhase.Failed)
			{
				return;
			}
			_phase = ServerBootPhase.Failed;
			_failure = (string.IsNullOrEmpty(reason) ? "boot_failed" : reason);
			DisarmAllTimersLocked();
		}
		Log.Write("Server boot failed: " + _failure, nLog.Type.Error);
		MemoryProbe.Checkpoint("server.failed");
		MainThreadLagTracker.SetBootQuiet(quiet: false);
		MainThreadFreezeWatchdog.SetBusySuppress(suppress: false);
		WorldBootGate.Fail(_failure);
	}

	public static void NotifyExternalFail(string failure)
	{
		lock (Sync)
		{
			if (_phase == ServerBootPhase.Stopping || _phase == ServerBootPhase.Failed || _phase == ServerBootPhase.Ready)
			{
				return;
			}
			_phase = ServerBootPhase.Failed;
			_failure = (string.IsNullOrEmpty(failure) ? "boot_failed" : failure);
			DisarmAllTimersLocked();
		}
		Log.Write("Server boot external fail: " + _failure, nLog.Type.Error);
		MemoryProbe.Checkpoint("server.failed");
		MainThreadLagTracker.SetBootQuiet(quiet: false);
		MainThreadFreezeWatchdog.SetBusySuppress(suppress: false);
	}

	public static void Stop()
	{
		lock (Sync)
		{
			_phase = ServerBootPhase.Stopping;
			Deferred.Clear();
			DeferredIds.Clear();
			_deferredBoot = null;
			DisarmAllTimersLocked();
		}
		MainThreadLagTracker.SetBootQuiet(quiet: false);
		MainThreadFreezeWatchdog.SetBusySuppress(suppress: false);
		LogPhase(ServerBootPhase.Stopping);
		Log.Write("process-lifetime stop; full process restart required", nLog.Type.Warn);
	}

	private static void RunDeferredBoot(Action deferredBoot)
	{
		lock (Sync)
		{
			if (_phase != ServerBootPhase.WaitingForNetwork)
			{
				return;
			}
			_phase = ServerBootPhase.CoreInitializing;
			_deferredBoot = null;
			DisarmNetworkPollTimerLocked();
		}
		LogPhase(ServerBootPhase.CoreInitializing);
		MemoryProbe.Checkpoint("deferredBoot.begin");
		MainThreadLagTracker.SetBootQuiet(quiet: true);
		try
		{
			deferredBoot();
		}
		catch (Exception exception)
		{
			Fail("core", exception);
		}
	}

	private static void ArmResourceStartExTimerLocked()
	{
		DisarmResourceStartExTimerLocked();
		_resourceStartExTimer = new Timer((object? _) =>
		{
			Fail("resourceStartExTimeout");
		}, null, 1800000, -1);
	}

	private static void ArmBootDeadlineTimerLocked()
	{
		DisarmBootDeadlineTimerLocked();
		_bootDeadlineTimer = new Timer((object? _) =>
		{
			Fail("bootDeadline");
		}, null, 2700000, -1);
	}

	private static void DisarmResourceStartExTimerLocked()
	{
		_resourceStartExTimer?.Dispose();
		_resourceStartExTimer = null;
	}

	private static void DisarmBootDeadlineTimerLocked()
	{
		_bootDeadlineTimer?.Dispose();
		_bootDeadlineTimer = null;
	}

	private static void DisarmNetworkPollTimer()
	{
		lock (Sync)
		{
			DisarmNetworkPollTimerLocked();
		}
	}

	private static void DisarmNetworkPollTimerLocked()
	{
		_networkPollTimer?.Dispose();
		_networkPollTimer = null;
	}

	private static void DisarmAllTimersLocked()
	{
		DisarmResourceStartExTimerLocked();
		DisarmBootDeadlineTimerLocked();
		DisarmNetworkPollTimerLocked();
	}

	private static int CompareHandlers(DeferredHandler a, DeferredHandler b)
	{
		int stage = (int)a.Stage;
		int num = stage.CompareTo((int)b.Stage);
		if (num != 0)
		{
			return num;
		}
		int num2 = a.Priority.CompareTo(b.Priority);
		if (num2 != 0)
		{
			return num2;
		}
		return string.CompareOrdinal(a.Id, b.Id);
	}

	private static string ComputeOrderHash(List<DeferredHandler> actions)
	{
		int num = 17;
		foreach (DeferredHandler action in actions)
		{
			num = num * 31 + StringComparer.Ordinal.GetHashCode(action.Id);
		}
		return num.ToString("x8");
	}

	private static ServerBootHandlerStage ClassifyStage(string id)
	{
		if (id.Contains(".Functions.", StringComparison.Ordinal) || id.Contains(".Core.", StringComparison.Ordinal) || id.Contains(".Voice.", StringComparison.Ordinal) || id.Contains(".Chars.", StringComparison.Ordinal) || id.Contains(".MoneySystem.", StringComparison.Ordinal) || id.Contains(".Atms.", StringComparison.Ordinal) || id.Contains(".Audio.", StringComparison.Ordinal))
		{
			return ServerBootHandlerStage.Infrastructure;
		}
		if (id.Contains(".Fractions.", StringComparison.Ordinal) || id.Contains(".Organizations.", StringComparison.Ordinal) || id.Contains(".Houses.", StringComparison.Ordinal) || id.Contains(".World.", StringComparison.Ordinal) || id.Contains(".Businesses.", StringComparison.Ordinal) || id.Contains(".VehicleModel.", StringComparison.Ordinal))
		{
			return ServerBootHandlerStage.World;
		}
		if (id.Contains(".Jobs.", StringComparison.Ordinal))
		{
			return ServerBootHandlerStage.Jobs;
		}
		if (id.Contains(".Events.", StringComparison.Ordinal) || id.Contains(".Quests.", StringComparison.Ordinal) || id.Contains(".PedSystem.", StringComparison.Ordinal) || id.Contains(".Inventory.", StringComparison.Ordinal) || id.Contains(".Table.", StringComparison.Ordinal) || id.Contains(".SoundSystem.", StringComparison.Ordinal))
		{
			return ServerBootHandlerStage.Events;
		}
		return ServerBootHandlerStage.Services;
	}

	private static void LogPhase(ServerBootPhase phase)
	{
		long num = ((_startedAt == 0L) ? 0 : Math.Max(0L, Environment.TickCount64 - _startedAt));
		Log.Write($"phase={phase} elapsed={num}ms");
	}
}
