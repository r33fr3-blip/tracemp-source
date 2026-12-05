namespace NeptuneEvo.Table.Models.Payloads;

public sealed class CaptureMapActionPayload
{
	public int ZoneId { get; set; }

	public int Hour { get; set; }

	public long Sum { get; set; }

	public int FracId { get; set; }

	public int NotificationId { get; set; }

	public int CaptureId { get; set; }
}
