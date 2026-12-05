using NeptuneEvo.Chars.Animations.Classes;

namespace NeptuneEvo.Chars.Animations.DTOs;

public class AnimationDataDTO : AnimationData
{
	public int Owner { get; set; }

	public int PairSlot { get; set; } = -1;

	public long StartAt { get; set; }

	public int MaxDistance { get; set; } = 10;

	public AnimationDataDTO(AnimationData animationData, int owner, int pairSlot = -1, long startAt = 0L, int maxDistance = 10)
		: base(animationData.Dictionary, animationData.Name, animationData.Flag, animationData.Looped, animationData.AllowSprint, animationData.Price, animationData.Music, animationData.PropsData, animationData.PairAnimation)
	{
		Owner = owner;
		PairSlot = pairSlot;
		StartAt = startAt;
		MaxDistance = maxDistance;
	}
}
