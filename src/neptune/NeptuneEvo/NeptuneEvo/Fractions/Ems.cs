using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GTANetworkAPI;
using Localization;
using MySqlConnector;
using NeptuneEvo.Accounts;
using NeptuneEvo.Anticheat;
using NeptuneEvo.BattlePass;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Chars.WeaponAttachments;
using NeptuneEvo.Core;
using NeptuneEvo.Core.Demorgan;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.DeathScreens;
using NeptuneEvo.Events;
using NeptuneEvo.Events.AirDrop;
using NeptuneEvo.Fractions.Cctv;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Fractions.SupplyCombat;
using NeptuneEvo.Fractions.SupplyRequests;
using NeptuneEvo.Fractions.Table.Logs;
using NeptuneEvo.Fractions.Table.Modules;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Houses;
using NeptuneEvo.Inventory.Consumables;
using NeptuneEvo.Inventory.Crafting;
using NeptuneEvo.Inventory.Medical;
using NeptuneEvo.Jobs.Postavka;
using NeptuneEvo.MoneySystem;
using NeptuneEvo.PedSystem;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Players.Phone.Call;
using NeptuneEvo.Players.Phone.Messages;
using NeptuneEvo.Players.Popup.List;
using NeptuneEvo.Players.Popup.List.Models;
using NeptuneEvo.Premium;
using NeptuneEvo.Quests.Models;
using NeptuneEvo.Table.Models;
using NeptuneEvo.Table.Tasks.Models;
using NeptuneEvo.Table.Tasks.Player;
using NeptuneEvo.Utils;
using NeptuneEvo.VehicleData.LocalData;
using NeptuneEvo.VehicleData.LocalData.Models;
using NeptuneEvo.VehicleModel;
using NeptuneEvo.Voice;
using NeptuneEvo.World.War;
using Redage.SDK;

namespace NeptuneEvo.Fractions;

internal class Ems : Script
{
	public sealed class EmsCallMark
	{
		public Blip? Blip;
	}

	private static readonly nLog Log = new nLog("Fractions.Ems");

	private static int _moneyAttemptSeq;

	public static Dictionary<int, EmsCallMark> EMSCalls = new Dictionary<int, EmsCallMark>();

	internal static readonly object EmsCallsLock = new object();

	public static Dictionary<uint, string> weaponHashToString = new Dictionary<uint, string>
	{
		{ 2460120199u, "Antique Cavalry Dagger" },
		{ 2508868239u, "Baseball Bat" },
		{ 4192643659u, "Bottle" },
		{ 2227010557u, "Crowbar" },
		{ 2725352035u, "Fist" },
		{ 2343591895u, "Flashlight" },
		{ 1141786504u, "Golf Club" },
		{ 1317494643u, "Hammer" },
		{ 4191993645u, "Hatchet" },
		{ 3638508604u, "Knuckle" },
		{ 2578778090u, "Knife" },
		{ 3713923289u, "Machete" },
		{ 3756226112u, "Switchblade" },
		{ 1737195953u, "Nightstick" },
		{ 419712736u, "Pipe Wrench" },
		{ 3441901897u, "Battle Axe" },
		{ 2484171525u, "Pool Cue" },
		{ 940833800u, "Stone Hatchet" },
		{ 453432689u, "Pistol" },
		{ 3219281620u, "Pistol MK2" },
		{ 1593441988u, "Combat Pistol" },
		{ 584646201u, "AP Pistol" },
		{ 911657153u, "Stun Gun" },
		{ 2578377531u, "Pistol .50" },
		{ 3218215474u, "SNS Pistol" },
		{ 2285322324u, "SNS Pistol MK2" },
		{ 3523564046u, "Heavy Pistol" },
		{ 137902532u, "Vintage Pistol" },
		{ 1198879012u, "Flare Gun" },
		{ 3696079510u, "Marksman Pistol" },
		{ 3249783761u, "Heavy Revolver" },
		{ 3415619887u, "Heavy Revolver MK2" },
		{ 2548703416u, "Double Action" },
		{ 2939590305u, "Up-n-Atomizer" },
		{ 324215364u, "Micro SMG" },
		{ 736523883u, "SMG" },
		{ 2024373456u, "SMG MK2" },
		{ 4024951519u, "Assault SMG" },
		{ 171789620u, "Combat PDW" },
		{ 3675956304u, "Machine Pistol" },
		{ 3173288789u, "Mini SMG" },
		{ 1198256469u, "Unholy Hellbringer" },
		{ 487013001u, "Pump Shotgun" },
		{ 1432025498u, "Pump Shotgun MK2" },
		{ 2017895192u, "Sawed-Off Shotgun" },
		{ 3800352039u, "Assault Shotgun" },
		{ 2640438543u, "Bullpup Shotgun" },
		{ 2828843422u, "Musket" },
		{ 984333226u, "Heavy Shotgun" },
		{ 4019527611u, "Double Barrel Shotgun" },
		{ 317205821u, "Sweeper Shotgun" },
		{ 3220176749u, "Assault Rifle" },
		{ 961495388u, "Assault Rifle MK2" },
		{ 2210333304u, "Carbine Rifle" },
		{ 4208062921u, "Carbine Rifle MK2" },
		{ 2937143193u, "Advanced Rifle" },
		{ 3231910285u, "Special Carbine" },
		{ 3347935668u, "Heavy Rifle" },
		{ 2526821735u, "Special Carbine MK2" },
		{ 2132975508u, "Bullpup Rifle" },
		{ 2228681469u, "Bullpup Rifle MK2" },
		{ 1649403952u, "Compact Rifle" },
		{ 2634544996u, "MG" },
		{ 2144741730u, "Combat MG" },
		{ 3686625920u, "Combat MG MK2" },
		{ 1627465347u, "Gusenberg Sweeper" },
		{ 100416529u, "Sniper Rifle" },
		{ 205991906u, "Heavy Sniper" },
		{ 177293209u, "Heavy Sniper MK2" },
		{ 3342088282u, "Marksman Rifle" },
		{ 1785463520u, "Marksman Rifle MK2" },
		{ 2982836145u, "RPG" },
		{ 2726580491u, "Grenade Launcher" },
		{ 1305664598u, "Smoke Grenade Launcher" },
		{ 1119849093u, "Minigun" },
		{ 2138347493u, "Firework Launcher" },
		{ 1834241177u, "Railgun" },
		{ 1672152130u, "Homing Launcher" },
		{ 125959754u, "Compact Grenade Launcher" },
		{ 3056410471u, "Ray Minigun" },
		{ 2481070269u, "Grenade" },
		{ 2694266206u, "BZ Gas" },
		{ 4256991824u, "Smoke Grenade" },
		{ 1233104067u, "Flare" },
		{ 615608432u, "Molotov" },
		{ 741814745u, "Sticky Bomb" },
		{ 2874559379u, "Proximity Mine" },
		{ 126349499u, "Snowball" },
		{ 3125143736u, "Pipe Bomb" },
		{ 600439132u, "Baseball" }
	};

	public static Vector3[] emsCheckpoints = new Vector3[11]
	{
		new Vector3(1148.6761, -1533.2654, 35.381386),
		new Vector3(1131.4087, -1535.0758, 35.033005),
		new Vector3(1131.4087, -1535.0758, 35.033005),
		new Vector3(1135.6826, -1543.373, 34.733016000000006),
		new Vector3(1138.066, -1538.6991, 34.733016000000006),
		new Vector3(),
		new Vector3(),
		new Vector3(1140.8774, -1568.2484, 34.73302),
		new Vector3(1140.858, -1568.0159, 39.203597),
		new Vector3(1137.1602, -1568.1265, 34.73302),
		new Vector3(1137.1132, -1568.0884, 39.203597)
	};

	private const int DefaultHospitalTimerMs = 60000;

	private const int WaitMedicsHospitalTimerMs = 600000;

	private static string[] TattooZonesNames = new string[6] { "торса", "головы", "левой руки", "правой руки", "левой ноги", "правой ноги" };

	internal static List<KeyValuePair<int, EmsCallMark>> GetCallsSnapshot()
	{
		lock (EmsCallsLock)
		{
			return EMSCalls.ToList();
		}
	}

	public static void ClearEmsCallForUuid(int uuid)
	{
		EmsCallMark value;
		lock (EmsCallsLock)
		{
			if (!EMSCalls.TryGetValue(uuid, out value))
			{
				return;
			}
			EMSCalls.Remove(uuid);
		}
		try
		{
			if (value.Blip != null && value.Blip.Exists)
			{
				value.Blip.Delete();
			}
		}
		catch
		{
		}
	}

