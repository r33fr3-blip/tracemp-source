using System.Collections.Generic;
using System.Threading;
using Localization;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using Redage.SDK;

namespace NeptuneEvo.Chars;

public static class WorkToolHandLogic
{
	private static readonly HashSet<ItemId> HandPropItems = new HashSet<ItemId>
	{
		ItemId.Rose,
		ItemId.Bear,
		ItemId.Barbell,
		ItemId.Binoculars,
		ItemId.Umbrella,
		ItemId.Microphone,
		ItemId.Guitar,
		ItemId.WorkAxe,
		ItemId.Pickaxe1,
		ItemId.Pickaxe2,
		ItemId.Pickaxe3,
		ItemId.Camera,
		ItemId.VehicleNumber,
		ItemId.NeonStick,
		ItemId.GlowStick,
		ItemId.PoliceDrone,
		ItemId.ScannerDrone,
		ItemId.KamikazeDrone
	};

	private static readonly HashSet<ItemId> WorkToolItems = new HashSet<ItemId>
	{
		ItemId.WorkAxe,
		ItemId.Pickaxe1,
		ItemId.Pickaxe2,
		ItemId.Pickaxe3
	};

	private static readonly uint[] HandPropAttachments = new uint[17]
	{
		Attachments.AttachmentsName.Rose,
		Attachments.AttachmentsName.Barbell,
		Attachments.AttachmentsName.Binoculars,
		Attachments.AttachmentsName.Umbrella,
		Attachments.AttachmentsName.News_mic,
		Attachments.AttachmentsName.Guitar,
		Attachments.AttachmentsName.WorkAxeProp,
		Attachments.AttachmentsName.Pickaxe,
		Attachments.AttachmentsName.News_camera,
		Attachments.AttachmentsName.VehicleNumber,
		Attachments.AttachmentsName.Neonstick,
		Attachments.AttachmentsName.Glowstick,
		Attachments.AttachmentsName.PoliceDrone,
		Attachments.AttachmentsName.ScannerDrone,
		Attachments.AttachmentsName.KamikazeDrone,
		Attachments.AttachmentsName.Teddy,
		Attachments.AttachmentsName.Tablet
	};

	private static readonly uint[] ConsumableAttachments = new uint[32]
	{
		Attachments.AttachmentsName.Beer,
		Attachments.AttachmentsName.Vodka,
		Attachments.AttachmentsName.Stzopen,
		Attachments.AttachmentsName.Cava,
		Attachments.AttachmentsName.Cognac,
		Attachments.AttachmentsName.Wine,
		Attachments.AttachmentsName.Moonshine,
		Attachments.AttachmentsName.Viski,
		Attachments.AttachmentsName.Tequila,
		Attachments.AttachmentsName.Burger,
		Attachments.AttachmentsName.HotDog,
		Attachments.AttachmentsName.Pizza,
		Attachments.AttachmentsName.Sandwich,
		Attachments.AttachmentsName.Crisps,
		Attachments.AttachmentsName.CoffeeCup,
		Attachments.AttachmentsName.Milk,
		Attachments.AttachmentsName.Meteorite,
		Attachments.AttachmentsName.EgoChaser,
		Attachments.AttachmentsName.Donuts,
		Attachments.AttachmentsName.Pancakes,
		Attachments.AttachmentsName.Milkshake,
		Attachments.AttachmentsName.PitStopToast,
		Attachments.AttachmentsName.Shawarma,
		Attachments.AttachmentsName.Joint,
		Attachments.AttachmentsName.eCola,
		Attachments.AttachmentsName.Sprunk,
		Attachments.AttachmentsName.Vape,
		Attachments.AttachmentsName.Bong,
		Attachments.AttachmentsName.HealthKit,
		Attachments.AttachmentsName.Jad,
		Attachments.AttachmentsName.Cocaine,
		Attachments.AttachmentsName.HairClipper
	};

	public static bool IsHandPropItem(ItemId itemId)
	{
		return HandPropItems.Contains(itemId);
	}

	public static bool IsHandsBusy(ExtPlayer player)
	{
		if (player == null)
		{
			return false;
		}
		if (HasAnyAttachment(player, ConsumableAttachments))
		{
			return true;
		}
		if (HasAnyAttachment(player, HandPropAttachments))
		{
			return true;
		}
		return HasBusyUpperBodyAnim(player);
	}

	public static bool ShouldBlockNewHandEquip(ExtPlayer player, ItemId itemId, bool? forceEquip = null)
	{
		if (player == null || !IsHandPropItem(itemId))
		{
			return false;
		}
		if (forceEquip == false)
		{
			return false;
		}
		if (IsHandPropEquipped(player, itemId) && forceEquip != true)
		{
			return false;
		}
		if (WorkToolItems.Contains(itemId) && HasAnyWorkTool(player))
		{
			return false;
		}
		return IsHandsBusy(player);
	}

	public static bool ShouldBlockConsumableUse(ExtPlayer player)
	{
		return IsHandsBusy(player);
	}

