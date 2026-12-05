using NeptuneEvo.Businesses.MarketPlace.Enums;
using Newtonsoft.Json;

namespace NeptuneEvo.Businesses.MarketPlace.DTOs;

public class StorageItemDTO : BaseItemDTO
{
	[JsonProperty("onEstate")]
	public bool OnEstate { get; set; }

	[JsonProperty("endDate")]
	public long EndDate { get; set; }

	public StorageItemDTO(int id, LotType lotType)
		: base(id, lotType)
	{
	}
}
