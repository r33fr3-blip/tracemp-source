using GTANetworkAPI;

namespace NeptuneEvo.Core;

public class SpawnData
{
	public int Id;

	public Vector3 PlayerPosition;

	public Vector3 PlayerRotation;

	public Vector3 NpcPosition;

	public Vector3 NpcRotation;

	public SpawnData(int id, Vector3 playerPos, Vector3 playerRot, Vector3 npcPos, Vector3 npcRot)
	{
		Id = id;
		PlayerPosition = playerPos;
		PlayerRotation = playerRot;
		NpcPosition = npcPos;
		NpcRotation = npcRot;
	}
}
