using System;
using System.Linq;
using System.Threading;
using GTANetworkAPI;
using NeptuneEvo.Businesses.GasStation.Configs;
using NeptuneEvo.Businesses.GasStation.Methods;
using NeptuneEvo.Businesses.VehiclePetrol;
using NeptuneEvo.Character;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using NeptuneEvo.Utils;
using NeptuneEvo.VehicleData.LocalData;
using NeptuneEvo.VehicleData.LocalData.Models;
using NeptuneEvo.VehicleModel;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Businesses.GasStation;

public class Controller : Script
{
	public class Events
	{
		public const string OPEN = "client.gas-station.open";

		public const string CLOSE = "client.gas-station.close";
	}

	public static GasStationsConfig Config = new GasStationsConfig();

	public static void Interaction(ExtPlayer player, Business business)
	{
		try
		{
			if (player.GetCharacterData() == null)
			{
				return;
			}
			if (!player.IsInVehicle || player.Vehicle == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы должны находится в транспорте", 3000);
				return;
			}
			ExtVehicle extVehicle = ExtVehicle.FromVehicle(player.Vehicle);
			VehicleLocalData vehicleLocalData = null;
			if (extVehicle != null)
			{
				vehicleLocalData = extVehicle.GetVehicleLocalData();
				if (vehicleLocalData == null)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не можете заправить этот транспорт", 3000);
					return;
				}
			}
			var value = new
			{
				Station = new
				{
					Id = business.ID,
					Street = "",
					Company = (Config.StationTypes.ContainsKey(business.ID) ? Config.StationTypes[business.ID].ToString() : Config.DefaultType.ToString())
				},
				Products = from x in business.Products.Where((Product p) => Config.Products.Find((ProductData x) => x.Name == p.Name) != null).Select((Product p) =>
					{
						ProductData productData = Config.Products.Find((ProductData x) => x.Name == p.Name);
						return (productData == null) ? null : new
						{
							ItemId = productData.ItemId,
							Name = productData.Name,
							Price = BusinessManager.GetFinalPrice(p),
							Weight = 1000,
							Stock = p.Lefts
						};
					})
					where x != null
					select x,
				FuelTypes = from x in business.Products.Where((Product p) => Config.PetrolTypes.Values.FirstOrDefault((PetrolTypeData x) => x.Name == p.Name) != null).Select((Product p) =>
					{
						PetrolTypeData petrolTypeData = Config.PetrolTypes.Values.FirstOrDefault((PetrolTypeData x) => x.Name == p.Name);
						return (petrolTypeData == null) ? null : new
						{
							Name = petrolTypeData.Name,
							Price = BusinessManager.GetFinalPrice(p),
							Active = (p.Lefts > 0)
						};
					})
					where x != null
					select x,
				CarData = ((vehicleLocalData == null || (object)extVehicle == null) ? null : new
				{
					CurrentFuel = vehicleLocalData.Petrol,
					MaxFuel = vehicleLocalData.MaxPetrol,
					Model = extVehicle.Model,
					Name = vMain.GetName(extVehicle),
					FuelSystem = 100,
					RecommendedFuel = NeptuneEvo.Businesses.VehiclePetrol.Controller.GetValidPetrol(extVehicle).ToString()
				})
			};
			ClientEvents.client_gas_station_open(player, JsonConvert.SerializeObject(value));
		}
		catch (Exception arg)
		{
			Console.WriteLine(string.Format("{0}: {1} [{2}]", "Interaction", arg, "Controller"));
		}
	}

	public static void Close(ExtPlayer player)
	{
		ClientEvents.client_gas_station_close(player);
	}

	[CustomEvent("server.gas-station.buy_petrol")]
	public static void OnBuyPetrol(ExtPlayer player, string productName, int count, string paymentType)
	{
		if (InboundArgs.server_gas_station_buy_petrolArgs.TryParse(new object[3] { productName, count, paymentType }, out var dto, out var _))
		{
			productName = dto.A0?.ToString() ?? "";
			count = NeptuneEvo.Utils.Repository.SafeConvert(dto.A1, count);
			paymentType = dto.A2?.ToString() ?? "";
			if (Trigger.SetPlayerDefaultTask(player, (ExtPlayer live, CancellationToken ct) => BuyPetrol.On(live, productName, count, paymentType), default, 0, TaskQueueWorkPolicy.ExecuteAll, "OnBuyPetrol", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\GasStation\\Controller.cs", 135) != TaskQueueAdmitResult.Accepted)
			{
				ClientEvents.client_gas_station_buyUnlock(player);
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
	}

	[CustomEvent("server.gas-station.buy_product")]
	public static void OnBuyProduct(ExtPlayer player, string productName, string paymentType)
	{
		if (InboundArgs.server_gas_station_buy_productArgs.TryParse(new object[2] { productName, paymentType }, out var dto, out var _))
		{
			productName = dto.A0?.ToString() ?? "";
			paymentType = dto.A1?.ToString() ?? "";
			if (Trigger.SetPlayerDefaultTask(player, (ExtPlayer live, CancellationToken ct) => BuyProduct.On(live, productName, paymentType), default, 0, TaskQueueWorkPolicy.ExecuteAll, "OnBuyProduct", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\GasStation\\Controller.cs", 154) != TaskQueueAdmitResult.Accepted)
			{
				ClientEvents.client_gas_station_buyUnlock(player);
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
	}
}
