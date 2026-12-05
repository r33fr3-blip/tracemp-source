using LinqToDB.Mapping;

namespace Database;

[Table("lottery")]
public class Lotteries
{
	[Column("number")]
	[PrimaryKey]
	[NotNull]
	public uint Number { get; set; }
}
