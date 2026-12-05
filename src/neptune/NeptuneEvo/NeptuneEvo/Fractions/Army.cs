using System;
using GTANetworkAPI;
using Localization;
using NeptuneEvo.Character;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Fractions.FortMaterials;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Fractions.Table.Logs;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.PedSystem;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Table.Models;
using NeptuneEvo.Table.Tasks.Models;
using NeptuneEvo.Table.Tasks.Player;
using NeptuneEvo.VehicleData.LocalData;
using NeptuneEvo.VehicleData.LocalData.Models;
using Redage.SDK;

namespace NeptuneEvo.Fractions;

internal class Army : Script
{
	public static bool is_warg;

	private static readonly nLog Log = new nLog("Fractions.Army");

	public static Vector3[] ArmyCheckpoints = new Vector3[8]
	{
		new Vector3(-2269.5286, 3285.6628, 29.80732),
		new Vector3(-2273.6982, 3283.6646, 29.80732),
		new Vector3(-2360.946, 3249.595, 31.81073),
		new Vector3(-2360.66, 3249.115, 91.90369),
		new Vector3(-2272.8745, 3276.9868, 29.807304),
		new Vector3(-2425.646, 3304.602, 31.979304999999997),
		new Vector3(-2185.8083, 3173.8958, 31.810116),
		new Vector3(-2349.0327, 3245.69, 32.735526)
	};

