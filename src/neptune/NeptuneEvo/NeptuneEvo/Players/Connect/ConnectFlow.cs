using System;
using System.Diagnostics;
using System.Threading;
using NeptuneEvo.Accounts;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using NeptuneEvo.Players.Models;
using Redage.SDK;

namespace NeptuneEvo.Players.Connect;

internal sealed class ConnectFlow
{
	private sealed class Scope : IDisposable
	{
		private readonly ConnectFlow? _previous;

		internal Scope(ConnectFlow flow)
		{
			_previous = Context.Value;
			Context.Value = flow;
		}

		public void Dispose()
		{
			Context.Value = _previous;
		}
	}

	private static readonly nLog Log = new nLog("ConnectFlow");

	private static readonly AsyncLocal<ConnectFlow?> Context = new AsyncLocal<ConnectFlow>();

	private readonly ExtPlayer _player;

	private readonly SessionData _session;

	private readonly Stopwatch _clock = Stopwatch.StartNew();

	private string? _timer;

	private long _deadlineMs = 180000L;

	private int _terminal;

	private string _stage = "accepted";

	internal static string CurrentId => Context.Value?.Id ?? "background";

	internal string Id { get; } = Guid.NewGuid().ToString("N");

	internal bool Failed => Volatile.Read(in _terminal) == 2;

	internal static void EnsureCurrentActive()
	{
		ConnectFlow value = Context.Value;
		if (value != null)
		{
			value._session.LifecycleToken.ThrowIfCancellationRequested();
			if (value.Failed)
			{
				throw new OperationCanceledException();
			}
		}
	}

	internal ConnectFlow(ExtPlayer player, SessionData session)
	{
		_player = player;
		_session = session;
		Stage("accepted");
		_timer = Timers.Start(5000, Pulse, isnapitask: true, ".ctor", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Connect\\ConnectFlow.cs", 41);
		SendStatus();
	}

	internal IDisposable EnterScope()
	{
		return new Scope(this);
	}

	internal void Stage(string stage)
	{
		if (!Failed)
		{
			Volatile.Write(ref _stage, stage);
		}
	}

	internal void BeginChecks()
	{
		Interlocked.Exchange(ref _deadlineMs, Math.Min(180000L, _clock.ElapsedMilliseconds + 90000));
		Stage("checks_queued");
	}

	internal void BeginAuthorization()
	{
		if (!Failed && !_session.LifecycleToken.IsCancellationRequested)
		{
			if (Interlocked.CompareExchange(ref _terminal, 0, 1) == 1)
			{
				_clock.Restart();
				_timer = Timers.Start(5000, Pulse, isnapitask: true, "BeginAuthorization", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Connect\\ConnectFlow.cs", 71);
			}
			Interlocked.Exchange(ref _deadlineMs, Math.Min(180000L, _clock.ElapsedMilliseconds + 90000));
			Stage("authorization");
			SendStatus();
		}
	}

	internal void Handoff(string stage)
	{
		if (!Failed)
		{
			Stage(stage);
			Interlocked.CompareExchange(ref _terminal, 1, 0);
			Stop();
		}
	}

	internal void EnsureActive(CancellationToken token = default(CancellationToken))
	{
		token.ThrowIfCancellationRequested();
		_session.LifecycleToken.ThrowIfCancellationRequested();
		if (Failed || _player.SessionData != _session || !_session.IsConnect)
		{
			throw new OperationCanceledException();
		}
	}

	internal void SendStatus()
	{
		Trigger.SetMainTask(() =>
		{
			if (IsLive() && Volatile.Read(in _terminal) == 0)
			{
				ClientEvents.client_connect_progress(_player, Volatile.Read(in _stage), (int)_clock.ElapsedMilliseconds);
			}
		}, "SendStatus", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Connect\\ConnectFlow.cs", 96);
	}

	private bool IsLive()
	{
		if (Main.PlayerIdToEntity.TryGetValue(_session.Value, out ExtPlayer value) && (object)value == _player && _player.Exists)
		{
			return _player.SessionData == _session;
		}
		return false;
	}

	private void Pulse()
	{
		if (Volatile.Read(in _terminal) != 0)
		{
			return;
		}
		if (!IsLive() || _session.LifecycleToken.IsCancellationRequested)
		{
			if (Volatile.Read(in _terminal) == 0)
			{
				Handoff("disconnected");
			}
			Stop();
		}
		else if (_player.IsAccountData() || _session.ConnectLoginUiReady || !_session.IsConnect)
		{
			Handoff("auth_handoff");
		}
		else if (_clock.ElapsedMilliseconds >= Interlocked.Read(in _deadlineMs))
		{
			Fail("timeout", "Проверка входа заняла слишком много времени. Переподключитесь через минуту.");
		}
		else
		{
			SendStatus();
		}
	}

	internal void Fail(string reason, string message)
	{
		if (Interlocked.Exchange(ref _terminal, 2) == 2)
		{
			return;
		}
		Log.Write($"connect={Id} player={_session.Value} generation={_session.SessionGeneration} result={reason} stage={Volatile.Read(in _stage)} elapsedMs={_clock.ElapsedMilliseconds}", nLog.Type.Warn);
		Stop();
		Trigger.SetMainTask(() =>
		{
			if (IsLive() && !_player.IsAccountData() && !_session.ConnectLoginUiReady)
			{
				_session.IsConnect = false;
				_session.CancelLifecycle();
				_player.setKick(message);
			}
		}, "Fail", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Connect\\ConnectFlow.cs", 133);
	}

	private void Stop()
	{
		string text = Interlocked.Exchange(ref _timer, null);
		if (!string.IsNullOrEmpty(text))
		{
			Timers.Stop(text);
		}
	}
}
