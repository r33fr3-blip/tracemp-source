using LinqToDB.Mapping;

namespace Database;

[Table("mine_stocks")]
public class MineStocks
{
	[Column("id")]
	[PrimaryKey]
	[Identity]
	public int Id { get; set; }

	[Column("coal")]
	[NotNull]
	public int Coal { get; set; }

	[Column("iron")]
	[NotNull]
	public int Iron { get; set; }

	[Column("gold")]
	[NotNull]
	public int Gold { get; set; }

	[Column("sulfur")]
	[NotNull]
	public int Sulfur { get; set; }

	[Column("emerald")]
	[NotNull]
	public int Emerald { get; set; }

	[Column("ruby")]
	[NotNull]
	public int Ruby { get; set; }
}
