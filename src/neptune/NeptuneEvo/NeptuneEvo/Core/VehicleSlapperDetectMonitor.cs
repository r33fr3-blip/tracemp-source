using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using GTANetworkAPI;
using NeptuneEvo.Accounts;
using NeptuneEvo.Accounts.Models;
using NeptuneEvo.Anticheat;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Utils;
using NeptuneEvo.VehicleData.LocalData;
using NeptuneEvo.VehicleData.LocalData.Models;
using Redage.SDK;

namespace NeptuneEvo.Core;

public static class VehicleSlapperDetectMonitor
{
	private sealed class Sweep
	{
		public DateTime Started;

		public int Cursor;

		public List<ExtVehicle> Vehicles;

		public List<(ExtPlayer player, SessionData sessionData, Vector3 pos, uint dim)> Victims;

		public Dictionary<int, (int cluster, int teleport)> Stats = new Dictionary<int, (int, int)>();

		public HashSet<int> ValidIds = new HashSet<int>();
	}

	private static readonly nLog Log = new nLog("Core.VehicleSlapperDetect");

	private const float ClusterRadiusM = 10f;

	private const int MinVehiclesInCluster = 4;

	private const int MinTeleportedVehicles = 3;

	private const float TeleportDistanceM = 35f;

	private const double MinCacheDeltaSeconds = 1.2;

	private const double TickIntervalSeconds = 1.5;

	private const float SuspectScanRadiusM = 200f;

	private const float PrimarySuspectRadiusM = 80f;

	private const float ClientReportMaxDistanceM = 130f;

	private static readonly TimeSpan StrikeWindow = TimeSpan.FromSeconds(90.0);

	private const int StrikeThreshold = 2;

	private const int RepeatAttributionKickThreshold = 2;

	private static readonly TimeSpan RepeatAttributionWindow = TimeSpan.FromSeconds(45.0);

	private static readonly TimeSpan KickCooldown = TimeSpan.FromSeconds(60.0);

	private static readonly TimeSpan DetectSilence = TimeSpan.FromSeconds(12.0);

	private static readonly TimeSpan ServerClusterSuspectTtl = TimeSpan.FromSeconds(30.0);

	private static readonly TimeSpan RecentClusterTtl = TimeSpan.FromSeconds(5.0);

	private static readonly TimeSpan MutualAttributionWindow = TimeSpan.FromSeconds(30.0);

	private const double MutualSuppressionSilenceSeconds = 18.0;

	private static readonly TimeSpan ClientReportCooldown = TimeSpan.FromSeconds(30.0);

	private static readonly TimeSpan ClientReportCooldownSelf = TimeSpan.FromSeconds(12.0);

	private const int AnticheatTriggerMaxLen = 300;

	private const int ClientMinClusterCount = 4;

	private const int ClientMinHighVzCount = 2;

	private const bool SlapperKicksEnabled = false;

	private static readonly ConcurrentDictionary<int, (Vector3 pos, DateTime msk, uint dim)> GlobalVehicleCache = new ConcurrentDictionary<int, (Vector3, DateTime, uint)>();

	private static readonly ConcurrentDictionary<int, DateTime> ClientReportLastByReporter = new ConcurrentDictionary<int, DateTime>();

	private static readonly ConcurrentDictionary<int, DateTime> RecentClusterByVictimId = new ConcurrentDictionary<int, DateTime>();

	private static readonly ConcurrentDictionary<int, DateTime> ClientReportRejectLogLastByReporter = new ConcurrentDictionary<int, DateTime>();

	private static readonly ConcurrentDictionary<long, DateTime> RecentAttributionByPair = new ConcurrentDictionary<long, DateTime>();

	private static DateTime _tickNextMsk = DateTime.MinValue;

	private static Sweep? _sweep;

	public static void Tick()
	{
		if (_sweep == null && !(ServerTime.NowMsk < _tickNextMsk))
		{
			MainThreadDispatcher.EnqueueBackground("anticheat.vehicleSlapper", Drain, "anticheat.vehicleSlapper");
		}
	}

