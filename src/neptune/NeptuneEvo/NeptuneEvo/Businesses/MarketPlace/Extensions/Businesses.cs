using NeptuneEvo.Businesses.MarketPlace.Auction;
using NeptuneEvo.Businesses.MarketPlace.Enums;
using NeptuneEvo.Core;
using NeptuneEvo.Handles;
using Redage.SDK;

namespace NeptuneEvo.Businesses.MarketPlace.Extensions;

public static class Businesses
{
	public static bool CanBuyProperty(this Business business, ExtPlayer? player = null)
	{
		if (!business.IsOnMarketplace(player))
		{
			return !business.IsInProfileStorage(player);
		}
		return false;
	}

	public static bool IsInProfileStorage(this Business business, ExtPlayer? player = null)
	{
		string data = business.ID.ToString();
		if (!Manager.TryGetPropertyStorageHolder(LotType.Business, data, out var uuid))
		{
			return false;
		}
		if (business.IsOwner())
		{
			Manager.PurgeStaleStorageEntries(LotType.Business, data, null);
			return false;
		}
		int? num = ((player != null) ? new int?(player.GetUUID()) : ((int?)null));
		if (num.HasValue && uuid == num.Value)
		{
			return false;
		}
		if (player != null)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"Этот бизнес хранится на складе маркетплейса у игрока #{uuid}", 3000);
		}
		return true;
	}

	public static bool IsOnMarketplace(this Business business, ExtPlayer? player = null)
	{
		string data = business.ID.ToString();
		if (Manager.HasLiveMarketPropertyInMemory(LotType.Business, data))
		{
			return Reject("Этот бизнес выставлен на маркетплейсе, взаимодействие с ним невозможно");
		}
		if (AuctionManager.HasLiveAuctionPropertyInMemory(LotType.Business, data))
		{
			return Reject("Этот бизнес выставлен на аукционе, взаимодействие с ним невозможно");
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
