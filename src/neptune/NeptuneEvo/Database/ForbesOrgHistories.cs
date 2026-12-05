using System;
using LinqToDB.Mapping;

namespace Database;

[Table("forbes_org_history")]
public class ForbesOrgHistories
{
	[Column("id")]
	[PrimaryKey]
	[Identity]
	public long Id { get; set; }

	[Column("period_start")]
	[NotNull]
	public DateTime PeriodStart { get; set; }

	[Column("org_kind")]
	[NotNull]
	public sbyte OrgKind { get; set; }

	[Column("org_id")]
	[NotNull]
	public int OrgId { get; set; }

	[Column("total_wealth")]
	[NotNull]
	public long TotalWealth { get; set; }

	[Column("rank")]
	[NotNull]
	public ushort Rank { get; set; }

	[Column("created_at")]
	[NotNull]
	public DateTime CreatedAt { get; set; }
}
