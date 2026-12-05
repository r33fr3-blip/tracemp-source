using System.Collections.Generic;
using NeptuneEvo.Handles;

namespace NeptuneEvo.Chars.Animations.Classes;

public class AnimationPlayerData
{
	public AnimationData? CurrentAnimation { get; set; }

	public ExtPlayer? Owner { get; set; }

	public List<ExtPlayer> Subscribers { get; set; } = new List<ExtPlayer>();

	public string? SoundId { get; set; }

	public long LastMediaSoundAtMs { get; set; }

	public string? PendingPlayTimer { get; set; }

	public int PlayGeneration { get; set; }

	public bool Stopping { get; set; }
}
