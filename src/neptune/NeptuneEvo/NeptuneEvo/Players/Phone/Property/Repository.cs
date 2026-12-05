using System.Collections.Generic;
using NeptuneEvo.Atms;
using NeptuneEvo.Atms.Models;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.CustomEvents.Generated.Payloads;
using NeptuneEvo.Handles;
using NeptuneEvo.Houses;
using NeptuneEvo.Players.Models;

namespace NeptuneEvo.Players.Phone.Property;

public class Repository
{
	public static void LoadProperty(ExtPlayer player)
	{
		List<PhonePropertyRow> list = new List<PhonePropertyRow>();
		SessionData? sessionData = player.GetSessionData();
		CharacterData characterData = player.GetCharacterData();
		if (sessionData == null || characterData == null)
		{
			ClientEvents.client_phone_propertyInit(player, EventJson.Of(list));
			return;
		}
		foreach (NeptuneEvo.Houses.House ownedHouse in HouseManager.GetOwnedHouses(player))
		{
			list.Add(new PhonePropertyRow
			{
				type = 0,
				isOwner = true,
				id = ownedHouse.ID
			});
		}
		foreach (Business ownedBusiness in BusinessManager.GetOwnedBusinesses(player))
		{
			list.Add(new PhonePropertyRow
			{
				type = 1,
				isOwner = ownedBusiness.IsPlayerOwner(player),
				id = ownedBusiness.ID,
				bizType = ownedBusiness.Type,
				atmIndex = -1
			});
		}
		foreach (AtmData item in NeptuneEvo.Atms.Repository.GetOwned(player))
		{
			list.Add(new PhonePropertyRow
			{
				type = 2,
				isOwner = item.IsPlayerOwner(player),
				id = (int)item.Id,
				bizType = -1,
				atmIndex = item.AtmIndex
			});
		}
		ClientEvents.client_phone_propertyInit(player, EventJson.Of(list));
	}

	public static void SyncForPlayer(ExtPlayer player)
	{
		if (!(player == null) && player.IsCharacterData())
		{
			NeptuneEvo.Chars.Repository.PlayerStats(player);
			LoadProperty(player);
		}
	}
}
