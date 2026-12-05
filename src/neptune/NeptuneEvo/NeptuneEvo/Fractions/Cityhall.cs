using System;
using System.Linq;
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
using Redage.SDK;

namespace NeptuneEvo.Fractions;

internal class Cityhall : Script
{
	private static readonly nLog Log = new nLog("Fractions.Cityhall");

	public static long lastHourTax;

	public static int canGetMoney = 999999;

	public static Vector3 CloakroomPosition = new Vector3(-573.2348, -195.74443, 38.21962);

	private static Vector3 StockPosition = new Vector3(-534.3342, -175.99365, 43.16955);

	public static Vector3 GiveGunPosition = new Vector3(-531.55383, -177.9389, 43.169563);

	public static Vector3 GpsPosition = new Vector3(-543.11237, -207.6069, 37.649975);

	public static Vector3[] FirstCityhallLiftTP = new Vector3[7]
	{
		new Vector3(-557.2051, -193.12823, 38.219616),
		new Vector3(-556.53064, -193.61324, 47.519676),
		new Vector3(-556.9712, -193.44792, 52.703262),
		new Vector3(-556.97174, -193.46599, 57.886356),
		new Vector3(-556.8922, -193.51323, 63.06988),
		new Vector3(-556.902, -193.56828, 68.25248),
		new Vector3(-556.9128, -193.55191, 73.43651)
	};

	public static Vector3[] SecondCityhallLiftTP = new Vector3[7]
	{
		new Vector3(-548.63043, -188.13739, 38.219585),
		new Vector3(-548.44806, -189.04309, 47.51965),
		new Vector3(-548.3746, -188.51164, 52.703262),
		new Vector3(-548.4885, -188.4492, 57.886356),
		new Vector3(-548.37476, -188.56288, 63.06988),
		new Vector3(-548.3837, -188.65181, 68.25248),
		new Vector3(-548.34534, -188.69072, 73.43651)
	};

	private static readonly float[] FirstLiftHeadings = new float[7] { -152.09123f, -152.54385f, -153.558f, -152.05112f, -153.44913f, -152.13705f, -153.67831f };

	private static readonly float[] SecondLiftHeadings = new float[7] { -152.11414f, -153.46059f, -152.58395f, -154.41743f, -154.55495f, -154.84715f, -149.73637f };

	[ServerEvent(Event.ResourceStart)]
	public void OnResourceStartHandler()
	{
		if (ServerBootCoordinator.DeferResourceStart("NeptuneEvo.Fractions.Cityhall.OnResourceStartHandler", () =>
		{
			OnResourceStartHandler();
		}))
		{
			return;
		}
		try
		{
			Main.CreateBlip(new Main.BlipData(419, "Правительство", GpsPosition, 4, shortRange1: true));
			CustomColShape.CreateCylinderColShape(CloakroomPosition, 1f, 2f, 0u, ColShapeEnums.FractionCityhallBeginWorkDay, 2);
			NAPI.Marker.CreateMarker(30, CloakroomPosition, new Vector3(), new Vector3(), 1f, new Color(255, 255, 255, 220));
			CustomColShape.CreateCylinderColShape(StockPosition, 1f, 2f, 0u, ColShapeEnums.FractionCityhall, 3);
			NAPI.Marker.CreateMarker(20, StockPosition, new Vector3(), new Vector3(), 1f, new Color(255, 255, 255, 220));
			NeptuneEvo.PedSystem.Repository.CreateQuest("s_m_y_devinsec_01", GiveGunPosition, 83.80121f, 0u, null, ColShapeEnums.FractionCityhallGunMenu, "~y~NPC~w~ Энтони Янг\nВыдача оружия");
			NeptuneEvo.PedSystem.Repository.CreateQuest("a_f_y_business_04", new Vector3(-546.54584, -196.13643, 38.219616), 175.30257f, 0u, null, ColShapeEnums.CallGovMember, "~y~NPC~w~ Сара Каримова\nВызвать сотрудника");
			NeptuneEvo.PedSystem.Repository.CreateQuest("a_f_y_business_02", FractionIdentityService.Position, 175.30257f, 0u, null, ColShapeEnums.FractionCertificate, "~y~NPC~w~ Регистратор Government\nПолучить служебное удостоверение");
			for (int num = 0; num < FirstCityhallLiftTP.Length; num++)
			{
				CustomColShape.CreateCylinderColShape(FirstCityhallLiftTP[num], 1f, 2f, 0u, ColShapeEnums.FractionCityhall, 14 + num);
				NAPI.TextLabel.CreateTextLabel(Main.StringToU16("~w~Лифт"), new Vector3(FirstCityhallLiftTP[num].X, FirstCityhallLiftTP[num].Y, FirstCityhallLiftTP[num].Z), 5f, 0.3f, 0, new Color(255, 255, 255));
				NAPI.Marker.CreateMarker(1, FirstCityhallLiftTP[num] - new Vector3(0.0, 0.0, 1.25), new Vector3(), new Vector3(), 1f, new Color(255, 255, 255, 220));
			}
			for (int num2 = 0; num2 < SecondCityhallLiftTP.Length; num2++)
			{
				CustomColShape.CreateCylinderColShape(SecondCityhallLiftTP[num2], 1f, 2f, 0u, ColShapeEnums.FractionCityhall, 21 + num2);
				NAPI.TextLabel.CreateTextLabel(Main.StringToU16("~w~Лифт"), new Vector3(SecondCityhallLiftTP[num2].X, SecondCityhallLiftTP[num2].Y, SecondCityhallLiftTP[num2].Z), 5f, 0.3f, 0, new Color(255, 255, 255));
				NAPI.Marker.CreateMarker(1, SecondCityhallLiftTP[num2] - new Vector3(0.0, 0.0, 1.25), new Vector3(), new Vector3(), 1f, new Color(255, 255, 255, 220));
			}
		}
		catch (Exception ex)
		{
			Log.Write("OnResourceStartHandler Exception: " + ex.ToString());
		}
	}

