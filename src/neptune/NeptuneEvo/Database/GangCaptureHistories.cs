using System;
using LinqToDB.Mapping;

namespace Database;

[Table("gang_capture_history")]
public class GangCaptureHistories
{
	[Column("id")]
	[PrimaryKey]
	[Identity]
	public int Id { get; set; }

	[Column("zone_id")]
	[NotNull]
	public ushort ZoneId { get; set; }

	[Column("attacker_id")]
	[NotNull]
	public ushort AttackerId { get; set; }

	[Column("defender_id")]
	[NotNull]
	public ushort DefenderId { get; set; }

	[Column("winner_id")]
	[NotNull]
	public ushort WinnerId { get; set; }

	[Column("start_at")]
	[NotNull]
	public DateTime StartAt { get; set; }

	[Column("end_at")]
	[NotNull]
	public DateTime EndAt { get; set; }

	[Column("status")]
	[NotNull]
	public string Status { get; set; }

	[Column("weapons_category")]
	[Nullable]
	public byte? WeaponsCategory { get; set; }
}
