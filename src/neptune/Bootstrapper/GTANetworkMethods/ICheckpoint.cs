using GTANetworkAPI;

namespace GTANetworkMethods;

public interface ICheckpoint
{
	GTANetworkAPI.Checkpoint CreateCheckpoint(int model, Vector3 pos, Vector3 dir, float scale, Color color, uint dimension = uint.MaxValue);

	GTANetworkAPI.Checkpoint CreateCheckpoint(uint model, Vector3 pos, Vector3 dir, float scale, Color color, uint dimension = uint.MaxValue);

	Color GetCheckpointColor(NetHandle marker);

	Vector3 GetCheckpointDirection(NetHandle marker);

	float GetCheckpointScale(NetHandle marker);

	void SetCheckpointColor(NetHandle marker, int alpha, int red, int green, int blue);

	void SetCheckpointDirection(NetHandle marker, Vector3 dir);

	void SetCheckpointScale(NetHandle marker, float scale);
}
