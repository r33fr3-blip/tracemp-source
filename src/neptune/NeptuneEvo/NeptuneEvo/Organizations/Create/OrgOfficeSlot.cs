using GTANetworkAPI;

namespace NeptuneEvo.Organizations.Create;

public class OrgOfficeSlot
{
	public int Id { get; set; }

	public string? Address { get; set; }

	public long Price { get; set; }

	public int Royalty { get; set; }

	public int Rooms { get; set; }

	public int GarageMin { get; set; }

	public int GarageMax { get; set; }

	public Vector3? CamPosition { get; set; }

	public Vector3? CamLookAt { get; set; }
}
