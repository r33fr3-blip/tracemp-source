using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using GTANetworkAPI;
using MySqlConnector;
using NeptuneEvo.Chars;
using NeptuneEvo.Core;
using NeptuneEvo.Handles;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Utils;
using NeptuneEvo.VehicleData.LocalData;
using NeptuneEvo.VehicleData.LocalData.Models;
using NeptuneEvo.VehicleData.Models;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Organizations;

public sealed class FamilyMaterialVehicles : Script
{
	public sealed class Purchase
	{
		public int Organization;

		public string Number = "";

		public string PreviousNumber = "";

		public string Model = "";

		public byte Position;

		public int Level;
	}

	private static readonly ConcurrentDictionary<int, Purchase> Vehicles = new ConcurrentDictionary<int, Purchase>();

	public static bool IsDedicated(int organization, string number)
	{
		if (Vehicles.TryGetValue(organization, out Purchase value))
		{
			return value.Number == number;
		}
		return false;
	}

	public static int Capacity(ExtVehicle vehicle)
	{
		VehicleLocalData vehicleLocalData = vehicle.GetVehicleLocalData();
		bool flag = vehicleLocalData != null;
		if (flag)
		{
			VehicleAccess access = vehicleLocalData.Access;
			bool flag2 = (uint)(access - 3) <= 1u;
			flag = flag2;
		}
		if (!flag || !Vehicles.TryGetValue(vehicleLocalData.Fraction, out Purchase value) || !(value.Number == vehicle.NumberPlate))
		{
			return 0;
		}
		if (value.Level != 3)
		{
			if (value.Level != 2)
			{
				return 10000;
			}
			return 20000;
		}
		return 40000;
	}

	public static Purchase? Capture(OrganizationData organization, string perk)
	{
		int num = ((perk == "vehicleMaterials-guardian") ? 3 : ((!(perk == "vehicleMaterials-speedo")) ? 1 : 2));
		int num2 = Array.FindIndex(organization.Used, (bool used) => !used);
		string number = Manager.GenerateNumber(organization.Id);
		string previousNumber = "";
		if (num > 1)
		{
			if (!Vehicles.TryGetValue(organization.Id, out Purchase value) || value.Level != num - 1)
			{
				return null;
			}
			num2 = value.Position;
			previousNumber = value.Number;
		}
		if (num2 < 0 || num2 >= organization.Used.Length || VehicleManager.GetVehicleToNumber(number) != null)
		{
			return null;
		}
		return new Purchase
		{
			Organization = organization.Id,
			Number = number,
			Position = (byte)num2,
			PreviousNumber = previousNumber,
			Level = num,
			Model = num switch
			{
				2 => "speedo", 
				3 => "guardian", 
				_ => "bobcatxl", 
			}
		};
	}

	private static bool CanProject(Purchase purchase)
	{
		return VehicleWorldSnapshotCache.CaptureGeneration().Vehicles.Where((ExtVehicle vehicle) => vehicle.Exists && vehicle.NumberPlate == ((purchase.PreviousNumber.Length > 0) ? purchase.PreviousNumber : purchase.Number)).All((ExtVehicle vehicle) =>
		{
			if (vehicle.Dimension != 0)
			{
				VehicleLocalData? vehicleLocalData = vehicle.GetVehicleLocalData();
				if (vehicleLocalData != null && vehicleLocalData.Access == VehicleAccess.OrganizationGarage)
				{
					return !NAPI.Pools.GetAllPlayers().Any((GTANetworkAPI.Player player) => player.Vehicle == vehicle);
				}
			}
			return false;
		});
	}

