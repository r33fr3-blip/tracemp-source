using System;
using System.Collections.Concurrent;
using System.Threading;
using GTANetworkAPI;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.CustomEvents.Generated.Payloads;
using NeptuneEvo.Handles;
using NeptuneEvo.Utils;

namespace NeptuneEvo.Core;

internal class Sounds : Script
{
	private const int DefaultMaxDistance = 10;

	private const int Stop3dCoalesceMs = 200;

	private static readonly ConcurrentDictionary<string, long> LastStop3dMs = new ConcurrentDictionary<string, long>();

	private static readonly int[] DistancePresets = new int[4] { 10, 25, 50, 100 };

	private static void RunOnMain(Action action)
	{
		if (action != null)
		{
			if (Thread.CurrentThread.Name == "Main")
			{
				action();
			}
			else
			{
				Trigger.SetMainTask(action, "RunOnMain", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Sounds.cs", 47);
			}
		}
	}

	public static string NormalizePath(string sound)
	{
		if (string.IsNullOrWhiteSpace(sound))
		{
			return sound;
		}
		string text = sound.Trim();
		if (text.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || text.StartsWith("https://", StringComparison.OrdinalIgnoreCase) || text.StartsWith("cloud/", StringComparison.OrdinalIgnoreCase) || text.StartsWith("blob:", StringComparison.OrdinalIgnoreCase) || text.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
		{
			return text;
		}
		if (text.StartsWith("sounds/", StringComparison.OrdinalIgnoreCase))
		{
			return "https://cdn.trace-rp.com/" + text.TrimStart('/');
		}
		if (text.EndsWith(".ogg", StringComparison.OrdinalIgnoreCase) || text.EndsWith(".mp3", StringComparison.OrdinalIgnoreCase) || text.EndsWith(".wav", StringComparison.OrdinalIgnoreCase))
		{
			return text;
		}
		return "cloud/sound/" + text.TrimStart('/') + ".ogg";
	}

	public static string ToAbsoluteCdnUrl(string relativeOrUrl)
	{
		if (string.IsNullOrWhiteSpace(relativeOrUrl))
		{
			return relativeOrUrl;
		}
		string text = relativeOrUrl.Trim();
		if (text.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || text.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
		{
			return text;
		}
		string text2 = text.TrimStart('/');
		if (text2.StartsWith("cloud/", StringComparison.OrdinalIgnoreCase) || text2.StartsWith("sounds/", StringComparison.OrdinalIgnoreCase))
		{
			return "https://cdn.trace-rp.com/" + text2;
		}
		if (text2.IndexOf('/') < 0)
		{
			return "https://cdn.trace-rp.com/sounds/" + text2;
		}
		return "https://cdn.trace-rp.com/cloud/sound/" + text2;
	}

	private static SoundData CloneData(SoundData data)
	{
		if (data == null)
		{
			return new SoundData();
		}
		return new SoundData
		{
			id = data.id,
			volume = data.volume,
			looped = data.looped,
			loop = data.loop,
			maxDistance = data.maxDistance,
			dimension = data.dimension,
			rolloffFactor = data.rolloffFactor,
			refDistance = data.refDistance,
			startOffsetPercent = data.startOffsetPercent,
			pannerAttr = data.pannerAttr,
			fade = data.fade,
			syncAudio = data.syncAudio
		};
	}

	private static int SnapMaxDistance(int value)
	{
		int num = ((value > 0) ? value : 10);
		int num2 = DistancePresets[0];
		int num3 = Math.Abs(num - num2);
		for (int i = 1; i < DistancePresets.Length; i++)
		{
			int num4 = Math.Abs(num - DistancePresets[i]);
			if (num4 < num3)
			{
				num2 = DistancePresets[i];
				num3 = num4;
			}
		}
		return num2;
	}

	private static void ApplyPannerPreset(SoundData data, int maxDistance)
	{
		if (data != null)
		{
			data.maxDistance = maxDistance;
			if (maxDistance <= 10)
			{
				data.refDistance = 3;
				data.rolloffFactor = 1;
			}
			else if (maxDistance <= 25)
			{
				data.refDistance = 5;
				data.rolloffFactor = 1;
			}
			else if (maxDistance <= 50)
			{
				data.refDistance = 8;
				data.rolloffFactor = 1;
			}
			else
			{
				data.refDistance = 12;
				data.rolloffFactor = 2;
			}
		}
	}

	private static void ApplySpatialDefaults(SoundData data, float range)
	{
		if (data != null)
		{
			int value = ((data.maxDistance == 10) ? Math.Max(1, (int)range) : data.maxDistance);
			ApplyPannerPreset(data, SnapMaxDistance(value));
			if (data.pannerAttr == null)
			{
				data.pannerAttr = new PannerAttr
				{
					panningModel = "HRTF",
					distanceModel = "inverse"
				};
			}
		}
	}

	private static string ToWireData(SoundData data)
	{
		if (data == null)
		{
			data = new SoundData();
		}
		return EventJson.Of(new SoundDataPayload
		{
			id = data.id,
			volume = data.volume,
			looped = (data.looped || data.loop),
			maxDistance = data.maxDistance,
			dimension = data.dimension,
			fade = data.fade,
			syncAudio = data.syncAudio,
			startOffsetPercent = data.startOffsetPercent,
			rolloffFactor = data.rolloffFactor,
			refDistance = data.refDistance
		});
	}

	public static void StopById(ExtPlayer player, string id, float range = 15f, bool notifyNearby = false)
	{
		RunOnMain(() =>
		{
			if (!(player == null) && player.Exists && !string.IsNullOrEmpty(id))
			{
				ClientEvents.sounds_stop(player, id);
				if (notifyNearby)
				{
					ClientEvents.sounds_triggerInRange(player.Position, range, "onEnd", id);
				}
			}
		});
	}

	public static void Play3d(Vector3 pos, float range, string name, string _sound, SoundData? data = null)
	{
		if (data == null)
		{
			data = new SoundData();
		}
		ApplySpatialDefaults(data, range);
		ClientEvents.sounds_playPosAmbientInRange(pos, range, name, NormalizePath(_sound), pos.X, pos.Y, pos.Z, ToWireData(data));
	}

	public static void PlayLocal(ExtPlayer player, string _sound, SoundData? data = null)
	{
		RunOnMain(() =>
		{
			if (!(player == null) && player.Exists)
			{
				if (data == null)
				{
					data = new SoundData();
				}
				if (data.id == null)
				{
					data.id = $"local_{player.Value}_{ServerTime.NowMsk.Ticks}";
				}
				ClientEvents.sounds_playLocal(player, NormalizePath(_sound), ToWireData(data));
			}
		});
	}

	public static void PlayPlayer3d(Entity entity, string _sound, SoundData? data = null, float range = 15f)
	{
		RunOnMain(() =>
		{
			if (!(entity == null) && entity.Exists)
			{
				if (data == null)
				{
					data = new SoundData();
				}
				if (data.id == null)
				{
					data.id = $"{entity.Type}_{entity.Value}_{ServerTime.NowMsk.Ticks}";
				}
				ApplySpatialDefaults(data, range);
				ClientEvents.sounds_playEntityAmbientInRange(entity.Position, range, NormalizePath(_sound), entity, ToWireData(data));
			}
		});
	}

	public static void PlaySelfAndNearby(ExtPlayer player, string _sound, SoundData? data = null, float range = 15f)
	{
		RunOnMain(() =>
		{
			if (!(player == null) && player.Exists)
			{
				if (data == null)
				{
					data = new SoundData();
				}
				string a = NormalizePath(_sound);
				bool flag = data.id != null;
				SoundData soundData = CloneData(data);
				SoundData soundData2 = CloneData(data);
				if (!flag)
				{
					long ticks = ServerTime.NowMsk.Ticks;
					soundData.id = $"local_{player.Value}_{ticks}";
					soundData2.id = $"Player_{player.Value}_{ticks}";
				}
				if (soundData.id == null)
				{
					soundData.id = $"local_{player.Value}_{ServerTime.NowMsk.Ticks}";
				}
				ClientEvents.sounds_playLocal(player, a, ToWireData(soundData));
				if (soundData2.id == null)
				{
					soundData2.id = $"{player.Type}_{player.Value}";
				}
				ApplySpatialDefaults(soundData2, range);
				ClientEvents.sounds_playEntityAmbientInRange(player.Position, range, a, player, ToWireData(soundData2));
			}
		});
	}

	public static void PlayPlayer(Entity entity, string _sound, SoundData? data = null, float range = 15f)
	{
		RunOnMain(() =>
		{
			if (!(entity == null) && entity.Exists)
			{
				ExtPlayer extPlayer = ExtPlayer.FromEntity(entity);
				if (!(extPlayer == null))
				{
					if (data == null)
					{
						data = new SoundData();
					}
					if (data.id == null)
					{
						data.id = $"local_{extPlayer.Value}_{ServerTime.NowMsk.Ticks}";
					}
					ClientEvents.sounds_playLocal(extPlayer, NormalizePath(_sound), ToWireData(data));
				}
			}
		});
	}

	public static void Play2d(ExtPlayer player, string _url, float _volume = 0.1f)
	{
		ClientEvents.sounds_play2DRadio(player, _url, _volume);
	}

	public static void Stop2d(ExtPlayer player)
	{
		ClientEvents.sounds_stop2DRadio(player);
	}

	public static void Stop3d(Entity entity, float range = 10f)
	{
		RunOnMain(() =>
		{
			if (!(entity == null) && entity.Exists)
			{
				string text = $"{entity.Type}_{entity.Value}";
				long num = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
				if (!LastStop3dMs.TryGetValue(text, out var value) || num - value >= 200)
				{
					LastStop3dMs[text] = num;
					ExtPlayer extPlayer = ExtPlayer.FromEntity(entity);
					if (extPlayer != null)
					{
						ClientEvents.sounds_stop(extPlayer, text);
					}
					ClientEvents.sounds_triggerInRange(entity.Position, range, "onEnd", text);
				}
			}
		});
	}
}
