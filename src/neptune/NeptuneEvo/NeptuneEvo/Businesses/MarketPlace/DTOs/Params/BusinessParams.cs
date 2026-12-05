using GTANetworkAPI;
using NeptuneEvo.Core;
using Newtonsoft.Json;

namespace NeptuneEvo.Businesses.MarketPlace.DTOs.Params;

public class BusinessParams : ParamsBase
{
	[JsonProperty("id")]
	public int Id { get; set; }

	[JsonProperty("name")]
	public string? Name { get; set; }

	[JsonProperty("cost")]
	public long Cost { get; set; }

	[JsonProperty("area")]
	public string? Area { get; set; }

	[JsonProperty("type")]
	public int Type { get; set; }

	[JsonProperty("position")]
	public Vector3 Position { get; set; } = new Vector3();

	public BusinessParams(string? data)
		: base(data)
	{
		if (int.TryParse(data, out var result))
		{
			Id = result;
			if (BusinessManager.BizList.TryGetValue(Id, out Business value))
			{
				Name = ((value.Type >= 0 && value.Type < BusinessManager.BusinessTypeNames.Length) ? BusinessManager.BusinessTypeNames[value.Type] : $"Business {value.Type}");
				Cost = value.SellPrice;
				Area = value.Address ?? "";
				Type = value.Type;
				Position = value.EnterPoint;
			}
		}
	}
}
