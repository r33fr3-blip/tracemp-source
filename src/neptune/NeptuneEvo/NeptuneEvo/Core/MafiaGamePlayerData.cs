namespace NeptuneEvo.Core;

internal class MafiaGamePlayerData
{
	public int PlayerId;

	public string PlayerName = "None";

	public int PlayerRole;

	public bool PlayerMute = true;

	public bool PlayerLife = true;

	public MafiaGamePlayerData(int Id, string Name, int Role)
	{
		PlayerId = Id;
		PlayerName = Name;
		PlayerRole = Role;
		PlayerMute = true;
		PlayerLife = true;
	}
}
