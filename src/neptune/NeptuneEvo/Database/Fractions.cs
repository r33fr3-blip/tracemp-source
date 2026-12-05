using LinqToDB.Mapping;

namespace Database;

[Table("fractions")]
public class Fractions
{
	[Column("id")]
	[PrimaryKey]
	[NotNull]
	public int Id { get; set; }

	[Column("drugs")]
	[NotNull]
	public int Drugs { get; set; }

	[Column("mats")]
	[NotNull]
	public int Mats { get; set; }

	[Column("medkits")]
	[NotNull]
	public int Medkits { get; set; }

	[Column("technical_materials")]
	[NotNull]
	public int TechnicalMaterials { get; set; }

	[Column("coalore")]
	[NotNull]
	public int Coalore { get; set; }

	[Column("ironore")]
	[NotNull]
	public int Ironore { get; set; }

	[Column("sulfurore")]
	[NotNull]
	public int Sulfurore { get; set; }

	[Column("preciousore")]
	[NotNull]
	public int Preciousore { get; set; }

	[Column("money")]
	[NotNull]
	public long Money { get; set; }

	[Column("lastserial")]
	[NotNull]
	public int Lastserial { get; set; }

	[Column("weapons")]
	[Nullable]
	public string Weapons { get; set; }

	[Column("isopen")]
	[NotNull]
	public sbyte Isopen { get; set; }

	[Column("is_craft_enabled")]
	[NotNull]
	public sbyte IsCraftEnabled { get; set; }

	[Column("craft_access")]
	[Nullable]
	public string CraftAccess { get; set; }

	[Column("gun_stock_access")]
	[Nullable]
	public string GunStockAccess { get; set; }

	[Column("isopengunstock")]
	[NotNull]
	public sbyte Isopengunstock { get; set; }

	[Column("fuellimit")]
	[NotNull]
	public int Fuellimit { get; set; }

	[Column("fuelleft")]
	[NotNull]
	public int Fuelleft { get; set; }

	[Column("clothingsets")]
	[NotNull]
	public string Clothingsets { get; set; }

	[Column("discord")]
	[Nullable]
	public string Discord { get; set; }

	[Column("tasksData")]
	[Nullable]
	public string TasksData { get; set; }

	[Column]
	[NotNull]
	public string BoardsList { get; set; }

	[Column("gang_perks")]
	[NotNull]
	public string GangPerks { get; set; }

	[Column("departments")]
	[Nullable]
	public string Departments { get; set; }
}
