using LinqToDB.Mapping;

namespace Database;

[Table("fishing_job")]
public class FishingJobs
{
	[Column("uuid")]
	[PrimaryKey]
	[NotNull]
	public int Uuid { get; set; }

	[Column("lvl")]
	[Nullable]
	public int? Lvl { get; set; }

	[Column("progress")]
	[Nullable]
	public int? Progress { get; set; }

	[Column("total")]
	[Nullable]
	public int? Total { get; set; }
}
