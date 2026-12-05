using System.Collections.Generic;

namespace NeptuneEvo.VehicleModel.ChipTuning.Classes;

public class ChipVehicleData
{
	public Dictionary<string, decimal> Handlings = new Dictionary<string, decimal>();

	public Dictionary<string, bool> Controllers = new Dictionary<string, bool>();

	public int VehicleId { get; set; }
}
