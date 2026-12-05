using System;
using LinqToDB.Mapping;

namespace Database;

[Table("marketplace_reports")]
public class MarketplaceReports
{
	[Column("id")]
	[PrimaryKey]
	[Identity]
	public int Id { get; set; }

	[Column("reporter_uuid")]
	[NotNull]
	public int ReporterUuid { get; set; }

	[Column("reporter_name")]
	[NotNull]
	public string ReporterName { get; set; }

	[Column("lot_id")]
	[NotNull]
	public int LotId { get; set; }

	[Column("lot_type")]
	[NotNull]
	public string LotType { get; set; }

	[Column("description")]
	[NotNull]
	public string Description { get; set; }

	[Column("create_date")]
	[NotNull]
	public DateTime CreateDate { get; set; }

	[Column("is_processed")]
	[NotNull]
	public bool IsProcessed { get; set; }

	[Column("processed_by")]
	[Nullable]
	public int? ProcessedBy { get; set; }

	[Column("processed_date")]
	[Nullable]
	public DateTime? ProcessedDate { get; set; }
}
