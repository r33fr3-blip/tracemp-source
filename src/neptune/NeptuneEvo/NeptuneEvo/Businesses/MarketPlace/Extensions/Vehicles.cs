using GTANetworkAPI;
using NeptuneEvo.Businesses.MarketPlace.Auction;
using NeptuneEvo.Businesses.MarketPlace.Enums;
using NeptuneEvo.Core;
using NeptuneEvo.Handles;
using NeptuneEvo.VehicleData.LocalData.Models;
using NeptuneEvo.VehicleData.Models;
using NeptuneEvo.VehicleLombard;
using Redage.SDK;

namespace NeptuneEvo.Businesses.MarketPlace.Extensions;

public static class Vehicles
{
	public static bool CanBuyProperty(this NeptuneEvo.VehicleData.Models.VehicleData vehicleData, ExtPlayer? player = null)
	{
		if (VehicleLombardRepository.IsAutoInLombard(vehicleData.SqlId))
		{
			if (player != null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Транспорт в АвтоЛомбарде — операция недоступна.", 3000);
			}
			return false;
		}
		if (!vehicleData.IsOnMarketplace(player))
		{
			return !vehicleData.IsInProfileStorage(player);
		}
		return false;
	}

	public static bool IsInProfileStorage(this NeptuneEvo.VehicleData.Models.VehicleData vehicleData, ExtPlayer? player = null)
	{
		string data = vehicleData.SqlId.ToString();
		if (!Manager.TryGetPropertyStorageHolder(LotType.Vehicle, data, out var uuid))
		{
			return false;
		}
		if (vehicleData.OwnerUuid > 0)
		{
			Manager.PurgeStaleStorageEntries(LotType.Vehicle, data, null);
			return false;
		}
		int? num = ((player != null) ? new int?(player.GetUUID()) : ((int?)null));
		if (num.HasValue && uuid == num.Value)
		{
			return false;
		}
		if (player != null)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"Этот транспорт хранится на складе маркетплейса у игрока #{uuid}", 3000);
		}
		return true;
	}

	public static bool IsOnMarketplace(this NeptuneEvo.VehicleData.Models.VehicleData vehicleData, ExtPlayer? player = null)
	{
		string data = vehicleData.SqlId.ToString();
		if (Manager.HasLiveMarketPropertyInMemory(LotType.Vehicle, data))
		{
			return Reject("Этот транспорт выставлен на маркетплейсе, взаимодействие с ним невозможно");
		}
		if (AuctionManager.HasLiveAuctionPropertyInMemory(LotType.Vehicle, data))
		{
			return Reject("Этот транспорт выставлен на аукционе, взаимодействие с ним невозможно");
		}
		return false;
		bool Reject(string message)
		{
			if (player != null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, message, 3000);
			}
			return true;
		}
	}

	public static bool IsOnMarketplace(this Vehicle entity, ExtPlayer? player = null)
	{
		ExtVehicle extVehicle = ExtVehicle.FromVehicle(entity);
		if (extVehicle == null || extVehicle.VehicleLocalData == null)
		{
			return false;
		}
		if (extVehicle.VehicleLocalData.Access != VehicleAccess.Personal)
		{
			return false;
		}
		NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumber = VehicleManager.GetVehicleToNumber(extVehicle.NumberPlate);
		if (vehicleToNumber == null)
		{
			return false;
		}
		return vehicleToNumber.IsOnMarketplace(player);
	}
}
