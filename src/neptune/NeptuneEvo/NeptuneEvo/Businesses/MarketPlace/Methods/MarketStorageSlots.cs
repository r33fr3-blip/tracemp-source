using System.Linq;
using NeptuneEvo.Businesses.MarketPlace.Classes;
using NeptuneEvo.Businesses.MarketPlace.Enums;
using NeptuneEvo.Handles;
using NeptuneEvo.Premium;
using Redage.SDK;

namespace NeptuneEvo.Businesses.MarketPlace.Methods;

public static class MarketStorageSlots
{
	public static int? GetStorageHouseCount(int uuid)
	{
		if (!Manager.TryGetUserProfile(uuid, out UserProfile profile) || profile?.Storage == null)
		{
			return null;
		}
		return Enumerable.Count(profile.Storage, (StorageItem s) => s.Type == LotType.House);
	}

	public static int? GetStorageBusinessSlotCount(int uuid)
	{
		if (!Manager.TryGetUserProfile(uuid, out UserProfile profile) || profile?.Storage == null)
		{
			return null;
		}
		return Enumerable.Count(profile.Storage, (StorageItem s) => s.Type == LotType.Business || s.Type == LotType.Atm);
	}

	public static int GetMaxHouseStorageSlots(int uuid)
	{
		return Repository.GetMaxSlotsSnapshot(uuid).MaxHouse;
	}

	public static int GetMaxBusinessStorageSlots(int uuid)
	{
		return Repository.GetMaxSlotsSnapshot(uuid).MaxBiz;
	}

	public static bool CanAcceptEstateToStorage(int uuid, LotType lotType)
	{
		return CanAcceptEstateToStorage(uuid, lotType, Repository.GetMaxSlotsSnapshot(uuid));
	}

	public static bool CanAcceptEstateToStorage(int uuid, LotType lotType, MaxSlotsSnapshot limits)
	{
		switch (lotType)
		{
		case LotType.House:
		{
			if (!limits.IsKnown)
			{
				return false;
			}
			int? storageBusinessSlotCount = GetStorageHouseCount(uuid);
			if (storageBusinessSlotCount.HasValue)
			{
				int valueOrDefault2 = storageBusinessSlotCount.GetValueOrDefault();
				return valueOrDefault2 < limits.MaxHouse;
			}
			return false;
		}
		case LotType.Business:
		case LotType.Atm:
		{
			if (!limits.IsKnown)
			{
				return false;
			}
			int? storageBusinessSlotCount = GetStorageBusinessSlotCount(uuid);
			if (storageBusinessSlotCount.HasValue)
			{
				int valueOrDefault = storageBusinessSlotCount.GetValueOrDefault();
				return valueOrDefault < limits.MaxBiz;
			}
			return false;
		}
		default:
			return true;
		}
	}

	public static bool CanAcceptEstateToStorage(ExtPlayer player, LotType lotType)
	{
		if (player == null || !Main.SafeEntityExists(player))
		{
			return false;
		}
		MaxSlotsSnapshot maxSlotsSnapshot = Repository.GetMaxSlotsSnapshot(player);
		return CanAcceptEstateToStorage(player.GetUUID(), lotType, maxSlotsSnapshot);
	}

	public static void NotifyStorageFull(ExtPlayer player, LotType lotType)
	{
		if (player == null || !Main.SafeEntityExists(player))
		{
			return;
		}
		bool flag = lotType == LotType.House;
		if (flag || lotType == LotType.Business || lotType == LotType.Atm)
		{
			int uUID = player.GetUUID();
			MaxSlotsSnapshot maxSlotsSnapshot = Repository.GetMaxSlotsSnapshot(player);
			int? num = (flag ? GetStorageHouseCount(uUID) : GetStorageBusinessSlotCount(uUID));
			if (!maxSlotsSnapshot.IsKnown || !num.HasValue)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Склад маркета ещё загружается, повторите попытку", 3000);
			}
			else
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, flag ? $"На складе маркета максимум {maxSlotsSnapshot.MaxHouse} домов" : $"На складе маркета максимум {maxSlotsSnapshot.MaxBiz} бизнесов", 3000);
			}
		}
	}

	public static int TrimMarketStorageOverflow(int uuid, bool refreshUi = true)
	{
		return TrimMarketStorageOverflow(uuid, Repository.GetMaxSlotsSnapshot(uuid), refreshUi);
	}

	public static int TrimMarketStorageOverflow(int uuid, MaxSlotsSnapshot limits, bool refreshUi = true)
	{
		return 0;
	}
}
