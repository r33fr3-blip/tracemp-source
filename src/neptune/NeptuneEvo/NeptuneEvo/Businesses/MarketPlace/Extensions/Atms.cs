using NeptuneEvo.Atms.Models;
using NeptuneEvo.Businesses.MarketPlace.Auction;
using NeptuneEvo.Businesses.MarketPlace.Enums;
using NeptuneEvo.Handles;
using Redage.SDK;

namespace NeptuneEvo.Businesses.MarketPlace.Extensions;

public static class Atms
{
	public static bool CanBuyProperty(this AtmData atm, ExtPlayer? player = null)
	{
		if (!atm.IsOnMarketplace(player))
		{
			return !atm.IsInProfileStorage(player);
		}
		return false;
	}

	public static bool IsInProfileStorage(this AtmData atm, ExtPlayer? player = null)
	{
		string data = atm.Id.ToString();
		if (!Manager.TryGetPropertyStorageHolder(LotType.Atm, data, out var uuid))
		{
			return false;
		}
		if (atm.IsOwner())
		{
			Manager.PurgeStaleStorageEntries(LotType.Atm, data, null);
			return false;
		}
		int? num = ((player != null) ? new int?(player.GetUUID()) : ((int?)null));
		if (num.HasValue && uuid == num.Value)
		{
			return false;
		}
		if (player != null)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"Этот банкомат хранится на складе маркетплейса у игрока #{uuid}", 3000);
		}
		return true;
	}

	public static bool IsOnMarketplace(this AtmData atm, ExtPlayer? player = null)
	{
		string data = atm.Id.ToString();
		if (Manager.HasLiveMarketPropertyInMemory(LotType.Atm, data))
		{
			return Reject("Этот банкомат выставлен на маркетплейсе, взаимодействие с ним невозможно");
		}
		if (AuctionManager.HasLiveAuctionPropertyInMemory(LotType.Atm, data))
		{
			return Reject("Этот банкомат выставлен на аукционе, взаимодействие с ним невозможно");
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
