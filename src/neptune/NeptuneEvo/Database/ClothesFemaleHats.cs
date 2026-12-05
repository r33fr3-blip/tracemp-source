using LinqToDB.Mapping;

namespace Database;

[Table("clothes_female_hats")]
public class ClothesFemaleHats
{
	[Column("id")]
	[PrimaryKey]
	[NotNull]
	public int Id { get; set; }

	[Column("name")]
	[Nullable]
	public string Name { get; set; }

	[Column("variation")]
	[NotNull]
	public int Variation { get; set; }

	[Column("cvariation")]
	[NotNull]
	public int Cvariation { get; set; }

	[Column("textures")]
	[NotNull]
	public string Textures { get; set; }

	[Column("clean_hair")]
	[NotNull]
	public bool CleanHair { get; set; }

	[Column("similar")]
	[NotNull]
	public int Similar { get; set; }

	[Column("category")]
	[NotNull]
	public string Category { get; set; }

	[Column("price")]
	[NotNull]
	public int Price { get; set; }

	[Column("is_leopold")]
	[NotNull]
	public bool IsLeopold { get; set; }

	[Column("currency_type")]
	[Nullable]
	public string CurrencyType { get; set; }

	[Column("supply")]
	[Nullable]
	public uint? Supply { get; set; }
}
