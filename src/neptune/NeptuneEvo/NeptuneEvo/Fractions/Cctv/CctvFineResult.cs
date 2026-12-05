namespace NeptuneEvo.Fractions.Cctv;

public sealed class CctvFineResult
{
	public bool Success { get; set; }

	public string? Reason { get; set; }

	public int Amount { get; set; }

	public int OfficerReward { get; set; }

	public string? Plate { get; set; }

	public int Speed { get; set; }
}
