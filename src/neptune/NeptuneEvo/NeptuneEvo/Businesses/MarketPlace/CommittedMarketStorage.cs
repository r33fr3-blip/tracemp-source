using System.Collections.Generic;
using System.Linq;
using NeptuneEvo.Businesses.MarketPlace.Classes;
using NeptuneEvo.Businesses.MarketPlace.Enums;

namespace NeptuneEvo.Businesses.MarketPlace;

public static class CommittedMarketStorage
{
	public static void MergeEntry(List<StorageItem> local, List<StorageItem> persisted, string deliveryKey, LotType type, string? propertyData)
	{
		StorageItem storageItem = persisted.FirstOrDefault((StorageItem item) => item.Type == type && item.Data == propertyData);
		if (storageItem == null)
		{
			local.RemoveAll((StorageItem item) => item.Type == type && item.Data == propertyData && item.DeliveryKey == deliveryKey);
			return;
		}
		StorageItem storageItem2 = local.FirstOrDefault((StorageItem item) => item.Type == type && item.Data == propertyData);
		if (storageItem2 != null)
		{
			storageItem2.EndDate = storageItem.EndDate;
			storageItem2.DeliveryKey = storageItem.DeliveryKey;
			return;
		}
		local.Add(new StorageItem
		{
			Id = ((local.Count == 0) ? 1 : (local.Max((StorageItem item) => item.Id) + 1)),
			Type = storageItem.Type,
			Data = storageItem.Data,
			EndDate = storageItem.EndDate,
			DeliveryKey = storageItem.DeliveryKey
		});
	}
}