	public static void NotifyHandsBusy(ExtPlayer player)
	{
		Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantDoThisNow), 3000);
	}

	public static bool IsBlockedEquipInVehicle(ItemId itemId)
	{
		if (IsHandPropItem(itemId))
		{
			return true;
		}
		if (!Repository.ItemsInfo.TryGetValue(itemId, out ItemsInfo value))
		{
			return false;
		}
		return value.functionType == newItemType.MeleeWeapons;
	}

	public static bool ShouldBlockHandPropEquipInVehicle(ExtPlayer player, ItemId itemId, bool? forceEquip)
	{
		if (player == null || !player.IsInVehicle || !IsHandPropItem(itemId))
		{
			return false;
		}
		if (forceEquip == false)
		{
			return false;
		}
		if (forceEquip == true)
		{
			return true;
		}
		return !IsHandPropEquipped(player, itemId);
	}

	public static void NotifyCantEquipInVehicle(ExtPlayer player)
	{
		Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantDoWeaponOnVeh), 3000);
	}

	public static bool IsHandPropEquipped(ExtPlayer player, ItemId itemId)
	{
		switch (itemId)
		{
		case ItemId.Rose:
			return Attachments.HasAttachment(player, Attachments.AttachmentsName.Rose);
		case ItemId.Bear:
			return Attachments.HasAttachment(player, Attachments.AttachmentsName.Teddy);
		case ItemId.Barbell:
			return Attachments.HasAttachment(player, Attachments.AttachmentsName.Barbell);
		case ItemId.Binoculars:
			return Attachments.HasAttachment(player, Attachments.AttachmentsName.Binoculars);
		case ItemId.Umbrella:
			return Attachments.HasAttachment(player, Attachments.AttachmentsName.Umbrella);
		case ItemId.Microphone:
			return Attachments.HasAttachment(player, Attachments.AttachmentsName.News_mic);
		case ItemId.Guitar:
			return Attachments.HasAttachment(player, Attachments.AttachmentsName.Guitar);
		case ItemId.WorkAxe:
			return Attachments.HasAttachment(player, Attachments.AttachmentsName.WorkAxeProp);
		case ItemId.Pickaxe1:
		case ItemId.Pickaxe2:
		case ItemId.Pickaxe3:
			return Attachments.HasAttachment(player, Attachments.AttachmentsName.Pickaxe);
		case ItemId.Camera:
			return Attachments.HasAttachment(player, Attachments.AttachmentsName.News_camera);
		case ItemId.VehicleNumber:
			return Attachments.HasAttachment(player, Attachments.AttachmentsName.VehicleNumber);
		case ItemId.NeonStick:
			return Attachments.HasAttachment(player, Attachments.AttachmentsName.Neonstick);
		case ItemId.GlowStick:
			return Attachments.HasAttachment(player, Attachments.AttachmentsName.Glowstick);
		case ItemId.PoliceDrone:
			return Attachments.HasAttachment(player, Attachments.AttachmentsName.PoliceDrone);
		case ItemId.ScannerDrone:
			return Attachments.HasAttachment(player, Attachments.AttachmentsName.ScannerDrone);
		case ItemId.KamikazeDrone:
			return Attachments.HasAttachment(player, Attachments.AttachmentsName.KamikazeDrone);
		default:
			return false;
		}
	}

	public static void GetEquipActions(bool isPickaxe, bool equip, out bool removePickaxe, out bool removeWorkAxe, out bool addPickaxe, out bool addWorkAxe)
	{
		removePickaxe = false;
		removeWorkAxe = false;
		addPickaxe = false;
		addWorkAxe = false;
		if (!equip)
		{
			if (isPickaxe)
			{
				removePickaxe = true;
			}
			else
			{
				removeWorkAxe = true;
			}
			return;
		}
		removePickaxe = true;
		removeWorkAxe = true;
		if (isPickaxe)
		{
			addPickaxe = true;
		}
		else
		{
			addWorkAxe = true;
		}
	}

	private static bool HasAnyWorkTool(ExtPlayer player)
	{
		if (!Attachments.HasAttachment(player, Attachments.AttachmentsName.WorkAxeProp))
		{
			return Attachments.HasAttachment(player, Attachments.AttachmentsName.Pickaxe);
		}
		return true;
	}

	private static bool HasAnyAttachment(ExtPlayer player, uint[] hashes)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData?.Attachments == null || sessionData.Attachments.Count == 0)
		{
			return false;
		}
		for (int i = 0; i < hashes.Length; i++)
		{
			if (sessionData.Attachments.Contains(hashes[i]))
			{
				return true;
			}
		}
		return false;
	}

	private static bool HasBusyUpperBodyAnim(ExtPlayer player)
	{
		try
		{
			if (Thread.CurrentThread.Name != "Main")
			{
				return false;
			}
			if (!player.HasSharedData("ANIM_USE"))
			{
				return false;
			}
			string sharedData = Main.GetSharedData<string>(player, "ANIM_USE");
			if (string.IsNullOrEmpty(sharedData) || sharedData == "null")
			{
				return false;
			}
			string[] array = sharedData.Split('|');
			if (array.Length < 3 || !int.TryParse(array[2], out var result))
			{
				return false;
			}
			return result == 48 || result == 49 || result == 50 || result == 51;
		}
		catch
		{
			return false;
		}
	}
}
