using NeptuneEvo.Businesses.VehiclePetrol.Enums;
using Newtonsoft.Json;

namespace NeptuneEvo.Businesses.VehiclePetrol.Configs;

public class VehiclesPetrolConfig
{
	[JsonProperty("isEnabled")]
	public bool IsEnabled { get; set; } = true;

	[JsonProperty("defaultType")]
	public PetrolType DefaultType { get; set; }
}
