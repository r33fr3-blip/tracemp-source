using NeptuneEvo.Handles;

namespace NeptuneEvo.Players.Models;

public class TicketsData
{
	public int Price { get; set; }

	public ExtPlayer? Target { get; set; }

	public string? Reason { get; set; }

	public long IssuedAtTicks { get; set; }
}
