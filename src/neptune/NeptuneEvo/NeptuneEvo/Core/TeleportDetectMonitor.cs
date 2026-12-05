using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using GTANetworkAPI;
using NeptuneEvo.Anticheat;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Handles;
using NeptuneEvo.Inventory.Consumables;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Utils;
using NeptuneEvo.Voice;
using Redage.SDK;

namespace NeptuneEvo.Core;

public static class TeleportDetectMonitor
{
	private struct PendingHighSpeedTrigger
	{
		public ExtPlayer Player;

		public string Trigger;

		public float Dist3d;

		public float V3;

		public string Reason;

		public string Meta;
	}

	private static readonly nLog Log = new nLog("Core.TeleportDetect");

	private const float MaxHorizontalMps = 28f;

	private const float MaxThreeDMps = 55f;

	private const float VerticalDominantDist2dM = 1.2f;

	private const float MaxThreeDMpsVerticalDominant = 128f;

	private const float WorldVoidZ = -100f;

	private const float WorldPlayableMinZ = -30f;

	private const float WorldRecoveryMaxDist2d = 90f;

	private const float WorldRecoveryMaxDist2dVerticalSnap = 100f;

	private const float WorldRecoveryMaxDist2dLongDrift = 1200f;

	private const float WorldRecoveryMinDz = 40f;

	private const float WorldRecoveryVerticalSnapMinDz = 150f;

	private const float WorldRecoveryVerticalSnapRatio = 3f;

	private const float WorldRecoveryLongDriftMinDz = 80f;

	private const float WorldRecoverySpawnMaxDist2d = 100f;

	public const string TacArmUntilSharedKey = "TAC_ARM_UNTIL";

	private const float OriginNearXy = 15f;

	private const float OriginNearMaxZ = 5f;

	private const float VerticalSnapMaxDist2d = 5f;

	private const float VerticalSnapMinDz = 80f;

	private const float EmsSpawnX = 1131.4f;

	private const float EmsSpawnY = -1535f;

	private const float EmsSpawnRadius = 80f;

	private const float FlatMovementMaxDz = 2.5f;

	private const float SpawnSyncMaxDist2d = 30f;

	private const int ServerTeleportMarkLegitMs = 8000;

	private const double SpawnGraceSeconds = 90.0;

	private const int SpawnGraceTicks = 40;

	private const int VehicleExitGraceTicks = 14;

	private const int MassSyncGraceTicks = 40;

	private const float MassSyncClusterMinV3 = 500f;

	private const int MassSyncClusterMinPlayers = 5;

	private const float FootTeleportMinDist3d = 100f;

	private const float FootTeleportMinV3 = 200f;

	private const float VehicleTeleportMinDist3d = 150f;

	private const float VehicleTeleportMinV3 = 280f;

	private const float NoclipTeleportMinDist3d = 45f;

	private const float NoclipSoftMinVH = 34f;

	private const float NoclipSoftMinDist2d = 10f;

	private const int NoclipSoftStrikesNeed = 5;

	private static readonly TimeSpan NoclipSoftSilence = TimeSpan.FromSeconds(20.0);

	private const double MaxDeltaSeconds = 4.0;

	private const double MinDeltaSeconds = 0.12;

	private static readonly TimeSpan LogSilence = TimeSpan.FromSeconds(45.0);

	private const int AnticheatTriggerMaxLen = 128;

	private const int VerifiedStableNeed = 4;

	private const float VerifiedMaxVerticalMps = 2.8f;

	private const float VoidDropBelowVerifiedZ = 30f;

	private const float VoidDropMaxDist2d = 20f;

	private static readonly TimeSpan VoidRescueCooldown = TimeSpan.FromSeconds(8.0);

	private static readonly ConcurrentDictionary<int, int> NoclipSoftStrikes = new ConcurrentDictionary<int, int>();

	private static readonly List<PendingHighSpeedTrigger> PendingHighSpeedTriggers = new List<PendingHighSpeedTrigger>();

	private static int _tickHighSpeedViolationCount;

	private static long _lastStallGraceLogTick;

	private static long _cycleEpochAtStart;

	private static long _cycleHeartbeatAgeMs;

	private static bool _cycleMassGraceApplied;

	private static string ClassifyFootOrNoclip(float dist3d, float v3)
	{
		if (dist3d >= 100f || v3 >= 200f)
		{
			return "footTeleport";
		}
		return "noclip";
	}

