using System;
using LinqToDB.Mapping;

namespace Database;

[Table("sessions")]
public class Sessions
{
	[Column("hash")]
	[PrimaryKey]
	[NotNull]
	public string Hash { get; set; }

	[Column("account_id")]
	[NotNull]
	public long AccountId { get; set; }

	[Column("data")]
	[NotNull]
	public DateTime Data { get; set; }

	[Column("oneTime")]
	[NotNull]
	public bool OneTime { get; set; }
}
