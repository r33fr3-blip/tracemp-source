using System.Collections.Generic;

namespace NeptuneEvo.CustomEvents.Generated.Payloads;

public sealed class ClientTableVehiclesHubPayload
{
	public List<ClientTableVehiclesHubVehiclePayload> vehicles { get; set; }

	public List<string> types { get; set; }

	public int playerRank { get; set; }
}
