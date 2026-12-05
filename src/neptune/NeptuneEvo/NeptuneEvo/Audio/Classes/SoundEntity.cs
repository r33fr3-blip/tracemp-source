using System;
using System.Collections.Generic;
using GTANetworkAPI;
using NeptuneEvo.Audio.Enums;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.CustomEvents.Generated.Payloads;
using NeptuneEvo.Handles;
using Newtonsoft.Json;

namespace NeptuneEvo.Audio.Classes;

public class SoundEntity
{
	private double _frozenOffsetSeconds;

	public string? Id { get; set; }

	public SoundType Type { get; set; }

	public string? Url { get; set; }

	public bool IsLooped { get; set; }

	public int Volume { get; set; }

	public int MaxDistance { get; set; }

	public bool IsPausing { get; set; }

	public DateTime? PausedAt { get; set; }

	public int StartOffset
	{
		get
		{
			if (IsPausing)
			{
				return (int)Math.Floor(_frozenOffsetSeconds);
			}
			double totalSeconds = (DateTime.Now - Start).TotalSeconds;
			return (int)Math.Floor(_frozenOffsetSeconds + Math.Max(0.0, totalSeconds));
		}
	}

	public DateTime Start { get; set; } = DateTime.Now;

	public long SyncAudio { get; set; } = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

	public Entity? Entity { get; set; }

	[JsonIgnore]
	public string? DestroyTimerName { get; set; }

	[JsonIgnore]
	public int TrackDurationMs { get; set; }

	[JsonIgnore]
	public int? RemainingDestroyMs { get; set; }

	[JsonIgnore]
	public HashSet<ExtPlayer> StreamedTo { get; } = new HashSet<ExtPlayer>();

	public void FreezeOffsetForPause()
	{
		if (!IsPausing)
		{
			_frozenOffsetSeconds = StartOffset;
			PausedAt = DateTime.Now;
			IsPausing = true;
		}
	}

	public void ResumeOffsetFromPause()
	{
		if (IsPausing)
		{
			_frozenOffsetSeconds = StartOffset;
			Start = DateTime.Now;
			PausedAt = null;
			IsPausing = false;
		}
	}

	public void ResetForNewTrack()
	{
		_frozenOffsetSeconds = 0.0;
		PausedAt = null;
		IsPausing = false;
		RemainingDestroyMs = null;
		Start = DateTime.Now;
		SyncAudio = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
	}

	public object GetData()
	{
		return new
		{
			id = Id,
			url = Url,
			type = (int)Type,
			looped = IsLooped,
			startOffset = StartOffset,
			syncAudio = SyncAudio,
			serverNow = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
			volume = Volume,
			maxDistance = MaxDistance,
			isPausing = IsPausing
		};
	}

	public void Init(ExtPlayer player)
	{
		if (!(player == null) && !(Entity == null) && Trigger.IsOnMainThread && Main.SafeEntityExists(Entity))
		{
			ClientEvents.e_dev_sound_manager_create3d(player, Entity, EventJson.Of(EventJson.From<EDevSoundManagerCreate3dA1Payload>(GetData())));
			StreamedTo.Add(player);
		}
	}

	public void StreamOut(ExtPlayer player)
	{
		if (!(player == null) && StreamedTo.Remove(player))
		{
			ClientEvents.e_dev_sound_manager_stop3d(player, Id);
		}
	}
}
