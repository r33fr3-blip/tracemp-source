using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GTANetworkAPI;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.CustomEvents.Generated.Payloads;
using NeptuneEvo.Fractions;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Handles;
using NeptuneEvo.Organizations;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Organizations.Table.Vehicle;
using NeptuneEvo.VehicleData.LocalData;
using NeptuneEvo.VehicleData.LocalData.Models;

namespace NeptuneEvo.Table.Vehicle;

public static class VehicleHubBuilder
{
	private sealed class HubGroup
	{
		public string? Model { get; set; }

		public int MinRank { get; set; }

		public int TotalAmount { get; set; }

		public int AvailableAmount { get; set; }

		public string Type => MapVehicleType(Model);

		public List<ClientTableVehiclesHubInstancePayload> Instances { get; } = new List<ClientTableVehiclesHubInstancePayload>();
	}

	private static readonly string[] TypeOrder = new string[12]
	{
		"SUPER", "SPORT", "SEDAN", "MUSCLE", "SUV", "OFF_ROAD", "VAN", "SERVICE", "MOTO", "HELI",
		"PLANE", "BOAT"
	};

	public static ClientTableVehiclesHubPayload BuildPayload(ExtPlayer player, FractionData fractionData, int playerRank)
	{
		Dictionary<string, HubGroup> dictionary = new Dictionary<string, HubGroup>(StringComparer.OrdinalIgnoreCase);
		foreach (KeyValuePair<string, FractionVehicleData> vehicle in fractionData.Vehicles)
		{
			string key = vehicle.Key;
			FractionVehicleData value = vehicle.Value;
			string model = value.model;
			if (fractionData.Id != 17 || (!model.Equals("SUBMERSIBLE", StringComparison.OrdinalIgnoreCase) && !model.Equals("THRUSTER", StringComparison.OrdinalIgnoreCase)))
			{
				if (!dictionary.TryGetValue(model, out var value2))
				{
					value2 = (dictionary[model] = new HubGroup
					{
						Model = model,
						MinRank = value.rank
					});
				}
				else if (value.rank < value2.MinRank)
				{
					value2.MinRank = value.rank;
				}
				value2.TotalAmount++;
				ExtVehicle vehicleToNumber = NeptuneEvo.VehicleData.LocalData.Repository.GetVehicleToNumber(VehicleAccess.Fraction, key);
				bool flag = playerRank >= value.rank;
				if (flag && vehicleToNumber != null && IsVehicleFree(vehicleToNumber, playerRank))
				{
					value2.AvailableAmount++;
				}
				value2.Instances.Add(new ClientTableVehiclesHubInstancePayload
				{
					number = key,
					isEvacuation = ((vehicleToNumber != null) & flag),
					isGps = ((vehicleToNumber != null) & flag)
				});
			}
		}
		List<ClientTableVehiclesHubVehiclePayload> vehicles = (from g in dictionary.Values.OrderBy((HubGroup g) =>
			{
				int num = Array.IndexOf(TypeOrder, g.Type);
				return (num < 0) ? TypeOrder.Length : num;
			}).ThenBy((HubGroup g) => g.Model, StringComparer.OrdinalIgnoreCase)
			select new ClientTableVehiclesHubVehiclePayload
			{
				model = g.Model,
				rank = g.MinRank,
				rankName = NeptuneEvo.Fractions.Manager.GetFractionRankName(fractionData.Id, g.MinRank),
				availableAmount = g.AvailableAmount,
				totalAmount = g.TotalAmount,
				type = g.Type,
				onlineId = (g.AvailableAmount <= 0),
				instances = g.Instances
			}).ToList();
		return new ClientTableVehiclesHubPayload
		{
			vehicles = vehicles,
			types = DistinctOrderedTypes(vehicles),
			playerRank = playerRank
		};
	}

