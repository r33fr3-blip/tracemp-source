using System;
using GTANetworkAPI;
using Localization;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Fractions.Table.Logs;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.PedSystem;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Table.Models;
using NeptuneEvo.VehicleData.LocalData;
using NeptuneEvo.VehicleData.LocalData.Models;
using Redage.SDK;

namespace NeptuneEvo.Fractions;

internal class Fbi : Script
{
	public static Vector3 GpsPosition = new Vector3(2485.0544, -382.8623, 93.73601);

	public static Vector3[] fbiCheckpoints = new Vector3[11]
	{
		new Vector3(2517.7988, -345.65735, 101.39317),
		new Vector3(2504.4294, -342.20847, 105.18641),
		new Vector3(2516.421, -342.52792, 109.18555),
		new Vector3(2504.2593, -342.2168, 101.39317),
		new Vector3(2504.403, -342.14877, 93.59266),
		new Vector3(2515.802, -347.0345, 101.39324),
		new Vector3(2511.617, -331.8416, 101.39317),
		new Vector3(2521.573, -457.50223, 92.9),
		new Vector3(2504.2527, -433.34906, 99.11),
		new Vector3(2504.4084, -433.09525, 106.91),
		new Vector3(2522.481, -337.97357, 101.893295)
	};

	public static bool warg_mode;

	private static readonly nLog Log = new nLog("Fractions.Fbi");

