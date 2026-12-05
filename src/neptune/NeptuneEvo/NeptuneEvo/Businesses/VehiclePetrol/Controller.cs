using System;
using GTANetworkAPI;
using NeptuneEvo.Businesses.VehiclePetrol.Configs;
using NeptuneEvo.Businesses.VehiclePetrol.Enums;
using NeptuneEvo.Core;
using NeptuneEvo.Fractions;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Handles;
using NeptuneEvo.Organizations;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.VehicleData.LocalData;
using NeptuneEvo.VehicleData.LocalData.Models;
using NeptuneEvo.VehicleData.Models;

namespace NeptuneEvo.Businesses.VehiclePetrol;

public class Controller : Script
{
	public static VehiclesPetrolConfig Config = new VehiclesPetrolConfig();

	public static bool CanRefuel(ExtVehicle vehicle, PetrolType petrolType, string? modelName = null)
	{
		if (!Config.IsEnabled)
		{
			return true;
		}
		return GetValidPetrol(vehicle, modelName) == petrolType;
	}

	public static PetrolType GetValidPetrol(ExtVehicle vehicle, string? modelName = null)
	{
		VehicleLocalData vehicleLocalData = vehicle.GetVehicleLocalData();
		if (vehicleLocalData != null)
		{
			string text = vehicleLocalData.NumberPlate ?? "";
			switch (vehicleLocalData.Access)
			{
			case VehicleAccess.Fraction:
			{
				FractionData fractionData = NeptuneEvo.Fractions.Manager.GetFractionData(vehicleLocalData.Fraction);
				if (fractionData == null)
				{
					return Config.DefaultType;
				}
				if (!fractionData.Vehicles.TryGetValue(text, out FractionVehicleData value2))
				{
					return Config.DefaultType;
				}
				BusinessManager.VehInfoData vehInfoData4 = BusinessManager.GetVehInfoData(value2.model);
				if (vehInfoData4 == null)
				{
					return Config.DefaultType;
				}
				if (vehInfoData4 != null && Enum.TryParse<PetrolType>(vehInfoData4.fuel, out var result4))
				{
					return result4;
				}
				return Config.DefaultType;
			}
			case VehicleAccess.Garage:
			case VehicleAccess.Personal:
			{
				string text2 = VehicleManager.GetVehicleToNumberCached(text)?.Model;
				if (string.IsNullOrEmpty(text2) && VehicleManager.TryGetVehicleMeta(text, out VehicleMeta meta) && meta != null)
				{
					text2 = meta.Model;
				}
				if (string.IsNullOrEmpty(text2))
				{
					return Config.DefaultType;
				}
				BusinessManager.VehInfoData vehInfoData3 = BusinessManager.GetVehInfoData(text2);
				if (vehInfoData3 == null)
				{
					return Config.DefaultType;
				}
				if (vehInfoData3 != null && Enum.TryParse<PetrolType>(vehInfoData3.fuel, out var result3))
				{
					return result3;
				}
				return Config.DefaultType;
			}
			case VehicleAccess.Organization:
			case VehicleAccess.OrganizationGarage:
			{
				OrganizationData organizationData = NeptuneEvo.Organizations.Manager.GetOrganizationData(vehicleLocalData.Fraction);
				if (organizationData == null)
				{
					return Config.DefaultType;
				}
				if (!organizationData.Vehicles.TryGetValue(text, out OrganizationVehicleData value))
				{
					return Config.DefaultType;
				}
				BusinessManager.VehInfoData vehInfoData2 = BusinessManager.GetVehInfoData(value.model);
				if (vehInfoData2 == null)
				{
					return Config.DefaultType;
				}
				if (vehInfoData2 != null && Enum.TryParse<PetrolType>(vehInfoData2.fuel, out var result2))
				{
					return result2;
				}
				return Config.DefaultType;
			}
			default:
			{
				if (string.IsNullOrEmpty(modelName))
				{
					return Config.DefaultType;
				}
				BusinessManager.VehInfoData vehInfoData = BusinessManager.GetVehInfoData(modelName);
				if (vehInfoData == null)
				{
					return Config.DefaultType;
				}
				if (vehInfoData != null && Enum.TryParse<PetrolType>(vehInfoData.fuel, out var result))
				{
					return result;
				}
				return Config.DefaultType;
			}
			}
		}
		return Config.DefaultType;
	}

	public static PetrolType GetValidPetrolNumber(string Number)
	{
		NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumber = VehicleManager.GetVehicleToNumber(Number);
		if (vehicleToNumber == null)
		{
			return Config.DefaultType;
		}
		BusinessManager.VehInfoData vehInfoData = BusinessManager.GetVehInfoData(vehicleToNumber.Model ?? "");
		if (vehInfoData != null && Enum.TryParse<PetrolType>(vehInfoData.fuel, out var result))
		{
			return result;
		}
		return Config.DefaultType;
	}
}
