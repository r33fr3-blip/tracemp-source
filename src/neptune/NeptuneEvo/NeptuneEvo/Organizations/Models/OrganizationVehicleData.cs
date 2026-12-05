using System;
using System.Linq;
using System.Threading;
using Database;
using LinqToDB;
using NeptuneEvo.Debugs;
using NeptuneEvo.VehicleData.Models;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Organizations.Models;

public class OrganizationVehicleData
{
	private static readonly nLog Log = new nLog("OrganizationVehicleData");

	public string model = "";

	public int rank;

	public byte garageId;

	public float dirt;

	public int petrol;

	public int mileage;

	public int incomePercent;

	public int ownerUuid;

	public VehicleCustomization? customization;

	public OrganizationVehicleData(string model, int rank, byte garageId, float dirt, int petrol, VehicleCustomization? customization, int mileage = 0, int incomePercent = 0, int ownerUuid = 0)
	{
		this.model = model;
		this.rank = rank;
		this.garageId = garageId;
		this.dirt = dirt;
		this.petrol = petrol;
		this.mileage = mileage;
		this.incomePercent = incomePercent;
		this.ownerUuid = ownerUuid;
		this.customization = customization;
	}

	public void SaveCustomization(string number)
	{
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 1;
			try
			{
				await using ServerBD db = ServerDb.OpenMain();
				await db.Orgvehicles.Where((Orgvehicles o) => o.Number == number).Set((Orgvehicles o) => o.Components, JsonConvert.SerializeObject(customization)).UpdateAsync();
			}
			catch (Exception e)
			{
				Repository.Exception(e);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "SaveCustomization", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Models\\OrganizationVehicleData.cs", 42) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("OrganizationVehicleData admit rejected");
		}
	}
}
