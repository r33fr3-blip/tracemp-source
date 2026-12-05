using System;
using Localization;
using NeptuneEvo.Businesses.MarketPlace.Extensions;
using NeptuneEvo.Businesses.VehicleMarket;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Fractions;
using NeptuneEvo.Handles;
using NeptuneEvo.MoneySystem;
using NeptuneEvo.Organizations;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Organizations.Player;
using NeptuneEvo.Players;
using NeptuneEvo.VehicleData.LocalData;
using NeptuneEvo.VehicleData.LocalData.Models;
using NeptuneEvo.VehicleData.Models;
using NeptuneEvo.VehicleLombard;
using Redage.SDK;

namespace NeptuneEvo.Core;

public static class VehicleGovSellPricing
{
	public const float GovSellFlatMultiplier = 0.5f;

	public const float LombardSellMultiplier = 0.25f;

	public static bool TryGetCatalogPrice(string model, out long catalogPrice)
	{
		catalogPrice = 0L;
		if (string.IsNullOrEmpty(model))
		{
			return false;
		}
		if (!BusinessManager.VehInfosData.ContainsKey(model))
		{
			return false;
		}
		catalogPrice = BusinessManager.VehInfosData[model].price;
		return true;
	}

	public static bool TryGetGovSellPayout(string model, out long payout, out long catalogPrice)
	{
		payout = 0L;
		catalogPrice = 0L;
		if (!TryGetCatalogPrice(model, out catalogPrice))
		{
			return false;
		}
		payout = CalcFlatPayout(catalogPrice);
		return true;
	}

	public static long CalcLombardPayout(long catalogPrice)
	{
		float num = (float)catalogPrice * 0.25f;
		if (!(num >= -9.223372E+18f) || !(num <= 9.223372E+18f))
		{
			return (long)Math.Round(num);
		}
		return (long)num;
	}

	public static bool TryGetLombardPayout(string model, out long payout, out long catalogPrice)
	{
		payout = 0L;
		catalogPrice = 0L;
		if (!TryGetCatalogPrice(model, out catalogPrice))
		{
			return false;
		}
		payout = CalcLombardPayout(catalogPrice);
		return true;
	}

	public static string FormatLombardSellDialog(string model, string number, long catalogPrice, long payout)
	{
		return LangFunc.GetText(LangType.Ru, DataName.AutoLombardSellDialog, model, number, Wallet.Format(catalogPrice), Wallet.Format(payout), 120);
	}

	public static string FormatLombardBuybackDialog(string model, string number, long payout, int minutesLeft)
	{
		string text = LangFunc.GetText(LangType.Ru, DataName.AutoLombardBuybackDialog, model, number, Wallet.Format(payout), minutesLeft);
		string text2 = LangFunc.GetText(LangType.Ru, DataName.AutoLombardBuybackDialogImpoundHint);
		return text + "\n" + text2;
	}

	public static bool TryValidatePersonalForLombard(ExtPlayer player, NeptuneEvo.VehicleData.Models.VehicleData vehicleData, string expectedNumber, bool requireInVehicle, out DataName errorKey, out object[]? errorArgs)
	{
		if (!TryValidatePersonalForSvalka(player, vehicleData, expectedNumber, requireInVehicle, out errorKey, out errorArgs))
		{
			return false;
		}
		if (VehicleLombardRepository.IsAutoInLombard(vehicleData.SqlId))
		{
			errorKey = DataName.AutoLombardAlreadyPawned;
			errorArgs = null;
			return false;
		}
		return true;
	}

	public static long CalcFlatPayout(long catalogPrice)
	{
		float num = (float)catalogPrice * 0.5f;
		if (!(num >= -9.223372E+18f) || !(num <= 9.223372E+18f))
		{
			return (long)Math.Round(num);
		}
		return (long)num;
	}

	public static string FormatGovSellDialog(string model, string number, long catalogPrice, long payout, string actionLabel)
	{
		return actionLabel + "\n" + model + " (" + number + ")\nЦена в автосалоне: $" + Wallet.Format(catalogPrice) + "\n50%: $" + Wallet.Format(payout);
	}

	public static string FormatSvalkaDialog(string model, string number, long catalogPrice, long payout)
	{
		return FormatGovSellDialog(model, number, catalogPrice, payout, "Сдать транспорт на свалку?");
	}

	public static bool TryValidatePersonalForSvalka(ExtPlayer player, NeptuneEvo.VehicleData.Models.VehicleData vehicleData, string expectedNumber, bool requireInVehicle, out DataName errorKey, out object[]? errorArgs)
	{
		errorKey = DataName.NoEvac;
		errorArgs = null;
		if (player.GetSessionData() == null || vehicleData == null)
		{
			return false;
		}
		if (requireInVehicle && !player.IsInVehicle)
		{
			errorKey = DataName.VehicleSvalkaNotInVehicle;
			return false;
		}
		if (!string.IsNullOrEmpty(expectedNumber) && !string.Equals(vehicleData.Number, expectedNumber, StringComparison.OrdinalIgnoreCase))
		{
			return false;
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null || vehicleData.OwnerUuid != characterData.UUID)
		{
			errorKey = DataName.VehicleSvalkaNotOwner;
			return false;
		}
		if (Ticket.IsVehicleTickets(vehicleData.SqlId))
		{
			errorKey = DataName.VehOnShtrafSell;
			errorArgs = new object[2]
			{
				vehicleData.Model ?? "",
				vehicleData.Number ?? ""
			};
			return false;
		}
		if (Controller.IsVehicleOnSale(vehicleData.SqlId))
		{
			errorKey = DataName.VehicleSvalkaOnMarket;
			return false;
		}
		if (!vehicleData.CanBuyProperty(player))
		{
			errorKey = DataName.VehicleSvalkaPropertyLocked;
			return false;
		}
		if (!TryGetGovSellPayout(vehicleData.Model ?? "", out var _, out var _))
		{
			errorKey = DataName.VehicleSvalkaNoCatalogPrice;
			return false;
		}
		return true;
	}

