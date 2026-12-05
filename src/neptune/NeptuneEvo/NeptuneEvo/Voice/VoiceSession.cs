using System;
using System.Collections.Concurrent;
using NeptuneEvo.Character;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Utils;
using Redage.SDK;

namespace NeptuneEvo.Voice;

public static class VoiceSession
{
	private static readonly nLog Log = new nLog("Voice.Session");

	public const int InteriorVoiceZoneBase = 10000;

	public const int InteriorVoiceZoneLegacy = 9999;

	public const int TeleportVoiceGraceSeconds = 2;

	public const int TeleportClientResetDelayMs = 125;

	private const int SweepIntervalMs = 100;

	private const int ClientFullResetGateMs = 3000;

	private static int _sweepStarted;

	private static int _sweepGeneration;

	private static string? _sweepTimer;

	private static readonly object SweepLifecycle = new object();

	private static readonly ConcurrentDictionary<int, byte> ClientFullResetGate = new ConcurrentDictionary<int, byte>();

	public static void EnsureSweepStarted()
	{
		lock (SweepLifecycle)
		{
			if (_sweepStarted != 1)
			{
				_sweepStarted = 1;
				ScheduleNextSweep(++_sweepGeneration);
			}
		}
	}

	public static void StopSweep()
	{
		string sweepTimer;
		lock (SweepLifecycle)
		{
			_sweepStarted = 0;
			_sweepGeneration++;
			sweepTimer = _sweepTimer;
			_sweepTimer = null;
		}
		if (sweepTimer != null)
		{
			Timers.Stop(sweepTimer);
		}
	}