	public static ClientTableVehiclesHubPayload BuildPayload(ExtPlayer player, OrganizationData organizationData, int playerRank)
	{
		Dictionary<string, HubGroup> dictionary = new Dictionary<string, HubGroup>(StringComparer.OrdinalIgnoreCase);
		foreach (KeyValuePair<string, OrganizationVehicleData> vehicle in organizationData.Vehicles)
		{
			string key = vehicle.Key;
			OrganizationVehicleData value = vehicle.Value;
			string model = value.model;
			if (playerRank >= value.rank)
			{
				bool flag = Ticket.IsVehicleTickets(key, VehicleTicketType.Organization);
				ExtVehicle vehicleToNumber = NeptuneEvo.VehicleData.LocalData.Repository.GetVehicleToNumber(VehicleAccess.Organization, key);
				VehicleLocalData vehicleLocalData = (((object)vehicleToNumber != null) ? vehicleToNumber.GetVehicleLocalData() : null);
				bool value2 = vehicleLocalData != null && vehicleLocalData.Access == VehicleAccess.OrganizationGarage;
				bool flag2 = vehicleToNumber != null && vehicleLocalData != null && vehicleLocalData.Access == VehicleAccess.Organization;
				if (!dictionary.TryGetValue(model, out var value3))
				{
					value3 = (dictionary[model] = new HubGroup
					{
						Model = model,
						MinRank = value.rank
					});
				}
				else if (value.rank < value3.MinRank)
				{
					value3.MinRank = value.rank;
				}
				value3.TotalAmount++;
				bool flag3 = vehicleToNumber != null && !flag && IsVehicleFree(vehicleToNumber, playerRank);
				if (flag3)
				{
					value3.AvailableAmount++;
				}
				string owner = "";
				if (value.ownerUuid > 0 && Main.PlayerNames.TryGetValue(value.ownerUuid, out string value4) && !string.IsNullOrEmpty(value4))
				{
					owner = value4;
				}
				value3.Instances.Add(new ClientTableVehiclesHubInstancePayload
				{
					number = key,
					isEvacuation = (flag2 & flag3),
					isGps = (flag2 && playerRank >= value.rank),
					inGarage = value2,
					ownerUuid = value.ownerUuid,
					owner = owner,
					incomePercent = Math.Max(0, Math.Min(25, value.incomePercent)),
					rank = value.rank
				});
			}
		}
		List<ClientTableVehiclesHubVehiclePayload> vehicles = dictionary.Values.OrderBy((HubGroup g) =>
		{
			int num = Array.IndexOf(TypeOrder, g.Type);
			return (num < 0) ? TypeOrder.Length : num;
		}).ThenBy((HubGroup g) => g.Model, StringComparer.OrdinalIgnoreCase).Select((HubGroup g) =>
		{
			ClientTableVehiclesHubInstancePayload clientTableVehiclesHubInstancePayload = g.Instances.FirstOrDefault();
			return new ClientTableVehiclesHubVehiclePayload
			{
				model = g.Model,
				rank = g.MinRank,
				rankName = NeptuneEvo.Organizations.Manager.GetOrganizationRankName(organizationData.Id, g.MinRank),
				availableAmount = g.AvailableAmount,
				totalAmount = g.TotalAmount,
				type = g.Type,
				onlineId = (g.AvailableAmount <= 0),
				fuelType = (ResolveFuelType(g.Model) ?? ""),
				owner = (clientTableVehiclesHubInstancePayload?.owner ?? ""),
				incomePercent = (clientTableVehiclesHubInstancePayload?.incomePercent).GetValueOrDefault(),
				instances = g.Instances
			};
		})
			.ToList();
		return new ClientTableVehiclesHubPayload
		{
			vehicles = vehicles,
			types = DistinctOrderedTypes(vehicles),
			playerRank = playerRank
		};
	}

	public static bool TrySpawn(ExtPlayer player, FractionData fractionData, int playerRank, string model, out string? error)
	{
		error = null;
		if (string.IsNullOrWhiteSpace(model))
		{
			error = "Некорректная модель";
			return false;
		}
		List<KeyValuePair<string, FractionVehicleData>> list = (from v in fractionData.Vehicles
			where v.Value.model.Equals(model, StringComparison.OrdinalIgnoreCase)
			where playerRank >= v.Value.rank
			select v).ToList();
		if (list.Count == 0)
		{
			error = "Недостаточно прав";
			return false;
		}
		ExtVehicle extVehicle = null;
		foreach (KeyValuePair<string, FractionVehicleData> item in list)
		{
			ExtVehicle vehicleToNumber = NeptuneEvo.VehicleData.LocalData.Repository.GetVehicleToNumber(VehicleAccess.Fraction, item.Key);
			if (!(vehicleToNumber == null) && IsVehicleFree(vehicleToNumber, playerRank) && extVehicle == null)
			{
				extVehicle = vehicleToNumber;
			}
		}
		if (extVehicle == null)
		{
			error = "Все машины заняты";
			return false;
		}
		ClientEvents.createWaypoint(player, extVehicle.Position.X, extVehicle.Position.Y);
		return true;
	}