	[ServerEvent(Event.ResourceStart)]
	public void onResourceStart()
	{
		if (ServerBootCoordinator.DeferResourceStart("NeptuneEvo.Fractions.Fbi.onResourceStart", () =>
		{
			onResourceStart();
		}))
		{
			return;
		}
		try
		{
			NAPI.Marker.CreateMarker(1, fbiCheckpoints[0] - new Vector3(0.0, 0.0, 0.7), new Vector3(), new Vector3(), 1f, new Color(255, 255, 255, 220));
			NAPI.Marker.CreateMarker(1, fbiCheckpoints[1] - new Vector3(0.0, 0.0, 0.7), new Vector3(), new Vector3(), 1f, new Color(255, 255, 255, 220));
			NAPI.Marker.CreateMarker(1, fbiCheckpoints[2] - new Vector3(0.0, 0.0, 0.7), new Vector3(), new Vector3(), 1f, new Color(255, 255, 255, 220));
			NAPI.Marker.CreateMarker(1, fbiCheckpoints[3] - new Vector3(0.0, 0.0, 0.7), new Vector3(), new Vector3(), 1f, new Color(255, 255, 255, 220));
			NAPI.Marker.CreateMarker(1, fbiCheckpoints[4] - new Vector3(0.0, 0.0, 0.7), new Vector3(), new Vector3(), 1f, new Color(255, 255, 255, 220));
			NAPI.Marker.CreateMarker(1, fbiCheckpoints[5] - new Vector3(0.0, 0.0, 0.7), new Vector3(), new Vector3(), 1f, new Color(255, 255, 255, 220));
			NAPI.Marker.CreateMarker(1, fbiCheckpoints[6] - new Vector3(0.0, 0.0, 0.7), new Vector3(), new Vector3(), 1f, new Color(255, 255, 255, 220));
			NAPI.Marker.CreateMarker(1, fbiCheckpoints[8] - new Vector3(0.0, 0.0, 1.25), new Vector3(), new Vector3(), 1f, new Color(255, 255, 255, 220));
			NAPI.Marker.CreateMarker(1, fbiCheckpoints[9] - new Vector3(0.0, 0.0, 1.25), new Vector3(), new Vector3(), 1f, new Color(255, 255, 255, 220));
			CustomColShape.CreateCylinderColShape(fbiCheckpoints[0], 1f, 2f, 0u, ColShapeEnums.FractionFbi, 1);
			NAPI.TextLabel.CreateTextLabel(Main.StringToU16("~w~Нажмите\n~g~'Взаимодействие'"), new Vector3(fbiCheckpoints[0].X, fbiCheckpoints[0].Y, (double)fbiCheckpoints[0].Z + 0.3), 5f, 0.3f, 0, new Color(255, 255, 255));
			CustomColShape.CreateCylinderColShape(fbiCheckpoints[1], 1f, 2f, 0u, ColShapeEnums.FractionFbi, 2);
			NAPI.TextLabel.CreateTextLabel(Main.StringToU16("~w~Нажмите\n~g~'Взаимодействие'"), new Vector3(fbiCheckpoints[1].X, fbiCheckpoints[1].Y, (double)fbiCheckpoints[1].Z + 0.3), 5f, 0.3f, 0, new Color(255, 255, 255));
			CustomColShape.CreateCylinderColShape(fbiCheckpoints[2], 1f, 2f, 0u, ColShapeEnums.FractionFbi, 2);
			NAPI.TextLabel.CreateTextLabel(Main.StringToU16("~w~Нажмите\n~g~'Взаимодействие'"), new Vector3(fbiCheckpoints[2].X, fbiCheckpoints[2].Y, (double)fbiCheckpoints[2].Z + 0.3), 5f, 0.3f, 0, new Color(255, 255, 255));
			CustomColShape.CreateCylinderColShape(fbiCheckpoints[3], 1f, 2f, 0u, ColShapeEnums.FractionFbi, 2);
			NAPI.TextLabel.CreateTextLabel(Main.StringToU16("~w~Нажмите\n~g~'Взаимодействие'"), new Vector3(fbiCheckpoints[3].X, fbiCheckpoints[3].Y, (double)fbiCheckpoints[3].Z + 0.3), 5f, 0.3f, 0, new Color(255, 255, 255));
			CustomColShape.CreateCylinderColShape(fbiCheckpoints[4], 1f, 2f, 0u, ColShapeEnums.FractionFbi, 2);
			NAPI.TextLabel.CreateTextLabel(Main.StringToU16("~w~Нажмите\n~g~'Взаимодействие'"), new Vector3(fbiCheckpoints[4].X, fbiCheckpoints[4].Y, (double)fbiCheckpoints[4].Z + 0.3), 5f, 0.3f, 0, new Color(255, 255, 255));
			CustomColShape.CreateCylinderColShape(fbiCheckpoints[5], 1f, 2f, 0u, ColShapeEnums.FractionFbi, 6);
			NAPI.TextLabel.CreateTextLabel(Main.StringToU16("~w~Нажмите\n~g~'Взаимодействие'"), new Vector3(fbiCheckpoints[5].X, fbiCheckpoints[5].Y, (double)fbiCheckpoints[5].Z + 0.3), 5f, 0.3f, 0, new Color(255, 255, 255));
			CustomColShape.CreateCylinderColShape(fbiCheckpoints[6], 1f, 2f, 0u, ColShapeEnums.FractionFbi, 7);
			NAPI.TextLabel.CreateTextLabel(Main.StringToU16("~w~Открыть оружейный склад"), new Vector3(fbiCheckpoints[6].X, fbiCheckpoints[6].Y, (double)fbiCheckpoints[6].Z + 0.3), 5f, 0.3f, 0, new Color(255, 255, 255));
			CustomColShape.CreateCylinderColShape(fbiCheckpoints[7], 3f, 5f, 0u, ColShapeEnums.FractionFbi, 8);
			NAPI.Marker.CreateMarker(1, new Vector3(fbiCheckpoints[7].X, fbiCheckpoints[7].Y, (double)fbiCheckpoints[7].Z - 1.75), new Vector3(), new Vector3(), 3f, new Color(255, 255, 255, 220));
			NAPI.TextLabel.CreateTextLabel(Main.StringToU16("~w~Ремонт наземного транспорта"), fbiCheckpoints[7], 5f, 0.3f, 0, new Color(255, 255, 255));
			CustomColShape.CreateCylinderColShape(fbiCheckpoints[8], 1f, 2f, 0u, ColShapeEnums.FractionFbi, 9);
			NAPI.TextLabel.CreateTextLabel(Main.StringToU16("~w~Нажмите\n~g~'Взаимодействие'"), new Vector3(fbiCheckpoints[8].X, fbiCheckpoints[8].Y, fbiCheckpoints[8].Z), 5f, 0.3f, 0, new Color(255, 255, 255));
			CustomColShape.CreateCylinderColShape(fbiCheckpoints[9], 1f, 2f, 0u, ColShapeEnums.FractionFbi, 10);
			NAPI.TextLabel.CreateTextLabel(Main.StringToU16("~w~Нажмите\n~g~'Взаимодействие'"), new Vector3(fbiCheckpoints[9].X, fbiCheckpoints[9].Y, fbiCheckpoints[9].Z), 5f, 0.3f, 0, new Color(255, 255, 255));
			NeptuneEvo.PedSystem.Repository.CreateQuest("s_m_m_fibsec_01", new Vector3(2580.656, -295.80557, 93.366264), -84.980675f, 0u, null, ColShapeEnums.CallFibMember, "~y~NPC~w~ Агент Андрей\nВызвать сотрудника");
		}
		catch (Exception ex)
		{
			Log.Write("onResourceStart Exception: " + ex.ToString());
		}
	}

