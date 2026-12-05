using System;

namespace NeptuneEvo.Events;

public static class PvPDamageCalculator
{
	public static bool IsHeadBone(int boneId)
	{
		return PvPWeaponDamageData.GetBoneType(boneId) == PvPBoneType.Head;
	}

	public static int ComputeDamage(int weaponHash, int boneId, float distance, bool attackerInVehicle = false, bool targetInVehicle = false)
	{
		if (!PvPWeaponDamageData.TryGetConfig(weaponHash, out var config))
		{
			return 0;
		}
		float num = config.BaseDamage;
		num *= GetBoneMultiplier(boneId, config.HeadCf);
		if (config.ShotCount > 1)
		{
			num /= (float)config.ShotCount;
		}
		num *= GetDistanceMultiplier(distance);
		if (attackerInVehicle != targetInVehicle)
		{
			num *= 0.5f;
		}
		return Math.Max(0, (int)Math.Round(num, MidpointRounding.AwayFromZero));
	}

	private static float GetBoneMultiplier(int boneId, float headCf)
	{
		PvPBoneType boneType = PvPWeaponDamageData.GetBoneType(boneId);
		PvPDamageBoneMultipliers boneMultipliers = PvPWeaponDamageData.BoneMultipliers;
		switch (boneType)
		{
		case PvPBoneType.Head:
			if (!(headCf > 0f))
			{
				return 1.5f;
			}
			return headCf;
		case PvPBoneType.Leg:
			if (!(boneMultipliers.Leg > 0f))
			{
				return 1f;
			}
			return boneMultipliers.Leg;
		case PvPBoneType.Torso:
			if (!(boneMultipliers.Torso > 0f))
			{
				return 1f;
			}
			return boneMultipliers.Torso;
		case PvPBoneType.Arm:
			if (!(boneMultipliers.Arm > 0f))
			{
				return 1f;
			}
			return boneMultipliers.Arm;
		default:
			return 1f;
		}
	}

	private static float GetDistanceMultiplier(float distance)
	{
		PvPDamageDistanceConfig distance2 = PvPWeaponDamageData.Distance;
		float num = ((distance2 != null && distance2.Min > 0f) ? distance2.Min : 30f);
		float num2 = ((distance2 != null && distance2.Max > 0f) ? distance2.Max : 90f);
		float num3 = ((distance2 != null && distance2.FalloffSpan > 0f) ? distance2.FalloffSpan : 120f);
		if (distance <= num)
		{
			return 1f;
		}
		if (distance >= num2)
		{
			return 0.5f;
		}
		return 1f - (distance - num) / num3;
	}
}
