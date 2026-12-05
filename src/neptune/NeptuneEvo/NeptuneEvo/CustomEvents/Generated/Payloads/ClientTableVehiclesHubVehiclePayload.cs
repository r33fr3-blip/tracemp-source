using System.Collections.Generic;

namespace NeptuneEvo.CustomEvents.Generated.Payloads;

public sealed class ClientTableVehiclesHubVehiclePayload
{
	public string model { get; set; }

	public int rank { get; set; }

	public string rankName { get; set; }

	public int availableAmount { get; set; }

	public int totalAmount { get; set; }

	public string type { get; set; }

	public bool onlineId { get; set; }

	public string fuelType { get; set; }

	public string owner { get; set; }

	public int? incomePercent { get; set; }

	public List<ClientTableVehiclesHubInstancePayload> instances { get; set; }
}
