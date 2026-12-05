using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GTANetworkAPI;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using NeptuneEvo.VehicleData.Models;
using NeptuneEvo.VehicleModel.ChipTuning.Classes;
using NeptuneEvo.VehicleModel.ChipTuning.Configs;
using Redage.SDK;

namespace NeptuneEvo.VehicleModel.ChipTuning.Methods;

public class BuyController : Script
{
	private static readonly nLog Log = new nLog("BuyController");

	private static Dictionary<int, DateTime> _lastEvent = new Dictionary<int, DateTime>();

	public static void ClearForPlayer(ExtPlayer player)
	{
		if (!(player == null))
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				_lastEvent.Remove(characterData.UUID);
			}
		}
	}

	public static void ClearForUuid(int uuid)
	{
		_lastEvent.Remove(uuid);
	}

	[CustomEvent("e-dev.chipTuning.buy_controller")]
	public static void On(ExtPlayer player, string controllerName, bool isRemove)
	{
		if (!InboundArgs.e_dev_chipTuning_buy_controllerArgs.TryParse(new object[2] { controllerName, isRemove }, out var dto, out var _))
		{
			Controller.ResyncUi(player, null);
			return;
		}
		controllerName = dto.A0;
		isRemove = dto.A1;
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				Controller.ResyncUi(player, null);
				return;
			}
			int uUID = characterData.UUID;
			if (_lastEvent.TryGetValue(uUID, out var value) && (DateTime.Now - value).TotalSeconds < 10.0)
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Подождите немного перед следующей покупкой", 3000);
				Controller.ResyncUi(player, null);
				return;
			}
			_lastEvent[uUID] = DateTime.Now;
			ExtVehicle extVehicle = ExtVehicle.FromVehicle(player.Vehicle);
			if (extVehicle == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы должны находиться в транспортном средстве", 3000);
				Controller.ResyncUi(player, null);
				return;
			}
			if (!player.HasData("chipTuning"))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сначала откройте меню чип-тюнинга на станции", 3000);
				Controller.ResyncUi(player, null);
				return;
			}
			string numberPlate = extVehicle.NumberPlate;
			if (VehicleManager.NeedsVehicleLoadByNumber(numberPlate) && Trigger.IsOnMainThread)
			{
				string hopController = controllerName;
				bool hopRemove = isRemove;
				string hopPlate = numberPlate;
				if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
				{
					await VehicleManager.EnsureVehicleLoadedAsync(hopPlate).ConfigureAwait(continueOnCapturedContext: false);
					Trigger.SetMainTask(() =>
					{
						On(live, hopController, hopRemove);
					}, "On", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\VehicleModel\\ChipTuning\\Methods\\BuyController.cs", 89);
				}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "On", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\VehicleModel\\ChipTuning\\Methods\\BuyController.cs", 86) != TaskQueueAdmitResult.Accepted)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
					Controller.ResyncUi(player, null);
				}
				return;
			}
			NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumber = VehicleManager.GetVehicleToNumber(numberPlate);
			if (ChipTuningAccess.DenyAndNotify(player, vehicleToNumber))
			{
				Controller.ResyncUi(player, null);
				return;
			}
			if (vehicleToNumber == null)
			{
				Controller.ResyncUi(player, null);
				return;
			}
			if (Controller.NeedsChipLoad(vehicleToNumber.SqlId) && Trigger.IsOnMainThread)
			{
				string hopController2 = controllerName;
				bool hopRemove2 = isRemove;
				int hopSqlId = vehicleToNumber.SqlId;
				if (Trigger.SetPlayerDefaultTask(player, (ExtPlayer live, CancellationToken ct) =>
				{
					Controller.GetChipVehicleData(hopSqlId);
					Trigger.SetMainTask(() =>
					{
						On(live, hopController2, hopRemove2);
					}, "On", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\VehicleModel\\ChipTuning\\Methods\\BuyController.cs", 119);
					return Task.CompletedTask;
				}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "On", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\VehicleModel\\ChipTuning\\Methods\\BuyController.cs", 116) != TaskQueueAdmitResult.Accepted)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
					Controller.ResyncUi(player, null);
				}
				return;
			}
			int num = VehiclePrice.Get(vehicleToNumber.Model);
			int salon = VehiclePrice.GetSalon(vehicleToNumber.Model);
			ChipVehicleData chipVehicleData = Controller.GetChipVehicleData(vehicleToNumber.SqlId);
			if (chipVehicleData == null)
			{
				chipVehicleData = new ChipVehicleData
				{
					VehicleId = vehicleToNumber.SqlId
				};
			}
			ControllerSettingsData controllerSettingsData = Controller.Config.ControllerSettings.FirstOrDefault((ControllerSettingsData x) => x.Type == controllerName);
			if (controllerSettingsData == null)
			{
				Log.Write("Attempted invalid controller access: " + player.Name + " (" + controllerName + ")");
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Неизвестный параметр тюнинга", 3000);
				Controller.ResyncUi(player, chipVehicleData);
				return;
			}
			if (isRemove && !chipVehicleData.Controllers.ContainsKey(controllerName))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У вас не установлена данная модификация", 3000);
				Controller.ResyncUi(player, chipVehicleData);
				return;
			}
			ControllerSettingsData chipProduct = controllerSettingsData;
			bool chipIsRemove = isRemove;
			int chipVehiclePrice = num;
			int chipSalonPrice = salon;
			ExtVehicle chipVehicle = extVehicle;
			NeptuneEvo.VehicleData.Models.VehicleData chipVehicleData2 = vehicleToNumber;
			ChipVehicleData chipDataLocal = chipVehicleData;
			string chipControllerName = controllerName;
			if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
			{
				bool flag = chipProduct.Price == null;
				if (!flag)
				{
					flag = await chipProduct.Price.CanPayAsync(live, chipVehiclePrice, chipSalonPrice, chipIsRemove, "Покупка чип-тюнинга").ConfigureAwait(continueOnCapturedContext: false);
				}
				if (!flag)
				{
					await Trigger.RunOnMainThreadAsync(() =>
					{
						Controller.ResyncUi(live, chipDataLocal);
					}, "On", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\VehicleModel\\ChipTuning\\Methods\\BuyController.cs", 173).ConfigureAwait(continueOnCapturedContext: false);
				}
				else
				{
					await Trigger.RunOnMainThreadAsync(() =>
					{
						if (chipIsRemove)
						{
							chipDataLocal.Controllers.Remove(chipControllerName);
						}
						else
						{
							chipDataLocal.Controllers[chipControllerName] = true;
						}
					}, "On", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\VehicleModel\\ChipTuning\\Methods\\BuyController.cs", 176).ConfigureAwait(continueOnCapturedContext: false);
					Controller.SaveOrCreate(chipDataLocal);
					await Trigger.RunOnMainThreadAsync(() =>
					{
						Controller.ApplyVehicleData(chipVehicle, chipVehicleData2.SqlId);
						Controller.ResyncUi(live, chipDataLocal);
						string text = (chipIsRemove ? "удалили" : "установили");
						Notify.Send(live, NotifyType.Success, NotifyPosition.BottomCenter, "Вы успешно " + text + " " + chipProduct.Name + " на свое авто!", 3000);
					}, "On", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\VehicleModel\\ChipTuning\\Methods\\BuyController.cs", 186).ConfigureAwait(continueOnCapturedContext: false);
				}
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "On", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\VehicleModel\\ChipTuning\\Methods\\BuyController.cs", 167) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("BuyController ERROR: " + ex.Message);
			Log.Write("Stack trace: " + ex.StackTrace);
			Controller.ResyncUi(player, null);
		}
		finally
		{
			CharacterData characterData2 = player.GetCharacterData();
			if (characterData2 != null)
			{
				int uuid = characterData2.UUID;
				Timer timer = null;
				timer = new Timer((object? _) =>
				{
					_lastEvent.Remove(uuid);
					timer?.Dispose();
				}, null, 10000, -1);
			}
		}
	}
}