	public static async Task<(bool Ok, string? Error, bool DeliveredToParking)> TrySpawnOrganizationAsync(ExtPlayer player, OrganizationData organizationData, int playerRank, string model)
	{
		if (string.IsNullOrWhiteSpace(model))
		{
			return (Ok: false, Error: "Некорректная модель", DeliveredToParking: false);
		}
		List<KeyValuePair<string, OrganizationVehicleData>> list = (from v in organizationData.Vehicles
			where v.Value.model.Equals(model, StringComparison.OrdinalIgnoreCase)
			where playerRank >= v.Value.rank
			where !Ticket.IsVehicleTickets(v.Key, VehicleTicketType.Organization)
			select v).ToList();
		if (list.Count == 0)
		{
			return (Ok: false, Error: "Недостаточно прав", DeliveredToParking: false);
		}
		foreach (KeyValuePair<string, OrganizationVehicleData> item2 in list)
		{
			ExtVehicle veh = NeptuneEvo.VehicleData.LocalData.Repository.GetVehicleToNumber(VehicleAccess.Organization, item2.Key);
			if (!(veh == null) && IsVehicleFree(veh, playerRank))
			{
				VehicleLocalData? vehicleLocalData = veh.GetVehicleLocalData();
				if (vehicleLocalData != null && vehicleLocalData.Access == VehicleAccess.OrganizationGarage)
				{
					var (flag, item) = await NeptuneEvo.Organizations.Table.Vehicle.Repository.DeliverGarageVehicleToParkingAsync(player, organizationData, playerRank, item2.Key).ConfigureAwait(continueOnCapturedContext: false);
					return (Ok: flag, Error: item, DeliveredToParking: flag);
				}
				(float X, float Y) gps = await Trigger.RunOnMainThreadAsync(() => (X: veh.Position.X, Y: veh.Position.Y), "TrySpawnOrganizationAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Table\\Vehicle\\VehicleHubBuilder.cs", 242).ConfigureAwait(continueOnCapturedContext: false);
				await Trigger.RunOnMainThreadAsync(() =>
				{
					ClientEvents.createWaypoint(player, gps.X, gps.Y);
				}, "TrySpawnOrganizationAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Table\\Vehicle\\VehicleHubBuilder.cs", 244).ConfigureAwait(continueOnCapturedContext: false);
				return (Ok: true, Error: null, DeliveredToParking: false);
			}
		}
		return (Ok: false, Error: "Все машины заняты", DeliveredToParking: false);
	}

	private static List<string> DistinctOrderedTypes(List<ClientTableVehiclesHubVehiclePayload> vehicles)
	{
		return (from v in vehicles
			select v.type into t
			where !string.IsNullOrEmpty(t)
			select t).Distinct().OrderBy((string t) =>
		{
			int num = Array.IndexOf(TypeOrder, t);
			return (num < 0) ? TypeOrder.Length : num;
		}).ToList();
	}

	private static bool IsVehicleFree(ExtVehicle vehicle, int playerRank)
	{
		VehicleLocalData vehicleLocalData = vehicle.GetVehicleLocalData();
		if (vehicleLocalData == null)
		{
			return false;
		}
		if (playerRank < vehicleLocalData.MinRank)
		{
			return false;
		}
		if (vehicleLocalData.Occupants != null)
		{
			return vehicleLocalData.Occupants.Count == 0;
		}
		return true;
	}

	private static string ResolveFuelType(string? model)
	{
		if (string.IsNullOrWhiteSpace(model))
		{
			return "Regular";
		}
		BusinessManager.VehInfoData vehInfoData = BusinessManager.GetVehInfoData(model);
		if (vehInfoData != null && !string.IsNullOrWhiteSpace(vehInfoData.fuel))
		{
			return vehInfoData.fuel;
		}
		return "Regular";
	}

	private static string MapVehicleType(string? model)
	{
		try
		{
			if (string.IsNullOrWhiteSpace(model))
			{
				return "SEDAN";
			}
			VehicleHash model2 = NAPI.Util.VehicleNameToModel(model);
			return NAPI.Vehicle.GetVehicleClass(model2) switch
			{
				14 => "BOAT", 
				15 => "HELI", 
				16 => "PLANE", 
				8 => "MOTO", 
				9 => "OFF_ROAD", 
				7 => "SUPER", 
				6 => "SPORT", 
				5 => "SPORT", 
				4 => "MUSCLE", 
				2 => "SUV", 
				12 => "VAN", 
				17 => "SERVICE", 
				18 => "SERVICE", 
				_ => "SEDAN", 
			};
		}
		catch
		{
			return "SEDAN";
		}
	}
}
