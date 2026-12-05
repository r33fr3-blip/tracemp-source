using System;
using NeptuneEvo.Organizations.Models;

namespace NeptuneEvo.Organizations;

public static class OrganizationProgress
{
	public const int DefaultMaxMembers = 20;

	public const int MaxMemberSlotsLevel = 8;

	public const int MaxOrgLevel = 100;

	public static readonly int[] MemberSlotBonuses = new int[8] { 20, 20, 20, 20, 50, 50, 100, 100 };

	public static readonly long[] MemberSlotPrices = new long[8] { 250000000L, 250000000L, 250000000L, 250000000L, 500000000L, 500000000L, 1000000000L, 1000000000L };

	public static int NeedExpForLevel(int level)
	{
		if (level < 1)
		{
			level = 1;
		}
		return 500 * level;
	}

	public static int MaxMembersForSlotsLevel(int level)
	{
		if (level < 0)
		{
			level = 0;
		}
		if (level > 8)
		{
			level = 8;
		}
		int num = 20;
		for (int i = 0; i < level; i++)
		{
			num += MemberSlotBonuses[i];
		}
		return num;
	}

	public static int MinSlotsLevelForCapacity(int capacity)
	{
		for (int i = 0; i <= 8; i++)
		{
			if (MaxMembersForSlotsLevel(i) >= capacity)
			{
				return i;
			}
		}
		return 8;
	}

	public static bool TryGetSlotUpgrade(int level, out int bonus, out long price)
	{
		bonus = 0;
		price = 0L;
		if (level < 1 || level > 8)
		{
			return false;
		}
		bonus = MemberSlotBonuses[level - 1];
		price = MemberSlotPrices[level - 1];
		return true;
	}

	public static void RecalcMaxMembers(OrganizationData org)
	{
		if (org != null)
		{
			if (org.MemberSlotsLevel < 0)
			{
				org.MemberSlotsLevel = 0;
			}
			if (org.MemberSlotsLevel > 8)
			{
				org.MemberSlotsLevel = 8;
			}
			org.MaxMembers = MaxMembersForSlotsLevel(org.MemberSlotsLevel);
		}
	}

	public static void EnsureDefaults(OrganizationData org)
	{
		if (org != null)
		{
			if (org.OrgLevel < 1)
			{
				org.OrgLevel = Math.Max(1, org.OfficeUpgrade + 1);
			}
			if (org.MemberSlotsLevel < 0)
			{
				org.MemberSlotsLevel = 0;
			}
			if (org.MemberSlotsLevel > 8)
			{
				org.MemberSlotsLevel = 8;
			}
			if (org.MaxMembers < 1)
			{
				RecalcMaxMembers(org);
			}
			if (org.OrgExp < 0)
			{
				org.OrgExp = 0;
			}
		}
	}

	public static void OnOfficeUpgraded(OrganizationData org)
	{
		if (org != null)
		{
			int num = org.OfficeUpgrade + 1;
			if (org.OrgLevel < num)
			{
				org.OrgLevel = num;
				org.OrgExp = 0;
			}
			org.SaveProgress();
		}
	}

	public static void AddExp(OrganizationData org, int amount)
	{
		if (org == null || amount <= 0)
		{
			return;
		}
		EnsureDefaults(org);
		org.OrgExp += amount;
		while (org.OrgLevel < 100)
		{
			int num = NeedExpForLevel(org.OrgLevel);
			if (org.OrgExp < num)
			{
				break;
			}
			org.OrgExp -= num;
			org.OrgLevel++;
		}
		if (org.OrgLevel >= 100)
		{
			org.OrgLevel = 100;
			org.OrgExp = 0;
		}
		org.SaveProgress();
	}

	public static void AddReputation(OrganizationData org, int delta)
	{
		if (org != null && delta != 0)
		{
			org.Reputation = Math.Clamp(org.Reputation + delta, -100000, 100000);
			org.SaveProgress();
		}
	}
}
