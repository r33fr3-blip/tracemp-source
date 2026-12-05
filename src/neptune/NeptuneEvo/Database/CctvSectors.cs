using System;
using LinqToDB.Mapping;

namespace Database;

[Table("cctv_sectors")]
public class CctvSectors
{
	[Column("id")]
	[PrimaryKey]
	[Identity]
	public uint Id { get; set; }

	[Column("name")]
	[NotNull]
	public string Name { get; set; }

	[Column("fraction_id")]
	[NotNull]
	public int FractionId { get; set; }

	[Column("points_json")]
	[Nullable]
	public string PointsJson { get; set; }

	[Column("state")]
	[NotNull]
	public string State { get; set; }

	[Column("detect_radius")]
	[NotNull]
	public float DetectRadius { get; set; }

	[Column("enabled")]
	[NotNull]
	public bool Enabled { get; set; }

	[Column("install_started_at")]
	[Nullable]
	public DateTime? InstallStartedAt { get; set; }

	[Column("setup_ends_at")]
	[Nullable]
	public DateTime? SetupEndsAt { get; set; }

	[Column("installed_by_uuid")]
	[Nullable]
	public int? InstalledByUuid { get; set; }

	[Column("broken_at")]
	[Nullable]
	public DateTime? BrokenAt { get; set; }
}