	private static void Drain()
	{
		try
		{
			Sweep sweep = _sweep;
			if (sweep == null)
			{
				DateTime nowMsk = ServerTime.NowMsk;
				if (nowMsk < _tickNextMsk)
				{
					return;
				}
				_tickNextMsk = nowMsk.AddSeconds(1.5);
				List<(ExtPlayer, SessionData, Vector3, uint)> list = CollectClusterVictims(nowMsk);
				if (list.Count == 0)
				{
					return;
				}
				sweep = new Sweep
				{
					Started = nowMsk,
					Victims = list,
					Vehicles = list.Select(((ExtPlayer player, SessionData sessionData, Vector3 pos, uint dim) target) => target.dim).Distinct().SelectMany(VehicleWorldSnapshotCache.GetInDimension)
						.ToList()
				};
				foreach (var item in list)
				{
					sweep.Stats[item.Item1.Value] = (0, 0);
				}
				_sweep = sweep;
			}
			if ((ServerTime.NowMsk - sweep.Started).TotalSeconds >= 1.5)
			{
				_sweep = null;
				return;
			}
			DateTime started = sweep.Started;
			List<(ExtPlayer, SessionData, Vector3, uint)> victims = sweep.Victims;
			Dictionary<int, (int, int)> stats = sweep.Stats;
			float num = 100f;
			HashSet<int> validIds = sweep.ValidIds;
			List<ExtVehicle> vehicles = sweep.Vehicles;
			long num2 = Environment.TickCount64 + 8;
			int cursor = sweep.Cursor;
			while (sweep.Cursor < vehicles.Count)
			{
				if (sweep.Cursor > cursor && (Environment.TickCount64 >= num2 || sweep.Cursor - cursor >= 16))
				{
					MainThreadDispatcher.EnqueueBackground("anticheat.vehicleSlapper", Drain, "anticheat.vehicleSlapper");
					return;
				}
				ExtVehicle extVehicle = vehicles[sweep.Cursor++];
				try
				{
					if (extVehicle == null || !IsEligibleEmptyVehicle(extVehicle))
					{
						continue;
					}
					int value = extVehicle.Value;
					validIds.Add(value);
					Vector3 position = extVehicle.Position;
					uint dimension = extVehicle.Dimension;
					int vehicleClass = extVehicle.Class;
					bool flag = false;
					if (!IsAirVehicleClass(vehicleClass) && GlobalVehicleCache.TryGetValue(value, out (Vector3, DateTime, uint) value2) && value2.Item3 == dimension && (started - value2.Item2).TotalSeconds >= 1.2 && position.DistanceTo(value2.Item1) > 35f)
					{
						flag = true;
					}
					GlobalVehicleCache[value] = (position, started, dimension);
					foreach (var item2 in victims)
					{
						if (item2.Item4 != dimension || item2.Item3.DistanceToSquared(position) > num)
						{
							continue;
						}
						int value3 = item2.Item1.Value;
						if (stats.TryGetValue(value3, out var value4))
						{
							value4.Item1++;
							if (flag)
							{
								value4.Item2++;
							}
							stats[value3] = value4;
						}
					}
				}
				catch (Exception arg)
				{
					Log.Write($"Tick vehicle foreach Exception: {arg}");
				}
			}
			_sweep = null;
			int[] array = GlobalVehicleCache.Keys.ToArray();
			foreach (int num4 in array)
			{
				if (!validIds.Contains(num4))
				{
					GlobalVehicleCache.TryRemove(num4, out (Vector3, DateTime, uint) _);
				}
			}
			PruneRecentClusters(started);
			PruneRecentAttributions(started);
			HashSet<int> hashSet = new HashSet<int>();
			List<(ExtPlayer, SessionData, int, int)> list2 = new List<(ExtPlayer, SessionData, int, int)>();
			List<(ExtPlayer, SessionData, int, int)> list3 = new List<(ExtPlayer, SessionData, int, int)>();
			foreach (var item3 in victims)
			{
				if (TryBeginSlapperTick(item3.Item1, out SessionData sessionData, out CharacterData _) && sessionData == item3.Item2 && !item3.Item1.IsInVehicle && item3.Item1.Dimension == item3.Item4 && sessionData.VehicleWatchGraceTicks <= 0 && !(ServerTime.NowMsk < sessionData.VehicleSlapperDetectSilenceUntilMsk) && !(item3.Item1.Position.DistanceToSquared(item3.Item3) > num) && stats.TryGetValue(item3.Item1.Value, out var value6) && value6.Item1 >= 4)
				{
					if (value6.Item2 >= 3)
					{
						list3.Add((item3.Item1, item3.Item2, value6.Item1, value6.Item2));
						continue;
					}
					hashSet.Add(item3.Item1.Value);
					list2.Add((item3.Item1, item3.Item2, value6.Item1, value6.Item2));
				}
			}
			foreach (var item4 in list3)
			{
				RecentClusterByVictimId[item4.Item1.Value] = started;
				item4.Item2.VehicleSlapperDetectSilenceUntilMsk = started.Add(DetectSilence);
				AttributeClusterToPrimarySuspect(item4.Item1, item4.Item2, item4.Item3, item4.Item4, hashSet, started);
			}
			ProcessWeakClusterHits(list2, hashSet, started);
		}
		catch (Exception arg2)
		{
			_sweep = null;
			Log.Write($"Tick Exception: {arg2}");
		}
	}

