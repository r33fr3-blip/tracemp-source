using LinqToDB.Mapping;

namespace Database;

[Table("clothes_female_tops")]
public class ClothesFemaleTops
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

	[Column("torso")]
	[NotNull]
	public int Torso { get; set; }

	[Column("textures")]
	[NotNull]
	public string Textures { get; set; }

	[Column("similar")]
	[NotNull]
	public int Similar { get; set; }

	[Column("type")]
	[NotNull]
	public short Type { get; set; }

	[Column("undershirt")]
	[NotNull]
	public int Undershirt { get; set; }

	[Column("undershirt_buttoned")]
	[NotNull]
	public int UndershirtButtoned { get; set; }

	[Column("undershirt_torso")]
	[NotNull]
	public int UndershirtTorso { get; set; }

	[Column("undershirt_buttoned_torso")]
	[NotNull]
	public int UndershirtButtonedTorso { get; set; }

	[Column("isClearLegs")]
	[NotNull]
	public bool IsClearLegs { get; set; }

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