	[Interaction(ColShapeEnums.CallGovMember, false, false)]
	public static void OpenCallGovMemberDialog(ExtPlayer player, int _)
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
					Trigger.OpenConfirmDialog(player, "CallGovMemberDialog", LangFunc.GetText(LangType.Ru, DataName.AreYouWantToCallGov));
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("OpenCallGovMemberDialog Exception: " + ex.ToString());
		}
	}

	[Interaction(ColShapeEnums.FractionCityhall, false, false)]
	public static void OnFractionCityhall(ExtPlayer player, int interact)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			switch (interact)
			{
			case 2:
				SafeMain.OpenSafedoorMenu(player);
				break;
			case 3:
			{
				FractionData fractionData = player.GetFractionData();
				if (fractionData == null || fractionData.Id != 6)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NotGOV), 3000);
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
					sessionData.OnFracStock = 6;
					NeptuneEvo.Chars.Repository.LoadOtherItemsData(player, "Fraction", "6", 5, NeptuneEvo.Chars.Repository.InventoryMaxSlots["Fraction"]);
				}
				break;
			}
			case 10:
			case 11:
			case 12:
			case 13:
			case 14:
			case 15:
			case 16:
			case 17:
			case 18:
			case 19:
			case 20:
			case 21:
			case 22:
			case 23:
			case 24:
			case 25:
			case 26:
			case 27:
				if (sessionData.Following != null)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IsFollowing), 3000);
				}
				else
				{
					ClientEvents.openCityhallLiftMenu(player, interact);
				}
				break;
			case 4:
			case 5:
			case 6:
			case 7:
			case 8:
			case 9:
				break;
			}
		}
		catch (Exception ex)
		{
			Log.Write("interactPressed Exception: " + ex.ToString());
		}
	}

	[Interaction(ColShapeEnums.FractionCityhallBeginWorkDay, false, false)]
	public static void OnFractionCityhallBeginWorkDay(ExtPlayer player)
	{
		try
		{
			if (player.GetFractionId() == 6)
			{
				FractionClothingSets.OpenFractionClothingSetsMenu(player);
			}
			else
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NotGOV), 3000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("beginWorkDay Exception: " + ex.ToString());
		}
	}

	[Interaction(ColShapeEnums.FractionCityhallGunMenu, false, false)]
	public static void OnFractionCityhallGunMenu(ExtPlayer player)
	{
		try
		{
			FractionData fractionData = player.GetFractionData();
			if (fractionData == null || fractionData.Id != 6)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoDostup), 3000);
			}
			else if (!fractionData.IsOpenStock)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.WarehouseClosed), 3000);
			}
			else
			{
				Manager.OpenFractionSM(player, "gov");
			}
		}
		catch (Exception ex)
		{
			Log.Write("OnFractionCityhallGunMenu Exception: " + ex.ToString());
		}
	}

	[CustomEvent("server.useCityhallLift")]
	public static void UseCityhallLift(ExtPlayer player, byte lift, int index)
	{
		if (!InboundArgs.server_useCityhallLiftArgs.TryParse(new object[2] { lift, index }, out var dto, out var _))
		{
			return;
		}
		lift = (byte)dto.A0;
		index = dto.A1;
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || characterData.DemorganTime >= 1 || sessionData.CuffedData.Cuffed || sessionData.DeathData.InDeath || sessionData.AntiAnimDown || !characterData.IsAlive)
			{
				return;
			}
			object obj;
			switch (lift)
			{
			case 7:
			case 8:
				Police.UseLift(player, index, (lift == 7) ? 1 : 2);
				return;
			default:
				obj = null;
				break;
			case 6:
				obj = SecondCityhallLiftTP;
				break;
			case 5:
				obj = FirstCityhallLiftTP;
				break;
			}
			Vector3[] array = (Vector3[])obj;
			if (array == null || player.Dimension != 0 || sessionData.Following != null || player.IsInVehicle || !array.Any((Vector3 position) => player.Position.DistanceTo(position) <= 2f))
			{
				return;
			}
			switch (lift)
			{
			case 5:
				if (index < 0 || index >= FirstCityhallLiftTP.Length)
				{
					return;
				}
				if (player.Position.DistanceTo(FirstCityhallLiftTP[index]) <= 2f)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AlreadyAtFloor), 3000);
					return;
				}
				TeleportDetectMonitor.SetEntityPositionWithReset(player, FirstCityhallLiftTP[index]);
				player.Rotation = new Vector3(0f, 0f, FirstLiftHeadings[index]);
				break;
			case 6:
				if (index < 0 || index >= SecondCityhallLiftTP.Length)
				{
					return;
				}
				if (player.Position.DistanceTo(SecondCityhallLiftTP[index]) <= 2f)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AlreadyAtFloor), 3000);
					return;
				}
				TeleportDetectMonitor.SetEntityPositionWithReset(player, SecondCityhallLiftTP[index]);
				player.Rotation = new Vector3(0f, 0f, SecondLiftHeadings[index]);
				break;
			}
			string text = (index + 1).ToString();
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.GoingToFloor, text), 3000);
		}
		catch (Exception ex)
		{
			Log.Write("UseCityhallLift Exception: " + ex.ToString());
		}
	}

	[CustomEvent("govgun")]
	public static void callback_cityhallGuns(ExtPlayer player, int index)
	{
		if (!InboundArgs.govgunArgs.TryParse(new object[1] { index }, out var dto, out var _))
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
			if (player.Position.DistanceTo(GiveGunPosition) >= 5f)
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.TooFar), 3000);
				return;
			}
			FractionData fractionData = player.GetFractionData();
			if (fractionData == null || fractionData.Id != 6)
			{
				return;
			}
			switch (index)
			{
			case 0:
				Manager.giveGun(player, WeaponRepository.Hash.StunGun, "StunGun");
				break;
			case 1:
				Manager.giveGun(player, WeaponRepository.Hash.Pistol, "Pistol");
				break;
			case 2:
				Manager.giveGun(player, WeaponRepository.Hash.AdvancedRifle, "AssaultRifle");
				break;
			case 3:
				Manager.giveGun(player, WeaponRepository.Hash.Gusenberg, "Gusenberg");
				break;
			case 4:
				if (!Manager.canGetWeapon(player, "Armor"))
				{
					break;
				}
				if (fractionData.Materials < 250)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.WarehouseNoMats), 3000);
					break;
				}
				WarehouseItemGrant.Start(player, fractionData, ItemId.BodyArmorHeavyService, BodyArmorSerial.ForFractionWarehouse(6, 100, 100), 250, 0, () =>
				{
					GameLog.Stock(6, player.GetUUID(), player.Name, "armor", 1, "out");
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.GetBronik), 3000);
					NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.TakeMats, LangFunc.GetText(LangType.Ru, DataName.CraftedBronik));
				});
				break;
			case 5:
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
						GameLog.Stock(6, player.GetUUID(), player.Name, "medkit", 1, "out");
						Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.GotApteka), 3000);
						NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.TakeMedkits, LangFunc.GetText(LangType.Ru, DataName.GetApteka));
					});
				}
				break;
			case 6:
				if (Manager.canGetWeapon(player, "PistolAmmo"))
				{
					Manager.giveAmmo(player, ItemId.PistolAmmo, 12);
				}
				break;
			case 7:
				if (Manager.canGetWeapon(player, "SMGAmmo"))
				{
					Manager.giveAmmo(player, ItemId.SMGAmmo, 30);
				}
				break;
			case 8:
				if (Manager.canGetWeapon(player, "RiflesAmmo"))
				{
					Manager.giveAmmo(player, ItemId.RiflesAmmo, 30);
				}
				break;
			case 9:
				WarehouseItemGrant.ReturnArmor(player, fractionData);
				break;
			}
		}
		catch (Exception ex)
		{
			Log.Write("callback_cityhallGuns Exception: " + ex.ToString());
		}
	}
}
