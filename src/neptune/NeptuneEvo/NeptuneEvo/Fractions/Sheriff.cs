using System;
using GTANetworkAPI;
using Localization;
using NeptuneEvo.BattlePass;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.PedSystem;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Quests.Models;
using NeptuneEvo.Table.Models;
using NeptuneEvo.VehicleData.LocalData;
using NeptuneEvo.VehicleData.LocalData.Models;
using Redage.SDK;

namespace NeptuneEvo.Fractions;

internal class Sheriff : Script
{
	private static readonly nLog Log = new nLog("Fractions.Sheriff");

	private static int PedSecretaryId;

	private static Vector3 FirstArrestPosition = SheriffLocations.Arrest.Position;

	public static Vector3 FirstPrisonPosition = SheriffLocations.Cells[0].Position;

	public static Vector3 FirstExitPrisonPosition = SheriffLocations.PrisonExit.Position;

	public static Vector3 FirstPosition = SheriffLocations.Gps.Position;

	public static Vector3 CloakroomPosition = SheriffLocations.Duty.Position;

	private static Vector3 CloakroomSpecialPosition = SheriffLocations.SpecialCloakroom.Position;

	private static Vector3 VehicleBoostPosition = SheriffLocations.VehicleRepair.Position;

	public static Vector3 FirstGunsPosition = SheriffLocations.Guns.Position;

	public static bool is_warg;

	public static Vector3 GetPrisonPosition(int uuid)
	{
		return SheriffLocations.Cells[(uint)uuid % (uint)SheriffLocations.Cells.Length].Position;
	}

	public static Vector3 GetPrisonRotation(int uuid)
	{
		return SheriffLocations.Cells[(uint)uuid % (uint)SheriffLocations.Cells.Length].Rotation;
	}

	[ServerEvent(Event.ResourceStart)]
	public void onResourceStart()
	{
		if (ServerBootCoordinator.DeferResourceStart("NeptuneEvo.Fractions.Sheriff.onResourceStart", () =>
		{
			onResourceStart();
		}))
		{
			return;
		}
		try
		{
			Main.CreateBlip(new Main.BlipData(60, "Sheriff", FirstPosition, 64, shortRange1: true));
			CustomColShape.CreateCylinderColShape(FirstArrestPosition, 22f, 3f, 0u, ColShapeEnums.FractionSheriffArrest, 1);
			CustomColShape.CreateCylinderColShape(CloakroomPosition, 1f, 2f, 0u, ColShapeEnums.FractionSheriff, 2);
			CustomColShape.CreateCylinderColShape(CloakroomSpecialPosition, 1f, 2f, 0u, ColShapeEnums.FractionSheriff, 3);
			CustomColShape.CreateCylinderColShape(VehicleBoostPosition, 3f, 5f, 0u, ColShapeEnums.FractionSheriff, 6);
			NAPI.Marker.CreateMarker(30, CloakroomPosition, new Vector3(), new Vector3(), 1f, new Color(255, 255, 255, 220));
			NAPI.Marker.CreateMarker(30, CloakroomSpecialPosition, new Vector3(), new Vector3(), 1f, new Color(255, 255, 255, 220));
			NAPI.Marker.CreateMarker(44, VehicleBoostPosition, new Vector3(), new Vector3(), 1f, new Color(255, 255, 255, 220));
			PedSecretaryId = NeptuneEvo.PedSystem.Repository.CreateQuest("s_f_y_sheriff_01", SheriffLocations.Reception.Position, SheriffLocations.Reception.Rotation.Z, 0u, null, ColShapeEnums.FracSheriff, "~y~NPC~w~ Виктория Ньютон\nСекретарь").Value;
			NeptuneEvo.PedSystem.Repository.CreateQuest("s_m_m_fibsec_01", FirstGunsPosition, SheriffLocations.Guns.Rotation.Z, 0u, null, ColShapeEnums.FracSheriff, "~y~NPC~w~ Агент Александр\nСкладской");
			NeptuneEvo.PedSystem.Repository.CreateQuest("s_m_m_armoured_02", SheriffLocations.DutyNpc.Position, SheriffLocations.DutyNpc.Rotation.Z, 0u, null, ColShapeEnums.CallSheriffMember, "~y~NPC~w~ Сержант Соболь\nВызвать сотрудника");
		}
		catch (Exception ex)
		{
			Log.Write("onResourceStart Exception: " + ex.ToString());
		}
	}

