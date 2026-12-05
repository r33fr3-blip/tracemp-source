using GTANetworkAPI;
using Newtonsoft.Json;

namespace NeptuneEvo.Businesses.MarketPlace.Configs;

public class TestdrivePosition
{
	[JsonProperty("position")]
	public Vector3 Position { get; set; }

	[JsonProperty("heading")]
	public float Heading { get; set; }

	public TestdrivePosition(Vector3 position, float heading)
	{
		Position = position;
		Heading = heading;
	}
}
