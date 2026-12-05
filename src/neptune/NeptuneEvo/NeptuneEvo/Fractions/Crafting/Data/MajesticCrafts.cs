using System;
using System.Collections.Generic;
using System.Linq;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.Fractions.Crafting.Classes;
using NeptuneEvo.Organizations.Models;

namespace NeptuneEvo.Fractions.Crafting.Data;

public static class MajesticCrafts
{
	private static readonly int[] Armed = new int[5] { 7, 18, 14, 9, 6 };

	private static readonly int[] State = Armed.Concat(new int[2] { 15, 8 }).ToArray();

	private static readonly int[] Gangs = new int[5] { 2, 3, 1, 5, 4 };

	private static readonly int[] ArmedAndGangs = Armed.Concat(Gangs).ToArray();

	private static readonly Dictionary<int, List<CraftItem>> Recipes = Build();

	private static readonly IReadOnlyList<CraftItem> FamilyRecipes = new CraftItem[19]
	{
		new CraftItem(ItemId.ExpiredEpinephrine, 35, 1, "", "medical"),
		new CraftItem(ItemId.ExpiredDefibrillator, 800, 1, "200", "medical"),
		new CraftItem(ItemId.SawnOffShotgun, 10),
		new CraftItem(ItemId.Pistol50, 15),
		new CraftItem(ItemId.MicroSMG, 20),
		new CraftItem(ItemId.AssaultRifleMk2, 50),
		new CraftItem(ItemId.Revolver, 30),
		new CraftItem(ItemId.HeavyShotgun, 40),
		new CraftItem(ItemId.TacticalRifle, 30),
		new CraftItem(ItemId.Gusenberg, 25),
		new CraftItem(ItemId.CombatMG, 2000),
		new CraftItem(ItemId.Molotov, 150),
		new CraftItem(ItemId.BodyArmorLightCriminal, 15, 1, "50", "technical"),
		new CraftItem(ItemId.PistolAmmo, 5),
		new CraftItem(ItemId.ShotgunsAmmo, 5),
		new CraftItem(ItemId.RiflesAmmo, 20),
		new CraftItem(ItemId.RifleAmmo556, 6),
		new CraftItem(ItemId.ShotgunAmmoRifled, 4),
		new CraftItem(ItemId.SMGAmmo, 18)
	};

	public static bool Applies(int fractionId)
	{
		if (!State.Contains(fractionId))
		{
			return Gangs.Contains(fractionId);
		}
		return true;
	}

	public static IReadOnlyList<CraftItem> Get(int fractionId)
	{
		if (!Recipes.TryGetValue(fractionId, out List<CraftItem> value))
		{
			return Array.Empty<CraftItem>();
		}
		return value;
	}

	public static IReadOnlyList<CraftItem> GetFamily()
	{
		return FamilyRecipes;
	}

	public static string FamilySchemeKey(ItemId item)
	{
		switch (item)
		{
		case ItemId.BodyArmorLightCriminal:
			return "Armor";
		case ItemId.Revolver:
			return "HeavyPistol";
		case ItemId.HeavyShotgun:
			return "PumpShotgun";
		case ItemId.CombatMG:
		case ItemId.AssaultRifleMk2:
		case ItemId.TacticalRifle:
			return "AssaultRifle";
		case ItemId.Gusenberg:
			return "SMGMk2";
		default:
			return item.ToString();
		}
	}

	public static bool HasFamilyScheme(OrganizationData stock, ItemId item)
	{
		if (item != ItemId.Molotov)
		{
			if (!stock.Schemes.TryGetValue(FamilySchemeKey(item), out var value))
			{
				if (Repository.ItemsInfo.TryGetValue(item, out ItemsInfo value2) && value2.functionType != newItemType.Weapons)
				{
					return !BodyArmorCatalog.IsBodyArmor(item);
				}
				return false;
			}
			return value;
		}
		return true;
	}

