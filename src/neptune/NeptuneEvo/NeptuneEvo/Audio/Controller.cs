using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using GTANetworkAPI;
using NeptuneEvo.Audio.Classes;
using NeptuneEvo.Audio.Enums;
using NeptuneEvo.Character;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Animations;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.CustomEvents.Generated.Payloads;
using NeptuneEvo.Handles;
using Redage.SDK;

namespace NeptuneEvo.Audio;

public class Controller : Script
{
	private static int _lastId;

	private static ConcurrentDictionary<string, SoundEntity> _pool = new ConcurrentDictionary<string, SoundEntity>();

	private static ConcurrentDictionary<Entity, ConcurrentDictionary<string, byte>> _byEntity = new ConcurrentDictionary<Entity, ConcurrentDictionary<string, byte>>();

	private const int DefaultNonLoopedDurationMs = 480000;

	private const int DestroyTimerSlackMs = 1500;

	private const int StreamMarginMeters = 10;

	public const string SharedSoundIdKey = "3058047995";

	public const string SharedSoundMaxDistanceKey = "1202983475";

	public static Func<string, bool>? TryAdvanceNonLoopedSound;

	private static void OnNonLoopedDurationEnded(string soundId)
	{
		try
		{
			if ((!GetSound(soundId, out SoundEntity sound) || sound == null || !sound.IsPausing) && (TryAdvanceNonLoopedSound == null || !TryAdvanceNonLoopedSound(soundId)))
			{
				Destroy(soundId);
			}
		}
		catch (Exception arg)
		{
			Console.WriteLine(string.Format("{0}: {1} [{2}]", "OnNonLoopedDurationEnded", arg, "Controller"));
			Destroy(soundId);
		}
	}

	private static void StopDestroyTimer(SoundEntity sound)
	{
		if (sound != null && !string.IsNullOrEmpty(sound.DestroyTimerName))
		{
			try
			{
				Timers.Stop(sound.DestroyTimerName);
			}
			catch
			{
			}
			sound.DestroyTimerName = null;
		}
	}

	private static void ScheduleDestroyTimer(SoundEntity sound, int durationMs)
	{
		if (sound == null || sound.IsLooped)
		{
			return;
		}
		StopDestroyTimer(sound);
		sound.TrackDurationMs = ((durationMs > 0) ? durationMs : 480000);
		if (!string.IsNullOrEmpty(sound.Id))
		{
			string id = (sound.DestroyTimerName = "sound_destroy_" + sound.Id);
			string capturedId = sound.Id;
			Timers.StartOnce(id, sound.TrackDurationMs + 1500, () =>
			{
				OnNonLoopedDurationEnded(capturedId);
			}, isnapitask: true);
		}
	}

	private static void ScheduleDestroyTimerRemaining(SoundEntity sound, int remainingMs)
	{
		if (sound == null || sound.IsLooped)
		{
			return;
		}
		StopDestroyTimer(sound);
		int num = Math.Max(1000, remainingMs);
		if (!string.IsNullOrEmpty(sound.Id))
		{
			string id = (sound.DestroyTimerName = "sound_destroy_" + sound.Id);
			string capturedId = sound.Id;
			Timers.StartOnce(id, num + 1500, () =>
			{
				OnNonLoopedDurationEnded(capturedId);
			}, isnapitask: true);
		}
	}

