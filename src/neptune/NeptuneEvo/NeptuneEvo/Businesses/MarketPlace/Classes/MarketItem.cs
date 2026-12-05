using System;
using System.Collections.Generic;
using NeptuneEvo.Businesses.MarketPlace.Enums;

namespace NeptuneEvo.Businesses.MarketPlace.Classes;

public class MarketItem
{
	public int Id { get; set; }

	public LotType Type { get; set; }

	public long Cost { get; set; }

	public string? Data { get; set; }

	public int Owner { get; set; }

	public DateTime CreateDate { get; set; }

	public DateTime EndDate { get; set; }

	public int RowVersion { get; set; }

	public ulong? ActivePurchaseId { get; set; }

	public List<int> Views { get; set; } = new List<int>();

	public List<int> Favourites { get; set; } = new List<int>();

	public List<string>? Photos { get; set; }

	public string? Comment { get; set; }

	public bool IsSave { get; set; }

	public void Save()
	{
		Manager.MarkLotDirty(this);
	}

	public bool Delete()
	{
		return Manager.DeleteMarketLot(this, LotDeleteMode.RestoreToStorage);
	}
}
