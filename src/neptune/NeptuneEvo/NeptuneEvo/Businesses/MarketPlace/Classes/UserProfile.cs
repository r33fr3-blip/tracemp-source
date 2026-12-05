using System;
using System.Collections.Generic;
using System.Linq;
using NeptuneEvo.Businesses.MarketPlace.Enums;
using NeptuneEvo.Handles;

namespace NeptuneEvo.Businesses.MarketPlace.Classes;

public class UserProfile
{
	public ExtPlayer? Player => Main.GetPlayerByUUID(UUID);

	public int UUID { get; set; }

	public List<StorageItem> Storage { get; set; } = new List<StorageItem>();

	public int StorageVersion { get; set; }

	public long Revision { get; set; }

	public long LastAckedRevision { get; set; }

	public long Generation { get; set; }

	public void AddItem(StorageItem storageItem, bool updateUi = true, bool persist = true)
	{
		if (storageItem.Type == LotType.House || storageItem.Type == LotType.Business || storageItem.Type == LotType.Vehicle || storageItem.Type == LotType.Atm)
		{
			StorageItem storageItem2 = Storage.FirstOrDefault((StorageItem x) => x.Type == storageItem.Type && x.Data == storageItem.Data);
			if (storageItem2 != null)
			{
				storageItem2.EndDate = ((storageItem2.EndDate > storageItem.EndDate) ? storageItem2.EndDate : storageItem.EndDate);
				Manager.IndexPropertyStorage(storageItem.Type, storageItem.Data, UUID);
				if (updateUi)
				{
					ExtPlayer player = Player;
					if (player != null)
					{
						Manager.UpdateStorage(player);
					}
				}
				if (persist)
				{
					Save();
				}
				return;
			}
		}
		storageItem.Id = ((Storage.Count == 0) ? 1 : (Storage.Max((StorageItem x) => x.Id) + 1));
		Storage.Add(storageItem);
		if (Manager.IsEstateStorageType(storageItem.Type))
		{
			Manager.IndexPropertyStorage(storageItem.Type, storageItem.Data, UUID);
		}
		if (updateUi)
		{
			ExtPlayer player2 = Player;
			if (player2 != null)
			{
				Manager.UpdateStorage(player2);
			}
		}
		if (persist)
		{
			Save();
		}
	}

	public bool DeduplicatePropertyStorageItems(bool updateUi = true, bool persist = true)
	{
		LotType[] propertyTypes = new LotType[4]
		{
			LotType.House,
			LotType.Business,
			LotType.Vehicle,
			LotType.Atm
		};
		List<StorageItem> list = new List<StorageItem>();
		foreach (IGrouping<(LotType, string), StorageItem> item in from s in Storage
			where propertyTypes.Contains(s.Type)
			group s by (Type: s.Type, Data: s.Data) into x
			where x.Count() > 1
			select x)
		{
			foreach (StorageItem item2 in item.OrderByDescending((StorageItem x) => x.EndDate).Skip(1))
			{
				list.Add(item2);
			}
		}
		if (list.Count == 0)
		{
			return false;
		}
		foreach (StorageItem item3 in list)
		{
			RemoveItem(item3, updateStorage: false, persist: false);
		}
		if (updateUi)
		{
			ExtPlayer player = Player;
			if (player != null)
			{
				Manager.UpdateStorage(player);
			}
		}
		if (persist)
		{
			Save();
		}
		return true;
	}

	public void RemoveItem(StorageItem storageItem, bool updateStorage = true, bool persist = true)
	{
		if (Storage.Remove(storageItem) && Manager.IsEstateStorageType(storageItem.Type) && !Storage.Any((StorageItem s) => s.Type == storageItem.Type && s.Data == storageItem.Data))
		{
			Manager.UnindexPropertyStorage(storageItem.Type, storageItem.Data, UUID);
		}
		if (updateStorage)
		{
			ExtPlayer player = Player;
			if (player != null)
			{
				Manager.UpdateStorage(player);
			}
		}
		if (persist)
		{
			Save();
		}
	}

	public void UpdateItemEndDate(StorageItem storageItem, DateTime newEndDate, bool updateStorage = true, bool persist = true)
	{
		if (!Storage.Contains(storageItem))
		{
			return;
		}
		storageItem.EndDate = newEndDate;
		if (updateStorage)
		{
			ExtPlayer player = Player;
			if (player != null)
			{
				Manager.UpdateStorage(player);
			}
		}
		if (persist)
		{
			Save();
		}
	}

	public void Save()
	{
		Manager.EnqueuePersist(this);
	}
}
