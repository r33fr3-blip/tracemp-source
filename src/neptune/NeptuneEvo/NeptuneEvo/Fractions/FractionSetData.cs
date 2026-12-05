using Newtonsoft.Json;

namespace NeptuneEvo.Fractions;

public class FractionSetData
{
	public int Rank { get; set; }

	public string? SetName { get; set; }

	public int ClothingIndex { get; set; }

	[JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
	public bool? Active { get; set; }

	[JsonIgnore]
	public bool IsActive => Active != false;

	public FractionSetData()
	{
	}

	public FractionSetData(int rank, string set_name, int clothing_index)
	{
		Rank = rank;
		SetName = set_name;
		ClothingIndex = clothing_index;
	}
}
