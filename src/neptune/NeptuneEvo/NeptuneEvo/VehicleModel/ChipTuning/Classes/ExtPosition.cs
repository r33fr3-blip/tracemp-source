using System.Collections.Generic;
using GTANetworkAPI;
using NeptuneEvo.Core;
using NeptuneEvo.Handles;
using Newtonsoft.Json;

namespace NeptuneEvo.VehicleModel.ChipTuning.Classes;

public class ExtPosition
{
	[JsonProperty("x")]
	public double X { get; set; }

	[JsonProperty("y")]
	public double Y { get; set; }

	[JsonProperty("z")]
	public double Z { get; set; }

	[JsonProperty("heading")]
	public double Heading { get; set; }

	public ExtPosition(float x, float y, float z, float heading)
	{
		X = x;
		Y = y;
		Z = z;
		Heading = heading;
	}

	[JsonConstructor]
	public ExtPosition(double x, double y, double z, double heading)
	{
		X = x;
		Y = y;
		Z = z;
		Heading = heading;
	}

	public Vector3 GetVector3()
	{
		return new Vector3(X, Y, Z);
	}

	public void Set(Entity entity)
	{
		Vector3 vector = GetVector3();
		if (entity is ExtPlayer player)
		{
			TeleportDetectMonitor.SetEntityPositionWithReset(player, vector);
		}
		else
		{
			if (entity is Vehicle vehicle)
			{
				ExtVehicle extVehicle = ExtVehicle.FromVehicle(vehicle);
				if (extVehicle != null && extVehicle.Exists)
				{
					VehicleSlapperDetectMonitor.MoveVehicleArmed(extVehicle, vector, new Vector3(0.0, 0.0, Heading));
					return;
				}
				try
				{
					List<Entity> vehicleOccupants = NAPI.Vehicle.GetVehicleOccupants(vehicle);
					if (vehicleOccupants != null)
					{
						foreach (Entity item in vehicleOccupants)
						{
							ExtPlayer extPlayer = ExtPlayer.FromEntity(item);
							if (!(extPlayer == null) && extPlayer.Exists)
							{
								TeleportDetectMonitor.ArmServerTeleport(extPlayer);
							}
						}
					}
				}
				catch
				{
				}
				NAPI.Entity.SetEntityPosition(entity, vector);
				NAPI.Entity.SetEntityRotation(entity, new Vector3(0.0, 0.0, Heading));
				return;
			}
			NAPI.Entity.SetEntityPosition(entity, vector);
		}
		NAPI.Entity.SetEntityRotation(entity, new Vector3(0.0, 0.0, Heading));
	}
}
