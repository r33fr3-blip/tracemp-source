namespace NeptuneEvo.Anticheat;

public sealed class AnticheatRule
{
	public string Reason { get; set; } = "";

	public int Code { get; set; }

	public string Name { get; set; } = "";

	public string Description { get; set; } = "";

	public bool Status { get; set; }

	public string Action { get; set; } = "off";

	public int ParamDays { get; set; } = 30;

	public int Strikes { get; set; } = 1;

	public int WindowMinutes { get; set; }

	public string EscalateAction { get; set; } = "off";

	public int EscalateStrikes { get; set; }

	public int EscalateWindowMinutes { get; set; }

	public int EscalateParamDays { get; set; } = 30;
}
