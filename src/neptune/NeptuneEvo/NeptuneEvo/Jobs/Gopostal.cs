using System;
using System.Collections.Generic;
using System.Linq;
using GTANetworkAPI;
using Localization;
using NeptuneEvo.Accounts;
using NeptuneEvo.BattlePass;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Animations;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Houses;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Players.Popup.List;
using NeptuneEvo.Players.Popup.List.Models;
using NeptuneEvo.Premium;
using NeptuneEvo.Quests;
using NeptuneEvo.Utils.Sync;
using Redage.SDK;

namespace NeptuneEvo.Jobs;

internal class Gopostal : Script
{
	private static readonly nLog Log = new nLog("Jobs.Gopostal");

	private const string DataRentPed = "POSTMAN_RENT_PED";

	public static List<Vector3> Coords = new List<Vector3>
	{
		new Vector3(78.88234, 112.35732, 81.16808),
		new Vector3(117.6746, 100.341, 80.98235)
	};

	public static void OpenNpcMenu(ExtPlayer player, int pedIndex)
	{
		WorkManager.OpenRentJobNpcMenu(player, pedIndex, 2, "npc_gopostal", "POSTMAN_RENT_PED");
	}

	public static void Take(ExtPlayer player, int index)
	{
		WorkManager.TakeRentJobNpc(player, index, 2, "POSTMAN_RENT_PED");
	}

	[ServerEvent(Event.ResourceStart)]
	public void onResourceStart()
	{
		if (ServerBootCoordinator.DeferResourceStart("NeptuneEvo.Jobs.Gopostal.onResourceStart", () =>
		{
			onResourceStart();
		}))
		{
			return;
		}
		try
		{
			CustomColShape.CreateCylinderColShape(Coords[0], 1f, 2f, 0u, ColShapeEnums.JobGoPosta);
			NAPI.TextLabel.CreateTextLabel(LangFunc.GetText(LangType.Ru, DataName.PostHouse), Coords[0] + new Vector3(0.0, 0.0, 0.3), 10f, 0.6f, 0, new Color(0, 180, 0));
			NAPI.Marker.CreateMarker(1, Coords[0] - new Vector3(0.0, 0.0, 1.5), new Vector3(), new Vector3(), 1f, new Color(255, 255, 255, 220));
		}
		catch (Exception ex)
		{
			Log.Write("onResourceStart Exception: " + ex.ToString());
		}
	}

