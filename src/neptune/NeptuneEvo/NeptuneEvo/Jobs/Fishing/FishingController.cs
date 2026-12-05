using GTANetworkAPI;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using NeptuneEvo.Jobs.Fishing.Store;

namespace NeptuneEvo.Jobs.Fishing;

public class FishingController : Script
{
	[CustomEvent("server.fishing.minigame.end")]
	public void Event_MinigameEnd(ExtPlayer player, bool state)
	{
		if (InboundArgs.server_fishing_minigame_endArgs.TryParse(new object[1] { state }, out var dto, out var _))
		{
			state = dto.A0;
			FishingManager.EndMinigame(player, state);
		}
	}

	[CustomEvent("server.fishing.store.action")]
	public void Event_StoreAction(ExtPlayer player, string category, int index, int value)
	{
		if (InboundArgs.server_fishing_store_actionArgs.TryParse(new object[3] { category, index, value }, out var dto, out var _))
		{
			category = dto.A0;
			index = dto.A1;
			value = dto.A2;
			StorePlace.OnAction(player, category, index, value);
		}
	}

	[CustomEvent("server.sm.fishingShop")]
	public void Event_FishingShop(ExtPlayer player, int index, int count = 1)
	{
		if (!InboundArgs.server_sm_fishingShopArgs.TryParse(new object[2] { index, count }, out var dto, out var _))
		{
			BusinessManager.UnlockSmBuy(player);
			return;
		}
		index = dto.A0;
		count = dto.A1;
		StorePlace.FishingShopBuy(player, index, count);
	}

	[CustomEvent("PlayerSellFish")]
	public void Event_PlayerSellFish(ExtPlayer player, int stock_item_index, int amount)
	{
		if (InboundArgs.PlayerSellFishArgs.TryParse(new object[2] { stock_item_index, amount }, out var dto, out var _))
		{
			stock_item_index = dto.A0;
			amount = dto.A1;
			StorePlace.RemoteEvent_PlayerSellFish(player, stock_item_index, amount);
		}
	}

	[ServerEvent(Event.PlayerDeath)]
	public void OnDeath(ExtPlayer player, ExtPlayer killer, uint weapon)
	{
		FishingManager.Reset(player);
	}
}
