using NeptuneEvo.Core;
using NeptuneEvo.Handles;
using NeptuneEvo.VehicleData.LocalData;
using NeptuneEvo.VehicleData.LocalData.Models;
using NeptuneEvo.VehicleData.Models;
using Newtonsoft.Json;

namespace NeptuneEvo.VehicleData.Data;

public static class Repository
{
	public static void SavePosition(this ExtVehicle vehicle)
	{
		if (vehicle == null)
		{
			return;
		}
		VehicleLocalData vehicleLocalData = vehicle.GetVehicleLocalData();
		if (vehicleLocalData == null || (vehicleLocalData.Access != VehicleAccess.Garage && vehicleLocalData.Access != VehicleAccess.Personal))
		{
			return;
		}
		NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumber = VehicleManager.GetVehicleToNumber(vehicleLocalData.NumberPlate);
		if (vehicleToNumber == null)
		{
			return;
		}
		VehicleLocalStateData vehicleLocalStateData = vehicle.GetVehicleLocalStateData();
		if (vehicleLocalData.Access == VehicleAccess.Garage || vehicleToNumber.Health == 0)
		{
			vehicleToNumber.Position = null;
			vehicleToNumber.Rotation = null;
			return;
		}
		vehicleToNumber.Position = JsonConvert.SerializeObject(vehicle.Position);
		vehicleToNumber.Rotation = JsonConvert.SerializeObject(vehicle.Rotation);
		if (vehicleLocalStateData != null)
		{
			vehicleToNumber.Dirt = vehicleLocalStateData.Dirt;
		}
	}
}
