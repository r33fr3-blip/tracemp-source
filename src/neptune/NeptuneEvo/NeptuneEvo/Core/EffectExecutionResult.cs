namespace NeptuneEvo.Core;

public sealed class EffectExecutionResult
{
	public bool AlreadyApplied;

	public string Status = "applied";

	public string? PayloadJson;
}
