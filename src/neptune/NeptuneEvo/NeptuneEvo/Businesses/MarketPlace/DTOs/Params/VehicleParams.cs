using NeptuneEvo.Businesses.VehiclePetrol;
using NeptuneEvo.Core;
using NeptuneEvo.VehicleData.Models;
using Newtonsoft.Json;

namespace NeptuneEvo.Businesses.MarketPlace.DTOs.Params;

public class VehicleParams : ParamsBase
{
	public class TuningData
	{
		[JsonProperty("engine")]
		public int Engine { get; set; }

		[JsonProperty("brakes")]
		public int Brakes { get; set; }

		[JsonProperty("transmission")]
		public int Transmission { get; set; }

		[JsonProperty("turbo")]
		public int Turbo { get; set; }
	}

	[JsonProperty("id")]
	public int Id { get; set; }

	[JsonProperty("model")]
	public string? Model { get; set; }

	[JsonProperty("modelName")]
	public string? ModelName { get; set; }

	[JsonProperty("numberPlate")]
	public string? NumberPlate { get; set; }

	[JsonProperty("cost")]
	public int Cost { get; set; }

	[JsonProperty("motorShow")]
	public string? MotorShow { get; set; }

	[JsonProperty("mileage")]
	public int Mileage { get; set; }

	[JsonProperty("capacity")]
	public int Capacity { get; set; }

	[JsonProperty("gas")]
	public string? Gas { get; set; }

	[JsonProperty("tuning")]
	public TuningData? Tuning { get; set; }

	public VehicleParams(string? data)
		: base(data)
	{
		if (!int.TryParse(data, out var result))
		{
			return;
		}
		Id = result;
		NeptuneEvo.VehicleData.Models.VehicleData vehicleToAutoId = VehicleManager.GetVehicleToAutoId(Id);
		string text = vehicleToAutoId?.Model;
		string text2 = vehicleToAutoId?.Number;
		if (vehicleToAutoId == null && VehicleManager.TryGetVehicleModelBySqlId(Id, out string model, out string number))
		{
			text = model;
			text2 = number;
		}
		if (string.IsNullOrEmpty(text) && string.IsNullOrEmpty(text2))
		{
			return;
		}
		Model = text;
		NumberPlate = text2;
		BusinessManager.VehInfoData vehInfoData = BusinessManager.GetVehInfoData(Model ?? "");
		if (vehInfoData == null)
		{
			ModelName = Model;
			MotorShow = "";
			Capacity = 70;
		}
		else
		{
			ModelName = vehInfoData.name;
			Capacity = vehInfoData.kg;
			switch ((int)vehInfoData.salon)
			{
			case 1:
				MotorShow = "Эксклюзивный $";
				break;
			case 2:
				MotorShow = "Эксклюзивный TC";
				break;
			case 3:
				MotorShow = "Легковые";
				break;
			case 4:
				MotorShow = "Грузовые";
				break;
			case 5:
				MotorShow = "Вертолёты";
				break;
			case 6:
				MotorShow = "Лодки";
				break;
			case 7:
				MotorShow = "Мотоциклы";
				break;
			case 8:
				MotorShow = "Велосипеды";
				break;
			case 9:
				MotorShow = "Контейнеры";
				break;
			case 10:
				MotorShow = "Кейсы";
				break;
			default:
				MotorShow = "";
				break;
			}
		}
		Cost = BusinessManager.GetBusProductData(Model ?? "")?.Price ?? 0;
		Mileage = 0;
		Gas = NeptuneEvo.Businesses.VehiclePetrol.Controller.GetValidPetrolNumber(NumberPlate ?? "").ToString();
		if (vehicleToAutoId != null)
		{
			VehicleManager.EnsureComponentsLoaded(vehicleToAutoId);
			if (vehicleToAutoId.Components == null && vehicleToAutoId.SqlId > 0 && !Trigger.IsOnMainThread)
			{
				VehicleManager.EnsureComponentsLoadedAsync(vehicleToAutoId).GetAwaiter().GetResult();
			}
			if (vehicleToAutoId.Components != null)
			{
				Tuning = new TuningData
				{
					Engine = vehicleToAutoId.Components.Engine + 1,
					Brakes = vehicleToAutoId.Components.Brakes + 1,
					Transmission = vehicleToAutoId.Components.Transmission + 1,
					Turbo = vehicleToAutoId.Components.Turbo + 1
				};
			}
		}
	}
}
