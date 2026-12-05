namespace NeptuneEvo.Fractions.Cctv;

public sealed class CctvFineTarget
{
	public bool Success { get; set; }

	public string? Error { get; set; }

	public CctvChargeTargetType Type { get; set; }

	public string? Plate { get; set; }

	public int PlayerUuid { get; set; }

	public string? PlayerName { get; set; }

	public int FractionId { get; set; }

	public int OrganizationId { get; set; }

	public string? TreasuryName { get; set; }

	public string? CooldownKey { get; set; }
}