	public static async Task<List<ItemLedger.MutationSnap>?> CommitAsync(MySqlConnection connection, MySqlTransaction tx, OrganizationData organization, Purchase purchase)
	{
		await SqlTransactionTables.RequireInnoDbAsync(connection, tx, SqlExecutionScope.CurrentToken, "orgvehicles", "family_material_vehicles", "items_data").ConfigureAwait(continueOnCapturedContext: false);
		if (!(await Trigger.RunOnMainThreadAsync(() => CanProject(purchase) && (purchase.Level > 1 || (!organization.Used[purchase.Position] && !organization.Vehicles.ContainsKey(purchase.Number))), "CommitAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\FamilyMaterialVehicles.cs", 65).ConfigureAwait(continueOnCapturedContext: false)))
		{
			return null;
		}
		using MySqlCommand occupied = new MySqlCommand("SELECT COUNT(*) FROM orgvehicles WHERE Number=@number", connection, tx);
		occupied.Parameters.AddWithValue("@number", purchase.Number);
		if (Convert.ToInt32(await occupied.ExecuteScalarAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false)) != 0)
		{
			return null;
		}
		List<ItemLedger.MutationSnap> snaps = new List<ItemLedger.MutationSnap>();
		if (purchase.PreviousNumber.Length > 0)
		{
			string bag = VehicleManager.GetVehicleToInventory(purchase.PreviousNumber);
			List<ItemLedger.SlotSnap> rows = await ItemLedger.LoadSlotsForUpdateAsync(connection, tx, bag, "vehicle", includeInvalidSlots: true, includeRamOccupancy: false).ConfigureAwait(continueOnCapturedContext: false);
			List<ItemLedger.MutationSnap> list = snaps;
			list.AddRange(await FamilyWarehouses.EmptyContainersAsync(connection, tx, rows, new HashSet<string>(StringComparer.Ordinal) { bag }).ConfigureAwait(continueOnCapturedContext: false));
			list = snaps;
			list.AddRange(await ItemLedger.PurgeBagAsync(connection, tx, bag).ConfigureAwait(continueOnCapturedContext: false));
		}
		string value = JsonConvert.SerializeObject(new VehicleCustomization
		{
			PrimColor = new Color(40, 40, 40),
			SecColor = new Color(40, 40, 40)
		});
		using MySqlCommand car = new MySqlCommand((purchase.Level == 1) ? "INSERT INTO orgvehicles(Organization,Number,Model,Position,Rank,Components,Dirt,Petrol,Mileage,income_percent,owner_uuid) SELECT @id,@number,@model,@position,0,@components,0,100,0,0,0 WHERE NOT EXISTS(SELECT 1 FROM orgvehicles WHERE Number=@number)" : "UPDATE orgvehicles SET Number=@number,Model=@model,Components=@components,Dirt=0,Petrol=100,Mileage=0 WHERE Organization=@id AND Number=@oldNumber AND Position=@position", connection, tx);
		car.Parameters.AddWithValue("@id", purchase.Organization);
		car.Parameters.AddWithValue("@number", purchase.Number);
		car.Parameters.AddWithValue("@model", purchase.Model);
		car.Parameters.AddWithValue("@position", purchase.Position);
		car.Parameters.AddWithValue("@oldNumber", purchase.PreviousNumber);
		car.Parameters.AddWithValue("@components", value);
		if (await car.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false) != 1)
		{
			return null;
		}
		using MySqlCommand owned = new MySqlCommand((purchase.Level == 1) ? "INSERT INTO family_material_vehicles(organization_id,number,position,level) VALUES(@id,@number,@position,@level)" : "UPDATE family_material_vehicles SET number=@number,level=@level WHERE organization_id=@id AND number=@oldNumber AND level=@previous", connection, tx);
		owned.Parameters.AddWithValue("@id", purchase.Organization);
		owned.Parameters.AddWithValue("@number", purchase.Number);
		owned.Parameters.AddWithValue("@position", purchase.Position);
		owned.Parameters.AddWithValue("@level", purchase.Level);
		owned.Parameters.AddWithValue("@previous", purchase.Level - 1);
		owned.Parameters.AddWithValue("@oldNumber", purchase.PreviousNumber);
		if (await owned.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false) != 1)
		{
			return null;
		}
		await EconomyEffects.EnqueueInTransaction(connection, tx, 0uL, "family_material_vehicle", "family:material_vehicle:" + Guid.NewGuid().ToString("N"), JsonConvert.SerializeObject(purchase)).ConfigureAwait(continueOnCapturedContext: false);
		return snaps;
	}

	private static void Project(Purchase purchase)
	{
		OrganizationData organizationData = Manager.GetOrganizationData(purchase.Organization) ?? throw new InvalidOperationException("Family not loaded");
		if (organizationData.Vehicles.TryGetValue(purchase.Number, out OrganizationVehicleData value) && value.model == purchase.Model)
		{
			Vehicles[purchase.Organization] = purchase;
			return;
		}
		if (!CanProject(purchase))
		{
			throw new InvalidOperationException("Material vehicle must be parked");
		}
		foreach (ExtVehicle item in VehicleWorldSnapshotCache.CaptureGeneration().Vehicles.Where((ExtVehicle vehicle) => vehicle.Exists && (vehicle.NumberPlate == purchase.Number || vehicle.NumberPlate == purchase.PreviousNumber)))
		{
			VehicleStreaming.DeleteVehicle(item);
		}
		if (purchase.PreviousNumber.Length > 0)
		{
			organizationData.Vehicles.Remove(purchase.PreviousNumber);
		}
		OrganizationVehicleData organizationVehicleData = new OrganizationVehicleData(purchase.Model, value?.rank ?? 0, purchase.Position, 0f, 100, new VehicleCustomization
		{
			PrimColor = new Color(40, 40, 40),
			SecColor = new Color(40, 40, 40)
		});
		organizationData.Vehicles[purchase.Number] = organizationVehicleData;
		organizationData.Used[purchase.Position] = true;
		Vehicles[purchase.Organization] = purchase;
		Manager.SpawnOrganizationCar(purchase.Organization, purchase.Number, organizationVehicleData);
	}

	public static void BootBlocking()
	{
		using MySqlCommand command = new MySqlCommand("SELECT f.organization_id,f.number,f.position,f.level,v.Model FROM family_material_vehicles f JOIN orgvehicles v ON v.Organization=f.organization_id AND v.Number=f.number");
		using DataTable dataTable = MySQL.QueryRead(command);
		if (dataTable == null)
		{
			throw new InvalidOperationException("Family material vehicles load failed");
		}
		foreach (DataRow item in dataTable.Rows.Cast<DataRow>())
		{
			Purchase purchase = new Purchase
			{
				Organization = Convert.ToInt32(item[0]),
				Number = Convert.ToString(item[1]),
				Position = Convert.ToByte(item[2]),
				Level = Convert.ToInt32(item[3]),
				Model = Convert.ToString(item[4])
			};
			Vehicles[purchase.Organization] = purchase;
		}
	}

	[ServerEvent(Event.ResourceStart)]
	public void Start()
	{
		if (ServerBootCoordinator.DeferResourceStart("Organizations.FamilyMaterialVehicles.Start", Start))
		{
			return;
		}
		EconomyEffects.Register("family:material_vehicle:", async (string? payload) =>
		{
			Purchase purchase = JsonConvert.DeserializeObject<Purchase>(payload ?? "") ?? throw new InvalidOperationException("Invalid material vehicle projection");
			await Trigger.RunOnMainThreadAsync(() =>
			{
				Project(purchase);
			}, "Start", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\FamilyMaterialVehicles.cs", 140).ConfigureAwait(continueOnCapturedContext: false);
		});
	}
}
