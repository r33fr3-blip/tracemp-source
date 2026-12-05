using LinqToDB.Mapping;

namespace Database;

[Table("armor_skins_female")]
public class ArmorSkinsFemales
{
	[Column("id")]
	[PrimaryKey]
	[NotNull]
	public int Id { get; set; }

	[Column("title")]
	[NotNull]
	public string Title { get; set; }

	[Column("loot_case")]
	[NotNull]
	public string LootCase { get; set; }

	[Column("faction")]
	[Nullable]
	public string Faction { get; set; }

	[Column("variation")]
	[Nullable]
	public int? Variation { get; set; }

	[Column("texture")]
	[Nullable]
	public int? Texture { get; set; }

	[Column("rarity")]
	[NotNull]
	public string Rarity { get; set; }
}
