using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GTANetworkAPI;
using Localization;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Core;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.MoneySystem;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Players.Popup.List;
using NeptuneEvo.Players.Popup.List.Models;
using NeptuneEvo.VehicleData.Models;
using NeptuneEvo.VehicleLombard;
using Redage.SDK;

namespace NeptuneEvo.Houses;

internal class AutoLombard : Script
{
	private static readonly nLog Log = new nLog("АвтоЛомбард");

	public static readonly Vector3 Position = new Vector3(934.1042f, -1.9712088f, 78.76395f);

	[ServerEvent(Event.ResourceStart)]
	public void OnResourceStart()
	{
		if (ServerBootCoordinator.DeferResourceStart("NeptuneEvo.Houses.AutoLombard.OnResourceStart", () =>
		{
			OnResourceStart();
		}))
		{
			return;
		}
		try
		{
			VehicleLombardRepository.InitCache();
			NAPI.Marker.CreateMarker(1, Position - new Vector3(0f, 0f, 1.5f), new Vector3(), new Vector3(), 4f, new Color(255, 180, 0));
			NAPI.Blip.CreateBlip(225, Position, 0.85f, 46, "АвтоЛомбард", byte.MaxValue, 0f, shortRange: true, 0, 0u);
			CustomColShape.CreateCylinderColShape(Position, 4f, 4f, 0u, ColShapeEnums.AutoLombard);
			NAPI.TextLabel.CreateTextLabel("~y~АвтоЛомбард", Position + new Vector3(0f, 0f, 1.2f), 8f, 0.35f, 0, new Color(255, 255, 255));
		}
		catch (Exception ex)
		{
			Log.Write("ResourceStart: " + ex.Message, nLog.Type.Error);
		}
	}

