using System;
using GTANetworkAPI;
using NeptuneEvo.Handles;

namespace NeptuneEvo.Events;

internal class StreetRaceData
{
	public int rate { get; set; }

	public ExtPlayer? created { get; set; }

	public ExtPlayer? joined { get; set; }

	public Vector3 Position { get; set; } = new Vector3();

	public bool Status { get; set; }

	public bool Settled { get; set; }

	public Guid CreatedHold { get; set; } = Guid.Empty;

	public Guid JoinedHold { get; set; } = Guid.Empty;

	public StreetRaceData(ExtPlayer Created, ExtPlayer Joined)
	{
		created = Created;
		joined = Joined;
	}
}