	private static void OnMain(Action action)
	{
		if (action != null)
		{
			if (Trigger.IsOnMainThread)
			{
				action();
			}
			else
			{
				Trigger.RunOnMainThreadAsync(action, "OnMain", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Audio\\Controller.cs", 98).GetAwaiter().GetResult();
			}
		}
	}

	private static T OnMain<T>(Func<T> func)
	{
		if (func == null)
		{
			return default;
		}
		if (Trigger.IsOnMainThread)
		{
			return func();
		}
		return Trigger.RunOnMainThreadAsync(func, "OnMain", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Audio\\Controller.cs", 107).GetAwaiter().GetResult();
	}

	private static bool EntityReady([NotNullWhen(true)] Entity? entity)
	{
		if (entity != null)
		{
			return Main.SafeEntityExists(entity);
		}
		return false;
	}

	private static void MirrorSharedData(SoundEntity sound)
	{
		if (sound == null || !EntityReady(sound.Entity))
		{
			return;
		}
		try
		{
			sound.Entity.SetSharedData("3058047995", sound.Id ?? "");
			sound.Entity.SetSharedData("1202983475", sound.MaxDistance);
		}
		catch (Exception arg)
		{
			Console.WriteLine(string.Format("{0}: {1} [{2}]", "MirrorSharedData", arg, "Controller"));
		}
	}

	private static void ClearSharedData(Entity entity)
	{
		if (!EntityReady(entity))
		{
			return;
		}
		try
		{
			entity.SetSharedData("3058047995", "");
			entity.SetSharedData("1202983475", 0);
			entity.ResetData("sound.id");
		}
		catch (Exception arg)
		{
			Console.WriteLine(string.Format("{0}: {1} [{2}]", "ClearSharedData", arg, "Controller"));
		}
	}

	[ServerEvent(Event.ResourceStart)]
	public static void OnResourceStart()
	{
		if (ServerBootCoordinator.DeferResourceStart("NeptuneEvo.Audio.Controller.OnResourceStart", () =>
		{
			OnResourceStart();
		}))
		{
			return;
		}
		try
		{
			Timers.Start("serverClockSync", 60000, () =>
			{
				try
				{
					ClientEvents.client_serverClock_syncForAll(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
				}
				catch (Exception arg2)
				{
					Console.WriteLine(string.Format("{0} clock sync: {1} [{2}]", "OnResourceStart", arg2, "Controller"));
				}
			}, isnapitask: true);
		}
		catch (Exception arg)
		{
			Console.WriteLine(string.Format("{0}: {1} [{2}]", "OnResourceStart", arg, "Controller"));
		}
	}

	[ServerEvent(Event.PlayerConnected)]
	public static void OnConnected(ExtPlayer player)
	{
		try
		{
			if (!(player == null))
			{
				ClientEvents.client_serverClock_sync(player, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
			}
		}
		catch (Exception arg)
		{
			Console.WriteLine(string.Format("{0}: {1} [{2}]", "OnConnected", arg, "Controller"));
		}
	}

	[ServerEvent(Event.PlayerDisconnected)]
	public static void OnPlayerDisconnected(ExtPlayer player, DisconnectionType type, string reason)
	{
		try
		{
			if (player == null)
			{
				return;
			}
			foreach (SoundEntity value in _pool.Values)
			{
				value.StreamedTo.Remove(player);
			}
			foreach (string item in (from kv in _pool
				where kv.Value.Entity != null && kv.Value.Entity == player
				select kv.Key).ToList())
			{
				Destroy(item);
			}
		}
		catch (Exception arg)
		{
			Console.WriteLine(string.Format("{0}: {1} [{2}]", "OnPlayerDisconnected", arg, "Controller"));
		}
	}

	public static void SyncSoundsForPlayer(ExtPlayer player)
	{
		OnMain(() =>
		{
			try
			{
				if (!(player == null) && player.IsCharacterData())
				{
					ClientEvents.client_serverClock_sync(player, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
					foreach (string item in (from kv in _pool
						where !EntityReady(kv.Value.Entity)
						select kv.Key).ToList())
					{
						Destroy(item);
					}
					StreamForPlayer(player);
				}
			}
			catch (Exception arg)
			{
				Console.WriteLine(string.Format("{0}: {1} [{2}]", "SyncSoundsForPlayer", arg, "Controller"));
			}
		});
	}

	[ServerEvent(Event.EntityDeleted)]
	public static void OnEntityDelete(Entity entity)
	{
		try
		{
			if (entity.HasData("sound.id"))
			{
				Destroy(entity.GetData<string>("sound.id"));
			}
		}
		catch (Exception arg)
		{
			Console.WriteLine(string.Format("{0}: {1} [{2}]", "OnEntityDelete", arg, "Controller"));
		}
	}

	public static bool GetSound(string? id, [NotNullWhen(true)] out SoundEntity? sound)
	{
		sound = null;
		if (string.IsNullOrEmpty(id))
		{
			return false;
		}
		return _pool.TryGetValue(id, out sound);
	}

	public static bool GetSoundByEntity(Entity? entity, [NotNullWhen(true)] out SoundEntity? sound)
	{
		sound = null;
		if (entity == null || !entity.HasData("sound.id"))
		{
			return false;
		}
		return GetSound(entity.GetData<string>("sound.id"), out sound);
	}

	public static void DestroyAllOnEntity(Entity? entity)
	{
		if (!(entity == null))
		{
			OnMain(() =>
			{
				DestroyAllOnEntityOnMain(entity);
			});
		}
	}

	private static void TrackEntitySound(Entity entity, string soundId)
	{
		if (!(entity == null) && !string.IsNullOrEmpty(soundId))
		{
			_byEntity.GetOrAdd(entity, (Entity _) => new ConcurrentDictionary<string, byte>())[soundId] = 0;
		}
	}

	private static void UntrackEntitySound(Entity? entity, string soundId)
	{
		if (!(entity == null) && !string.IsNullOrEmpty(soundId) && _byEntity.TryGetValue(entity, out ConcurrentDictionary<string, byte> value))
		{
			value.TryRemove(soundId, out var _);
			if (value.IsEmpty)
			{
				_byEntity.TryRemove(entity, out ConcurrentDictionary<string, byte> _);
			}
		}
	}

	private static void DestroyAllOnEntityOnMain(Entity entity, bool clearShared = true)
	{
		if (!EntityReady(entity))
		{
			return;
		}
		if (entity.HasData("sound.id"))
		{
			string data = entity.GetData<string>("sound.id");
			if (!string.IsNullOrEmpty(data))
			{
				DestroyOnMain(data, clearShared: false);
			}
		}
		if (_byEntity.TryRemove(entity, out ConcurrentDictionary<string, byte> value))
		{
			foreach (string key in value.Keys)
			{
				if (!string.IsNullOrEmpty(key))
				{
					DestroyOnMain(key, clearShared: false);
				}
			}
		}
		if (!clearShared)
		{
			return;
		}
		try
		{
			ClearSharedData(entity);
		}
		catch
		{
		}
	}

	public static string? CreateSound(Entity? entity, SoundType type, string url, int volume, bool isLooped = false, int maxDistance = 10, int durationMs = 0)
	{
		return OnMain(() => CreateSoundOnMain(entity, type, url, volume, isLooped, maxDistance, durationMs));
	}

	private static string? CreateSoundOnMain(Entity? entity, SoundType type, string url, int volume, bool isLooped, int maxDistance, int durationMs)
	{
		try
		{
			if (!EntityReady(entity))
			{
				return null;
			}
			DestroyAllOnEntityOnMain(entity, clearShared: false);
			int num = Interlocked.Increment(ref _lastId) - 1;
			SoundEntity soundEntity = new SoundEntity
			{
				Id = $"{type.ToString().ToLower()}_{num}",
				Entity = entity,
				Type = type,
				Volume = volume,
				IsLooped = isLooped,
				Url = url,
				MaxDistance = maxDistance,
				Start = DateTime.Now
			};
			entity.SetData("sound.id", soundEntity.Id);
			MirrorSharedData(soundEntity);
			_pool.TryAdd(soundEntity.Id, soundEntity);
			TrackEntitySound(entity, soundEntity.Id);
			StreamSoundNow(soundEntity);
			if (!isLooped)
			{
				ScheduleDestroyTimer(soundEntity, durationMs);
			}
			return soundEntity.Id;
		}
		catch (Exception arg)
		{
			Console.WriteLine(string.Format("{0}: {1} [{2}]", "CreateSound", arg, "Controller"));
			return null;
		}
	}

	public static string? ChangeUrl(string soundId, string url, bool isLooped = false, int durationMs = 0)
	{
		return OnMain(() => ChangeUrlOnMain(soundId, url, isLooped, durationMs));
	}

	private static string? ChangeUrlOnMain(string soundId, string url, bool isLooped, int durationMs)
	{
		try
		{
			if (string.IsNullOrEmpty(soundId) || string.IsNullOrEmpty(url) || !GetSound(soundId, out SoundEntity sound))
			{
				return null;
			}
			StopDestroyTimer(sound);
			sound.Url = url;
			sound.IsLooped = isLooped;
			sound.ResetForNewTrack();
			MirrorSharedData(sound);
			if (!EntityReady(sound.Entity))
			{
				return null;
			}
			ForEachStreamed(sound, (ExtPlayer player) =>
			{
				ClientEvents.e_dev_sound_manager_change_url(player, sound.Entity, EventJson.Of(EventJson.From<EDevSoundManagerCreate3dA1Payload>(sound.GetData())));
			});
			StreamSoundNow(sound);
			if (!isLooped)
			{
				ScheduleDestroyTimer(sound, durationMs);
			}
			return sound.Id;
		}
		catch (Exception arg)
		{
			Console.WriteLine(string.Format("{0}: {1} [{2}]", "ChangeUrl", arg, "Controller"));
			return null;
		}
	}

	private static void StreamForPlayer(ExtPlayer player)
	{
		if (player == null || !player.IsCharacterData())
		{
			return;
		}
		foreach (KeyValuePair<string, SoundEntity> item in _pool)
		{
			SoundEntity value = item.Value;
			if (value != null && EntityReady(value.Entity))
			{
				int num = value.MaxDistance + 10;
				uint dimension = value.Entity.Dimension;
				if (UpdateData.GetPlayerDimension(player) == dimension && !(player.Position.DistanceTo(value.Entity.Position) > (float)num) && !value.StreamedTo.Contains(player))
				{
					value.Init(player);
				}
			}
		}
	}

	private static void StreamSoundNow(SoundEntity sound)
	{
		if (sound == null || !EntityReady(sound.Entity))
		{
			return;
		}
		int num = sound.MaxDistance + 10;
		foreach (ExtPlayer item in Main.GetPlayersInRadiusOfPosition(sound.Entity.Position, num, sound.Entity.Dimension))
		{
			if (!(item == null) && item.IsCharacterData() && !sound.StreamedTo.Contains(item))
			{
				sound.Init(item);
			}
		}
		if (sound.Type == SoundType.Player)
		{
			ExtPlayer extPlayer = ExtPlayer.FromEntity(sound.Entity);
			if (extPlayer != null && extPlayer.IsCharacterData() && !sound.StreamedTo.Contains(extPlayer))
			{
				sound.Init(extPlayer);
			}
		}
	}

	private static void ForEachStreamed(SoundEntity sound, Action<ExtPlayer> send)
	{
		if (sound == null || send == null)
		{
			return;
		}
		foreach (ExtPlayer item in sound.StreamedTo.ToList())
		{
			if (item == null || !item.IsCharacterData())
			{
				if (item != null)
				{
					sound.StreamedTo.Remove(item);
				}
			}
			else
			{
				send(item);
			}
		}
	}

	private static bool CanPlayerStopSound(ExtPlayer player, SoundEntity sound)
	{
		if (player == null || sound == null || !EntityReady(sound.Entity))
		{
			return false;
		}
		if (sound.Entity == player)
		{
			return true;
		}
		if (sound.Entity.Type == EntityType.Vehicle)
		{
			Vehicle vehicle = sound.Entity as Vehicle;
			if (vehicle == null)
			{
				return false;
			}
			if (!player.IsInVehicle || player.Vehicle != vehicle)
			{
				return false;
			}
			return NAPI.Vehicle.GetVehicleDriver(vehicle) == player;
		}
		return false;
	}

	private static bool IsPlayerInSoundRange(ExtPlayer player, SoundEntity sound)
	{
		if (player == null || sound == null || !EntityReady(sound.Entity))
		{
			return false;
		}
		if (UpdateData.GetPlayerDimension(player) != sound.Entity.Dimension)
		{
			return false;
		}
		int num = sound.MaxDistance + 10;
		return player.Position.DistanceTo(sound.Entity.Position) <= (float)num;
	}

	[CustomEvent("server.soundManager.tryStop")]
	public static void Stop(ExtPlayer player, string soundId)
	{
		if (!InboundArgs.server_soundManager_tryStopArgs.TryParse(new object[1] { soundId }, out var dto, out var _))
		{
			return;
		}
		soundId = dto.A0;
		try
		{
			if (!(player == null) && player.IsCharacterData() && !string.IsNullOrWhiteSpace(soundId) && soundId.Length <= 64 && Regex.IsMatch(soundId, "^[a-zA-Z0-9\\-_]+$") && player.IsTimeouted("soundManager.tryStop", 2) && GetSound(soundId, out SoundEntity sound) && CanPlayerStopSound(player, sound))
			{
				Destroy(soundId);
			}
		}
		catch (Exception arg)
		{
			Console.WriteLine(string.Format("{0}: {1} [{2}]", "Stop", arg, "Controller"));
		}
	}

	[CustomEvent("server.soundManager.request")]
	public static void RequestSound(ExtPlayer player, Entity entity)
	{
		try
		{
			if (!(player == null) && player.IsCharacterData() && GetSoundByEntity(entity, out SoundEntity sound) && sound != null && IsPlayerInSoundRange(player, sound))
			{
				if (sound.StreamedTo.Contains(player))
				{
					ClientEvents.e_dev_sound_manager_create3d(player, sound.Entity, EventJson.Of(EventJson.From<EDevSoundManagerCreate3dA1Payload>(sound.GetData())));
				}
				else if (player.IsTimeouted("soundManager.request", 1))
				{
					sound.Init(player);
				}
			}
		}
		catch (Exception arg)
		{
			Console.WriteLine(string.Format("{0}: {1} [{2}]", "RequestSound", arg, "Controller"));
		}
	}

	[CustomEvent("server.soundManager.streamOut")]
	public static void ClientStreamOut(ExtPlayer player, string soundId)
	{
		try
		{
			if (!(player == null) && player.IsCharacterData() && !string.IsNullOrWhiteSpace(soundId) && soundId.Length <= 64 && Regex.IsMatch(soundId, "^[a-zA-Z0-9\\-_]+$") && player.IsTimeouted("soundManager.streamOut", 1) && GetSound(soundId, out SoundEntity sound))
			{
				sound?.StreamOut(player);
			}
		}
		catch (Exception arg)
		{
			Console.WriteLine(string.Format("{0}: {1} [{2}]", "ClientStreamOut", arg, "Controller"));
		}
	}

	public static void Destroy(string soundId)
	{
		OnMain(() =>
		{
			DestroyOnMain(soundId);
		});
	}

	private static void DestroyOnMain(string soundId, bool clearShared = true)
	{
		try
		{
			if (!GetSound(soundId, out SoundEntity sound))
			{
				return;
			}
			StopDestroyTimer(sound);
			Entity entity = sound.Entity;
			if (clearShared && entity != null)
			{
				ClearSharedData(entity);
			}
			ForEachStreamed(sound, (ExtPlayer player) =>
			{
				ClientEvents.e_dev_sound_manager_stop3d(player, soundId);
			});
			sound.StreamedTo.Clear();
			_pool.TryRemove(soundId, out SoundEntity _);
			UntrackEntitySound(entity, soundId);
			try
			{
				AnimationsManager.OnExternalSoundDestroyed(soundId, entity);
			}
			catch (Exception arg)
			{
				Console.WriteLine(string.Format("{0}.OnExternalSoundDestroyed: {1} [{2}]", "Destroy", arg, "Controller"));
			}
		}
		catch (Exception arg2)
		{
			Console.WriteLine(string.Format("{0}: {1} [{2}]", "Destroy", arg2, "Controller"));
		}
	}

	public static void SetPaused(string soundId, bool toggle)
	{
		OnMain(() =>
		{
			try
			{
				if (GetSound(soundId, out SoundEntity sound))
				{
					if (toggle)
					{
						sound.FreezeOffsetForPause();
						if (!sound.IsLooped)
						{
							StopDestroyTimer(sound);
							int num = ((sound.TrackDurationMs > 0) ? sound.TrackDurationMs : 480000);
							sound.RemainingDestroyMs = Math.Max(1000, num - sound.StartOffset * 1000);
						}
					}
					else
					{
						sound.ResumeOffsetFromPause();
						if (!sound.IsLooped && sound.RemainingDestroyMs.HasValue)
						{
							ScheduleDestroyTimerRemaining(sound, sound.RemainingDestroyMs.Value);
							sound.RemainingDestroyMs = null;
						}
					}
					ForEachStreamed(sound, (ExtPlayer player) =>
					{
						ClientEvents.e_dev_sound_manager_pause3d(player, soundId, toggle);
					});
				}
			}
			catch (Exception arg)
			{
				Console.WriteLine(string.Format("{0}: {1} [{2}]", "SetPaused", arg, "Controller"));
			}
		});
	}

	public static void SetVolume(string soundId, int value)
	{
		OnMain(() =>
		{
			try
			{
				if (value >= 0 && value <= 100 && GetSound(soundId, out SoundEntity sound))
				{
					sound.Volume = value;
					ForEachStreamed(sound, (ExtPlayer player) =>
					{
						ClientEvents.e_dev_sound_manager_change_volume(player, soundId, value);
					});
				}
			}
			catch (Exception arg)
			{
				Console.WriteLine(string.Format("{0}: {1} [{2}]", "SetVolume", arg, "Controller"));
			}
		});
	}

	public static void SetLooped(string soundId, bool toggle)
	{
		OnMain(() =>
		{
			try
			{
				if (GetSound(soundId, out SoundEntity sound))
				{
					StopDestroyTimer(sound);
					sound.RemainingDestroyMs = null;
					sound.IsLooped = toggle;
					if (!toggle)
					{
						ScheduleDestroyTimer(sound, 480000);
					}
					ForEachStreamed(sound, (ExtPlayer player) =>
					{
						ClientEvents.e_dev_sound_manager_loop3d(player, soundId, toggle);
					});
				}
			}
			catch (Exception arg)
			{
				Console.WriteLine(string.Format("{0}: {1} [{2}]", "SetLooped", arg, "Controller"));
			}
		});
	}
}
