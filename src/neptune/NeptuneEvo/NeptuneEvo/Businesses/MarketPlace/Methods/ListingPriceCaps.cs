using System;
using System.Collections.Generic;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Handles;
using NeptuneEvo.MoneySystem;
using Redage.SDK;

namespace NeptuneEvo.Businesses.MarketPlace.Methods;

public static class ListingPriceCaps
{
	private static readonly Dictionary<ItemId, long> Caps = new Dictionary<ItemId, long>
	{
		{
			ItemId.ArmyLockpick,
			100000L
		},
		{
			ItemId.BodyArmorLightCriminal,
			500000L
		},
		{
			ItemId.BodyArmor,
			1500000L
		},
		{
			ItemId.BodyArmorHeavyCriminal,
			1500000L
		}
	};

	public static bool TryGetMaxPrice(ItemId itemId, out long maxPrice)
	{
		return Caps.TryGetValue(itemId, out maxPrice);
	}

	public static bool TryParseItemIdFromLotData(string? data, out ItemId itemId)
	{
		itemId = ItemId.Debug;
		if (string.IsNullOrEmpty(data))
		{
			return false;
		}
		string s = data;
		int num = data.IndexOf("@@", StringComparison.Ordinal);
		if (num > 0)
		{
			s = data.Substring(0, num);
		}
		if (!int.TryParse(s, out var result) || !Enum.IsDefined(typeof(ItemId), result))
		{
			return false;
		}
		itemId = (ItemId)result;
		return true;
	}

	public static bool RejectIfOverCap(ExtPlayer player, ItemId itemId, long price)
	{
		if (!TryGetMaxPrice(itemId, out var maxPrice))
		{
			return false;
		}
		if (price <= maxPrice)
		{
			return false;
		}
		Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Макс. цена для этого предмета: " + Wallet.Format(maxPrice) + "$", 4000);
		return true;
	}
}
