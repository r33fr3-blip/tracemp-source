using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using GTANetworkAPI;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Handles;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Utils;
using Redage.SDK;

namespace NeptuneEvo.Core;

public static class PlayerWorldSnapshotCache
{
	public const int RefreshIntervalMs = 1000;

	public const int MaxStaleMs = 1000;

	private static readonly ConcurrentDictionary<int, PlayerWorldRecord> ByPlayerId = new ConcurrentDictionary<int, PlayerWorldRecord>();

	private static List<ExtPlayer> _refreshPlayers = new List<ExtPlayer>();

	private static int _refreshCursor;

	private static bool _refreshRunning;

	private static long _lastPublishTick;

	private static long _lastRefreshTick;

	private static long _maxObservedStaleMs;

	private static long _windowMaxStaleMs;

	private static readonly long[] _staleBuckets = new long[5];

	private static readonly long[] _windowStaleBuckets = new long[5];

	public static long MaxObservedStaleMs => Interlocked.Read(in _maxObservedStaleMs);

	public static string FormatStaleDistribution()
	{
		return $"playerStale b0_250={Interlocked.Read(in _staleBuckets[0])} " + $"b250_500={Interlocked.Read(in _staleBuckets[1])} " + $"b500_1k={Interlocked.Read(in _staleBuckets[2])} " + $"b1k_2k={Interlocked.Read(in _staleBuckets[3])} " + $"b2kplus={Interlocked.Read(in _staleBuckets[4])} " + $"max={MaxObservedStaleMs}ms";
	}

	public static string ExportStaleWindowAndReset()
	{
		long num = Interlocked.Exchange(ref _windowStaleBuckets[0], 0L);
		long num2 = Interlocked.Exchange(ref _windowStaleBuckets[1], 0L);
		long num3 = Interlocked.Exchange(ref _windowStaleBuckets[2], 0L);
		long num4 = Interlocked.Exchange(ref _windowStaleBuckets[3], 0L);
		long num5 = Interlocked.Exchange(ref _windowStaleBuckets[4], 0L);
		long num6 = Interlocked.Exchange(ref _windowMaxStaleMs, 0L);
		return $"playerStaleWin b0_250={num} b250_500={num2} b500_1k={num3} b1k_2k={num4} b2kplus={num5} max={num6}ms";
	}

	private static void ObserveStaleSample(long ageMs)
	{
		ageMs = Math.Max(0L, ageMs);
		int num = ((ageMs >= 250) ? ((ageMs < 500) ? 1 : ((ageMs < 1000) ? 2 : ((ageMs < 2000) ? 3 : 4))) : 0);
		Interlocked.Increment(ref _staleBuckets[num]);
		Interlocked.Increment(ref _windowStaleBuckets[num]);
		if (ageMs > Interlocked.Read(in _windowMaxStaleMs))
		{
			Interlocked.Exchange(ref _windowMaxStaleMs, ageMs);
		}
		if (ageMs > Interlocked.Read(in _maxObservedStaleMs))
		{
			Interlocked.Exchange(ref _maxObservedStaleMs, ageMs);
		}
	}

	public static void UpsertFromPlayer(ExtPlayer player)
	{
		if (!(player == null) && player.Exists && TryBuild(player, out PlayerWorldRecord record) && record != null)
		{
			ByPlayerId[player.Value] = record;
		}
	}

	public static void Remove(int playerId)
	{
		if (playerId >= 0)
		{
			ByPlayerId.TryRemove(playerId, out PlayerWorldRecord _);
		}
	}

	public static void SetFps(int playerId, byte fps)
	{
		if (ByPlayerId.TryGetValue(playerId, out PlayerWorldRecord value) && value != null)
		{
			value.Fps = fps;
		}
	}

	public static void SetView(int playerId, float x, float y, float z, float heading, ushort dim)
	{
		if (ByPlayerId.TryGetValue(playerId, out PlayerWorldRecord value) && value != null)
		{
			value.X = x;
			value.Y = y;
			value.Z = z;
			value.Heading = heading;
			value.Dim = dim;
		}
	}

	public static void RefreshShard()
	{
		long tickCount = Environment.TickCount64;
		if (_refreshRunning)
		{
			MainThreadDispatcher.EnqueueBackground("player-world-snapshot", RefreshNextShard);
		}
		else if (tickCount - _lastRefreshTick >= 975)
		{
			_lastRefreshTick = tickCount;
			_refreshPlayers = Main.CapturePeriodicPoolPlayers().Players;
			_refreshCursor = 0;
			_refreshRunning = true;
			RefreshNextShard();
		}
	}

