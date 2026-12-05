using System;

namespace NeptuneEvo.Utils;

public sealed class AdvertisementDecision
{
	public string Editor { get; set; } = "";

	public string Response { get; set; } = "";

	public DateTime ClosedAt { get; set; }

	public bool HasPublication { get; set; }

	public string? PublicationJson { get; set; }

	public bool Notifications { get; set; }

	public bool Premium { get; set; }
}
