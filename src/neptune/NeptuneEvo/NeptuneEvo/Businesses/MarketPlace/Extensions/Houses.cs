using NeptuneEvo.Businesses.MarketPlace.Auction;
using NeptuneEvo.Businesses.MarketPlace.Enums;
using NeptuneEvo.Handles;
using NeptuneEvo.Houses;
using Redage.SDK;

namespace NeptuneEvo.Businesses.MarketPlace.Extensions;

public static class Houses
{
	public static bool CanBuyProperty(this House house, ExtPlayer? player = null)
	{
		if (!house.IsOnMarketplace(player))
		{
			return !house.IsInProfileStorage(player);
		}
		return false;
	}

	public static bool IsInProfileStorage(this House house, ExtPlayer? player = null)
	{
		string data = house.ID.ToString();
		if (!Manager.TryGetPropertyStorageHolder(LotType.House, data, out var uuid))
		{
			return false;
		}
		if (house.IsOwned)
		{
			Manager.PurgeStaleStorageEntries(LotType.House, data, null);
			return false;
		}
		int? num = ((player != null) ? new int?(player.GetUUID()) : ((int?)null));
		if (num.HasValue && uuid == num.Value)
		{
			return false;
		}
		if (player != null)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"Этот дом хранится на складе маркетплейса у игрока #{uuid}", 3000);
		}
		return true;
	}

	public static bool IsOnMarketplace(this House house, ExtPlayer? player = null)
	{
		string data = house.ID.ToString();
		if (Manager.HasLiveMarketPropertyInMemory(LotType.House, data))
		{
			return Reject("Этот дом выставлен на маркетплейсе, взаимодействие с ним невозможно");
		}
		if (AuctionManager.HasLiveAuctionPropertyInMemory(LotType.House, data))
		{
			return Reject("Этот дом выставлен на аукционе, взаимодействие с ним невозможно");
		}
		return false;
		bool Reject(string message)
		{
			if (player != null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, message, 3000);
			}
			return true;
		}
	}
}
