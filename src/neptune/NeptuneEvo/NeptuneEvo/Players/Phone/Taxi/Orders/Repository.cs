using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GTANetworkAPI;
using Localization;
using NeptuneEvo.Accounts;
using NeptuneEvo.BattlePass;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.CustomEvents.Generated.Payloads;
using NeptuneEvo.Handles;
using NeptuneEvo.Jobs;
using NeptuneEvo.Jobs.Models;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Players.Phone.Taxi.Models;
using NeptuneEvo.Premium;
using NeptuneEvo.Quests;
using NeptuneEvo.Utils;
using NeptuneEvo.VehicleData.LocalData;
using NeptuneEvo.VehicleData.LocalData.Models;
using Redage.SDK;

namespace NeptuneEvo.Players.Phone.Taxi.Orders;

public class Repository
{
	private static int OneMileagePrice = 30;

	private const float TaxiPayTeleportDeltaMeters = 200f;

	private const int TaxiPayMaxKmPerCall = 3;

	private const int TaxiPayMaxKmPerWindow = 3;

	private static readonly TimeSpan TaxiPayWindow = TimeSpan.FromSeconds(5.0);

	public static void StartWork(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null || player.GetCharacterData() == null || WorkManager.BlockCivilianWorkIfOnDuty(player))
		{
			return;
		}
		sessionData.WorkData.OnWork = true;
		List<JobOrderRow> list = new List<JobOrderRow>();
		foreach (NeptuneEvo.Players.Phone.Taxi.Models.TaxiData orders in NeptuneEvo.Players.Phone.Taxi.Repository.OrdersList)
		{
			if (orders.Driver != null)
			{
				continue;
			}
			ExtPlayer player2 = orders.Player;
			if (player2 == null || !player2.IsCharacterData())
			{
				continue;
			}
			SessionData sessionData2 = player2.GetSessionData();
			if (sessionData2 != null)
			{
				CharacterData characterData = player2.GetCharacterData();
				if (characterData != null)
				{
					list.Add(new JobOrderRow
					{
						uuid = characterData.UUID,
						name = sessionData2.Name,
						posX = player2.Position.X,
						posY = player2.Position.Y,
						posZ = player2.Position.Z
					});
				}
			}
		}
		ClientEvents.client_phone_taxijob_init(player, EventJson.Of(list));
	}

	public static void OnTake(ExtPlayer player, int id)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null || sessionData.TaxiData.Driver != null || sessionData.TaxiData.Passager != null)
		{
			return;
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return;
		}
		ExtVehicle extVehicle = ((player.Vehicle != null) ? ExtVehicle.FromVehicle(player.Vehicle) : null);
		if (!(extVehicle != null) || !extVehicle.Exists || characterData.WorkID != 3 || (sessionData.RentData == null && !sessionData.WorkData.OnWork))
		{
			return;
		}
		NeptuneEvo.Players.Phone.Taxi.Models.TaxiData taxiData = NeptuneEvo.Players.Phone.Taxi.Repository.OrdersList.FirstOrDefault((NeptuneEvo.Players.Phone.Taxi.Models.TaxiData ol) => ol.PlayerUUID == id);
		if (taxiData == null || !taxiData.Player.IsCharacterData())
		{
			return;
		}
		taxiData.Driver = player;
		GetSelect(player, isTake: true);
		ClientEvents.client_phone_taxi_updateOrder(taxiData.Player, sessionData.Name, extVehicle.NumberPlate, player.Position.X, player.Position.Y, player.Position.Z);
		taxiData.DriverTimer = Timers.Start(2500, () =>
		{
			OnUpdatePos(player, taxiData.Player);
		}, isnapitask: true, "OnTake", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Phone\\Taxi\\Orders\\Repository.cs", 102);
		foreach (ExtPlayer item in NeptuneEvo.Players.Phone.Taxi.Repository.GetListTaxi())
		{
			if (item.IsCharacterData())
			{
				ClientEvents.client_phone_taxijob_dell(item, taxiData.PlayerUUID);
			}
		}
	}

	public static void OnUpdatePos(ExtPlayer player, ExtPlayer target)
	{
		if (!target.IsCharacterData())
		{
			return;
		}
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			return;
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return;
		}
		if (player.Position.DistanceTo2D(target.Position) < 10f)
		{
			ClientEvents.phone_notify(player, 228, "Ваше такси подъехало!", 8);
			NeptuneEvo.Players.Phone.Taxi.Repository.OnCancel(target, isDisconnect: false, isNotRemove: false);
			return;
		}
		ExtVehicle extVehicle = ((player.Vehicle != null) ? ExtVehicle.FromVehicle(player.Vehicle) : null);
		if (extVehicle != null && extVehicle.Exists && characterData.WorkID == 3 && (sessionData.RentData != null || sessionData.WorkData.OnWork))
		{
			ClientEvents.client_phone_taxi_updatePosOrder(target, player.Position.X, player.Position.Y, player.Position.Z);
		}
	}

	public static void GetSelect(ExtPlayer player, bool isTake = false)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			return;
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return;
		}
		ClientphoneTaxijobInitSelectA0Payload value = null;
		if (characterData.WorkID == 3 && (sessionData.RentData != null || sessionData.WorkData.OnWork))
		{
			NeptuneEvo.Players.Phone.Taxi.Models.TaxiData taxiData = NeptuneEvo.Players.Phone.Taxi.Repository.OrdersList.FirstOrDefault((NeptuneEvo.Players.Phone.Taxi.Models.TaxiData ol) => ol.Driver == player);
			if (taxiData != null && taxiData.Player != null)
			{
				value = new ClientphoneTaxijobInitSelectA0Payload
				{
					name = taxiData.Player.Name,
					x = taxiData.Player.Position.X,
					y = taxiData.Player.Position.Y,
					z = taxiData.Player.Position.Z
				};
			}
		}
		else
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NotWorkTaxi), 3000);
		}
		ClientEvents.client_phone_taxijob_initSelect(player, EventJson.Of(value), isTake);
	}

	public static void OnPlayerEnterVehicle(ExtPlayer player, ExtVehicle vehicle, sbyte seatId)
	{
		if (seatId == 0)
		{
			return;
		}
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null || player.GetCharacterData() == null)
		{
			return;
		}
		VehicleLocalData vehicleLocalData = vehicle.GetVehicleLocalData();
		if (vehicleLocalData == null || vehicleLocalData.WorkId != JobsId.Taxi)
		{
			return;
		}
		if (vehicleLocalData.WorkDriver != -1)
		{
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.GiveTochkaZ), 5000);
			ExtPlayer driverPlayer = Main.GetPlayerByUUID(vehicleLocalData.WorkDriver);
			if (driverPlayer == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.TaxiNoDriver), 3000);
				VehicleManager.WarpPlayerOutOfVehicle(player);
				return;
			}
			SessionData sessionData2 = driverPlayer.GetSessionData();
			if (sessionData2 != null)
			{
				NeptuneEvo.Players.Phone.Taxi.Models.TaxiData taxiData = NeptuneEvo.Players.Phone.Taxi.Repository.OrdersList.FirstOrDefault((NeptuneEvo.Players.Phone.Taxi.Models.TaxiData ol) => ol.Driver == driverPlayer);
				if (taxiData != null)
				{
					if (taxiData.Player != player)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.TaxiNoDriver), 3000);
						VehicleManager.WarpPlayerOutOfVehicle(player);
						return;
					}
					NeptuneEvo.Players.Phone.Taxi.Repository.OnCancel(player, isDisconnect: false, isNotRemove: false);
				}
				sessionData2.TaxiData.Passager = player;
				sessionData2.TaxiData.LastTaxiPayPos = driverPlayer.Position;
				sessionData2.TaxiData.TaxiPayAccruedMeters = 0f;
				sessionData2.TaxiData.TaxiPayWindowStart = DateTime.MinValue;
				sessionData2.TaxiData.TaxiPayKmInWindow = 0;
				ClientEvents.client_phone_taxi_openCounter(driverPlayer, player.Name, false);
				ClientEvents.vehicles_mileage_onUpdate(driverPlayer);
				NeptuneEvo.BattlePass.Repository.UpdateReward(driverPlayer, 65);
				sessionData.TaxiData.Driver = driverPlayer;
				ClientEvents.client_phone_taxi_openCounter(player, driverPlayer.Name, true);
				return;
			}
		}
		Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.TaxiNoDriver), 3000);
		VehicleManager.WarpPlayerOutOfVehicle(player);
	}

	public static void OnPlayerDisconnect(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			return;
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return;
		}
		if (sessionData.TaxiData.Driver != null)
		{
			ExtPlayer driver = sessionData.TaxiData.Driver;
			SessionData sessionData2 = driver.GetSessionData();
			if (sessionData2 != null)
			{
				sessionData2.TaxiData.Passager = null;
				ClientEvents.client_phone_taxi_closeCounter(driver);
				Notify.Send(driver, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PassengerCancel), 5000);
			}
		}
		if (characterData.WorkID == 3 && sessionData.TaxiData.Passager != null)
		{
			ExtPlayer passager = sessionData.TaxiData.Passager;
			SessionData sessionData3 = passager.GetSessionData();
			if (sessionData3 != null)
			{
				sessionData3.TaxiData.Driver = null;
				ClientEvents.client_phone_taxi_closeCounter(passager);
				Notify.Send(passager, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.DriverCancel), 10000);
			}
		}
	}

	public static void OnPlayerExitVehicle(ExtPlayer player, ExtVehicle vehicle)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null || player.GetCharacterData() == null)
		{
			return;
		}
		VehicleLocalData vehicleLocalData = vehicle.GetVehicleLocalData();
		if (vehicleLocalData != null && vehicleLocalData.WorkId == JobsId.Taxi && sessionData.TaxiData.Driver != null)
		{
			ExtPlayer driver = sessionData.TaxiData.Driver;
			SessionData sessionData2 = driver.GetSessionData();
			if (sessionData2 != null)
			{
				sessionData2.TaxiData.Passager = null;
				ClientEvents.client_phone_taxi_closeCounter(driver);
				Notify.Send(driver, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PassengerCancel), 5000);
			}
			sessionData.TaxiData.Driver = null;
			ClientEvents.client_phone_taxi_closeCounter(player);
		}
	}

	public static void EndWork(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null || player.GetCharacterData() == null || !sessionData.WorkData.OnWork)
		{
			return;
		}
		Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.EndWorkDay), 3000);
		sessionData.WorkData.OnWork = false;
		ClientEvents.client_phone_taxijob_jobEnd(player);
		if (sessionData.TaxiData.Passager != null)
		{
			ExtPlayer passager = sessionData.TaxiData.Passager;
			sessionData.TaxiData.Passager = null;
			ClientEvents.client_phone_taxi_closeCounter(player);
			SessionData sessionData2 = passager.GetSessionData();
			if (sessionData2 != null)
			{
				sessionData2.TaxiData.Driver = null;
				ClientEvents.client_phone_taxi_closeCounter(passager);
				Notify.Send(passager, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.TaxiDriverLost), 3000);
			}
		}
	}

	public static int AccruePayableTaxiKm(ref float accruedMeters, float deltaMeters, int maxKmPerCall = 3)
	{
		if (deltaMeters <= 0f || float.IsNaN(deltaMeters) || float.IsInfinity(deltaMeters))
		{
			return 0;
		}
		if (deltaMeters > 200f)
		{
			return 0;
		}
		accruedMeters += deltaMeters;
		int num = (int)(accruedMeters / 1000f);
		if (num <= 0)
		{
			return 0;
		}
		if (num > maxKmPerCall)
		{
			num = maxKmPerCall;
		}
		accruedMeters -= (float)num * 1000f;
		return num;
	}

	public static void TaxiPayFromServerPosition(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null || player.GetCharacterData() == null)
		{
			return;
		}
		ExtPlayer passager = sessionData.TaxiData.Passager;
		if (passager == null || !passager.IsCharacterData() || !passager.Exists || !player.IsInVehicle || !passager.IsInVehicle || player.Vehicle != passager.Vehicle)
		{
			return;
		}
		Vector3 position = player.Position;
		Vector3 lastTaxiPayPos = sessionData.TaxiData.LastTaxiPayPos;
		if (lastTaxiPayPos == null)
		{
			sessionData.TaxiData.LastTaxiPayPos = position;
			return;
		}
		float num = position.DistanceTo(lastTaxiPayPos);
		sessionData.TaxiData.LastTaxiPayPos = position;
		if (num > 200f)
		{
			sessionData.TaxiData.TaxiPayAccruedMeters = 0f;
			return;
		}
		float accruedMeters = sessionData.TaxiData.TaxiPayAccruedMeters;
		int num2 = AccruePayableTaxiKm(ref accruedMeters, num);
		sessionData.TaxiData.TaxiPayAccruedMeters = accruedMeters;
		if (num2 <= 0)
		{
			return;
		}
		DateTime nowMsk = ServerTime.NowMsk;
		if (sessionData.TaxiData.TaxiPayWindowStart == DateTime.MinValue || nowMsk - sessionData.TaxiData.TaxiPayWindowStart > TaxiPayWindow)
		{
			sessionData.TaxiData.TaxiPayWindowStart = nowMsk;
			sessionData.TaxiData.TaxiPayKmInWindow = 0;
		}
		int num3 = 3 - sessionData.TaxiData.TaxiPayKmInWindow;
		if (num3 > 0)
		{
			if (num2 > num3)
			{
				num2 = num3;
			}
			sessionData.TaxiData.TaxiPayKmInWindow += num2;
			TaxiPay(player, num2);
		}
	}

	public static async Task TaxiPay(ExtPlayer player, int mileage)
	{
		if (Thread.CurrentThread.Name == "Main")
		{
			if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
			{
				await TaxiPay(live, mileage);
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "TaxiPay", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Phone\\Taxi\\Orders\\Repository.cs", 423) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
			return;
		}
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			return;
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null || player.GetAccountData() == null || mileage <= 0)
		{
			return;
		}
		ExtPlayer target = sessionData.TaxiData.Passager;
		if (target == null || !target.IsCharacterData() || !player.IsInVehicle || !target.IsInVehicle || player.Vehicle != target.Vehicle || target.GetSessionData() == null)
		{
			return;
		}
		CharacterData targetCharacterData = target.GetCharacterData();
		if (targetCharacterData == null)
		{
			return;
		}
		long price = Convert.ToInt64((float)(mileage * OneMileagePrice) * NeptuneEvo.Premium.Repository.GetJobPayMultiplier(player) * (float)Main.ServerSettings.MoneyMultiplier);
		if (sessionData.WorkData.LastClientTime < DateTime.Now)
		{
			if (characterData.JobSkills.ContainsKey(3))
			{
				if (characterData.JobSkills[3] < 1000)
				{
					characterData.JobSkills[3]++;
				}
			}
			else
			{
				characterData.JobSkills.Add(3, 1);
			}
			sessionData.WorkData.LastClientTime = DateTime.Now.AddMinutes(5.0);
		}
		if (UpdateData.CanIChange(target, price, errortext: true) != byte.MaxValue)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У игрока не хватает денег для оплаты.", 6000);
			return;
		}
		if (!(await PeerTransferStore.TryPeerCashTransferAsync(target, player, price, "taxi", "fare")))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У игрока не хватает денег для оплаты.", 6000);
			return;
		}
		ClientEvents.client_phone_taxi_updateCounter(player, (int)price);
		ClientEvents.client_phone_taxi_updateCounter(target, (int)price);
		NeptuneEvo.BattlePass.Repository.UpdateReward(player, 59);
		NeptuneEvo.BattlePass.Repository.UpdateReward(target, 95);
		NeptuneEvo.BattlePass.Repository.UpdateReward(player, 2);
		NeptuneEvo.BattlePass.Repository.UpdateReward(player, 159);
		GameLog.Money($"player({targetCharacterData.UUID})", $"player({characterData.UUID})", price, "taxiPay");
		Zdobich.AddWorkQuestEarnings(player, price);
	}
}
