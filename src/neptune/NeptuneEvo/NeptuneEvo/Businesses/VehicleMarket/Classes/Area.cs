using System.Collections.Generic;
using System.Linq;
using System.Threading;
using GTANetworkAPI;
using NeptuneEvo.Core;
using NeptuneEvo.Handles;
using NeptuneEvo.MoneySystem;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Businesses.VehicleMarket.Classes;

public class Area
{
	public class Shared
	{
		public const string ID = "VEHICLE:MARKET::AREA_ID";
	}

	[JsonProperty("id")]
	public int Id { get; set; }

	[JsonProperty("name")]
	public string? Name { get; set; }

	[JsonProperty("position")]
	public Vector3 Position { get; set; }

	[JsonProperty("range")]
	public float Range { get; set; }

	[JsonProperty("positions")]
	public Position[]? Positions { get; set; }

	[JsonIgnore]
	public List<Place> Places { get; set; } = new List<Place>();

	public Area(int id, string name, Vector3 position, float range, Position[] positions)
	{
		Id = id;
		Name = name;
		Position = position;
		Range = range;
		Positions = positions;
		Places = positions.Select((Position x) => new Place(this, x)).ToList();
	}

	public void GTAElements()
	{
		NAPI.Blip.CreateBlip(641, Position, 0.9f, 4, "Авторынок: " + Name, byte.MaxValue, 0f, shortRange: true, 0, 0u);
		ExtColShape extColShape = (ExtColShape)NAPI.ColShape.CreateSphereColShape(Position, Range, 0u);
		extColShape.OnEntityEnterColShape += (ColShape s, Player e) =>
		{
			if (e is ExtPlayer entity)
			{
				Trigger.SetSharedData(entity, "VEHICLE:MARKET::AREA_ID", Id);
			}
		};
		extColShape.OnEntityExitColShape += (ColShape s, Player e) =>
		{
			if (e is ExtPlayer extPlayer)
			{
				Trigger.SetSharedData(extPlayer, "VEHICLE:MARKET::AREA_ID", 0);
				DeletePlayerPlaces(extPlayer);
			}
		};
	}

	public void TrySale(ExtPlayer player, long cost)
	{
		if (cost < Controller.Config.MinPrice)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Цена не может быть меньше " + Wallet.Format(Controller.Config.MinPrice), 3000);
			return;
		}
		Place place = Places.Find((Place x) => (object)x.Vehicle == null);
		if (place == null)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Нет свободых мест на рынке", 3000);
			return;
		}
		if (Places.Find((Place x) => x.OwnerId == player.GetUUID()) != null)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У вас уже стоит какое-то авто на продаже", 3000);
			return;
		}
		if ((object)player.Vehicle == null || player.VehicleSeat != 0)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы должны сидеть за водительским сиденьем!", 3000);
			return;
		}
		ExtVehicle extVehicle = ExtVehicle.FromVehicle(player.Vehicle);
		if (extVehicle == null)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Транспорт не найден", 3000);
			return;
		}
		string numberPlate = extVehicle.NumberPlate;
		if (VehicleManager.NeedsVehicleLoadByNumber(numberPlate) && Trigger.IsOnMainThread)
		{
			long hopCost = cost;
			string hopPlate = numberPlate;
			if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
			{
				await VehicleManager.EnsureVehicleLoadedAsync(hopPlate).ConfigureAwait(continueOnCapturedContext: false);
				Trigger.SetMainTask(() =>
				{
					TrySale(live, hopCost);
				}, "TrySale", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\VehicleMarket\\Classes\\Area.cs", 107);
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "TrySale", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\VehicleMarket\\Classes\\Area.cs", 104) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
		else
		{
			place.Subscribe(player, extVehicle, cost);
		}
	}

	public void DeletePlayerPlaces(ExtPlayer player, bool isDisconnected = false)
	{
		List<Place> list = Places.Where((Place x) => x.OwnerId == player.GetUUID()).ToList();
		if (list.Count != 0)
		{
			list.ForEach((Place x) =>
			{
				x.UnSubscribe();
			});
			if (!isDisconnected)
			{
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Весь ваш транспорт был снят с авторынка", 3000);
			}
		}
	}
}
