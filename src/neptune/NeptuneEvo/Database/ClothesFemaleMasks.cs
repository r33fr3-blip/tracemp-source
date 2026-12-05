using LinqToDB.Mapping;

namespace Database;

[Table("clothes_female_masks")]
public class ClothesFemaleMasks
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

	[Column("isHair")]
	[NotNull]
	public bool IsHair { get; set; }

	[Column("isHat")]
	[NotNull]
	public bool IsHat { get; set; }

	[Column("isGlasses")]
	[NotNull]
	public bool IsGlasses { get; set; }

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

	[Column("gender")]
	[NotNull]
	public sbyte Gender { get; set; }

	[Column("supply")]
	[Nullable]
	public uint? Supply { get; set; }
}
