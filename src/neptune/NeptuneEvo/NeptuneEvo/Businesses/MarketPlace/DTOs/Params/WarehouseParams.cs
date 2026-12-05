using GTANetworkAPI;
using NeptuneEvo.Organizations;
using Newtonsoft.Json;

namespace NeptuneEvo.Businesses.MarketPlace.DTOs.Params;

public sealed class WarehouseParams : ParamsBase
{
	[JsonProperty("id")]
	public int Id { get; set; }

	[JsonProperty("name")]
	public string Name { get; set; } = "Склад семьи";

	[JsonProperty("capacity")]
	public int Capacity { get; set; }

	[JsonProperty("tax")]
	public long Tax { get; set; }

	[JsonProperty("cost")]
	public long Cost { get; set; }

	[JsonProperty("position")]
	public Vector3 Position { get; set; } = new Vector3();

	public WarehouseParams(string? data)
		: base(data)
	{
		if (int.TryParse(data, out var result))
		{
			FamilyWarehouseConfig.Building building = FamilyWarehouseConfig.FromSlot(result);
			if (building != null)
			{
				Id = result;
				Name = $"Склад №{result} | {building.Size}";
				Capacity = building.Capacity;
				Tax = FamilyWarehouseTax.Daily(building);
				Cost = building.Price;
				Position = building.Entrance;
			}
		}
	}
}
