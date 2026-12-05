namespace GTANetworkAPI;

public class Checkpoint : Entity
{
	public float Scale
	{
		get
		{
			return NAPI.Checkpoint.GetCheckpointScale(this);
		}
		set
		{
			NAPI.Checkpoint.SetCheckpointScale(this, value);
		}
	}

	public Vector3 Direction
	{
		get
		{
			return NAPI.Checkpoint.GetCheckpointDirection(this);
		}
		set
		{
			NAPI.Checkpoint.SetCheckpointDirection(this, value);
		}
	}

	public Color Color
	{
		get
		{
			return NAPI.Checkpoint.GetCheckpointColor(this);
		}
		set
		{
			NAPI.Checkpoint.SetCheckpointColor(this, value.Alpha, value.Red, value.Green, value.Blue);
		}
	}

	public Checkpoint(NetHandle handle)
		: base(handle)
	{
	}
}
