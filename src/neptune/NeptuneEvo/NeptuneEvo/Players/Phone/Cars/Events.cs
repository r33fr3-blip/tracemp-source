using System;
using System.Threading;
using GTANetworkAPI;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using Redage.SDK;

namespace NeptuneEvo.Players.Phone.Cars;

public class Events : Script
{
	private static bool HopVehicleLoad(ExtPlayer player, int autoId, Action<ExtPlayer> resume)
	{
		if (!VehicleManager.NeedsVehicleLoadBySqlId(autoId) || !Trigger.IsOnMainThread)
		{
			return false;
		}
		int hopId = autoId;
		if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
		{
			await VehicleManager.EnsureVehicleLoadedBySqlIdAsync(hopId).ConfigureAwait(continueOnCapturedContext: false);
			Trigger.SetMainTask(() =>
			{
				resume(live);
			}, "HopVehicleLoad", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Phone\\Cars\\Events.cs", 22);
		}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "HopVehicleLoad", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Phone\\Cars\\Events.cs", 19) != TaskQueueAdmitResult.Accepted)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
		}
		return true;
	}

	[CustomEvent("server.phone.cars.load")]
	public void GetData(ExtPlayer player)
	{
		Repository.GetCarData(player);
	}

	[CustomEvent("server.phone.cars.callContext")]
	public void CallContext(ExtPlayer player)
	{
		if (InboundArgs.server_phone_cars_callContextArgs.TryParse(new object[0], out var _, out var _))
		{
			Repository.SendCallContext(player);
		}
	}

	[CustomEvent("server.phone.cars.transferHome")]
	public void TransferToHouse(ExtPlayer player, int autoId, int targetHouseId)
	{
		if (InboundArgs.server_phone_cars_transferHomeArgs.TryParse(new object[2] { autoId, targetHouseId }, out var dto, out var _))
		{
			autoId = dto.A0;
			targetHouseId = dto.A1;
			if (!HopVehicleLoad(player, autoId, (ExtPlayer live) =>
			{
				Repository.TransferToHouse(live, autoId, targetHouseId);
			}))
			{
				Repository.TransferToHouse(player, autoId, targetHouseId);
			}
		}
	}

	[CustomEvent("server.phone.cars.transferTargets")]
	public void GetTransferTargets(ExtPlayer player, int autoId)
	{
		if (InboundArgs.server_phone_cars_transferTargetsArgs.TryParse(new object[1] { autoId }, out var dto, out var _))
		{
			autoId = dto.A0;
			if (!HopVehicleLoad(player, autoId, (ExtPlayer live) =>
			{
				ClientEvents.client_phone_cars_transferTargets(live, Repository.GetTransferTargetsJson(live, autoId));
			}))
			{
				ClientEvents.client_phone_cars_transferTargets(player, Repository.GetTransferTargetsJson(player, autoId));
			}
		}
	}

	[CustomEvent("server.phone.cars.getArrestedList")]
	public void GetArrestedList(ExtPlayer player)
	{
		Repository.SendArrestedList(player);
	}

	[CustomEvent("server.phone.cars.getArrestedTransferTargets")]
	public void GetArrestedTransferTargets(ExtPlayer player, int autoId = 0)
	{
		if (InboundArgs.server_phone_cars_getArrestedTransferTargetsArgs.TryParse(new object[1] { autoId }, out var dto, out var _))
		{
			autoId = dto.A0;
			string a = ((autoId > 0) ? Repository.GetArrestedSingleTransferTargetsJson(player) : Repository.GetArrestedTransferTargetsJson(player));
			ClientEvents.client_phone_cars_arrestedTransferTargets(player, a);
		}
	}

	[CustomEvent("server.phone.cars.transferArrestedAll")]
	public void TransferArrestedAll(ExtPlayer player, int targetHouseId)
	{
		if (InboundArgs.server_phone_cars_transferArrestedAllArgs.TryParse(new object[1] { targetHouseId }, out var dto, out var _))
		{
			targetHouseId = dto.A0;
			Repository.TransferArrestedAll(player, targetHouseId);
		}
	}

	[CustomEvent("server.phone.cars.transferArrested")]
	public void TransferArrested(ExtPlayer player, int autoId, int targetHouseId)
	{
		if (InboundArgs.server_phone_cars_transferArrestedArgs.TryParse(new object[2] { autoId, targetHouseId }, out var dto, out var _))
		{
			autoId = dto.A0;
			targetHouseId = dto.A1;
			if (!HopVehicleLoad(player, autoId, (ExtPlayer live) =>
			{
				Repository.TransferArrestedToHouse(live, autoId, targetHouseId);
			}))
			{
				Repository.TransferArrestedToHouse(player, autoId, targetHouseId);
			}
		}
	}

	[CustomEvent("server.phone.cars.spawnFamily")]
	public void SpawnFamily(ExtPlayer player, string number)
	{
		if (InboundArgs.server_phone_cars_spawnFamilyArgs.TryParse(new object[1] { number }, out var dto, out var _))
		{
			number = dto.A0;
			Repository.SpawnFamilyVehicle(player, number);
		}
	}

	[CustomEvent("server.phone.cars.familyGps")]
	public void FamilyGps(ExtPlayer player, string number)
	{
		if (InboundArgs.server_phone_cars_familyGpsArgs.TryParse(new object[1] { number }, out var dto, out var _))
		{
			number = dto.A0;
			Repository.SetFamilyVehicleGps(player, number);
		}
	}

	[CustomEvent("server.phone.cars.favoriteToggle")]
	public void FavoriteToggle(ExtPlayer player, string number)
	{
		if (InboundArgs.server_phone_cars_favoriteToggleArgs.TryParse(new object[1] { number }, out var dto, out var _))
		{
			number = dto.A0;
			Repository.ToggleFavorite(player, number);
		}
	}

	[CustomEvent("server.phone.cars.favoritesMerge")]
	public void FavoritesMerge(ExtPlayer player, string json)
	{
		if (InboundArgs.server_phone_cars_favoritesMergeArgs.TryParse(new object[1] { json }, out var dto, out var _))
		{
			Repository.MergeFavorites(player, dto.A0);
		}
	}
}
