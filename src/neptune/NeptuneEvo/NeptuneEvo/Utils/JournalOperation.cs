using System;

namespace NeptuneEvo.Utils;

public sealed class JournalOperation
{
	public string OperationId { get; set; } = "";

	public string PayloadJson { get; set; } = "";

	public DateTime SavedAtUtc { get; set; }
}