	[Interaction(ColShapeEnums.CallFibMember, false, false)]
	public static void OpenCallFibMemberDialog(ExtPlayer player, int _)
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
					Trigger.OpenConfirmDialog(player, "CallFibMemberDialog", LangFunc.GetText(LangType.Ru, DataName.AreYouWantToCallGov));
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("OpenCallFibMemberDialog Exception: " + ex.ToString());
		}
	}

	[Interaction(ColShapeEnums.FractionFbi, false, false)]
	public static void OnFractionFbi(ExtPlayer player, int interact)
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
			FractionData fractionData = player.GetFractionData();
			switch (interact)
			{
			case 1:
				if (fractionData != null && fractionData.Id == 9)
				{
					FractionClothingSets.OpenFractionClothingSetsMenu(player);
				}
				else
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NotFIB), 3000);
				}
				break;
			case 2:
				if (!player.IsInVehicle)
				{
					if (sessionData.Following != null)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IsFollowing), 3000);
					}
					else
					{
						OpenFbiLiftMenu(player);
					}
				}
				break;
			case 6:
				if (fractionData == null || fractionData.Id != 9)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NotFIB), 3000);
					break;
				}
				if (!sessionData.WorkData.OnDuty)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MustWorkDay), 3000);
					break;
				}
				if (sessionData.InCpMode)
				{
					Manager.SetSkin(player);
					sessionData.InCpMode = false;
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.WorkClothesSuccess), 3000);
					break;
				}
				if (!warg_mode)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoEmergency), 3000);
					break;
				}
				if (characterData.Gender)
				{
					ClothesComponents.SetSpecialClothes(player, 0, 39, 2);
					ClothesComponents.SetSpecialClothes(player, 11, 53, 1);
					ClothesComponents.SetSpecialClothes(player, 4, 31, 2);
					ClothesComponents.SetSpecialClothes(player, 6, 25, 0);
					ClothesComponents.SetSpecialClothes(player, 8, 130, 0);
					ClothesComponents.SetSpecialClothes(player, 3, 49, 0);
				}
				else
				{
					ClothesComponents.SetSpecialClothes(player, 0, 38, 2);
					ClothesComponents.SetSpecialClothes(player, 11, 46, 1);
					ClothesComponents.SetSpecialClothes(player, 4, 30, 2);
					ClothesComponents.SetSpecialClothes(player, 6, 25, 0);
					ClothesComponents.SetSpecialClothes(player, 8, 160, 0);
					ClothesComponents.SetSpecialClothes(player, 3, 49, 0);
				}
				NeptuneEvo.Chars.Repository.LoadAccessories(player);
				sessionData.InCpMode = true;
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SpecialWorkClothesSuccess), 3000);
				break;
			case 7:
				if (fractionData == null || fractionData.Id != 9)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NotFIB), 3000);
				}
				else if (!sessionData.WorkData.OnDuty)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MustWorkDay), 3000);
				}
				else if (!fractionData.IsOpenGunStock)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.Warehouse2Closed), 3000);
				}
				else if (player.IsFractionAccess(RankToAccess.OpenWeaponStock))
				{
					sessionData.OnFracStock = 9;
					NeptuneEvo.Chars.Repository.LoadOtherItemsData(player, "Fraction", "9", 5, NeptuneEvo.Chars.Repository.InventoryMaxSlots["Fraction"]);
				}
				break;
			case 8:
			{
				if (fractionData == null || fractionData.Id != 9)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoPolice), 3000);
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
				if (DateTime.Now < Main.NextFixcarFIBVeh)
				{
					long num = Main.NextFixcarFIBVeh.Ticks - DateTime.Now.Ticks;
					if (num > 0)
					{
						DateTime dateTime = new DateTime(num);
						if (dateTime.Hour >= 1)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NextRepair1h, dateTime.Hour, dateTime.Minute, dateTime.Second), 7000);
						}
						else
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NextRepair, dateTime.Minute, dateTime.Second), 7000);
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
					if (vehicleLocalData.Access == VehicleAccess.Fraction && vehicleLocalData.Fraction == 9)
					{
						Main.NextFixcarFIBVeh = DateTime.Now.AddMinutes(3.0);
						VehicleManager.RepairCar(extVehicle);
						Commands.RPChat("sme", player, LangFunc.GetText(LangType.Ru, DataName.RepairedVeh));
						Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SucRepairVeh), 3000);
					}
					else
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MustWorkCar), 3000);
					}
				}
				break;
			}
			case 9:
				TeleportDetectMonitor.SetEntityPositionWithReset(player, fbiCheckpoints[9]);
				break;
			case 10:
				TeleportDetectMonitor.SetEntityPositionWithReset(player, fbiCheckpoints[8]);
				break;
			case 3:
			case 4:
			case 5:
				break;
			}
		}
		catch (Exception ex)
		{
			Log.Write("OnFractionFbi Exception: " + ex.ToString());
		}
	}

	public static void OpenFbiLiftMenu(ExtPlayer player)
	{
		try
		{
			if (player.IsCharacterData())
			{
				ClientEvents.openlift(player, 0, "fbilift");
			}
		}
		catch (Exception ex)
		{
			Log.Write("OpenFbiLiftMenu Exception: " + ex.ToString());
		}
	}

	[CustomEvent("fbilift")]
	public static void callback_fbilift(ExtPlayer player, int floor)
	{
		if (!InboundArgs.fbiliftArgs.TryParse(new object[1] { floor }, out var dto, out var _))
		{
			return;
		}
		floor = dto.A0;
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || player.IsInVehicle)
			{
				return;
			}
			if (sessionData.Following != null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IsFollowing), 3000);
				return;
			}
			string data = (characterData.Gender ? "128_0_true" : "98_0_false");
			if (NeptuneEvo.Chars.Repository.isItem(player, "inventory", ItemId.Jewelry, data) == null && player.GetFractionId() != 9)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IsBadgeFIBorPD), 5000);
				return;
			}
			switch (floor)
			{
			case 0:
				TeleportDetectMonitor.SetEntityPositionWithReset(player, fbiCheckpoints[4] + new Vector3(0.0, 0.0, 1.12));
				Main.PlayerEnterInterior(player, fbiCheckpoints[4] + new Vector3(0.0, 0.0, 1.12));
				break;
			case 1:
				TeleportDetectMonitor.SetEntityPositionWithReset(player, fbiCheckpoints[3] + new Vector3(0.0, 0.0, 1.12));
				Main.PlayerEnterInterior(player, fbiCheckpoints[3] + new Vector3(0.0, 0.0, 1.12));
				break;
			case 2:
				TeleportDetectMonitor.SetEntityPositionWithReset(player, fbiCheckpoints[1] + new Vector3(0.0, 0.0, 1.12));
				Main.PlayerEnterInterior(player, fbiCheckpoints[1] + new Vector3(0.0, 0.0, 1.12));
				break;
			case 3:
				TeleportDetectMonitor.SetEntityPositionWithReset(player, fbiCheckpoints[2] + new Vector3(0.0, 0.0, 1.12));
				Main.PlayerEnterInterior(player, fbiCheckpoints[2] + new Vector3(0.0, 0.0, 1.12));
				break;
			}
		}
		catch (Exception ex)
		{
			Log.Write("callback_fbilift Exception: " + ex.ToString());
		}
	}

	[CustomEvent("fbigun")]
	public static void callback_fbiguns(ExtPlayer player, int index)
	{
		if (!InboundArgs.fbigunArgs.TryParse(new object[1] { index }, out var dto, out var _))
		{
			return;
		}
		index = dto.A0;
		try
		{
			if (player.GetSessionData() == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			FractionData fractionData = player.GetFractionData();
			if (fractionData == null || fractionData.Id != 9)
			{
				return;
			}
			switch (index)
			{
			case 0:
				Manager.giveGun(player, WeaponRepository.Hash.StunGun, "StunGun");
				break;
			case 1:
				Manager.giveGun(player, WeaponRepository.Hash.CombatPistol, "CombatPistol");
				break;
			case 2:
				Manager.giveGun(player, WeaponRepository.Hash.CombatPDW, "CombatPDW");
				break;
			case 3:
				Manager.giveGun(player, WeaponRepository.Hash.CarbineRifle, "CarbineRifle");
				break;
			case 4:
				Manager.giveGun(player, WeaponRepository.Hash.HeavySniper, "HeavySniper");
				break;
			case 5:
			{
				if (!Manager.canGetWeapon(player, "Armor"))
				{
					break;
				}
				if (fractionData.Materials < Manager.matsForArmor)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.WarehouseNoMats), 3000);
					break;
				}
				string data2 = BodyArmorSerial.ForFractionWarehouse(9, 100, 100);
				WarehouseItemGrant.Start(player, fractionData, ItemId.BodyArmorHeavyService, data2, Manager.matsForArmor, 0, () =>
				{
					GameLog.Stock(fractionData.Id, characterData.UUID, player.Name, "armor", 1, "out");
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.GetBronik), 3000);
					NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.TakeMats, LangFunc.GetText(LangType.Ru, DataName.CraftedBronik));
				});
				break;
			}
			case 6:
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
						GameLog.Stock(fractionData.Id, characterData.UUID, player.Name, "medkit", 1, "out");
						Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.GotApteka), 3000);
						NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.TakeMedkits, LangFunc.GetText(LangType.Ru, DataName.GetApteka));
					});
				}
				break;
			case 7:
				if (Manager.canGetWeapon(player, "PistolAmmo"))
				{
					Manager.giveAmmo(player, ItemId.PistolAmmo, 12);
				}
				break;
			case 8:
				if (Manager.canGetWeapon(player, "SMGAmmo"))
				{
					Manager.giveAmmo(player, ItemId.SMGAmmo, 30);
				}
				break;
			case 9:
				if (Manager.canGetWeapon(player, "RiflesAmmo"))
				{
					Manager.giveAmmo(player, ItemId.RiflesAmmo, 30);
				}
				break;
			case 10:
				if (Manager.canGetWeapon(player, "SniperAmmo"))
				{
					Manager.giveAmmo(player, ItemId.SniperAmmo, 5);
				}
				break;
			case 11:
			{
				if (!Manager.canGetWeapon(player, "FIBB"))
				{
					break;
				}
				string data = (characterData.Gender ? "128_0_true" : "98_0_false");
				if (NeptuneEvo.Chars.Repository.isItem(player, "inventory", ItemId.Jewelry, data) != null)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouAlreadyHaveBadge), 3000);
					break;
				}
				WarehouseItemGrant.Start(player, fractionData, ItemId.Jewelry, data, 0, 0, () =>
				{
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouGotFibBadge), 3000);
				});
				break;
			}
			case 12:
				WarehouseItemGrant.ReturnArmor(player, fractionData);
				break;
			}
		}
		catch (Exception ex)
		{
			Log.Write("callback_fbiguns Exception: " + ex.ToString());
		}
	}
}
