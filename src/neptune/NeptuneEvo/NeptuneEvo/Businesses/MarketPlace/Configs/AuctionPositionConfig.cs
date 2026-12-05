using GTANetworkAPI;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using Newtonsoft.Json;

namespace NeptuneEvo.Businesses.MarketPlace.Configs;

public class AuctionPositionConfig
{
	[JsonProperty("position")]
	public Vector3 Position { get; set; }

	[JsonProperty("range")]
	public float Range { get; set; }

	[JsonProperty("dimension")]
	public uint Dimension { get; set; }

	public AuctionPositionConfig(Vector3 position, float range, uint dimension)
	{
		Position = position;
		Range = range;
		Dimension = dimension;
	}

	public void GTAElements()
	{
		CustomColShape.CreateSphereColShape(Position, Range, Dimension, ColShapeEnums.MarketPlaceAuction);
	}

	[Interaction(ColShapeEnums.MarketPlaceAuction, false, false)]
	public static void OnInteraction(ExtPlayer player)
	{
		if (!(player == null) && Main.SafeEntityExists(player))
		{
			Manager.Subscribe(player);
		}
	}
}
