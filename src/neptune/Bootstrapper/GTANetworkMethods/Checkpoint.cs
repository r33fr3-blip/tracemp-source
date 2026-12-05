using System.Runtime.InteropServices;
using System.Threading;
using Bootstrapper;
using GTANetworkAPI;
using RAGE;

namespace GTANetworkMethods;

public class Checkpoint : Clean, ICheckpoint
{
	public GTANetworkAPI.Checkpoint CreateCheckpoint(uint model, Vector3 pos, Vector3 dir, float scale, Color color, uint dimension = uint.MaxValue)
	{
		if (Thread.CurrentThread.ManagedThreadId != NAPI.MainThreadId)
		{
			API.NotThreadSafeFunc("CreateCheckpoint");
			return null;
		}
		ushort id = Rage.CreateCheckpoint(model, pos.X, pos.Y, pos.Z, dir.X, dir.Y, dir.Z, scale, color.ToInt32(), dimension);
		return Entities.Checkpoints.GetAt(id);
	}

	public GTANetworkAPI.Checkpoint CreateCheckpoint(int model, Vector3 pos, Vector3 dir, float scale, Color color, uint dimension = uint.MaxValue)
	{
		return CreateCheckpoint((uint)model, pos, dir, scale, color, dimension);
	}

	public GTANetworkAPI.Checkpoint CreateCheckpoint(CheckpointType model, Vector3 pos, Vector3 dir, float scale, Color color, uint dimension = uint.MaxValue)
	{
		return CreateCheckpoint((uint)model, pos, dir, scale, color, dimension);
	}

	public float GetCheckpointScale(NetHandle marker)
	{
		return Rage.GetCheckpointScale(marker.Value);
	}

	public void SetCheckpointScale(NetHandle marker, float scale)
	{
		Rage.SetCheckpointScale(marker.Value, scale);
	}

	public void SetCheckpointDirection(NetHandle marker, Vector3 dir)
	{
		Rage.SetCheckpointDirection(marker.Value, dir.X, dir.Y, dir.Z);
	}

	public Vector3 GetCheckpointDirection(NetHandle marker)
	{
		return Marshal.PtrToStructure<Vector3>(Rage.GetCheckpointDirection(marker.Value));
	}

	public void SetCheckpointColor(NetHandle marker, int alpha, int red, int green, int blue)
	{
		Rage.SetCheckpointColor(marker.Value, (alpha << 24) + (blue << 16) + (green << 8) + red);
	}

	public Color GetCheckpointColor(NetHandle marker)
	{
		return new Color(Rage.GetCheckpointColor(marker.Value));
	}
}
