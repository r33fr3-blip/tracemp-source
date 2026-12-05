namespace NeptuneEvo.Events;

public sealed class PvPDamageDistanceConfig
{
	public float Min { get; set; } = 30f;

	public float Max { get; set; } = 90f;

	public float FalloffSpan { get; set; } = 120f;
}
