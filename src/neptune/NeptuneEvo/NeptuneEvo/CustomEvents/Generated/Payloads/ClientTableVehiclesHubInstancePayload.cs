namespace NeptuneEvo.CustomEvents.Generated.Payloads;

public sealed class ClientTableVehiclesHubInstancePayload
{
	public string number { get; set; }

	public bool isEvacuation { get; set; }

	public bool isGps { get; set; }

	public bool? inGarage { get; set; }

	public int? ownerUuid { get; set; }

	public string owner { get; set; }

	public int? incomePercent { get; set; }

	public int? rank { get; set; }
}