	public static void ProcessClientReport(ExtPlayer reporter, int victimRemoteId, int clusterCount, int highVzCount)
	{
		try
		{
			if (reporter == null || !Main.SafeEntityExists(reporter))
			{
				return;
			}
			SessionData sessionData = reporter.GetSessionData();
			if (sessionData == null || !sessionData.LoggedIn || AnticheatTac.ShouldSkipAdminDetect(reporter))
			{
				return;
			}
			DateTime nowMsk = ServerTime.NowMsk;
			bool flag = reporter.Value == victimRemoteId;
			if (!AllowClientReport(reporter.Value, nowMsk, flag, out string rejectReason))
			{
				LogClientReportRejected(reporter.Value, rejectReason ?? "unknown");
				return;
			}
			if (clusterCount < 4 || highVzCount < 2)
			{
				LogClientReportRejected(reporter.Value, "counts_low");
				return;
			}
			ExtPlayer extPlayer = ResolvePlayerByValue(victimRemoteId);
			if (extPlayer == null)
			{
				LogClientReportRejected(reporter.Value, "victim_not_found");
				return;
			}
			if (!flag && (reporter.Dimension != extPlayer.Dimension || reporter.Position.DistanceTo2D(extPlayer.Position) > 130f))
			{
				LogClientReportRejected(reporter.Value, "reporter_too_far");
				return;
			}
			ExtPlayer extPlayer2 = ResolvePrimarySuspect(extPlayer, nowMsk, null, out var soleCandidate);
			if (extPlayer2 == null && !flag && reporter.Value != extPlayer.Value && !reporter.IsInVehicle && reporter.Dimension == extPlayer.Dimension && reporter.Position.DistanceToSquared(extPlayer.Position) <= 40000f && TryBeginSlapperTick(reporter, out SessionData _, out CharacterData characterData))
			{
				extPlayer2 = reporter;
			}
			if (extPlayer2 == null)
			{
				LogClientReportRejected(reporter.Value, "no_primary");
				return;
			}
			if (!TryBeginSlapperTick(extPlayer2, out SessionData sessionData3, out characterData) || sessionData3 == null)
			{
				LogClientReportRejected(reporter.Value, "primary_ineligible");
				return;
			}
			string text = $"phase=client_report|victim={victimRemoteId}|cluster={clusterCount}|vz={highVzCount}|primarySuspect={extPlayer2.Value}|reporter={reporter.Value}|sole={soleCandidate}|self={flag}";
			if (text.Length > 300)
			{
				text = text.Substring(0, 300);
			}
			RecentClusterByVictimId[victimRemoteId] = nowMsk;
			sessionData3.VehicleSlapperServerClusterSuspectUntilMsk = nowMsk.Add(ServerClusterSuspectTtl);
			TryKickSuspect(extPlayer2, sessionData3, text);
			LogClientReport(reporter, extPlayer, extPlayer2, clusterCount, highVzCount, text, kicked: false);
		}
		catch (Exception arg)
		{
			Log.Write($"ProcessClientReport Exception: {arg}");
		}
	}

	private static ExtPlayer? ResolvePlayerByValue(int playerValue)
	{
		ExtPlayer playerByID = Main.GetPlayerByID(playerValue);
		if (playerByID != null && Main.SafeEntityExists(playerByID))
		{
			return playerByID;
		}
		foreach (ExtPlayer item in NAPI.Pools.GetAllPlayers().Cast<ExtPlayer>())
		{
			if (item.Value == playerValue && Main.SafeEntityExists(item))
			{
				return item;
			}
		}
		return null;
	}

	public static void BeforeServerMovedVehicle(ExtVehicle vehicle)
	{
		try
		{
			if (vehicle == null || !vehicle.Exists)
			{
				return;
			}
			HashSet<int> hashSet = new HashSet<int>();
			VehicleLocalData vehicleLocalData = vehicle.GetVehicleLocalData();
			if (vehicleLocalData?.AttachToPlayer != null)
			{
				ExtPlayer attachToPlayer = vehicleLocalData.AttachToPlayer;
				Selecting.ForceDetachFromTrunk(attachToPlayer, vehicle, placeAtTrunk: true, clientIsDeath: true, "vehicleMove");
				if (attachToPlayer != null && attachToPlayer.Exists)
				{
					hashSet.Add(attachToPlayer.Value);
				}
			}
			ExtPlayer extPlayer = ExtPlayer.FromEntity(NAPI.Vehicle.GetVehicleDriver(vehicle));
			if (extPlayer != null && Main.SafeEntityExists(extPlayer))
			{
				TeleportDetectMonitor.ArmServerTeleport(extPlayer);
				hashSet.Add(extPlayer.Value);
			}
			if (vehicleLocalData?.Occupants != null)
			{
				foreach (ExtPlayer item in vehicleLocalData.Occupants.ToList())
				{
					if (!(item == null) && Main.SafeEntityExists(item) && hashSet.Add(item.Value))
					{
						TeleportDetectMonitor.ArmServerTeleport(item);
					}
				}
			}
			if (hashSet.Count != 0)
			{
				return;
			}
			try
			{
				List<Entity> vehicleOccupants = NAPI.Vehicle.GetVehicleOccupants(vehicle);
				if (vehicleOccupants == null)
				{
					return;
				}
				foreach (Entity item2 in vehicleOccupants)
				{
					ExtPlayer extPlayer2 = ExtPlayer.FromEntity(item2);
					if (!(extPlayer2 == null) && Main.SafeEntityExists(extPlayer2) && hashSet.Add(extPlayer2.Value))
					{
						TeleportDetectMonitor.ArmServerTeleport(extPlayer2);
					}
				}
			}
			catch
			{
			}
		}
		catch (Exception arg)
		{
			Log.Write($"BeforeServerMovedVehicle Exception: {arg}");
		}
	}

