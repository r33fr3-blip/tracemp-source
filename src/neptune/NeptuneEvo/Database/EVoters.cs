using System;
using LinqToDB.Mapping;

namespace Database;

[Table("e_voters")]
public class EVoters
{
	[PrimaryKey]
	[Identity]
	public int ID { get; set; }

	[Column]
	[Nullable]
	public uint? Election { get; set; }

	[Column("account_id")]
	[Nullable]
	public long? AccountId { get; set; }

	[Column]
	[Nullable]
	public DateTime? TimeVoted { get; set; }

	[Column]
	[Nullable]
	public string VotedFor { get; set; }
}
