using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Database;
using GTANetworkAPI;
using LinqToDB;
using Localization;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Debugs;
using NeptuneEvo.Fractions;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Handles;
using NeptuneEvo.Jobs.Models;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Organizations.Player;
using NeptuneEvo.Table.Models;
using NeptuneEvo.Table.Vehicle;
using NeptuneEvo.VehicleData.LocalData;
using NeptuneEvo.VehicleData.LocalData.Models;
using NeptuneEvo.VehicleData.Models;
using Redage.SDK;

namespace NeptuneEvo.Organizations.Table.Vehicle;

public class Repository
{
	private static int _moneyAttemptSeq;

	public static void GetVehicles(ExtPlayer player)
	{
		NeptuneEvo.Table.Vehicle.Repository.GetVehicles(player, TableSideKind.Organization);
	}

	public static void Spawn(ExtPlayer player, string model)
	{
		if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
		{
			await SpawnAsync(live, model).ConfigureAwait(continueOnCapturedContext: false);
		}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Spawn", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Table\\Vehicle\\Repository.cs", 35) != TaskQueueAdmitResult.Accepted)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
		}
	}

	private static async Task SpawnAsync(ExtPlayer player, string model)
	{
		try
		{
			OrganizationMemberData organizationMemberData = player.GetOrganizationMemberData();
			if (organizationMemberData == null)
			{
				return;
			}
			OrganizationData organizationData = Manager.GetOrganizationData(organizationMemberData.Id);
			if (organizationData == null)
			{
				return;
			}
			var (flag, text, flag2) = await VehicleHubBuilder.TrySpawnAsync(player, organizationData, organizationMemberData.Rank, model).ConfigureAwait(continueOnCapturedContext: false);
			if (!flag)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, text ?? "Не удалось вызвать транспорт", 3000);
				return;
			}
			if (flag2)
			{
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText("Машину успешно пригнали на парковку"), 3000);
			}
			else
			{
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.GPSOtmechenoCarFraction), 3000);
			}
			GetVehicles(player);
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	public static async Task<(bool Ok, string? Error)> DeliverGarageVehicleToParkingAsync(ExtPlayer player, OrganizationData organizationData, int playerRank, string number)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return (Ok: false, Error: "Ошибка данных");
			}
			if (characterData.Money < 20)
			{
				return (Ok: false, Error: LangFunc.GetText(LangType.Ru, DataName.NoMoneyNeed, 20 - characterData.Money));
			}
			if (Ticket.IsVehicleTickets(number, VehicleTicketType.Organization))
			{
				return (Ok: false, Error: "Транспорт на штрафстоянке");
			}
			ExtVehicle vehicle = NeptuneEvo.VehicleData.LocalData.Repository.GetVehicleToNumber(VehicleAccess.Organization, number);
			VehicleLocalData vehicleLocalData = vehicle?.GetVehicleLocalData();
			if (vehicle == null || vehicleLocalData == null || vehicleLocalData.Access != VehicleAccess.OrganizationGarage)
			{
				return (Ok: false, Error: "Транспорт не в гараже");
			}
			if (vehicleLocalData.Fraction != organizationData.Id || playerRank < vehicleLocalData.MinRank)
			{
				return (Ok: false, Error: "Недостаточно прав");
			}
			if (vehicleLocalData.Occupants.Count >= 1)
			{
				return (Ok: false, Error: LangFunc.GetText(LangType.Ru, DataName.CarUsed));
			}
			ParkingZoneData closestBot = await Trigger.RunOnMainThreadAsync(() => Rentcar.GetClosestParkingBot(player.Position), "DeliverGarageVehicleToParkingAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Table\\Vehicle\\Repository.cs", 104).ConfigureAwait(continueOnCapturedContext: false);
			if (closestBot == null || closestBot.SpawnPositions == null || closestBot.SpawnPositions.Length == 0)
			{
				return (Ok: false, Error: LangFunc.GetText("Нет доступных позиций для спавна"));
			}
			if (!organizationData.Vehicles.TryGetValue(number, out OrganizationVehicleData organizationVehicle))
			{
				return (Ok: false, Error: "Транспорт не найден");
			}
			string parkOp = EconomyOperationKeys.ForAttempt("organization", "car_park", characterData.UUID, number, Interlocked.Increment(ref _moneyAttemptSeq).ToString());
			if (!(await EconomyMoneyDebit.TryDebitCharacterAsync(player, parkOp, "organization", "car_evac", 20L, "orgCarEvac").ConfigureAwait(continueOnCapturedContext: false)))
			{
				return (Ok: false, Error: LangFunc.GetText(LangType.Ru, DataName.NoMoneyNeed, 20 - characterData.Money));
			}
			int petrol = vehicleLocalData.Petrol;
			float dirt = 0f;
			VehicleLocalStateData vehicleLocalStateData = vehicle?.GetVehicleLocalStateData();
			if (vehicleLocalStateData != null)
			{
				dirt = vehicleLocalStateData.Dirt;
			}
			SpawnPositionData spawnPositionData = Rentcar.TakeNextSpawnPosition(closestBot);
			if (spawnPositionData == null)
			{
				EconomyMoneyDebit.EnqueueRefund(parkOp, "organization", characterData.UUID, 20L, "orgCarEvacRefund");
				return (Ok: false, Error: LangFunc.GetText("Нет доступных позиций для спавна"));
			}
			Vector3 spawnPosition = Rentcar.GetParkingSpawnPosition(spawnPositionData);
			Vector3 spawnRotation = spawnPositionData.Rotation;
			int uuid = characterData.UUID;
			string model = organizationVehicle.model;
			int orgId = organizationData.Id;
			int minRank = organizationVehicle.rank;
			VehicleCustomization customization = organizationVehicle.customization;
			if (!(await Trigger.RunOnMainThreadAsync(() =>
			{
				if (vehicle != null)
				{
					VehicleStreaming.DeleteVehicle(vehicle);
				}
				ExtVehicle extVehicle = VehicleStreaming.CreateVehicle(NAPI.Util.GetHashKey(model), spawnPosition, spawnRotation.Z, 0, 0, number, byte.MaxValue, locked: true, engine: false, 0u, fr: orgId, minrank: minRank, petrol: petrol, workdriv: -1, cm: false, cd: false, cmk: false, by: "NONE", acc: VehicleAccess.Organization, numb: -1, work: JobsId.None, dirt: dirt);
				if (extVehicle == null || !extVehicle.Exists)
				{
					return false;
				}
				Rentcar.MarkParkingSpawn(extVehicle, spawnPosition);
				if (customization != null)
				{
					VehicleManager.OrgApplyCustomization(extVehicle, customization);
				}
				VehicleManager.SafeSetIntoVehicle(player, extVehicle);
				return true;
			}, "DeliverGarageVehicleToParkingAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Table\\Vehicle\\Repository.cs", 140).ConfigureAwait(continueOnCapturedContext: false)))
			{
				EconomyMoneyDebit.EnqueueRefund(parkOp, "organization", uuid, 20L, "orgCarEvacRefund");
				return (Ok: false, Error: "Ошибка вызова транспорта");
			}
			GameLog.Money($"player({uuid})", "server", 20L, "orgCarEvac");
			return (Ok: true, Error: null);
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
			return (Ok: false, Error: "Ошибка вызова транспорта");
		}
	}

	public static void UpdateRank(ExtPlayer player, string number, int rank)
	{
		try
		{
			if (!player.IsOrganizationAccess(RankToAccess.SetVehicleRank))
			{
				return;
			}
			OrganizationMemberData organizationMemberData = player.GetOrganizationMemberData();
			if (organizationMemberData == null)
			{
				return;
			}
			OrganizationData organizationData = Manager.GetOrganizationData(organizationMemberData.Id);
			if (organizationData == null || !organizationData.Vehicles.TryGetValue(number, out OrganizationVehicleData value) || value == null)
			{
				return;
			}
			if (value.rank > organizationMemberData.Rank)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouCantUpToRank), 3000);
				return;
			}
			if (rank > organizationMemberData.Rank)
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
			VehicleLocalData vehicleLocalData = NeptuneEvo.VehicleData.LocalData.Repository.GetVehicleToNumber(VehicleAccess.Organization, number).GetVehicleLocalData();
			if (vehicleLocalData != null && vehicleLocalData.Access == VehicleAccess.Organization && vehicleLocalData.Fraction == organizationMemberData.Id)
			{
				vehicleLocalData.MinRank = rank;
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SuccessEditRankVehWithPrikol, value.model, number), 3000);
			}
			GetVehicles(player);
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				_ = 1;
				try
				{
					await using ServerBD db = ServerDb.OpenMain();
					await db.Orgvehicles.Where((Orgvehicles v) => v.Number == number).Set((Orgvehicles v) => v.Rank, rank).UpdateAsync();
				}
				catch (Exception e2)
				{
					NeptuneEvo.Debugs.Repository.Exception(e2);
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "UpdateRank", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Table\\Vehicle\\Repository.cs", 230) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	public static void RequestSpawnByNumber(ExtPlayer player, string number)
	{
		if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
		{
			var (flag, text) = await SpawnOrganizationByNumberAsync(live, number).ConfigureAwait(continueOnCapturedContext: false);
			if (!flag && !string.IsNullOrEmpty(text))
			{
				Notify.Send(live, NotifyType.Error, NotifyPosition.BottomCenter, text, 3000);
			}
		}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "RequestSpawnByNumber", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Table\\Vehicle\\Repository.cs", 257) != TaskQueueAdmitResult.Accepted)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
		}
	}

	public static async Task<(bool Ok, string? Error)> SpawnOrganizationByNumberAsync(ExtPlayer player, string number)
	{
		_ = 1;
		try
		{
			if (player.GetCharacterData() == null)
			{
				return (Ok: false, Error: "Ошибка данных");
			}
			OrganizationMemberData organizationMemberData = player.GetOrganizationMemberData();
			if (organizationMemberData == null)
			{
				return (Ok: false, Error: "Вы не состоите в семье");
			}
			OrganizationData organizationData = Manager.GetOrganizationData(organizationMemberData.Id);
			if (organizationData == null || !organizationData.Vehicles.TryGetValue(number, out OrganizationVehicleData value))
			{
				return (Ok: false, Error: LangFunc.GetText(LangType.Ru, DataName.VehDoesntExist));
			}
			if (organizationMemberData.Rank < value.rank)
			{
				return (Ok: false, Error: LangFunc.GetText(LangType.Ru, DataName.NoAccess));
			}
			if (Ticket.IsVehicleTickets(number, VehicleTicketType.Organization))
			{
				return (Ok: false, Error: "Транспорт на штрафстоянке");
			}
			ExtVehicle? vehicleToNumber = NeptuneEvo.VehicleData.LocalData.Repository.GetVehicleToNumber(VehicleAccess.OrganizationGarage, number);
			VehicleLocalData vehicleLocalData = vehicleToNumber?.GetVehicleLocalData();
			if (vehicleToNumber != null && vehicleLocalData != null && vehicleLocalData.Access == VehicleAccess.OrganizationGarage)
			{
				var (flag, item) = await DeliverGarageVehicleToParkingAsync(player, organizationData, organizationMemberData.Rank, number).ConfigureAwait(continueOnCapturedContext: false);
				if (flag)
				{
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText("Машину успешно пригнали на парковку"), 3000);
					GetVehicles(player);
					return (Ok: true, Error: null);
				}
				return (Ok: false, Error: item);
			}
			ExtVehicle vehicleToNumber2 = NeptuneEvo.VehicleData.LocalData.Repository.GetVehicleToNumber(VehicleAccess.Organization, number);
			if (vehicleToNumber2 == null)
			{
				return (Ok: false, Error: LangFunc.GetText(LangType.Ru, DataName.VehDoesntExist));
			}
			VehicleLocalData vehicleLocalData2 = vehicleToNumber2.GetVehicleLocalData();
			if (vehicleLocalData2 == null || vehicleLocalData2.Fraction != organizationMemberData.Id || organizationMemberData.Rank < vehicleLocalData2.MinRank)
			{
				return (Ok: false, Error: LangFunc.GetText(LangType.Ru, DataName.NoAccess));
			}
			if (vehicleLocalData2.Occupants.Count >= 1)
			{
				return (Ok: false, Error: LangFunc.GetText(LangType.Ru, DataName.CarUsed));
			}
			await EvacuationAsync(player, number).ConfigureAwait(continueOnCapturedContext: false);
			return (Ok: true, Error: null);
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
			return (Ok: false, Error: "Ошибка вызова транспорта");
		}
	}

	public static async Task<(bool Ok, string? Error)> ReturnOrganizationVehicleToGarageAsync(ExtPlayer player, string number)
	{
		bool charged = false;
		string chargeOp = null;
		int payerUuid = 0;
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return (Ok: false, Error: "Ошибка данных");
			}
			payerUuid = characterData.UUID;
			OrganizationMemberData organizationMemberData = player.GetOrganizationMemberData();
			if (organizationMemberData == null)
			{
				return (Ok: false, Error: "Вы не состоите в семье");
			}
			OrganizationData organizationData = Manager.GetOrganizationData(organizationMemberData.Id);
			if (organizationData == null || !organizationData.Vehicles.TryGetValue(number, out OrganizationVehicleData organizationVehicle))
			{
				return (Ok: false, Error: LangFunc.GetText(LangType.Ru, DataName.VehDoesntExist));
			}
			if (organizationMemberData.Rank < organizationVehicle.rank)
			{
				return (Ok: false, Error: LangFunc.GetText(LangType.Ru, DataName.NoAccess));
			}
			if (Ticket.IsVehicleTickets(number, VehicleTicketType.Organization))
			{
				return (Ok: false, Error: "Транспорт на штрафстоянке");
			}
			if (organizationVehicle.garageId < 0 || organizationVehicle.garageId >= 15)
			{
				return (Ok: false, Error: LangFunc.GetText("Ошибка: неверный идентификатор гаража"));
			}
			ExtVehicle vehicle = NeptuneEvo.VehicleData.LocalData.Repository.GetVehicleToNumber(VehicleAccess.Organization, number);
			VehicleLocalData vehicleLocalData = vehicle?.GetVehicleLocalData();
			if (vehicle != null && vehicleLocalData != null)
			{
				if (vehicleLocalData.Access == VehicleAccess.OrganizationGarage)
				{
					return (Ok: false, Error: LangFunc.GetText(LangType.Ru, DataName.CarNoNeedEvac));
				}
				if (vehicleLocalData.Fraction != organizationData.Id)
				{
					return (Ok: false, Error: LangFunc.GetText(LangType.Ru, DataName.NoAccess));
				}
				if (vehicleLocalData.Occupants != null && vehicleLocalData.Occupants.Count >= 1)
				{
					return (Ok: false, Error: LangFunc.GetText(LangType.Ru, DataName.CarUsed));
				}
			}
			if (characterData.Money < 20)
			{
				return (Ok: false, Error: LangFunc.GetText(LangType.Ru, DataName.NoMoneyNeed, 20 - characterData.Money));
			}
			int petrol = organizationVehicle.petrol;
			float dirt = organizationVehicle.dirt;
			if (vehicleLocalData != null)
			{
				petrol = vehicleLocalData.Petrol;
				VehicleLocalStateData vehicleLocalStateData = vehicle?.GetVehicleLocalStateData();
				if (vehicleLocalStateData != null)
				{
					dirt = vehicleLocalStateData.Dirt;
				}
			}
			string garageOp = EconomyOperationKeys.ForAttempt("organization", "car_garage", characterData.UUID, number, Interlocked.Increment(ref _moneyAttemptSeq).ToString());
			if (!(await EconomyMoneyDebit.TryDebitCharacterAsync(player, garageOp, "organization", "car_evac", 20L, "orgCarEvac").ConfigureAwait(continueOnCapturedContext: false)))
			{
				return (Ok: false, Error: LangFunc.GetText(LangType.Ru, DataName.NoMoneyNeed, 20 - characterData.Money));
			}
			charged = true;
			chargeOp = garageOp;
			if (!(await Trigger.RunOnMainThreadAsync(() =>
			{
				if (vehicle != null)
				{
					VehicleStreaming.DeleteVehicle(vehicle);
				}
				ExtVehicle extVehicle = CreateOrganizationVehicleInGarageSlot(organizationData, number, organizationVehicle, petrol, dirt);
				if (extVehicle == null || !extVehicle.Exists)
				{
					extVehicle = CreateOrganizationVehicleInGarageSlot(organizationData, number, organizationVehicle, organizationVehicle.petrol, organizationVehicle.dirt);
				}
				return extVehicle != null && extVehicle.Exists;
			}, "ReturnOrganizationVehicleToGarageAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Table\\Vehicle\\Repository.cs", 396).ConfigureAwait(continueOnCapturedContext: false)))
			{
				EconomyMoneyDebit.EnqueueRefund(garageOp, "organization", characterData.UUID, 20L, "orgCarEvacRefund");
				charged = false;
				return (Ok: false, Error: "Ошибка вызова транспорта");
			}
			GameLog.Money($"player({characterData.UUID})", "server", 20L, "orgCarEvac");
			return (Ok: true, Error: null);
		}
		catch (Exception e)
		{
			if (charged && !string.IsNullOrEmpty(chargeOp))
			{
				EconomyMoneyDebit.EnqueueRefund(chargeOp, "organization", payerUuid, 20L, "orgCarEvacRefund");
			}
			NeptuneEvo.Debugs.Repository.Exception(e);
			return (Ok: false, Error: "Ошибка вызова транспорта");
		}
	}

	private static ExtVehicle? CreateOrganizationVehicleInGarageSlot(OrganizationData organizationData, string number, OrganizationVehicleData organizationVehicle, int petrol, float dirt)
	{
		if (organizationVehicle.garageId < 0 || organizationVehicle.garageId >= 15)
		{
			return null;
		}
		organizationData.Used[organizationVehicle.garageId] = true;
		uint hashKey = NAPI.Util.GetHashKey(organizationVehicle.model);
		Vector3 pos = Manager.GaragePositions[organizationVehicle.garageId];
		float rot = Manager.GarageRotations[organizationVehicle.garageId];
		uint dimension = organizationData.GetDimension();
		int id = organizationData.Id;
		int rank = organizationVehicle.rank;
		ExtVehicle extVehicle = VehicleStreaming.CreateVehicle(hashKey, pos, rot, 0, 0, number, byte.MaxValue, locked: true, engine: false, dimension, petrol, -1, cm: false, cd: false, cmk: false, "NONE", VehicleAccess.OrganizationGarage, id, -1, JobsId.None, dirt, rank);
		if (extVehicle == null || !extVehicle.Exists)
		{
			return extVehicle;
		}
		if (organizationVehicle.customization != null)
		{
			VehicleManager.OrgApplyCustomization(extVehicle, organizationVehicle.customization);
		}
		return extVehicle;
	}

	public static void Evacuation(ExtPlayer player, string number)
	{
		if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
		{
			await EvacuationAsync(live, number).ConfigureAwait(continueOnCapturedContext: false);
		}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Evacuation", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Table\\Vehicle\\Repository.cs", 464) != TaskQueueAdmitResult.Accepted)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
		}
	}

	private static async Task EvacuationAsync(ExtPlayer player, string number)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			OrganizationMemberData organizationMemberData = player.GetOrganizationMemberData();
			if (organizationMemberData == null)
			{
				return;
			}
			OrganizationData organizationData = Manager.GetOrganizationData(organizationMemberData.Id);
			if (organizationData == null)
			{
				return;
			}
			ExtVehicle vehicle = NeptuneEvo.VehicleData.LocalData.Repository.GetVehicleToNumber(VehicleAccess.Organization, number);
			VehicleLocalData vehicleLocalData = vehicle?.GetVehicleLocalData();
			if (vehicle == null || vehicleLocalData == null || vehicleLocalData.Fraction != organizationMemberData.Id || organizationMemberData.Rank < vehicleLocalData.MinRank)
			{
				return;
			}
			(ParkingZoneData, bool) tuple = await Trigger.RunOnMainThreadAsync(() =>
			{
				ParkingZoneData closestParkingBot = Rentcar.GetClosestParkingBot(player.Position);
				bool item = closestParkingBot != null && Vector3.Distance(player.Position, closestParkingBot.Position) <= 50f;
				return (bot: closestParkingBot, near: item);
			}, "EvacuationAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Table\\Vehicle\\Repository.cs", 494).ConfigureAwait(continueOnCapturedContext: false);
			var (closestBot, _) = tuple;
			if (!tuple.Item2)
			{
				var (flag, text) = await ReturnOrganizationVehicleToGarageAsync(player, number).ConfigureAwait(continueOnCapturedContext: false);
				if (flag)
				{
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CarOtognana), 3000);
					GetVehicles(player);
				}
				else if (!string.IsNullOrEmpty(text))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, text, 3000);
				}
			}
			else if (characterData.Money < 20)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoneyNeed, 20 - characterData.Money), 3000);
			}
			else if (vehicleLocalData.Occupants.Count >= 1)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CarUsed), 3000);
			}
			else
			{
				if (Ticket.IsVehicleTickets(number, VehicleTicketType.Organization) || !organizationData.Vehicles.TryGetValue(number, out OrganizationVehicleData organizationVehicle))
				{
					return;
				}
				if (closestBot == null || closestBot.SpawnPositions == null || closestBot.SpawnPositions.Length == 0)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText("Нет доступных позиций для спавна"), 3000);
					return;
				}
				string evacOp = EconomyOperationKeys.ForAttempt("organization", "car_evac", characterData.UUID, number, Interlocked.Increment(ref _moneyAttemptSeq).ToString());
				if (!(await EconomyMoneyDebit.TryDebitCharacterAsync(player, evacOp, "organization", "car_evac", 20L, "orgCarEvac").ConfigureAwait(continueOnCapturedContext: false)))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoneyNeed, 20 - characterData.Money), 3000);
					return;
				}
				int petrol = vehicleLocalData.Petrol;
				float dirt = 0f;
				VehicleLocalStateData vehicleLocalStateData = vehicle.GetVehicleLocalStateData();
				if (vehicleLocalStateData != null)
				{
					dirt = vehicleLocalStateData.Dirt;
				}
				SpawnPositionData spawnPositionData = Rentcar.TakeNextSpawnPosition(closestBot);
				if (spawnPositionData == null)
				{
					EconomyMoneyDebit.EnqueueRefund(evacOp, "organization", characterData.UUID, 20L, "orgCarEvacRefund");
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText("Нет доступных позиций для спавна"), 3000);
					return;
				}
				Vector3 spawnPosition = Rentcar.GetParkingSpawnPosition(spawnPositionData);
				Vector3 spawnRotation = spawnPositionData.Rotation;
				string model = organizationVehicle.model;
				int orgId = organizationData.Id;
				int minRank = organizationVehicle.rank;
				VehicleCustomization customization = organizationVehicle.customization;
				if (!(await Trigger.RunOnMainThreadAsync(() =>
				{
					VehicleStreaming.DeleteVehicle(vehicle);
					ExtVehicle extVehicle = VehicleStreaming.CreateVehicle(NAPI.Util.GetHashKey(model), spawnPosition, spawnRotation.Z, 0, 0, number, byte.MaxValue, locked: true, engine: false, 0u, fr: orgId, minrank: minRank, petrol: petrol, workdriv: -1, cm: false, cd: false, cmk: false, by: "NONE", acc: VehicleAccess.Organization, numb: -1, work: JobsId.None, dirt: dirt);
					if (extVehicle == null || !extVehicle.Exists)
					{
						CreateOrganizationVehicleInGarageSlot(organizationData, number, organizationVehicle, petrol, dirt);
						return false;
					}
					Rentcar.MarkParkingSpawn(extVehicle, spawnPosition);
					if (customization != null)
					{
						VehicleManager.OrgApplyCustomization(extVehicle, customization);
					}
					VehicleManager.SafeSetIntoVehicle(player, extVehicle);
					return true;
				}, "EvacuationAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Table\\Vehicle\\Repository.cs", 573).ConfigureAwait(continueOnCapturedContext: false)))
				{
					EconomyMoneyDebit.EnqueueRefund(evacOp, "organization", characterData.UUID, 20L, "orgCarEvacRefund");
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText("Ошибка вызова транспорта"), 3000);
				}
				else
				{
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText("Машину успешно пригнали на парковку"), 3000);
					GameLog.Money($"player({characterData.UUID})", "server", 20L, "orgCarEvac");
					GetVehicles(player);
				}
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
			OrganizationMemberData organizationMemberData = player.GetOrganizationMemberData();
			if (organizationMemberData == null)
			{
				return;
			}
			ExtVehicle vehicleToNumber = NeptuneEvo.VehicleData.LocalData.Repository.GetVehicleToNumber(VehicleAccess.Organization, number);
			if (vehicleToNumber == null)
			{
				return;
			}
			VehicleLocalData vehicleLocalData = vehicleToNumber.GetVehicleLocalData();
			if (vehicleLocalData != null)
			{
				if (vehicleLocalData.Access == VehicleAccess.OrganizationGarage)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CarNoNeedEvac), 3000);
				}
				else if (vehicleLocalData.Fraction == organizationMemberData.Id && organizationMemberData.Rank >= vehicleLocalData.MinRank)
				{
					ClientEvents.createWaypoint(player, vehicleToNumber.Position.X, vehicleToNumber.Position.Y);
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.GPSOtmechenoCarFraction), 3000);
				}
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
			OrganizationData organizationData = player.GetOrganizationData();
			if (organizationData == null || !organizationData.IsLeader(player.GetUUID()))
			{
				return;
			}
			Dictionary<string, OrganizationVehicleData> vehicles = organizationData.Vehicles;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				_ = 1;
				try
				{
					await using ServerBD db = ServerDb.OpenMain();
					await db.Orgvehicles.Where((Orgvehicles v) => v.Organization == organizationData.Id).Set((Orgvehicles v) => v.Rank, 0).UpdateAsync();
				}
				catch (Exception e2)
				{
					NeptuneEvo.Debugs.Repository.Exception(e2);
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "DefaultRanks", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Table\\Vehicle\\Repository.cs", 651) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
			if (vehicles != null)
			{
				foreach (string item in vehicles.Keys.ToList())
				{
					if (!vehicles.ContainsKey(item))
					{
						continue;
					}
					vehicles[item].rank = 0;
					ExtVehicle extVehicle = NeptuneEvo.VehicleData.LocalData.Repository.GetVehicleToNumber(VehicleAccess.Organization, item) ?? NeptuneEvo.VehicleData.LocalData.Repository.GetVehicleToNumber(VehicleAccess.OrganizationGarage, item);
					if (!(extVehicle == null))
					{
						VehicleLocalData vehicleLocalData = extVehicle.GetVehicleLocalData();
						if (vehicleLocalData != null && (vehicleLocalData.Access == VehicleAccess.Organization || vehicleLocalData.Access == VehicleAccess.OrganizationGarage) && vehicleLocalData.Fraction == organizationData.Id && extVehicle.NumberPlate == item)
						{
							vehicleLocalData.MinRank = 0;
						}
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

	public static void SetVehiclePercent(ExtPlayer player, string number, int percent)
	{
		try
		{
			if (!player.IsOrganizationAccess(RankToAccess.SetVehicleRank))
			{
				return;
			}
			OrganizationMemberData organizationMemberData = player.GetOrganizationMemberData();
			if (organizationMemberData == null)
			{
				return;
			}
			OrganizationData organizationData = Manager.GetOrganizationData(organizationMemberData.Id);
			if (organizationData != null && organizationData.Vehicles.TryGetValue(number, out OrganizationVehicleData value))
			{
				percent = Math.Max(0, Math.Min(25, percent));
				value.incomePercent = percent;
				if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					_ = 1;
					try
					{
						await using ServerBD db = ServerDb.OpenMain();
						await db.Orgvehicles.Where((Orgvehicles v) => v.Organization == organizationData.Id && v.Number == number).Set((Orgvehicles v) => v.IncomePercent, percent).UpdateAsync();
					}
					catch (Exception e2)
					{
						NeptuneEvo.Debugs.Repository.Exception(e2);
					}
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "SetVehiclePercent", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Table\\Vehicle\\Repository.cs", 716) != TaskQueueAdmitResult.Accepted)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
				}
				GetVehicles(player);
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	public static void ReturnFamilyVehicle(ExtPlayer player, string number)
	{
		if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
		{
			var (flag, text) = await ReturnOrganizationVehicleToGarageAsync(live, number).ConfigureAwait(continueOnCapturedContext: false);
			if (flag)
			{
				Notify.Send(live, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CarOtognana), 3000);
				GetVehicles(live);
			}
			else if (!string.IsNullOrEmpty(text))
			{
				Notify.Send(live, NotifyType.Error, NotifyPosition.BottomCenter, text, 3000);
			}
		}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "ReturnFamilyVehicle", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Table\\Vehicle\\Repository.cs", 743) != TaskQueueAdmitResult.Accepted)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
		}
	}
}