	private static void RefreshNextShard()
	{
		if (!_refreshRunning)
		{
			return;
		}
		try
		{
			long tickCount = Environment.TickCount64;
			int num = 0;
			while (_refreshCursor < _refreshPlayers.Count && num++ < 16)
			{
				ExtPlayer extPlayer = _refreshPlayers[_refreshCursor++];
				if (extPlayer != null && Main.PlayerIdToEntity.TryGetValue(extPlayer.Value, out ExtPlayer value) && (object)extPlayer == value && extPlayer.Exists)
				{
					if (ByPlayerId.TryGetValue(extPlayer.Value, out PlayerWorldRecord value2))
					{
						ObserveStaleSample(tickCount - value2.UpdatedAtTick);
					}
					UpsertFromPlayer(extPlayer);
				}
				if (Environment.TickCount64 - tickCount >= 4)
				{
					break;
				}
			}
			if (_refreshCursor < _refreshPlayers.Count)
			{
				MainThreadDispatcher.EnqueueBackground("player-world-snapshot", RefreshNextShard);
				return;
			}
			foreach (int key in ByPlayerId.Keys)
			{
				if (!Main.PlayerIdToEntity.ContainsKey(key))
				{
					ByPlayerId.TryRemove(key, out PlayerWorldRecord _);
				}
			}
			_refreshPlayers = new List<ExtPlayer>();
			_refreshRunning = false;
		}
		catch (Exception arg)
		{
			_refreshRunning = false;
			Main.Log.Write($"Player world snapshot refresh failed: {arg}");
		}
	}

	public static List<PlayerWorldRecord> CaptureImmutable()
	{
		_lastPublishTick = Environment.TickCount64;
		List<PlayerWorldRecord> list = new List<PlayerWorldRecord>(ByPlayerId.Count);
		foreach (KeyValuePair<int, PlayerWorldRecord> item in ByPlayerId)
		{
			PlayerWorldRecord value = item.Value;
			list.Add(new PlayerWorldRecord
			{
				PlayerId = value.PlayerId,
				Uuid = value.Uuid,
				X = value.X,
				Y = value.Y,
				Z = value.Z,
				Heading = value.Heading,
				Dim = value.Dim,
				Dyn = value.Dyn,
				VehId = value.VehId,
				Ping = value.Ping,
				Health = value.Health,
				Armor = value.Armor,
				Fps = value.Fps,
				PacketLoss = value.PacketLoss,
				LoggedIn = value.LoggedIn,
				IsAlive = value.IsAlive,
				OrganizationId = value.OrganizationId,
				AdminLvl = value.AdminLvl,
				UpdatedAtTick = value.UpdatedAtTick
			});
		}
		return list;
	}

	public static IEnumerable<PlayerWorldRecord> GetLiveView()
	{
		return ByPlayerId.Values;
	}

