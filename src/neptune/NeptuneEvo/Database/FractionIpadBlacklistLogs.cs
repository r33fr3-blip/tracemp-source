using System;
using LinqToDB.Mapping;

namespace Database;

[Table("fraction_ipad_blacklist_log")]
public class FractionIpadBlacklistLogs
{
	[Column("id")]
	[PrimaryKey]
	[Identity]
	public int Id { get; set; }

	[Column("fraction_id")]
	[NotNull]
	public int FractionId { get; set; }

	[Column("actor_name")]
	[NotNull]
	public string ActorName { get; set; }

	[Column("actor_uid")]
	[NotNull]
	public string ActorUid { get; set; }

	[Column("action")]
	[NotNull]
	public string Action { get; set; }

	[Column("reason")]
	[NotNull]
	public string Reason { get; set; }

	[Column("created_at")]
	[NotNull]
	public DateTime CreatedAt { get; set; }
}
