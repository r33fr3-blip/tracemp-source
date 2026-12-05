using LinqToDB.Mapping;

namespace Database;

[Table("rub_donations")]
public class RubDonations
{
	[Column("id")]
	[PrimaryKey]
	[Identity]
	public int Id { get; set; }

	[Column("account")]
	[NotNull]
	public string Account { get; set; }

	[Column("sum")]
	[NotNull]
	public int Sum { get; set; }
}
