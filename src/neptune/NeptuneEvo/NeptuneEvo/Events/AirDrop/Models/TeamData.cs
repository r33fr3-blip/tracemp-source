namespace NeptuneEvo.Events.AirDrop.Models;

public class TeamData
{
	public int ParticipantLimit { get; set; }

	public int TeamFrags { get; set; }

	public int TeammatesInZone { get; set; }

	public TeamData(int frags, int matesInZone)
	{
		TeamFrags = frags;
		TeammatesInZone = matesInZone;
	}
}
