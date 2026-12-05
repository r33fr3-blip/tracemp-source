using System;

namespace NeptuneEvo.Fractions.Table.Modules;

public class TicketLogRow
{
	public int AutoId { get; set; }

	public DateTime Time { get; set; }

	public int Player { get; set; }

	public int Target { get; set; }

	public int Sum { get; set; }

	public string? Reason { get; set; }

	public string? Pnick { get; set; }

	public string? Tnick { get; set; }
}
