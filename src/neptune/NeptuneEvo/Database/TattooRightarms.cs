using LinqToDB.Mapping;

namespace Database;

[Table("tattoo_rightarm")]
public class TattooRightarms
{
	[Column("id")]
	[PrimaryKey]
	[Identity]
	public int Id { get; set; }

	[Column]
	[NotNull]
	public string Name { get; set; }

	[Column]
	[NotNull]
	public string Dictionary { get; set; }

	[Column]
	[NotNull]
	public string MaleHash { get; set; }

	[Column]
	[NotNull]
	public string FemaleHash { get; set; }

	[Column]
	[Nullable]
	public string CdnImage { get; set; }

	[Column]
	[NotNull]
	public string Slots { get; set; }

	[Column]
	[NotNull]
	public int Price { get; set; }

	[Column]
	[NotNull]
	public int Donate { get; set; }
}
