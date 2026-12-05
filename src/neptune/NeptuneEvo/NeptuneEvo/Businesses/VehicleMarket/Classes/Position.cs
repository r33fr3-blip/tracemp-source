using GTANetworkAPI;
using NeptuneEvo.Core;
using NeptuneEvo.Handles;
using Newtonsoft.Json;

namespace NeptuneEvo.Businesses.VehicleMarket.Classes;

public class Position
{
	[JsonProperty("x")]
	public double X { get; set; }

	[JsonProperty("y")]
	public double Y { get; set; }

	[JsonProperty("z")]
	public double Z { get; set; }

	[JsonProperty("heading")]
	public float Heading { get; set; }

	[JsonConstructor]
	public Position(double x, double y, double z, float heading)
	{
		X = x;
		Y = y;
		Z = z;
		Heading = heading;
	}

	public Position(float x, float y, float z, float heading)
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
		Trigger.SetMainTask(() =>
		{
			if ((object)entity != null)
			{
				Vector3 vector = GetVector3();
				if (entity is ExtPlayer player)
				{
					TeleportDetectMonitor.SetEntityPositionWithReset(player, vector);
				}
				else
				{
					ExtVehicle extVehicle = entity as ExtVehicle;
					if (extVehicle == null && entity is Vehicle vehicle)
					{
						extVehicle = ExtVehicle.FromVehicle(vehicle);
					}
					if (extVehicle != null && extVehicle.Exists)
					{
						VehicleSlapperDetectMonitor.BeforeServerMovedVehicle(extVehicle);
					}
					NAPI.Entity.SetEntityPosition(entity, vector);
				}
				NAPI.Entity.SetEntityRotation(entity, new Vector3(0f, 0f, Heading));
				if (entity is ExtVehicle { Exists: not false } extVehicle2)
				{
					VehicleSlapperDetectMonitor.AfterServerMovedVehicle(extVehicle2);
				}
				else if (entity is Vehicle vehicle2)
				{
					ExtVehicle extVehicle3 = ExtVehicle.FromVehicle(vehicle2);
					if (extVehicle3 != null && extVehicle3.Exists)
					{
						VehicleSlapperDetectMonitor.AfterServerMovedVehicle(extVehicle3);
					}
				}
			}
		}, "Set", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\VehicleMarket\\Classes\\Position.cs", 46);
	}
}
