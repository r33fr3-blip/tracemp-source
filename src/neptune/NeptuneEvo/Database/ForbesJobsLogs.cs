using System;
using LinqToDB.Mapping;

namespace Database;

[Table("forbes_jobs_log")]
public class ForbesJobsLogs
{
	[Column("id")]
	[PrimaryKey]
	[Identity]
	public long Id { get; set; }

	[Column("job_name")]
	[NotNull]
	public string JobName { get; set; }

	[Column("started_at")]
	[NotNull]
	public DateTime StartedAt { get; set; }

	[Column("finished_at")]
	[Nullable]
	public DateTime? FinishedAt { get; set; }

	[Column("rows_written")]
	[Nullable]
	public int? RowsWritten { get; set; }

	[Column("error")]
	[Nullable]
	public string Error { get; set; }
}
