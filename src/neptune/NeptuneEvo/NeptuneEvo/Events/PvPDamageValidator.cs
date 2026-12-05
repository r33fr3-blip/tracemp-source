using System;
using System.Collections.Generic;
using GTANetworkAPI;
using NeptuneEvo.Character;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.Handles;
using NeptuneEvo.Inventory.Consumables;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;

namespace NeptuneEvo.Events;

public static class PvPDamageValidator
{
	private sealed class RejectLogState
	{
		public DateTime LastWrite;

		public int Dropped;
	}

	private readonly struct WeightedHitCall(DateTime time, float weight)
	{
		public DateTime Time { get; } = time;

		public float Weight { get; } = weight;
	}

	private const float MaxHitBudgetPerSecond = 40f;

	public const int LastShootMismatchWindowMs = 4000;

	private const float SoftRangeFactor = 1.2f;

	private const float ExtremeRangeFactor = 3f;

	private const float ExtremeAbsoluteDistance = 800f;

	private const int WeaponUnarmedHash = -1569615261;

	private const int FastSlotsCount = 5;

	private const int RejectLogThrottleSeconds = 5;

	private static readonly object HitLock = new object();

	private static readonly Dictionary<int, List<WeightedHitCall>> HitCalls = new Dictionary<int, List<WeightedHitCall>>();

	private static readonly Dictionary<string, RejectLogState> RejectLogStates = new Dictionary<string, RejectLogState>();

	private static readonly object RejectLogLock = new object();

	public static bool TryValidate(ExtPlayer attacker, ExtPlayer target, int clientDamage, string weaponHashStr, int boneId, out int approvedDamage, out uint weaponHash)
	{
		approvedDamage = 0;
		weaponHash = 0u;
		if (attacker == null || target == null || attacker == target)
		{
			return false;
		}
		if (!attacker.IsCharacterData() || !target.IsCharacterData())
		{
			return false;
		}
		if (AirHornItemService.IsAffected(attacker))
		{
			return false;
		}
		if (!WeaponRepository.TryParseWeaponHash(weaponHashStr, out var weaponHash2))
		{
			LogReject(attacker, target, "bad_weapon", clientDamage, weaponHashStr);
			return false;
		}
		weaponHash = (uint)weaponHash2;
		string resolvedVia = "current_weapon";
		if (attacker.CurrentWeapon != (WeaponHash)weaponHash && !TryResolveWeaponMismatch(attacker, weaponHash2, out resolvedVia))
		{
			LogReject(attacker, target, "weapon_mismatch", clientDamage, weaponHashStr, 0f, 0f, 1, "none");
			return false;
		}
		if (attacker.Dimension != target.Dimension)
		{
			LogReject(attacker, target, "dimension_mismatch", clientDamage, weaponHashStr);
			return false;
		}
		float num = attacker.Position.DistanceTo(target.Position);
		float maxRange = PvPWeaponDamageData.GetMaxRange(weaponHash2);
		float num2 = maxRange * 1.2f;
		float distance = num;
		if (num > 800f || num > maxRange * 3f)
		{
			LogReject(attacker, target, $"distance_extreme={num:F1}>{maxRange:F1}", clientDamage, weaponHashStr, 0f, 0f, 1, resolvedVia);
			return false;
		}
		if (num > num2)
		{
			LogReject(attacker, target, $"distance={num:F1}>{maxRange:F1}", clientDamage, weaponHashStr, 0f, 0f, 1, resolvedVia);
			return false;
		}
		if (num > maxRange)
		{
			distance = maxRange;
		}
		float hitWeight = PvPWeaponDamageData.GetHitWeight(weaponHash2);
		int shotCount = PvPWeaponDamageData.GetShotCount(weaponHash2);
		if (!TryConsumeRateLimit(attacker.Value, hitWeight, out var budgetLeft))
		{
			LogReject(attacker, target, "rate_limit", clientDamage, weaponHashStr, hitWeight, budgetLeft, shotCount, resolvedVia);
			return false;
		}
		bool isHead = PvPDamageCalculator.IsHeadBone(boneId);
		int num3 = PvPDamageCalculator.ComputeDamage(weaponHash2, boneId, distance, attacker.IsInVehicle, target.IsInVehicle);
		if (weaponHash == 911657153 || weaponHash == 3670016037u)
		{
			approvedDamage = 0;
			return true;
		}
		if (num3 <= 0)
		{
			LogReject(attacker, target, "server_damage_zero", clientDamage, weaponHashStr, hitWeight, budgetLeft, shotCount, resolvedVia);
			return false;
		}
		int damageCap = PvPWeaponDamageData.GetDamageCap(weaponHash2, isHead);
		approvedDamage = Math.Min(num3, Math.Max(damageCap, 1));
		return true;
	}

