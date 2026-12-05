using System;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Events;
using NeptuneEvo.Handles;
using NeptuneEvo.Players.Models;

namespace NeptuneEvo.Players;

public static class DamageResistHelper
{
	public static int GetPercent(SessionData sessionData)
	{
		return (sessionData?.DamageResistBuff?.Percent).GetValueOrDefault();
	}

	public static void SplitArmorHealthDamage(PvPBoneType boneType, int damage, int armor, bool isMelee, out int healthDamage, out int armorDamage, int armorPiercing = 0)
	{
		healthDamage = 0;
		armorDamage = 0;
		if (damage <= 0)
		{
			return;
		}
		if (armor <= 0)
		{
			healthDamage = damage;
			return;
		}
		if (isMelee)
		{
			armorDamage = ((armor < damage) ? armor : damage);
			healthDamage = damage - armorDamage;
			return;
		}
		int num;
		int num2;
		switch (boneType)
		{
		case PvPBoneType.Head:
			num = 50;
			num2 = 50;
			break;
		case PvPBoneType.Arm:
			num = 20;
			num2 = 80;
			break;
		case PvPBoneType.Leg:
			num = 40;
			num2 = 60;
			break;
		default:
			num = 0;
			num2 = 100;
			break;
		}
		int num3 = Math.Min(Math.Clamp(armorPiercing, 0, 100), num2);
		num += num3;
		num2 -= num3;
		int num4 = (int)Math.Round((double)(damage * num) / 100.0, MidpointRounding.AwayFromZero);
		int num5 = (int)Math.Round((double)(damage * num2) / 100.0, MidpointRounding.AwayFromZero);
		int num6 = damage - (num4 + num5);
		if (num6 != 0)
		{
			num4 += num6;
		}
		armorDamage = ((num5 < armor) ? num5 : armor);
		healthDamage = num4 + (num5 - armorDamage);
	}

	public static int ApplyToHealthDamage(int healthDamage, int resistPercent)
	{
		if (resistPercent <= 0 || healthDamage <= 0)
		{
			return healthDamage;
		}
		return Math.Max(0, (int)((float)healthDamage * (1f - (float)resistPercent / 100f)));
	}

	public static int ComputeHpDamageDealt(int totalDamage, int armor, int resistPercent, PvPBoneType boneType = PvPBoneType.Unknown, bool isMelee = false, int armorPiercing = 0)
	{
		SplitArmorHealthDamage(boneType, totalDamage, armor, isMelee, out var healthDamage, out var _, armorPiercing);
		return ApplyToHealthDamage(healthDamage, resistPercent);
	}

	public static void ComputeAppliedDamage(int totalDamage, int health, int armor, int resistPercent, PvPBoneType boneType, bool isMelee, out int healthDamage, out int armorDamage, int armorPiercing = 0)
	{
		healthDamage = 0;
		armorDamage = 0;
		if (health > 0 && totalDamage > 0)
		{
			SplitArmorHealthDamage(boneType, totalDamage, Math.Max(0, armor), isMelee, out var healthDamage2, out armorDamage, armorPiercing);
			healthDamage = Math.Min(health, ApplyToHealthDamage(healthDamage2, resistPercent));
		}
	}

	public static int ComputeDisplayedDamage(int totalDamage, int armor, int resistPercent, PvPBoneType boneType = PvPBoneType.Unknown, bool isMelee = false, int armorPiercing = 0)
	{
		if (totalDamage <= 0)
		{
			return 0;
		}
		SplitArmorHealthDamage(boneType, totalDamage, armor, isMelee, out var healthDamage, out var armorDamage, armorPiercing);
		return armorDamage + ApplyToHealthDamage(healthDamage, resistPercent);
	}

	public static void SyncClient(ExtPlayer player, int percent)
	{
		if (!(player == null))
		{
			ClientEvents.client_damageResist_set(player, percent);
		}
	}

	public static void ClearClient(ExtPlayer player)
	{
		SyncClient(player, 0);
	}
}
