using Localization;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;

namespace NeptuneEvo.Houses;

public static class PropertySellHelper
{
	public static void BeginHouseSell(ExtPlayer player, ExtPlayer target)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			return;
		}
		sessionData.SelectData.SelectedPlayer = target;
		PropertyPickerHelper.BeginHousePick(player, "Выберите дом для продажи", (ExtPlayer _, int houseId) =>
		{
			SessionData sessionData2 = player.GetSessionData();
			if (sessionData2 != null)
			{
				sessionData2.SelectData.SelectedHouse = houseId;
				OpenHousePriceInput(player);
			}
		});
	}

	public static void BeginBusinessSell(ExtPlayer player, ExtPlayer target)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			return;
		}
		sessionData.SelectData.SelectedPlayer = target;
		PropertyPickerHelper.BeginBusinessPick(player, "Выберите бизнес для продажи", (ExtPlayer _, int bizId) =>
		{
			SessionData sessionData2 = player.GetSessionData();
			if (sessionData2 != null)
			{
				sessionData2.SelectData.SelectedBiz = bizId;
				OpenBusinessPriceInput(player);
			}
		});
	}

	private static void OpenHousePriceInput(ExtPlayer player)
	{
		if (!Trigger.OpenInput(player, LangFunc.GetText(LangType.Ru, DataName.OfferHouse), LangFunc.GetText(LangType.Ru, DataName.SumBucks), 14, "player_offerhousesell"))
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null)
			{
				sessionData.SelectData.SelectedHouse = -1;
				sessionData.SelectData.SelectedPlayer = null;
			}
		}
	}

	private static void OpenBusinessPriceInput(ExtPlayer player)
	{
		if (!Trigger.OpenInput(player, "Продажа бизнеса", LangFunc.GetText(LangType.Ru, DataName.SumBucks), 14, "player_offerbizsell"))
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null)
			{
				sessionData.SelectData.SelectedBiz = -1;
				sessionData.SelectData.SelectedPlayer = null;
			}
		}
	}
}
