using System;
using System.Collections.Generic;
using System.Linq;
using GTANetworkAPI;
using NeptuneEvo.Houses;
using NeptuneEvo.Organizations.Models;

namespace NeptuneEvo.Organizations.Create;

public static class Config
{
	public const int MinHouseGarageSlots = 4;

	public const int RoyaltyDays = 7;

	public const int MinOrgNameLength = 4;

	public const int MaxOrgNameLength = 20;

	public const int MinTagLength = 2;

	public const int MaxTagLength = 4;

	public static readonly bool OfficesEnabled;

	public const int FamilyMansionBlipSprite = 181;

	public const byte FamilyMansionBlipColor = 4;

	public const int FamilyMansionHouseType = 11;

	public static readonly Vector3 DefaultOrgMapFallback = new Vector3(-774.045f, 311.2569f, 85.70606f);

	private static readonly OrgOfficeSlot[] OfficeCatalog = new OrgOfficeSlot[4]
	{
		new OrgOfficeSlot
		{
			Id = 1,
			Address = "Eclipse Towers, офис 15",
			Price = 300000000L,
			Royalty = 10500,
			Rooms = 12,
			GarageMin = 10,
			GarageMax = 15,
			CamPosition = new Vector3(-773.5f, 312.2f, 85.7f),
			CamLookAt = new Vector3(-773.5f, 312.2f, 84f)
		},
		new OrgOfficeSlot
		{
			Id = 2,
			Address = "Maze Bank Tower, офис 28",
			Price = 450000000L,
			Royalty = 12500,
			Rooms = 16,
			GarageMin = 15,
			GarageMax = 20,
			CamPosition = new Vector3(-75f, -826f, 243f),
			CamLookAt = new Vector3(-75f, -826f, 241f)
		},
		new OrgOfficeSlot
		{
			Id = 3,
			Address = "Arcadius Business Center, офис 7",
			Price = 250000000L,
			Royalty = 10500,
			Rooms = 10,
			GarageMin = 10,
			GarageMax = 12,
			CamPosition = new Vector3(-141f, -620f, 168f),
			CamLookAt = new Vector3(-141f, -620f, 166f)
		},
		new OrgOfficeSlot
		{
			Id = 4,
			Address = "Lom Bank, офис 3",
			Price = 200000000L,
			Royalty = 10500,
			Rooms = 8,
			GarageMin = 10,
			GarageMax = 10,
			CamPosition = new Vector3(-1579f, -558f, 108f),
			CamLookAt = new Vector3(-1579f, -558f, 106f)
		}
	};

	public static IReadOnlyList<OrgOfficeSlot> GetOfficeCatalog()
	{
		return OfficeCatalog;
	}

	public static OrgOfficeSlot? GetOffice(int id)
	{
		return OfficeCatalog.FirstOrDefault((OrgOfficeSlot o) => o.Id == id);
	}

	public static bool IsFamilyMansionHouse(int houseId)
	{
		if (houseId <= 0)
		{
			return false;
		}
		House house = HouseManager.Houses.FirstOrDefault((House h) => h != null && h.ID == houseId);
		if (house == null || house.Type < 0 || house.Type >= HouseManager.HouseTypeList.Count)
		{
			return false;
		}
		if (house.Type != 11)
		{
			return HouseManager.HouseTypeList[house.Type]?.Name == "Семейный особняк";
		}
		return true;
	}

	public static bool IsNearFamilyMansion(Vector3 position, float radius = 40f)
	{
		if (position == null)
		{
			return false;
		}
		foreach (House house in HouseManager.Houses)
		{
			if (house != null && house.Type >= 0 && house.Type < HouseManager.HouseTypeList.Count && (house.Type == 11 || !(HouseManager.HouseTypeList[house.Type]?.Name != "Семейный особняк")) && house.Position.DistanceTo(position) <= radius)
			{
				return true;
			}
		}
		return false;
	}

	public static Vector3 ResolveOrgMapPosition(OrganizationData organizationData)
	{
		if (organizationData == null)
		{
			return DefaultOrgMapFallback;
		}
		if (organizationData.HouseId > 0)
		{
			House house = HouseManager.Houses.FirstOrDefault((House h) => h != null && h.ID == organizationData.HouseId);
			if (house != null)
			{
				return house.Position;
			}
		}
		return DefaultOrgMapFallback;
	}

	public static int CountOfficeOccupants(int officeId)
	{
		return Manager.EnumerateOrganizations().Count((OrganizationData o) => o.Status && o.OfficeSlotId == officeId);
	}

	public static int GetFreeRooms(int officeId)
	{
		OrgOfficeSlot office = GetOffice(officeId);
		if (office == null)
		{
			return 0;
		}
		return Math.Max(0, office.Rooms - CountOfficeOccupants(officeId));
	}

	public static int GetHouseGarageSlots(House house)
	{
		if (house == null || house.GarageID <= 0)
		{
			return 0;
		}
		if (!GarageManager.Garages.ContainsKey(house.GarageID))
		{
			return 0;
		}
		Garage garage = GarageManager.Garages[house.GarageID];
		if (garage.Type < 0 || garage.Type >= GarageManager.GarageTypes.Count)
		{
			return 0;
		}
		return GarageManager.GarageTypes[garage.Type].MaxCars;
	}

	public static bool IsHouseEligibleForHq(House house)
	{
		if (house == null)
		{
			return false;
		}
		if (house.Type < 0 || house.Type >= HouseManager.HouseTypeList.Count)
		{
			return false;
		}
		HouseType houseType = HouseManager.HouseTypeList[house.Type];
		if (houseType?.CraftPosition == null || houseType?.StoragePosition == null)
		{
			return false;
		}
		return GetHouseGarageSlots(house) >= 4;
	}

	public static string ThemeBackground(string theme)
	{
		if (!(theme == "white"))
		{
			return "#090909";
		}
		return "#f5f5f5";
	}

	public static Color HexToGtaColor(string hex)
	{
		if (string.IsNullOrWhiteSpace(hex))
		{
			return new Color(255, 193, 48);
		}
		hex = hex.Trim().TrimStart('#');
		if (hex.Length < 6)
		{
			return new Color(255, 193, 48);
		}
		try
		{
			int r = Convert.ToInt32(hex.Substring(0, 2), 16);
			int g = Convert.ToInt32(hex.Substring(2, 2), 16);
			int b = Convert.ToInt32(hex.Substring(4, 2), 16);
			return new Color(r, g, b);
		}
		catch
		{
			return new Color(255, 193, 48);
		}
	}
}
