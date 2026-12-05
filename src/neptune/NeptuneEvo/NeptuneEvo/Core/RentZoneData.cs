using GTANetworkAPI;

namespace NeptuneEvo.Core;

public class RentZoneData
{
	public int ZoneId { get; set; }

	public string Skin { get; set; }

	public string Title { get; set; }

	public Vector3 Position { get; set; }

	public float Heading { get; set; }

	public RentCarId Index { get; set; }

	public RentZoneData(int ZoneId, string Skin, string Title, Vector3 Position, float Heading, RentCarId Index)
	{
		this.ZoneId = ZoneId;
		this.Skin = Skin;
		this.Title = Title;
		this.Position = Position;
		this.Heading = Heading;
		this.Index = Index;
	}
}
