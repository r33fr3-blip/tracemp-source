using GTANetworkAPI;
using NeptuneEvo.Houses;
using Newtonsoft.Json;

namespace NeptuneEvo.Businesses.MarketPlace.DTOs.Params;

public class HouseParams : ParamsBase
{
	[JsonProperty("id")]
	public int Id { get; set; }

	[JsonProperty("cost")]
	public long Cost { get; set; }

	[JsonProperty("area")]
	public string? Area { get; set; }

	[JsonProperty("garages")]
	public int Garages { get; set; }

	[JsonProperty("people")]
	public int People { get; set; }

	[JsonProperty("position")]
	public Vector3 Position { get; set; } = new Vector3();

	public HouseParams(string? data)
		: base(data)
	{
		if (!int.TryParse(data, out var result))
		{
			return;
		}
		Id = result;
		House house = HouseManager.Houses.Find((House x) => x.ID == Id);
		if (house != null)
		{
			Cost = house.Price;
			Area = "";
			if (GarageManager.Garages.TryGetValue(house.GarageID, out Garage value) && GarageManager.GarageTypes.TryGetValue(value.Type, out GarageType value2))
			{
				Garages = value2.MaxCars;
			}
			else
			{
				Garages = 1;
			}
			People = ((house.Type < 0 || house.Type >= HouseManager.MaxRoommates.Count) ? 1 : HouseManager.MaxRoommates[house.Type]);
			Position = house.Position;
		}
	}
}
