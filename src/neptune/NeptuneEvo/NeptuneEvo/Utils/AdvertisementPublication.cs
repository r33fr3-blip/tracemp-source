using System;

namespace NeptuneEvo.Utils;

public sealed class AdvertisementPublication
{
	public int AdvertId { get; set; }

	public string PayloadJson { get; set; } = "";

	public DateTime? PublishedAtUtc { get; set; }
}
