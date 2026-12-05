using System;
using NeptuneEvo.Fractions.Table.Modules;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Table.Models;
using NeptuneEvo.Table.Tasks;

namespace NeptuneEvo.Organizations.FamilyZones;

public static class FamilyCaptureConfig
{
	public const int MaxAttack = 3;

	public const int MaxProtection = 3;

	public const int MinWarGapMinutes = 15;

	public const float Range = 150f;

	public const int MaxComposition = 10;

	public const int ProtectionSeconds = 60;

	public const int LastSurvivorGripIndex = 3;

	public static readonly RankToAccess[] CaptureAccess = new RankToAccess[2]
	{
		RankToAccess.FamilyZone,
		RankToAccess.IsWar
	};

	public static readonly string[] TypeBattle = new string[4] { "Больше убийств", "Больше очков", "Удержание территории", "До последнего выжившего" };

	public static readonly string[] Composition = new string[11]
	{
		"Без ограничений", "1x1", "2x2", "3x3", "4x4", "5x5", "6x6", "7x7", "8x8", "9x9",
		"10x10"
	};

	private static readonly string[] LegacyWeaponsCategory = new string[7] { "Без ограничений", "Ближний бой", "Пистолеты", "Дробовики", "Пистолеты пулеметы", "Штурмовые винтовки", "Снайперские винтовки" };

	public const int ExactWeaponOffset = 16;

	public static string[] WeaponsCategory => GangCaptureWeapons.GetDisplayNames();

	public static bool IsLimitedComposition(int composition)
	{
		if (composition >= 1)
		{
			return composition <= 10;
		}
		return false;
	}

	public static sbyte EncodeWeaponIndex(int index)
	{
		return (sbyte)(16 + GangCaptureWeapons.ClampIndex(index));
	}

	public static int DecodeWeaponIndex(int category)
	{
		return GangCaptureWeapons.ClampIndex((category >= 16) ? (category - 16) : category);
	}

	public static string GetWeaponName(int category)
	{
		if (category < 16)
		{
			return LegacyWeaponsCategory[Math.Clamp(category, 0, LegacyWeaponsCategory.Length - 1)];
		}
		return GangCaptureWeapons.GetDisplayName(DecodeWeaponIndex(category));
	}

	public static int ClampGripType(int index)
	{
		if (index < 0)
		{
			return 0;
		}
		if (index >= TypeBattle.Length)
		{
			return TypeBattle.Length - 1;
		}
		return index;
	}

	public static int ResolveGripType(int gripIndex, int composition)
	{
		if (!IsLimitedComposition(composition))
		{
			return ClampGripType(gripIndex);
		}
		return 3;
	}

	public static int DailyKey(int addDay = 0)
	{
		return NeptuneEvo.Table.Tasks.Repository.GetTime(addDay);
	}

	public static int UsedAttacks(OrganizationData org)
	{
		if (org == null)
		{
			return 0;
		}
		if (!org.AttackingCount.TryGetValue(DailyKey(), out var value))
		{
			return 0;
		}
		return value;
	}

	public static int UsedDefences(OrganizationData org)
	{
		if (org == null)
		{
			return 0;
		}
		if (!org.ProtectingCount.TryGetValue(DailyKey(), out var value))
		{
			return 0;
		}
		return value;
	}

	public static void ApplyDefaultCaptureAccess(OrganizationData organizationData, bool enabled)
	{
		if (organizationData == null)
		{
			return;
		}
		RankToAccess[] captureAccess = CaptureAccess;
		foreach (RankToAccess item in captureAccess)
		{
			if (enabled)
			{
				if (!organizationData.DefaultAccess.Contains(item))
				{
					organizationData.DefaultAccess.Add(item);
				}
			}
			else
			{
				organizationData.DefaultAccess.Remove(item);
			}
		}
	}

	public static void ApplyCaptureAccess(OrganizationData organizationData, bool enabled)
	{
		if (organizationData == null)
		{
			return;
		}
		RankToAccess[] captureAccess = CaptureAccess;
		foreach (RankToAccess item in captureAccess)
		{
			if (enabled)
			{
				if (!organizationData.DefaultAccess.Contains(item))
				{
					organizationData.DefaultAccess.Add(item);
				}
			}
			else
			{
				organizationData.DefaultAccess.Remove(item);
			}
		}
		if (organizationData.Ranks == null)
		{
			return;
		}
		foreach (RankData value in organizationData.Ranks.Values)
		{
			if (value?.Access == null)
			{
				continue;
			}
			captureAccess = CaptureAccess;
			foreach (RankToAccess item2 in captureAccess)
			{
				if (enabled)
				{
					if (!value.Access.Contains(item2))
					{
						value.Access.Add(item2);
					}
				}
				else
				{
					value.Access.Remove(item2);
				}
			}
		}
	}
}