	private static Dictionary<int, List<CraftItem>> Build()
	{
		Dictionary<int, List<CraftItem>> result = State.Concat(Gangs).ToDictionary((int id) => id, (int _) => new List<CraftItem>());
		Add(ItemId.PistolAmmo, 1, "weapon", Armed);
		Add(ItemId.ShotgunsAmmo, 1, "weapon", Armed);
		Add(ItemId.SniperAmmo, 8, "weapon", Armed);
		Add(ItemId.RifleAmmo556, 6, "weapon", Armed);
		Add(ItemId.ShotgunAmmoRifled, 4, "weapon", Armed);
		Add(ItemId.RiflesAmmo, 8, "weapon", Armed);
		Add(ItemId.SMGAmmo, 5, "weapon", Armed);
		Add(ItemId.PistolMk2, 15, "weapon", Armed);
		Add(ItemId.PumpShotgunMk2, 20, "weapon", Armed);
		Add(ItemId.AssaultShotgun, 35, "weapon", Armed);
		Add(ItemId.HeavyShotgun, 40, "weapon", ArmedAndGangs);
		Add(ItemId.DoubleAction, 440, "weapon", new int[1] { 18 });
		Add(ItemId.SpecialCarbineMk2, 50, "weapon", Armed);
		Add(ItemId.CarbineRifleMk2, 40, "weapon", new int[1] { 7 });
		Add(ItemId.HeavySniper, 10000, "weapon", Armed);
		Add(ItemId.HeavySniperMk2, 20000, "weapon", Armed);
		Add(ItemId.CombatMGMk2, 2500, "weapon", Armed);
		Add(ItemId.MarksmanRifleMk2, 3000, "weapon", new int[1] { 9 });
		Add(ItemId.MilitaryRifle, 30, "weapon", new int[1] { 14 });
		Add(ItemId.HeavyRifle, 50, "weapon", Armed);
		Add(ItemId.TacticalSMG, 20, "weapon", Armed);
		Add(ItemId.Pistol50, 15, "weapon", Gangs);
		Add(ItemId.SawnOffShotgun, 10, "weapon", Gangs);
		Add(ItemId.Revolver, 30, "weapon", Gangs);
		Add(ItemId.AssaultRifleMk2, 50, "weapon", Gangs);
		Add(ItemId.CombatMG, 2000, "weapon", Gangs);
		Add(ItemId.MicroSMG, 20, "weapon", Gangs);
		Add(ItemId.TacticalRifle, 30, "weapon", Gangs);
		Add(ItemId.BattleRifle, 40, "weapon", Gangs);
		Add(ItemId.BodyArmorLightCriminal, 15, "technical", Gangs, "50");
		Add(ItemId.BodyArmorHeavyService, 30, "technical", Armed, "100");
		Add(ItemId.BodyArmorLightService, 15, "technical", State, "50");
		Add(ItemId.Grenade, 250, "weapon", new int[1] { 14 });
		Add(ItemId.TearGas, 200, "weapon", new int[1] { 9 });
		Add(ItemId.Molotov, 150, "weapon", Gangs);
		Add(ItemId.SmokeGrenade, 300, "weapon", new int[4] { 7, 18, 14, 9 });
		Add(ItemId.Flashbang, 300, "weapon", new int[2] { 7, 18 });
		Add(ItemId.CodeineTablets, 1, "medical", State);
		Add(ItemId.Epinephrine, 10, "medical", State);
		Add(ItemId.defibrillator, 400, "medical", State, "350");
		Add(ItemId.ArmyRation, 5, "technical", new int[1] { 14 });
		Add(ItemId.Parachute, 75, "technical", new int[1] { 14 });
		Add(ItemId.ExpiredEpinephrine, 35, "medical", Gangs);
		Add(ItemId.ExpiredDefibrillator, 800, "medical", Gangs, "200");
		Add(ItemId.AngleGrinder, 2000, "technical", ArmedAndGangs);
		Add(ItemId.Handcuffs, 2, "technical", Armed.Concat(new int[1] { 15 }).ToArray());
		Add(ItemId.Nightstick, 5, "technical", Armed);
		Add(ItemId.StunGun, 5, "technical", Armed);
		Add(ItemId.Drill1500w, 2000, "technical", Gangs);
		Add(ItemId.PoliceDrone, 2000, "technical", State);
		Add(ItemId.CctvSpeedCamera, 100, "technical", Armed);
		Add(ItemId.SpeedRadar, 150, "technical", Armed);
		Add(ItemId.StunRod, 10, "technical", Armed);
		Add(ItemId.cClip, 10, "weapon", Armed);
		Add(ItemId.cGrip, 10, "weapon", Armed);
		Add(ItemId.HolographicSight, 4, "weapon", Armed);
		Add(ItemId.cScope, 4, "weapon", Armed);
		Add(ItemId.cSuppressor, 6, "weapon", Armed);
		Add(ItemId.cFlashlight, 2, "weapon", Armed);
		int[] gangs = Gangs;
		foreach (int key in gangs)
		{
			result[key].Add(new CraftItem(ItemId.PistolAmmo, 5));
			result[key].Add(new CraftItem(ItemId.ShotgunsAmmo, 5));
			result[key].Add(new CraftItem(ItemId.RiflesAmmo, 20));
			result[key].Add(new CraftItem(ItemId.SMGAmmo, 18));
		}
		return result;
		void Add(ItemId item, int cost, string type, int[] fractions, string data = "")
		{
			foreach (int key2 in fractions)
			{
				result[key2].Add(new CraftItem(item, cost, 1, data, type));
			}
		}
	}
}