	public static void BeginAnticheatTickCycle(long heartbeatAgeMs = 0L, long epochAtCycleStart = 0L)
	{
		_tickHighSpeedViolationCount = 0;
		PendingHighSpeedTriggers.Clear();
		_cycleEpochAtStart = epochAtCycleStart;
		_cycleHeartbeatAgeMs = heartbeatAgeMs;
		_cycleMassGraceApplied = false;
		if (MainThreadLagTracker.ShouldSuppressAnticheatThisCycle(epochAtCycleStart, heartbeatAgeMs))
		{
			ApplyCycleMassGraceOnce(heartbeatAgeMs);
		}
	}

	public static void EndAnticheatTickCycle()
	{
		try
		{
			if (MainThreadLagTracker.ShouldSuppressAnticheatThisCycle(_cycleEpochAtStart, _cycleHeartbeatAgeMs))
			{
				PendingHighSpeedTriggers.Clear();
				return;
			}
			if (_tickHighSpeedViolationCount >= 5)
			{
				ApplyCycleMassGraceOnce(_cycleHeartbeatAgeMs);
				PendingHighSpeedTriggers.Clear();
				return;
			}
			foreach (PendingHighSpeedTrigger pendingHighSpeedTrigger in PendingHighSpeedTriggers)
			{
				if (!(pendingHighSpeedTrigger.Player == null) && pendingHighSpeedTrigger.Player.Exists)
				{
					string text = (string.IsNullOrEmpty(pendingHighSpeedTrigger.Reason) ? ClassifyFootOrNoclip(pendingHighSpeedTrigger.Dist3d, pendingHighSpeedTrigger.V3) : pendingHighSpeedTrigger.Reason);
					if ((!(text == "noclip") || !(pendingHighSpeedTrigger.Dist3d < 45f)) && AnticheatTac.TryAllowDetect(pendingHighSpeedTrigger.Player.Value, text))
					{
						string meta = (string.IsNullOrEmpty(pendingHighSpeedTrigger.Meta) ? $"{{\"dist\":{(int)pendingHighSpeedTrigger.Dist3d},\"v3\":{(int)pendingHighSpeedTrigger.V3},\"src\":\"TeleportDetect\"}}" : pendingHighSpeedTrigger.Meta);
						AnticheatTac.LogDetect(pendingHighSpeedTrigger.Player, text, meta, "TeleportDetect");
					}
				}
			}
			PendingHighSpeedTriggers.Clear();
		}
		catch (Exception arg)
		{
			Log.Write($"EndAnticheatTickCycle Exception: {arg}");
		}
	}

	private static bool IsCycleSuppressActive()
	{
		return MainThreadLagTracker.ShouldSuppressAnticheatThisCycle(_cycleEpochAtStart, _cycleHeartbeatAgeMs);
	}

	private static void ApplyCycleMassGraceOnce(long heartbeatAgeMs)
	{
		if (_cycleMassGraceApplied)
		{
			return;
		}
		_cycleMassGraceApplied = true;
		ResetAllOnlinePlayersAfterMassSync();
		PendingHighSpeedTriggers.Clear();
		_tickHighSpeedViolationCount = 0;
		long tickCount = Environment.TickCount64;
		if (tickCount - _lastStallGraceLogTick >= 5000)
		{
			int criticalMs = MainThreadLagTracker.CriticalMs;
			long lastCycleDurationMs = MainThreadLagTracker.LastCycleDurationMs;
			if (lastCycleDurationMs >= criticalMs || heartbeatAgeMs >= (long)criticalMs * 2L)
			{
				_lastStallGraceLogTick = tickCount;
				Log.Write(string.Format("TeleportDetect stall grace qDelay={0} q={1} d={2} reason={3}", heartbeatAgeMs, MainThreadLagTracker.LastCycleQueueDelayMs, lastCycleDurationMs, MainThreadLagTracker.LagReason ?? "-"));
			}
		}
	}

	public static void Tick(ExtPlayer player)
	{
		if (Main.SafeEntityExists(player))
		{
			Tick(player, player.GetSessionData(), player.GetCharacterData());
		}
	}