	[ServerEvent(Event.ResourceStart)]
	public void onResourceStart()
	{
		if (ServerBootCoordinator.DeferResourceStart("NeptuneEvo.Fractions.Army.onResourceStart", () =>
		{
			onResourceStart();
		}))
		{
			return;
		}
		try
		{
			CustomColShape.CreateCylinderColShape(ArmyCheckpoints[1], 1f, 2f, 0u, ColShapeEnums.FractionArmy, 1);
			NAPI.TextLabel.CreateTextLabel(Main.StringToU16("~w~Нажмите\n~g~'Взаимодействие'"), new Vector3(ArmyCheckpoints[1].X, ArmyCheckpoints[1].Y, ArmyCheckpoints[1].Z + 1f), 5f, 0.3f, 0, new Color(255, 255, 255), entitySeethrough: false, 0u);
			CustomColShape.CreateCylinderColShape(ArmyCheckpoints[2], 1f, 2f, 0u, ColShapeEnums.FractionArmy, 2);
			NAPI.TextLabel.CreateTextLabel(Main.StringToU16("~w~Лифт"), new Vector3(ArmyCheckpoints[2].X, ArmyCheckpoints[2].Y, ArmyCheckpoints[2].Z + 1f), 5f, 0.3f, 0, new Color(255, 255, 255));
			CustomColShape.CreateCylinderColShape(ArmyCheckpoints[3], 1f, 2f, 0u, ColShapeEnums.FractionArmy, 2);
			NAPI.TextLabel.CreateTextLabel(Main.StringToU16("~w~Лифт"), new Vector3(ArmyCheckpoints[3].X, ArmyCheckpoints[3].Y, ArmyCheckpoints[3].Z + 1f), 5f, 0.3f, 0, new Color(255, 255, 255));
			CustomColShape.CreateCylinderColShape(ArmyCheckpoints[4], 1f, 2f, 0u, ColShapeEnums.FractionArmy, 3);
			NAPI.TextLabel.CreateTextLabel(Main.StringToU16("~w~Открыть оружейный склад"), new Vector3(ArmyCheckpoints[4].X, ArmyCheckpoints[4].Y, ArmyCheckpoints[4].Z + 1f), 5f, 0.3f, 0, new Color(255, 255, 255), entitySeethrough: false, 0u);
			CustomColShape.CreateCylinderColShape(ArmyCheckpoints[5], 3f, 3f, 0u, ColShapeEnums.FractionArmy, 4);
			NAPI.TextLabel.CreateTextLabel(Main.StringToU16("~w~Ремонт наземного транспорта"), new Vector3(ArmyCheckpoints[5].X, ArmyCheckpoints[5].Y, ArmyCheckpoints[5].Z + 1f), 5f, 0.3f, 0, new Color(255, 255, 255));
			CustomColShape.CreateCylinderColShape(ArmyCheckpoints[6], 5f, 2f, 0u, ColShapeEnums.FractionArmy, 5);
			NAPI.TextLabel.CreateTextLabel(Main.StringToU16("~w~Ремонт воздушного транспорта"), new Vector3(ArmyCheckpoints[6].X, ArmyCheckpoints[6].Y, ArmyCheckpoints[6].Z + 1f), 5f, 0.3f, 0, new Color(255, 255, 255));
			CustomColShape.CreateCylinderColShape(ArmyCheckpoints[7], 1f, 2f, 0u, ColShapeEnums.FractionArmy, 6);
			NAPI.TextLabel.CreateTextLabel(Main.StringToU16("~w~Кнопка общей тревоги"), new Vector3(ArmyCheckpoints[7].X, ArmyCheckpoints[7].Y, ArmyCheckpoints[7].Z + 1f), 5f, 0.3f, 0, new Color(255, 255, 255), entitySeethrough: true);
			NAPI.Marker.CreateMarker(1, ArmyCheckpoints[1] - new Vector3(0.0, 0.0, 0.7), new Vector3(), new Vector3(), 1f, new Color(255, 255, 255, 220));
			NAPI.Marker.CreateMarker(1, ArmyCheckpoints[2] - new Vector3(0.0, 0.0, 0.7), new Vector3(), new Vector3(), 1f, new Color(255, 255, 255, 220));
			NAPI.Marker.CreateMarker(1, ArmyCheckpoints[3] - new Vector3(0.0, 0.0, 0.7), new Vector3(), new Vector3(), 1f, new Color(255, 255, 255, 220));
			NAPI.Marker.CreateMarker(1, ArmyCheckpoints[4] - new Vector3(0.0, 0.0, 0.7), new Vector3(), new Vector3(), 1f, new Color(255, 255, 255, 220));
			NAPI.Marker.CreateMarker(1, ArmyCheckpoints[5] - new Vector3(0.0, 0.0, 0.7), new Vector3(), new Vector3(), 3f, new Color(255, 255, 255, 220));
			NAPI.Marker.CreateMarker(1, ArmyCheckpoints[6] - new Vector3(0.0, 0.0, 0.7), new Vector3(), new Vector3(), 5f, new Color(255, 255, 255, 220));
			NAPI.Marker.CreateMarker(1, ArmyCheckpoints[7] - new Vector3(0.0, 0.0, 0.7), new Vector3(), new Vector3(), 1f, new Color(255, 255, 255, 220));
			Main.CreateBlip(new Main.BlipData(16, "SANG", new Vector3(-2330.2947, 3264.016, 32.829193), 2, shortRange1: true));
			NeptuneEvo.PedSystem.Repository.CreateQuest("s_m_m_marine_01", new Vector3(-2307.298, 3390.5178, 30.995625), 54.88405f, 0u, null, ColShapeEnums.CallArmyMember, "~y~NPC~w~ Рекрут Астраханский\nВызвать сотрудника");
		}
		catch (Exception ex)
		{
			Log.Write("ResourceStart: " + ex.Message, nLog.Type.Error);
		}
	}

