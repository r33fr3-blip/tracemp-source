using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using Localization;
using NeptuneEvo.Atms;
using NeptuneEvo.Atms.Models;
using NeptuneEvo.Character;
using NeptuneEvo.Core;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Players.Popup.List;
using NeptuneEvo.Players.Popup.List.Models;
using Redage.SDK;

namespace NeptuneEvo.Houses;

public static class PropertyPickerHelper
{
	private static readonly nLog Log = new nLog("Houses.PropertyPicker");

	private static readonly ConcurrentDictionary<int, Action<ExtPlayer, int>> HouseCallbacks = new ConcurrentDictionary<int, Action<ExtPlayer, int>>();

	private static readonly ConcurrentDictionary<int, Action<ExtPlayer, int>> BusinessCallbacks = new ConcurrentDictionary<int, Action<ExtPlayer, int>>();

	public static void ClearForPlayer(int uuid)
	{
		if (uuid > 0)
		{
			HouseCallbacks.TryRemove(uuid, out Action<ExtPlayer, int> value);
			BusinessCallbacks.TryRemove(uuid, out value);
		}
	}

	public static void BeginHousePick(ExtPlayer player, string header, Action<ExtPlayer, int> onPicked)
	{
		if (player == null || onPicked == null)
		{
			return;
		}
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			return;
		}
		List<House> list = (from h in HouseManager.GetOwnedHouses(player)
			orderby h.ID
			select h).ToList();
		if (list.Count == 0)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoHome), 3000);
			return;
		}
		if (list.Count == 1)
		{
			sessionData.SelectData.SelectedHouse = list[0].ID;
			onPicked(player, list[0].ID);
			return;
		}
		int num = player.GetCharacterData()?.UUID ?? 0;
		if (num <= 0)
		{
			return;
		}
		HouseCallbacks[num] = onPicked;
		FrameListData frameListData = new FrameListData
		{
			Header = header,
			Callback = CallbackHousePick
		};
		foreach (House item in list)
		{
			frameListData.List.Add(new ListData($"Дом #{item.ID} — {HouseManager.HouseTypeList[item.Type].Name}", item.ID.ToString()));
		}
		if (!NeptuneEvo.Players.Popup.List.Repository.Open(player, frameListData))
		{
			HouseCallbacks.TryRemove(num, out Action<ExtPlayer, int> _);
			PlayerOfferGate.NotifySelfBusy(player);
		}
	}

	public static void BeginBusinessPick(ExtPlayer player, string header, Action<ExtPlayer, int> onPicked, bool includeAtms = false)
	{
		if (player == null || onPicked == null)
		{
			return;
		}
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			return;
		}
		List<Business> list = (from b in BusinessManager.GetOwnedBusinesses(player)
			orderby b.ID
			select b).ToList();
		List<AtmData> list2 = (includeAtms ? (from a in NeptuneEvo.Atms.Repository.GetOwned(player)
			orderby a.AtmIndex
			select a).ToList() : new List<AtmData>());
		switch (list.Count + list2.Count)
		{
		case 0:
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoBusiness), 3000);
			return;
		case 1:
			if (list.Count == 1)
			{
				sessionData.SelectData.SelectedBiz = list[0].ID;
				sessionData.SelectData.SelectedAtm = -1;
				onPicked(player, list[0].ID);
			}
			else
			{
				sessionData.SelectData.SelectedAtm = (int)list2[0].Id;
				sessionData.SelectData.SelectedBiz = -1;
				onPicked(player, (int)(0 - list2[0].Id));
			}
			return;
		}
		int num = player.GetCharacterData()?.UUID ?? 0;
		if (num <= 0)
		{
			return;
		}
		BusinessCallbacks[num] = onPicked;
		FrameListData frameListData = new FrameListData
		{
			Header = header,
			Callback = CallbackBusinessPick
		};
		foreach (Business item in list)
		{
			frameListData.List.Add(new ListData($"{BusinessManager.BusinessTypeNames[item.Type]} #{item.ID}", item.ID.ToString()));
		}
		foreach (AtmData item2 in list2)
		{
			frameListData.List.Add(new ListData($"Банкомат #{item2.AtmIndex + 1}", ((int)(0 - item2.Id)).ToString()));
		}
		if (!NeptuneEvo.Players.Popup.List.Repository.Open(player, frameListData))
		{
			BusinessCallbacks.TryRemove(num, out Action<ExtPlayer, int> _);
			PlayerOfferGate.NotifySelfBusy(player);
		}
	}

	private static void CallbackHousePick(ExtPlayer player, string listItem)
	{
		try
		{
			if (listItem == null || !int.TryParse(listItem, out var result) || result <= 0)
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null)
			{
				int num = player.GetCharacterData()?.UUID ?? 0;
				if (num > 0 && HouseCallbacks.TryRemove(num, out Action<ExtPlayer, int> value))
				{
					sessionData.SelectData.SelectedHouse = result;
					value(player, result);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"CallbackHousePick Exception: {arg}");
		}
	}

	private static void CallbackBusinessPick(ExtPlayer player, string listItem)
	{
		try
		{
			if (listItem == null || !int.TryParse(listItem, out var result) || result == 0)
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			int num = player.GetCharacterData()?.UUID ?? 0;
			if (num > 0 && BusinessCallbacks.TryRemove(num, out Action<ExtPlayer, int> value))
			{
				if (result < 0)
				{
					sessionData.SelectData.SelectedAtm = -result;
					sessionData.SelectData.SelectedBiz = -1;
				}
				else
				{
					sessionData.SelectData.SelectedBiz = result;
					sessionData.SelectData.SelectedAtm = -1;
				}
				value(player, result);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"CallbackBusinessPick Exception: {arg}");
		}
	}
}
