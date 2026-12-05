namespace NeptuneEvo.Players.Models;

public class HouseData
{
	public bool Editing { get; set; }

	public int EditID { get; set; } = -1;

	public int InvitedHouseID { get; set; } = -1;

	public bool HouseLossArrestedNotified { get; set; }

	public bool GarageReconcileCheckedOnLogin { get; set; }
}