	public static void MoveVehicleArmed(ExtVehicle vehicle, Vector3 position, Vector3? rotation = null, uint? dimension = null)
	{
		try
		{
			if (!(vehicle == null) && vehicle.Exists)
			{
				BeforeServerMovedVehicle(vehicle);
				vehicle.Position = position;
				if (rotation != null)
				{
					vehicle.Rotation = rotation;
				}
				if (dimension.HasValue)
				{
					Trigger.Dimension(vehicle, dimension.Value);
				}
				AfterServerMovedVehicle(vehicle);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"MoveVehicleArmed Exception: {arg}");
		}
	}

	public static void AfterServerMovedVehicle(ExtVehicle vehicle)
	{
		try
		{
			if (vehicle == null || !vehicle.Exists)
			{
				return;
			}
			HashSet<int> hashSet = new HashSet<int>();
			ExtPlayer extPlayer = ExtPlayer.FromEntity(NAPI.Vehicle.GetVehicleDriver(vehicle));
			if (extPlayer != null && Main.SafeEntityExists(extPlayer))
			{
				ExtendSlapperSilenceForPlayer(extPlayer);
				SessionData sessionData = extPlayer.GetSessionData();
				if (sessionData != null)
				{
					sessionData.VehicleWatchGraceTicks = 12;
				}
				TeleportDetectMonitor.ResetAfterServerTeleport(extPlayer);
				hashSet.Add(extPlayer.Value);
			}
			VehicleLocalData vehicleLocalData = vehicle.GetVehicleLocalData();
			if (vehicleLocalData?.Occupants != null)
			{
				foreach (ExtPlayer item in vehicleLocalData.Occupants.ToList())
				{
					if (!(item == null) && Main.SafeEntityExists(item) && hashSet.Add(item.Value))
					{
						ExtendSlapperSilenceForPlayer(item);
						TeleportDetectMonitor.ResetAfterServerTeleport(item);
					}
				}
			}
			ExtendSlapperSilenceNearPosition(vehicle.Position, vehicle.Dimension, 25f, 4.0);
		}
		catch (Exception arg)
		{
			Log.Write($"AfterServerMovedVehicle Exception: {arg}");
		}
	}

