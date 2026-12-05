using System.Collections.Generic;

namespace NeptuneEvo.Core;

public sealed class EffectResult
{
	public string Status = "applied";

	public string? PayloadJson;

	public List<EconomyOutboxAction> OutboxActions = new List<EconomyOutboxAction>();
}
