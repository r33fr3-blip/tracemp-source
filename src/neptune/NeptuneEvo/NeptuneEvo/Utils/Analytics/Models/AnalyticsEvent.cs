using System;

namespace NeptuneEvo.Utils.Analytics.Models;

public class AnalyticsEvent
{
	public string? EventName { get; set; }

	public object? Value { get; set; }

	public DateTime Timestamp { get; set; }

	public int ServerNumber { get; set; }
}
