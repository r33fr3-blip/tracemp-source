namespace NeptuneEvo.Anticheat;

public sealed class TacRuleDecision
{
	public bool Enabled;

	public string Reason = "";

	public int Code;

	public string Action = "off";

	public int ParamDays = 30;

	public int StrikeCount;

	public string ActionRule = "";

	public bool Deduped;
}
