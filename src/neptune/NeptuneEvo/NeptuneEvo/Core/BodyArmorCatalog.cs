using System;
using System.Collections.Generic;
using Localization;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Fractions.Table.Modules;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using Redage.SDK;

namespace NeptuneEvo.Core;

public static class BodyArmorCatalog
{
	public const int LightArmorMax = 50;

	public const int HeavyArmorMax = 100;

	public const int SuperHeavyArmorMax = 150;

	public const int ArmorPlateRestore = 50;

	public static IReadOnlyList<ItemId> AllIds { get; } = new ItemId[6]
	{
		ItemId.BodyArmor,
		ItemId.BodyArmorLightCriminal,
		ItemId.BodyArmorLightService,
		ItemId.BodyArmorHeavyCriminal,
		ItemId.BodyArmorHeavyService,
		ItemId.BodyArmorSuperHeavy
	};

	public static bool IsBodyArmor(ItemId id)
	{
		if (id != ItemId.BodyArmor && id != ItemId.BodyArmorLightCriminal && id != ItemId.BodyArmorLightService && id != ItemId.BodyArmorHeavyCriminal && id != ItemId.BodyArmorHeavyService)
		{
			return id == ItemId.BodyArmorSuperHeavy;
		}
		return true;
	}

	public static bool TryAllowEquipBodyArmor(ExtPlayer player, bool notify = true)
	{
		if (player == null)
		{
			return false;
		}
		if (player.IsInVehicle)
		{
			if (notify)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantNadetBronikInVeh), 3000);
			}
			return false;
		}
		if (!GangCaptureRules.CanEquipArmor(player))
		{
			if (notify)
			{
				GangCaptureRules.NotifyArmorBlocked(player);
			}
			return false;
		}
		return true;
	}

	public static int GetMaxArmor(ItemId id)
	{
		return id switch
		{
			ItemId.BodyArmorLightCriminal => 50, 
			ItemId.BodyArmorLightService => 50, 
			ItemId.BodyArmorHeavyCriminal => 100, 
			ItemId.BodyArmorHeavyService => 100, 
			ItemId.BodyArmorSuperHeavy => 150, 
			ItemId.BodyArmor => 50, 
			_ => 100, 
		};
	}

	public static bool ForbiddenOnCapture(ItemId id)
	{
		return IsHeavyArmor(id);
	}

	public static bool DropsOnDeathOrLogout(ItemId id)
	{
		return false;
	}

	public static int ResolveSyncArmorHp(ExtPlayer player, ItemId id, int armor)
	{
		if (id == ItemId.BodyArmorSuperHeavy)
		{
			SessionData? sessionData = player.GetSessionData();
			if (sessionData != null && sessionData.ArmorHealth >= 0)
			{
				return player.GetSessionData().ArmorHealth;
			}
		}
		return armor;
	}

	public static int ResolveAppliedArmorHp(ExtPlayer player, InventoryItemData item, int armor)
	{
		SessionData sessionData = player.GetSessionData();
		if (item.ItemId != ItemId.BodyArmorSuperHeavy || sessionData?.ArmorItemSqlId != item.SqlId || sessionData.ArmorHealth < 0)
		{
			return armor;
		}
		return Math.Min(armor, sessionData.ArmorHealth);
	}

	public static bool IsLightArmor(ItemId id)
	{
		if (id != ItemId.BodyArmorLightCriminal && id != ItemId.BodyArmorLightService)
		{
			return id == ItemId.BodyArmor;
		}
		return true;
	}

	public static bool IsHeavyArmor(ItemId id)
	{
		if (id != ItemId.BodyArmorHeavyCriminal && id != ItemId.BodyArmorHeavyService)
		{
			return id == ItemId.BodyArmorSuperHeavy;
		}
		return true;
	}

	public static int CraftMatsCost(ItemId id)
	{
		return id switch
		{
			ItemId.BodyArmorLightCriminal => 15, 
			ItemId.BodyArmorLightService => 15, 
			ItemId.BodyArmorHeavyCriminal => 30, 
			ItemId.BodyArmorHeavyService => 30, 
			_ => 15, 
		};
	}

	public static bool FractionCanCraftLightService(int fractionId)
	{
		if (fractionId != 7 && fractionId != 8 && fractionId != 18 && fractionId != 14 && fractionId != 6 && fractionId != 15)
		{
			return fractionId == 9;
		}
		return true;
	}

	public static bool FractionCanCraftHeavyService(int fractionId)
	{
		if (fractionId != 7 && fractionId != 18 && fractionId != 14 && fractionId != 6)
		{
			return fractionId == 9;
		}
		return true;
	}

	public static bool FractionIsGangLightCraft(int fractionId)
	{
		if (fractionId != 2 && fractionId != 3 && fractionId != 5 && fractionId != 1)
		{
			return fractionId == 4;
		}
		return true;
	}

	public static ItemId ResolveLegacy(ItemId id)
	{
		if (id != ItemId.BodyArmor)
		{
			return id;
		}
		return ItemId.BodyArmorLightCriminal;
	}

	public static (ItemId Id, int MaxHp) ResolveWarehouseArmor(ItemId storedId, int requestedHp)
	{
		requestedHp = Math.Clamp(requestedHp, 1, 100);
		if (storedId == ItemId.BodyArmor)
		{
			if (requestedHp <= 50)
			{
				return (Id: ItemId.BodyArmorLightCriminal, MaxHp: 50);
			}
			return (Id: ItemId.BodyArmorHeavyCriminal, MaxHp: 100);
		}
		return (Id: storedId, MaxHp: GetMaxArmor(storedId));
	}
}