	public static bool TryValidateShield(ExtPlayer attacker, GTANetworkAPI.Object target, int weaponHash, out int damage)
	{
		damage = 0;
		if (!attacker.IsCharacterData() || AirHornItemService.IsAffected(attacker) || !target.Exists || attacker.Dimension != target.Dimension || weaponHash == -1569615261 || weaponHash == 911657153 || weaponHash == -624951259 || !PvPWeaponDamageData.TryGetConfig(weaponHash, out var config) || (attacker.CurrentWeapon != (WeaponHash)weaponHash && !TryResolveWeaponMismatch(attacker, weaponHash, out string _)))
		{
			return false;
		}
		float num = attacker.Position.DistanceTo(target.Position);
		if (num > PvPWeaponDamageData.GetMaxRange(weaponHash) || num > 350f || !TryConsumeRateLimit(attacker.Value, PvPWeaponDamageData.GetHitWeight(weaponHash), out var _))
		{
			return false;
		}
		damage = PvPDamageCalculator.ComputeDamage(weaponHash, 0, num) * ((!config.IsMelee) ? 1 : 3);
		return damage > 0;
	}

	internal static bool TryValidatePed(ExtPlayer attacker, Ped target, out int damage)
	{
		damage = 0;
		int currentWeapon = (int)attacker.CurrentWeapon;
		if (attacker.IsCharacterData() && !AirHornItemService.IsAffected(attacker) && target.Exists && attacker.Dimension == target.Dimension && currentWeapon != -1569615261 && currentWeapon != 911657153 && currentWeapon != -624951259 && PvPWeaponDamageData.TryGetConfig(currentWeapon, out var config) && !config.IsPet)
		{
			ItemStruct itemStruct = attacker.GetSessionData()?.ActiveWeap;
			if (itemStruct != null && itemStruct.Index >= 0 && itemStruct.Item != null)
			{
				InventoryItemData itemData = NeptuneEvo.Chars.Repository.GetItemData(attacker, "fastSlots", itemStruct.Index);
				if (itemData != null && WeaponRepository.GetHash(itemData.ItemId.ToString()) == (WeaponRepository.Hash)currentWeapon && (!GreenZoneGeometry.TryGetZoneAt(attacker.Position, out var zoneId) || !SafeZones.IsSafeZoneProtectionActive(zoneId)))
				{
					float num = attacker.Position.DistanceTo(target.Position);
					if (num > Math.Min(80f, PvPWeaponDamageData.GetMaxRange(currentWeapon)) || !TryConsumeRateLimit(attacker.Value, PvPWeaponDamageData.GetHitWeight(currentWeapon), out var _))
					{
						return false;
					}
					damage = PvPWeaponDamageData.ComputePetDamage(currentWeapon, 0, num);
					return damage > 0;
				}
			}
		}
		return false;
	}

	private static bool TryResolveWeaponMismatch(ExtPlayer attacker, int parsedHash, out string resolvedVia)
	{
		resolvedVia = "none";
		try
		{
			SessionData sessionData = attacker.GetSessionData();
			if (sessionData == null)
			{
				return false;
			}
			if (parsedHash == -1569615261 && (sessionData.ActiveWeap?.Item == null || sessionData.ActiveWeap.Index == -1))
			{
				resolvedVia = "unarmed_empty_hands";
				return true;
			}
			ItemStruct activeWeap = sessionData.ActiveWeap;
			if (activeWeap?.Item != null && activeWeap.Index != -1)
			{
				InventoryItemData itemData = NeptuneEvo.Chars.Repository.GetItemData(attacker, "fastSlots", activeWeap.Index);
				if (itemData != null && WeaponRepository.GetHash(itemData.ItemId.ToString()) == (WeaponRepository.Hash)parsedHash)
				{
					resolvedVia = "active_weap";
					return true;
				}
			}
			if (TryResolveFromFastSlots(attacker, parsedHash))
			{
				resolvedVia = "fast_slots";
				return true;
			}
			if ((DateTime.Now - sessionData.LastShootTime).TotalMilliseconds <= 4000.0 && parsedHash == sessionData.LastShotWeaponHash && PvPWeaponDamageData.TryGetConfig(parsedHash, out var _))
			{
				resolvedVia = "last_shoot_time";
				return true;
			}
		}
		catch
		{
		}
		return false;
	}

