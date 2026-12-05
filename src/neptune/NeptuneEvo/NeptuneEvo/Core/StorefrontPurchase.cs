using System;
using System.Collections.Generic;
using NeptuneEvo.Chars;

namespace NeptuneEvo.Core;

public sealed class StorefrontPurchase
{
	public string Id = Guid.NewGuid().ToString("N");

	public string Name = "";

	public string OldName = "";

	public string NewName = "";

	public int Uuid;

	public int AccountId;

	public int Price;

	public int TraceCoins;

	public int Levels;

	public int BaseLevel;

	public bool UseTraceCoins;

	public bool PayWithCash;

	public bool Inventory;

	public bool UniqueItem;

	public bool ClearCriminalRecords;

	public bool MilitaryLicense;

	public int InventorySlots;

	public int? CaseCatalogId;

	public byte PremiumTier;

	public int PremiumDays;

	public byte Punishment;

	public DateTime? GrantedPremiumUntil;

	public long Cash;

	public Dictionary<byte, byte> Cases = new Dictionary<byte, byte>();

	public List<StorefrontItem> Items = new List<StorefrontItem>();

	public List<ItemLedger.MutationSnap> Snaps = new List<ItemLedger.MutationSnap>();

	public string BagData
	{
		get
		{
			if (!Inventory)
			{
				return "warehouse_" + Uuid;
			}
			return "char_" + Uuid;
		}
	}

	public string BagLocation
	{
		get
		{
			if (!Inventory)
			{
				return "warehouse";
			}
			return "inventory";
		}
	}

	public string Key => "storefront:purchase:" + Id;

	public string ProjectionKey => "storefront:projection:" + Id;

	public static int CasePrice(int count, int unitPrice)
	{
		if (count < 1 || count > 255 || unitPrice < 1)
		{
			throw new ArgumentOutOfRangeException("count");
		}
		return checked(count * unitPrice);
	}
}