	public static void ExtendSlapperSilenceForPlayer(ExtPlayer player, double seconds = 8.0)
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
				if (dateTime > sessionData.VehicleSlapperDetectSilenceUntilMsk)
				{
					sessionData.VehicleSlapperDetectSilenceUntilMsk = dateTime;
				}
				sessionData.VehicleSlapperStrikeTimes?.Clear();
				sessionData.VehicleSlapperRepeatAttributionStreak = 0;
			}
		}
		catch (Exception arg)
		{
			Log.Write($"ExtendSlapperSilenceForPlayer Exception: {arg}");
		}
	}

	public static void ExtendSlapperSilenceNearPosition(Vector3 pos, uint dim, float radiusM, double seconds = 12.0)
	{
		try
		{
			DateTime dateTime = ServerTime.NowMsk.AddSeconds(seconds);
			float num = radiusM * radiusM;
			foreach (ExtPlayer item in NAPI.Pools.GetAllPlayers().Cast<ExtPlayer>())
			{
				try
				{
					if (!Main.SafeEntityExists(item) || item.Dimension != dim || item.Position.DistanceToSquared(pos) > num)
					{
						continue;
					}
					SessionData sessionData = item.GetSessionData();
					if (sessionData != null)
					{
						if (dateTime > sessionData.VehicleSlapperDetectSilenceUntilMsk)
						{
							sessionData.VehicleSlapperDetectSilenceUntilMsk = dateTime;
						}
						sessionData.VehicleSlapperStrikeTimes?.Clear();
						sessionData.VehicleSlapperRepeatAttributionStreak = 0;
					}
				}
				catch (Exception arg)
				{
					Log.Write($"ExtendSlapperSilenceNearPosition foreach Exception: {arg}");
				}
			}
		}
		catch (Exception arg2)
		{
			Log.Write($"ExtendSlapperSilenceNearPosition Exception: {arg2}");
		}
	}

	private static List<(ExtPlayer player, SessionData sessionData, Vector3 pos, uint dim)> CollectClusterVictims(DateTime now)
	{
		List<(ExtPlayer, SessionData, Vector3, uint)> list = new List<(ExtPlayer, SessionData, Vector3, uint)>();
		foreach (ExtPlayer item in NAPI.Pools.GetAllPlayers().Cast<ExtPlayer>())
		{
			try
			{
				if (TryBeginSlapperTick(item, out SessionData sessionData, out CharacterData _) && sessionData != null && !item.IsInVehicle && sessionData.VehicleWatchGraceTicks <= 0 && !(now < sessionData.VehicleSlapperDetectSilenceUntilMsk))
				{
					list.Add((item, sessionData, item.Position, item.Dimension));
				}
			}
			catch (Exception arg)
			{
				Log.Write($"CollectClusterVictims foreach Exception: {arg}");
			}
		}
		return list;
	}

	private static void PruneRecentClusters(DateTime now)
	{
		KeyValuePair<int, DateTime>[] array = RecentClusterByVictimId.ToArray();
		for (int i = 0; i < array.Length; i++)
		{
			KeyValuePair<int, DateTime> keyValuePair = array[i];
			if (now - keyValuePair.Value > RecentClusterTtl)
			{
				RecentClusterByVictimId.TryRemove(keyValuePair.Key, out var _);
			}
		}
	}

	private static void PruneRecentAttributions(DateTime now)
	{
		KeyValuePair<long, DateTime>[] array = RecentAttributionByPair.ToArray();
		for (int i = 0; i < array.Length; i++)
		{
			KeyValuePair<long, DateTime> keyValuePair = array[i];
			if (now - keyValuePair.Value > MutualAttributionWindow)
			{
				RecentAttributionByPair.TryRemove(keyValuePair.Key, out var _);
			}
		}
	}

	private static long AttributionPairKey(int victimId, int suspectId)
	{
		return ((long)victimId << 32) | (uint)suspectId;
	}

	private static bool IsRecentClusterVictim(int playerId, DateTime now)
	{
		if (!RecentClusterByVictimId.TryGetValue(playerId, out var value))
		{
			return false;
		}
		return now - value <= RecentClusterTtl;
	}

	private static bool IsReverseAttributionRecent(int victimId, int suspectId, DateTime now)
	{
		if (!RecentAttributionByPair.TryGetValue(AttributionPairKey(suspectId, victimId), out var value))
		{
			return false;
		}
		return now - value <= MutualAttributionWindow;
	}

	private static void RecordAttribution(int victimId, int suspectId, DateTime now)
	{
		RecentAttributionByPair[AttributionPairKey(victimId, suspectId)] = now;
		if (RecentAttributionByPair.Count >= 8000)
		{
			PruneRecentAttributions(now);
		}
	}

	private static bool IsCoVictimSuspect(int suspectId, HashSet<int>? weakVictimIdsThisTick, DateTime now)
	{
		if (weakVictimIdsThisTick != null && weakVictimIdsThisTick.Contains(suspectId))
		{
			return true;
		}
		return IsRecentClusterVictim(suspectId, now);
	}

	private static void SuppressMutualAttribution(ExtPlayer victim, ExtPlayer suspect, string detail, DateTime now)
	{
		ExtendSlapperSilenceForPlayer(victim, 18.0);
		if (suspect != null)
		{
			ExtendSlapperSilenceForPlayer(suspect, 18.0);
		}
		Log.Write($"vehicle_slapper {detail} victim={victim?.Value ?? (-1)} suspect={suspect?.Value ?? (-1)}", nLog.Type.Warn);
	}

	private static void ProcessWeakClusterHits(List<(ExtPlayer player, SessionData sessionData, int cluster, int teleport)> weakHits, HashSet<int> weakVictimIds, DateTime now)
	{
		if (weakHits.Count == 0)
		{
			return;
		}
		List<(ExtPlayer, SessionData, ExtPlayer, SessionData)> list = new List<(ExtPlayer, SessionData, ExtPlayer, SessionData)>();
		List<(ExtPlayer, SessionData, ExtPlayer, SessionData, string)> list2 = new List<(ExtPlayer, SessionData, ExtPlayer, SessionData, string)>();
		foreach (var weakHit in weakHits)
		{
			RecentClusterByVictimId[weakHit.player.Value] = now;
			if (weakHit.teleport == 0)
			{
				weakHit.sessionData.VehicleSlapperDetectSilenceUntilMsk = now.AddSeconds(6.0);
				ExtPlayer extPlayer = ResolvePrimarySuspect(weakHit.player, now, weakVictimIds, out var _);
				if (!(extPlayer == null))
				{
					SessionData sessionData = extPlayer.GetSessionData();
					if (sessionData != null)
					{
						list.Add((weakHit.player, weakHit.sessionData, extPlayer, sessionData));
					}
				}
				continue;
			}
			string arg = $"phase=server_cluster_weak|victim={weakHit.player.Value}|cluster={weakHit.cluster}|tp={weakHit.teleport}";
			ExtPlayer extPlayer2 = ResolvePrimarySuspect(weakHit.player, now, weakVictimIds, out var soleCandidate2);
			if (extPlayer2 == null)
			{
				weakHit.sessionData.VehicleSlapperDetectSilenceUntilMsk = now.AddSeconds(6.0);
				continue;
			}
			SessionData sessionData2 = extPlayer2.GetSessionData();
			if (sessionData2 == null)
			{
				weakHit.sessionData.VehicleSlapperDetectSilenceUntilMsk = now.AddSeconds(6.0);
				continue;
			}
			sessionData2.VehicleSlapperServerClusterSuspectUntilMsk = now.Add(ServerClusterSuspectTtl);
			string text = $"{arg}|primarySuspect={extPlayer2.Value}|sole={soleCandidate2}";
			if (text.Length > 300)
			{
				text = text.Substring(0, 300);
			}
			list2.Add((weakHit.player, weakHit.sessionData, extPlayer2, sessionData2, text));
		}
		ProcessWeakObserveOnly(list, weakVictimIds, now);
		ProcessWeakStrikePending(list2, weakVictimIds, now);
	}

	private static void ProcessWeakObserveOnly(List<(ExtPlayer victim, SessionData victimSession, ExtPlayer primary, SessionData primarySession)> items, HashSet<int> weakVictimIds, DateTime now)
	{
		if (items.Count == 0)
		{
			return;
		}
		HashSet<int> hashSet = BuildWeakMutualPlayerIds(items.Select(((ExtPlayer victim, SessionData victimSession, ExtPlayer primary, SessionData primarySession) x) => (x.victim.Value, x.primary.Value)).ToList(), now);
		foreach (var item in items)
		{
			int value = item.victim.Value;
			int value2 = item.primary.Value;
			if (hashSet.Contains(value) || hashSet.Contains(value2))
			{
				SuppressMutualAttribution(item.victim, item.primary, "phase=mutual_suppressed|weak=0", now);
				item.victimSession.VehicleSlapperDetectSilenceUntilMsk = now.Add(DetectSilence);
			}
			else if (IsCoVictimSuspect(value2, weakVictimIds, now))
			{
				item.victimSession.VehicleSlapperDetectSilenceUntilMsk = now.AddSeconds(6.0);
			}
		}
	}

	private static void ProcessWeakStrikePending(List<(ExtPlayer victim, SessionData victimSession, ExtPlayer primary, SessionData primarySession, string detail)> pending, HashSet<int> weakVictimIds, DateTime now)
	{
		if (pending.Count == 0)
		{
			return;
		}
		HashSet<int> hashSet = BuildWeakMutualPlayerIds(pending.Select(((ExtPlayer victim, SessionData victimSession, ExtPlayer primary, SessionData primarySession, string detail) x) => (x.victim.Value, x.primary.Value)).ToList(), now);
		foreach (var item in pending)
		{
			int value = item.victim.Value;
			int value2 = item.primary.Value;
			if (hashSet.Contains(value) || hashSet.Contains(value2))
			{
				SuppressMutualAttribution(item.victim, item.primary, "phase=mutual_suppressed|weak=1", now);
				item.victimSession.VehicleSlapperDetectSilenceUntilMsk = now.Add(DetectSilence);
			}
			else if (IsCoVictimSuspect(value2, weakVictimIds, now))
			{
				item.victimSession.VehicleSlapperDetectSilenceUntilMsk = now.AddSeconds(6.0);
			}
			else
			{
				item.victimSession.VehicleSlapperDetectSilenceUntilMsk = now.Add(DetectSilence);
				ApplyAttributionStrike(item.primary, item.primarySession, item.victim, item.victimSession, value, 1, item.detail);
			}
		}
	}

	private static HashSet<int> BuildWeakMutualPlayerIds(List<(int victimId, int suspectId)> pairs, DateTime now)
	{
		HashSet<int> hashSet = new HashSet<int>();
		for (int i = 0; i < pairs.Count; i++)
		{
			int item = pairs[i].victimId;
			int item2 = pairs[i].suspectId;
			bool flag = false;
			for (int j = 0; j < pairs.Count; j++)
			{
				if (i != j && pairs[j].victimId == item2 && pairs[j].suspectId == item)
				{
					flag = true;
					break;
				}
			}
			if (flag || IsReverseAttributionRecent(item, item2, now))
			{
				hashSet.Add(item);
				hashSet.Add(item2);
			}
		}
		return hashSet;
	}

	private static bool AllowClientReport(int reporterValue, DateTime now, bool isSelfReport, out string? rejectReason)
	{
		rejectReason = null;
		TimeSpan timeSpan = (isSelfReport ? ClientReportCooldownSelf : ClientReportCooldown);
		if (ClientReportLastByReporter.TryGetValue(reporterValue, out var value) && now - value < timeSpan)
		{
			rejectReason = "cooldown";
			return false;
		}
		ClientReportLastByReporter[reporterValue] = now;
		if (ClientReportLastByReporter.Count >= 4000)
		{
			DateTime dateTime = now.AddHours(-2.0);
			KeyValuePair<int, DateTime>[] array = ClientReportLastByReporter.ToArray();
			for (int i = 0; i < array.Length; i++)
			{
				KeyValuePair<int, DateTime> keyValuePair = array[i];
				if (keyValuePair.Value < dateTime)
				{
					ClientReportLastByReporter.TryRemove(keyValuePair.Key, out var _);
				}
			}
		}
		return true;
	}

	private static void LogClientReportRejected(int reporterValue, string reason)
	{
		DateTime nowMsk = ServerTime.NowMsk;
		if (!ClientReportRejectLogLastByReporter.TryGetValue(reporterValue, out var value) || !(nowMsk - value < ClientReportCooldown))
		{
			ClientReportRejectLogLastByReporter[reporterValue] = nowMsk;
			Log.Write($"vehicle_slapper client_report rejected reporter={reporterValue} reason={reason}", nLog.Type.Warn);
		}
	}

	private static void LogClientReport(ExtPlayer reporter, ExtPlayer victim, ExtPlayer primary, int clusterCount, int highVzCount, string detail, bool kicked)
	{
		try
		{
			CharacterData characterData = reporter.GetCharacterData();
			AccountData accountData = reporter.GetAccountData();
			SessionData sessionData = reporter.GetSessionData();
			GameLog.Anticheat("vehicle_slapper", reporter.Name ?? "Unknown", characterData?.UUID ?? (-1), (accountData != null && accountData.AccountId > 0) ? new long?(accountData.AccountId) : ((long?)null), sessionData?.Address ?? reporter.Address ?? "", detail, banned: false);
			string text = victim.Name?.Replace("_", " ") ?? "?";
			string text2 = primary.Name?.Replace("_", " ") ?? "?";
			string text3 = reporter.Name?.Replace("_", " ") ?? "?";
			string text4 = (kicked ? "KICK" : "strike");
			Log.Write($"slapper {text4}: suspect {text2}({primary.Value}) victim {text}({victim.Value}) c={clusterCount} vz={highVzCount} by {text3}", nLog.Type.Warn);
		}
		catch (Exception arg)
		{
			Log.Write($"LogClientReport Exception: {arg}");
		}
	}

	private static bool TryBeginSlapperTick(ExtPlayer player, [NotNullWhen(true)] out SessionData? sessionData, [NotNullWhen(true)] out CharacterData? characterData)
	{
		sessionData = null;
		characterData = null;
		if (!Main.SafeEntityExists(player))
		{
			return false;
		}
		sessionData = player.GetSessionData();
		if (sessionData == null || !sessionData.LoggedIn)
		{
			return false;
		}
		characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return false;
		}
		if (AnticheatTac.ShouldSkipAdminDetect(player))
		{
			return false;
		}
		if (sessionData.DeathData != null && sessionData.DeathData.InDeath)
		{
			return false;
		}
		if (sessionData.IsLoadCharacterInProgress)
		{
			return false;
		}
		if (sessionData.InCpMode)
		{
			return false;
		}
		if (sessionData.AttachToVehicle != null)
		{
			return false;
		}
		if (sessionData.CarryPlayer != null)
		{
			return false;
		}
		if (sessionData.Following != null || sessionData.Follower != null)
		{
			return false;
		}
		return true;
	}

	private static bool IsEligibleEmptyVehicle(ExtVehicle extVehicle)
	{
		if (extVehicle == null || !extVehicle.Exists)
		{
			return false;
		}
		if (NAPI.Vehicle.GetVehicleDriver(extVehicle) != null)
		{
			return false;
		}
		if (extVehicle.Class == 21)
		{
			return false;
		}
		VehicleLocalData vehicleLocalData = extVehicle.GetVehicleLocalData();
		if (vehicleLocalData != null)
		{
			if (vehicleLocalData.AttachToPlayer != null)
			{
				return false;
			}
			if (vehicleLocalData.IsFbAttach)
			{
				return false;
			}
		}
		return true;
	}

	private static bool IsAirVehicleClass(int vehicleClass)
	{
		if (vehicleClass != 14 && vehicleClass != 15)
		{
			return vehicleClass == 16;
		}
		return true;
	}

	private static ExtPlayer? ResolvePrimarySuspect(ExtPlayer victim, DateTime now, HashSet<int>? weakVictimIdsThisTick, out bool soleCandidate)
	{
		soleCandidate = false;
		Vector3 position = victim.Position;
		uint dimension = victim.Dimension;
		float num = 40000f;
		float num2 = 6400f;
		ExtPlayer extPlayer = null;
		float num3 = float.MaxValue;
		ExtPlayer extPlayer2 = null;
		float num4 = float.MaxValue;
		int num5 = 0;
		foreach (ExtPlayer item in NAPI.Pools.GetAllPlayers().Cast<ExtPlayer>())
		{
			try
			{
				if (item == victim || !Main.SafeEntityExists(item) || item.Dimension != dimension || IsCoVictimSuspect(item.Value, weakVictimIdsThisTick, now))
				{
					continue;
				}
				float num6 = item.Position.DistanceToSquared(position);
				if (num6 > num || !TryBeginSlapperTick(item, out SessionData _, out CharacterData _) || item.IsInVehicle)
				{
					continue;
				}
				if (num6 <= num2)
				{
					num5++;
					if (num6 < num3)
					{
						num3 = num6;
						extPlayer = item;
					}
				}
				if (num6 < num4)
				{
					num4 = num6;
					extPlayer2 = item;
				}
			}
			catch (Exception arg)
			{
				Log.Write($"ResolvePrimarySuspect foreach Exception: {arg}");
			}
		}
		soleCandidate = num5 == 1;
		return extPlayer ?? extPlayer2;
	}

	private static void AttributeClusterToPrimarySuspect(ExtPlayer victim, SessionData victimSession, int clusterCount, int teleportCount, HashSet<int> weakVictimIdsThisTick, DateTime now)
	{
		ExtPlayer extPlayer = ResolvePrimarySuspect(victim, now, weakVictimIdsThisTick, out var soleCandidate);
		if (extPlayer == null)
		{
			victimSession.VehicleSlapperDetectSilenceUntilMsk = now.AddSeconds(6.0);
			return;
		}
		SessionData sessionData = extPlayer.GetSessionData();
		if (sessionData == null)
		{
			victimSession.VehicleSlapperDetectSilenceUntilMsk = now.AddSeconds(6.0);
			return;
		}
		int value = victim.Value;
		int value2 = extPlayer.Value;
		if (IsReverseAttributionRecent(value, value2, now) || IsCoVictimSuspect(value2, weakVictimIdsThisTick, now))
		{
			SuppressMutualAttribution(victim, extPlayer, $"phase=mutual_suppressed|strong=1|victim={value}|suspect={value2}|cluster={clusterCount}|tp={teleportCount}", now);
			return;
		}
		sessionData.VehicleSlapperServerClusterSuspectUntilMsk = now.Add(ServerClusterSuspectTtl);
		string text = $"phase=server_cluster|victim={value}|cluster={clusterCount}|tp={teleportCount}|primarySuspect={value2}|sole={soleCandidate}";
		if (text.Length > 300)
		{
			text = text.Substring(0, 300);
		}
		RecordAttribution(value, value2, now);
		LogClusterEvent(victim, victimSession, text);
		TryKickSuspect(extPlayer, sessionData, text);
	}

	private static void ApplyAttributionStrike(ExtPlayer primary, SessionData suspectSession, ExtPlayer victim, SessionData victimSession, int victimId, int weight, string detail)
	{
		DateTime nowMsk = ServerTime.NowMsk;
		bool num = suspectSession.VehicleSlapperLastAttributedVictimId != victimId || nowMsk - suspectSession.VehicleSlapperLastAttributionMsk > RepeatAttributionWindow;
		if (suspectSession.VehicleSlapperLastAttributedVictimId == victimId && nowMsk - suspectSession.VehicleSlapperLastAttributionMsk <= RepeatAttributionWindow)
		{
			suspectSession.VehicleSlapperRepeatAttributionStreak++;
		}
		else
		{
			suspectSession.VehicleSlapperRepeatAttributionStreak = 1;
			suspectSession.VehicleSlapperLastAttributedVictimId = victimId;
		}
		suspectSession.VehicleSlapperLastAttributionMsk = nowMsk;
		RecordAttribution(victimId, primary.Value, nowMsk);
		if (num && victimSession != null)
		{
			LogClusterEvent(victim, victimSession, detail);
		}
		if (suspectSession.VehicleSlapperRepeatAttributionStreak >= 2)
		{
			TryKickSuspect(primary, suspectSession, detail);
		}
		else
		{
			AddStrike(primary, suspectSession, weight, detail, logStrike: false);
		}
	}

	private static void LogClusterEvent(ExtPlayer victim, SessionData victimSession, string detail)
	{
		try
		{
			AdminConsole.AntiCheatTriggerDatabaseOnly(victim, (detail.Length > 128) ? detail.Substring(0, 128) : detail);
			CharacterData characterData = victim.GetCharacterData();
			AccountData accountData = victim.GetAccountData();
			GameLog.Anticheat("vehicle_slapper", victim.Name ?? "Unknown", characterData?.UUID ?? (-1), (accountData != null && accountData.AccountId > 0) ? new long?(accountData.AccountId) : ((long?)null), victimSession.Address ?? victim.Address ?? "", detail, banned: false);
		}
		catch (Exception arg)
		{
			Log.Write($"LogClusterEvent Exception: {arg}");
		}
	}

	private static void AddStrike(ExtPlayer suspect, SessionData sessionData, int weight, string detail, bool logStrike = true)
	{
		DateTime nowMsk = ServerTime.NowMsk;
		List<DateTime> list = sessionData.VehicleSlapperStrikeTimes;
		if (list == null)
		{
			list = (sessionData.VehicleSlapperStrikeTimes = new List<DateTime>());
		}
		DateTime cutoff = nowMsk - StrikeWindow;
		list.RemoveAll((DateTime t) => t < cutoff);
		for (int num = 0; num < weight; num++)
		{
			list.Add(nowMsk);
		}
		if (list.Count >= 2)
		{
			TryKickSuspect(suspect, sessionData, detail);
		}
		else if (logStrike)
		{
			Log.Write($"vehicle_slapper strike suspect={suspect?.Value ?? (-1)} strikes={list.Count} {detail}", nLog.Type.Warn);
		}
	}

	private static void TryKickSuspect(ExtPlayer suspect, SessionData sessionData, string detail)
	{
	}
}
