using System;
using GTANetworkAPI;
using Localization;
using NeptuneEvo.Accounts;
using NeptuneEvo.BattlePass;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.MoneySystem;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Premium;
using NeptuneEvo.Quests;
using NeptuneEvo.Utils.Sync;
using Redage.SDK;

namespace NeptuneEvo.Jobs;

internal class Collector : Script
{
	private static readonly nLog Log = new nLog("Jobs.Collector");

	private const string DataRentPed = "COLLECTOR_RENT_PED";

	public static readonly Vector3 TakeMoneyPosition = new Vector3(915.9069, -1265.255, 24.50912);

	public static void OpenNpcMenu(ExtPlayer player, int pedIndex)
	{
		WorkManager.OpenRentJobNpcMenu(player, pedIndex, 7, "npc_collector", "COLLECTOR_RENT_PED");
	}

	public static void Take(ExtPlayer player, int index)
	{
		WorkManager.TakeRentJobNpc(player, index, 7, "COLLECTOR_RENT_PED");
	}

	[ServerEvent(Event.ResourceStart)]
	public void Event_ResourceStart()
	{
		if (ServerBootCoordinator.DeferResourceStart("NeptuneEvo.Jobs.Collector.Event_ResourceStart", () =>
		{
			Event_ResourceStart();
		}))
		{
			return;
		}
		try
		{
			CustomColShape.CreateCylinderColShape(TakeMoneyPosition, 1f, 3f, 0u, ColShapeEnums.TakeMoney);
			NAPI.Marker.CreateMarker(1, TakeMoneyPosition - new Vector3(0.0, 0.0, 0.7), new Vector3(), new Vector3(), 1f, new Color(255, 255, 255, 220), bobUpAndDown: false, 0u);
			NAPI.TextLabel.CreateTextLabel(Main.StringToU16(LangFunc.GetText(LangType.Ru, DataName.TakeMeshki)), TakeMoneyPosition + new Vector3(0.0, 0.0, 0.3), 30f, 0.4f, 0, new Color(255, 255, 255), entitySeethrough: true, 0u);
		}
		catch (Exception ex)
		{
			Log.Write("Event_ResourceStart Exception: " + ex.ToString());
		}
	}

	public static void OnHired(ExtPlayer player)
	{
		ApplyWorkUniform(player);
	}

