namespace NeptuneEvo.Chars;

public sealed class TradeCommitGate
{
	public bool Ok;

	public bool Replayed;

	public string? Error;

	public string? ResultJson;

	public TradeSessionSnapshot? Snapshot;

	public static TradeCommitGate Fail(string error)
	{
		return new TradeCommitGate
		{
			Error = error
		};
	}
}