	[Interaction(ColShapeEnums.CallSheriffMember, false, false)]
	public static void OpenCallSheriffMemberDialog(ExtPlayer player, int _)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null)
			{
				if (sessionData.CuffedData.Cuffed)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IsCuffed), 3000);
				}
				else if (sessionData.DeathData.InDeath)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IsDying), 3000);
				}
				else if (!Main.IHaveDemorgan(player, withsmg: true))
				{
					Trigger.OpenConfirmDialog(player, "CallSheriffMemberDialog", LangFunc.GetText(LangType.Ru, DataName.AreYouWantToCallGov));
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("OpenCallSheriffMemberDialog Exception: " + ex.ToString());
		}
	}

	[Interaction(ColShapeEnums.FracSheriff, false, false)]
	public static void Open(ExtPlayer player, int index)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			return;
		}
		if (sessionData.CuffedData.Cuffed)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IsCuffed), 3000);
		}
		else if (sessionData.DeathData.InDeath)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IsDying), 3000);
		}
		else
		{
			if (Main.IHaveDemorgan(player, withsmg: true))
			{
				return;
			}
			if (PedSecretaryId == index)
			{
				NeptuneEvo.BattlePass.Repository.UpdateReward(player, 84);
				NeptuneEvo.BattlePass.Repository.UpdateReward(player, 201);
				player.SelectQuest(new PlayerQuestModel("npc_fracsheriff", 0, 0, Complete: false, DateTime.Now));
				ClientEvents.client_quest_open(player, index, "npc_fracsheriff", 0, 0, 0);
				return;
			}
			FractionData fractionData = player.GetFractionData();
			if (fractionData == null || fractionData.Id != 18)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoPolice), 3000);
			}
			else if (!fractionData.IsOpenStock)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.WarehouseClosed), 3000);
			}
			else if (!sessionData.WorkData.OnDuty)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MustWorkDay), 3000);
			}
			else
			{
				OpenPoliceGunMenu(player);
			}
		}
	}

	public static void Perform(ExtPlayer player)
	{
		PoliceEvidenceService.SubmitBag(player);
	}

	[Interaction(ColShapeEnums.FractionSheriff, false, false)]
	public static void OnFractionSheriff(ExtPlayer player, int interact)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			FractionData fractionData = player.GetFractionData();
			if (fractionData == null || fractionData.Id != 18)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoPolice), 3000);
				return;
			}
			switch (interact)
			{
			case 2:
				FractionClothingSets.OpenFractionClothingSetsMenu(player);
				break;
			case 3:
				if (!sessionData.WorkData.OnDuty)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MustWorkDay), 3000);
				}
				else if (!is_warg)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoEmergency), 3000);
				}
				else
				{
					OpenSpecialPoliceMenu(player);
				}
				break;
			case 5:
				if (!sessionData.WorkData.OnDuty)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MustWorkDay), 3000);
				}
				else if (!fractionData.IsOpenGunStock)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.Warehouse2Closed), 3000);
				}
				else if (player.IsFractionAccess(RankToAccess.OpenWeaponStock))
				{
					sessionData.OnFracStock = 18;
					NeptuneEvo.Chars.Repository.LoadOtherItemsData(player, "Fraction", "18", 5, NeptuneEvo.Chars.Repository.InventoryMaxSlots["Fraction"]);
				}
				break;
			case 6:
				if (!sessionData.WorkData.OnDuty)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MustWorkDay), 3000);
					break;
				}
				if (!player.IsInVehicle || player.Vehicle == null || (player.Vehicle.Model != NAPI.Util.GetHashKey("police") && player.Vehicle.Model != NAPI.Util.GetHashKey("police2") && player.Vehicle.Model != NAPI.Util.GetHashKey("police3") && player.Vehicle.Model != NAPI.Util.GetHashKey("police4")))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MustCarPolice), 3000);
					break;
				}
				player.Vehicle.SetSharedData("BOOST", 20);
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CarBoost), 3000);
				break;
			case 7:
				if (!sessionData.WorkData.OnDuty)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MustWorkDay), 3000);
				}
				else if (!player.IsInVehicle)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MustInCar), 3000);
				}
				else
				{
					if (player.Vehicle == null)
					{
						break;
					}
					if (player.Vehicle.Class == 15 || player.Vehicle.Class == 16)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.RepairFlatVeh), 3000);
						break;
					}
					if (DateTime.Now < Main.NextFixcarSheriffVeh)
					{
						long num = Main.NextFixcarSheriffVeh.Ticks - DateTime.Now.Ticks;
						if (num > 0)
						{
							DateTime dateTime = new DateTime(num);
							if (dateTime.Hour >= 1)
							{
								Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NextRepair1h, dateTime.Hour, dateTime.Minute, dateTime.Second), 3000);
							}
							else
							{
								Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NextRepair, dateTime.Minute, dateTime.Second), 3000);
							}
						}
						break;
					}
					ExtVehicle extVehicle = ExtVehicle.FromVehicle(player.Vehicle);
					if (extVehicle == null)
					{
						break;
					}
					VehicleLocalData vehicleLocalData = extVehicle.GetVehicleLocalData();
					if (vehicleLocalData != null)
					{
						if (vehicleLocalData.Access == VehicleAccess.Fraction && vehicleLocalData.Fraction == 18)
						{
							Main.NextFixcarSheriffVeh = DateTime.Now.AddMinutes(3.0);
							VehicleManager.RepairCar(extVehicle);
							Commands.RPChat("sme", player, LangFunc.GetText(LangType.Ru, DataName.RepairedVeh));
							Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SucRepairVeh), 3000);
						}
						else
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MustCarPolice), 3000);
						}
					}
				}
				break;
			case 4:
				break;
			}
		}
		catch (Exception ex)
		{
			Log.Write("OnFractionSheriff Exception: " + ex.ToString());
		}
	}

	[Interaction(ColShapeEnums.FractionSheriffArrest, true, false)]
	public static void InFractionSheriffArrest(ExtPlayer player, int index)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null)
			{
				sessionData.InArrestArea = index;
			}
		}
		catch (Exception ex)
		{
			Log.Write("InFractionSheriffArrest Exception: " + ex.ToString());
		}
	}

	[Interaction(ColShapeEnums.FractionSheriffArrest, false, true)]
	public static void OutFractionSheriffArrest(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				sessionData.InArrestArea = -1;
				if (characterData.ArrestTime != 0)
				{
					TeleportDetectMonitor.SetEntityPositionWithReset(player, GetPrisonPosition(characterData.UUID));
					player.Rotation = GetPrisonRotation(characterData.UUID);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("OutFractionSheriffArrest Exception: " + ex.ToString());
		}
	}

	public static void onPlayerDisconnectedhandler(ExtPlayer player, DisconnectionType type, string reason)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || !player.IsCharacterData())
			{
				return;
			}
			if (sessionData.TimersData.ArrestTimer != null)
			{
				Timers.Stop(sessionData.TimersData.ArrestTimer);
				sessionData.TimersData.ArrestTimer = null;
			}
			if (sessionData.Following != null)
			{
				SessionData sessionData2 = sessionData.Following.GetSessionData();
				if (sessionData2 != null)
				{
					sessionData2.Follower = null;
				}
			}
			if (sessionData.Follower != null)
			{
				ExtPlayer follower = sessionData.Follower;
				SessionData sessionData3 = follower.GetSessionData();
				if (sessionData3 != null)
				{
					sessionData3.Following = null;
					ClientEvents.follow(follower, false);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("onPlayerDisconnectedhandler Exception: " + ex.ToString());
		}
	}

	public static void OpenPoliceGunMenu(ExtPlayer player)
	{
		try
		{
			if (player.IsCharacterData())
			{
				Manager.OpenFractionSM(player, "polic");
			}
		}
		catch (Exception ex)
		{
			Log.Write("OpenPoliceGunMenu Exception: " + ex.ToString());
		}
	}

	public static void OpenSpecialPoliceMenu(ExtPlayer player)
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
			if (!is_warg)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не включен режим ЧП", 3000);
			}
			else if (player.Position.DistanceTo(CloakroomSpecialPosition) >= 5f)
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.TooFarFromVidacha), 3000);
			}
			else
			{
				if (player.GetFractionId() != 18)
				{
					return;
				}
				if (!sessionData.InCpMode)
				{
					if (characterData.Gender)
					{
						ClothesComponents.SetSpecialClothes(player, 0, 39, 0);
						ClothesComponents.SetSpecialClothes(player, 11, 53, 0);
						ClothesComponents.SetSpecialClothes(player, 4, 31, 0);
						ClothesComponents.SetSpecialClothes(player, 6, 25, 0);
						ClothesComponents.SetSpecialClothes(player, 3, 49, 0);
					}
					else
					{
						ClothesComponents.SetSpecialClothes(player, 0, 38, 0);
						ClothesComponents.SetSpecialClothes(player, 11, 46, 0);
						ClothesComponents.SetSpecialClothes(player, 4, 30, 0);
						ClothesComponents.SetSpecialClothes(player, 6, 25, 0);
						ClothesComponents.SetSpecialClothes(player, 3, 49, 0);
					}
					NeptuneEvo.Chars.Repository.LoadAccessories(player);
					sessionData.InCpMode = true;
				}
				else
				{
					Manager.SetSkin(player);
					sessionData.InCpMode = false;
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("OpenSpecialPoliceMenu Exception: " + ex.ToString());
		}
	}
}
