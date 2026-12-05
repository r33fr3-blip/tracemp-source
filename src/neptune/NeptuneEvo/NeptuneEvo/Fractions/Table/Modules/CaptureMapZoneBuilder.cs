using System;
using System.Collections.Generic;
using System.Linq;
using GTANetworkAPI;
using NeptuneEvo.Organizations;
using NeptuneEvo.Organizations.FamilyZones;
using NeptuneEvo.Organizations.FamilyZones.Models;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.World.War;
using NeptuneEvo.World.War.Models;

namespace NeptuneEvo.Fractions.Table.Modules;

public static class CaptureMapZoneBuilder
{
	private static readonly string[] GangGridLayoutLeft = new string[43]
	{
		"empty", "empty", "empty", "square", "square", "square", "square", "square", "square", "square",
		"square", "square", "square", "square", "square", "square", "square", "square", "square", "square",
		"square", "square", "square", "square", "square", "square", "square", "square", "square", "square",
		"square", "square", "square", "square", "square", "square", "square", "square", "square", "square",
		"square", "square", "square"
	};

	private static readonly string[] GangGridLayoutRight = new string[44]
	{
		"square", "square", "square", "square", "empty", "empty", "empty", "square", "square", "square",
		"square", "empty", "empty", "empty", "square", "square", "square", "square", "empty", "empty",
		"empty", "square", "square", "square", "square", "empty", "empty", "empty", "square", "square",
		"square", "square", "empty", "empty", "empty", "square", "square", "square", "square", "empty",
		"empty", "empty", "square", "square"
	};

	public static List<object> BuildFamilyZones(int? highlightOrgId = null)
	{
		List<object> list = new List<object>();
		foreach (FamilyZoneData item in NeptuneEvo.Organizations.FamilyZones.Repository.FamilyZones.Values.ToList())
		{
			list.Add(BuildFamilyZoneRow(item));
		}
		return list;
	}

	public static List<string> BuildTopNames(int highlightOrgId, Dictionary<int, int>? zonesTop = null)
	{
		if (zonesTop == null)
		{
			zonesTop = new Dictionary<int, int>();
			foreach (FamilyZoneData value in NeptuneEvo.Organizations.FamilyZones.Repository.FamilyZones.Values)
			{
				if (value.OrganizationId > 0)
				{
					if (!zonesTop.ContainsKey(value.OrganizationId))
					{
						zonesTop[value.OrganizationId] = 1;
					}
					else
					{
						zonesTop[value.OrganizationId]++;
					}
				}
			}
		}
		return zonesTop.OrderByDescending((KeyValuePair<int, int> z) => z.Value).Take(4).Select((KeyValuePair<int, int> z, int i) =>
		{
			OrganizationData organizationData = NeptuneEvo.Organizations.Manager.GetOrganizationData(z.Key);
			string text = ((highlightOrgId > 0 && z.Key == highlightOrgId) ? " (вы)" : "");
			return (organizationData == null) ? $"{i + 1}. -" : $"{i + 1}. {organizationData.Name} ({z.Value} зон){text}";
		})
			.ToList();
	}

	private static object BuildFamilyZoneRow(FamilyZoneData familyZone)
	{
		OrganizationData organizationData = ((familyZone.OrganizationId > 0) ? NeptuneEvo.Organizations.Manager.GetOrganizationData(familyZone.OrganizationId) : null);
		object color = null;
		string owner = "-";
		int ownerId = 0;
		string logoUrl = "";
		if (organizationData != null)
		{
			owner = organizationData.Name ?? "-";
			ownerId = familyZone.OrganizationId;
			logoUrl = organizationData.LogoUrl ?? "";
			color = ResolveFamilyMapColor(organizationData);
		}
		object isWar = null;
		object attackingColor = null;
		object protectingColor = null;
		WarData warData = NeptuneEvo.World.War.Repository.Wars.Values.FirstOrDefault((WarData w) => w.Type == WarType.OrgWarZone && w.ObjectId == familyZone.Id);
		if (warData != null)
		{
			isWar = (byte)warData.Status + 1;
			attackingColor = ResolveFamilyMapColor(NeptuneEvo.Organizations.Manager.GetOrganizationData(warData.AttackingId));
			protectingColor = ResolveFamilyMapColor(NeptuneEvo.Organizations.Manager.GetOrganizationData(warData.ProtectingId));
		}
		return new
		{
			id = familyZone.Id,
			owner = owner,
			ownerId = ownerId,
			color = color,
			logoUrl = logoUrl,
			isWar = isWar,
			attackingColor = attackingColor,
			protectingColor = protectingColor
		};
	}

	private static int[]? ResolveFamilyMapColor(OrganizationData? organizationData)
	{
		if (organizationData == null)
		{
			return null;
		}
		int[] array = TryParseHexRgb(organizationData.ColorSchema?.MainColor);
		if (array != null)
		{
			return array;
		}
		return new int[3]
		{
			organizationData.Color.Red,
			organizationData.Color.Green,
			organizationData.Color.Blue
		};
	}

	private static int[]? TryParseHexRgb(string? hex)
	{
		if (string.IsNullOrWhiteSpace(hex))
		{
			return null;
		}
		hex = hex.Trim().TrimStart('#');
		if (hex.Length != 6)
		{
			return null;
		}
		try
		{
			return new int[3]
			{
				Convert.ToInt32(hex.Substring(0, 2), 16),
				Convert.ToInt32(hex.Substring(2, 2), 16),
				Convert.ToInt32(hex.Substring(4, 2), 16)
			};
		}
		catch
		{
			return null;
		}
	}

	public static object BuildZoneControl(int orgId)
	{
		List<int> list = (from w in NeptuneEvo.World.War.Repository.Wars.Values
			where w.Type == WarType.OrgWarZone
			where w.AttackingId == orgId || w.ProtectingId == orgId
			select w).Select((Func<WarData, int>)((WarData w) => w.ObjectId)).Distinct().ToList();
		return new
		{
			warZoneIds = list,
			flashZoneIds = list,
			highlightedZoneId = (int?)null
		};
	}

	public static Dictionary<int, object> BuildZonesData()
	{
		Dictionary<int, object> dictionary = new Dictionary<int, object>();
		foreach (FamilyZoneData value in NeptuneEvo.Organizations.FamilyZones.Repository.FamilyZones.Values)
		{
			dictionary[value.Id] = new
			{
				id = value.Id,
				name = value.Name,
				x = value.Position.X,
				y = value.Position.Y,
				organizationId = value.OrganizationId
			};
		}
		return dictionary;
	}

	public static object BuildGangGridLayout()
	{
		return new
		{
			left = GangGridLayoutLeft,
			right = GangGridLayoutRight
		};
	}

	public static Dictionary<int, object> BuildGangZonesData()
	{
		Dictionary<int, object> dictionary = new Dictionary<int, object>();
		Vector3[] gangZones = GangsCapture.gangZones;
		for (int i = 0; i < gangZones.Length; i++)
		{
			dictionary[i] = new
			{
				id = i,
				x = gangZones[i].X,
				y = gangZones[i].Y
			};
		}
		return dictionary;
	}
}