	private static void ScheduleNextSweep(int generation)
	{
		lock (SweepLifecycle)
		{
			if (_sweepStarted == 0 || generation != _sweepGeneration)
			{
				return;
			}
			_sweepTimer = Timers.StartOnce(100, () =>
			{
				lock (SweepLifecycle)
				{
					if (_sweepStarted == 0 || generation != _sweepGeneration)
					{
						return;
					}
					_sweepTimer = null;
				}
				try
				{
					if (!WorldBootGate.ShouldPauseBackgroundWorkers)
					{
						bool flag = MainThreadDispatcher.Health != MainThreadHealthState.Healthy || MainThreadDispatcher.CriticalDepth > 8 || MainThreadDispatcher.OldestCriticalAgeMs() > 100;
						VoicePeerRegistry.Sweep(flag ? 8 : 128, flag ? 1 : 2);
					}
				}
				catch (Exception arg)
				{
					Log.Write($"Sweep Exception: {arg}");
				}
				finally
				{
					ScheduleNextSweep(generation);
				}
			}, isnapitask: true, "ScheduleNextSweep", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Voice\\VoiceSession.cs", 60);
			if (_sweepTimer == null)
			{
				_sweepStarted = 0;
			}
		}
	}

	public static void ApplyInteriorVoiceIsolation(ExtPlayer player, int interiorId = 0)
	{
		try
		{
			if (!(player == null) && player.Exists && player.IsCharacterData())
			{
				int num = ((interiorId > 0) ? (10000 + interiorId) : 9999);
				player.SetSharedData("VoiceZone", num);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"ApplyInteriorVoiceIsolation Exception: {arg}");
		}
	}

	public static void ClearInteriorVoiceIsolation(ExtPlayer player)
	{
		try
		{
			if (!(player == null) && player.Exists && player.IsCharacterData())
			{
				player.SetSharedData("VoiceZone", 0);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"ClearInteriorVoiceIsolation Exception: {arg}");
		}
	}

	public static void MarkVoiceTpGrace(ExtPlayer player)
	{
		try
		{
			if (!(player == null) && player.Exists)
			{
				SessionData sessionData = player.GetSessionData();
				if (sessionData != null)
				{
					sessionData.VoiceProximityTpGraceUntilMsk = ServerTime.NowMsk.AddSeconds(2.0);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"MarkVoiceTpGrace Exception: {arg}");
		}
	}

	public static bool IsInVoiceTpGrace(ExtPlayer player)
	{
		try
		{
			if (player == null || !player.Exists)
			{
				return false;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return false;
			}
			return sessionData.VoiceProximityTpGraceUntilMsk > ServerTime.NowMsk;
		}
		catch
		{
			return false;
		}
	}

	private static void ScheduleClientFullReset(ExtPlayer player, int delayMs)
	{
		if (Admin.IsServerStoping || player == null || !player.Exists)
		{
			return;
		}
		int playerId = player.Value;
		if (!ClientFullResetGate.TryAdd(playerId, 0))
		{
			return;
		}
		int gen = player.SessionData?.SessionGeneration ?? 0;
		bool requireGen = player.SessionData != null;
		Timers.StartOnce(delayMs, () =>
		{
			Trigger.SetMainTask(() =>
			{
				try
				{
					if (Trigger.TryResolvePlayer(playerId, gen, requireGen, out ExtPlayer player2) && player2.IsCharacterData())
					{
						ClientEvents.voice_fullReset(player2);
					}
				}
				catch (Exception arg)
				{
					Log.Write($"ScheduleClientFullReset: {arg}");
				}
				finally
				{
					Timers.StartOnce(3000, () =>
					{
						Trigger.SetMainTask(() =>
						{
							ClientFullResetGate.TryRemove(playerId, out var _);
						}, "ScheduleClientFullReset", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Voice\\VoiceSession.cs", 168);
					}, isnapitask: true, "ScheduleClientFullReset", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Voice\\VoiceSession.cs", 168);
				}
			}, "ScheduleClientFullReset", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Voice\\VoiceSession.cs", 155);
		}, isnapitask: true, "ScheduleClientFullReset", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Voice\\VoiceSession.cs", 155);
	}

	public static void ResyncAfterTeleport(ExtPlayer player)
	{
		try
		{
			if (!(player == null) && player.Exists && player.IsCharacterData())
			{
				MarkVoiceTpGrace(player);
				DropProximityForPlayerAndNotify(player.Value);
				ScheduleClientFullReset(player, 125);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"ResyncAfterTeleport Exception: {arg}");
		}
	}

	public static void ResetAfterDimension(ExtPlayer player)
	{
		try
		{
			if (!Admin.IsServerStoping && !(player == null) && player.Exists && player.IsCharacterData())
			{
				if (player.HasSharedData("VoiceDist"))
				{
					player.ResetSharedData("VoiceDist");
				}
				ClearInteriorVoiceIsolation(player);
				MarkVoiceTpGrace(player);
				DropProximityForPlayerAndNotify(player.Value);
				ScheduleClientFullReset(player, 0);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"ResetAfterDimension Exception: {arg}");
		}
	}

	public static void HardResyncProximity(ExtPlayer player)
	{
		try
		{
			if (!(player == null) && player.Exists && player.IsCharacterData())
			{
				MarkVoiceTpGrace(player);
				DropProximityForPlayerAndNotify(player.Value);
				ScheduleClientFullReset(player, 0);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"HardResyncProximity Exception: {arg}");
		}
	}

	private static void DropProximityForPlayerAndNotify(int playerId)
	{
		VoicePeerRegistry.DropOutgoingByKind(playerId, VoiceEdgeKind.Proximity, notifyPeers: true);
		VoicePeerRegistry.DropIncomingByKind(playerId, VoiceEdgeKind.Proximity, notifyPeers: true);
	}

	public static void ResetFullGameplayContext(ExtPlayer player)
	{
		try
		{
			if (!(player == null) && player.Exists && player.IsCharacterData())
			{
				ClientEvents.LeaveRadio(player);
				VoiceRadioService.LeaveAsTalker(player);
				VoiceRadioService.LeaveAsListener(player);
				VoicePhoneService.HardDropFor(player);
				ResetAfterDimension(player);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"ResetFullGameplayContext Exception: {arg}");
		}
	}

	public static void OnPlayerDeath(ExtPlayer player)
	{
		try
		{
			if (!(player == null) && player.Exists)
			{
				SessionData sessionData = player.GetSessionData();
				if (sessionData?.DeathData != null && (sessionData.DeathData.InDeath || sessionData.DeathData.IsDying))
				{
					DropProximityForPlayerAndNotify(player.Value);
					return;
				}
				DropProximityForPlayerAndNotify(player.Value);
				ScheduleClientFullReset(player, 0);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"OnPlayerDeath Exception: {arg}");
		}
	}

	public static void OnPlayerDisconnected(ExtPlayer player)
	{
		try
		{
			if (!(player == null))
			{
				VoiceRadioService.OnPlayerDisconnected(player);
				VoicePhoneService.HardDropFor(player);
				VoicePeerRegistry.DropAllInvolving(player.Value, notifyPeers: true);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"OnPlayerDisconnected Exception: {arg}");
		}
	}
}
