using System;
using System.Collections.Generic;
using System.Threading;
using GTANetworkAPI;
using Localization;
using NeptuneEvo.Character;
using NeptuneEvo.Core;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.VehicleData.LocalData;
using NeptuneEvo.VehicleData.LocalData.Models;
using NeptuneEvo.VehicleData.Models;
using Redage.SDK;

namespace NeptuneEvo.Houses;

internal class Svalka : Script
{
	private static nLog Log = new nLog("Свалка Транспорта");

	public static List<Vector3> Svalki = new List<Vector3>
	{
		new Vector3(-479.9122, -1734.6377, 18.602436),
		new Vector3(-1171.1696, -2311.5283, 13.972269),
		new Vector3(3844.2405, 4444.1396, 0.1971946)
	};

	[ServerEvent(Event.ResourceStart)]
	public void onResourceStart()
	{
		if (ServerBootCoordinator.DeferResourceStart("NeptuneEvo.Houses.Svalka.onResourceStart", () =>
		{
			onResourceStart();
		}))
		{
			return;
		}
		try
		{
			for (int num = 0; num < Svalki.Count; num++)
			{
				NAPI.Marker.CreateMarker(1, Svalki[num] - new Vector3(0.0, 0.0, 1.5), new Vector3(), new Vector3(), 3f, new Color(255, 0, 0));
				NAPI.Blip.CreateBlip(163, Svalki[num], 0.9f, 1, "Свалка Транспорта", byte.MaxValue, 0f, shortRange: true, 0, 0u);
				CustomColShape.CreateCylinderColShape(Svalki[num], 3f, 3f, 0u, ColShapeEnums.Svalka);
				NAPI.TextLabel.CreateTextLabel("~r~Сдача транспорта на свалку", Svalki[num] + new Vector3(0.0, 0.0, 1.0), 5f, 0.3f, 0, new Color(255, 255, 255));
			}
		}
		catch (Exception ex)
		{
			Log.Write("ResourceStart: " + ex.Message, nLog.Type.Error);
		}
	}

	[Interaction(ColShapeEnums.Svalka, false, false)]
	private void SellCar(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null || player.GetCharacterData() == null)
		{
			return;
		}
		if (!player.IsInVehicle || player.Vehicle == null)
		{
			VehicleGovSellPricing.NotifyValidationError(player, DataName.VehicleSvalkaNotInVehicle);
			return;
		}
		ExtVehicle extVehicle = ExtVehicle.FromVehicle(player.Vehicle);
		if (extVehicle == null || !extVehicle.Exists)
		{
			return;
		}
		VehicleLocalData vehicleLocalData = extVehicle.GetVehicleLocalData();
		if (vehicleLocalData == null)
		{
			VehicleGovSellPricing.NotifyValidationError(player, DataName.VehicleSvalkaUnsupported);
		}
		else if (vehicleLocalData.Access == VehicleAccess.Personal)
		{
			string numberPlate = extVehicle.NumberPlate;
			if (VehicleManager.NeedsVehicleLoadByNumber(numberPlate) && Trigger.IsOnMainThread)
			{
				string hopPlate = numberPlate;
				if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
				{
					await VehicleManager.EnsureVehicleLoadedAsync(hopPlate).ConfigureAwait(continueOnCapturedContext: false);
					Trigger.SetMainTask(() =>
					{
						SellCar(live);
					}, "SellCar", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\Svalka.cs", 86);
				}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "SellCar", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\Svalka.cs", 83) != TaskQueueAdmitResult.Accepted)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
				}
				return;
			}
			NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumber = VehicleManager.GetVehicleToNumber(numberPlate);
			if (vehicleToNumber == null)
			{
				VehicleGovSellPricing.NotifyValidationError(player, DataName.VehicleSvalkaNoCatalogPrice);
				return;
			}
			if (!VehicleGovSellPricing.TryValidatePersonalForSvalka(player, vehicleToNumber, extVehicle.NumberPlate, requireInVehicle: false, out DataName errorKey, out object[] errorArgs))
			{
				VehicleGovSellPricing.NotifyValidationError(player, errorKey, errorArgs);
				return;
			}
			if (!VehicleGovSellPricing.TryGetGovSellPayout(vehicleToNumber.Model ?? string.Empty, out var payout, out var catalogPrice))
			{
				VehicleGovSellPricing.NotifyValidationError(player, DataName.VehicleSvalkaNoCatalogPrice);
				return;
			}
			sessionData.CarSellGov = extVehicle.NumberPlate;
			sessionData.CarSellGovKind = CarSellGovKind.Personal;
			Trigger.OpenConfirmDialog(player, "SvalkaSell", VehicleGovSellPricing.FormatSvalkaDialog(vehicleToNumber.Model ?? string.Empty, extVehicle.NumberPlate, catalogPrice, payout));
		}
		else if (vehicleLocalData.Access == VehicleAccess.Organization || vehicleLocalData.Access == VehicleAccess.OrganizationGarage)
		{
			long payout2;
			long catalogPrice2;
			if (!VehicleGovSellPricing.TryValidateOrganizationForSvalka(player, extVehicle, vehicleLocalData.NumberPlate ?? extVehicle.NumberPlate, requireInVehicle: false, out OrganizationData _, out string model, out DataName errorKey2, out object[] errorArgs2))
			{
				if (errorKey2 != DataName.NoEvac)
				{
					VehicleGovSellPricing.NotifyValidationError(player, errorKey2, errorArgs2);
				}
			}
			else if (!VehicleGovSellPricing.TryGetGovSellPayout(model, out payout2, out catalogPrice2))
			{
				VehicleGovSellPricing.NotifyValidationError(player, DataName.VehicleSvalkaNoCatalogPrice);
			}
			else
			{
				string number = (sessionData.CarSellGov = vehicleLocalData.NumberPlate ?? extVehicle.NumberPlate);
				sessionData.CarSellGovKind = CarSellGovKind.Organization;
				Trigger.OpenConfirmDialog(player, "SvalkaSell", VehicleGovSellPricing.FormatSvalkaDialog(model, number, catalogPrice2, payout2));
			}
		}
		else
		{
			VehicleGovSellPricing.NotifyValidationError(player, DataName.VehicleSvalkaUnsupported);
		}
	}
}