	[Interaction(ColShapeEnums.JobGoPosta, false, false)]
	public static void OnJobGoPosta(ExtPlayer player)
	{
		try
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
			if (characterData.WorkID != 2)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не работаете курьером.", 3000);
				return;
			}
			FrameListData frameListData = new FrameListData();
			frameListData.Header = LangFunc.GetText(LangType.Ru, DataName.Warehouse);
			frameListData.Callback = callback_gpStartMenu;
			if (sessionData.WorkData.OnWork)
			{
				frameListData.List.Add(new ListData(LangFunc.GetText(LangType.Ru, DataName.EndJob), "finish"));
			}
			if (!sessionData.WorkData.OnWork || sessionData.WorkData.Packages == 0)
			{
				frameListData.List.Add(new ListData(LangFunc.GetText(LangType.Ru, DataName.TakeParcels), "get"));
			}
			NeptuneEvo.Players.Popup.List.Repository.Open(player, frameListData);
		}
		catch (Exception ex)
		{
			Log.Write("openGoPostalStart Exception: " + ex.ToString());
		}
	}

	private static void callback_gpStartMenu(ExtPlayer player, string listItem)
	{
		try
		{
			if (string.IsNullOrEmpty(listItem) || player.GetSessionData() == null || player.GetCharacterData() == null || player.Position.DistanceTo(Coords[0]) > 15f)
			{
				return;
			}
			if (!(listItem == "get"))
			{
				if (listItem == "finish")
				{
					EndWork(player);
				}
			}
			else
			{
				TakeParcels(player);
			}
		}
		catch (Exception ex)
		{
			Log.Write("callback_gpStartMenu Exception: " + ex.ToString());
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
				ClothesComponents.SetSpecialClothes(player, 0, 76, 10);
				ClothesComponents.SetSpecialClothes(player, 8, 38, 3);
				ClothesComponents.SetSpecialClothes(player, 4, 17, 0);
				ClothesComponents.SetSpecialClothes(player, 6, 1, 7);
			}
			else
			{
				ClothesComponents.SetSpecialClothes(player, 0, 75, 10);
				ClothesComponents.SetSpecialClothes(player, 8, 0, 6);
				ClothesComponents.SetSpecialClothes(player, 4, 25, 2);
				ClothesComponents.SetSpecialClothes(player, 6, 1, 2);
			}
			NeptuneEvo.Chars.Repository.LoadAccessories(player);
		}
	}

	public static void TakeParcels(ExtPlayer player)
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
		if (characterData.WorkID != 2)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoPostman), 3000);
		}
		else
		{
			if (WorkManager.BlockCivilianWorkIfOnDuty(player) || HouseManager.Houses.Count == 0)
			{
				return;
			}
			if (sessionData.WorkData.Packages != 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouNotRazdaliPosilki, sessionData.WorkData.Packages), 3000);
				return;
			}
			byte b = 10;
			(byte, float) tuple = ((byte, float))(characterData.JobSkills.ContainsKey(2) ? (((int, float))Main.GetPlayerJobLevelBonus(2, characterData.JobSkills[2])) : (0, 1f));
			if (tuple.Item1 == 3)
			{
				b = 15;
			}
			else if (tuple.Item1 >= 4)
			{
				b = 20;
			}
			b = (byte)((Main.ServerNumber == 0) ? 2 : b);
			sessionData.WorkData.Packages = b;
			sessionData.WorkData.OnWork = true;
			EconomyRewardTicks.BeginWorkSession(sessionData.WorkData);
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PostmanStartJob, b), 3000);
			if (!SetHousePoint(player))
			{
				sessionData.WorkData.Packages = 0;
				sessionData.WorkData.OnWork = false;
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Нет доступных домов для доставки.", 3000);
			}
			else if (!player.IsInVehicle)
			{
				Attachments.AddAttachment(player, Attachments.AttachmentsName.Postal);
			}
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
			sessionData.WorkData.Packages = 0;
			Attachments.RemoveAttachment(player, Attachments.AttachmentsName.Postal);
			ClientEvents.deleteCheckpoint(player, 1.ToString());
			ClientEvents.deleteWorkBlip(player);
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
			if (characterData != null && characterData.WorkID == 2 && sessionData.WorkData.Packages > 0)
			{
				Attachments.RemoveAttachment(player, Attachments.AttachmentsName.Postal);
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
			if (characterData != null && characterData.WorkID == 2 && sessionData.WorkData.Packages > 0)
			{
				Attachments.AddAttachment(player, Attachments.AttachmentsName.Postal);
				RestoreHouseWaypoint(player);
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

	private static void RestoreHouseWaypoint(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData != null && sessionData.WorkData.Packages > 0)
		{
			House house = HouseManager.Houses.FirstOrDefault((House h) => h.ID == sessionData.WorkData.WorkWay);
			if (house != null)
			{
				ClientEvents.createWaypoint(player, house.Position.X, house.Position.Y);
			}
		}
	}

	private static bool SetHousePoint(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			return false;
		}
		Vector3 playerPosition = player.Position;
		List<House> list = (from h in HouseManager.Houses
			where h.Type != 7
			where h.Position.DistanceTo2D(playerPosition) >= 200f
			select h).ToList();
		if (list.Count == 0)
		{
			list = HouseManager.Houses.Where((House h) => h.Type != 7).ToList();
		}
		if (list.Count == 0)
		{
			return false;
		}
		int index = ThreadSafeRandom.Next(0, list.Count);
		House house = list[index];
		sessionData.WorkData.Position = player.Position;
		sessionData.WorkData.Time = DateTime.Now;
		sessionData.WorkData.WorkWay = house.ID;
		ClientEvents.createCheckpoint(player, 1.ToString(), 1, house.Position.X, house.Position.Y, house.Position.Z, 1f, 0, 255, 0, 0);
		ClientEvents.createWaypoint(player, house.Position.X, house.Position.Y);
		ClientEvents.createWorkBlip(player, house.Position.X, house.Position.Y, house.Position.Z);
		return true;
	}

	public static void GoPostal_onEntityEnterColShape(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || player.GetAccountData() == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || HouseManager.Houses.Count == 0 || characterData.WorkID != 2 || !sessionData.WorkData.OnWork || sessionData.WorkData.WorkWay != CustomColShape.GetStandingHouseId(player))
			{
				return;
			}
			if (NAPI.Player.IsPlayerInAnyVehicle(player))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.LeaveJobVeh), 3000);
				return;
			}
			if (sessionData.WorkData.Packages == 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoParcelsLeft), 3000);
				return;
			}
			if (!Attachments.HasAttachment(player, Attachments.AttachmentsName.Postal))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoParcelInHand), 3000);
				return;
			}
			(byte, float) tuple = ((byte, float))(characterData.JobSkills.ContainsKey(2) ? (((int, float))Main.GetPlayerJobLevelBonus(2, characterData.JobSkills[2])) : (0, 1f));
			if (tuple.Item1 <= 4)
			{
				ExtVehicle extVehicle = sessionData.RentData?.Vehicle;
				if (extVehicle == null || !extVehicle.Exists || player.Position.DistanceTo(extVehicle.Position) >= 50f)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.JobVehFar), 3000);
					return;
				}
			}
			int num = Convert.ToInt32(player.Position.DistanceTo2D(sessionData.WorkData.Position) / 100f);
			DateTime time = sessionData.WorkData.Time;
			if (Main.ServerNumber != 0 && DateTime.Now < time.AddSeconds(num * 2))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoHozyain), 3000);
				return;
			}
			int num2 = Convert.ToInt32((float)(num * EconomyConfig.PostalPayment) * NeptuneEvo.Premium.Repository.GetJobPayMultiplier(player) * (float)Main.ServerSettings.MoneyMultiplier);
			int num3 = 8000 * Main.ServerSettings.MoneyMultiplier;
			if (num2 > num3)
			{
				num2 = num3;
			}
			if (tuple.Item1 >= 1)
			{
				num2 = Convert.ToInt32((float)num2 * tuple.Item2);
			}
			EconomyRewardTicks.CreditJobCash(player, "gopostal", num2, "gopostal_pay");
			GameLog.Money("server", $"player({characterData.UUID})", num2, "postalCheck");
			sessionData.WorkData.Packages--;
			NeptuneEvo.BattlePass.Repository.UpdateReward(player, 20);
			Attachments.RemoveAttachment(player, Attachments.AttachmentsName.Postal);
			AnimationsManager.StopAnimation(player);
			Trigger.StopAnimation(player);
			Trigger.TaskPlayAnim(player, "anim@heists@narcotics@trash", "drop_side", 0, clearTasks: true);
			if (sessionData.WorkData.Packages >= 1)
			{
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MailsLeftGetFromCar, sessionData.WorkData.Packages), 8000);
				if (!SetHousePoint(player))
				{
					sessionData.WorkData.Packages = 0;
					sessionData.WorkData.OnWork = false;
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Нет доступных домов для доставки.", 3000);
				}
				else
				{
					WaypointToRentVehicle(player);
				}
			}
			else
			{
				ClientEvents.deleteCheckpoint(player, 1.ToString());
				ClientEvents.deleteWorkBlip(player);
				ClientEvents.createWaypoint(player, 78.9879f, 112.46765f);
				sessionData.WorkData.Packages = 0;
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMails), 3000);
			}
			Zdobich.AddWorkQuestEarnings(player, num2);
			if (characterData.JobSkills.ContainsKey(2))
			{
				if (characterData.JobSkills[2] < 4000)
				{
					characterData.JobSkills[2]++;
				}
			}
			else
			{
				characterData.JobSkills.Add(2, 1);
			}
		}
		catch (Exception ex)
		{
			Log.Write("GoPostal_onEntityEnterColShape Exception: " + ex.ToString());
		}
	}
}
