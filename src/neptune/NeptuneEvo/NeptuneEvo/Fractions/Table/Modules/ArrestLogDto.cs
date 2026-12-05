using System;

namespace NeptuneEvo.Fractions.Table.Modules;

internal class ArrestLogDto
{
	public int AutoId { get; set; }

	public DateTime Time { get; set; }

	public int Player { get; set; }

	public int Target { get; set; }

	public string? Reason { get; set; }

	public int Stars { get; set; }

	public string? Pnick { get; set; }

	public string? Tnick { get; set; }
}
