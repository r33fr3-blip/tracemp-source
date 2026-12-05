using System;
using GTANetworkAPI;
using NeptuneEvo.Chars;
using NeptuneEvo.Core;
using NeptuneEvo.Fractions;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.SupplyRequests;
using NeptuneEvo.Handles;
using NeptuneEvo.Organizations;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.VehicleData.LocalData;
using NeptuneEvo.VehicleData.LocalData.Models;
using NeptuneEvo.VehicleData.Models;
using Redage.SDK;

namespace NeptuneEvo.VehicleModel;

internal class vMain : Script
{
	private static readonly nLog Log = new nLog("VehicleModel.Main");

	public static int GetMaxSlots(ExtVehicle vehicle)
	{
		VehicleLocalData vehicleLocalData = vehicle.GetVehicleLocalData();
		if (MaterialCargoTransfer.IsTransport(vehicle) || (vehicleLocalData != null && vehicleLocalData.Access == VehicleAccess.Fraction && vehicleLocalData.Fraction == 14 && MaterialSupplyRules.IsAircraft(vehicle.Model)))
		{
			return Math.Max(NeptuneEvo.Chars.Repository.InventoryMaxSlots["vehicle"], MaterialSupplyRules.VehicleCapacity(vehicle) / 200);
		}
		if (vehicleLocalData != null)
		{
			switch (vehicleLocalData.Access)
			{
			case VehicleAccess.Fraction:
			{
				FractionData fractionData = NeptuneEvo.Fractions.Manager.GetFractionData(vehicleLocalData.Fraction);
				if (fractionData == null)
				{
					return NeptuneEvo.Chars.Repository.InventoryMaxSlots["vehicle"];
				}
				if (!fractionData.Vehicles.TryGetValue(vehicle.NumberPlate, out FractionVehicleData value))
				{
					return NeptuneEvo.Chars.Repository.InventoryMaxSlots["vehicle"];
				}
				return BusinessManager.GetVehInfoData(value.model)?.kg ?? NeptuneEvo.Chars.Repository.InventoryMaxSlots["vehicle"];
			}
			case VehicleAccess.Garage:
			case VehicleAccess.Personal:
			{
				NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumber = VehicleManager.GetVehicleToNumber(vehicle.NumberPlate);
				if (vehicleToNumber == null)
				{
					return NeptuneEvo.Chars.Repository.InventoryMaxSlots["vehicle"];
				}
				return BusinessManager.GetVehInfoData(vehicleToNumber.Model ?? "")?.kg ?? NeptuneEvo.Chars.Repository.InventoryMaxSlots["vehicle"];
			}
			case VehicleAccess.Organization:
			case VehicleAccess.OrganizationGarage:
			{
				OrganizationData organizationData = NeptuneEvo.Organizations.Manager.GetOrganizationData(vehicleLocalData.Fraction);
				if (organizationData == null)
				{
					return NeptuneEvo.Chars.Repository.InventoryMaxSlots["vehicle"];
				}
				if (!organizationData.Vehicles.TryGetValue(vehicle.NumberPlate, out OrganizationVehicleData value2))
				{
					return NeptuneEvo.Chars.Repository.InventoryMaxSlots["vehicle"];
				}
				return BusinessManager.GetVehInfoData(value2.model)?.kg ?? NeptuneEvo.Chars.Repository.InventoryMaxSlots["vehicle"];
			}
			default:
			{
				BusinessManager.VehInfoData vehInfoData = BusinessManager.GetVehInfoData(vehicle.Model.ToString());
				if (vehInfoData == null)
				{
					return NeptuneEvo.Chars.Repository.InventoryMaxSlots["vehicle"];
				}
				return vehInfoData?.kg ?? NeptuneEvo.Chars.Repository.InventoryMaxSlots["vehicle"];
			}
			}
		}
		return NeptuneEvo.Chars.Repository.InventoryMaxSlots["vehicle"];
	}

	public static string GetName(ExtVehicle vehicle)
	{
		VehicleLocalData vehicleLocalData = vehicle.GetVehicleLocalData();
		if (vehicleLocalData != null)
		{
			switch (vehicleLocalData.Access)
			{
			case VehicleAccess.Fraction:
			{
				FractionData fractionData = NeptuneEvo.Fractions.Manager.GetFractionData(vehicleLocalData.Fraction);
				if (fractionData == null)
				{
					return "";
				}
				if (!fractionData.Vehicles.TryGetValue(vehicle.NumberPlate, out FractionVehicleData value2))
				{
					return "";
				}
				BusinessManager.VehInfoData vehInfoData4 = BusinessManager.GetVehInfoData(value2.model);
				if (vehInfoData4 == null)
				{
					return value2.model ?? "";
				}
				return vehInfoData4.name ?? "";
			}
			case VehicleAccess.Garage:
			case VehicleAccess.Personal:
			{
				NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumber = VehicleManager.GetVehicleToNumber(vehicle.NumberPlate);
				if (vehicleToNumber == null)
				{
					return "";
				}
				BusinessManager.VehInfoData vehInfoData3 = BusinessManager.GetVehInfoData(vehicleToNumber.Model ?? "");
				if (vehInfoData3 == null)
				{
					return vehicleToNumber.Model ?? "";
				}
				return vehInfoData3.name ?? "";
			}
			case VehicleAccess.Organization:
			case VehicleAccess.OrganizationGarage:
			{
				OrganizationData organizationData = NeptuneEvo.Organizations.Manager.GetOrganizationData(vehicleLocalData.Fraction);
				if (organizationData == null)
				{
					return "";
				}
				if (!organizationData.Vehicles.TryGetValue(vehicle.NumberPlate, out OrganizationVehicleData value))
				{
					return "";
				}
				BusinessManager.VehInfoData vehInfoData2 = BusinessManager.GetVehInfoData(value.model);
				if (vehInfoData2 == null)
				{
					return value.model ?? "";
				}
				return vehInfoData2.name ?? "";
			}
			default:
			{
				BusinessManager.VehInfoData vehInfoData = BusinessManager.GetVehInfoData(vehicle.Model.ToString());
				if (vehInfoData == null)
				{
					return "";
				}
				if (vehInfoData == null)
				{
					return "";
				}
				return vehInfoData.name ?? "";
			}
			}
		}
		return "";
	}
}
