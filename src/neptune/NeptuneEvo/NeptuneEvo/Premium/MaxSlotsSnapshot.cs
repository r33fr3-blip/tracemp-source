namespace NeptuneEvo.Premium;

public readonly struct MaxSlotsSnapshot
{
	public int MaxHouse { get; }

	public int MaxBiz { get; }

	public MaxSlotsConfidence Confidence { get; }

	public bool IsKnown => Confidence == MaxSlotsConfidence.Known;

	public MaxSlotsSnapshot(int maxHouse, int maxBiz, MaxSlotsConfidence confidence)
	{
		MaxHouse = maxHouse;
		MaxBiz = maxBiz;
		Confidence = confidence;
	}

	public static MaxSlotsSnapshot Known(int maxHouse, int maxBiz)
	{
		return new MaxSlotsSnapshot(maxHouse, maxBiz, MaxSlotsConfidence.Known);
	}

	public static MaxSlotsSnapshot UnknownBase()
	{
		return new MaxSlotsSnapshot(PremiumConfig.Settings.BaseHouseSlots, PremiumConfig.Settings.BaseBusinessSlots, MaxSlotsConfidence.Unknown);
	}

	public (int maxHouse, int maxBiz) AsTuple()
	{
		return (maxHouse: MaxHouse, maxBiz: MaxBiz);
	}
}