	public static void Tick(ExtPlayer player, SessionData? sessionData, CharacterData? characterData)
	{
		try
		{
			if (sessionData == null || !sessionData.LoggedIn || characterData == null || AnticheatTac.ShouldSkipAdminDetect(player))
			{
				return;
			}
			if (sessionData.DeathData != null && sessionData.DeathData.InDeath)
			{
				InvalidateWatchBaseline(sessionData);
				return;
			}
			if (sessionData.IsLoadCharacterInProgress)
			{
				InvalidateWatchBaseline(sessionData);
				return;
			}
			if (sessionData.InCpMode)
			{
				InvalidateWatchBaseline(sessionData);
				return;
			}
			if (sessionData.AttachToVehicle != null)
			{
				InvalidateWatchBaseline(sessionData);
				return;
			}
			if (sessionData.CarryPlayer != null)
			{
				InvalidateWatchBaseline(sessionData);
				return;
			}
			if (sessionData.Following != null || sessionData.Follower != null)
			{
				InvalidateWatchBaseline(sessionData);
				return;
			}
			DateTime nowMsk = ServerTime.NowMsk;
			Vector3 position = player.Position;
			uint dimension = player.Dimension;
			bool isInVehicle = player.IsInVehicle;
			if (sessionData.InAirsoftLobby >= 0)
			{
				UpdateWatchBaseline(sessionData, position, nowMsk, dimension);
				sessionData.TeleportWatchWasInVehicle = isInVehicle;
				return;
			}
			if (nowMsk < sessionData.TeleportLegitUntilMsk)
			{
				UpdateWatchBaseline(sessionData, position, nowMsk, dimension);
				sessionData.TeleportWatchWasInVehicle = isInVehicle;
				return;
			}
			if (BasicSync.GetInvisible(player) && !AnticheatTac.IsDevServer)
			{
				UpdateWatchBaseline(sessionData, position, nowMsk, dimension);
				sessionData.TeleportWatchWasInVehicle = isInVehicle;
				return;
			}
			if (position.Z < -100f)
			{
				sessionData.TeleportWatchWasUnderVoid = true;
			}
			if (sessionData.TeleportWatchGraceTicks > 0)
			{
				sessionData.TeleportWatchGraceTicks--;
				UpdateWatchBaseline(sessionData, position, nowMsk, dimension);
				sessionData.TeleportWatchWasInVehicle = isInVehicle;
				return;
			}
			if (nowMsk < sessionData.TeleportDetectUiSilenceUntilMsk)
			{
				UpdateWatchBaseline(sessionData, position, nowMsk, dimension);
				sessionData.TeleportWatchWasInVehicle = isInVehicle;
				return;
			}
			if (!sessionData.TeleportWatchHasSample || sessionData.TeleportWatchLastDimension != dimension)
			{
				UpdateWatchBaseline(sessionData, position, nowMsk, dimension);
				sessionData.TeleportWatchWasInVehicle = isInVehicle;
				return;
			}
			double totalSeconds = (nowMsk - sessionData.TeleportWatchLastMsk).TotalSeconds;
			if (totalSeconds < 0.12 || totalSeconds > 4.0)
			{
				sessionData.TeleportWatchLastPos = position;
				sessionData.TeleportWatchLastMsk = nowMsk;
				sessionData.TeleportWatchWasInVehicle = isInVehicle;
				return;
			}
			Vector3 teleportWatchLastPos = sessionData.TeleportWatchLastPos;
			if (teleportWatchLastPos == null)
			{
				UpdateWatchBaseline(sessionData, position, nowMsk, dimension);
				sessionData.TeleportWatchWasInVehicle = isInVehicle;
				return;
			}
			float num = position.DistanceTo2D(teleportWatchLastPos);
			float num2 = position.DistanceTo(teleportWatchLastPos);
			double num3 = (double)num / totalSeconds;
			double num4 = (double)num2 / totalSeconds;
			float num5 = Math.Abs(position.Z - teleportWatchLastPos.Z);
			if (isInVehicle)
			{
				sessionData.TeleportWatchLastPos = position;
				sessionData.TeleportWatchLastMsk = nowMsk;
				sessionData.TeleportWatchWasInVehicle = true;
				if ((!(num2 < 150f) || !(num4 < 280.0)) && !ShouldSuppressTeleportFp(sessionData, nowMsk, teleportWatchLastPos, position, num, num5) && !(nowMsk < sessionData.TeleportDetectSilenceUntilMsk))
				{
					sessionData.TeleportDetectSilenceUntilMsk = nowMsk.Add(LogSilence);
					ReportTeleportDetect(player, "vehicleTeleport", totalSeconds, num3, num4, num, num2, dimension, teleportWatchLastPos, position);
				}
				return;
			}
			if (sessionData.TeleportWatchWasInVehicle)
			{
				ResetBaselineAfterVehicleTransition(sessionData, position, nowMsk, dimension);
				return;
			}
			sessionData.TeleportWatchLastPos = position;
			sessionData.TeleportWatchLastMsk = nowMsk;
			sessionData.TeleportWatchWasInVehicle = false;
			TryTrackVerifiedWorldPosition(player, sessionData, characterData, position, teleportWatchLastPos, totalSeconds, dimension, nowMsk);
			TryServerVoidRescueFromVerifiedDrop(player, sessionData, characterData, position, dimension, nowMsk);
			if (ParachuteItemService.IsLegitimateMovement(player, teleportWatchLastPos, position, totalSeconds))
			{
				NoclipSoftStrikes[player.Value] = 0;
				return;
			}
			float num6 = ((num < 1.2f) ? 128f : 55f);
			if (num >= 1.2f && num < 35f && num5 >= 12f && num5 >= num * 2.2f)
			{
				num6 = Math.Max(num6, 128f);
			}
			if (num4 <= (double)num6)
			{
				if (num3 >= 34.0 && num >= 10f && num5 < 25f)
				{
					if (NoclipSoftStrikes.AddOrUpdate(player.Value, 1, (int _, int c) => c + 1) >= 5 && nowMsk >= sessionData.TeleportDetectSilenceUntilMsk)
					{
						NoclipSoftStrikes[player.Value] = 0;
						sessionData.TeleportDetectSilenceUntilMsk = nowMsk.Add(NoclipSoftSilence);
						if (AnticheatTac.TryAllowDetect(player.Value, "noclip"))
						{
							AnticheatTac.LogDetect(player, "noclip", $"{{\"dist\":{(int)num2},\"vH\":{(int)num3},\"src\":\"TeleportSoft\"}}", "TeleportSoft");
						}
					}
				}
				else
				{
					NoclipSoftStrikes[player.Value] = 0;
				}
			}
			else
			{
				NoclipSoftStrikes[player.Value] = 0;
				if (!ShouldSuppressTeleportFp(sessionData, nowMsk, teleportWatchLastPos, position, num, num5) && !(nowMsk < sessionData.TeleportDetectSilenceUntilMsk))
				{
					sessionData.TeleportDetectSilenceUntilMsk = nowMsk.Add(LogSilence);
					ReportTeleportDetect(player, ClassifyFootOrNoclip(num2, (float)num4), totalSeconds, num3, num4, num, num2, dimension, teleportWatchLastPos, position);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"TeleportDetectMonitor.Tick Exception: {arg}");
		}
	}

	private static string BuildTeleportDetectMeta(double dt, double v3, double dist3d, Vector3 from, Vector3 to)
	{
		int num = (int)Math.Round(dt * 1000.0);
		return $"{{\"dist\":{(int)dist3d},\"v3\":{(int)v3},\"src\":\"TeleportDetect\"," + "\"fx\":" + from.X.ToString("0.0", CultureInfo.InvariantCulture) + ",\"fy\":" + from.Y.ToString("0.0", CultureInfo.InvariantCulture) + ",\"fz\":" + from.Z.ToString("0.0", CultureInfo.InvariantCulture) + ",\"x\":" + to.X.ToString("0.0", CultureInfo.InvariantCulture) + ",\"y\":" + to.Y.ToString("0.0", CultureInfo.InvariantCulture) + ",\"z\":" + to.Z.ToString("0.0", CultureInfo.InvariantCulture) + "," + $"\"ms\":{num}," + $"\"qMs\":{MainThreadLagTracker.LastCycleQueueDelayMs}," + $"\"dMs\":{MainThreadLagTracker.LastCycleDurationMs}," + $"\"lag\":{(IsCycleSuppressActive() ? 1 : 0)}}}";
	}

	private static void ReportTeleportDetect(ExtPlayer player, string reason, double dt, double vH, double v3, double dist2d, double dist3d, uint dim, Vector3 from, Vector3 to)
	{
		string text = $"TeleportDetect dt={dt:F2}s vH={vH:F1} v3={v3:F1} 2d={dist2d:F1} 3d={dist3d:F1} dim={dim} " + $"f=({from.X:F0},{from.Y:F0},{from.Z:F0}) t=({to.X:F0},{to.Y:F0},{to.Z:F0})";
		if (text.Length > 128)
		{
			text = text.Substring(0, 128);
		}
		string meta = BuildTeleportDetectMeta(dt, v3, dist3d, from, to);
		if (!IsCycleSuppressActive())
		{
			if (v3 >= 500.0)
			{
				_tickHighSpeedViolationCount++;
				PendingHighSpeedTriggers.Add(new PendingHighSpeedTrigger
				{
					Player = player,
					Trigger = text,
					Dist3d = (float)dist3d,
					V3 = (float)v3,
					Reason = reason,
					Meta = meta
				});
			}
			else if ((!(reason == "noclip") || !(dist3d < 45.0)) && AnticheatTac.TryAllowDetect(player.Value, reason))
			{
				AnticheatTac.LogDetect(player, reason, meta, "TeleportDetect");
			}
		}
	}

	public static void OnPlayerExitVehicle(ExtPlayer player)
	{
		try
		{
			if (player == null || !player.Exists)
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null)
			{
				sessionData.TeleportWatchHasSample = false;
				sessionData.TeleportWatchWasInVehicle = false;
				if (sessionData.TeleportWatchGraceTicks < 14)
				{
					sessionData.TeleportWatchGraceTicks = 14;
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"OnPlayerExitVehicle Exception: {arg}");
		}
	}

	public static void ResetAllOnlinePlayersAfterMassSync()
	{
		try
		{
			DateTime nowMsk = ServerTime.NowMsk;
			foreach (Player allPlayer in NAPI.Pools.GetAllPlayers())
			{
				if (allPlayer == null || !allPlayer.Exists)
				{
					continue;
				}
				ExtPlayer extPlayer = allPlayer as ExtPlayer;
				if (!(extPlayer == null) && Main.SafeEntityExists(extPlayer))
				{
					SessionData sessionData = extPlayer.GetSessionData();
					if (sessionData != null && sessionData.LoggedIn)
					{
						ApplyMassSyncGrace(sessionData, nowMsk);
					}
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"ResetAllOnlinePlayersAfterMassSync Exception: {arg}");
		}
	}

	private static void ApplyMassSyncGrace(SessionData sessionData, DateTime now)
	{
		sessionData.TeleportWatchHasSample = false;
		sessionData.TeleportWatchWasInVehicle = false;
		sessionData.TeleportWatchWasUnderVoid = false;
		if (sessionData.TeleportWatchGraceTicks < 40)
		{
			sessionData.TeleportWatchGraceTicks = 40;
		}
		DateTime dateTime = now.AddSeconds(4.0);
		if (dateTime > sessionData.TeleportDetectSilenceUntilMsk)
		{
			sessionData.TeleportDetectSilenceUntilMsk = dateTime;
		}
	}

	public static void SetLastVerifiedWorldPosition(ExtPlayer player, Vector3 position)
	{
		try
		{
			if (!(player == null) && player.Exists)
			{
				SessionData sessionData = player.GetSessionData();
				if (sessionData != null && SpawnPlacementResolver.IsFiniteWorldPos(position))
				{
					sessionData.LastVerifiedWorldPosition = position;
					sessionData.LastVerifiedWorldPositionAt = ServerTime.NowMsk;
					sessionData.VerifiedWorldStableStreak = 4;
				}
			}
		}
		catch
		{
		}
	}

	private static bool IsSpawnHandshakeActive(SessionData sessionData)
	{
		return sessionData.SpawnOutcome == SpawnOutcome.Pending;
	}

	private static void TryTrackVerifiedWorldPosition(ExtPlayer player, SessionData sessionData, CharacterData characterData, Vector3 pos, Vector3 last, double dt, uint dim, DateTime now)
	{
		if (IsSpawnHandshakeActive(sessionData))
		{
			sessionData.VerifiedWorldStableStreak = 0;
			return;
		}
		if (now < sessionData.TeleportWatchSpawnGraceUntilMsk)
		{
			sessionData.VerifiedWorldStableStreak = 0;
			return;
		}
		if (!sessionData.IsLoadCharacterInProgress)
		{
			DeathData deathData = sessionData.DeathData;
			if (deathData == null || !deathData.InDeath)
			{
				if (pos.Z < -30f || sessionData.TeleportWatchWasUnderVoid)
				{
					sessionData.VerifiedWorldStableStreak = 0;
					return;
				}
				if (!SpawnPlacementResolver.IsFiniteWorldPos(pos))
				{
					sessionData.VerifiedWorldStableStreak = 0;
					return;
				}
				if (characterData.InsideHouseID != -1 || characterData.InsideGarageID != -1 || characterData.InCasino)
				{
					sessionData.VerifiedWorldStableStreak = 0;
					return;
				}
				if ((double)Math.Abs(pos.Z - last.Z) / Math.Max(dt, 0.12) > 2.799999952316284)
				{
					sessionData.VerifiedWorldStableStreak = 0;
					return;
				}
				sessionData.VerifiedWorldStableStreak++;
				if (sessionData.VerifiedWorldStableStreak >= 4)
				{
					sessionData.LastVerifiedWorldPosition = pos;
					sessionData.LastVerifiedWorldPositionAt = now;
				}
				return;
			}
		}
		sessionData.VerifiedWorldStableStreak = 0;
	}

	private static void TryServerVoidRescueFromVerifiedDrop(ExtPlayer player, SessionData sessionData, CharacterData characterData, Vector3 pos, uint dim, DateTime now)
	{
		if (!float.IsFinite(pos.Z) || pos.Z >= -100f || IsSpawnHandshakeActive(sessionData) || now < sessionData.LastVoidRescueAt.Add(VoidRescueCooldown) || sessionData.LastVerifiedWorldPosition == null)
		{
			return;
		}
		Vector3 lastVerifiedWorldPosition = sessionData.LastVerifiedWorldPosition;
		if (SpawnPlacementResolver.IsFiniteWorldPos(lastVerifiedWorldPosition) && !(pos.DistanceTo2D(lastVerifiedWorldPosition) > 20f) && !(lastVerifiedWorldPosition.Z - pos.Z < 30f))
		{
			sessionData.LastVoidRescueAt = now;
			Vector3 vector = SpawnPlacementResolver.ResolveVoidRescuePosition(characterData, lastVerifiedWorldPosition);
			RelocatePlayerWithDimensionAndVoiceReset(player, vector, dim, instancedFullVoiceAndRadioReset: false);
			SetLastVerifiedWorldPosition(player, vector);
			CharacterData characterData2 = player.GetCharacterData();
			if (characterData2 != null)
			{
				characterData2.CurPosition = vector;
			}
		}
	}

	private static void InvalidateWatchBaseline(SessionData sessionData)
	{
		sessionData.TeleportWatchHasSample = false;
		sessionData.VerifiedWorldStableStreak = 0;
	}

	private static void UpdateWatchBaseline(SessionData sessionData, Vector3 pos, DateTime now, uint dim)
	{
		sessionData.TeleportWatchLastPos = pos;
		sessionData.TeleportWatchLastMsk = now;
		sessionData.TeleportWatchLastDimension = dim;
		sessionData.TeleportWatchHasSample = true;
	}

	private static void ResetBaselineAfterVehicleTransition(SessionData sessionData, Vector3 pos, DateTime now, uint dim)
	{
		sessionData.TeleportWatchHasSample = false;
		sessionData.TeleportWatchWasInVehicle = false;
		if (sessionData.TeleportWatchGraceTicks < 14)
		{
			sessionData.TeleportWatchGraceTicks = 14;
		}
		UpdateWatchBaseline(sessionData, pos, now, dim);
	}

	private static bool ShouldSuppressTeleportFp(SessionData sessionData, DateTime now, Vector3 last, Vector3 pos, float dist2d, float dz)
	{
		if (IsNearWorldOrigin(pos) || IsNearWorldOrigin(last))
		{
			return true;
		}
		if (IsVerticalDominantSnap(dist2d, dz))
		{
			return true;
		}
		if (IsLikelyWorldVoidRecovery(sessionData, now, last, pos, dist2d, dz))
		{
			return true;
		}
		if (IsLikelySpawnPositionSync(sessionData, now, dist2d, dz))
		{
			return true;
		}
		if (IsLikelyEmsHospitalSpawn(sessionData, now, pos))
		{
			return true;
		}
		return false;
	}

	private static bool IsNearWorldOrigin(Vector3 pos)
	{
		if (Math.Abs(pos.X) < 15f && Math.Abs(pos.Y) < 15f)
		{
			return pos.Z < 5f;
		}
		return false;
	}

	private static bool IsVerticalDominantSnap(float dist2d, float dz)
	{
		if (dist2d < 5f)
		{
			return dz >= 80f;
		}
		return false;
	}

	private static bool IsLikelyEmsHospitalSpawn(SessionData sessionData, DateTime now, Vector3 pos)
	{
		if (now >= sessionData.TeleportWatchSpawnGraceUntilMsk)
		{
			return false;
		}
		float num = pos.X - 1131.4f;
		float num2 = pos.Y - -1535f;
		return num * num + num2 * num2 <= 6400f;
	}

	private static bool IsLikelyWorldVoidRecovery(SessionData sessionData, DateTime now, Vector3 last, Vector3 pos, float dist2d, float dz)
	{
		if (dz < 40f)
		{
			return false;
		}
		if ((!(last.Z < -100f) && !sessionData.TeleportWatchWasUnderVoid) || pos.Z <= -30f)
		{
			return false;
		}
		if (now < sessionData.TeleportWatchSpawnGraceUntilMsk && dist2d < 100f)
		{
			sessionData.TeleportWatchWasUnderVoid = false;
			return true;
		}
		if (dist2d < 90f)
		{
			sessionData.TeleportWatchWasUnderVoid = false;
			return true;
		}
		if (dist2d < 100f && dz >= 150f && dz >= dist2d * 3f)
		{
			sessionData.TeleportWatchWasUnderVoid = false;
			return true;
		}
		if (dist2d < 1200f && dz >= 80f && (dz >= dist2d * 0.15f || Math.Abs(pos.X - last.X) < 40f || Math.Abs(pos.Y - last.Y) < 40f))
		{
			sessionData.TeleportWatchWasUnderVoid = false;
			return true;
		}
		return false;
	}

	private static bool IsLikelySpawnPositionSync(SessionData sessionData, DateTime now, float dist2d, float dz)
	{
		if (now >= sessionData.TeleportWatchSpawnGraceUntilMsk)
		{
			return false;
		}
		if (dz >= 2.5f)
		{
			return false;
		}
		return dist2d < 30f;
	}

	public static void OnCharacterSpawn(ExtPlayer player)
	{
		try
		{
			if (player == null || !player.Exists)
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null)
			{
				DateTime dateTime = ServerTime.NowMsk.AddSeconds(90.0);
				if (dateTime > sessionData.TeleportWatchSpawnGraceUntilMsk)
				{
					sessionData.TeleportWatchSpawnGraceUntilMsk = dateTime;
				}
				ArmServerTeleport(player, 8000, 40);
			}
		}
		catch
		{
		}
	}

	public static void ExtendUiTeleportWatchSilence(ExtPlayer player, double seconds = 5.0)
	{
		try
		{
			if (player == null || !player.Exists)
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null)
			{
				DateTime dateTime = ServerTime.NowMsk.AddSeconds(seconds);
				if (dateTime > sessionData.TeleportDetectUiSilenceUntilMsk)
				{
					sessionData.TeleportDetectUiSilenceUntilMsk = dateTime;
				}
			}
		}
		catch
		{
		}
	}

