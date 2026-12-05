using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GTANetworkAPI;
using NeptuneEvo.Character;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using NeptuneEvo.VehicleData.Models;
using NeptuneEvo.VehicleModel.ChipTuning.Classes;
using NeptuneEvo.VehicleModel.ChipTuning.Configs;
using Redage.SDK;

namespace NeptuneEvo.VehicleModel.ChipTuning.Methods;

public class BuyHandling : Script
{
	private static readonly nLog Log = new nLog("BuyController");

	[CustomEvent("e-dev.chipTuning.buy_handling")]
	public void On(ExtPlayer player, string handlingName, decimal value, bool isRemove)
	{
		if (!InboundArgs.e_dev_chipTuning_buy_handlingArgs.TryParse(new object[3] { handlingName, value, isRemove }, out var dto, out var _))
		{
			Controller.ResyncUi(player, null);
			return;
		}
		handlingName = dto.A0;
		value = (decimal)dto.A1;
		isRemove = dto.A2;
		try
		{
			if ((object)player == null || !player.Exists)
			{
				return;
			}
			if (player.GetCharacterData() == null)
			{
				Controller.ResyncUi(player, null);
				return;
			}
			ExtVehicle extVehicle = ExtVehicle.FromVehicle(player.Vehicle);
			if ((object)extVehicle == null)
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
				string hopHandling = handlingName;
				decimal hopValue = value;
				bool hopRemove = isRemove;
				string hopPlate = numberPlate;
				if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
				{
					await VehicleManager.EnsureVehicleLoadedAsync(hopPlate).ConfigureAwait(continueOnCapturedContext: false);
					Trigger.SetMainTask(() =>
					{
						On(live, hopHandling, hopValue, hopRemove);
					}, "On", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\VehicleModel\\ChipTuning\\Methods\\BuyHandling.cs", 70);
				}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "On", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\VehicleModel\\ChipTuning\\Methods\\BuyHandling.cs", 67) != TaskQueueAdmitResult.Accepted)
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
				string hopHandling2 = handlingName;
				decimal hopValue2 = value;
				bool hopRemove2 = isRemove;
				int hopSqlId = vehicleToNumber.SqlId;
				if (Trigger.SetPlayerDefaultTask(player, (ExtPlayer live, CancellationToken ct) =>
				{
					Controller.GetChipVehicleData(hopSqlId);
					Trigger.SetMainTask(() =>
					{
						On(live, hopHandling2, hopValue2, hopRemove2);
					}, "On", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\VehicleModel\\ChipTuning\\Methods\\BuyHandling.cs", 101);
					return Task.CompletedTask;
				}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "On", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\VehicleModel\\ChipTuning\\Methods\\BuyHandling.cs", 98) != TaskQueueAdmitResult.Accepted)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
					Controller.ResyncUi(player, null);
				}
				return;
			}
			ChipVehicleData chipVehicleData = Controller.GetChipVehicleData(vehicleToNumber.SqlId) ?? new ChipVehicleData
			{
				VehicleId = vehicleToNumber.SqlId
			};
			HandlingSettingsData handlingSettingsData = Controller.Config.HandlingSettings.FirstOrDefault((HandlingSettingsData x) => string.Equals(x.HandlingParam, handlingName, StringComparison.Ordinal));
			if (handlingSettingsData == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Неизвестный параметр тюнинга", 3000);
				Controller.ResyncUi(player, chipVehicleData);
				return;
			}
			HashSet<string> hashSet = new HashSet<string> { "mark2", "supragr", "priora", "subwrx", "rx7", "370z", "s15", "a80", "lewis", "ferocid" };
			HashSet<string> hashSet2 = new HashSet<string> { "fTractionCurveMax", "fTractionCurveMin" };
			if (hashSet.Contains((vehicleToNumber.Model ?? "").ToLower()) && hashSet2.Contains(handlingName))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "На данное ТС нельзя установить данную модификацию", 3000);
				Controller.ResyncUi(player, chipVehicleData);
				return;
			}
			if (isRemove && !chipVehicleData.Handlings.ContainsKey(handlingName))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У вас не установлена данная модификация", 3000);
				Controller.ResyncUi(player, chipVehicleData);
				return;
			}
			int num = VehiclePrice.Get(vehicleToNumber.Model);
			int salon = VehiclePrice.GetSalon(vehicleToNumber.Model);
			HandlingSettingsData chipProduct = handlingSettingsData;
			bool chipIsRemove = isRemove;
			int chipVehiclePrice = num;
			int chipSalonPrice = salon;
			ExtVehicle chipVehicle = extVehicle;
			NeptuneEvo.VehicleData.Models.VehicleData chipVehicleData2 = vehicleToNumber;
			ChipVehicleData chipDataLocal = chipVehicleData;
			string chipHandlingName = handlingName;
			decimal chipValue = value;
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
					}, "On", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\VehicleModel\\ChipTuning\\Methods\\BuyHandling.cs", 162).ConfigureAwait(continueOnCapturedContext: false);
				}
				else
				{
					await Trigger.RunOnMainThreadAsync(() =>
					{
						decimal num2 = chipValue;
						if (!chipIsRemove)
						{
							if (chipProduct.DependsOnDefault)
							{
								if (num2 < -5m)
								{
									num2 = -5m;
								}
								if (num2 > 5m)
								{
									num2 = 5m;
								}
							}
							else
							{
								if (num2 < chipProduct.Min)
								{
									num2 = chipProduct.Min;
								}
								if (num2 > chipProduct.Max)
								{
									num2 = chipProduct.Max;
								}
								if (chipProduct.Step > 0m)
								{
									decimal num3 = Math.Round((num2 - chipProduct.Min) / chipProduct.Step);
									num2 = chipProduct.Min + num3 * chipProduct.Step;
									if (num2 > chipProduct.Max)
									{
										num2 = chipProduct.Max;
									}
									if (num2 < chipProduct.Min)
									{
										num2 = chipProduct.Min;
									}
								}
							}
						}
						if (chipIsRemove)
						{
							chipDataLocal.Handlings.Remove(chipHandlingName);
						}
						else if (chipDataLocal.Handlings.ContainsKey(chipHandlingName))
						{
							chipDataLocal.Handlings[chipHandlingName] = num2;
						}
						else
						{
							chipDataLocal.Handlings.TryAdd(chipHandlingName, num2);
						}
					}, "On", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\VehicleModel\\ChipTuning\\Methods\\BuyHandling.cs", 165).ConfigureAwait(continueOnCapturedContext: false);
					Controller.SaveOrCreate(chipDataLocal);
					await Trigger.RunOnMainThreadAsync(() =>
					{
						Controller.ApplyVehicleData(chipVehicle, chipVehicleData2.SqlId);
						Controller.ResyncUi(live, chipDataLocal);
						string text = (chipIsRemove ? "удалили" : "установили");
						Notify.Send(live, NotifyType.Success, NotifyPosition.BottomCenter, "Вы успешно " + text + " " + chipProduct.Name + " на свое авто!", 3000);
					}, "On", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\VehicleModel\\ChipTuning\\Methods\\BuyHandling.cs", 204).ConfigureAwait(continueOnCapturedContext: false);
				}
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "On", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\VehicleModel\\ChipTuning\\Methods\\BuyHandling.cs", 156) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
		catch (Exception ex)
		{
			Console.WriteLine("Exception in BuyHandling.On: " + ex.Message);
			Controller.ResyncUi(player, null);
		}
	}
}
