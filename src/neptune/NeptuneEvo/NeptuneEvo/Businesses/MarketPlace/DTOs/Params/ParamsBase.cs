using Newtonsoft.Json;

namespace NeptuneEvo.Businesses.MarketPlace.DTOs.Params;

public abstract class ParamsBase
{
	[JsonIgnore]
	public string? Data { get; set; }

	public ParamsBase(string? data)
	{
		Data = data;
	}
}
