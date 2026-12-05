using LinqToDB.Mapping;

namespace Database;

[Table("compensation")]
public class Compensations
{
	[Column("auto_Id")]
	[PrimaryKey]
	[Identity]
	public int AutoId { get; set; }

	[Column("account_id")]
	[Nullable]
	public long? AccountId { get; set; }

	[Column]
	[NotNull]
	public int UUID { get; set; }

	[Column]
	[NotNull]
	public string Title { get; set; }

	[Column]
	[NotNull]
	public string Text { get; set; }

	[Column]
	[NotNull]
	public int Money { get; set; }

	[Column]
	[NotNull]
	public int Donate { get; set; }

	[Column]
	[NotNull]
	public int ItemID { get; set; }

	[Column]
	[NotNull]
	public string Data { get; set; }

	[Column]
	[NotNull]
	public bool Toggled { get; set; }
}
