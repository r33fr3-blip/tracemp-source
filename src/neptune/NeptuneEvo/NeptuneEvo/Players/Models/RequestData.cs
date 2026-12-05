using System;
using NeptuneEvo.Handles;

namespace NeptuneEvo.Players.Models;

public class RequestData
{
	public bool IsRequested { get; set; }

	public string? Request { get; set; }

	public ExtPlayer? From { get; set; }

	public DateTime Time { get; set; } = DateTime.MinValue;
}
