namespace NeptuneEvo.Businesses.MarketPlace;

public sealed class MarketProfilePersistRequest
{
	public int Uuid;

	public long RequestedRevision;

	public long Generation;

	public bool PreferDeleteWhenEmpty;
}
