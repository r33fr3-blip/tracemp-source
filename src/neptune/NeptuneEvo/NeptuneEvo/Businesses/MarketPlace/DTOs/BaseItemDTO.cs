using NeptuneEvo.Businesses.MarketPlace.DTOs.Params;
using NeptuneEvo.Businesses.MarketPlace.Enums;
using Newtonsoft.Json;

namespace NeptuneEvo.Businesses.MarketPlace.DTOs;

public class BaseItemDTO
{
	[JsonProperty("id")]
	public int Id { get; set; }

	[JsonProperty("type")]
	public string Type => LotType.ToString().ToLower();

	[JsonIgnore]
	public LotType LotType { get; set; }

	[JsonProperty("params")]
	public ParamsBase? Params { get; set; }

	public BaseItemDTO(int id, LotType lotType)
	{
		Id = id;
		LotType = lotType;
	}
}
