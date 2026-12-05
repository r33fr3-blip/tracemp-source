namespace NeptuneEvo.Chars;

public readonly struct LocationAccessResult
{
	public LocationAccessStatus Status { get; }

	public bool Ok => Status == LocationAccessStatus.Ready;

	public LocationAccessResult(LocationAccessStatus status)
	{
		Status = status;
	}
}
