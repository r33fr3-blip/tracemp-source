using NeptuneEvo.Chars.Models;
using Newtonsoft.Json;

namespace NeptuneEvo.Businesses.GunShop.Configs;

public class GunShopConfig
{
	[JsonProperty("products")]
	public ProductDataConfig[] Products { get; set; } = new ProductDataConfig[21]
	{
		new ProductDataConfig(ItemId.HeavyPistol, 150000),
		new ProductDataConfig(ItemId.VintagePistol, 90000),
		new ProductDataConfig(ItemId.SMGMk2, 240000),
		new ProductDataConfig(ItemId.CombatPDW, 180000),
		new ProductDataConfig(ItemId.MachinePistol, 230000),
		new ProductDataConfig(ItemId.PumpShotgun, 185000),
		new ProductDataConfig(ItemId.AssaultShotgun, 350000),
		new ProductDataConfig(ItemId.DoubleBarrelShotgun, 100000),
		new ProductDataConfig(ItemId.AssaultRifle, 350000),
		new ProductDataConfig(ItemId.SpecialCarbine, 340000),
		new ProductDataConfig(ItemId.CarbineRifle, 300000),
		new ProductDataConfig(ItemId.BullpupRifle, 320000),
		new ProductDataConfig(ItemId.BodyArmorLightCriminal, 120000, 1, "50"),
		new ProductDataConfig(ItemId.PistolAmmo, 14400),
		new ProductDataConfig(ItemId.ShotgunsAmmo, 16200),
		new ProductDataConfig(ItemId.RiflesAmmo, 110000),
		new ProductDataConfig(ItemId.SniperAmmo, 500000),
		new ProductDataConfig(ItemId.RifleAmmo556, 90000),
		new ProductDataConfig(ItemId.ShotgunAmmoRifled, 62500),
		new ProductDataConfig(ItemId.SMGAmmo, 80000),
		new ProductDataConfig(ItemId.MagnumAmmo, 120000)
	};
}
