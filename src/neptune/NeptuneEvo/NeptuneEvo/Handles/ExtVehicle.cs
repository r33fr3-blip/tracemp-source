using GTANetworkAPI;
using NeptuneEvo.Core;
using NeptuneEvo.VehicleData.LocalData.Models;

namespace NeptuneEvo.Handles;

public class ExtVehicle : Vehicle
{
	public VehicleLocalData? VehicleLocalData;

	public VehicleLocalStateData? VehicleLocalStateData;

	public ExtVehicle(NetHandle handle)
		: base(handle)
	{
	}

	public new void SetSharedData(string key, object? value)
	{
		Trigger.SetSharedData(this, key, value);
	}

	public void SetVehicleLocalData(VehicleLocalData vehicleLocalData)
	{
		VehicleLocalData = vehicleLocalData;
	}

	public void SetVehicleLocalStateData(VehicleLocalStateData vehicleLocalStateData)
	{
		VehicleLocalStateData = vehicleLocalStateData;
	}

	public static ExtVehicle? FromVehicle(Vehicle vehicle)
	{
		if (vehicle == null || !vehicle.Exists)
		{
			return null;
		}
		if (vehicle is ExtVehicle result)
		{
			return result;
		}
		ExtVehicle byHandle = VehicleWorldSnapshotCache.GetByHandle(vehicle.Handle.Value);
		if (byHandle != null)
		{
			return byHandle;
		}
		ExtVehicle byValue = VehicleWorldSnapshotCache.GetByValue(vehicle.Value);
		if (byValue != null)
		{
			return byValue;
		}
		try
		{
			ExtVehicle extVehicle = new ExtVehicle(vehicle.Handle);
			VehicleWorldSnapshotCache.Register(extVehicle);
			return extVehicle;
		}
		catch
		{
			return null;
		}
	}

	public static ExtVehicle? CreateExtVehicle(uint model, Vector3 pos, float rot, int color1, int color2, string numberPlate = "", byte alpha = byte.MaxValue, bool locked = false, bool engine = false, uint dimension = 0u)
	{
		try
		{
			ExtVehicle extVehicle = FromVehicle(NAPI.Vehicle.CreateVehicle(model, pos, rot, color1, color2, numberPlate, alpha, locked, engine, dimension));
			if (extVehicle != null)
			{
				VehicleWorldSnapshotCache.Register(extVehicle);
			}
			return extVehicle;
		}
		catch
		{
			return null;
		}
	}
}
