using GTANetworkAPI;
using NeptuneEvo.Chars.Models;
using Newtonsoft.Json;

namespace NeptuneEvo.Businesses.MarketPlace.Configs;

public class MarketPlaceConfig
{
	[JsonProperty("storage_positions")]
	public StoragePlaceConfig[] StoragePostions = new StoragePlaceConfig[6]
	{
		new StoragePlaceConfig(new Vector3(-280.6025f, 318.07272f, 93.25464f), 5f, new Vector3(-280.6025f, 318.07272f, 93.25464f)),
		new StoragePlaceConfig(new Vector3(584.614f, 2790.4119f, 42.17407f), 5f, new Vector3(584.614f, 2790.4119f, 42.17407f)),
		new StoragePlaceConfig(new Vector3(-118.55736f, 6215.8916f, 31.1989f), 5f, new Vector3(-118.55736f, 6215.8916f, 31.1989f)),
		new StoragePlaceConfig(new Vector3(878.61426f, -888.98804f, 26.069271f), 5f, new Vector3(878.61426f, -888.98804f, 26.069271f)),
		new StoragePlaceConfig(new Vector3(-1020.91376f, -1418.6392f, 5.17928f), 5f, new Vector3(-1020.91376f, -1418.6392f, 5.17928f)),
		new StoragePlaceConfig(new Vector3(1711.2643f, 4804.158f, 41.784264f), 5f, new Vector3(1711.2643f, 4804.158f, 41.784264f))
	};

	[JsonProperty("testdrive_positions")]
	public TestdrivePosition[] TestdrivePositions = new TestdrivePosition[1]
	{
		new TestdrivePosition(new Vector3(903.524f, -65.34553f, 78.86041f), 57.894886f)
	};

	[JsonProperty("interior_positions")]
	public InteriorPositionConfig[] InteriorPositions = new InteriorPositionConfig[1]
	{
		new InteriorPositionConfig("Маркетплейс", 525u, 4, 1f, new Vector3(-2297.1094f, 291.23282f, 169.60188f), new Vector3(-141.41135f, -620.9395f, 168.82034f), new Color(52, 152, 219, 100), 1f, 3001u)
	};

	[JsonProperty("auction_positions")]
	public AuctionPositionConfig[] AuctionPositions = new AuctionPositionConfig[1]
	{
		new AuctionPositionConfig(new Vector3(-138.89447f, -632.198f, 168.82057f), 15f, 3001u)
	};

	[JsonProperty("app")]
	public AppConfig App = new AppConfig();

	[JsonProperty("blocked_items_for_sale")]
	public ItemId[] BlockedItemsForSale = new ItemId[1] { ItemId.Material };

	[JsonProperty("testdrive_time")]
	public int TestdriveTime { get; set; } = 300;

	[JsonProperty("need_nearest_autoshop_for_testdrive")]
	public bool NeedNearestAutoshopForTestdrive { get; set; } = true;

	[JsonProperty("storage_slots")]
	public int MaxSlotsInStorage { get; set; } = 300;
}