	private static bool TryBuild(ExtPlayer player, out PlayerWorldRecord? record)
	{
		record = null;
		uint uuid = 0u;
		bool loggedIn = false;
		bool isAlive = false;
		int organizationId = 0;
		int adminLvl = 0;
		if (player.GetLoginIn())
		{
			loggedIn = true;
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				if (characterData.UUID > 0)
				{
					uuid = (uint)characterData.UUID;
				}
				isAlive = characterData.IsAlive;
				adminLvl = characterData.AdminLVL;
				OrganizationMemberData organizationData = player.OrganizationData;
				if (organizationData != null)
				{
					organizationId = organizationData.Id;
				}
			}
		}
		ResolveTransform(player, out Vector3 pos, out float heading, out uint dim, out ushort vehId);
		ushort dyn = 0;
		if (player.Value >= 0 && player.Value <= 65535)
		{
			dyn = (ushort)player.Value;
		}
		ushort ping = 0;
		try
		{
			int num = player.Ping;
			if (num < 0)
			{
				num = 0;
			}
			if (num > 65535)
			{
				num = 65535;
			}
			ping = (ushort)num;
		}
		catch
		{
		}
		byte fps = 0;
		try
		{
			if (player.HasData("PlayersOnline.Fps"))
			{
				fps = player.GetData<byte>("PlayersOnline.Fps");
			}
		}
		catch
		{
		}
		record = new PlayerWorldRecord
		{
			PlayerId = player.Value,
			Uuid = uuid,
			X = pos.X,
			Y = pos.Y,
			Z = pos.Z,
			Heading = heading,
			Dim = (ushort)dim,
			Dyn = dyn,
			VehId = vehId,
			Ping = ping,
			Health = NormalizeHealth(player.Health),
			Armor = ClampToByte(player.Armor),
			Fps = fps,
			PacketLoss = 0,
			LoggedIn = loggedIn,
			IsAlive = isAlive,
			OrganizationId = organizationId,
			AdminLvl = adminLvl,
			UpdatedAtTick = Environment.TickCount64
		};
		return true;
	}

	private static void ResolveTransform(ExtPlayer player, out Vector3 pos, out float heading, out uint dim, out ushort vehId)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData?.AdminData != null)
		{
			AdminData adminData = sessionData.AdminData;
			if (adminData.SpMode && adminData.SPPlayer >= 0)
			{
				ExtPlayer playerByID = Main.GetPlayerByID(adminData.SPPlayer);
				if (playerByID != null && playerByID.Exists)
				{
					FillEntityTransform(playerByID, out pos, out heading, out dim, out vehId);
					return;
				}
			}
			if (adminData.VanishMode && !adminData.VanishFreeFly && adminData.VanishTarget >= 0)
			{
				ExtPlayer playerByID2 = Main.GetPlayerByID(adminData.VanishTarget);
				if (playerByID2 != null && playerByID2.Exists)
				{
					FillEntityTransform(playerByID2, out pos, out heading, out dim, out vehId);
					return;
				}
			}
		}
		try
		{
			if (player.HasData("PlayersOnline.ViewAt") && player.HasData("PlayersOnline.ViewPos"))
			{
				DateTime data = player.GetData<DateTime>("PlayersOnline.ViewAt");
				if ((ServerTime.NowMsk - data).TotalSeconds <= 1.5)
				{
					pos = player.GetData<Vector3>("PlayersOnline.ViewPos");
					heading = (player.HasData("PlayersOnline.ViewHeading") ? player.GetData<float>("PlayersOnline.ViewHeading") : player.Heading);
					dim = UpdateData.GetPlayerDimension(player);
					if (sessionData?.AdminData != null && sessionData.AdminData.IsolationActive && sessionData.AdminData.IsolationKind == AdminIsolationKind.FreeFly)
					{
						dim = sessionData.AdminData.IsolationRestoreDim;
					}
					if (dim > 65535)
					{
						dim = 65535u;
					}
					vehId = GetVehicleId(player);
					return;
				}
			}
		}
		catch
		{
		}
		FillEntityTransform(player, out pos, out heading, out dim, out vehId);
	}

	private static void FillEntityTransform(ExtPlayer entity, out Vector3 pos, out float heading, out uint dim, out ushort vehId)
	{
		pos = entity.Position;
		heading = entity.Heading;
		dim = UpdateData.GetPlayerDimension(entity);
		if (dim > 65535)
		{
			dim = 65535u;
		}
		vehId = 0;
		if (!entity.IsInVehicle || entity.Vehicle == null)
		{
			return;
		}
		Vehicle vehicle = entity.Vehicle;
		try
		{
			if (vehicle.Exists)
			{
				pos = vehicle.Position;
				heading = vehicle.Heading;
			}
		}
		catch
		{
		}
		int value = vehicle.Value;
		if (value >= 0 && value <= 65535)
		{
			vehId = (ushort)value;
		}
	}

	private static ushort GetVehicleId(ExtPlayer player)
	{
		if (!player.IsInVehicle || player.Vehicle == null)
		{
			return 0;
		}
		int value = player.Vehicle.Value;
		if (value < 0 || value > 65535)
		{
			return 0;
		}
		return (ushort)value;
	}

	private static byte NormalizeHealth(float health)
	{
		if (health >= 100f)
		{
			return ClampToByte(Math.Min(100f, health - 100f));
		}
		return ClampToByte(health);
	}

	private static byte ClampToByte(float value)
	{
		if (value <= 0f)
		{
			return 0;
		}
		if (value >= 255f)
		{
			return byte.MaxValue;
		}
		return (byte)value;
	}
}
