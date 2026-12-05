using System;

namespace NeptuneEvo.Fractions.Cctv;

public sealed class CctvSession
{
	public int PlayerUuid { get; set; }

	public uint SectorId { get; set; }

	public DateTime StartedAt { get; set; }

	public DateTime EndsAt { get; set; }

	public string? TimerId { get; set; }

	public int OfficerFractionId { get; set; }

	public string? OfficerName { get; set; }

	public float ReturnX { get; set; }

	public float ReturnY { get; set; }

	public float ReturnZ { get; set; }

	public float ReturnHeading { get; set; }

	public uint ReturnDimension { get; set; }

	public float StandX { get; set; }

	public float StandY { get; set; }

	public float StandZ { get; set; }
}
