using System;
using System.Collections.Generic;
using NeptuneEvo.Businesses.MarketPlace.Classes;

namespace NeptuneEvo.Businesses.MarketPlace;

public sealed class MarketProfileAppendResult
{
	public bool AlreadyPresent;

	public int StorageVersion;

	public string StorageJson = "[]";

	public DateTime NextExpiry;

	public List<StorageItem> Storage = new List<StorageItem>();
}
