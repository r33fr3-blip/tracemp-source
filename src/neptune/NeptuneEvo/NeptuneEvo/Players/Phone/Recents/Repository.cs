using System;
using System.Linq;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using NeptuneEvo.Players.Phone.Models;
using NeptuneEvo.Players.Phone.Recents.Models;

namespace NeptuneEvo.Players.Phone.Recents;

public class Repository
{
	private static int MaxRecent = 35;

	public static void Add(ExtPlayer player, int number, bool isCall, DateTime time, int duration = -1)
	{
		PhoneData phoneData = player.getPhoneData();
		if (phoneData != null && phoneData.Recents != null)
		{
			RecentsData recentsData = phoneData.Recents.FirstOrDefault((RecentsData r) => r.Number == number);
			if (recentsData != null)
			{
				phoneData.Recents.Remove(recentsData);
			}
			phoneData.Recents.Add(new RecentsData
			{
				Number = number,
				IsCall = isCall,
				Time = time,
				Duration = duration
			});
			if (phoneData.Recents.Count >= MaxRecent)
			{
				phoneData.Recents.RemoveAt(0);
			}
			ClientEvents.client_phone_addRecent(player, number, isCall, EventJson.Of(time), duration);
		}
	}

	public static void UpdateEnd(ExtPlayer player)
	{
		PhoneData phoneData = player.getPhoneData();
		if (phoneData != null && phoneData.Recents != null && phoneData.Recents.Count != 0)
		{
			RecentsData recentsData = phoneData.Recents.LastOrDefault();
			if (recentsData != null)
			{
				recentsData.Duration = 0;
				ClientEvents.client_phone_updateRecent(player, 0);
			}
		}
	}

	public static void UpdateConfirm(ExtPlayer player, DateTime time)
	{
		PhoneData phoneData = player.getPhoneData();
		if (phoneData != null && phoneData.Recents != null && phoneData.Recents.Count != 0)
		{
			RecentsData recentsData = phoneData.Recents.LastOrDefault();
			if (recentsData != null)
			{
				ClientEvents.client_phone_updateRecent(player, recentsData.Duration = Convert.ToInt32(TimeSpan.FromTicks(time.Ticks - recentsData.Time.Ticks).TotalSeconds));
			}
		}
	}

	public static void Clear(ExtPlayer player)
	{
		player.getPhoneData()?.Recents.Clear();
	}
}