	public static void ArmServerTeleport(ExtPlayer player, int markLegitMs = 8000, int graceTicks = 22)
	{
		try
		{
			if (player == null || !player.Exists)
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null)
			{
				DateTime nowMsk = ServerTime.NowMsk;
				sessionData.TeleportWatchHasSample = false;
				sessionData.TeleportWatchWasUnderVoid = false;
				sessionData.TeleportWatchWasInVehicle = false;
				if (sessionData.TeleportWatchGraceTicks < graceTicks)
				{
					sessionData.TeleportWatchGraceTicks = graceTicks;
				}
				DateTime dateTime = nowMsk.AddSeconds(4.0);
				if (dateTime > sessionData.TeleportDetectSilenceUntilMsk)
				{
					sessionData.TeleportDetectSilenceUntilMsk = dateTime;
				}
				VoiceSession.MarkVoiceTpGrace(player);
				AnticheatTac.SetTacArmUntilShared(player, markLegitMs);
				AnticheatTac.NotifyMarkLegit(player, markLegitMs);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"ArmServerTeleport Exception: {arg}");
		}
	}

	public static void ChangeDimensionArmed(ExtPlayer player, uint dimension = 0u)
	{
		try
		{
			if (!Trigger.IsOnMainThread)
			{
				Trigger.SetMainTask(() =>
				{
					ChangeDimensionArmed(player, dimension);
				}, "ChangeDimensionArmed", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\TeleportDetectMonitor.cs", 815);
			}
			else if (!(player == null) && player.Exists)
			{
				ArmServerTeleport(player);
				Trigger.Dimension(player, dimension);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"ChangeDimensionArmed Exception: {arg}");
		}
	}

	public static void ResetAfterServerTeleport(ExtPlayer player)
	{
		try
		{
			if (!(player == null) && player.Exists)
			{
				ArmServerTeleport(player);
				SafeZones.RecomputeGreenZoneForPosition(player);
			}
		}
		catch
		{
		}
	}

	public static void SetEntityPositionWithReset(ExtPlayer player, Vector3 position, bool skipVoiceReset = false, float? heading = null)
	{
		if (!Trigger.IsOnMainThread)
		{
			Trigger.SetMainTask(() =>
			{
				SetEntityPositionWithReset(player, position, skipVoiceReset, heading);
			}, "SetEntityPositionWithReset", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\TeleportDetectMonitor.cs", 845);
		}
		else if (!(player == null) && player.Exists)
		{
			ArmServerTeleport(player);
			NAPI.Entity.SetEntityPosition(player, position);
			if (heading.HasValue)
			{
				NAPI.Entity.SetEntityRotation(player, new Vector3(0f, 0f, heading.Value));
			}
			SafeZones.RecomputeGreenZoneForPosition(player);
			SetLastVerifiedWorldPosition(player, position);
			if (!skipVoiceReset)
			{
				VoiceSession.ResyncAfterTeleport(player);
			}
		}
	}

	public static void QuietSetEntityPosition(ExtPlayer player, Vector3 position)
	{
		try
		{
			if (!Trigger.IsOnMainThread)
			{
				Trigger.SetMainTask(() =>
				{
					QuietSetEntityPosition(player, position);
				}, "QuietSetEntityPosition", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\TeleportDetectMonitor.cs", 864);
			}
			else if (!(player == null) && player.Exists)
			{
				Vector3 position2 = player.Position;
				float num = position2.X - position.X;
				float num2 = position2.Y - position.Y;
				float num3 = position2.Z - position.Z;
				if (num * num + num2 * num2 + num3 * num3 >= 2025f)
				{
					ArmServerTeleport(player);
				}
				NAPI.Entity.SetEntityPosition(player, position);
				SessionData sessionData = player.GetSessionData();
				if (sessionData != null)
				{
					UpdateWatchBaseline(sessionData, position, ServerTime.NowMsk, player.Dimension);
					sessionData.TeleportWatchWasInVehicle = player.IsInVehicle;
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"QuietSetEntityPosition Exception: {arg}");
		}
	}

	public static void RelocatePlayerWithDimensionAndVoiceReset(ExtPlayer player, Vector3 position, uint newDimension, bool instancedFullVoiceAndRadioReset, float? heading = null, bool propagateFailure = false)
	{
		try
		{
			if (!Trigger.IsOnMainThread)
			{
				if (propagateFailure)
				{
					throw new InvalidOperationException("Teleport projection requires Main thread");
				}
				Trigger.SetMainTask(() =>
				{
					RelocatePlayerWithDimensionAndVoiceReset(player, position, newDimension, instancedFullVoiceAndRadioReset, heading);
				}, "RelocatePlayerWithDimensionAndVoiceReset", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\TeleportDetectMonitor.cs", 894);
			}
			else if (!(player == null) && Main.SafeEntityExists(player) && player.IsCharacterData())
			{
				bool flag = UpdateData.GetPlayerDimension(player) != newDimension;
				ArmServerTeleport(player);
				Trigger.Dimension(player, newDimension, propagateFailure);
				if (instancedFullVoiceAndRadioReset)
				{
					VoiceSession.ResetFullGameplayContext(player);
				}
				SetEntityPositionWithReset(player, position, skipVoiceReset: true, heading);
				if (!instancedFullVoiceAndRadioReset && !flag)
				{
					VoiceSession.ResyncAfterTeleport(player);
				}
				SetLastVerifiedWorldPosition(player, position);
			}
		}
		catch (Exception arg)
		{
			if (propagateFailure)
			{
				throw;
			}
			Log.Write($"RelocatePlayerWithDimensionAndVoiceReset Exception: {arg}");
		}
	}

	public static void SpawnPlayerAtWithDimensionAndVoiceReset(ExtPlayer player, Vector3 position, uint newDimension, bool instancedFullVoiceAndRadioReset, float? heading = null)
	{
		try
		{
			if (!Trigger.IsOnMainThread)
			{
				Trigger.SetMainTask(() =>
				{
					SpawnPlayerAtWithDimensionAndVoiceReset(player, position, newDimension, instancedFullVoiceAndRadioReset, heading);
				}, "SpawnPlayerAtWithDimensionAndVoiceReset", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\TeleportDetectMonitor.cs", 924);
			}
			else if (!(player == null) && player.Exists && player.IsCharacterData())
			{
				bool flag = UpdateData.GetPlayerDimension(player) != newDimension;
				ArmServerTeleport(player);
				Trigger.Dimension(player, newDimension);
				if (instancedFullVoiceAndRadioReset)
				{
					VoiceSession.ResetFullGameplayContext(player);
				}
				SpawnPlayerWithReset(player, position, skipVoiceReset: true, heading);
				if (!instancedFullVoiceAndRadioReset && !flag)
				{
					VoiceSession.ResyncAfterTeleport(player);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"SpawnPlayerAtWithDimensionAndVoiceReset Exception: {arg}");
		}
	}

	public static void SpawnPlayerWithReset(ExtPlayer player, Vector3 position, bool skipVoiceReset = false, float? heading = null)
	{
		if (!Trigger.IsOnMainThread)
		{
			Trigger.SetMainTask(() =>
			{
				SpawnPlayerWithReset(player, position, skipVoiceReset, heading);
			}, "SpawnPlayerWithReset", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\TeleportDetectMonitor.cs", 949);
		}
		else if (!(player == null) && player.Exists)
		{
			ArmServerTeleport(player);
			NAPI.Player.SpawnPlayer(player, position);
			if (heading.HasValue)
			{
				NAPI.Entity.SetEntityRotation(player, new Vector3(0f, 0f, heading.Value));
			}
			SafeZones.RecomputeGreenZoneForPosition(player);
			if (!skipVoiceReset)
			{
				VoiceSession.ResyncAfterTeleport(player);
			}
		}
	}
}
