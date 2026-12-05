using System;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Jobs.Fishing.Classes;
using NeptuneEvo.Jobs.Fishing.Data;
using NeptuneEvo.Jobs.Fishing.Store.Classes;

namespace NeptuneEvo.Jobs.Fishing;

public static class FishSellQuotaCheck
{
	public static void Run()
	{
		DateTime value = new DateTime(2026, 7, 20, 3, 0, 0);
		DateTime value2 = new DateTime(2026, 7, 20, 15, 0, 0);
		Config.FISH_ITEMS_DATA.Find((FishItemData x) => x.ItemId == ItemId.Sterlad);
		Config.FISH_ITEMS_DATA.Find((FishItemData x) => x.ItemId == ItemId.Fugu);
		StoreItem storeItem = new StoreItem("test", ItemId.Sterlad, 650000, 650000, 1, isUpdated: true, isSell: true);
		if (storeItem.MinPrice >= storeItem.MaxPrice)
		{
			storeItem.Price = storeItem.MinPrice;
		}
		else
		{
			storeItem.Price = storeItem.MinPrice + 1;
		}
		FishSellQuota.SetNowForTest(value);
		FishSellQuota.SetSoldForTest(ItemId.Sterlad, 0);
		FishSellQuota.SetNowForTest(value2);
		FishSellQuota.Initialize();
		Console.WriteLine("[Fishing] FishSellQuotaCheck OK");
	}
}