	public static bool TryValidateOrganizationForSvalka(ExtPlayer player, ExtVehicle vehicle, string expectedNumber, bool requireInVehicle, out OrganizationData? organizationData, out string model, out DataName errorKey, out object[]? errorArgs)
	{
		organizationData = null;
		model = "";
		errorKey = DataName.NoEvac;
		errorArgs = null;
		if (player == null || vehicle == null || !vehicle.Exists)
		{
			return false;
		}
		if (requireInVehicle)
		{
			if (!player.IsInVehicle || player.Vehicle == null)
			{
				errorKey = DataName.VehicleSvalkaNotInVehicle;
				return false;
			}
			ExtVehicle extVehicle = ExtVehicle.FromVehicle(player.Vehicle);
			string text = (((object)extVehicle == null) ? null : extVehicle.GetVehicleLocalData()?.NumberPlate) ?? extVehicle?.NumberPlate ?? player.Vehicle.NumberPlate;
			string b = vehicle.GetVehicleLocalData()?.NumberPlate ?? vehicle.NumberPlate ?? "";
			if (extVehicle == null || string.IsNullOrEmpty(text) || !string.Equals(text, b, StringComparison.OrdinalIgnoreCase))
			{
				errorKey = DataName.VehicleSvalkaNotInVehicle;
				return false;
			}
		}
		VehicleLocalData vehicleLocalData = vehicle.GetVehicleLocalData();
		if (vehicleLocalData == null)
		{
			return false;
		}
		if (vehicleLocalData.Access != VehicleAccess.Organization && vehicleLocalData.Access != VehicleAccess.OrganizationGarage)
		{
			errorKey = DataName.VehicleSvalkaNotFamilyVehicle;
			return false;
		}
		string text2 = vehicleLocalData.NumberPlate ?? vehicle.NumberPlate ?? "";
		if (string.IsNullOrEmpty(text2))
		{
			return false;
		}
		if (!string.IsNullOrEmpty(expectedNumber) && !string.Equals(text2, expectedNumber, StringComparison.OrdinalIgnoreCase))
		{
			return false;
		}
		OrganizationMemberData organizationMemberData = player.GetOrganizationMemberData();
		if (organizationMemberData == null)
		{
			errorKey = DataName.VehicleSvalkaNotYourFamily;
			return false;
		}
		if (vehicleLocalData.Fraction != organizationMemberData.Id)
		{
			errorKey = DataName.VehicleSvalkaNotYourFamily;
			return false;
		}
		organizationData = NeptuneEvo.Organizations.Manager.GetOrganizationData(organizationMemberData.Id);
		if (organizationData == null)
		{
			errorKey = DataName.VehicleSvalkaNotYourFamily;
			return false;
		}
		if (!organizationData.Vehicles.TryGetValue(text2, out OrganizationVehicleData value) || value == null)
		{
			errorKey = DataName.VehicleSvalkaNotFamilyVehicle;
			return false;
		}
		if (FamilyMaterialVehicles.IsDedicated(organizationData.Id, text2))
		{
			errorKey = DataName.VehicleSvalkaPropertyLocked;
			return false;
		}
		if (!player.CanSellOrgVehicle(organizationData))
		{
			errorKey = DataName.OrgVehicleSellLeaderOnly;
			return false;
		}
		if (vehicleLocalData.IsTicket)
		{
			errorKey = DataName.VehOnShtrafSell;
			errorArgs = new object[2]
			{
				value.model ?? "",
				text2
			};
			return false;
		}
		model = value.model ?? "";
		if (!TryGetGovSellPayout(model, out var _, out var _))
		{
			errorKey = DataName.VehicleSvalkaNoCatalogPrice;
			return false;
		}
		return true;
	}

	public static bool TryGetSeatedVehicle(ExtPlayer player, string expectedNumber, out ExtVehicle? vehicle)
	{
		vehicle = null;
		if (player == null || string.IsNullOrEmpty(expectedNumber))
		{
			return false;
		}
		if (!player.IsInVehicle || player.Vehicle == null)
		{
			return false;
		}
		ExtVehicle extVehicle = ExtVehicle.FromVehicle(player.Vehicle);
		if (extVehicle == null || !extVehicle.Exists)
		{
			return false;
		}
		if (!string.Equals(extVehicle.GetVehicleLocalData()?.NumberPlate ?? extVehicle.NumberPlate ?? "", expectedNumber, StringComparison.OrdinalIgnoreCase))
		{
			return false;
		}
		vehicle = extVehicle;
		return true;
	}

	public static bool IsSeatedInNumber(ExtPlayer player, string expectedNumber)
	{
		ExtVehicle vehicle;
		return TryGetSeatedVehicle(player, expectedNumber, out vehicle);
	}

	public static void NotifyValidationError(ExtPlayer player, DataName errorKey, object[]? errorArgs = null)
	{
		string msg = ((errorArgs != null && errorArgs.Length != 0) ? LangFunc.GetText(LangType.Ru, errorKey, errorArgs) : LangFunc.GetText(LangType.Ru, errorKey));
		Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, msg, 3000);
	}
}
