using System;
using System.Collections.Generic;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.Events;
using NeptuneEvo.Fractions.Table.Modules;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.World.War;
using NeptuneEvo.World.War.Models;
using Redage.SDK;

namespace NeptuneEvo.Organizations.FamilyZones;

public static class FamilyCaptureRules
{
	public const int Unrestricted = 0;

	public const int Melee = 1;

	public const int Pistols = 2;

	public const int Shotguns = 3;

	public const int Smgs = 4;

	public const int Rifles = 5;

	public const int Snipers = 6;

	private const int UnarmedHash = -1569615261;

	private static Dictionary<int, ItemId>? _hashToItem;

	private static readonly Dictionary<ItemId, int> ExtraCategories = new Dictionary<ItemId, int>
	{
		{
			ItemId.StunGun,
			1
		},
		{
			ItemId.RayPistol,
			2
		},
		{
			ItemId.CeramicPistol,
			2
		},
		{
			ItemId.NavyRevolver,
			2
		},
		{
			ItemId.SupernaturalRevolver,
			2
		},
		{
			ItemId.Glock,
			2
		},
		{
			ItemId.RayCarbine,
			4
		},
		{
			ItemId.MilitaryRifle,
			5
		},
		{
			ItemId.HeavyRifle,
			5
		},
		{
			ItemId.TacticalRifle,
			5
		},
		{
			ItemId.CombatRifle,
			5
		},
		{
			ItemId.PrecisionRifle,
			6
		},
		{
			ItemId.CombatShotgun,
			3
		}
	};

	public static int GetAllowedWeaponHash(NeptuneEvo.World.War.Models.WarData war)
	{
		if (war.WeaponsCategory < 16 || !GangCaptureWeapons.TryGetWeaponData(FamilyCaptureConfig.DecodeWeaponIndex(war.WeaponsCategory), out AirsoftWeaponData weaponData))
		{
			return 0;
		}
		return (int)WeaponRepository.GetHash(weaponData.weapon.ToString());
	}

	public static bool TryGetFamilyWar(ExtPlayer player, out NeptuneEvo.World.War.Models.WarData war)
	{
		SessionData sessionData = player?.GetSessionData();
		if (sessionData == null || !sessionData.WarData.IsWarZone || !NeptuneEvo.World.War.Repository.Wars.TryGetValue(sessionData.WarData.WarId, out NeptuneEvo.World.War.Models.WarData value) || value == null || sessionData.WarData.ActiveWar != value || value.Type != WarType.OrgWarZone)
		{
			war = null;
			return false;
		}
		war = value;
		return true;
	}

	public static bool CanEquipWeapon(ExtPlayer player, ItemId itemId)
	{
		if (!TryGetFamilyWar(player, out NeptuneEvo.World.War.Models.WarData war))
		{
			return true;
		}
		return IsItemAllowed(war, itemId);
	}

	public static bool IsWeaponHashAllowed(ExtPlayer player, int weaponHash)
	{
		if (weaponHash == 0 || weaponHash == -1569615261)
		{
			return true;
		}
		if (!TryGetFamilyWar(player, out NeptuneEvo.World.War.Models.WarData war))
		{
			return true;
		}
		if (war.WeaponsCategory == 0)
		{
			return true;
		}
		if (!TryGetItemId(weaponHash, out var itemId))
		{
			return false;
		}
		return IsItemAllowed(war, itemId);
	}

	public static void NotifyWeaponBlocked(ExtPlayer player)
	{
		if (TryGetFamilyWar(player, out NeptuneEvo.World.War.Models.WarData war))
		{
			string weaponName = FamilyCaptureConfig.GetWeaponName(war.WeaponsCategory);
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Разрешено только: " + weaponName, 3000);
		}
	}

	public static void EnforceOnZoneEntry(ExtPlayer player, NeptuneEvo.World.War.Models.WarData war)
	{
		if (!(player == null) && war != null && war.Type == WarType.OrgWarZone && war.WeaponsCategory != 0)
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData?.ActiveWeap.Item != null && sessionData.ActiveWeap.Index != -1 && !IsItemAllowed(war, sessionData.ActiveWeap.Item.ItemId))
			{
				WeaponRepository.RemoveHands(player);
			}
		}
	}

	private static bool IsItemAllowed(NeptuneEvo.World.War.Models.WarData war, ItemId itemId)
	{
		if (war.WeaponsCategory == 0)
		{
			return true;
		}
		if (!NeptuneEvo.Chars.Repository.ItemsInfo.TryGetValue(itemId, out ItemsInfo value))
		{
			return true;
		}
		if (value.functionType != newItemType.Weapons && value.functionType != newItemType.MeleeWeapons)
		{
			return true;
		}
		if (war.WeaponsCategory >= 16)
		{
			if (GangCaptureWeapons.TryGetWeaponData(FamilyCaptureConfig.DecodeWeaponIndex(war.WeaponsCategory), out AirsoftWeaponData weaponData))
			{
				return itemId == weaponData.weapon;
			}
			return false;
		}
		return GetCategory(itemId, value) == war.WeaponsCategory;
	}

	public static int GetCategory(ItemId itemId)
	{
		if (!NeptuneEvo.Chars.Repository.ItemsInfo.TryGetValue(itemId, out ItemsInfo value))
		{
			return 0;
		}
		return GetCategory(itemId, value);
	}

	private static int GetCategory(ItemId itemId, ItemsInfo info)
	{
		if (info.functionType == newItemType.MeleeWeapons)
		{
			return 1;
		}
		if (ExtraCategories.TryGetValue(itemId, out var value))
		{
			return value;
		}
		if (itemId >= ItemId.Pistol && itemId <= ItemId.RevolverMk2)
		{
			return 2;
		}
		if (itemId >= ItemId.MicroSMG && itemId <= ItemId.CombatMGMk2)
		{
			return 4;
		}
		if (itemId >= ItemId.AssaultRifle && itemId <= ItemId.BullpupRifleMk2)
		{
			return 5;
		}
		if (itemId >= ItemId.SniperRifle && itemId <= ItemId.MarksmanRifleMk2)
		{
			return 6;
		}
		if (itemId >= ItemId.PumpShotgun && itemId <= ItemId.PumpShotgunMk2)
		{
			return 3;
		}
		return -1;
	}

	private static bool TryGetItemId(int weaponHash, out ItemId itemId)
	{
		EnsureHashMap();
		if (_hashToItem == null)
		{
			itemId = ItemId.Debug;
			return false;
		}
		return _hashToItem.TryGetValue(weaponHash, out itemId);
	}

	private static void EnsureHashMap()
	{
		if (_hashToItem != null)
		{
			return;
		}
		_hashToItem = new Dictionary<int, ItemId>();
		foreach (KeyValuePair<ItemId, ItemsInfo> item in NeptuneEvo.Chars.Repository.ItemsInfo)
		{
			if ((item.Value.functionType == newItemType.Weapons || item.Value.functionType == newItemType.MeleeWeapons) && Enum.TryParse<WeaponRepository.Hash>(item.Key.ToString(), ignoreCase: true, out var result) && result != 0)
			{
				_hashToItem[(int)result] = item.Key;
			}
		}
	}
}
