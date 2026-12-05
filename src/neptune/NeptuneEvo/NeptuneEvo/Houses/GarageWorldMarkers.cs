using System.Collections.Generic;
using System.Linq;
using GTANetworkAPI;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;

namespace NeptuneEvo.Houses;

public static class GarageWorldMarkers
{
	public const int MarkerType = 36;

	public const float Scale = 1f;

	public const float ZOffset = 0.25f;

	public const string FamilyUid = "garage-f";

	public const string LegacyPersonalUid = "333";

	public const string LegacyPersonalAltUid = "335";

	public const string LegacyFamilyUid = "334";

	private static string PersonalUid(int houseId)
	{
		return $"garage-h-{houseId}";
	}

	private static void CreateMarker(ExtPlayer player, string uid, Vector3 garagePos, int r, int g, int b)
	{
		Vector3 vector = garagePos + new Vector3(0f, 0f, 0.25f);
		ClientEvents.createCheckpoint(player, uid, 36, vector.X, vector.Y, vector.Z, 1f, 0, r, g, b);
	}

	private static void DeleteUid(ExtPlayer player, string uid)
	{
		ClientEvents.deleteCheckpoint(player, uid);
	}

	public static void ClearPersonal(ExtPlayer player)
	{
		if (player == null)
		{
			return;
		}
		DeleteUid(player, "333");
		DeleteUid(player, "335");
		SessionData sessionData = player.GetSessionData();
		if (sessionData?.SyncedGarageMarkerHouseIds != null)
		{
			foreach (int syncedGarageMarkerHouseId in sessionData.SyncedGarageMarkerHouseIds)
			{
				DeleteUid(player, PersonalUid(syncedGarageMarkerHouseId));
			}
			sessionData.SyncedGarageMarkerHouseIds.Clear();
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData != null)
		{
			foreach (House ownedHouse in HouseManager.GetOwnedHouses(characterData.UUID))
			{
				DeleteUid(player, PersonalUid(ownedHouse.ID));
			}
		}
		ClientEvents.deleteGarageBlip(player);
		ClientEvents.clearGarageBlipExtras(player);
	}

	public static void ClearFamily(ExtPlayer player)
	{
		if (!(player == null))
		{
			DeleteUid(player, "garage-f");
			DeleteUid(player, "334");
			ClientEvents.deleteGarageBlipFamily(player);
		}
	}

	public static void ClearAll(ExtPlayer player)
	{
		ClearPersonal(player);
		ClearFamily(player);
	}

	public static void SyncPersonal(ExtPlayer player)
	{
		if (player == null || !player.IsCharacterData())
		{
			return;
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return;
		}
		List<House> list = (from h in HouseManager.GetOwnedHouses(characterData.UUID)
			orderby h.ID
			select h).ToList();
		foreach (House house in from h in HouseManager.Houses
			where h.Roommates.ContainsKey(characterData.UUID)
			orderby h.ID
			select h)
		{
			if (list.All((House h) => h.ID != house.ID))
			{
				list.Add(house);
			}
		}
		ClearPersonal(player);
		if (list.Count == 0)
		{
			return;
		}
		SessionData sessionData = player.GetSessionData();
		if (sessionData != null)
		{
			SessionData sessionData2 = sessionData;
			if (sessionData2.SyncedGarageMarkerHouseIds == null)
			{
				List<int> list2 = (sessionData2.SyncedGarageMarkerHouseIds = new List<int>());
			}
		}
		bool flag = false;
		foreach (House item in list)
		{
			Garage garageData = item.GetGarageData();
			if (garageData != null)
			{
				CreateMarker(player, PersonalUid(item.ID), garageData.Position, 255, 255, 255);
				sessionData?.SyncedGarageMarkerHouseIds?.Add(item.ID);
				if (!flag)
				{
					ClientEvents.createGarageBlip(player, garageData.Position.X, garageData.Position.Y, garageData.Position.Z);
					flag = true;
				}
				else
				{
					ClientEvents.createGarageBlipExtra(player, garageData.Position.X, garageData.Position.Y, garageData.Position.Z, item.ID);
				}
			}
		}
	}

	public static void EnsureHouseMarker(ExtPlayer player, House house)
	{
		if (player == null || house == null)
		{
			return;
		}
		Garage garageData = house.GetGarageData();
		if (garageData == null)
		{
			return;
		}
		CreateMarker(player, PersonalUid(house.ID), garageData.Position, 255, 255, 255);
		SessionData sessionData = player.GetSessionData();
		if (sessionData != null)
		{
			SessionData sessionData2 = sessionData;
			if (sessionData2.SyncedGarageMarkerHouseIds == null)
			{
				List<int> list = (sessionData2.SyncedGarageMarkerHouseIds = new List<int>());
			}
			if (!sessionData.SyncedGarageMarkerHouseIds.Contains(house.ID))
			{
				sessionData.SyncedGarageMarkerHouseIds.Add(house.ID);
			}
		}
	}

	public static void SyncFamily(ExtPlayer player, Vector3 garagePos)
	{
		if (!(player == null))
		{
			ClearFamily(player);
			CreateMarker(player, "garage-f", garagePos, 220, 220, 0);
			ClientEvents.createGarageBlipFamily(player, garagePos.X, garagePos.Y, garagePos.Z);
		}
	}
}