	private static bool TryResolveFromFastSlots(ExtPlayer attacker, int parsedHash)
	{
		for (int i = 0; i < 5; i++)
		{
			InventoryItemData itemData = NeptuneEvo.Chars.Repository.GetItemData(attacker, "fastSlots", i);
			if (itemData != null && WeaponRepository.GetHash(itemData.ItemId.ToString()) == (WeaponRepository.Hash)parsedHash)
			{
				return true;
			}
		}
		return false;
	}

	private static bool ShouldLogRejectReason(string reason)
	{
		if (string.IsNullOrEmpty(reason))
		{
			return false;
		}
		if (reason.StartsWith("distance=", StringComparison.Ordinal) || reason.StartsWith("distance_extreme=", StringComparison.Ordinal))
		{
			return true;
		}
		switch (reason)
		{
		case "bad_weapon":
		case "weapon_mismatch":
		case "dimension_mismatch":
		case "rate_limit":
		case "server_damage_zero":
			return true;
		default:
			return false;
		}
	}

	private static bool TryConsumeRateLimit(int playerId, float hitWeight, out float budgetLeft)
	{
		DateTime now = DateTime.Now;
		DateTime cutoff = now.AddSeconds(-1.0);
		float num = ((hitWeight > 0f) ? hitWeight : 1f);
		lock (HitLock)
		{
			if (!HitCalls.TryGetValue(playerId, out List<WeightedHitCall> value))
			{
				value = new List<WeightedHitCall>();
				HitCalls[playerId] = value;
			}
			value.RemoveAll((WeightedHitCall t) => t.Time < cutoff);
			float num2 = 0f;
			foreach (WeightedHitCall item in value)
			{
				num2 += item.Weight;
			}
			budgetLeft = Math.Max(0f, 40f - num2);
			if (num2 + num > 40f)
			{
				if (value.Count == 0)
				{
					HitCalls.Remove(playerId);
				}
				return false;
			}
			value.Add(new WeightedHitCall(now, num));
			budgetLeft = Math.Max(0f, 40f - num2 - num);
			return true;
		}
	}

	public static void ClearPlayerHits(int playerId)
	{
		if (playerId < 0)
		{
			return;
		}
		lock (HitLock)
		{
			HitCalls.Remove(playerId);
		}
		string value = $"{playerId}|";
		lock (RejectLogLock)
		{
			List<string> list = new List<string>();
			foreach (string key in RejectLogStates.Keys)
			{
				if (key != null && key.StartsWith(value, StringComparison.Ordinal))
				{
					list.Add(key);
				}
			}
			foreach (string item in list)
			{
				RejectLogStates.Remove(item);
			}
		}
	}

	private static void LogReject(ExtPlayer attacker, ExtPlayer target, string reason, int damage, string weapon, float hitWeight = 0f, float budgetLeft = 0f, int shotCount = 1, string? resolvedVia = null)
	{
		try
		{
			if (!ShouldLogRejectReason(reason))
			{
				return;
			}
			string arg = reason;
			int num = reason.IndexOf('=');
			if (num > 0)
			{
				arg = reason.Substring(0, num);
			}
			string key = $"{attacker?.Value ?? (-1)}|{arg}";
			DateTime now = DateTime.Now;
			int dropped;
			lock (RejectLogLock)
			{
				if (!RejectLogStates.TryGetValue(key, out RejectLogState value))
				{
					value = new RejectLogState();
					RejectLogStates[key] = value;
				}
				if ((now - value.LastWrite).TotalSeconds < 5.0)
				{
					value.Dropped++;
					return;
				}
				dropped = value.Dropped;
				value.Dropped = 0;
				value.LastWrite = now;
			}
			string text = ((dropped > 0) ? $" dropped={dropped}" : string.Empty);
			string line = string.Format("{0:yyyy-MM-dd HH:mm:ss} {1}[{2}] -> {3}[{4}] reason={5} dmg={6} wep={7} weight={8:F3} budgetLeft={9:F3} shotCount={10} resolvedVia={11}{12}", now, attacker?.Name, attacker?.Value, target?.Name, target?.Value, reason, damage, weapon, hitWeight, budgetLeft, shotCount, resolvedVia ?? "current_weapon", text);
			AsyncEventLog.Enqueue("PvPDamageReject.txt", line);
		}
		catch
		{
		}
	}
}
