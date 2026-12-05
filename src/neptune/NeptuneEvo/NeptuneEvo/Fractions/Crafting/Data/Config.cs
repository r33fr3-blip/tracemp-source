using System.Collections.Generic;
using GTANetworkAPI;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Fractions.Crafting.Classes;
using NeptuneEvo.Fractions.Models;

namespace NeptuneEvo.Fractions.Crafting.Data;

public class Config
{
	public static readonly List<CraftingTable> CRAFTING_TABLES = new List<CraftingTable>
	{
		new CraftingTable(new Vector3(-74.35542, -1824.1688, 26.941957), NeptuneEvo.Fractions.Models.Fractions.BALLAS, CreateGangCraftItems()),
		new CraftingTable(new Vector3(-238.04256, -1489.3939, 32.934376), NeptuneEvo.Fractions.Models.Fractions.FAMILY, CreateGangCraftItems()),
		new CraftingTable(new Vector3(477.80072, -1314.4457, 29.203917), NeptuneEvo.Fractions.Models.Fractions.BLOOD, CreateGangCraftItems()),
		new CraftingTable(new Vector3(970.62946, -1856.1006, 35.501472), NeptuneEvo.Fractions.Models.Fractions.VAGOS, CreateGangCraftItems()),
		new CraftingTable(new Vector3(1036.0935, -2551.994, 28.302591), NeptuneEvo.Fractions.Models.Fractions.MARABUNTA, CreateGangCraftItems()),
		new CraftingTable(new Vector3(-1541.0898, 107.609695, 46.988743), NeptuneEvo.Fractions.Models.Fractions.RUSSIAN, CreateMafiaCraftItems()),
		new CraftingTable(new Vector3(-2962.4277, 45.95724, 7.9636445), NeptuneEvo.Fractions.Models.Fractions.YAKUZA, CreateMafiaCraftItems()),
		new CraftingTable(new Vector3(-1879.5854, 2061.0125, 136.79977), NeptuneEvo.Fractions.Models.Fractions.ARMENIAN, CreateMafiaCraftItems()),
		new CraftingTable(new Vector3(1404.7297, 1108.2115, 114.80848), NeptuneEvo.Fractions.Models.Fractions.LCN, CreateMafiaCraftItems())
	};

	public static readonly Dictionary<string, CraftItem> ORGANIZATION_CRAFTING_ITEMS = new Dictionary<string, CraftItem>
	{
		{
			"Pistol",
			new CraftItem(ItemId.Pistol, 100)
		},
		{
			"HeavyPistol",
			new CraftItem(ItemId.HeavyPistol, 300)
		},
		{
			"MiniSMG",
			new CraftItem(ItemId.MiniSMG, 300)
		},
		{
			"MachinePistol",
			new CraftItem(ItemId.MachinePistol, 300)
		},
		{
			"SMGMk2",
			new CraftItem(ItemId.SMGMk2, 400)
		},
		{
			"CombatPDW",
			new CraftItem(ItemId.CombatPDW, 400)
		},
		{
			"CompactRifle",
			new CraftItem(ItemId.CompactRifle, 400)
		},
		{
			"AssaultRifle",
			new CraftItem(ItemId.AssaultRifle, 500)
		},
		{
			"PumpShotgun",
			new CraftItem(ItemId.PumpShotgun, 300)
		},
		{
			"Armor",
			new CraftItem(ItemId.BodyArmorLightCriminal, 15, 1, "50")
		},
		{
			"SPANK",
			new CraftItem(ItemId.Spank, 250)
		},
		{
			"HealthKit",
			new CraftItem(ItemId.HealthKit, 100)
		},
		{
			"PistolAmmo",
			new CraftItem(ItemId.PistolAmmo, 50, 96)
		},
		{
			"SMGAmmo",
			new CraftItem(ItemId.SMGAmmo, 100, 240)
		},
		{
			"RiflesAmmo",
			new CraftItem(ItemId.RiflesAmmo, 200, 240)
		},
		{
			"ShotgunsAmmo",
			new CraftItem(ItemId.ShotgunsAmmo, 100, 48)
		},
		{
			"SniperAmmo",
			new CraftItem(ItemId.SniperAmmo, 300, 48)
		}
	};

	private static List<CraftItem> CreateGangCraftItems()
	{
		return new List<CraftItem>(MajesticCrafts.Get(2));
	}

	private static List<CraftItem> CreateMafiaCraftItems()
	{
		return new List<CraftItem>
		{
			new CraftItem(ItemId.APPistol, 200),
			new CraftItem(ItemId.Revolver, 300),
			new CraftItem(ItemId.MiniSMG, 300),
			new CraftItem(ItemId.CombatPDW, 400),
			new CraftItem(ItemId.DoubleBarrelShotgun, 300),
			new CraftItem(ItemId.CarbineRifle, 350),
			new CraftItem(ItemId.SpecialCarbine, 400),
			new CraftItem(ItemId.PrecisionRifle, 4500),
			new CraftItem(ItemId.BodyArmorHeavyCriminal, 250, 1, "100"),
			new CraftItem(ItemId.Spank, 250),
			new CraftItem(ItemId.HealthKit, 100),
			new CraftItem(ItemId.PistolAmmo, 50, 96),
			new CraftItem(ItemId.SMGAmmo, 100, 240),
			new CraftItem(ItemId.RiflesAmmo, 150, 240),
			new CraftItem(ItemId.ShotgunsAmmo, 100, 48),
			new CraftItem(ItemId.SniperAmmo, 500, 48)
		};
	}
}
