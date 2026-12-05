using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Database;
using LinqToDB;
using Localization;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Debugs;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Fractions.Progress;
using NeptuneEvo.Handles;
using NeptuneEvo.Table.Models;
using NeptuneEvo.Table.Vehicle;
using NeptuneEvo.VehicleData.LocalData;
using NeptuneEvo.VehicleData.LocalData.Models;
using Redage.SDK;

namespace NeptuneEvo.Fractions.Table.Vehicle;

public class Repository
{
	private static int _moneyAttemptSeq;

	public static void GetVehicles(ExtPlayer player)
	{
		NeptuneEvo.Table.Vehicle.Repository.GetVehicles(player, TableSideKind.Fraction);
	}

	public static void Spawn(ExtPlayer player, string model)
	{
		FractionMemberData fractionMemberData = player.GetFractionMemberData();
		if (fractionMemberData == null)
		{
			return;
		}
		FractionData fractionData = Manager.GetFractionData(fractionMemberData.Id);
		if (fractionData != null)
		{
			if (!VehicleHubBuilder.TrySpawn(player, fractionData, fractionMemberData.Rank, model, out string error))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, error ?? "Не удалось вызвать транспорт", 3000);
				return;
			}
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.GPSOtmechenoCarFraction), 3000);
			NeptuneEvo.Fractions.Progress.Repository.Record(player, "call_vehicle", 1, "vehicle");
			GetVehicles(player);
		}
	}

	public static void UpdateRank(ExtPlayer player, string number, int rank)
	{
		try
		{
			if (!player.IsFractionAccess(RankToAccess.SetVehicleRank))
			{
				return;
			}
			FractionMemberData fractionMemberData = player.GetFractionMemberData();
			if (fractionMemberData == null)
			{
				return;
			}
			FractionData fractionData = Manager.GetFractionData(fractionMemberData.Id);
			if (fractionData == null || !fractionData.Vehicles.TryGetValue(number, out FractionVehicleData value) || value == null)
			{
				return;
			}
			if (value.rank > fractionMemberData.Rank)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouCantUpToRank), 3000);
				return;
			}
			if (rank > fractionMemberData.Rank)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouCantUpVehicleRank), 3000);
				return;
			}
			if (rank < 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantSetNullRank), 3000);
				return;
			}
			value.rank = rank;
			VehicleLocalData vehicleLocalData = NeptuneEvo.VehicleData.LocalData.Repository.GetVehicleToNumber(VehicleAccess.Fraction, number).GetVehicleLocalData();
			if (vehicleLocalData != null)
			{
				vehicleLocalData.MinRank = rank;
			}
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				_ = 1;
				try
				{
					await using ServerBD db = ServerDb.OpenMain();
					await db.Fractionvehicles.Where((Fractionvehicles v) => v.Number == number).Set((Fractionvehicles v) => v.Rank, rank).UpdateAsync();
				}
				catch (Exception e2)
				{
					NeptuneEvo.Debugs.Repository.Exception(e2);
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "UpdateRank", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Table\\Vehicle\\Repository.cs", 92) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
			GetVehicles(player);
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	public static async Task Evacuation(ExtPlayer player, string number)
	{
		if (Thread.CurrentThread.Name == "Main")
		{
			if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
			{
				await Evacuation(live, number);
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Evacuation", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Table\\Vehicle\\Repository.cs", 120) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
			return;
		}
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			FractionMemberData memberFractionData = player.GetFractionMemberData();
			if (memberFractionData == null)
			{
				return;
			}
			FractionData fractionData = Manager.GetFractionData(memberFractionData.Id);
			if (fractionData == null)
			{
				return;
			}
			if (characterData.Money < 20)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoneyNeed, 20 - characterData.Money), 3000);
				return;
			}
			ExtVehicle vehicle = NeptuneEvo.VehicleData.LocalData.Repository.GetVehicleToNumber(VehicleAccess.Fraction, number);
			string evacOp;
			if (vehicle == null || !vehicle.Exists)
			{
				if (!fractionData.Vehicles.ContainsKey(number))
				{
					return;
				}
				evacOp = EconomyOperationKeys.ForAttempt("fraction", "car_evac", characterData.UUID, number, Interlocked.Increment(ref _moneyAttemptSeq).ToString());
				if (!(await EconomyMoneyDebit.TryDebitCharacterAsync(player, evacOp, "fraction", "car_evac", 20L, "fracCarEvac")))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoneyNeed, 20 - characterData.Money), 3000);
					return;
				}
				vehicle = Configs.SpawnFractionCar(memberFractionData.Id, number);
				if (vehicle == null)
				{
					EconomyMoneyDebit.EnqueueRefund(evacOp, "fraction", characterData.UUID, 20L, "fracCarEvacRefund");
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CarCantOtognat), 3000);
				}
				else
				{
					GameLog.Money($"player({characterData.UUID})", "server", 20L, "fracCarEvac");
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.FractionCarOtognana), 3000);
					GetVehicles(player);
				}
				return;
			}
			VehicleLocalData vehicleLocalData = vehicle.GetVehicleLocalData();
			if (vehicleLocalData == null || vehicleLocalData.Fraction != memberFractionData.Id || memberFractionData.Rank < vehicleLocalData.MinRank)
			{
				return;
			}
			if (VehicleManager.HasLiveOccupants(vehicle))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CarUsed), 3000);
				return;
			}
			if (Main.GetSharedData(vehicle, "IS_POSTAVKA_VEHICLE", defaultValue: false))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CarCantOtognat), 3000);
				return;
			}
			evacOp = EconomyOperationKeys.ForAttempt("fraction", "car_respawn", characterData.UUID, number, Interlocked.Increment(ref _moneyAttemptSeq).ToString());
			if (!(await EconomyMoneyDebit.TryDebitCharacterAsync(player, evacOp, "fraction", "car_respawn", 20L, "fracCarRespawn")))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoneyNeed, 20 - characterData.Money), 3000);
			}
			else if (!Admin.RespawnFractionCar(vehicle, isEvacuation: true))
			{
				EconomyMoneyDebit.EnqueueRefund(evacOp, "fraction", characterData.UUID, 20L, "fracCarRespawnRefund");
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CarCantOtognat), 3000);
			}
			else
			{
				GameLog.Money($"player({characterData.UUID})", "server", 20L, "fracCarEvac");
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.FractionCarOtognana), 3000);
				GetVehicles(player);
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	public static void Gps(ExtPlayer player, string number)
	{
		try
		{
			FractionMemberData fractionMemberData = player.GetFractionMemberData();
			if (fractionMemberData == null)
			{
				return;
			}
			ExtVehicle vehicleToNumber = NeptuneEvo.VehicleData.LocalData.Repository.GetVehicleToNumber(VehicleAccess.Fraction, number);
			VehicleLocalData vehicleLocalData = vehicleToNumber.GetVehicleLocalData();
			if (vehicleLocalData != null && vehicleLocalData.Fraction == fractionMemberData.Id && fractionMemberData.Rank >= vehicleLocalData.MinRank)
			{
				if (vehicleToNumber != null)
				{
					ClientEvents.createWaypoint(player, vehicleToNumber.Position.X, vehicleToNumber.Position.Y);
				}
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.GPSOtmechenoCarFraction), 3000);
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	public static void DefaultRanks(ExtPlayer player, bool notify = true)
	{
		try
		{
			if (player.GetCharacterData() == null)
			{
				return;
			}
			FractionMemberData fractionMemberData = player.GetFractionMemberData();
			if (fractionMemberData == null)
			{
				return;
			}
			FractionData fractionData = Manager.GetFractionData(fractionMemberData.Id);
			if (fractionData == null || !fractionData.IsLeader(fractionMemberData.Rank))
			{
				return;
			}
			Dictionary<string, FractionVehicleData> vehicles = fractionData.Vehicles;
			List<string> list = new List<string>();
			foreach (string item in vehicles.Keys.ToList())
			{
				if (NeptuneEvo.VehicleData.LocalData.Repository.IsVehicleToNumber(VehicleAccess.Fraction, item))
				{
					list.Add(item);
				}
			}
			foreach (string item2 in list)
			{
				if (vehicles.ContainsKey(item2))
				{
					ExtVehicle vehicleToNumber = NeptuneEvo.VehicleData.LocalData.Repository.GetVehicleToNumber(VehicleAccess.Fraction, item2);
					if (!(vehicleToNumber == null))
					{
						Commands.SetFracVehRank(player, vehicleToNumber, vehicles[item2].defaultRank);
					}
				}
			}
			if (notify)
			{
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SucResetDefaultVehRanks), 4500);
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}
}
