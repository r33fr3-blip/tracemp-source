using Newtonsoft.Json;

namespace NeptuneEvo.Businesses.MarketPlace.DTOs.Params;

public class ServiceParams : ParamsBase
{
	[JsonProperty("name")]
	public string? Name { get; set; }

	public ServiceParams(string? data)
		: base(data)
	{
		Name = data ?? "";
	}
}
