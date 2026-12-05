using NeptuneEvo.Core;

namespace NeptuneEvo.Players.Animations.Models;

public class AnimationData
{
	public string? AnimDict;

	public string? AnimName;

	public int Flag;

	public string StopAnimDict = string.Empty;

	public string StopAnimName = string.Empty;

	public int StopFlag;

	public uint Attachment;

	public string? Sound;

	public SoundData? SoundData;

	public float SoundRange = 10f;
}