	public static void ApplyWorkUniform(ExtPlayer player)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData != null)
		{
			if (characterData.Gender)
			{
				ClothesComponents.SetSpecialClothes(player, 0, 63, 9);
				ClothesComponents.SetSpecialClothes(player, 11, 132, 0);
				ClothesComponents.SetSpecialClothes(player, 4, 33, 0);
				ClothesComponents.SetSpecialClothes(player, 6, 24, 0);
				ClothesComponents.SetSpecialClothes(player, 8, 129, 0);
			}
			else
			{
				ClothesComponents.SetSpecialClothes(player, 0, 63, 9);
				ClothesComponents.SetSpecialClothes(player, 11, 129, 0);
				ClothesComponents.SetSpecialClothes(player, 4, 32, 0);
				ClothesComponents.SetSpecialClothes(player, 6, 24, 0);
				ClothesComponents.SetSpecialClothes(player, 8, 159, 0);
			}
			NeptuneEvo.Chars.Repository.LoadAccessories(player);
		}
	}

	public static void StartWork(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData != null && player.GetCharacterData() != null && !WorkManager.BlockCivilianWorkIfOnDuty(player))
		{
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.InkassStart), 3000);
			sessionData.WorkData.Packages = ((Main.ServerNumber == 0) ? 2 : 15);
			if (!player.IsInVehicle)
			{
				Attachments.AddAttachment(player, Attachments.AttachmentsName.MoneyBag);
			}
			sessionData.WorkData.OnWork = true;
			EconomyRewardTicks.BeginWorkSession(sessionData.WorkData);
			SetAtmPoint(player);
		}
	}

	public static bool EndWork(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			return false;
		}
		if (sessionData.WorkData.OnWork)
		{
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.EndWorkDay), 3000);
			sessionData.WorkData.OnWork = false;
			ClientEvents.deleteCheckpoint(player, 16.ToString());
			ClientEvents.deleteWorkBlip(player);
			Attachments.RemoveAttachment(player, Attachments.AttachmentsName.MoneyBag);
			return true;
		}
		return false;
	}

	[ServerEvent(Event.PlayerEnterVehicle)]
	public void OnPlayerEnterVehicle(ExtPlayer player, Vehicle vehicle, sbyte seatId)
	{
		if (player == null || vehicle == null)
		{
			return;
		}
		ExtVehicle extVehicle = ExtVehicle.FromVehicle(vehicle);
		if (extVehicle == null || !extVehicle.Exists)
		{
			return;
		}
		SessionData sessionData = player.GetSessionData();
		if (sessionData != null)
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null && characterData.WorkID == 7 && sessionData.WorkData.Packages > 0)
			{
				Attachments.RemoveAttachment(player, Attachments.AttachmentsName.MoneyBag);
			}
		}
	}

	[ServerEvent(Event.PlayerExitVehicle)]
	public void OnPlayerExitVehicle(ExtPlayer player, Vehicle vehicle)
	{
		if (player == null || vehicle == null)
		{
			return;
		}
		ExtVehicle extVehicle = ExtVehicle.FromVehicle(vehicle);
		if (extVehicle == null || !extVehicle.Exists)
		{
			return;
		}
		SessionData sessionData = player.GetSessionData();
		if (sessionData != null)
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null && characterData.WorkID == 7 && sessionData.WorkData.Packages > 0)
			{
				Attachments.AddAttachment(player, Attachments.AttachmentsName.MoneyBag);
				RestoreAtmWaypoint(player);
			}
		}
	}

	private static void WaypointToRentVehicle(ExtPlayer player)
	{
		ExtVehicle extVehicle = player.GetSessionData()?.RentData?.Vehicle;
		if (!(extVehicle == null) && extVehicle.Exists)
		{
			ClientEvents.createWaypoint(player, extVehicle.Position.X, extVehicle.Position.Y);
		}
	}

	private static void RestoreAtmWaypoint(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData != null && sessionData.WorkData.Packages > 0)
		{
			int workCheck = sessionData.WorkData.WorkCheck;
			if (workCheck >= 0 && workCheck < ATM.ATMs.Count)
			{
				Vector3 vector = ATM.ATMs[workCheck];
				ClientEvents.createWaypoint(player, vector.X, vector.Y);
			}
		}
	}

	private static void SetAtmPoint(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData != null)
		{
			Vector3 position = player.Position;
			int num = ThreadSafeRandom.Next(0, ATM.ATMs.Count - 1);
			while (num == 58 || num == 36 || ATM.ATMs[num].DistanceTo2D(position) < 200f)
			{
				num = ThreadSafeRandom.Next(0, ATM.ATMs.Count - 1);
			}
			Vector3 vector = ATM.ATMs[num];
			sessionData.WorkData.Position = player.Position;
			sessionData.WorkData.Time = DateTime.Now;
			sessionData.WorkData.WorkCheck = num;
			ClientEvents.createCheckpoint(player, 16.ToString(), 29, (vector + new Vector3(0.0, 0.0, 1.12)).X, (vector + new Vector3(0.0, 0.0, 1.12)).Y, (vector + new Vector3(0.0, 0.0, 1.12)).Z, 1f, 0, 220, 220, 0);
			ClientEvents.createWaypoint(player, vector.X, vector.Y);
			ClientEvents.createWorkBlip(player, vector.X, vector.Y, vector.Z);
		}
	}

	[Interaction(ColShapeEnums.TakeMoney, false, false)]
	public static void OnTakeMoney(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || player.IsInVehicle || characterData.WorkID != 7 || !sessionData.WorkData.OnWork)
			{
				return;
			}
			if (sessionData.WorkData.Packages != 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouHaveBags, sessionData.WorkData.Packages), 3000);
				return;
			}
			sessionData.WorkData.Packages = ((Main.ServerNumber == 0) ? 2 : 15);
			if (!player.IsInVehicle)
			{
				Attachments.AddAttachment(player, Attachments.AttachmentsName.MoneyBag);
			}
			SetAtmPoint(player);
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.GotNewBags), 3000);
		}
		catch (Exception ex)
		{
			Log.Write("CollectorTakeMoney Exception: " + ex.ToString());
		}
	}

	[Interaction(ColShapeEnums.Atm, true, false)]
	public static void InAtm(ExtPlayer player, int Index)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || player.GetAccountData() == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			RentData rentData = sessionData.RentData;
			if (rentData == null || player.IsInVehicle || characterData.WorkID != 7 || !sessionData.WorkData.OnWork || sessionData.WorkData.WorkCheck != Index)
			{
				return;
			}
			if (sessionData.WorkData.Packages == 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoBagsLeft), 3000);
				return;
			}
			if (!Attachments.HasAttachment(player, Attachments.AttachmentsName.MoneyBag))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoBagInHand), 3000);
				return;
			}
			int num = Convert.ToInt32(player.Position.DistanceTo2D(sessionData.WorkData.Position) / 100f);
			DateTime time = sessionData.WorkData.Time;
			if (Main.ServerNumber != 0 && DateTime.Now < time.AddSeconds(num * 2))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AtmFull), 3000);
				return;
			}
			ExtVehicle vehicle = rentData.Vehicle;
			if (vehicle == null || !vehicle.Exists)
			{
				return;
			}
			if (player.Position.DistanceTo(vehicle.Position) >= 50f)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.JobVehFar), 3000);
				return;
			}
			sessionData.WorkData.Packages--;
			int num2 = Convert.ToInt32((float)(num * EconomyConfig.CollectorPayment) * NeptuneEvo.Premium.Repository.GetJobPayMultiplier(player) * (float)Main.ServerSettings.MoneyMultiplier);
			int num3 = 4000 * Main.ServerSettings.MoneyMultiplier;
			if (num2 > num3)
			{
				num2 = num3;
			}
			(byte, float) tuple = ((byte, float))(characterData.JobSkills.ContainsKey(7) ? (((int, float))Main.GetPlayerJobLevelBonus(7, characterData.JobSkills[7])) : (0, 1f));
			if (tuple.Item1 >= 1)
			{
				num2 = Convert.ToInt32((float)num2 * tuple.Item2);
			}
			EconomyRewardTicks.CreditJobCash(player, "collector", num2, "collector_pay");
			GameLog.Money("server", $"player({characterData.UUID})", num2, "collectorCheck");
			NeptuneEvo.BattlePass.Repository.UpdateReward(player, 92);
			NeptuneEvo.BattlePass.Repository.UpdateReward(player, 157);
			Attachments.RemoveAttachment(player, Attachments.AttachmentsName.MoneyBag);
			if (sessionData.WorkData.Packages == 0)
			{
				Notify.Send(player, NotifyType.Alert, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.BackToBaza), 3000);
				ClientEvents.createWaypoint(player, TakeMoneyPosition.X, TakeMoneyPosition.Y);
				ClientEvents.deleteCheckpoint(player, 16.ToString());
				ClientEvents.deleteWorkBlip(player);
			}
			else
			{
				SetAtmPoint(player);
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.BagsLeftGetFromCar, sessionData.WorkData.Packages), 3000);
				WaypointToRentVehicle(player);
			}
			Zdobich.AddWorkQuestEarnings(player, num2);
			if (characterData.JobSkills.ContainsKey(7))
			{
				if (characterData.JobSkills[7] < 3000)
				{
					characterData.JobSkills[7]++;
				}
			}
			else
			{
				characterData.JobSkills.Add(7, 1);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CollectorEnterATM Exception: " + ex.ToString());
		}
	}
}
