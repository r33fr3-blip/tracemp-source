using Newtonsoft.Json.Linq;

namespace NeptuneEvo.Chars.Models;

public class RouletteItemData
{
	public string? Name { get; set; }

	public string? Image { get; set; }

	public int ReturnTC { get; set; }

	public int Count { get; set; }

	public RouletteColor Color { get; set; }

	public int RewardId { get; set; }

	public RouletteRewardType RewardType { get; set; }

	public JToken RewardData { get; set; } = new JObject();

	public bool GenderMale { get; set; }

	public decimal Weight { get; set; }

	public int Variant { get; set; }

	public RouletteItemData(string Name, string Image, int ReturnTC, int Percent, RouletteColor Color = RouletteColor.Gray)
	{
		this.Name = Name;
		this.Image = Image;
		this.ReturnTC = ReturnTC;
		Count = Percent;
		this.Color = Color;
	}
}
