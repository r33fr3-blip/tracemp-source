using GTANetworkAPI;
using NeptuneEvo.Chars;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using Newtonsoft.Json;

namespace NeptuneEvo.Businesses.MarketPlace.Configs;

public class StoragePlaceConfig
{
	[JsonProperty("position")]
	public Vector3 Position { get; set; }

	[JsonProperty("range")]
	public float Range { get; set; }

	[JsonProperty("label_position")]
	public Vector3 LabelPosition { get; set; }

	public StoragePlaceConfig(Vector3 position, float range, Vector3 labelPosition)
	{
		Position = position;
		Range = range;
		LabelPosition = labelPosition;
	}

	public void GTAElements(int i)
	{
		NAPI.Blip.CreateBlip(569, LabelPosition, 1f, 5, "Пункт Выдачи", byte.MaxValue, 0f, shortRange: true, 0, 0u);
		NAPI.TextLabel.CreateTextLabel("Пункт Выдачи " + i, LabelPosition, 50f, 5f, 0, new Color(255, 255, 255, 200), entitySeethrough: false, 0u);
		CustomColShape.CreateSphereColShape(Position, Range, 0u, ColShapeEnums.MarketPlaceStorage);
	}

	[Interaction(ColShapeEnums.MarketPlaceStorage, false, false)]
	public static void OnInteraction(ExtPlayer player)
	{
		if (!(player == null) && Main.SafeEntityExists(player))
		{
			NeptuneEvo.Chars.Repository.LoadOtherItemsData(player, "marketStorage", player.GetUUID().ToString(), 13, Manager.Config.MaxSlotsInStorage);
		}
	}

	[Interaction(ColShapeEnums.MarketPlaceStorage, false, true)]
	public static void Out_MarketPlaceStorage(ExtPlayer player)
	{
		CloseMarketStorageInventory(player);
	}

	public static void CloseMarketStorageInventory(ExtPlayer player, bool onlyWhenOutsideZone = false)
	{
		if (!(player == null) && Main.SafeEntityExists(player) && (!onlyWhenOutsideZone || CustomColShape.GetData(player, ColShapeEnums.MarketPlaceStorage) == null))
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null && sessionData.InventoryOtherLocationName != null && sessionData.InventoryOtherLocationName.StartsWith("marketStorage_"))
			{
				NeptuneEvo.Chars.Repository.OtherClose(player);
				ClientEvents.client_inventory_InitOtherData(player, 0);
			}
		}
	}
}
