using System;
using NeptuneEvo.Handles;

namespace NeptuneEvo.Players.Models;

public class DiceData
{
	public ExtPlayer? Target { get; set; }

	public long Money { get; set; }

	public Guid HoldId { get; set; } = Guid.Empty;
}
