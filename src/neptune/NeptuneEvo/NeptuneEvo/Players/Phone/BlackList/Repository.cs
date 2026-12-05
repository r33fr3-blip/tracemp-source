using System.Collections.Generic;
using NeptuneEvo.Character;
using NeptuneEvo.Handles;
using NeptuneEvo.Players.Phone.Models;
using Redage.SDK;

namespace NeptuneEvo.Players.Phone.BlackList;

public class Repository
{
	private static readonly nLog Log = new nLog("Players.Phone.BlackList.Repository");

	public static void AddBlackList(ExtPlayer player, int number)
	{
		if (player.GetCharacterData() == null)
		{
			return;
		}
		PhoneData phoneData = player.getPhoneData();
		if (phoneData != null)
		{
			List<int> blackList = phoneData.BlackList;
			if (!blackList.Contains(number))
			{
				blackList.Add(number);
			}
		}
	}

	public static void DeleteBlackList(ExtPlayer player, int number)
	{
		if (player.GetCharacterData() == null)
		{
			return;
		}
		PhoneData phoneData = player.getPhoneData();
		if (phoneData != null)
		{
			List<int> blackList = phoneData.BlackList;
			if (blackList.Contains(number))
			{
				blackList.Remove(number);
			}
		}
	}
}
