using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using NeptuneEvo.Handles;
using NeptuneEvo.VehicleData.LocalData.Models;

namespace NeptuneEvo.VehicleData.LocalData;

public static class Repository
{
	public static ConcurrentDictionary<VehicleAccess, ConcurrentDictionary<string, ExtVehicle>> VehicleNumberToHandle = new ConcurrentDictionary<VehicleAccess, ConcurrentDictionary<string, ExtVehicle>>();

	public static bool IsVehicleLocalData([NotNullWhen(true)] this ExtVehicle? vehicle)
	{
		if ((object)vehicle == null)
		{
			return false;
		}
		return vehicle.VehicleLocalData != null;
	}

	public static VehicleLocalData? GetVehicleLocalData(this ExtVehicle? vehicle)
	{
		if (vehicle != null)
		{
			return vehicle.VehicleLocalData;
		}
		return null;
	}

	public static void Init()
	{
		VehicleAccess[] array = (VehicleAccess[])Enum.GetValues(typeof(VehicleAccess));
		foreach (VehicleAccess key in array)
		{
			VehicleNumberToHandle[key] = new ConcurrentDictionary<string, ExtVehicle>();
		}
	}

	public static VehicleLocalData? GetVehicleLocalDataToNumber(VehicleAccess vehicleAccess, string number)
	{
		ExtVehicle vehicleToNumber = GetVehicleToNumber(vehicleAccess, number);
		if (vehicleToNumber != null)
		{
			return vehicleToNumber.VehicleLocalData;
		}
		return null;
	}

	public static ExtVehicle? GetVehicleToNumber(VehicleAccess vehicleAccess, string number)
	{
		List<VehicleAccess> list = new List<VehicleAccess>();
		list.Add(vehicleAccess);
		if (vehicleAccess == VehicleAccess.Personal)
		{
			list.Add(VehicleAccess.Garage);
		}
		if (vehicleAccess == VehicleAccess.Organization)
		{
			list.Add(VehicleAccess.OrganizationGarage);
		}
		foreach (VehicleAccess item in list)
		{
			if (VehicleNumberToHandle.TryGetValue(item, out ConcurrentDictionary<string, ExtVehicle> value) && value.TryGetValue(number, out var value2))
			{
				return value2;
			}
		}
		return null;
	}

	public static bool IsVehicleToNumber(VehicleAccess vehicleAccess, string number)
	{
		if (GetVehicleToNumber(vehicleAccess, number) == null)
		{
			return false;
		}
		return true;
	}

	public static VehicleLocalStateData? GetVehicleLocalStateData(this ExtVehicle? vehicle)
	{
		if (vehicle != null)
		{
			return vehicle.VehicleLocalStateData;
		}
		return null;
	}

	public static void Delete(VehicleAccess vehicleAccess, string number)
	{
		List<VehicleAccess> list = new List<VehicleAccess>();
		list.Add(vehicleAccess);
		if (vehicleAccess == VehicleAccess.Personal)
		{
			list.Add(VehicleAccess.Garage);
		}
		if (vehicleAccess == VehicleAccess.Organization)
		{
			list.Add(VehicleAccess.OrganizationGarage);
		}
		foreach (VehicleAccess item in list)
		{
			if (VehicleNumberToHandle.TryGetValue(item, out ConcurrentDictionary<string, ExtVehicle> value))
			{
				value.TryRemove(number, out var _);
			}
		}
	}
}
