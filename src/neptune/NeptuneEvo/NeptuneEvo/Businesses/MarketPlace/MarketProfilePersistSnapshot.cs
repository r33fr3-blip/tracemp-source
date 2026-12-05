using System;

namespace NeptuneEvo.Businesses.MarketPlace;

public sealed class MarketProfilePersistSnapshot
{
	public int Uuid;

	public string StorageJson = "[]";

	public DateTime NextExpiry;

	public int ExpectedVersion;

	public long Revision;

	public long Generation;

	public bool DeleteWhenEmpty;
}
