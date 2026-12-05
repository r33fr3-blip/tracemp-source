using LinqToDB.Mapping;

namespace Database;

[Table("gang_capture_player_stats")]
public class GangCapturePlayerStats
{
	[Column("id")]
	[PrimaryKey]
	[Identity]
	public int Id { get; set; }

	[Column("capture_id")]
	[NotNull]
	public int CaptureId { get; set; }

	[Column("uuid")]
	[NotNull]
	public int Uuid { get; set; }

	[Column("nickname")]
	[NotNull]
	public string Nickname { get; set; }

	[Column("side")]
	[NotNull]
	public string Side { get; set; }

	[Column("kills")]
	[NotNull]
	public int Kills { get; set; }

	[Column("damage")]
	[NotNull]
	public int Damage { get; set; }
}
