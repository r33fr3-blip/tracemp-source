using Database;

namespace NeptuneEvo.ArmorSkins;

public class ArmorSkinRow
{
	public int Id { get; set; }

	public string? Title { get; set; }

	public string? LootCase { get; set; }

	public string? Faction { get; set; }

	public int? Variation { get; set; }

	public int? Texture { get; set; }

	public string? Rarity { get; set; }

	public static ArmorSkinRow FromMale(ArmorSkinsMales r)
	{
		return new ArmorSkinRow
		{
			Id = r.Id,
			Title = r.Title,
			LootCase = r.LootCase,
			Faction = r.Faction,
			Variation = r.Variation,
			Texture = r.Texture,
			Rarity = r.Rarity
		};
	}

	public static ArmorSkinRow FromFemale(ArmorSkinsFemales r)
	{
		return new ArmorSkinRow
		{
			Id = r.Id,
			Title = r.Title,
			LootCase = r.LootCase,
			Faction = r.Faction,
			Variation = r.Variation,
			Texture = r.Texture,
			Rarity = r.Rarity
		};
	}
}