	[CustomEvent("armygun")]
	public static void callback_armyGuns(ExtPlayer player, int index)
	{
		if (!InboundArgs.armygunArgs.TryParse(new object[1] { index }, out var dto, out var _))
		{
			return;
		}
		index = dto.A0;
		try
		{
			FractionData fractionData = player.GetFractionData();
			if (fractionData == null || fractionData.Id != 14 || player.GetSessionData() == null)
			{
				return;
			}
			if (player.Position.DistanceTo(ArmyCheckpoints[0]) >= 5f)
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.TooFarFromWeaponTake), 3000);
				return;
			}
			switch (index)
			{
			case 0:
				Manager.giveGun(player, WeaponRepository.Hash.Pistol, "Pistol");
				break;
			case 1:
				Manager.giveGun(player, WeaponRepository.Hash.CarbineRifle, "CarbineRifle");
				break;
			case 2:
				Manager.giveGun(player, WeaponRepository.Hash.CombatMG, "CombatMG");
				break;
			case 3:
				if (Manager.canGetWeapon(player, "Armor"))
				{
					string data = BodyArmorSerial.ForFractionWarehouse(14, 100, 100);
					WarehouseItemGrant.Start(player, fractionData, ItemId.BodyArmorHeavyService, data, Manager.matsForArmor, 0, () =>
					{
						GameLog.Stock(14, player.GetUUID(), player.Name, "armor", 1, "out");
						Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.GetBronik), 3000);
						NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.TakeMats, LangFunc.GetText(LangType.Ru, DataName.CraftedBronik));
					});
				}
				break;
			case 4:
				if (!Manager.canGetWeapon(player, "Medkits"))
				{
					break;
				}
				if (fractionData.MedKits == 0)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.WarehouseNoAptekas), 3000);
				}
				else if (NeptuneEvo.Chars.Repository.isFreeSlots(player, ItemId.HealthKit) == 0)
				{
					WarehouseItemGrant.Start(player, fractionData, ItemId.HealthKit, "", 0, 1, () =>
					{
						GameLog.Stock(14, player.GetUUID(), player.Name, "medkit", 1, "out");
						Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.GotApteka), 3000);
						NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.TakeMedkits, LangFunc.GetText(LangType.Ru, DataName.GetApteka));
					});
				}
				break;
			case 5:
				if (Manager.canGetWeapon(player, "PistolAmmo"))
				{
					Manager.giveAmmo(player, ItemId.PistolAmmo, 12);
				}
				break;
			case 6:
				if (Manager.canGetWeapon(player, "RiflesAmmo"))
				{
					Manager.giveAmmo(player, ItemId.RiflesAmmo, 30);
				}
				break;
			case 7:
				if (Manager.canGetWeapon(player, "SMGAmmo"))
				{
					Manager.giveAmmo(player, ItemId.SMGAmmo, 100);
				}
				break;
			case 8:
				WarehouseItemGrant.ReturnArmor(player, fractionData, () =>
				{
					player.AddTableScore(TableTaskId.Item18);
				});
				break;
			}
		}
		catch (Exception ex)
		{
			Log.Write("callback_armyGuns Exception: " + ex.ToString());
		}
	}

	[Interaction(ColShapeEnums.CallArmyMember, false, false)]
	public static void OpenCallArmyMemberDialog(ExtPlayer player, int _)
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
					Trigger.OpenConfirmDialog(player, "CallArmyMemberDialog", LangFunc.GetText(LangType.Ru, DataName.AreYouWantToCallGov));
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("OpenCallArmyMemberDialog Exception: " + ex.ToString());
		}
	}

	[Interaction(ColShapeEnums.FractionArmy, false, false)]
	public static void OnFractionArmy(ExtPlayer player, int interact)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			FractionData fractionData = player.GetFractionData();
			if (fractionData == null)
			{
				return;
			}
			switch (interact)
			{
			case 0:
				if (fractionData.Id != 14)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.DostupOn), 3000);
				}
				else if (!fractionData.IsOpenStock)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.WarehouseClosed), 3000);
				}
				else
				{
					Manager.OpenFractionSM(player, "army");
				}
				break;
			case 1:
				if (fractionData.Id != 14)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.DostupOff), 3000);
				}
				else
				{
					FractionClothingSets.OpenFractionClothingSetsMenu(player);
				}
				break;
			case 2:
				if (!player.IsInVehicle)
				{
					if (sessionData.Following != null)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IsFollowing), 3000);
					}
					else if (player.Position.Z > 50f)
					{
						TeleportDetectMonitor.SetEntityPositionWithReset(player, new Vector3(ArmyCheckpoints[2].X, ArmyCheckpoints[2].Y, ArmyCheckpoints[2].Z + 1f));
						Main.PlayerEnterInterior(player, new Vector3(ArmyCheckpoints[2].X, ArmyCheckpoints[2].Y, ArmyCheckpoints[2].Z + 1f));
					}
					else
					{
						TeleportDetectMonitor.SetEntityPositionWithReset(player, new Vector3(ArmyCheckpoints[3].X, ArmyCheckpoints[3].Y, ArmyCheckpoints[3].Z + 1f));
						Main.PlayerEnterInterior(player, new Vector3(ArmyCheckpoints[3].X, ArmyCheckpoints[3].Y, ArmyCheckpoints[3].Z + 1f));
					}
				}
				break;
			case 3:
				if (fractionData.Id != 14)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.DostupOff), 3000);
					break;
				}
				if (!sessionData.WorkData.OnDuty)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MustWorkDay), 3000);
					break;
				}
				if (!fractionData.IsOpenGunStock)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.Warehouse2Closed), 3000);
					break;
				}
				sessionData.OnFracStock = 14;
				NeptuneEvo.Chars.Repository.LoadOtherItemsData(player, "Fraction", "14", 5, NeptuneEvo.Chars.Repository.InventoryMaxSlots["Fraction"]);
				break;
			case 4:
			{
				if (fractionData.Id != 14)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.DostupOff), 3000);
					break;
				}
				if (!sessionData.WorkData.OnDuty)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MustWorkDay), 3000);
					break;
				}
				if (!player.IsInVehicle)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MustInCar), 3000);
					break;
				}
				if (player.Vehicle.Class == 15 || player.Vehicle.Class == 16)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.RepairFlatVeh), 3000);
					break;
				}
				if (DateTime.Now < Main.NextFixcarVeh)
				{
					long num2 = Main.NextFixcarVeh.Ticks - DateTime.Now.Ticks;
					if (num2 > 0)
					{
						DateTime dateTime2 = new DateTime(num2);
						if (dateTime2.Hour >= 1)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NextRepair1h, dateTime2.Hour, dateTime2.Minute, dateTime2.Second), 3000);
						}
						else
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NextRepair, dateTime2.Minute, dateTime2.Second), 3000);
						}
					}
					break;
				}
				ExtVehicle extVehicle2 = ExtVehicle.FromVehicle(player.Vehicle);
				if (extVehicle2 == null)
				{
					break;
				}
				VehicleLocalData vehicleLocalData2 = extVehicle2.GetVehicleLocalData();
				if (vehicleLocalData2 != null)
				{
					if (vehicleLocalData2.Access == VehicleAccess.Fraction && vehicleLocalData2.Fraction == 14)
					{
						Main.NextFixcarVeh = DateTime.Now.AddMinutes(3.0);
						VehicleManager.RepairCar(extVehicle2);
						Commands.RPChat("sme", player, LangFunc.GetText(LangType.Ru, DataName.RepairedVeh));
						Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SucRepairVeh), 3000);
					}
					else
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MustArmyVeh), 3000);
					}
				}
				break;
			}
			case 5:
			{
				if (fractionData.Id != 14)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.DostupOff), 3000);
					break;
				}
				if (!sessionData.WorkData.OnDuty)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MustWorkDay), 3000);
					break;
				}
				if (!player.IsInVehicle)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MustFlyingVeh), 3000);
					break;
				}
				if (player.Vehicle.Class != 15 && player.Vehicle.Class != 16)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.RepairOnlyFlyingVeh), 3000);
					break;
				}
				if (DateTime.Now < Main.NextFixcarPlane)
				{
					long num = Main.NextFixcarPlane.Ticks - DateTime.Now.Ticks;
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
					if (vehicleLocalData.Access == VehicleAccess.Fraction && vehicleLocalData.Fraction == 14)
					{
						Main.NextFixcarPlane = DateTime.Now.AddMinutes(3.0);
						VehicleManager.RepairCar(extVehicle);
						Commands.RPChat("sme", player, LangFunc.GetText(LangType.Ru, DataName.RepairedVeh));
						Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SucRepairVeh), 3000);
					}
					else
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MustArmyVeh), 3000);
					}
				}
				break;
			}
			case 6:
				if (!player.IsCharacterData())
				{
					break;
				}
				if (fractionData.Id != 14)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.DostupOff), 3000);
				}
				else
				{
					if (!player.IsFractionAccess(RankToAccess.Warg))
					{
						break;
					}
					string text = "";
					is_warg = !is_warg;
					ClientEvents.alarmForAll("PORT_OF_LS_HEIST_FORT_ZANCUDO_ALARMS", is_warg);
					if (is_warg)
					{
						text = LangFunc.GetText(LangType.Ru, DataName.EnableWargNG, player.Name);
						GameLog.FracLog(fractionData.Id, player.GetUUID(), -1, player.Name, "-1", "enableWarg");
					}
					else
					{
						text = LangFunc.GetText(LangType.Ru, DataName.DisableWargNG, player.Name);
						GameLog.FracLog(fractionData.Id, player.GetUUID(), -1, player.Name, "-1", "disableWarg");
					}
					{
						foreach (ExtPlayer player2 in NeptuneEvo.Character.Repository.GetPlayers())
						{
							FractionMemberData fractionMemberData = player2.GetFractionMemberData();
							if (fractionMemberData != null && (fractionMemberData.Id == 6 || Configs.IsFractionPolic(fractionMemberData.Id) || fractionMemberData.Id == 14))
							{
								Notify.Send(player2, NotifyType.Warning, NotifyPosition.BottomCenter, text, 3000);
							}
						}
						break;
					}
				}
				break;
			}
		}
		catch (Exception ex)
		{
			Log.Write("OnFractionArmy Exception: " + ex.ToString());
		}
	}

	[Interaction(ColShapeEnums.FractionArmy, false, true)]
	public static void OutFractionArmy(ExtPlayer player, int Index)
	{
		try
		{
			if (player.GetSessionData() != null)
			{
				player.IsCharacterData();
			}
		}
		catch (Exception ex)
		{
			Log.Write("OutFractionArmy Exception: " + ex.ToString());
		}
	}

	public static void Event_PlayerDeath(ExtPlayer player, ExtPlayer? entityKiller, uint weapon)
	{
		try
		{
			NeptuneEvo.Fractions.FortMaterials.Repository.OnPlayerDeath(player, entityKiller);
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null && player.IsCharacterData() && sessionData.TimersData.LoadMatsTimer != null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MatLoadingCancelByDeath), 3000);
				Timers.Stop(sessionData.TimersData.LoadMatsTimer);
				sessionData.TimersData.LoadMatsTimer = null;
				VehicleLocalData vehicleLocalData = sessionData.VehicleMats.GetVehicleLocalData();
				if (vehicleLocalData != null)
				{
					vehicleLocalData.LoaderMats = null;
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("Event_PlayerDeath Exception: " + ex.ToString());
		}
	}

	public static void onPlayerDisconnected(ExtPlayer player, DisconnectionType type, string reason)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null && player.IsCharacterData() && sessionData.TimersData.LoadMatsTimer != null)
			{
				Timers.Stop(sessionData.TimersData.LoadMatsTimer);
				sessionData.TimersData.LoadMatsTimer = null;
				VehicleLocalData vehicleLocalData = sessionData.VehicleMats.GetVehicleLocalData();
				if (vehicleLocalData != null)
				{
					vehicleLocalData.LoaderMats = null;
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("onPlayerDisconnected Exception: " + ex.ToString());
		}
	}

	public static void onVehicleDeath(ExtVehicle vehicle)
	{
		try
		{
			VehicleLocalData vehicleLocalData = vehicle.GetVehicleLocalData();
			if (vehicleLocalData != null && vehicleLocalData.LoaderMats != null)
			{
				ExtPlayer loaderMats = vehicleLocalData.LoaderMats;
				SessionData sessionData = loaderMats.GetSessionData();
				if (sessionData != null && loaderMats.IsCharacterData() && sessionData.TimersData.LoadMatsTimer != null)
				{
					Timers.Stop(sessionData.TimersData.LoadMatsTimer);
					sessionData.TimersData.LoadMatsTimer = null;
					vehicleLocalData.LoaderMats = null;
					Notify.Send(loaderMats, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MatLoadingCancelByCheckpoint), 3000);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("onVehicleDeath Exception: " + ex.ToString());
		}
	}
}
