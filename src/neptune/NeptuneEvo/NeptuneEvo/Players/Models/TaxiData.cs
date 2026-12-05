using System;
using GTANetworkAPI;
using NeptuneEvo.Handles;

namespace NeptuneEvo.Players.Models;

public class TaxiData
{
	public ExtPlayer? Driver { get; set; }

	public ExtPlayer? Passager { get; set; }

	public Vector3? LastTaxiPayPos { get; set; }

	public float TaxiPayAccruedMeters { get; set; }

	public DateTime TaxiPayWindowStart { get; set; } = DateTime.MinValue;

	public int TaxiPayKmInWindow { get; set; }
}
