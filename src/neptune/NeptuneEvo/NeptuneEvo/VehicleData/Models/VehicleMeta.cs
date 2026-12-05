namespace NeptuneEvo.VehicleData.Models;

public sealed class VehicleMeta
{
	public int SqlId { get; set; }

	public string? Number { get; set; }

	public int OwnerUuid { get; set; }

	public int HomeId { get; set; }

	public string? Model { get; set; }

	public bool Impounded { get; set; }
}
