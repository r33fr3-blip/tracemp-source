using System.Collections.Generic;
using NeptuneEvo.BattlePass;
using NeptuneEvo.Character;
using NeptuneEvo.Handles;
using NeptuneEvo.Players.Phone.Contacts.Models;
using NeptuneEvo.Players.Phone.Models;
using Redage.SDK;

namespace NeptuneEvo.Players.Phone.Contacts;

public class Repository
{
	private static readonly nLog Log = new nLog("Players.Phone.Contacts.Repository");

	public static void AddContact(ExtPlayer player, int number, string name, string avatar)
	{
		if (player.GetCharacterData() == null)
		{
			return;
		}
		PhoneData phoneData = player.getPhoneData();
		if (phoneData != null)
		{
			Dictionary<int, PhoneContactsData> phoneContacts = phoneData.PhoneContacts;
			NeptuneEvo.BattlePass.Repository.UpdateReward(player, 76);
			if (avatar == null)
			{
				avatar = string.Empty;
			}
			if (!phoneContacts.ContainsKey(number))
			{
				phoneContacts.Add(number, new PhoneContactsData
				{
					Name = name,
					Avatar = avatar
				});
			}
		}
	}

	public static void UpdateContact(ExtPlayer player, int number, string name, string avatar)
	{
		if (player.GetCharacterData() == null)
		{
			return;
		}
		PhoneData phoneData = player.getPhoneData();
		if (phoneData != null)
		{
			if (avatar == null)
			{
				avatar = string.Empty;
			}
			Dictionary<int, PhoneContactsData> phoneContacts = phoneData.PhoneContacts;
			NeptuneEvo.BattlePass.Repository.UpdateReward(player, 78);
			if (phoneContacts.ContainsKey(number))
			{
				phoneContacts[number] = new PhoneContactsData
				{
					Name = name,
					Avatar = avatar
				};
			}
		}
	}

	public static void DeleteContact(ExtPlayer player, int number)
	{
		if (player.GetCharacterData() == null)
		{
			return;
		}
		PhoneData phoneData = player.getPhoneData();
		if (phoneData != null)
		{
			Dictionary<int, PhoneContactsData> phoneContacts = phoneData.PhoneContacts;
			if (phoneContacts.ContainsKey(number))
			{
				phoneContacts.Remove(number);
			}
		}
	}
}
