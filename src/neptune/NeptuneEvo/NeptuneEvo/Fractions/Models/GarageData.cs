using GTANetworkAPI;

namespace NeptuneEvo.Fractions.Models;

public class GarageData
{
	public int FractionId { get; set; }

	public Vector3 PlayerEnterPos { get; set; }

	public Vector3 PlayerEnterRot { get; set; }

	public Vector3 PlayerExitPos { get; set; }

	public Vector3 PlayerExitRot { get; set; }

	public Vector3 VehEnterPosPoint { get; set; }

	public Vector3 VehEnterPos { get; set; }

	public Vector3 VehEnterRot { get; set; }

	public Vector3 VehExitPosPoint { get; set; }

	public Vector3 VehExitPos { get; set; }

	public Vector3 VehExitRot { get; set; }

	public int DefaultDimension { get; set; }

	public GarageData(int FractionId, Vector3 PlayerEnterPos, Vector3 PlayerEnterRot, Vector3 PlayerExitPos, Vector3 PlayerExitRot, Vector3 VehEnterPosPoint, Vector3 VehEnterPos, Vector3 VehEnterRot, Vector3 VehExitPosPoint, Vector3 VehExitPos, Vector3 VehExitRot, int DefaultDimension = 1750)
	{
		this.FractionId = FractionId;
		this.PlayerEnterPos = PlayerEnterPos;
		this.PlayerEnterRot = PlayerEnterRot;
		this.PlayerExitPos = PlayerExitPos;
		this.PlayerExitRot = PlayerExitRot;
		this.VehEnterPosPoint = VehEnterPosPoint;
		this.VehEnterPos = VehEnterPos;
		this.VehEnterRot = VehEnterRot;
		this.VehExitPosPoint = VehExitPosPoint;
		this.VehExitPos = VehExitPos;
		this.VehExitRot = VehExitRot;
		this.DefaultDimension = DefaultDimension;
	}
}
