using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using GTANetworkAPI;
using NeptuneEvo.Character;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using Redage.SDK;

namespace NeptuneEvo.Voice;

public static class VoicePeerRegistry
{
	private static readonly nLog Log = new nLog("Voice.PeerRegistry");

	private const float MaxProximityKeepAlive = 20f;

	private const float MaxProximityKeepAliveSq = 400f;

	private static readonly ConcurrentDictionary<int, ConcurrentDictionary<int, int>> _outgoing = new ConcurrentDictionary<int, ConcurrentDictionary<int, int>>();

	private static readonly ConcurrentDictionary<int, ConcurrentDictionary<int, byte>> _incoming = new ConcurrentDictionary<int, ConcurrentDictionary<int, byte>>();

	private static readonly SyncKeyedGate SpeakerGates = new SyncKeyedGate();

	private static IEnumerator<KeyValuePair<int, ConcurrentDictionary<int, int>>>? _sweepSpeakers;

	private static IEnumerator<KeyValuePair<int, int>>? _sweepListeners;

	private static ConcurrentDictionary<int, int>? _sweepInner;

	private static int _sweepSpeaker;

	private static long _sweepStartedAt;

	private static long _sweepCycles;

	public static long SweepAgeMs
	{
		get
		{
			if (_sweepSpeakers != null)
			{
				return Math.Max(0L, Environment.TickCount64 - _sweepStartedAt);
			}
			return 0L;
		}
	}

	public static long SweepCycles => _sweepCycles;

	private static IDisposable AcquireSpeaker(int speakerId)
	{
		return SpeakerGates.Acquire(speakerId.ToString());
	}