	public static void ClearEmsCall(ExtPlayer player)
	{
		if (!(player == null))
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				ClearEmsCallForUuid(characterData.UUID);
			}
		}
	}

	[ServerEvent(Event.ResourceStart)]
	public void onResourceStart()
	{
		if (ServerBootCoordinator.DeferResourceStart("NeptuneEvo.Fractions.Ems.onResourceStart", () =>
		{
			onResourceStart();
		}))
		{
			return;
		}
		try
		{
			CustomColShape.CreateCylinderColShape(emsCheckpoints[3], 1f, 2f, 0u, ColShapeEnums.FractionEms, 1);
			NAPI.TextLabel.CreateTextLabel(Main.StringToU16("~w~Открыть склад"), new Vector3(emsCheckpoints[3].X, emsCheckpoints[3].Y, (double)emsCheckpoints[3].Z + 0.3), 5f, 0.3f, 0, new Color(255, 255, 255));
			CustomColShape.CreateCylinderColShape(emsCheckpoints[4], 1f, 2f, 0u, ColShapeEnums.FractionEms, 2);
			NAPI.TextLabel.CreateTextLabel(Main.StringToU16("~w~Нажмите\n~g~'Взаимодействие'"), new Vector3(emsCheckpoints[4].X, emsCheckpoints[4].Y, (double)emsCheckpoints[4].Z + 0.3), 5f, 0.3f, 0, new Color(255, 255, 255));
			if (NeptuneEvo.Jobs.Postavka.Repository.LegacySourcesEnabled)
			{
				CustomColShape.CreateCylinderColShape(new Vector3(3596.2517, 3661.7234, 32.371754), 4f, 5f, 0u, ColShapeEnums.FractionEms, 5);
				NAPI.Marker.CreateMarker(1, new Vector3(3596.2517, 3661.7234, 32.371754), new Vector3(), new Vector3(), 4f, new Color(255, 0, 0));
				CustomColShape.CreateCylinderColShape(new Vector3(3597.2415, 3670.1506, 32.371746), 4f, 5f, 0u, ColShapeEnums.FractionEms, 5);
				NAPI.Marker.CreateMarker(1, new Vector3(3597.2415, 3670.1506, 32.371746), new Vector3(), new Vector3(), 4f, new Color(255, 0, 0));
				Main.CreateBlip(new Main.BlipData(499, "Humane Labs", new Vector3(3596.2517, 3661.7234, 32.371754), 4, shortRange1: true));
			}
			CustomColShape.CreateCylinderColShape(emsCheckpoints[7], 1f, 2f, 0u, ColShapeEnums.FractionEms, 6);
			NAPI.TextLabel.CreateTextLabel(Main.StringToU16("~w~Лифт"), new Vector3(emsCheckpoints[7].X, emsCheckpoints[7].Y, (double)emsCheckpoints[7].Z + 0.3), 5f, 0.3f, 0, new Color(255, 255, 255));
			CustomColShape.CreateCylinderColShape(emsCheckpoints[8], 1f, 2f, 0u, ColShapeEnums.FractionEms, 6);
			NAPI.TextLabel.CreateTextLabel(Main.StringToU16("~w~Лифт"), new Vector3(emsCheckpoints[8].X, emsCheckpoints[8].Y, (double)emsCheckpoints[8].Z + 0.3), 5f, 0.3f, 0, new Color(255, 255, 255));
			CustomColShape.CreateCylinderColShape(emsCheckpoints[9], 1f, 2f, 0u, ColShapeEnums.FractionEms, 7);
			NAPI.TextLabel.CreateTextLabel(Main.StringToU16("~w~Лифт"), new Vector3(emsCheckpoints[9].X, emsCheckpoints[9].Y, (double)emsCheckpoints[9].Z + 0.3), 5f, 0.3f, 0, new Color(255, 255, 255));
			CustomColShape.CreateCylinderColShape(emsCheckpoints[10], 1f, 2f, 0u, ColShapeEnums.FractionEms, 7);
			NAPI.TextLabel.CreateTextLabel(Main.StringToU16("~w~Лифт"), new Vector3(emsCheckpoints[10].X, emsCheckpoints[10].Y, (double)emsCheckpoints[10].Z + 0.3), 5f, 0.3f, 0, new Color(255, 255, 255));
			for (int num = 3; num < 11; num++)
			{
				if (!(emsCheckpoints[num] == new Vector3()))
				{
					NAPI.Marker.CreateMarker(1, emsCheckpoints[num] - new Vector3(0.0, 0.0, 0.7), new Vector3(), new Vector3(), 1f, new Color(255, 255, 255, 220));
				}
			}
			NeptuneEvo.PedSystem.Repository.CreateQuest("s_m_m_scientist_01", new Vector3(1131.2549, -1559.2302, 35.033028), 85.13048f, 0u, null, ColShapeEnums.FracEms, "~y~NPC~w~ Эммануэль\nДежурный врач");
			NeptuneEvo.PedSystem.Repository.CreateQuest("a_f_y_business_02", new Vector3(1125.3475, -1568.4825, 35.03296), -121.43226f, 0u, null, ColShapeEnums.FracEmsVeterinarian, "~y~NPC~w~ Аврора\nВетеринар");
			NeptuneEvo.PedSystem.Repository.CreateQuest("s_m_y_autopsy_01", new Vector3(1145.3536, -1540.7675, 35.032997), -92.99636f, 0u, null, ColShapeEnums.CallEmsMember, "~y~NPC~w~ Мед.брат Станислав\nВызвать сотрудника");
			NeptuneEvo.PedSystem.Repository.CreateQuest("s_m_y_autopsy_01", new Vector3(1125.6337, -1578.3252, 35.03296), -50.895424f, 0u, null, ColShapeEnums.EmsDellTatto, "~y~NPC~w~ Drake\nУдаление татуировок");
		}
		catch (Exception ex)
		{
			Log.Write("onResourceStart Exception: " + ex.ToString());
		}
	}

	public static string OnCallEms(ExtPlayer player, bool death = false)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return "Что то не так :-(";
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return "Что то не так :-(";
			}
			int uUID = characterData.UUID;
			lock (EmsCallsLock)
			{
				if (EMSCalls.ContainsKey(uUID))
				{
					return "Вы уже сделали вызов";
				}
			}
			if (!death)
			{
				if (Manager.FractionMembersCount(8) == 0)
				{
					return LangFunc.GetText(LangType.Ru, DataName.NoMedicsNear);
				}
				if (characterData.AdminLVL == 0 && DateTime.Now < sessionData.TimingsData.NextCallEMS)
				{
					return LangFunc.GetText(LangType.Ru, DataName.AlreadyCallMedic);
				}
				sessionData.TimingsData.NextCallEMS = DateTime.Now.AddMinutes(7.0);
			}
			else if (characterData.InsideHouseID != -1 || characterData.InsideGarageID != -1 || characterData.InsideOrganizationID != -1)
			{
				return "Вы не можете вызвать сюда медиков";
			}
			Blip blip = NAPI.Blip.CreateBlip(0, player.Position, 1f, 70, $"EMS Call from [{player.Value}]", 0, 0f, shortRange: false, 0, NAPI.GlobalDimension);
			NAPI.Blip.SetBlipTransparency(blip, 0);
			lock (EmsCallsLock)
			{
				EMSCalls[uUID] = new EmsCallMark
				{
					Blip = blip
				};
			}
			foreach (ExtPlayer player2 in NeptuneEvo.Character.Repository.GetPlayers())
			{
				FractionMemberData fractionMemberData = player2.GetFractionMemberData();
				if (fractionMemberData != null && fractionMemberData.Id == 8)
				{
					ClientEvents.changeBlipAlpha(player2, blip, 255);
					Notify.Send(player2, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MedicCallFrom, player.Name, player.Value), 5000);
					NAPI.Chat.SendChatMessageToPlayer(player2, "!{#F08080}" + LangFunc.GetText(LangType.Ru, DataName.MedicCallFromDistance, player.Name, player.Value, Math.Round(player.Position.DistanceTo(player2.Position), 2)));
				}
			}
			return LangFunc.GetText(LangType.Ru, DataName.SuccessCallMedic);
		}
		catch (Exception ex)
		{
			Log.Write("OnCallEms Exception: " + ex.ToString());
		}
		return "Вы уже сделали вызов";
	}

	public static void acceptCall(ExtPlayer player, ExtPlayer target)
	{
		try
		{
			if (!player.IsCharacterData() || !target.IsCharacterData() || !player.IsFractionAccess(RankToAccess.Ems))
			{
				return;
			}
			Blip blip = null;
			CharacterData characterData = target.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			int uUID = characterData.UUID;
			lock (EmsCallsLock)
			{
				if (!EMSCalls.TryGetValue(uUID, out EmsCallMark value))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.DoesntCallEmsOrAlready), 3000);
					return;
				}
				blip = value.Blip;
				EMSCalls.Remove(uUID);
			}
			if (blip != null)
			{
				ClientEvents.createWaypoint(player, blip.Position.X, blip.Position.Y);
				if (blip.Exists)
				{
					blip.Delete();
				}
			}
			Manager.sendFractionMessage(8, LangFunc.GetText(LangType.Ru, DataName.CallAccept, (player.Name ?? "").Replace("_", " "), target.Value));
			Manager.sendFractionMessage(8, "!{#F08080}[F] " + LangFunc.GetText(LangType.Ru, DataName.CallAccept, (player.Name ?? "").Replace("_", " "), target.Value), inChat: true);
			Notify.Send(target, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouCallAccepted, player.Value), 3000);
		}
		catch (Exception ex)
		{
			Log.Write("acceptCall Exception: " + ex.ToString());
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
			InterruptReviveIfMedic(player);
			ClearRevivingMedic(player, sessionData);
			sessionData.DeathData.SelfReanimPending = false;
			sessionData.DeathData.HospitalTimerRevision++;
			if (sessionData.TimersData.HealTimer != null)
			{
				Timers.Stop(sessionData.TimersData.HealTimer);
				sessionData.TimersData.HealTimer = null;
			}
			if (sessionData.TimersData.DeathTimer != null)
			{
				Timers.Stop(sessionData.TimersData.DeathTimer);
				sessionData.TimersData.DeathTimer = null;
			}
			if (sessionData.TimersData.SelfReanimTimer != null)
			{
				Timers.Stop(sessionData.TimersData.SelfReanimTimer);
				sessionData.TimersData.SelfReanimTimer = null;
			}
			lock (EmsCallsLock)
			{
				CharacterData characterData = player.GetCharacterData();
				if (characterData != null && EMSCalls.TryGetValue(characterData.UUID, out EmsCallMark value))
				{
					EMSCalls.Remove(characterData.UUID);
					if (value.Blip != null && value.Blip.Exists)
					{
						value.Blip.Delete();
					}
					Manager.sendFractionMessage(8, LangFunc.GetText(LangType.Ru, DataName.CallCancel, player.Value));
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("onPlayerDisconnectedhandler Exception: " + ex.ToString());
		}
	}

	public static void CancelReviveOrHospital(ExtPlayer target)
	{
		try
		{
			if (target == null || !target.IsCharacterData())
			{
				return;
			}
			SessionData sessionData = target.GetSessionData();
			if (sessionData != null)
			{
				ClearRevivingMedic(target, sessionData);
				if ((sessionData.DeathData.IsDying || sessionData.DeathData.InDeath) && !sessionData.DeathData.HospitalTransitionStarted)
				{
					ResumeHospitalTimer(target);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CancelReviveOrHospital Exception: " + ex.ToString());
		}
	}

	private static void ClearRevivingMedic(ExtPlayer target, SessionData targetSessionData)
	{
		int revivingMedicValue = targetSessionData.DeathData.RevivingMedicValue;
		int revivingMedicGeneration = targetSessionData.DeathData.RevivingMedicGeneration;
		targetSessionData.DeathData.IsReviving = false;
		targetSessionData.DeathData.RevivingRevision++;
		targetSessionData.DeathData.RevivingMedicValue = -1;
		targetSessionData.DeathData.RevivingMedicGeneration = 0;
		if (revivingMedicValue >= 0 && Trigger.TryGetPlayerGeneration(revivingMedicValue, revivingMedicGeneration, out ExtPlayer player))
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null && sessionData.DeathData.RevivingTargetValue == target.Value && sessionData.DeathData.RevivingTargetEpoch == targetSessionData.DeathData.DeathEpoch)
			{
				sessionData.DeathData.RevivingTargetValue = -1;
				sessionData.DeathData.RevivingTargetEpoch = 0;
				SendReviveProgress(player, 0, targetSessionData.DeathData.DeathEpoch, isSelf: false);
				Main.OffAntiAnim(player);
				Trigger.StopAnimation(player);
			}
		}
	}

	public static void InterruptReviveIfMedic(ExtPlayer medic)
	{
		try
		{
			if (medic == null)
			{
				return;
			}
			SessionData sessionData = medic.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			int revivingTargetValue = sessionData.DeathData.RevivingTargetValue;
			int revivingTargetEpoch = sessionData.DeathData.RevivingTargetEpoch;
			sessionData.DeathData.RevivingTargetValue = -1;
			sessionData.DeathData.RevivingTargetEpoch = 0;
			if (revivingTargetValue < 0)
			{
				return;
			}
			SendReviveProgress(medic, 0, revivingTargetEpoch, isSelf: false);
			Main.OffAntiAnim(medic);
			Trigger.StopAnimation(medic);
			ExtPlayer playerByID = Main.GetPlayerByID(revivingTargetValue);
			if (!(playerByID == null) && playerByID.IsCharacterData())
			{
				SessionData sessionData2 = playerByID.GetSessionData();
				if (sessionData2 != null && sessionData2.DeathData.IsReviving && sessionData2.DeathData.DeathEpoch == revivingTargetEpoch && sessionData2.DeathData.RevivingMedicValue == medic.Value && sessionData2.DeathData.RevivingMedicGeneration == sessionData.SessionGeneration)
				{
					CancelReviveOrHospital(playerByID);
					Notify.Send(playerByID, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.ReanimTooFar), 3000);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("InterruptReviveIfMedic Exception: " + ex.ToString());
		}
	}

	public static void SendReviveProgress(ExtPlayer player, int durationMs, int epoch, bool isSelf, string? token = null)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			return;
		}
		if (durationMs > 0)
		{
			if (string.IsNullOrEmpty(token))
			{
				return;
			}
			sessionData.DeathData.ReviveProgressToken = token;
		}
		else
		{
			token = sessionData.DeathData.ReviveProgressToken;
			sessionData.DeathData.ReviveProgressToken = "";
		}
		long num = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
		ClientEvents.client_death_reviveProgress(player, durationMs, num, num + Math.Max(0, durationMs), epoch, isSelf, token);
	}

	[CustomEvent("server.death.cancelRevive")]
	public static void CancelRevive(ExtPlayer player, int epoch, bool isSelf, string token)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null || !player.IsCharacterData() || epoch <= 0 || string.IsNullOrEmpty(token) || !string.Equals(sessionData.DeathData.ReviveProgressToken, token, StringComparison.Ordinal))
		{
			return;
		}
		if (!isSelf)
		{
			if (sessionData.DeathData.RevivingTargetEpoch == epoch)
			{
				InterruptReviveIfMedic(player);
			}
		}
		else if (sessionData.DeathData.DeathEpoch == epoch && sessionData.DeathData.InDeath && !sessionData.DeathData.HospitalTransitionStarted && (sessionData.DeathData.SelfReanimPending || sessionData.TimersData.SelfReanimTimer != null))
		{
			sessionData.DeathData.SelfReanimPending = false;
			StopSelfReanimTimer(sessionData);
			SendReviveProgress(player, 0, epoch, isSelf: true);
			sessionData.DeathData.HospitalChoiceMade = false;
			ResumeHospitalTimer(player);
			if (sessionData.DeathData.InDeath)
			{
				ReopenHospitalDialog(player);
			}
		}
	}

	private static int GetHospitalTimerRemainingMs(SessionData sessionData)
	{
		if (sessionData == null)
		{
			return 0;
		}
		if (sessionData.DeathData.DeathTimerEndsAt <= DateTime.MinValue.AddSeconds(1.0))
		{
			return 0;
		}
		int num = (int)(sessionData.DeathData.DeathTimerEndsAt - DateTime.UtcNow).TotalMilliseconds;
		if (num <= 0)
		{
			return 0;
		}
		return num;
	}

	private static void SendDeathTimer(ExtPlayer player, int remainingMs)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData != null)
		{
			long num = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
			long value = ((remainingMs > 0 && sessionData.DeathData.DeathTimerEndsAt > DateTime.MinValue.AddSeconds(1.0)) ? new DateTimeOffset(sessionData.DeathData.DeathTimerEndsAt).ToUnixTimeMilliseconds() : num);
			ClientEvents.DeathTimer(player, remainingMs, num, value, sessionData.DeathData.DeathEpoch);
			DeathScreenService.Timer(player);
		}
	}

	public static void StopHospitalTimer(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player?.GetSessionData();
			if (sessionData != null)
			{
				sessionData.DeathData.HospitalTimerRevision++;
				if (sessionData.TimersData.DeathTimer != null)
				{
					Timers.Stop(sessionData.TimersData.DeathTimer);
					sessionData.TimersData.DeathTimer = null;
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("StopHospitalTimer Exception: " + ex.ToString());
		}
	}

	private static void StopSelfReanimTimer(SessionData sessionData)
	{
		if (sessionData?.TimersData != null)
		{
			sessionData.DeathData.SelfReanimRevision++;
			if (sessionData.TimersData.SelfReanimTimer != null)
			{
				Timers.Stop(sessionData.TimersData.SelfReanimTimer);
				sessionData.TimersData.SelfReanimTimer = null;
			}
		}
	}

	private static void OnHospitalTimerExpired(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null && player.IsCharacterData() && (sessionData.DeathData.IsDying || sessionData.DeathData.InDeath) && !sessionData.DeathData.HospitalTransitionStarted)
			{
				BeginHospitalTransition(player);
			}
		}
		catch (Exception ex)
		{
			Log.Write("OnHospitalTimerExpired Exception: " + ex.ToString());
		}
	}

	private static void BeginHospitalTransition(ExtPlayer player, bool finished = false)
	{
		SessionData sessionData = player.GetSessionData();
		CharacterData characterData = player.GetCharacterData();
		if (sessionData == null || characterData == null || (!sessionData.DeathData.IsDying && !sessionData.DeathData.InDeath) || sessionData.DeathData.HospitalTransitionStarted || (sessionData.DeathData.ReviveEpoch == sessionData.DeathData.DeathEpoch && sessionData.DeathData.ReviveEpoch > 0))
		{
			return;
		}
		int transitionPlayerId = player.Value;
		int transitionGeneration = sessionData.SessionGeneration;
		int transitionUuid = characterData.UUID;
		int transitionEpoch = sessionData.DeathData.DeathEpoch;
		sessionData.DeathData.HospitalTransitionStarted = true;
		MedicalItemService.ClearEffects(player);
		sessionData.DeathData.HospitalChoiceMade = true;
		sessionData.DeathData.IsDying = true;
		sessionData.DeathData.InDeath = true;
		sessionData.DeathData.SelfReanimPending = false;
		if (finished)
		{
			sessionData.DeathData.RespawnId = "hospital";
			sessionData.DeathData.NokHp = 0;
			player.SetSharedData("NokHp", 0);
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Вас добили", 3000);
		}
		ClearRevivingMedic(player, sessionData);
		StopSelfReanimTimer(sessionData);
		SendReviveProgress(player, 0, transitionEpoch, isSelf: true);
		StopHospitalTimer(player);
		int transitionRevision = sessionData.DeathData.HospitalTimerRevision;
		SendDeathTimer(player, 0);
		ClientEvents.client_death_hospitalTransition(player, transitionEpoch);
		Timers.StartOnce(1000, () =>
		{
			if (Trigger.TryGetPlayerGeneration(transitionPlayerId, transitionGeneration, out ExtPlayer player2) && player2.GetUUID() == transitionUuid && player2.GetSessionData() == sessionData && sessionData.DeathData.DeathEpoch == transitionEpoch && sessionData.DeathData.HospitalTimerRevision == transitionRevision && sessionData.DeathData.HospitalTransitionStarted && sessionData.DeathData.InDeath)
			{
				ReviveFunc(player2);
			}
		}, isnapitask: true, "BeginHospitalTransition", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Ems.cs", 627);
	}

	public static bool CanExtendDeathTimer(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData != null && sessionData.InAirsoftLobby < 0 && sessionData.DeathData.InDeath && !sessionData.DeathData.HospitalTransitionStarted && !sessionData.DeathData.TimerExtended && !sessionData.DeathData.SelfReanimPending && !sessionData.DeathData.IsReviving)
		{
			return GetHospitalTimerRemainingMs(sessionData) >= 5000;
		}
		return false;
	}

	public static void TryExtendDeathTimer(ExtPlayer player, int epoch)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData != null && sessionData.DeathData.DeathEpoch == epoch)
		{
			if (CanExtendDeathTimer(player))
			{
				int hospitalTimerRemainingMs = GetHospitalTimerRemainingMs(sessionData);
				sessionData.DeathData.TimerExtended = true;
				StartHospitalTimer(player, hospitalTimerRemainingMs + 120000);
			}
			DeathScreenService.Timer(player);
		}
	}

	public static void StartHospitalTimer(ExtPlayer player, int reviveTimerMS)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || !player.IsCharacterData() || (!sessionData.DeathData.IsDying && !sessionData.DeathData.InDeath) || sessionData.DeathData.HospitalTransitionStarted)
			{
				return;
			}
			if (reviveTimerMS < 1)
			{
				reviveTimerMS = 60000;
			}
			StopHospitalTimer(player);
			sessionData.DeathData.DeathTimerEndsAt = DateTime.UtcNow.AddMilliseconds(reviveTimerMS);
			int timerPlayerId = player.Value;
			int timerGeneration = sessionData.SessionGeneration;
			int timerUuid = player.GetUUID();
			int timerEpoch = sessionData.DeathData.DeathEpoch;
			int timerRevision = sessionData.DeathData.HospitalTimerRevision;
			sessionData.TimersData.DeathTimer = Timers.StartOnce(reviveTimerMS, () =>
			{
				if (Trigger.TryGetPlayerGeneration(timerPlayerId, timerGeneration, out ExtPlayer player2))
				{
					SessionData sessionData2 = player2.GetSessionData();
					if (sessionData2 != null && player2.GetUUID() == timerUuid && sessionData2 == sessionData && sessionData2.DeathData.DeathEpoch == timerEpoch && sessionData2.DeathData.HospitalTimerRevision == timerRevision)
					{
						OnHospitalTimerExpired(player2);
					}
				}
			}, isnapitask: true, "StartHospitalTimer", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Ems.cs", 676);
			SendDeathTimer(player, reviveTimerMS);
		}
		catch (Exception ex)
		{
			Log.Write("StartHospitalTimer Exception: " + ex.ToString());
		}
	}

	public static void ResumeHospitalTimer(ExtPlayer player, int fallbackMs = 60000)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null && player.IsCharacterData() && sessionData.InAirsoftLobby < 0 && (sessionData.DeathData.IsDying || sessionData.DeathData.InDeath) && !sessionData.DeathData.HospitalTransitionStarted && sessionData.TimersData.DeathTimer == null)
			{
				int hospitalTimerRemainingMs = GetHospitalTimerRemainingMs(sessionData);
				if (hospitalTimerRemainingMs > 0)
				{
					StartHospitalTimer(player, hospitalTimerRemainingMs);
				}
				else if (sessionData.DeathData.DeathTimerEndsAt == DateTime.MinValue && fallbackMs > 0)
				{
					StartHospitalTimer(player, fallbackMs);
				}
				else
				{
					OnHospitalTimerExpired(player);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("ResumeHospitalTimer Exception: " + ex.ToString());
		}
	}

	internal static void ReopenHospitalDialog(ExtPlayer player)
	{
		SessionData? sessionData = player.GetSessionData();
		if (sessionData == null || !sessionData.DeathData.HospitalTransitionStarted)
		{
			ClientEvents.openHospitalDialog(player, null, null, null, null, player.GetSessionData()?.DeathData.DeathEpoch);
			string text = player.GetSessionData()?.DeathData.KillerCard;
			if (text != null && text.Length > 0)
			{
				ClientEvents.client_deathScreen_state(player, text);
			}
		}
	}

	[ServerEvent(Event.PlayerDeath)]
	public void OnPlayerDeathHandler(ExtPlayer player, ExtPlayer? entityKiller, uint weapon)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			InterruptReviveIfMedic(player);
			if (sessionData.DeathData.ReviveEpoch == sessionData.DeathData.DeathEpoch && sessionData.DeathData.ReviveEpoch > 0)
			{
				return;
			}
			if (sessionData.DeathData.InDeath)
			{
				if (sessionData.TimersData.DeathTimer == null && sessionData.InAirsoftLobby < 0)
				{
					ResumeHospitalTimer(player);
				}
				return;
			}
			if (sessionData.DeathData.IsDying && sessionData.InAirsoftLobby < 0)
			{
				if (sessionData.TimersData.DeathTimer == null)
				{
					ResumeHospitalTimer(player);
				}
				return;
			}
			sessionData.PositionCaptureOrBizwar = null;
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			if (characterData.DemorganTime >= 1)
			{
				NeptuneEvo.Core.Demorgan.Repository.InstantRespawn(player);
				return;
			}
			if (sessionData.InAirsoftLobby >= 0)
			{
				sessionData.DeathData.IsDying = true;
			}
			AdminVanish.ForceExitIfVanish(player);
			if (player == entityKiller)
			{
				entityKiller = null;
			}
			bool isHeadshot = false;
			if (sessionData.KilledData.Killed != null && sessionData.KilledData.Time >= DateTime.Now)
			{
				entityKiller = sessionData.KilledData.Killed;
				weapon = sessionData.KilledData.Weapon;
				isHeadshot = sessionData.KilledData.IsHeadshot;
				sessionData.KilledData.Killed = null;
				sessionData.KilledData.Weapon = 0u;
				sessionData.KilledData.IsHeadshot = false;
				if (player == entityKiller)
				{
					entityKiller = null;
				}
			}
			if (sessionData.InTanksLobby > -1)
			{
				TankRoyale.DeathCheck(player);
				return;
			}
			if (sessionData.InAirsoftLobby >= 0)
			{
				try
				{
					Airsoft.DeathCheck(player, entityKiller, weapon, isHeadshot);
					return;
				}
				catch (Exception ex)
				{
					Log.Write("Events.Airsoft.DeathCheck Exception: " + ex.ToString());
					return;
				}
			}
			if (Airsoft.ShouldSuppressWorldDeath(player))
			{
				if (sessionData.DeathData.InDeath || sessionData.DeathData.IsDying)
				{
					Airsoft.ForceAirsoftClientRevive(player);
					return;
				}
				Airsoft.ClearSuppressWorldDeath(player);
			}
			if (EventSys.AdminEvent.EventState != 0 && EventSys.ExitFromMP(player))
			{
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MPfail), 7000);
				return;
			}
			if (CarRoom.OnExitTestDrive(player, isDeath: true))
			{
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.TestDriveExpired), 5000);
				return;
			}
			Admin.onPlayerDeathHandler(player, entityKiller, weapon, player.Position, isHeadshot);
			CctvSabotageService.OnPlayerDeath(player, entityKiller);
			GangHitman.OnPlayerDeath(player, entityKiller);
			if (Attachments.HasAttachment(player, Attachments.AttachmentsName.Binoculars))
			{
				ClientEvents.binoculars_stop(player);
				Attachments.RemoveAttachment(player, Attachments.AttachmentsName.Binoculars);
			}
			ClientEvents.deleteWaypoint(player);
			bool flag = NeptuneEvo.Events.AirDrop.Repository.AirDropEventStatus > 0 && (player.GetSessionData()?.IsInAirDropZone ?? false);
			try
			{
				if (flag)
				{
					NeptuneEvo.Events.AirDrop.Repository.AirDropDeathHandler(player, entityKiller);
				}
			}
			catch (Exception ex2)
			{
				Log.Write("onPlayerDeathHandler - AirDropTeamsInfoUpdate Exception: " + ex2.ToString());
			}
			CharacterData characterData2 = ((entityKiller != null) ? entityKiller.GetCharacterData() : null);
			SessionData sessionData2 = ((entityKiller != null) ? entityKiller.GetSessionData() : null);
			try
			{
				if (!flag && entityKiller != null && characterData2 != null && sessionData2 != null && !VoiceRadioService.IsGov(entityKiller.GetFractionId()) && player != entityKiller && (!entityKiller.HasSharedData("IS_MASK") || !Main.GetSharedData(entityKiller, "IS_MASK", defaultValue: false)) && sessionData2.InAirsoftLobby == -1 && sessionData2.InTanksLobby == -1 && !sessionData2.WarData.IsWarZone)
				{
					int level = 1;
					if (characterData2.WantedLVL != null)
					{
						level = Math.Min(characterData2.WantedLVL.Level + 1, 5);
					}
					WantedLevel wantedlevel = new WantedLevel(level, LangFunc.GetText(LangType.Ru, DataName.Police), DateTime.Now, LangFunc.GetText(LangType.Ru, DataName.Murder));
					Police.setPlayerWantedLevel(entityKiller, wantedlevel);
				}
			}
			catch (Exception ex3)
			{
				Log.Write("onPlayerDeathHandler - setPlayerWantedLevel Exception: " + ex3.ToString());
			}
			NeptuneEvo.Chars.Repository.Event_PlayerDeath(player);
			if (NeptuneEvo.World.War.Repository.OnPlayerDeath(player, entityKiller, weapon))
			{
				return;
			}
			FractionCommands.onPlayerDeathHandler(player, entityKiller, weapon);
			SafeMain.OnPlayerDeathHandler(player, entityKiller, weapon);
			Army.Event_PlayerDeath(player, entityKiller, weapon);
			Police.Event_PlayerDeath(player, entityKiller, weapon);
			HouseManager.Event_OnPlayerDeath(player, entityKiller, weapon);
			EventSys.Event_PlayerDeath(player, entityKiller, weapon);
			characterData.IsAlive = false;
			TclSessionStats.RegisterDeath(player, entityKiller);
			ClientEvents.UpdateTime(player);
			if (characterData.DemorganTime >= 1 || characterData.ArrestTime >= 1)
			{
				sessionData.DeathData.IsDying = true;
				ReviveFunc(player);
			}
			else
			{
				if (sessionData.InAirsoftLobby >= 0 || sessionData.DeathData.InDeath)
				{
					return;
				}
				DeathConfirm(player, entityKiller, weapon);
				sessionData.DeathData.InDeath = true;
				player.SetSharedData("IsDying", true);
				player.SetSharedData("InDeath", true);
				if (entityKiller != null && entityKiller.IsCharacterData() && entityKiller != player)
				{
					string name = entityKiller.Name;
					int uUID = entityKiller.GetUUID();
					if (!weaponHashToString.TryGetValue(weapon, out string value) || string.IsNullOrEmpty(value))
					{
						value = "Unknown";
					}
					float value2 = entityKiller.Position.DistanceTo(player.Position);
					ClientEvents.openHospitalDialog(player, name, uUID, value, value2, sessionData.DeathData.DeathEpoch);
				}
				else
				{
					ReopenHospitalDialog(player);
				}
			}
		}
		catch (Exception ex4)
		{
			Log.Write("onPlayerDeathHandler Exception: " + ex4.ToString());
		}
	}

	[CustomEvent("server:OnHospitalDialogCallback")]
	public static void OnHospitalDialogCallback(ExtPlayer player, int state, int epoch)
	{
		if (!InboundArgs.server_OnHospitalDialogCallbackArgs.TryParse(new object[2] { state, epoch }, out var dto, out var _))
		{
			ReopenHospitalDialog(player);
			return;
		}
		state = dto.A0;
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || epoch != sessionData.DeathData.DeathEpoch || sessionData.DeathData.HospitalTransitionStarted || !player.IsCharacterData())
			{
				return;
			}
			if (!sessionData.DeathData.IsDying && !sessionData.DeathData.InDeath)
			{
				if (player.Health <= 0)
				{
					DeathConfirm(player);
					ReopenHospitalDialog(player);
				}
				else
				{
					ClientEvents.client_death_revive(player, sessionData.DeathData.DeathEpoch);
				}
				return;
			}
			if (!sessionData.DeathData.IsDying)
			{
				sessionData.DeathData.IsDying = true;
			}
			if (!sessionData.DeathData.InDeath)
			{
				sessionData.DeathData.InDeath = true;
			}
			if (sessionData.DeathData.HospitalChoiceMade)
			{
				int hospitalTimerRemainingMs = GetHospitalTimerRemainingMs(sessionData);
				SendDeathTimer(player, (hospitalTimerRemainingMs <= 0) ? 1 : hospitalTimerRemainingMs);
				return;
			}
			switch (state)
			{
			case 1:
			{
				string text = OnCallEms(player, death: true);
				if (text != LangFunc.GetText(LangType.Ru, DataName.SuccessCallMedic))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, text, 3000);
					ResumeHospitalTimer(player);
					ReopenHospitalDialog(player);
				}
				else
				{
					sessionData.DeathData.HospitalChoiceMade = true;
					StopHospitalTimer(player);
					StartHospitalTimer(player, 600000 + (sessionData.DeathData.TimerExtended ? 120000 : 0));
					NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(player, 911, LangFunc.GetText(LangType.Ru, DataName.SuccessCallMedic), ServerTime.NowMsk);
					Commands.RPChat("sb", player, LangFunc.GetText(LangType.Ru, DataName.BolnicaAdmNearVrach));
				}
				break;
			}
			case 2:
				sessionData.DeathData.HospitalChoiceMade = true;
				StopHospitalTimer(player);
				StartHospitalTimer(player, 60000 + (sessionData.DeathData.TimerExtended ? 120000 : 0) + ((sessionData.DeathData.RespawnId != "hospital") ? 120000 : 0));
				Commands.RPChat("sb", player, LangFunc.GetText(LangType.Ru, DataName.BolnicaAdmNear));
				break;
			case 3:
			{
				if (!TryBeginSelfReanimation(player, ItemId.self_reanimation, out string _))
				{
					ResumeHospitalTimer(player);
					ReopenHospitalDialog(player);
				}
				else
				{
					sessionData.DeathData.HospitalChoiceMade = true;
				}
				break;
			}
			default:
				ReopenHospitalDialog(player);
				break;
			}
		}
		catch (Exception ex)
		{
			Log.Write("OnHospitalDialogCallback Exception: " + ex.ToString());
		}
	}

	private static bool TryBeginSelfReanimation(ExtPlayer player, ItemId itemId, out string? failReason)
	{
		failReason = null;
		if (!MedicalItemService.IsSelfReanimation(itemId))
		{
			return false;
		}
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			return false;
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return false;
		}
		if ((!sessionData.DeathData.IsDying && !sessionData.DeathData.InDeath) || sessionData.DeathData.NokHp <= 0 || sessionData.DeathData.HospitalTransitionStarted || sessionData.DeathData.IsReviving || sessionData.DeathData.SelfReanimPending || sessionData.MedicalUsePending || sessionData.ConsumableUsePending || sessionData.TimersData.SelfReanimTimer != null || sessionData.CuffedData.Cuffed || player.IsInVehicle)
		{
			return false;
		}
		if (sessionData.LastSelfReanimationTime.HasValue)
		{
			TimeSpan timeSpan = DateTime.Now - sessionData.LastSelfReanimationTime.Value;
			if (timeSpan.TotalMinutes < 10.0)
			{
				TimeSpan timeSpan2 = TimeSpan.FromMinutes(10.0) - timeSpan;
				failReason = $"cooldown:{timeSpan2:mm\\:ss}";
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"Вы можете использовать самореанимацию только раз в 10 минут. Осталось: {timeSpan2:mm\\:ss}", 3000);
				return false;
			}
		}
		if (MedicalBagService.TryResolveOwnedMedicalItem(player, ItemId.ImprovedSelfReanimation, out ItemStruct _, out string dataId, out string location))
		{
			itemId = ItemId.ImprovedSelfReanimation;
		}
		MedicalBagService.TryResolveOwnedMedicalItem(player, itemId, out ItemStruct item2, out location, out dataId);
		if (item2 != null && item2.Item != null && item2.Item.Count >= 1 && item2.Item.SqlId > 0 && !item2.Item.Locked)
		{
			ItemsTrade? itemsTrade = sessionData.ItemsTrade;
			if (itemsTrade == null || !itemsTrade.IsSqlReserved(item2.Item.SqlId))
			{
				int capturedEpoch = sessionData.DeathData.DeathEpoch;
				int selfPlayerId = player.Value;
				int selfGeneration = sessionData.SessionGeneration;
				int selfUuid = characterData.UUID;
				int itemSqlId = item2.Item.SqlId;
				string itemLocation = item2.Location;
				short itemIndex = (short)item2.Index;
				int selfReanimDelayMs = MedicalItemService.GetSelfReviveDelayMs(itemId);
				int selfReanimHealth = MedicalItemService.GetSelfReviveHealth(itemId);
				string operationKey = $"ems:selfrevive:{selfUuid}:{Guid.NewGuid():N}";
				int selfRevision = ++sessionData.DeathData.SelfReanimRevision;
				sessionData.DeathData.SelfReanimPending = true;
				if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
				{
					try
					{
						_ = 3;
						try
						{
							using (SqlExecutionScope.Enter(ct))
							{
								if (!(await Main.RunOnMainAsync(() => Trigger.TryGetPlayerGeneration(selfPlayerId, selfGeneration, out ExtPlayer player2) && player2.GetUUID() == selfUuid && player2.GetSessionData() == sessionData && sessionData.DeathData.DeathEpoch == capturedEpoch && sessionData.DeathData.SelfReanimRevision == selfRevision && sessionData.DeathData.SelfReanimPending && sessionData.DeathData.InDeath && sessionData.DeathData.NokHp > 0 && !sessionData.DeathData.HospitalTransitionStarted && !sessionData.CuffedData.Cuffed && !player2.IsInVehicle, "TryBeginSelfReanimation", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Ems.cs", 1100).ConfigureAwait(continueOnCapturedContext: false)))
								{
									goto end_IL_0070;
								}
								InventoryDomainService.ExecuteResult result = await InventoryDomainService.ExecuteAsync(operationKey, "self_revive", selfUuid, InventoryWriteChannel.OrderedBagKeys($"char_{selfUuid}"), async (MySqlConnection connection, MySqlTransaction tx) =>
								{
									if (!(await Main.RunOnMainAsync(() =>
									{
										if (!Trigger.TryGetPlayerGeneration(selfPlayerId, selfGeneration, out ExtPlayer player2) || player2.GetUUID() != selfUuid || player2.GetSessionData() != sessionData || sessionData.DeathData.DeathEpoch != capturedEpoch || sessionData.DeathData.SelfReanimRevision != selfRevision || !sessionData.DeathData.SelfReanimPending || !sessionData.DeathData.InDeath || sessionData.DeathData.NokHp <= 0 || sessionData.DeathData.HospitalTransitionStarted || sessionData.CuffedData.Cuffed || player2.IsInVehicle)
										{
											return false;
										}
										InventoryItemData itemData = NeptuneEvo.Chars.Repository.GetItemData(player2, itemLocation, itemIndex);
										return itemData.SqlId == itemSqlId && !itemData.Locked && !(sessionData.ItemsTrade?.IsSqlReserved(itemSqlId) ?? false);
									}, "TryBeginSelfReanimation", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Ems.cs", 1112).ConfigureAwait(continueOnCapturedContext: false)))
									{
										return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:cancelled");
									}
									if (!(await ItemLedger.LoadSlotsForUpdateAsync(connection, tx, $"char_{selfUuid}", itemLocation).ConfigureAwait(continueOnCapturedContext: false)).Exists((ItemLedger.SlotSnap row) => !row.RamOnly && row.SlotId == itemIndex && row.AutoId == itemSqlId && row.ItemId == (short)itemId && row.Count >= 1))
									{
										return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:stale_slot");
									}
									ItemLedger.LedgerResult ledgerResult = await ItemLedger.ConsumeFromSlotAsync(connection, tx, $"char_{selfUuid}", itemLocation, itemIndex, 1).ConfigureAwait(continueOnCapturedContext: false);
									return (Snaps: ledgerResult.Snaps, ResultJson: ledgerResult.Ok ? null : "fail:stale_slot");
								}, null, recordOperation: true, projectViaOutbox: true).ConfigureAwait(continueOnCapturedContext: false);
								if (MedicalItemService.IsCommitted(result))
								{
									await InventoryDomainService.ApplyLocalProjectionAsync(result.Snaps).ConfigureAwait(continueOnCapturedContext: false);
								}
								await Trigger.RunOnMainThreadAsync(() =>
								{
									if (Trigger.TryGetPlayerGeneration(selfPlayerId, selfGeneration, out ExtPlayer player2) && player2.GetUUID() == selfUuid && player2.GetSessionData() == sessionData && sessionData.DeathData.DeathEpoch == capturedEpoch && sessionData.DeathData.SelfReanimRevision == selfRevision && sessionData.DeathData.SelfReanimPending)
									{
										sessionData.DeathData.SelfReanimPending = false;
										NeptuneEvo.Chars.Repository.ResyncOpenInventoryUi(player2);
										if (!MedicalItemService.IsCommitted(result) || !sessionData.DeathData.InDeath || sessionData.DeathData.NokHp <= 0 || sessionData.DeathData.HospitalTransitionStarted || sessionData.CuffedData.Cuffed || player2.IsInVehicle)
										{
											sessionData.DeathData.HospitalChoiceMade = false;
											ResumeHospitalTimer(player2);
											if (sessionData.DeathData.InDeath)
											{
												ReopenHospitalDialog(player2);
											}
											Notify.Send(player2, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось начать самореанимацию", 3000);
										}
										else
										{
											sessionData.DeathData.HospitalChoiceMade = true;
											sessionData.LastSelfReanimationTime = DateTime.Now;
											Notify.Send(player2, NotifyType.Success, NotifyPosition.BottomCenter, "Вы начали самореанимацию", selfReanimDelayMs);
											SendReviveProgress(player2, selfReanimDelayMs, capturedEpoch, isSelf: true, operationKey);
											Commands.RPChat("sb", player2, "Начал самореанимацию");
											Main.OffAntiAnim(player2);
											Sounds.PlaySelfAndNearby(player2, "inventory/medkit");
											sessionData.TimersData.SelfReanimTimer = Timers.StartOnce(selfReanimDelayMs, () =>
											{
												if (Trigger.TryGetPlayerGeneration(selfPlayerId, selfGeneration, out ExtPlayer player3) && player3.GetUUID() == selfUuid && player3.GetSessionData() == sessionData && sessionData.DeathData.DeathEpoch == capturedEpoch && sessionData.DeathData.SelfReanimRevision == selfRevision)
												{
													sessionData.TimersData.SelfReanimTimer = null;
													if (sessionData.DeathData.InDeath && sessionData.DeathData.NokHp > 0 && !sessionData.DeathData.HospitalTransitionStarted)
													{
														if (sessionData.CuffedData.Cuffed || player3.IsInVehicle)
														{
															SendReviveProgress(player3, 0, capturedEpoch, isSelf: true);
															sessionData.DeathData.HospitalChoiceMade = false;
															ResumeHospitalTimer(player3);
															if (sessionData.DeathData.InDeath)
															{
																ReopenHospitalDialog(player3);
															}
														}
														else
														{
															Main.OffAntiAnim(player3);
															ReviveFunc(player3, reviveonplace: true, selfReanimHealth);
															SignoraRewardService.RecordSuccess(selfPlayerId, selfGeneration, selfUuid, capturedEpoch, characterData, sessionData, operationKey);
														}
													}
												}
											}, isnapitask: true, "TryBeginSelfReanimation", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Ems.cs", 1159);
										}
									}
								}, "TryBeginSelfReanimation", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Ems.cs", 1135).ConfigureAwait(continueOnCapturedContext: false);
								goto end_IL_0028;
								end_IL_0070:;
							}
						}
						catch (Exception arg)
						{
							Log.Write($"SelfReanimation Exception: {arg}");
							goto end_IL_0028;
						}
						end_IL_0028:;
					}
					finally
					{
						await Trigger.RunOnMainThreadAsync(() =>
						{
							if (Trigger.TryGetPlayerGeneration(selfPlayerId, selfGeneration, out ExtPlayer player2) && player2.GetUUID() == selfUuid && player2.GetSessionData() == sessionData && sessionData.DeathData.DeathEpoch == capturedEpoch && sessionData.DeathData.SelfReanimRevision == selfRevision && sessionData.DeathData.SelfReanimPending)
							{
								sessionData.DeathData.SelfReanimPending = false;
								sessionData.DeathData.HospitalChoiceMade = false;
								ResumeHospitalTimer(player2);
								if (sessionData.DeathData.InDeath)
								{
									ReopenHospitalDialog(player2);
								}
							}
						}, "TryBeginSelfReanimation", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Ems.cs", 1188).ConfigureAwait(continueOnCapturedContext: false);
					}
				}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "TryBeginSelfReanimation", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Ems.cs", 1095) != TaskQueueAdmitResult.Accepted)
				{
					sessionData.DeathData.SelfReanimPending = false;
					failReason = "queue_busy";
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
					return false;
				}
				return true;
			}
		}
		failReason = "no_item";
		Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У вас нет набора самореанимации", 3000);
		return false;
	}

	public static void Player_Self_Reanimation(ExtPlayer player, ItemId itemId)
	{
		TryBeginSelfReanimation(player, itemId, out string _);
	}

	private static void EnsureDeathTimerRunning(ExtPlayer player, int reviveTimerMS = 60000)
	{
		ResumeHospitalTimer(player, reviveTimerMS);
	}

	public static void DeathConfirm(ExtPlayer player, ExtPlayer? killer = null, uint weapon = 0u)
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
			if (sessionData.InAirsoftLobby >= 0)
			{
				ExtPlayer killed = sessionData.KilledData.Killed;
				uint weapon2 = sessionData.KilledData.Weapon;
				bool isHeadshot = sessionData.KilledData.IsHeadshot;
				sessionData.KilledData.Killed = null;
				sessionData.KilledData.Weapon = 0u;
				sessionData.KilledData.IsHeadshot = false;
				sessionData.DeathData.IsDying = true;
				Airsoft.ClearDownedState(player);
				Airsoft.DeathCheck(player, killed, weapon2, isHeadshot);
				return;
			}
			if (Airsoft.ShouldSuppressWorldDeath(player))
			{
				if (sessionData.DeathData.InDeath || sessionData.DeathData.IsDying)
				{
					Airsoft.ForceAirsoftClientRevive(player);
					return;
				}
				Airsoft.ClearSuppressWorldDeath(player);
			}
			if (sessionData.DeathData.InDeath)
			{
				ResumeHospitalTimer(player);
				return;
			}
			InterruptReviveIfMedic(player);
			ClearRevivingMedic(player, sessionData);
			if (player.IsInVehicle)
			{
				player.WarpOutOfVehicle();
			}
			sessionData.DeathData.IsDying = true;
			sessionData.DeathData.IsReviving = false;
			sessionData.DeathData.HospitalTransitionStarted = false;
			sessionData.DeathData.SelfReanimPending = false;
			sessionData.DeathData.InDeath = true;
			sessionData.DeathData.HospitalChoiceMade = false;
			sessionData.DeathData.ReviveEpoch = 0;
			sessionData.DeathData.DeathEpoch++;
			sessionData.DeathData.DeathStartedAt = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
			sessionData.DeathData.TimerExtended = false;
			sessionData.DeathData.RespawnId = "hospital";
			sessionData.DeathData.KillerCard = "";
			MaterialCarryService.Clear(player);
			CraftToolService.TryFinishCargoLock(player, success: false);
			sessionData.DeathData.NokHp = 100;
			sessionData.DeathData.NokReadyAt = DateTime.MinValue;
			characterData.IsAlive = false;
			characterData.CurPosition = (characterData.Gender ? emsCheckpoints[1] : emsCheckpoints[2]);
			NeptuneEvo.Players.Phone.Call.Repository.OnPut(player);
			if (sessionData.TimedUseAnimCancel != null)
			{
				Trigger.CancelTimedUseAnimation(player);
			}
			StopSelfReanimTimer(sessionData);
			StopHospitalTimer(player);
			player.SetSharedData("DeathEpoch", sessionData.DeathData.DeathEpoch);
			player.SetSharedData("IsDying", true);
			player.SetSharedData("InDeath", true);
			player.SetSharedData("NokHp", 100);
			StartHospitalTimer(player, 60000);
			ClientEvents.client_death_downed(player, sessionData.DeathData.DeathEpoch);
			ClientEvents.freeze(player, false);
			ClientEvents.blockMove(player, false);
			ReopenHospitalDialog(player);
			if (killer == null && sessionData.KilledData.Time >= DateTime.Now)
			{
				killer = sessionData.KilledData.Killed;
				weapon = sessionData.KilledData.Weapon;
			}
			if (killer == null)
			{
				DeathDamageEntry deathDamageEntry = sessionData.DeathData.RecentDamage.LastOrDefault((DeathDamageEntry hit) => (DateTime.UtcNow - hit.At).TotalSeconds <= 2.0);
				if (deathDamageEntry != null)
				{
					killer = Main.GetPlayerByUUID(deathDamageEntry.StaticId);
					weapon = (uint)WeaponRepository.GetHash(((ItemId)deathDamageEntry.WeaponId/*cast due to constrained. prefix*/).ToString());
				}
			}
			DeathScreenService.Capture(player, killer, weapon);
			int downedPlayerId = player.Value;
			int downedGen = player.SessionData?.SessionGeneration ?? 0;
			bool downedRequireGen = player.SessionData != null;
			int downedEpoch = sessionData.DeathData.DeathEpoch;
			int downedUuid = characterData.UUID;
			Trigger.SetMainTask(() =>
			{
				if (Trigger.TryResolvePlayer(downedPlayerId, downedGen, downedRequireGen, out ExtPlayer player2))
				{
					SessionData sessionData2 = player2.GetSessionData();
					if (sessionData2 != null && player2.GetUUID() == downedUuid && sessionData2.DeathData.DeathEpoch == downedEpoch && sessionData2.DeathData.InDeath && !sessionData2.DeathData.HospitalTransitionStarted)
					{
						if (sessionData2.SpankResistData.Time > 0)
						{
							string spankResistTimer = sessionData2.TimersData.SpankResistTimer;
							if (spankResistTimer != null)
							{
								Timers.Stop(spankResistTimer);
							}
							sessionData2.SpankResistData.Time = 0;
							ClientEvents.client_removeEffect_Hud(player2, "spank");
						}
						if (sessionData2.AlkoResistData.Time > 0)
						{
							string alkoResistTimer = sessionData2.TimersData.AlkoResistTimer;
							if (alkoResistTimer != null)
							{
								Timers.Stop(alkoResistTimer);
							}
							sessionData2.AlkoResistData.Time = 0;
							ClientEvents.client_removeEffect_Hud(player2, "alko");
						}
						DrugAddictionService.OnPlayerDeath(player2);
					}
				}
			}, "DeathConfirm", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Ems.cs", 1319);
		}
		catch (Exception ex)
		{
			Log.Write("DeathConfirm Exception: " + ex.ToString());
		}
	}

	[CustomEvent("client:ensureDeathPopup")]
	public static void ClientEnsureDeathPopup(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || !player.IsCharacterData() || sessionData.InAirsoftLobby >= 0)
			{
				return;
			}
			if (sessionData.DeathData.InDeath || sessionData.DeathData.IsDying)
			{
				if (!sessionData.DeathData.HospitalChoiceMade)
				{
					ReopenHospitalDialog(player);
				}
				ResumeHospitalTimer(player);
			}
			else if (player.Health <= 0)
			{
				DeathConfirm(player);
			}
		}
		catch (Exception ex)
		{
			Log.Write("ClientEnsureDeathPopup Exception: " + ex.ToString());
		}
	}

	[CustomEvent("client:dobiv")]
	public static void ClientDobiv(ExtPlayer player)
	{
		try
		{
			if (player.GetCharacterData() == null)
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null && (sessionData.DeathData.IsDying || sessionData.DeathData.InDeath) && !sessionData.DeathData.HospitalTransitionStarted)
			{
				int hospitalTimerRemainingMs = GetHospitalTimerRemainingMs(sessionData);
				if (hospitalTimerRemainingMs > 0)
				{
					SendDeathTimer(player, hospitalTimerRemainingMs);
				}
				else if (sessionData.DeathData.DeathTimerEndsAt != DateTime.MinValue)
				{
					OnHospitalTimerExpired(player);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("ClientDobiv Exception: " + ex.ToString());
		}
	}

	public static void FinishToHospital(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null && (sessionData.DeathData.IsDying || sessionData.DeathData.InDeath))
			{
				BeginHospitalTransition(player, finished: true);
			}
		}
		catch (Exception ex)
		{
			Log.Write("FinishToHospital Exception: " + ex.ToString());
		}
	}

	[CustomEvent("ReviveFuncEvent")]
	public static void ReviveFuncEvent(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null && sessionData.DeathData.IsDying)
			{
				CharacterData characterData = player.GetCharacterData();
				if (characterData != null && characterData.AdminLVL >= 1)
				{
					ReviveFunc(player, reviveonplace: true);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("ReviveFuncEvent Exception: " + ex.ToString());
		}
	}

	public static void ReviveFunc(ExtPlayer player, bool reviveonplace = false, int? healthOverride = null)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || (!sessionData.DeathData.IsDying && !sessionData.DeathData.InDeath) || (reviveonplace && (sessionData.DeathData.NokHp <= 0 || sessionData.DeathData.HospitalTransitionStarted)) || (sessionData.DeathData.ReviveEpoch == sessionData.DeathData.DeathEpoch && sessionData.DeathData.ReviveEpoch > 0) || (!reviveonplace && sessionData.DeathData.IsReviving))
			{
				return;
			}
			int capturedEpoch = sessionData.DeathData.DeathEpoch;
			sessionData.DeathData.ReviveEpoch = capturedEpoch;
			sessionData.DeathData.SelfReanimPending = false;
			ClearRevivingMedic(player, sessionData);
			StopSelfReanimTimer(sessionData);
			SendReviveProgress(player, 0, capturedEpoch, isSelf: true);
			if (!reviveonplace)
			{
				MedicalItemService.ClearEffects(player);
				NeptuneEvo.Fractions.SupplyCombat.Repository.OnHospitalDeath(player);
			}
			StopHospitalTimer(player);
			int fractionId = player.GetFractionId();
			if (!reviveonplace && characterData.DemorganTime < 1 && characterData.ArrestTime < 1 && fractionId != 14 && fractionId != 18 && fractionId != 9 && TclFamilyAccess.TryBanOnDeath(player))
			{
				sessionData.DeathData.HospitalTransitionStarted = true;
				return;
			}
			sessionData.DeathData.HospitalTransitionStarted = true;
			Blip emsBlip = null;
			CharacterData characterData2 = player.GetCharacterData();
			if (characterData2 != null)
			{
				lock (EmsCallsLock)
				{
					if (EMSCalls.TryGetValue(characterData2.UUID, out EmsCallMark value))
					{
						EMSCalls.Remove(characterData2.UUID);
						emsBlip = value.Blip;
					}
				}
			}
			uint newDimension = UpdateData.GetPlayerDimension(player);
			Vector3 vector;
			if (!reviveonplace)
			{
				newDimension = 0u;
				Vector3 position;
				if (characterData.ArrestTime >= 1)
				{
					if (characterData.ArrestType == 1)
					{
						vector = Sheriff.GetPrisonPosition(characterData.UUID);
					}
					else
					{
						vector = ((characterData.ArrestType != 2) ? Police.GetPrisonPosition(characterData.UUID) : Sheriff.GetPrisonPosition(characterData.UUID));
					}
				}
				else if (DeathSpawnService.TryResolve(player, out position))
				{
					vector = position;
				}
				else
				{
					vector = (characterData.Gender ? emsCheckpoints[1] : emsCheckpoints[2]);
				}
				characterData.InCasino = false;
				characterData.InsideGarageID = -1;
				characterData.InsideOrganizationID = -1;
				characterData.InsideHouseID = -1;
				if (sessionData.CuffedData.Cuffed)
				{
					FractionCommands.unCuffPlayer(player, withanim: false);
					sessionData.CuffedData.CuffedByCop = false;
					sessionData.CuffedData.CuffedByMafia = false;
				}
			}
			else
			{
				vector = player.Position;
			}
			characterData.CurPosition = vector;
			bool flag = reviveonplace;
			int health;
			if (reviveonplace && healthOverride.HasValue)
			{
				health = Math.Clamp(healthOverride.Value, 1, 100);
			}
			else
			{
				health = ((characterData.DemorganTime <= 0) ? NeptuneEvo.Premium.Repository.GetBenefits(player).EmsSpawnHp : 3);
			}
			int inAirsoftLobby = sessionData.InAirsoftLobby;
			int reviveAnimPlayerId = player.Value;
			int reviveAnimGeneration = sessionData.SessionGeneration;
			Main.OffAntiAnim(player);
			if (player.IsInVehicle)
			{
				player.WarpOutOfVehicle();
			}
			if (inAirsoftLobby >= 0 && sessionData.InAirsoftLobby < 0)
			{
				Trigger.StopAnimation(player);
				AnticheatTac.SetPlayerHealth(player, health);
				Main.OffAntiAnim(player);
			}
			else if (flag)
			{
				TeleportDetectMonitor.SpawnPlayerAtWithDimensionAndVoiceReset(player, vector, newDimension, instancedFullVoiceAndRadioReset: false);
				if (!flag && characterData.ArrestTime >= 1 && (characterData.ArrestType == 1 || characterData.ArrestType == 2))
				{
					player.Rotation = Sheriff.GetPrisonRotation(characterData.UUID);
				}
				else if (!flag && characterData.ArrestTime < 1 && player.GetFractionId() == 18)
				{
					player.Rotation = SheriffLocations.Spawn.Rotation;
				}
				CaptureMapGangActions.EnforceGangCaptureRulesOnRevive(player);
				Trigger.StopAnimation(player);
				AnticheatTac.SetPlayerHealth(player, health);
				Main.OffAntiAnim(player);
				Trigger.PlayAnimation(player, "get_up@standard", "back", 0);
				Timers.StartOnce(4500, () =>
				{
					if (Trigger.TryGetPlayerGeneration(reviveAnimPlayerId, reviveAnimGeneration, out ExtPlayer player2))
					{
						SessionData sessionData2 = player2.GetSessionData();
						if (sessionData2 != null && player2.GetUUID() == characterData.UUID && sessionData2 == sessionData && sessionData2.DeathData.DeathEpoch == capturedEpoch && !sessionData2.DeathData.InDeath)
						{
							Trigger.StopAnimation(player2, force: false);
						}
					}
				}, isnapitask: true, "ReviveFunc", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Ems.cs", 1566);
			}
			else
			{
				TeleportDetectMonitor.SpawnPlayerAtWithDimensionAndVoiceReset(player, vector, newDimension, instancedFullVoiceAndRadioReset: false);
				if (!flag && characterData.ArrestTime >= 1 && (characterData.ArrestType == 1 || characterData.ArrestType == 2))
				{
					player.Rotation = Sheriff.GetPrisonRotation(characterData.UUID);
				}
				else if (!flag && characterData.ArrestTime < 1 && player.GetFractionId() == 18)
				{
					player.Rotation = SheriffLocations.Spawn.Rotation;
				}
				Trigger.StopAnimation(player);
				AnticheatTac.SetPlayerHealth(player, health);
				Main.OffAntiAnim(player);
				Trigger.PlayAnimation(player, "get_up@standard", "back", 0);
				Timers.StartOnce(4500, () =>
				{
					if (Trigger.TryGetPlayerGeneration(reviveAnimPlayerId, reviveAnimGeneration, out ExtPlayer player2))
					{
						SessionData sessionData2 = player2.GetSessionData();
						if (sessionData2 != null && player2.GetUUID() == characterData.UUID && sessionData2 == sessionData && sessionData2.DeathData.DeathEpoch == capturedEpoch && !sessionData2.DeathData.InDeath)
						{
							Trigger.StopAnimation(player2, force: false);
						}
					}
				}, isnapitask: true, "ReviveFunc", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Ems.cs", 1587);
			}
			if (sessionData.DeathData.DeathEpoch != capturedEpoch)
			{
				sessionData.DeathData.ReviveEpoch = 0;
				return;
			}
			sessionData.DeathData.IsDying = false;
			sessionData.DeathData.InDeath = false;
			sessionData.DeathData.RecentDamage.Clear();
			sessionData.DeathData.HospitalChoiceMade = false;
			sessionData.DeathData.HospitalTransitionStarted = false;
			sessionData.DeathData.SelfReanimPending = false;
			sessionData.DeathData.TclBanIssued = false;
			sessionData.DeathData.NokHp = 100;
			sessionData.DeathData.NokReadyAt = DateTime.MinValue;
			sessionData.DeathData.ReviveEpoch = 0;
			sessionData.DeathData.DeathTimerEndsAt = DateTime.MinValue;
			characterData.IsAlive = true;
			if (emsBlip != null)
			{
				Trigger.SetMainTask(() =>
				{
					if (emsBlip.Exists)
					{
						emsBlip.Delete();
					}
				}, "ReviveFunc", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Ems.cs", 1619);
			}
			player.SetSharedData("InDeath", false);
			player.SetSharedData("IsDying", false);
			player.SetSharedData("AirsoftWaitingRespawn", false);
			player.SetSharedData("NokHp", 100);
			Controller.SyncFromFastSlots(player);
			if (sessionData.InAirsoftLobby >= 0)
			{
				Airsoft.MarkSuppressWorldDeath(player, 4000);
			}
			ClientEvents.client_death_revive(player, capturedEpoch);
			SendDeathTimer(player, 0);
			ClientEvents.freeze(player, false);
			ClientEvents.blockMove(player, false);
		}
		catch (Exception ex)
		{
			Log.Write("ReviveFunc Exception: " + ex.ToString());
		}
	}

	public static async Task payMedkit(ExtPlayer player)
	{
		if (Thread.CurrentThread.Name == "Main")
		{
			if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
			{
				await payMedkit(live);
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "payMedkit", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Ems.cs", 1648) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
			return;
		}
		ExtPlayer target;
		int medicUuid;
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || sessionData.SellItemData.Buyer != player)
			{
				return;
			}
			target = sessionData.SellItemData.Seller;
			SessionData targetSessionData = target.GetSessionData();
			if (targetSessionData == null)
			{
				sessionData.SellItemData = new SellItemData();
				return;
			}
			long price = sessionData.SellItemData.Price;
			bool flag = await Main.RunOnMainAsync(() => Main.SafeEntityExists(player) && Main.SafeEntityExists(target) && player.Position.DistanceTo(target.Position) <= 2f, "payMedkit", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Ems.cs", 1673).ConfigureAwait(continueOnCapturedContext: false);
			if (!target.IsCharacterData() || !flag)
			{
				targetSessionData.SellItemData = new SellItemData();
				sessionData.SellItemData = new SellItemData();
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouFarFromSeller), 3000);
				return;
			}
			if (UpdateData.CanIChange(player, price, errortext: true) != byte.MaxValue)
			{
				targetSessionData.SellItemData = new SellItemData();
				sessionData.SellItemData = new SellItemData();
				return;
			}
			ItemStruct itemStruct = NeptuneEvo.Chars.Repository.isItem(target, "inventory", ItemId.HealthKit);
			if (itemStruct == null || itemStruct.Item == null || itemStruct.Item.Count < 1)
			{
				targetSessionData.SellItemData = new SellItemData();
				sessionData.SellItemData = new SellItemData();
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MedicNoApteka), 3000);
				return;
			}
			if (NeptuneEvo.Chars.Repository.isFreeSlots(player, ItemId.HealthKit) != 0)
			{
				targetSessionData.SellItemData = new SellItemData();
				sessionData.SellItemData = new SellItemData();
				return;
			}
			long cityShare = Convert.ToInt64((double)price * 0.85);
			long medicShare = Convert.ToInt64((double)price * 0.15);
			CharacterData targetCharacterData = target.GetCharacterData();
			FractionData fractionData = Manager.GetFractionData(6);
			string itemLocation = itemStruct.Location;
			int itemIndex = itemStruct.Index;
			targetSessionData.SellItemData = new SellItemData();
			sessionData.SellItemData = new SellItemData();
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				await NeptuneEvo.Chars.Repository.RemoveIndexAsync(target, itemLocation, itemIndex).ConfigureAwait(continueOnCapturedContext: false);
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "payMedkit", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Ems.cs", 1717) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
				return;
			}
			medicUuid = targetCharacterData?.UUID ?? 0;
			string healthkitDebitOp = EconomyOperationKeys.ForAttempt("ems", "buy_healthkit", characterData.UUID, medicUuid.ToString(), Interlocked.Increment(ref _moneyAttemptSeq).ToString());
			if (!(await EconomyMoneyDebit.TryDebitCharacterAsync(player, healthkitDebitOp, "ems", "buy_healthkit", price, "buyHealthKit")))
			{
				RestoreMedicKit();
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoney), 3000);
				return;
			}
			if (NeptuneEvo.Chars.Repository.AddNewItem(player, $"char_{characterData.UUID}", "inventory", ItemId.HealthKit) == -1)
			{
				EconomyMoneyDebit.EnqueueRefund(healthkitDebitOp, "ems", characterData.UUID, price, "buyHealthKitRefund");
				RestoreMedicKit();
				GameLog.Money("server", $"player({characterData.UUID})", price, "payRollback");
				return;
			}
			if (medicShare > 0 && medicUuid > 0)
			{
				EconomyGrants.EnqueueCharacterCredit(EconomyRewardTicks.BuildReceiptKey("ems", "sell_healthkit", medicUuid, characterData.UUID, healthkitDebitOp), "ems", "sell_healthkit", medicUuid, Convert.ToInt64(medicShare), "sellHealthKit");
			}
			if (fractionData != null)
			{
				lock (Manager.GetStockLock(fractionData.Id))
				{
					fractionData.Money += cityShare;
				}
			}
			if (targetCharacterData != null)
			{
				GameLog.Money($"player({characterData.UUID})", "frac(6)", cityShare, "medkitSale");
				GameLog.Money($"player({characterData.UUID})", $"player({targetCharacterData.UUID})", medicShare, "medkitSale");
				string medicName = target.Name;
				int buyerUuid = characterData.UUID;
				string formattedCityShare = Wallet.Format(cityShare);
				if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					await NeptuneEvo.Fractions.Table.Logs.Repository.AddMemberLogAsync(6, medicName, medicUuid, 0, FractionLogsType.TakeMoney, $"Продажа аптечки: ${formattedCityShare} (покупатель {buyerUuid})");
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "payMedkit", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Ems.cs", 1771) != TaskQueueAdmitResult.Accepted)
				{
					Log.Write("Ems admit rejected");
				}
			}
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouBuyApteka), 3000);
			Notify.Send(target, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouSellApteka, player.Value), 3000);
		}
		catch (Exception ex)
		{
			Log.Write("payMedkit Exception: " + ex.ToString());
		}
		void RestoreMedicKit()
		{
			if (medicUuid > 0)
			{
				NeptuneEvo.Chars.Repository.AddNewItem(target, $"char_{medicUuid}", "inventory", ItemId.HealthKit);
			}
		}
	}

	public static async Task payHeal(ExtPlayer player)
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
			ExtPlayer target = sessionData.SellItemData.Seller;
			SessionData sessionData2 = target.GetSessionData();
			if (sessionData2 == null)
			{
				sessionData.SellItemData = new SellItemData();
				return;
			}
			CharacterData characterData2 = target.GetCharacterData();
			if (characterData2 == null)
			{
				sessionData2.SellItemData = new SellItemData();
				sessionData.SellItemData = new SellItemData();
				return;
			}
			long price = sessionData.SellItemData.Price;
			if (!target.IsCharacterData() || player.Position.DistanceTo(target.Position) > 2f)
			{
				sessionData2.SellItemData = new SellItemData();
				sessionData.SellItemData = new SellItemData();
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouFarFromSeller), 3000);
				return;
			}
			if (UpdateData.CanIChange(player, sessionData.SellItemData.Price, errortext: true) != byte.MaxValue)
			{
				sessionData2.SellItemData = new SellItemData();
				sessionData.SellItemData = new SellItemData();
				return;
			}
			bool flag = false;
			if (NAPI.Player.IsPlayerInAnyVehicle(target) && NAPI.Player.IsPlayerInAnyVehicle(player))
			{
				ExtVehicle extVehicle = ExtVehicle.FromVehicle(target.Vehicle);
				ExtVehicle extVehicle2 = ExtVehicle.FromVehicle(player.Vehicle);
				if (extVehicle == null || extVehicle2 == null || extVehicle != extVehicle2)
				{
					sessionData2.SellItemData = new SellItemData();
					sessionData.SellItemData = new SellItemData();
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerInOtherVehicle), 3000);
					return;
				}
				VehicleLocalData vehicleLocalData = extVehicle.GetVehicleLocalData();
				if (vehicleLocalData == null || vehicleLocalData.Access != VehicleAccess.Fraction || vehicleLocalData.Fraction != 8 || (extVehicle.Model != NAPI.Util.GetHashKey("emsnspeedo") && extVehicle.Model != NAPI.Util.GetHashKey("emsroamer") && extVehicle.Model != NAPI.Util.GetHashKey("vapidse") && extVehicle.Model != 1171614426 && extVehicle.Model != 744705981 && extVehicle.Model != 710198397 && extVehicle.Model != 2634305738u && extVehicle.Model != 469291905))
				{
					sessionData2.SellItemData = new SellItemData();
					sessionData.SellItemData = new SellItemData();
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NotEmsCar), 3000);
					return;
				}
				flag = true;
			}
			bool flag2 = SafeZones.IsSafeZone(sessionData.InsideSafeZone, SafeZones.ZoneName.EMS) && SafeZones.IsSafeZone(sessionData2.InsideSafeZone, SafeZones.ZoneName.EMS);
			if (!flag && !flag2)
			{
				sessionData2.SellItemData = new SellItemData();
				sessionData.SellItemData = new SellItemData();
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NotEmsCar), 3000);
				return;
			}
			sessionData2.SellItemData = new SellItemData();
			sessionData.SellItemData = new SellItemData();
			long healPrice = price;
			int buyerUuid = characterData.UUID;
			int medicUuid = characterData2.UUID;
			bool healInSafe = flag2 && !flag;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				bool ok = await PeerTransferStore.TryPeerCashTransferAsync(player, target, healPrice, "ems", "heal").ConfigureAwait(continueOnCapturedContext: false);
				await Trigger.RunOnMainThreadAsync(() =>
				{
					if (!ok)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoney), 3000);
					}
					else
					{
						if (healInSafe)
						{
							NeptuneEvo.BattlePass.Repository.UpdateReward(player, 15);
							NeptuneEvo.BattlePass.Repository.UpdateReward(player, 98);
							target.AddTableScore(TableTaskId.Item20);
						}
						Notify.Send(target, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouHealSomeone, player.Value), 4000);
						Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SomeoneHealYou, target.Value), 4000);
						ClientEvents.stopScreenEffect(player, "PPFilter");
						AnticheatTac.SetPlayerHealth(player, 100);
						GameLog.Money($"player({buyerUuid})", $"player({medicUuid})", healPrice, "payHeal");
					}
				}, "payHeal", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Ems.cs", 1880).ConfigureAwait(continueOnCapturedContext: false);
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "payHeal", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Ems.cs", 1876) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("payHeal Exception: " + ex.ToString());
		}
	}

	[Interaction(ColShapeEnums.EmsDellTatto, false, false)]
	public static void OpenEmsDellTatto(ExtPlayer player, int _)
	{
		try
		{
			OpenTattooDeleteMenu(player);
		}
		catch (Exception ex)
		{
			Log.Write("OpenEmsDellTatto Exception: " + ex.ToString());
		}
	}

	[Interaction(ColShapeEnums.CallEmsMember, false, false)]
	public static void OpenCallEmsMemberDialog(ExtPlayer player, int _)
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
					Trigger.OpenConfirmDialog(player, "CallEmsMemberDialog", LangFunc.GetText(LangType.Ru, DataName.AreYouWantToCallGov));
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("OpenCallEmsMemberDialog Exception: " + ex.ToString());
		}
	}

	[Interaction(ColShapeEnums.FracEms, false, false)]
	public static void Open(ExtPlayer player, int index)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData != null && player.GetCharacterData() != null)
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
				NeptuneEvo.BattlePass.Repository.UpdateReward(player, 85);
				NeptuneEvo.BattlePass.Repository.UpdateReward(player, 202);
				player.SelectQuest(new PlayerQuestModel("npc_fracems", 0, 0, Complete: false, DateTime.Now));
				ClientEvents.client_quest_open(player, index, "npc_fracems", 0, 0, 0);
			}
		}
	}

	[Interaction(ColShapeEnums.FracEmsVeterinarian, false, false)]
	public static void OpenVeterinarian(ExtPlayer player, int index)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData != null && player.GetCharacterData() != null)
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
				player.SelectQuest(new PlayerQuestModel("npc_pet", 0, 0, Complete: false, DateTime.Now));
				ClientEvents.client_quest_open(player, index, "npc_pet", 0, 0, 0);
			}
		}
	}

	public static void Perform(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null || player.GetCharacterData() == null)
		{
			return;
		}
		if (NAPI.Player.GetPlayerHealth(player) > 99)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoNeedHeal), 3000);
			return;
		}
		if (sessionData.TimersData.HealTimer != null)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AlreadyHealing), 3000);
			return;
		}
		EventSys.SendCoolMsg(player, "Больница", "Лечение", LangFunc.GetText(LangType.Ru, DataName.HealStarted) ?? "", "", 5000);
		NeptuneEvo.BattlePass.Repository.UpdateReward(player, 15);
		NeptuneEvo.BattlePass.Repository.UpdateReward(player, 98);
		sessionData.TimersData.HealTimer = Timers.Start(3750, () =>
		{
			healTimer(player);
		}, isnapitask: true, "Perform", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Ems.cs", 2021);
	}

	public static void PerformDrugAddictionCure(ExtPlayer player)
	{
		DrugAddictionService.Cure(player);
	}

	[Interaction(ColShapeEnums.FractionEms, false, false)]
	public static void OnFractionEms(ExtPlayer player, int interact)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			FractionMemberData fractionMemberData = player.GetFractionMemberData();
			FractionData fractionData = Manager.GetFractionData(8);
			switch (interact)
			{
			case 1:
				if (fractionMemberData == null || fractionMemberData.Id != 8)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NotEMS), 3000);
				}
				else if (!sessionData.WorkData.OnDuty)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MustWorkDay), 3000);
				}
				else if (fractionData == null || !fractionData.IsOpenStock)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.WarehouseClosed), 3000);
				}
				else
				{
					OpenHospitalStockMenu(player);
				}
				break;
			case 2:
				if (fractionMemberData != null && fractionMemberData.Id == 8)
				{
					FractionClothingSets.OpenFractionClothingSetsMenu(player);
				}
				else
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NotEMS), 3000);
				}
				break;
			case 4:
				OpenTattooDeleteMenu(player);
				break;
			case 5:
			{
				if (fractionMemberData == null || fractionMemberData.Id != 8)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NotEMS), 3000);
					break;
				}
				if (MaterialSupplyRules.IsMajesticFraction(fractionMemberData.Id))
				{
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Закажите медицинские материалы через планшет фракции", 4000);
					break;
				}
				if (!player.IsInVehicle)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CarCantMoveAptekas), 3000);
					break;
				}
				ExtVehicle extVehicle = ExtVehicle.FromVehicle(player.Vehicle);
				if (extVehicle == null)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CarCantMoveAptekas), 3000);
					break;
				}
				VehicleLocalData vehicleLocalData = extVehicle.GetVehicleLocalData();
				if (vehicleLocalData == null)
				{
					break;
				}
				if (!vehicleLocalData.CanMedKits)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CarCantMoveAptekas), 3000);
					break;
				}
				string text = vehicleLocalData.NumberPlate ?? "";
				int countItem = NeptuneEvo.Chars.Repository.getCountItem(VehicleManager.GetVehicleToInventory(text), ItemId.HealthKit);
				if (countItem >= vMain.GetMaxSlots(extVehicle))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MaxAptekas), 3000);
				}
				else if (Thread.CurrentThread.Name == "Main")
				{
					string hopPlate = text;
					string hopName = player.GetName();
					int hopFracId = fractionMemberData.Id;
					int hopMaxSlots = vMain.GetMaxSlots(extVehicle);
					int hopMedCount = countItem;
					if (Trigger.SetPlayerDefaultTask(player, (ExtPlayer live, CancellationToken ct) =>
					{
						int num2 = 75 - hopMedCount;
						GameLog.FracLog(hopFracId, live.GetUUID(), -1, hopName, "-1", $"HumaneLabs({num2})");
						NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(live, FractionLogsType.TakeMedkits, LangFunc.GetText(LangType.Ru, DataName.FillAptekas, num2));
						if (NeptuneEvo.Chars.Repository.AddNewItem(null, VehicleManager.GetVehicleToInventory(hopPlate), "vehicle", ItemId.HealthKit, num2, "", stack: true, hopMaxSlots) == -1)
						{
							Notify.Send(live, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoSpaceInventory), 3000);
							return Task.CompletedTask;
						}
						Notify.Send(live, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.FulledAptekas), 3000);
						return Task.CompletedTask;
					}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "OnFractionEms", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Ems.cs", 2122) != TaskQueueAdmitResult.Accepted)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
					}
				}
				else
				{
					int num = 75 - countItem;
					GameLog.FracLog(fractionMemberData.Id, player.GetUUID(), -1, player.GetName(), "-1", $"HumaneLabs({num})");
					NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.TakeMedkits, LangFunc.GetText(LangType.Ru, DataName.FillAptekas, num));
					if (NeptuneEvo.Chars.Repository.AddNewItem(null, VehicleManager.GetVehicleToInventory(text), "vehicle", ItemId.HealthKit, num, "", stack: true, vMain.GetMaxSlots(extVehicle)) == -1)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoSpaceInventory), 3000);
					}
					else
					{
						Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.FulledAptekas), 3000);
					}
				}
				break;
			}
			case 6:
				if (player.IsInVehicle)
				{
					break;
				}
				if (player.Position.Z > 36f)
				{
					if (sessionData.Following != null)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IsFollowing), 3000);
						break;
					}
					TeleportDetectMonitor.SetEntityPositionWithReset(player, emsCheckpoints[8] + new Vector3(0.0, 0.0, 1.12));
					Main.PlayerEnterInterior(player, emsCheckpoints[8] + new Vector3(0.0, 0.0, 1.12));
				}
				else if (fractionMemberData == null || (fractionMemberData.Id != 8 && fractionMemberData.Id != 6))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NotEMS), 3000);
				}
				else if (fractionMemberData.Id == 6 && fractionMemberData.Rank <= 16)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoDostup), 3000);
				}
				else if (sessionData.Following != null)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IsFollowing), 3000);
				}
				else
				{
					TeleportDetectMonitor.SetEntityPositionWithReset(player, emsCheckpoints[7] + new Vector3(0.0, 0.0, 1.12));
					Main.PlayerEnterInterior(player, emsCheckpoints[7] + new Vector3(0.0, 0.0, 1.12));
				}
				break;
			case 7:
				if (fractionMemberData == null || (fractionMemberData.Id != 8 && fractionMemberData.Id != 6))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NotEMS), 3000);
				}
				else if (fractionMemberData.Id == 6 && fractionMemberData.Rank <= 17)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoDostup), 3000);
				}
				else
				{
					if (player.IsInVehicle)
					{
						break;
					}
					if (player.Position.Z > 36f)
					{
						if (sessionData.Following != null)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IsFollowing), 3000);
							break;
						}
						TeleportDetectMonitor.SetEntityPositionWithReset(player, emsCheckpoints[10] + new Vector3(0.0, 0.0, 1.12));
						Main.PlayerEnterInterior(player, emsCheckpoints[10] + new Vector3(0.0, 0.0, 1.12));
					}
					else if (sessionData.Following != null)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IsFollowing), 3000);
					}
					else
					{
						TeleportDetectMonitor.SetEntityPositionWithReset(player, emsCheckpoints[9] + new Vector3(0.0, 0.0, 1.12));
						Main.PlayerEnterInterior(player, emsCheckpoints[9] + new Vector3(0.0, 0.0, 1.12));
					}
				}
				break;
			case 8:
				TeleportDetectMonitor.SetEntityPositionWithReset(player, emsCheckpoints[12]);
				Main.PlayerEnterInterior(player, emsCheckpoints[12]);
				break;
			case 9:
				TeleportDetectMonitor.SetEntityPositionWithReset(player, emsCheckpoints[11]);
				Main.PlayerEnterInterior(player, emsCheckpoints[11]);
				break;
			case 3:
				break;
			}
		}
		catch (Exception ex)
		{
			Log.Write("OnFractionEms Exception: " + ex.ToString());
		}
	}

	private static void healTimer(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || player.GetAccountData() == null || !player.IsCharacterData())
			{
				return;
			}
			int healPlayerId = player.Value;
			int healGen = sessionData.SessionGeneration;
			Trigger.SetMainTask(() =>
			{
				if (Trigger.TryResolvePlayer(healPlayerId, healGen, requireGeneration: true, out ExtPlayer player2))
				{
					SessionData sessionData2 = player2.GetSessionData();
					if (sessionData2 != null)
					{
						if (!SafeZones.IsSafeZone(sessionData2.InsideSafeZone, SafeZones.ZoneName.EMS) || player2.Health == 100)
						{
							if (sessionData2.TimersData.HealTimer != null)
							{
								Timers.Stop(sessionData2.TimersData.HealTimer);
								sessionData2.TimersData.HealTimer = null;
							}
							ClientEvents.stopScreenEffect(player2, "PPFilter");
							Notify.Send(player2, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.HealEnded), 3000);
						}
						else
						{
							int emsHealAmount = NeptuneEvo.Premium.Repository.GetEmsHealAmount(player2);
							AnticheatTac.AddPlayerHealth(player2, emsHealAmount);
						}
					}
				}
			}, "healTimer", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Ems.cs", 2253);
		}
		catch (Exception ex)
		{
			Log.Write("healTimer Exception: " + ex.ToString());
		}
	}

	public static void OpenHospitalStockMenu(ExtPlayer player)
	{
		if (FractionCraftService.IsMajesticFraction(8))
		{
			QuickSetService.Open(player);
			return;
		}
		try
		{
			if (player.IsCharacterData())
			{
				FractionData fractionData = Manager.GetFractionData(8);
				if (fractionData != null)
				{
					FrameListData frameListData = new FrameListData();
					frameListData.Header = LangFunc.GetText(LangType.Ru, DataName.SkladEmsShtuk, fractionData.MedKits);
					frameListData.Callback = callback_hospitalstock;
					frameListData.List.Add(new ListData(LangFunc.GetText(LangType.Ru, DataName.TakeApteka), "takemed"));
					frameListData.List.Add(new ListData(LangFunc.GetText(LangType.Ru, DataName.GetsApteka), "putmed"));
					frameListData.List.Add(new ListData("Медицинские принадлежности", "medical"));
					frameListData.List.Add(new ListData(LangFunc.GetText(LangType.Ru, DataName.GetElektoshok), "tazer"));
					NeptuneEvo.Players.Popup.List.Repository.Open(player, frameListData);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("OpenHospitalStockMenu Exception: " + ex.ToString());
		}
	}

	private static void callback_hospitalstock(ExtPlayer player, string listItem)
	{
		try
		{
			if (FractionCraftService.IsMajesticFraction(player.GetFractionId()))
			{
				QuickSetService.Open(player);
			}
			else
			{
				if (string.IsNullOrEmpty(listItem))
				{
					return;
				}
				FractionMemberData memberFractionData = player.GetFractionMemberData();
				if (memberFractionData == null || memberFractionData.Id != 8)
				{
					return;
				}
				FractionData fractionData = Manager.GetFractionData(memberFractionData.Id);
				if (fractionData == null)
				{
					return;
				}
				if (player.Position.DistanceTo(emsCheckpoints[3]) >= 5f)
				{
					Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.TooFarFromVidacha), 3000);
					return;
				}
				switch (listItem)
				{
				case "medical":
					Manager.OpenFractionSM(player, "medical");
					break;
				case "takemed":
					if (!Manager.canGetWeapon(player, "Medkits"))
					{
						break;
					}
					if (fractionData.MedKits <= 0)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "На складе не осталось аптечек", 3000);
					}
					else if (NeptuneEvo.Chars.Repository.isFreeSlots(player, ItemId.HealthKit) == 0)
					{
						WarehouseItemGrant.Start(player, fractionData, ItemId.HealthKit, "", 0, 1, () =>
						{
							Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, $"Вы взяли аптечку. У Вас {NeptuneEvo.Chars.Repository.getCountItem($"char_{player.GetUUID()}", ItemId.HealthKit)} штук", 3000);
							GameLog.Stock(memberFractionData.Id, player.GetUUID(), player.Name, "medkit", 1, "out");
							NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.TakeMedkits, LangFunc.GetText(LangType.Ru, DataName.GetApteka));
						});
					}
					break;
				case "putmed":
				{
					ItemStruct itemStruct = NeptuneEvo.Chars.Repository.isItem(player, "inventory", ItemId.HealthKit);
					if (itemStruct == null)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У Вас нет аптечек", 3000);
						break;
					}
					WarehouseItemGrant.DepositMedicKit(player, fractionData, itemStruct.Location, (short)itemStruct.Index, itemStruct.Item?.SqlId ?? 0, () =>
					{
						Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, $"Вы положили аптечку. У Вас осталось {NeptuneEvo.Chars.Repository.getCountItem($"char_{player.GetUUID()}", ItemId.HealthKit)} штук", 3000);
						GameLog.Stock(memberFractionData.Id, player.GetUUID(), player.Name, "medkit", 1, "in");
						NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.TakeMedkits, "Положил на склад аптечку");
					});
					break;
				}
				case "tazer":
				{
					if (!Configs.FractionWeapons[8].ContainsKey("StunGun"))
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.ErrorDostupWeapon), 3000);
						break;
					}
					if (memberFractionData.Rank < Configs.FractionWeapons[8]["StunGun"])
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoDostupWeapon), 3000);
						break;
					}
					string serial = WeaponRepository.GetSerial(isFraction: true, 8);
					if (WeaponRepository.GiveWeapon(player, ItemId.StunGun, serial) == -1)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoSpaceInventory), 3000);
					}
					else
					{
						NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.TakeSpecial, "Создал StunGun (" + serial + ")");
					}
					break;
				}
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("callback_hospitalstock Exception: " + ex.ToString());
		}
	}

	public static void OpenTattooDeleteMenu(ExtPlayer player)
	{
		if (Thread.CurrentThread.Name == "Main")
		{
			if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
			{
				OpenTattooDeleteMenu(live);
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "OpenTattooDeleteMenu", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Ems.cs", 2403) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
			return;
		}
		try
		{
			if (player.IsCharacterData())
			{
				FrameListData frameListData = new FrameListData();
				frameListData.Header = LangFunc.GetText(LangType.Ru, DataName.TattooSved);
				frameListData.Callback = callback_tattoodelete;
				frameListData.List.Add(new ListData(LangFunc.GetText(LangType.Ru, DataName.Torso), "Torso"));
				frameListData.List.Add(new ListData(LangFunc.GetText(LangType.Ru, DataName.Head), "Head"));
				frameListData.List.Add(new ListData(LangFunc.GetText(LangType.Ru, DataName.LeftArm), "LeftArm"));
				frameListData.List.Add(new ListData(LangFunc.GetText(LangType.Ru, DataName.RightArm), "RightArm"));
				frameListData.List.Add(new ListData(LangFunc.GetText(LangType.Ru, DataName.LeftLeg), "LeftLeg"));
				frameListData.List.Add(new ListData(LangFunc.GetText(LangType.Ru, DataName.RightLeg), "RightLeg"));
				NeptuneEvo.Players.Popup.List.Repository.Open(player, frameListData);
			}
		}
		catch (Exception ex)
		{
			Log.Write("OpenTattooDeleteMenu Exception: " + ex.ToString());
		}
	}

	private static void callback_tattoodelete(ExtPlayer player, string listItem)
	{
		try
		{
			if (string.IsNullOrEmpty(listItem) || !Enum.TryParse<TattooZones>(listItem, out var result))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			PlayerCustomization custom = player.GetCustomization();
			if (custom == null)
			{
				return;
			}
			int zoneIdx = (int)result;
			if (custom.Tattoos[zoneIdx].Count == 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У Вас нет татуировок в этой зоне", 3000);
			}
			else if (UpdateData.CanIChange(player, 300L, errortext: true) == byte.MaxValue)
			{
				string tattooOp = EconomyOperationKeys.ForAttempt("ems", "tattoo_remove", characterData.UUID, zoneIdx.ToString(), Interlocked.Increment(ref _moneyAttemptSeq).ToString());
				if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					_ = 1;
					try
					{
						if (await EconomyMoneyDebit.TryDebitCharacterAsync(player, tattooOp, "ems", "tattoo_remove", 300L, "tattooRemove").ConfigureAwait(continueOnCapturedContext: false))
						{
							await Trigger.RunOnMainThreadAsync(() =>
							{
								GameLog.Money($"player({characterData.UUID})", "server", 300L, "tattooRemove");
								FractionData fractionData = Manager.GetFractionData(6);
								if (fractionData != null)
								{
									lock (Manager.GetStockLock(fractionData.Id))
									{
										fractionData.Money += 150L;
									}
								}
								custom.Tattoos[zoneIdx] = new List<Tattoo>();
								Customization.ApplyTattoos(player);
								Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы свели татуировки с " + TattooZonesNames[zoneIdx], 3000);
								NeptuneEvo.BattlePass.Repository.UpdateReward(player, 193);
							}, "callback_tattoodelete", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Ems.cs", 2467).ConfigureAwait(continueOnCapturedContext: false);
						}
					}
					catch (Exception ex2)
					{
						Log.Write("callback_tattoodelete Task Exception: " + ex2.ToString());
					}
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "callback_tattoodelete", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Ems.cs", 2461) != TaskQueueAdmitResult.Accepted)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("callback_tattoodelete Exception: " + ex.ToString());
		}
	}
}
