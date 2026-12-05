using LinqToDB.Mapping;

namespace Database;

[Table("e_candidates")]
public class ECandidates
{
	[PrimaryKey]
	[Identity]
	public int ID { get; set; }

	[Column]
	[NotNull]
	public uint Election { get; set; }

	[Column]
	[NotNull]
	public string Name { get; set; }

	[Column]
	[NotNull]
	public ushort Votes { get; set; }
}