	private static void RunOnMain(Action action)
	{
		if (Thread.CurrentThread.Name == "Main")
		{
			action();
		}
		else
		{
			Trigger.SetMainTask(action, "RunOnMain", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Voice\\VoicePeerRegistry.cs", 53);
		}
	}

	public static void Connect(ExtPlayer speaker, ExtPlayer listener, VoiceEdgeKind kind)
	{
		if (speaker == null || listener == null || !speaker.Exists || !listener.Exists || kind == VoiceEdgeKind.None)
		{
			return;
		}
		int spk = speaker.Value;
		int lst = listener.Value;
		if (spk == lst)
		{
			return;
		}
		bool flag = false;
		bool flag2 = false;
		using (AcquireSpeaker(spk))
		{
			ConcurrentDictionary<int, int> orAdd = _outgoing.GetOrAdd(spk, (int _) => new ConcurrentDictionary<int, int>());
			int num = (orAdd.TryGetValue(lst, out var value) ? value : 0);
			int num2 = num | (int)kind;
			if (num == num2)
			{
				flag2 = (kind & VoiceEdgeKind.Proximity) != 0;
				if (!flag2)
				{
					return;
				}
			}
			else
			{
				orAdd[lst] = num2;
				flag = num == 0;
			}
		}
		if (flag)
		{
			_incoming.GetOrAdd(lst, (int _) => new ConcurrentDictionary<int, byte>())[spk] = 1;
		}
		if (!(flag | flag2))
		{
			return;
		}
		RunOnMain(() =>
		{
			try
			{
				if (speaker != null && listener != null && speaker.Exists && listener.Exists)
				{
					speaker.EnableVoiceTo(listener);
				}
			}
			catch (Exception arg)
			{
				Log.Write($"Connect EnableVoiceTo({spk}->{lst}) Exception: {arg}");
			}
		});
	}

	public static void Disconnect(ExtPlayer speaker, ExtPlayer listener, VoiceEdgeKind kind, bool notifyPeers = false)
	{
		if (!(speaker == null) && !(listener == null))
		{
			DisconnectById(speaker.Value, listener.Value, kind, speaker, listener, notifyPeers);
		}
	}

	public static void Disconnect(int speakerId, int listenerId, VoiceEdgeKind kind, bool notifyPeers = false)
	{
		DisconnectById(speakerId, listenerId, kind, null, null, notifyPeers);
	}

	private static void DisconnectById(int spk, int lst, VoiceEdgeKind kind, ExtPlayer? speakerHint, ExtPlayer? listenerHint, bool notifyPeers = false, ConcurrentDictionary<int, int>? expectedInner = null)
	{
		if (kind == VoiceEdgeKind.None)
		{
			return;
		}
		int num = (int)kind;
		bool flag = false;
		using (AcquireSpeaker(spk))
		{
			if (!_outgoing.TryGetValue(spk, out ConcurrentDictionary<int, int> value) || (expectedInner != null && value != expectedInner) || !value.TryGetValue(lst, out var value2))
			{
				return;
			}
			int num2 = value2 & ~num;
			if (value2 == num2)
			{
				return;
			}
			if (num2 == 0)
			{
				value.TryRemove(lst, out var _);
				flag = true;
				if (value.IsEmpty)
				{
					_outgoing.TryRemove(spk, out ConcurrentDictionary<int, int> _);
				}
			}
			else
			{
				value[lst] = num2;
			}
		}
		if (!flag)
		{
			return;
		}
		if (_incoming.TryGetValue(lst, out ConcurrentDictionary<int, byte> value5))
		{
			value5.TryRemove(spk, out var _);
			if (value5.IsEmpty)
			{
				_incoming.TryRemove(lst, out ConcurrentDictionary<int, byte> _);
			}
		}
		RunOnMain(() =>
		{
			try
			{
				ExtPlayer extPlayer = speakerHint ?? Main.GetPlayerByIDv2(spk);
				ExtPlayer extPlayer2 = listenerHint ?? Main.GetPlayerByIDv2(lst);
				if (extPlayer != null && extPlayer2 != null && extPlayer.Exists && extPlayer2.Exists)
				{
					extPlayer.DisableVoiceTo(extPlayer2);
				}
				if (notifyPeers && (kind & VoiceEdgeKind.Proximity) != 0 && extPlayer != null)
				{
					NotifyPeerInvalidated(extPlayer, lst);
				}
			}
			catch (Exception arg)
			{
				Log.Write($"Disconnect DisableVoiceTo({spk}->{lst}) Exception: {arg}");
			}
		});
	}

	public static void DropOutgoingByKind(int speakerId, VoiceEdgeKind kind, bool notifyPeers = false)
	{
		if (!_outgoing.TryGetValue(speakerId, out ConcurrentDictionary<int, int> value))
		{
			return;
		}
		foreach (KeyValuePair<int, int> item in value)
		{
			if (((uint)item.Value & (uint)kind) != 0)
			{
				DisconnectById(speakerId, item.Key, kind, null, null, notifyPeers);
			}
		}
	}

	public static void DropIncomingByKind(int listenerId, VoiceEdgeKind kind, bool notifyPeers = false)
	{
		if (!_incoming.TryGetValue(listenerId, out ConcurrentDictionary<int, byte> value))
		{
			return;
		}
		foreach (KeyValuePair<int, byte> item in value)
		{
			int key = item.Key;
			if (_outgoing.TryGetValue(key, out ConcurrentDictionary<int, int> value2) && value2.TryGetValue(listenerId, out var value3) && ((uint)value3 & (uint)kind) != 0)
			{
				DisconnectById(key, listenerId, kind, null, null, notifyPeers);
			}
		}
	}

	public static void DropAllInvolving(int playerId, bool notifyPeers = false)
	{
		if (_outgoing.TryGetValue(playerId, out ConcurrentDictionary<int, int> value))
		{
			foreach (KeyValuePair<int, int> item in value)
			{
				DisconnectById(playerId, item.Key, VoiceEdgeKind.Any, null, null, notifyPeers);
			}
		}
		if (_incoming.TryGetValue(playerId, out ConcurrentDictionary<int, byte> value2))
		{
			foreach (KeyValuePair<int, byte> item2 in value2)
			{
				DisconnectById(item2.Key, playerId, VoiceEdgeKind.Any, null, null, notifyPeers);
			}
		}
		SpeakerGates.TryRetire(playerId.ToString());
	}

	private static void NotifyPeerInvalidated(ExtPlayer to, int otherPlayerId)
	{
		try
		{
			if (!(to == null) && to.Exists && to.IsCharacterData())
			{
				ClientEvents.voice_peerInvalidated(to, otherPlayerId);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"NotifyPeerInvalidated Exception: {arg}");
		}
	}

	public static List<int> GetSpeakersFor(int listenerId, VoiceEdgeKind kind)
	{
		List<int> list = new List<int>();
		if (!_incoming.TryGetValue(listenerId, out ConcurrentDictionary<int, byte> value))
		{
			return list;
		}
		foreach (KeyValuePair<int, byte> item in value)
		{
			int key = item.Key;
			if (_outgoing.TryGetValue(key, out ConcurrentDictionary<int, int> value2) && value2.TryGetValue(listenerId, out var value3) && ((uint)value3 & (uint)kind) != 0)
			{
				list.Add(key);
			}
		}
		return list;
	}

	public static List<int> GetListenersFor(int speakerId, VoiceEdgeKind kind)
	{
		List<int> list = new List<int>();
		if (!_outgoing.TryGetValue(speakerId, out ConcurrentDictionary<int, int> value))
		{
			return list;
		}
		foreach (KeyValuePair<int, int> item in value)
		{
			if (((uint)item.Value & (uint)kind) != 0)
			{
				list.Add(item.Key);
			}
		}
		return list;
	}

	public static int GetEdgeMask(int speakerId, int listenerId)
	{
		if (_outgoing.TryGetValue(speakerId, out ConcurrentDictionary<int, int> value) && value.TryGetValue(listenerId, out var value2))
		{
			return value2;
		}
		return 0;
	}

	public static IReadOnlyCollection<int> SnapshotSpeakers()
	{
		return (IReadOnlyCollection<int>)_outgoing.Keys;
	}

	public static int Sweep(int maxSteps = 128, int budgetMs = 2)
	{
		if (maxSteps < 1 || budgetMs < 1)
		{
			return 0;
		}
		int num = 0;
		if (_sweepSpeakers == null)
		{
			_sweepSpeakers = _outgoing.GetEnumerator();
			_sweepStartedAt = Environment.TickCount64;
		}
		Stopwatch stopwatch = Stopwatch.StartNew();
		for (int i = 0; i < maxSteps; i++)
		{
			if (stopwatch.ElapsedMilliseconds >= budgetMs)
			{
				break;
			}
			if (_sweepListeners == null)
			{
				if (!_sweepSpeakers.MoveNext())
				{
					_sweepSpeakers.Dispose();
					_sweepSpeakers = null;
					_sweepCycles++;
					break;
				}
				_sweepSpeaker = _sweepSpeakers.Current.Key;
				_sweepInner = _sweepSpeakers.Current.Value;
				_sweepListeners = _sweepInner.GetEnumerator();
			}
			if (!_sweepListeners.MoveNext())
			{
				_sweepListeners.Dispose();
				_sweepListeners = null;
				_sweepInner = null;
				continue;
			}
			int sweepSpeaker = _sweepSpeaker;
			int key = _sweepListeners.Current.Key;
			if (!_outgoing.TryGetValue(sweepSpeaker, out ConcurrentDictionary<int, int> value) || value != _sweepInner || !value.TryGetValue(key, out var value2))
			{
				continue;
			}
			ExtPlayer playerByIDv = Main.GetPlayerByIDv2(sweepSpeaker);
			bool num2 = playerByIDv == null || !playerByIDv.Exists;
			ExtPlayer playerByIDv2 = Main.GetPlayerByIDv2(key);
			bool flag = playerByIDv2 == null || !playerByIDv2.Exists;
			if ((num2 | flag) || playerByIDv == null || playerByIDv2 == null)
			{
				DisconnectById(sweepSpeaker, key, VoiceEdgeKind.Any, playerByIDv, playerByIDv2, notifyPeers: false, value);
				num++;
			}
			else
			{
				if ((value2 & 1) == 0)
				{
					continue;
				}
				ExtPlayer extPlayer = VoiceProximityHandlers.ListeningAnchor(playerByIDv2);
				if (playerByIDv.Dimension != extPlayer.Dimension)
				{
					DisconnectById(sweepSpeaker, key, VoiceEdgeKind.Proximity, playerByIDv, playerByIDv2, notifyPeers: false, value);
					num++;
					continue;
				}
				Vector3 position = playerByIDv.Position;
				Vector3 position2 = extPlayer.Position;
				float num3 = position.X - position2.X;
				float num4 = position.Y - position2.Y;
				float num5 = position.Z - position2.Z;
				if (num3 * num3 + num4 * num4 + num5 * num5 > 400f)
				{
					DisconnectById(sweepSpeaker, key, VoiceEdgeKind.Proximity, playerByIDv, playerByIDv2, notifyPeers: false, value);
					num++;
				}
			}
		}
		return num;
	}

	public static (int speakers, int edges) DebugCounts()
	{
		int num = 0;
		int num2 = 0;
		foreach (KeyValuePair<int, ConcurrentDictionary<int, int>> item in _outgoing)
		{
			num++;
			num2 += item.Value.Count;
		}
		return (speakers: num, edges: num2);
	}
}