	[Interaction(ColShapeEnums.AutoLombard, false, false)]
	private void OnInteraction(ExtPlayer player)
	{
		try
		{
			if (!VehicleLombardRepository.IsFeatureEnabled())
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AutoLombardDisabled), 3000);
			}
			else if (player.IsInVehicle && player.Vehicle != null)
			{
				OpenSellDialog(player);
			}
			else
			{
				OpenBuybackMenu(player);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"OnInteraction Exception: {arg}");
		}
	}

	private static void OpenSellDialog(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null || player.GetCharacterData() == null)
		{
			return;
		}
		ExtVehicle extVehicle = ExtVehicle.FromVehicle(player.Vehicle);
		if (extVehicle == null || !extVehicle.Exists)
		{
			return;
		}
		string numberPlate = extVehicle.NumberPlate;
		NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumber = VehicleManager.GetVehicleToNumber(numberPlate);
		DataName errorKey;
		object[] errorArgs;
		long payout;
		long catalogPrice;
		if (vehicleToNumber == null)
		{
			if (VehicleManager.NeedsVehicleLoadByNumber(numberPlate) && Trigger.IsOnMainThread)
			{
				string hopPlate = numberPlate;
				if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
				{
					await VehicleManager.EnsureVehicleLoadedAsync(hopPlate).ConfigureAwait(continueOnCapturedContext: false);
					Trigger.SetMainTask(() =>
					{
						OpenSellDialog(live);
					}, "OpenSellDialog", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\AutoLombard.cs", 111);
				}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "OpenSellDialog", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\AutoLombard.cs", 108) != TaskQueueAdmitResult.Accepted)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
				}
			}
			else
			{
				VehicleGovSellPricing.NotifyValidationError(player, DataName.VehicleSvalkaNoCatalogPrice);
			}
		}
		else if (!VehicleGovSellPricing.TryValidatePersonalForLombard(player, vehicleToNumber, extVehicle.NumberPlate, requireInVehicle: false, out errorKey, out errorArgs))
		{
			VehicleGovSellPricing.NotifyValidationError(player, errorKey, errorArgs);
		}
		else if (!VehicleGovSellPricing.TryGetLombardPayout(vehicleToNumber.Model ?? string.Empty, out payout, out catalogPrice))
		{
			VehicleGovSellPricing.NotifyValidationError(player, DataName.VehicleSvalkaNoCatalogPrice);
		}
		else
		{
			sessionData.CarLombardSell = extVehicle.NumberPlate;
			Trigger.OpenConfirmDialog(player, "AutoLombardSell", VehicleGovSellPricing.FormatLombardSellDialog(vehicleToNumber.Model ?? string.Empty, extVehicle.NumberPlate, catalogPrice, payout));
		}
	}

	private static void OpenBuybackMenu(ExtPlayer player)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return;
		}
		List<VehicleLombardEntry> activeBySeller = VehicleLombardRepository.GetActiveBySeller(characterData.UUID);
		if (activeBySeller.Count == 0)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AutoLombardNoEntries), 3000);
			return;
		}
		if (activeBySeller.Count == 1)
		{
			OpenBuybackConfirm(player, activeBySeller[0]);
			return;
		}
		FrameListData frameListData = new FrameListData
		{
			Header = LangFunc.GetText(LangType.Ru, DataName.AutoLombardBuybackTitle),
			Callback = OnBuybackListSelected
		};
		foreach (VehicleLombardEntry item in activeBySeller)
		{
			int minutesLeft = VehicleLombardRepository.GetMinutesLeft(item);
			frameListData.List.Add(new ListData($"{item.Model} ({item.Number}) — ${Wallet.Format(item.Payout)} — {minutesLeft} мин.", item.Id));
		}
		NeptuneEvo.Players.Popup.List.Repository.Open(player, frameListData);
	}

	private static void OnBuybackListSelected(ExtPlayer player, string listItem)
	{
		try
		{
			if (listItem == null || !uint.TryParse(listItem, out var result))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				VehicleLombardEntry activeById = VehicleLombardRepository.GetActiveById(result, characterData.UUID);
				if (activeById == null)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AutoLombardExpired), 3000);
				}
				else
				{
					OpenBuybackConfirm(player, activeById);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"OnBuybackListSelected Exception: {arg}");
		}
	}

	public static void OpenBuybackConfirm(ExtPlayer player, VehicleLombardEntry entry)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null || entry == null)
		{
			return;
		}
		if (VehicleManager.GetVehicleToAutoId(entry.AutoId) == null)
		{
			if (VehicleManager.NeedsVehicleLoadBySqlId(entry.AutoId) && Trigger.IsOnMainThread)
			{
				VehicleLombardEntry hopEntry = entry;
				if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
				{
					await VehicleManager.EnsureVehicleLoadedBySqlIdAsync(hopEntry.AutoId).ConfigureAwait(continueOnCapturedContext: false);
					Trigger.SetMainTask(() =>
					{
						OpenBuybackConfirm(live, hopEntry);
					}, "OpenBuybackConfirm", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\AutoLombard.cs", 238);
				}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "OpenBuybackConfirm", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\AutoLombard.cs", 235) != TaskQueueAdmitResult.Accepted)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
				}
			}
			else
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AutoLombardExpired), 3000);
			}
		}
		else
		{
			sessionData.LombardBuybackId = (int)entry.Id;
			int minutesLeft = VehicleLombardRepository.GetMinutesLeft(entry);
			Trigger.OpenConfirmDialog(player, "AutoLombardBuyback", VehicleGovSellPricing.FormatLombardBuybackDialog(entry.Model ?? string.Empty, entry.Number ?? string.Empty, entry.Payout, minutesLeft));
		}
	}

	public static bool TryConfirmSell(ExtPlayer player)
	{
		if (player == null)
		{
			return false;
		}
		if (Trigger.IsOnMainThread)
		{
			if (Trigger.SetPlayerDefaultTask(player, (Func<ExtPlayer, CancellationToken, Task>)TryConfirmSellAsync, default(CancellationToken), 30000, TaskQueueWorkPolicy.ExecuteAll, "TryConfirmSell", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\AutoLombard.cs", 269) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
				return false;
			}
			return true;
		}
		return TryConfirmSellAsync(player, default).GetAwaiter().GetResult();
	}

	private static async Task<bool> TryConfirmSellAsync(ExtPlayer player, CancellationToken ct)
	{
		SessionData sessionData = player.GetSessionData();
		CharacterData characterData = player.GetCharacterData();
		if (sessionData == null || characterData == null)
		{
			return false;
		}
		(bool, bool, ExtVehicle, string, float) tuple = await Main.TryGetPlayerVehicleSnapshotOnMainAsync(player).ConfigureAwait(continueOnCapturedContext: false);
		if (!tuple.Item1 || tuple.Item3 == null)
		{
			return false;
		}
		ExtVehicle vehicleEntity = tuple.Item3;
		string number = sessionData.CarLombardSell;
		sessionData.CarLombardSell = null;
		if (string.IsNullOrEmpty(number))
		{
			return false;
		}
		NeptuneEvo.VehicleData.Models.VehicleData vehicleData = VehicleManager.GetVehicleToNumber(number);
		if (vehicleData == null)
		{
			await Trigger.RunOnMainThreadAsync(() =>
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CarBoleeNetu), 3000);
			}, "TryConfirmSellAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\AutoLombard.cs", 300).ConfigureAwait(continueOnCapturedContext: false);
			return false;
		}
		DataName errorKey = DataName.NoEvac;
		object[] errorArgs = null;
		bool validateOk = false;
		await Trigger.RunOnMainThreadAsync(() =>
		{
			validateOk = VehicleGovSellPricing.TryValidatePersonalForLombard(player, vehicleData, number, requireInVehicle: true, out errorKey, out errorArgs);
		}, "TryConfirmSellAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\AutoLombard.cs", 313).ConfigureAwait(continueOnCapturedContext: false);
		if (!validateOk)
		{
			await Trigger.RunOnMainThreadAsync(() =>
			{
				VehicleGovSellPricing.NotifyValidationError(player, errorKey, errorArgs);
			}, "TryConfirmSellAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\AutoLombard.cs", 325).ConfigureAwait(continueOnCapturedContext: false);
			return false;
		}
		if (!(await Trigger.RunOnMainThreadAsync(() => VehicleGovSellPricing.IsSeatedInNumber(player, number), "TryConfirmSellAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\AutoLombard.cs", 330).ConfigureAwait(continueOnCapturedContext: false)))
		{
			await Trigger.RunOnMainThreadAsync(() =>
			{
				VehicleGovSellPricing.NotifyValidationError(player, DataName.VehicleSvalkaNotInVehicle);
			}, "TryConfirmSellAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\AutoLombard.cs", 334).ConfigureAwait(continueOnCapturedContext: false);
			return false;
		}
		if (!VehicleGovSellPricing.TryGetLombardPayout(vehicleData.Model ?? string.Empty, out var payout, out var _))
		{
			return false;
		}
		if (!VehicleLombardRepository.TryCreatePledge(player, vehicleData, payout, out VehicleLombardEntry pledgeEntry, out errorKey))
		{
			if (errorKey != DataName.NoEvac)
			{
				await Trigger.RunOnMainThreadAsync(() =>
				{
					VehicleGovSellPricing.NotifyValidationError(player, errorKey, errorArgs);
				}, "TryConfirmSellAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\AutoLombard.cs", 346).ConfigureAwait(continueOnCapturedContext: false);
			}
			return false;
		}
		try
		{
			VehicleLombardRepository.SoftHoldVehicle(number);
		}
		catch (Exception arg)
		{
			Log.Write($"TryConfirmSell SoftHold Exception: {arg}");
			VehicleLombardRepository.CancelActivePledge(pledgeEntry.Id, vehicleData.SqlId, sessionData.Name, number);
			return false;
		}
		if (!(await EconomyGrants.CreditCharacterAsync($"autolombard:sell:{pledgeEntry.Id}", "autolombard", "sell_payout", characterData.UUID, payout, "autoLombardSell(" + vehicleData.Model + "," + number + ")").ConfigureAwait(continueOnCapturedContext: false)))
		{
			VehicleLombardRepository.CancelActivePledge(pledgeEntry.Id, vehicleData.SqlId, sessionData.Name, number);
			return false;
		}
		GameLog.Money("server", $"player({characterData.UUID})", payout, "autoLombardSell(" + vehicleData.Model + "," + number + ")");
		Admin.AdminsLog(1, $"[АвтоЛомбард] {player.GetName()}({player.Value}) сдал {vehicleData.Model} ({number}) за {Wallet.Format(payout)}$", 1, "#FFB833", highRankActionHide: true, 8);
		ExtVehicle deleteVeh = vehicleEntity;
		await Trigger.RunOnMainThreadAsync(() =>
		{
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AutoLombardSold, vehicleData.Model, number, 120), 5000);
			if (deleteVeh != null && Main.SafeEntityExists(deleteVeh))
			{
				NAPI.Entity.DeleteEntity(deleteVeh);
			}
		}, "TryConfirmSellAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\AutoLombard.cs", 386).ConfigureAwait(continueOnCapturedContext: false);
		return true;
	}

	public static bool TryConfirmBuyback(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		CharacterData characterData = player.GetCharacterData();
		if (sessionData == null || characterData == null)
		{
			return false;
		}
		uint lombardBuybackId = (uint)sessionData.LombardBuybackId;
		sessionData.LombardBuybackId = -1;
		if (lombardBuybackId == 0)
		{
			return false;
		}
		VehicleLombardEntry activeById = VehicleLombardRepository.GetActiveById(lombardBuybackId, characterData.UUID);
		if (activeById == null)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AutoLombardExpired), 3000);
			return false;
		}
		if (!VehicleLombardRepository.TryCompleteBuyback(player, activeById, out var errorKey))
		{
			if (errorKey != DataName.NoEvac)
			{
				VehicleGovSellPricing.NotifyValidationError(player, errorKey);
			}
			return false;
		}
		return true;
	}
}
