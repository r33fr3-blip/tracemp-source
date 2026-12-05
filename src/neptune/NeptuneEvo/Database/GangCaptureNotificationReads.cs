using LinqToDB.Mapping;

namespace Database;

[Table("gang_capture_notification_read")]
public class GangCaptureNotificationReads
{
	[Column("fraction_id")]
	[PrimaryKey(1)]
	[NotNull]
	public ushort FractionId { get; set; }

	[Column("war_id")]
	[PrimaryKey(2)]
	[NotNull]
	public ushort WarId { get; set; }
}
