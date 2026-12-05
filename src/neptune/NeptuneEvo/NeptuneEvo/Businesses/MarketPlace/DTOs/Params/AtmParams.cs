using GTANetworkAPI;
using NeptuneEvo.Atms;
using NeptuneEvo.Atms.Models;
using Newtonsoft.Json;

namespace NeptuneEvo.Businesses.MarketPlace.DTOs.Params;

public class AtmParams : ParamsBase
{
	[JsonProperty("id")]
	public int Id { get; set; }

	[JsonProperty("atmIndex")]
	public int AtmIndex { get; set; }

	[JsonProperty("name")]
	public string? Name { get; set; }

	[JsonProperty("cost")]
	public long Cost { get; set; }

	[JsonProperty("position")]
	public Vector3 Position { get; set; } = new Vector3();

	public AtmParams(string? data)
		: base(data)
	{
		if (int.TryParse(data, out var result))
		{
			Id = result;
			AtmData byId = Repository.GetById((uint)Id);
			if (byId != null)
			{
				AtmIndex = byId.AtmIndex;
				Name = $"Банкомат №{byId.AtmIndex}";
				Cost = byId.GetDisplaySellPrice();
				Position = byId.Position ?? new Vector3();
			}
		}
	}
}
