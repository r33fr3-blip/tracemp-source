using LinqToDB.Mapping;

namespace Database;

[Table("clothes_female_torsos")]
public class ClothesFemaleTorsos
{
	[Column("id")]
	[PrimaryKey]
	[Identity]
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

	[Column("price")]
	[NotNull]
	public int Price { get; set; }

	[Column("is_leopold")]
	[NotNull]
	public bool IsLeopold { get; set; }

	[Column("currency_type")]
	[Nullable]
	public string CurrencyType { get; set; }

	[Column("torso")]
	[NotNull]
	public string Torso { get; set; }

	[Column("supply")]
	[Nullable]
	public uint? Supply { get; set; }
}
