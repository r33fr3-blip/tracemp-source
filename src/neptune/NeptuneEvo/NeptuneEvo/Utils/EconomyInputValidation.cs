using System;
using System.Collections.Generic;
using NeptuneEvo.Core;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;

namespace NeptuneEvo.Utils;

public static class EconomyInputValidation
{
	public const int MaxLobbyPrice = 10000000;

	public const int MaxSellAmount = 100000;

	public const int MaxInventoryStackCount = 10000;

	public const int MaxOtherInventorySlots = 10000;

	public const int MaxTradeMoney = 100000000;

	public const long MaxTransactionAmount = 100000000000L;

	public const int MaxAmmoPurchase = 5000;

	public const int MaxPetrolLiters = 200;

	public const int MaxHackLockHealthDelta = 25;

	private static readonly HashSet<string> AllowedInventoryLocations = new HashSet<string>(StringComparer.Ordinal) { "inventory", "fastSlots", "accessories", "backpack", "other", "trade", "with_trade", "vehicle" };

	public static bool IsPositiveAmount(int amount, int max = int.MaxValue)
	{
		if (amount >= 1)
		{
			return amount <= max;
		}
		return false;
	}

	public static bool IsPositiveAmount(long amount, long max = long.MaxValue)
	{
		if (amount >= 1)
		{
			return amount <= max;
		}
		return false;
	}

	public static bool IsValidIndex(int index, int count)
	{
		if (index >= 0)
		{
			return index < count;
		}
		return false;
	}

	public static bool IsAllowedInventoryLocation(string location)
	{
		if (!string.IsNullOrEmpty(location))
		{
			return AllowedInventoryLocations.Contains(location);
		}
		return false;
	}

	public static bool TryValidateInventorySlot(ExtPlayer player, string location, int slotId, int maxSlots = 100)
	{
		if (IsAllowedInventoryLocation(location))
		{
			return IsValidIndex(slotId, maxSlots);
		}
		return false;
	}

	public static int ApplyHackLockHealthDelta(int currentHealth, int clientHealth)
	{
		if (currentHealth <= 0)
		{
			return 0;
		}
		if (clientHealth <= 0)
		{
			return Math.Max(0, currentHealth - 25);
		}
		if (clientHealth > currentHealth)
		{
			return currentHealth;
		}
		if (currentHealth - clientHealth > 25)
		{
			return Math.Max(0, currentHealth - 25);
		}
		return Math.Max(0, clientHealth);
	}

	public static int ApplyHackLockElapsedDamage(int currentHealth, int elapsedSeconds)
	{
		if (currentHealth <= 0)
		{
			return 0;
		}
		if (elapsedSeconds < 0)
		{
			elapsedSeconds = 0;
		}
		int num = Math.Min(elapsedSeconds, Math.Min(25, currentHealth));
		return Math.Max(0, currentHealth - num);
	}

	public static bool IsChopHitCooldownReady(DateTime now, DateTime cooldownUntil)
	{
		return cooldownUntil <= now;
	}

	public static bool IsChopSessionMinTimeMet(DateTime now, DateTime sessionStart, int requiredClicks, int cooldownMs)
	{
		return (now - sessionStart).TotalMilliseconds >= (double)requiredClicks * (double)cooldownMs;
	}

	public static bool IsValidCarroomVehicle(SessionData sessionData, string vName)
	{
		if (sessionData != null && sessionData.CarroomAllowedVehicles != null && sessionData.CarroomAllowedVehicles.Contains(vName))
		{
			return BusinessManager.VehInfosData.ContainsKey(vName);
		}
		return false;
	}

	public static bool TryValidateCarroomSession(ExtPlayer player, string vName)
	{
		SessionData sessionData = player?.GetSessionData();
		if (sessionData == null || !sessionData.CarroomSessionOpen)
		{
			return false;
		}
		if (!IsValidCarroomVehicle(sessionData, vName))
		{
			return false;
		}
		return BusinessManager.GetVehInfoData(vName) != null;
	}

	public static void ClearCarroomSession(SessionData sessionData)
	{
		if (sessionData != null)
		{
			sessionData.CarroomSessionOpen = false;
			sessionData.CarroomAllowedVehicles?.Clear();
			sessionData.CarroomAllowedVehicles = null;
		}
	}
}
