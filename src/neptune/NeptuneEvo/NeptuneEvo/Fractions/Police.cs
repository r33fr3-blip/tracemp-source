using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;
using Database;
using GTANetworkAPI;
using LinqToDB;
using Localization;
using MySqlConnector;
using NeptuneEvo.BattlePass;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Debugs;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Fractions.Progress;
using NeptuneEvo.Fractions.SupplyRequests;
using NeptuneEvo.Fractions.Table.Logs;
using NeptuneEvo.Fractions.Table.Modules;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Jobs.Postavka;
using NeptuneEvo.PedSystem;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Disconnect;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Players.Phone.Messages;
using NeptuneEvo.Premium;
using NeptuneEvo.Quests.Models;
using NeptuneEvo.Table.Models;
using NeptuneEvo.Table.Tasks.Models;
using NeptuneEvo.Table.Tasks.Player;
using NeptuneEvo.Utils;
using NeptuneEvo.Utils.Sync;
using NeptuneEvo.VehicleData.LocalData;
using NeptuneEvo.VehicleData.LocalData.Models;
using NeptuneEvo.VehicleModel;
using Newtonsoft.Json;
using RAGE;
using Redage.SDK;

namespace NeptuneEvo.Fractions;

internal class Police : Script
{
	public sealed class PoliceCallMark
	{
		public ExtBlip? Blip;

		public string? TimerId;
	}

	private sealed class BoxLoad
	{
		public string OperationKey = "";

		public uint Attachment;

		public string DataId = "";

		public bool InFlight;

		public bool Uncertain;

		public bool Tagged;
	}

	private static readonly nLog Log = new nLog("Fractions.Police");

	private static int PedSecretaryId;

	public static Dictionary<string, (string, string)> WantedVehicles = new Dictionary<string, (string, string)>();

	public static Dictionary<int, PoliceCallMark> PoliceCalls = new Dictionary<int, PoliceCallMark>();

	private const int PoliceCallTtlMs = 60000;

	public static Dictionary<int, ExtBlip> PoliceHouseCalls = new Dictionary<int, ExtBlip>();

	public static Dictionary<int, ExtBlip> PoliceCarsCalls = new Dictionary<int, ExtBlip>();

	public static Dictionary<int, ExtBlip> PoliceSafesCalls = new Dictionary<int, ExtBlip>();

	private static Vector3 ArrestPosition = new Vector3(487.40207, -1005.6626, 21.14941);

	public static Vector3 GunsPosition = new Vector3(462.86313, -1002.13025, 30.709402);

	public static Vector3 CloakroomPosition = new Vector3(455.9671, -997.4887, 30.709488);

	private static Vector3 CloakroomSpecialPosition = new Vector3(453.59872, -997.5452, 30.70946);

	public static readonly Vector3 StockNpcPosition = new Vector3(465.515, -1009.1021, 21.949673);

	public static readonly Vector3 DutyNpcPosition = new Vector3(449.27023, -981.4606, 30.709473);

	public static readonly Vector3 GpsPosition = new Vector3(431.90497, -980.8789, 30.725851);

	private static readonly Vector3[] PrisonPositions = new Vector3[7]
	{
		new Vector3(488.26108, -995.1806, 21.149408),
		new Vector3(494.49713, -994.7164, 21.149406),
		new Vector3(503.33206, -997.967, 21.149406),
		new Vector3(505.82468, -1005.49817, 21.149017),
		new Vector3(503.50897, -1012.9353, 21.149408),
		new Vector3(495.60995, -1016.13635, 21.14941),
		new Vector3(488.8603, -1016.40765, 21.14938)
	};

	private static readonly Vector3[] LiftPositions = new Vector3[5]
	{
		new Vector3(478.06348, -984.0606, 21.90142),
		new Vector3(478.048, -984.0703, 30.644258),
		new Vector3(478.0396, -984.07544, 35.119347),
		new Vector3(478.02927, -984.0818, 39.60684),
		new Vector3(478.02063, -984.0872, 45.19553)
	};

	private static readonly float[] LiftHeadings = new float[5] { 100.14771f, 92.0953f, 91.49413f, 90.590775f, 90.29855f };

	private static readonly Vector3[] SecondLiftPositions = new Vector3[3]
	{
		new Vector3(436.2782, -994.7673, 30.670986),
		new Vector3(437.0435, -995.7753, 35.13245),
		new Vector3(436.94727, -995.78015, 39.519917)
	};

	private static readonly float[] SecondLiftHeadings = new float[3] { 81.11405f, 86.51703f, 82.81001f };

	public static Vector3 ExitPrisonPosition = new Vector3(483.05878, -975.8519, 28.220684);

	private static Vector3 StockPosition = new Vector3(464.4995, -1002.5247, 21.949697);

	private static Vector3 VehicleBoostPosition = new Vector3(1408.2571, 183.5331, -49.280865);

	private static Vector3 VehicleRepairPosition = new Vector3(424.43475, -996.40967, 21.44978);

	public static readonly Dictionary<ItemId, int> IllegalsItems = new Dictionary<ItemId, int>
	{
		{
			ItemId.Drugs,
			2
		},
		{
			ItemId.BagWithDrill,
			1000
		},
		{
			ItemId.Lockpick,
			15
		},
		{
			ItemId.ArmyLockpick,
			75
		},
		{
			ItemId.Cuffs,
			25
		},
		{
			ItemId.Pocket,
			25
		},
		{
			ItemId.PoliceDrone,
			500
		},
		{
			ItemId.Pistol,
			36
		},
		{
			ItemId.SNSPistol,
			34
		},
		{
			ItemId.CeramicPistol,
			38
		},
		{
			ItemId.HeavyPistol,
			72
		},
		{
			ItemId.VintagePistol,
			40
		},
		{
			ItemId.Pistol50,
			55
		},
		{
			ItemId.DoubleBarrelShotgun,
			91
		},
		{
			ItemId.SawnOffShotgun,
			99
		},
		{
			ItemId.PumpShotgun,
			122
		},
		{
			ItemId.MicroSMG,
			115
		},
		{
			ItemId.SMGMk2,
			190
		},
		{
			ItemId.MachinePistol,
			108
		},
		{
			ItemId.MiniSMG,
			122
		},
		{
			ItemId.CombatPDW,
			180
		},
		{
			ItemId.CompactRifle,
			207
		},
		{
			ItemId.AssaultRifle,
			215
		},
		{
			ItemId.PistolMk2,
			41
		},
		{
			ItemId.SNSPistolMk2,
			38
		},
		{
			ItemId.PumpShotgunMk2,
			148
		},
		{
			ItemId.SweeperShotgun,
			76
		},
		{
			ItemId.Gusenberg,
			495
		},
		{
			ItemId.AssaultRifleMk2,
			247
		},
		{
			ItemId.BullpupRifle,
			400
		},
		{
			ItemId.CombatPistol,
			45
		},
		{
			ItemId.CarbineRifle,
			220
		},
		{
			ItemId.CombatRifle,
			220
		},
		{
			ItemId.StunGun,
			99
		},
		{
			ItemId.APPistol,
			305
		},
		{
			ItemId.BullpupShotgun,
			144
		},
		{
			ItemId.AssaultShotgun,
			495
		},
		{
			ItemId.SMG,
			160
		},
		{
			ItemId.AssaultSMG,
			190
		},
		{
			ItemId.AdvancedRifle,
			300
		},
		{
			ItemId.CarbineRifleMk2,
			280
		},
		{
			ItemId.MilitaryRifle,
			280
		},
		{
			ItemId.TacticalRifle,
			280
		},
		{
			ItemId.HeavyRifle,
			280
		},
		{
			ItemId.PrecisionRifle,
			280
		},
		{
			ItemId.CombatShotgun,
			280
		},
		{
			ItemId.Nightstick,
			10
		},
		{
			ItemId.HeavyShotgun,
			550
		},
		{
			ItemId.CombatMGMk2,
			1000
		},
		{
			ItemId.BullpupRifleMk2,
			250
		},
		{
			ItemId.HeavySniper,
			2500
		},
		{
			ItemId.MarksmanRifleMk2,
			3000
		},
		{
			ItemId.CombatMG,
			1000
		},
		{
			ItemId.SpecialCarbine,
			330
		},
		{
			ItemId.SpecialCarbineMk2,
			350
		},
		{
			ItemId.SniperRifle,
			9000
		},
		{
			ItemId.Revolver,
			223
		},
		{
			ItemId.MarksmanRifle,
			10000
		},
		{
			ItemId.DoubleAction,
			5000
		},
		{
			ItemId.Musket,
			5000
		},
		{
			ItemId.NavyRevolver,
			7500
		},
		{
			ItemId.HeavySniperMk2,
			12500
		},
		{
			ItemId.RevolverMk2,
			4500
		},
		{
			ItemId.MG,
			5000
		},
		{
			ItemId.BodyArmor,
			50
		},
		{
			ItemId.BodyArmorLightCriminal,
			50
		},
		{
			ItemId.BodyArmorLightService,
			50
		},
		{
			ItemId.BodyArmorHeavyCriminal,
			50
		},
		{
			ItemId.BodyArmorHeavyService,
			50
		}
	};

	public static readonly Dictionary<int, int> WeaponsMaxHP = new Dictionary<int, int>
	{
		{ 100, 300 },
		{ 101, 300 },
		{ 102, 300 },
		{ 103, 300 },
		{ 104, 300 },
		{ 105, 300 },
		{ 106, 300 },
		{ 107, 300 },
		{ 108, 300 },
		{ 109, 300 },
		{ 110, 300 },
		{ 111, 300 },
		{ 112, 400 },
		{ 113, 400 },
		{ 114, 400 },
		{ 115, 1000 },
		{ 116, 1000 },
		{ 117, 1000 },
		{ 118, 1000 },
		{ 119, 1000 },
		{ 120, 1000 },
		{ 121, 1000 },
		{ 122, 1000 },
		{ 123, 1000 },
		{ 124, 1200 },
		{ 125, 1500 },
		{ 126, 2000 },
		{ 127, 2000 },
		{ 128, 2000 },
		{ 129, 2000 },
		{ 130, 2000 },
		{ 131, 2000 },
		{ 132, 3000 },
		{ 133, 3000 },
		{ 134, 3000 },
		{ 135, 3000 },
		{ 266, 3000 },
		{ 136, 150 },
		{ 137, 150 },
		{ 138, 150 },
		{ 139, 300 },
		{ 140, 300 },
		{ 141, 300 },
		{ 142, 300 },
		{ 143, 300 },
		{ 144, 300 },
		{ 145, 300 },
		{ 146, 300 },
		{ 147, 300 },
		{ 148, 300 },
		{ 149, 400 },
		{ 150, 9999 },
		{ 151, 9999 },
		{ 152, 9999 },
		{ 153, 9999 },
		{ 154, 9999 },
		{ 155, 9999 },
		{ 156, 9999 },
		{ 157, 9999 },
		{ 158, 9999 },
		{ 159, 9999 },
		{ 160, 9999 },
		{ 161, 9999 },
		{ 162, 9999 }
	};

	public static bool is_warg;

	private static readonly Dictionary<int, BoxLoad> BoxLoads = new Dictionary<int, BoxLoad>();

	private static Dictionary<int, uint> DroppedBoxes = new Dictionary<int, uint>();

	public static Vector3 PrisonPosition => PrisonPositions[0];

	private static string PoliceCallTimerId(int uuid)
	{
		return $"policecall:{uuid}";
	}

	public static void ClearPoliceCallForUuid(int uuid)
	{
		PoliceCallMark value;
		lock (SharedSyncLocks.PoliceStateLock)
		{
			if (!PoliceCalls.TryGetValue(uuid, out value))
			{
				return;
			}
			PoliceCalls.Remove(uuid);
		}
		if (value.TimerId != null)
		{
			Timers.Stop(value.TimerId);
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

	public static void ClearPoliceCall(ExtPlayer player)
	{
		if (!(player == null))
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				ClearPoliceCallForUuid(characterData.UUID);
			}
		}
	}

	public static Vector3 GetPrisonPosition(int uuid)
	{
		return PrisonPositions[(uint)uuid % (uint)PrisonPositions.Length];
	}

	public static void UseLift(ExtPlayer player, int index, int lift = 1)
	{
		Vector3[] array = lift switch
		{
			2 => SecondLiftPositions, 
			1 => LiftPositions, 
			_ => null, 
		};
		float[] array2 = ((lift == 1) ? LiftHeadings : SecondLiftHeadings);
		SessionData sessionData = player.GetSessionData();
		CharacterData characterData = player.GetCharacterData();
		if (array != null && sessionData != null && characterData != null && player.Dimension == 0 && index >= 0 && index < array.Length && player.GetFractionId() == 7 && !(sessionData.Following != null) && !player.IsInVehicle && characterData.DemorganTime < 1 && !sessionData.CuffedData.Cuffed && !sessionData.DeathData.InDeath && !sessionData.AntiAnimDown && characterData.IsAlive && array.Any((Vector3 position) => player.Position.DistanceTo(position) <= 2f) && !(player.Position.DistanceTo(array[index]) <= 2f))
		{
			TeleportDetectMonitor.SetEntityPositionWithReset(player, array[index]);
			player.Rotation = new Vector3(0f, 0f, array2[index]);
		}
	}

	private static void CreateLift(Vector3[] positions, int interactionBase)
	{
		for (int i = 0; i < positions.Length; i++)
		{
			CustomColShape.CreateCylinderColShape(positions[i], 1f, 2f, 0u, ColShapeEnums.FractionPolic, interactionBase + i);
			NAPI.Marker.CreateMarker(1, positions[i] - new Vector3(0f, 0f, 1f), new Vector3(), new Vector3(), 1f, new Color(255, 255, 255, 220));
			NAPI.TextLabel.CreateTextLabel(Main.StringToU16("~w~Лифт"), positions[i], 5f, 0.3f, 0, new Color(255, 255, 255));
		}
	}

	[ServerEvent(Event.ResourceStart)]
	public void onResourceStart()
	{
		if (ServerBootCoordinator.DeferResourceStart("NeptuneEvo.Fractions.Police.onResourceStart", () =>
		{
			onResourceStart();
		}))
		{
			return;
		}
		try
		{
			Main.CreateBlip(new Main.BlipData(60, "Police", GpsPosition, 38, shortRange1: true));
			CreateLift(LiftPositions, 30);
			CreateLift(SecondLiftPositions, 40);
			CustomColShape.CreateCylinderColShape(ArrestPosition, 20f, 3f, 0u, ColShapeEnums.FractionPolicArrest, 0);
			CustomColShape.CreateCylinderColShape(GunsPosition, 1f, 2f, 0u, ColShapeEnums.FractionPolic, 1);
			NAPI.Marker.CreateMarker(20, GunsPosition, new Vector3(), new Vector3(), 1f, new Color(255, 255, 255, 220));
			CustomColShape.CreateCylinderColShape(CloakroomPosition, 1f, 2f, 0u, ColShapeEnums.FractionPolic, 2);
			NAPI.Marker.CreateMarker(30, CloakroomPosition, new Vector3(), new Vector3(), 1f, new Color(255, 255, 255, 220));
			CustomColShape.CreateCylinderColShape(CloakroomSpecialPosition, 1f, 2f, 0u, ColShapeEnums.FractionPolic, 3);
			NAPI.Marker.CreateMarker(30, CloakroomSpecialPosition, new Vector3(), new Vector3(), 1f, new Color(255, 255, 255, 220));
			CustomColShape.CreateCylinderColShape(StockPosition, 1f, 2f, 0u, ColShapeEnums.FractionPolic, 5);
			NAPI.Marker.CreateMarker(20, StockPosition, new Vector3(), new Vector3(), 1f, new Color(255, 255, 255, 220));
			CustomColShape.CreateCylinderColShape(VehicleBoostPosition, 3f, 5f, 1757u, ColShapeEnums.FractionPolic, 6);
			NAPI.Marker.CreateMarker(44, VehicleBoostPosition, new Vector3(), new Vector3(), 1f, new Color(255, 255, 255, 220), bobUpAndDown: false, 1757u);
			CustomColShape.CreateCylinderColShape(VehicleRepairPosition, 3f, 5f, 0u, ColShapeEnums.FractionPolic, 9);
			NAPI.Marker.CreateMarker(1, new Vector3(VehicleRepairPosition.X, VehicleRepairPosition.Y, (double)VehicleRepairPosition.Z - 1.75), new Vector3(), new Vector3(), 3f, new Color(255, 255, 255, 220));
			NAPI.TextLabel.CreateTextLabel(Main.StringToU16("~w~Ремонт наземного транспорта"), VehicleRepairPosition, 5f, 0.3f, 0, new Color(255, 255, 255));
			PedSecretaryId = NeptuneEvo.PedSystem.Repository.CreateQuest("s_m_y_cop_01", DutyNpcPosition, 86.84936f, 0u, null, ColShapeEnums.FracPolic, "~y~NPC~w~ Офицер Энтони\nДежурный").Value;
			NeptuneEvo.PedSystem.Repository.CreateQuest("s_m_m_fibsec_01", StockNpcPosition, -86.53912f, 0u, null, ColShapeEnums.FracPolic, "~y~NPC~w~ Агент Роберт\nСкладской");
			NeptuneEvo.PedSystem.Repository.CreateQuest("s_f_y_cop_01", new Vector3(447.56714, -987.4361, 30.709473), 48.66172f, 0u, null, ColShapeEnums.CallPoliceMember, "~y~NPC~w~ Офицер Лиса\nВызвать сотрудника");
		}
		catch (Exception ex)
		{
			Log.Write("onResourceStart Exception: " + ex.ToString());
		}
	}

	[Interaction(ColShapeEnums.CallPoliceMember, false, false)]
	public static void OpenCallPoliceMemberDialog(ExtPlayer player, int _)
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
					Trigger.OpenConfirmDialog(player, "CallPoliceMemberDialog", LangFunc.GetText(LangType.Ru, DataName.AreYouWantToCallGov));
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("OpenCallPoliceMemberDialog Exception: " + ex.ToString());
		}
	}

	[Interaction(ColShapeEnums.FracPolic, false, false)]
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
				player.SelectQuest(new PlayerQuestModel("npc_fracpolic", 0, 0, Complete: false, DateTime.Now));
				ClientEvents.client_quest_open(player, index, "npc_fracpolic", 0, 0, 0);
				return;
			}
			FractionData fractionData = player.GetFractionData();
			if (fractionData == null || fractionData.Id != 7)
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

	public static void Performs(ExtPlayer player)
	{
		PoliceEvidenceService.SubmitBag(player);
	}

	public static string OnCallPolice(ExtPlayer player, string reason)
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
			int uuid = characterData.UUID;
			lock (SharedSyncLocks.PoliceStateLock)
			{
				if (PoliceCalls.ContainsKey(uuid))
				{
					return "Вы уже сделали вызов";
				}
			}
			if (Manager.FractionMembersCount(new int[3] { 7, 9, 18 }) == 0)
			{
				return LangFunc.GetText(LangType.Ru, DataName.NoPoliceNear);
			}
			if (characterData.AdminLVL == 0 && DateTime.Now < sessionData.TimingsData.NextCallPolice)
			{
				return LangFunc.GetText(LangType.Ru, DataName.AlreadyCallPolice);
			}
			if (characterData.Unmute > 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouMutedMins, DurationFormat.FromSeconds(characterData.Unmute)), 3000);
				return "К сожалению, мы не можем принять ваш вызов :(";
			}
			sessionData.TimingsData.NextCallPolice = DateTime.Now.AddMinutes(7.0);
			ExtBlip extBlip = (ExtBlip)NAPI.Blip.CreateBlip(0, player.Position, 1f, 70, string.Format("Police Call from {0} [{1}]", (player.Name ?? "").Replace('_', ' '), player.Value), 0, 0f, shortRange: true, 0, 0u);
			extBlip.Transparency = 0;
			string text = PoliceCallTimerId(uuid);
			lock (SharedSyncLocks.PoliceStateLock)
			{
				if (PoliceCalls.ContainsKey(uuid))
				{
					if (extBlip != null && extBlip.Exists)
					{
						extBlip.Delete();
					}
					return "Вы уже сделали вызов";
				}
				PoliceCalls[uuid] = new PoliceCallMark
				{
					Blip = extBlip,
					TimerId = text
				};
			}
			Timers.StartOnce(text, 60000, () =>
			{
				ClearPoliceCallForUuid(uuid);
			}, isnapitask: true);
			foreach (ExtPlayer player2 in NeptuneEvo.Character.Repository.GetPlayers())
			{
				FractionMemberData fractionMemberData = player2.GetFractionMemberData();
				if (fractionMemberData != null && Configs.IsFractionPolic(fractionMemberData.Id))
				{
					ClientEvents.changeBlipAlpha(player2, extBlip, 255);
				}
			}
			Manager.sendFractionMessage(7, "!{#F08080}[F] " + LangFunc.GetText(LangType.Ru, DataName.PoliceCallFrom, player.Name, player.Value, reason), inChat: true);
			Manager.sendFractionMessage(9, "!{#F08080}[F] " + LangFunc.GetText(LangType.Ru, DataName.PoliceCallFrom, player.Name, player.Value, reason), inChat: true);
			Manager.sendFractionMessage(18, "!{#F08080}[F] " + LangFunc.GetText(LangType.Ru, DataName.PoliceCallFrom, player.Name, player.Value, reason), inChat: true);
			if (characterData.Gender)
			{
				Commands.RPChat("sme", player, LangFunc.GetText(LangType.Ru, DataName.HeCallPolice));
			}
			else
			{
				Commands.RPChat("sme", player, LangFunc.GetText(LangType.Ru, DataName.SheCallPolice));
			}
			return "Вызов принят";
		}
		catch (Exception ex)
		{
			Log.Write("OnCallPolice Exception: " + ex.ToString());
		}
		return "Что то не так :-(";
	}

	public static void acceptCall(ExtPlayer player, int id)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			int fractionId = player.GetFractionId();
			if (!sessionData.WorkData.OnDuty && Manager.FractionTypes[fractionId] == FractionsType.Gov)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MustWorkDay), 3000);
				return;
			}
			ExtPlayer playerByID = Main.GetPlayerByID(id);
			Blip blip = null;
			if (playerByID != null && playerByID.IsCharacterData())
			{
				CharacterData characterData = playerByID.GetCharacterData();
				if (characterData != null)
				{
					lock (SharedSyncLocks.PoliceStateLock)
					{
						if (PoliceCalls.TryGetValue(characterData.UUID, out PoliceCallMark value))
						{
							blip = value.Blip;
						}
					}
				}
			}
			if (blip != null && playerByID != null && playerByID.IsCharacterData())
			{
				if (blip.Exists)
				{
					ClientEvents.createWaypoint(player, blip.Position.X, blip.Position.Y);
				}
				if (Configs.IsFractionPolic(fractionId))
				{
					Manager.sendFractionMessage(fractionId, LangFunc.GetText(LangType.Ru, DataName.CallAccept, (player.Name ?? "").Replace("_", " "), playerByID.Value));
					Manager.sendFractionMessage(fractionId, "!{#F08080}[F] " + LangFunc.GetText(LangType.Ru, DataName.CallAccept, (player.Name ?? "").Replace("_", " "), playerByID.Value), inChat: true);
					player.AddTableScore(TableTaskId.Item5);
					NeptuneEvo.Fractions.Progress.Repository.Record(player, "accept_call", 1, $"call:{playerByID.GetUUID()}");
				}
				Notify.Send(playerByID, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouCallAccepted, player.Value), 3000);
			}
			else if (PoliceHouseCalls.ContainsKey(id))
			{
				Blip blip2 = PoliceHouseCalls[id];
				if (blip2 != null && blip2.Exists)
				{
					ClientEvents.changeBlipAlpha(player, blip2, 255);
					ClientEvents.createWaypoint(player, blip2.Position.X, blip2.Position.Y);
				}
				if (Configs.IsFractionPolic(fractionId))
				{
					Manager.sendFractionMessage(fractionId, string.Format("{0} принял вызов из дома №{1}.", (player.Name ?? "").Replace('_', ' '), id));
					Manager.sendFractionMessage(fractionId, "!{#F08080}[F] " + string.Format("{0} принял вызов из дома №{1}", (player.Name ?? "").Replace('_', ' '), id), inChat: true);
					player.AddTableScore(TableTaskId.Item5);
				}
			}
			else if (PoliceCarsCalls.ContainsKey(id))
			{
				Blip blip3 = PoliceCarsCalls[id];
				if (blip3 != null && blip3.Exists)
				{
					ClientEvents.changeBlipAlpha(player, blip3, 255);
					ClientEvents.createWaypoint(player, blip3.Position.X, blip3.Position.Y);
				}
				if (Configs.IsFractionPolic(fractionId))
				{
					Manager.sendFractionMessage(fractionId, string.Format("{0} принял вызов сигнализации машины №{1}.", (player.Name ?? "").Replace('_', ' '), id));
					Manager.sendFractionMessage(fractionId, "!{#F08080}[F] " + string.Format("{0} принял вызов сигнализации машины №{1}", (player.Name ?? "").Replace('_', ' '), id), inChat: true);
					player.AddTableScore(TableTaskId.Item5);
					player.AddTableScore(TableTaskId.Item8);
				}
			}
			else if (PoliceSafesCalls.ContainsKey(id))
			{
				Blip blip4 = PoliceSafesCalls[id];
				if (blip4 != null && blip4.Exists)
				{
					ClientEvents.createWaypoint(player, blip4.Position.X, blip4.Position.Y);
				}
				if (Configs.IsFractionPolic(fractionId))
				{
					Manager.sendFractionMessage(fractionId, (player.Name ?? "").Replace('_', ' ') + " принял вызов по ограблению сейфа.");
					Manager.sendFractionMessage(fractionId, "!{#F08080}[F] " + (player.Name ?? "").Replace('_', ' ') + " принял вызов по ограблению сейфа.", inChat: true);
					player.AddTableScore(TableTaskId.Item5);
					player.AddTableScore(TableTaskId.Item7);
				}
			}
			else
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindCall), 3000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("acceptCall Exception: " + ex.ToString());
		}
	}

	[CustomEvent("clearWantedLvl")]
	public static void clearWantedLvl(ExtPlayer sender, string target)
	{
		if (!InboundArgs.clearWantedLvlArgs.TryParse(new object[1] { target }, out var dto, out var _))
		{
			return;
		}
		target = dto.A0;
		try
		{
			if (!sender.IsCharacterData() || string.IsNullOrEmpty(target))
			{
				return;
			}
			string text = "null";
			ExtPlayer extPlayer = null;
			try
			{
				if (int.TryParse(target, out var result))
				{
					if (!Main.PlayerNames.ContainsKey(result))
					{
						Notify.Send(sender, NotifyType.Error, NotifyPosition.BottomRight, LangFunc.GetText(LangType.Ru, DataName.PassNumberDoesnt), 3000);
						return;
					}
					extPlayer = ExtPlayer.FromPlayer(NAPI.Player.GetPlayerFromName(Main.PlayerNames[result]));
					target = Main.PlayerNames[result];
				}
				else
				{
					target = target.Replace(' ', '_');
					if (!Main.IsKnownPlayerName(target))
					{
						if (!VehicleManager.IsVehicleToNumber(target))
						{
							Notify.Send(sender, NotifyType.Error, NotifyPosition.BottomRight, LangFunc.GetText(LangType.Ru, DataName.CantFindPlayerOrVeh), 3000);
							return;
						}
						text = target;
					}
					else
					{
						extPlayer = ExtPlayer.FromPlayer(NAPI.Player.GetPlayerFromName(target));
					}
				}
			}
			catch
			{
				target = target.Replace(' ', '_');
				if (!Main.IsKnownPlayerName(target))
				{
					if (!VehicleManager.IsVehicleToNumber(target))
					{
						Notify.Send(sender, NotifyType.Error, NotifyPosition.BottomRight, LangFunc.GetText(LangType.Ru, DataName.CantFindPlayerOrVeh), 3000);
						return;
					}
					text = target;
				}
				else
				{
					extPlayer = ExtPlayer.FromPlayer(NAPI.Player.GetPlayerFromName(target));
				}
			}
			if (text.Equals("null"))
			{
				if (extPlayer == null || !Main.PlayerUUIDs.ContainsKey(target))
				{
					if (extPlayer != null)
					{
						Notify.Send(extPlayer, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindMan), 3000);
					}
					return;
				}
				int tauuid = Main.PlayerUUIDs[target];
				if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					_ = 1;
					try
					{
						await using ServerBD db = ServerDb.OpenMain();
						await db.Characters.Where((Characters v) => v.Uuid == tauuid).Set((Expression<Func<Characters, string>>)((Characters v) => v.Wanted), (string)null).UpdateAsync();
					}
					catch (Exception e)
					{
						NeptuneEvo.Debugs.Repository.Exception(e);
					}
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "clearWantedLvl", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Police.cs", 548) != TaskQueueAdmitResult.Accepted)
				{
					Notify.Send(sender, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
				}
				setPlayerWantedLevel(extPlayer, null);
				Notify.Send(sender, NotifyType.Success, NotifyPosition.TopCenter, LangFunc.GetText(LangType.Ru, DataName.YouRemoveWantedPass, target), 3000);
				NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(sender, FractionLogsType.Su, $"Снял розыск с {target} ({tauuid})");
				{
					foreach (ExtPlayer player in NeptuneEvo.Character.Repository.GetPlayers())
					{
						FractionMemberData fractionMemberData = player.GetFractionMemberData();
						if (fractionMemberData != null && (fractionMemberData.Id == 7 || fractionMemberData.Id == 9))
						{
							Trigger.SendChatMessage(player, "!{#FF8C00}" + LangFunc.GetText(LangType.Ru, DataName.RemoveWantedFrom, sender.GetName(), target));
						}
					}
					return;
				}
			}
			lock (SharedSyncLocks.PoliceStateLock)
			{
				if (WantedVehicles.ContainsKey(text))
				{
					WantedVehicles.Remove(text);
					foreach (ExtPlayer player2 in NeptuneEvo.Character.Repository.GetPlayers())
					{
						FractionMemberData fractionMemberData2 = player2.GetFractionMemberData();
						if (fractionMemberData2 != null && Configs.IsFractionPolic(fractionMemberData2.Id))
						{
							ClientEvents.clearVehicleWanted(player2, text);
						}
					}
					Notify.Send(sender, NotifyType.Success, NotifyPosition.TopCenter, LangFunc.GetText(LangType.Ru, DataName.YouRemoveWantedVeh, text), 3000);
					NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(sender, FractionLogsType.Su, "Снял розыск с т/с (" + text + ")");
				}
				else
				{
					Notify.Send(sender, NotifyType.Error, NotifyPosition.BottomRight, LangFunc.GetText(LangType.Ru, DataName.PersonalVehWanted), 3000);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("clearWantedLvl Exception: " + ex.ToString());
		}
	}

	public static void PlayerSoloArrest(ExtPlayer player)
	{
		try
		{
			if (!FunctionsAccess.IsWorking("PlayerSoloArrest"))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.FunctionOffByAdmins), 3000);
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			if (characterData.ArrestTime != 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouAlreadyInPrison), 3000);
			}
			else if (characterData.WantedLVL == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouNotWanted), 3000);
			}
			else if (!Main.IHaveDemorgan(player, withsmg: true) && !Admin.RejectPendingPunishment(player, characterData.UUID))
			{
				AdminVanish.ForceExitIfVanish(player);
				player.Eval("mp.game.audio.playSoundFrontend(-1, \"Mission_Pass_Notify\", \"DLC_HEISTS_GENERAL_FRONTEND_SOUNDS\", true);");
				int num = ((characterData.WantedLVL.Level >= 5) ? 3600 : (characterData.WantedLVL.Level * 10 * 60)) / 4;
				if (num > 3600)
				{
					num = 3600;
				}
				characterData.ArrestTime = NeptuneEvo.Premium.Repository.ApplyPunishmentReduction(player, num);
				if (player.Position.DistanceTo(Sheriff.FirstPrisonPosition) <= 150f)
				{
					characterData.ArrestType = 1;
				}
				else if (player.Position.DistanceTo(Sheriff.FirstPrisonPosition) <= 150f)
				{
					characterData.ArrestType = 2;
				}
				else
				{
					characterData.ArrestType = 0;
				}
				int num2 = characterData.ArrestTime / 60;
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouArrested, num2), 3000);
				string text = characterData.WantedLVL?.Reason ?? "";
				characterData.ArrestInfo = new ArrestInfo
				{
					By = "system",
					Reason = text
				};
				FractionCommands.arrestPlayer(player);
				Manager.sendFractionMessage(7, "!{#FF8C00}[F] " + LangFunc.GetText(LangType.Ru, DataName.PoliceSdalsya, player.Name, num2), inChat: true);
				Manager.sendFractionMessage(18, "!{#FF8C00}[F] " + LangFunc.GetText(LangType.Ru, DataName.PoliceSdalsya, player.Name, num2), inChat: true);
				Manager.sendFractionMessage(9, "!{#FF8C00}[F] " + LangFunc.GetText(LangType.Ru, DataName.PoliceSdalsya, player.Name, num2), inChat: true);
				NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.Arrest, $"{player.Name} ({characterData.UUID}) сдался с поличным и был посажен в КПЗ на {num2} минут.");
				ClientEvents.start_PrisonBar_client(player, "system", text, characterData.ArrestTime);
			}
		}
		catch (Exception ex)
		{
			Log.Write("PlayerSoloArrest Exception: " + ex.ToString());
		}
	}

	public static void TakeIllegalStuff(ExtPlayer player)
	{
		PoliceEvidenceService.SubmitIllegal(player);
	}

	public static void Event_PlayerDeath(ExtPlayer player, ExtPlayer? killer, uint reason)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null && player.GetCharacterData() != null && sessionData.WorkData.OnDuty && sessionData.InCpMode)
			{
				Manager.SetSkin(player);
				sessionData.InCpMode = false;
			}
		}
		catch (Exception ex)
		{
			Log.Write("Event_PlayerDeath Exception: " + ex.ToString());
		}
	}

	[Interaction(ColShapeEnums.FractionPolic, false, false)]
	public static void OnFractionPolic(ExtPlayer player, int interact)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			FractionData fractionData = player.GetFractionData();
			if (fractionData == null || fractionData.Id != 7)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoPolice), 3000);
				return;
			}
			if (interact >= 30 && interact < 30 + LiftPositions.Length)
			{
				if (player.Dimension == 0 && sessionData.Following == null && !player.IsInVehicle)
				{
					ClientEvents.openCityhallLiftMenu(player, 30);
				}
				return;
			}
			if (interact >= 40 && interact < 40 + SecondLiftPositions.Length)
			{
				if (player.Dimension == 0 && sessionData.Following == null && !player.IsInVehicle)
				{
					ClientEvents.openCityhallLiftMenu(player, 40);
				}
				return;
			}
			switch (interact)
			{
			case 1:
				Open(player, -1);
				break;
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
					sessionData.OnFracStock = 7;
					NeptuneEvo.Chars.Repository.LoadOtherItemsData(player, "Fraction", "7", 5, NeptuneEvo.Chars.Repository.InventoryMaxSlots["Fraction"]);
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
			case 9:
			{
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
				Vehicle vehicle = player.Vehicle;
				if (vehicle == null)
				{
					break;
				}
				if (vehicle.Class == 15 || vehicle.Class == 16)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.RepairFlatVeh), 3000);
					break;
				}
				if (DateTime.Now < Main.NextFixcarPoliceVeh)
				{
					long num = Main.NextFixcarPoliceVeh.Ticks - DateTime.Now.Ticks;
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
				ExtVehicle extVehicle = ExtVehicle.FromVehicle(vehicle);
				if (extVehicle == null || !extVehicle.Exists)
				{
					break;
				}
				VehicleLocalData vehicleLocalData = extVehicle.GetVehicleLocalData();
				if (vehicleLocalData != null)
				{
					if (vehicleLocalData.Access == VehicleAccess.Fraction && vehicleLocalData.Fraction == 7)
					{
						Main.NextFixcarPoliceVeh = DateTime.Now.AddMinutes(3.0);
						VehicleManager.RepairCar(extVehicle);
						Commands.RPChat("sme", player, LangFunc.GetText(LangType.Ru, DataName.RepairedVeh));
						Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SucRepairVeh), 3000);
					}
					else
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MustCarPolice), 3000);
					}
				}
				break;
			}
			case 4:
			case 7:
			case 8:
				break;
			}
		}
		catch (Exception ex)
		{
			Log.Write("OnFractionPolic Exception: " + ex.ToString());
		}
	}

	[Interaction(ColShapeEnums.FractionPolicArrest, true, false)]
	public static void InFractionPolicArrest(ExtPlayer player, int index)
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
			Log.Write("InFractionPolicArrest Exception: " + ex.ToString());
		}
	}

	[Interaction(ColShapeEnums.FractionPolicArrest, false, true)]
	public static void OutFractionPolicArrest(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null)
			{
				sessionData.InArrestArea = -1;
				CharacterData characterData = player.GetCharacterData();
				if (characterData != null && characterData.ArrestTime != 0)
				{
					TeleportDetectMonitor.SetEntityPositionWithReset(player, GetPrisonPosition(characterData.UUID));
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("OutFractionPolicArrest Exception: " + ex.ToString());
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

	public static void setPlayerWantedLevel(ExtPlayer player, WantedLevel? wantedlevel)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				if (wantedlevel != null && wantedlevel.Level > 0 && !WantedLevel.IsValidLevel(wantedlevel.Level))
				{
					Log.Write($"setPlayerWantedLevel rejected level={wantedlevel.Level} uuid={characterData.UUID}");
				}
				else if (wantedlevel == null || wantedlevel.Level <= 0)
				{
					characterData.WantedLVL = null;
					Trigger.SetSharedData(player, "WANTED_LEVEL", 0);
					ClientEvents.client_charStore_Wanted(player, 0);
					WantedTrackingService.StopTrackingForTarget(characterData.UUID);
				}
				else
				{
					characterData.WantedLVL = wantedlevel;
					Trigger.SetSharedData(player, "WANTED_LEVEL", wantedlevel.Level);
					ClientEvents.client_charStore_Wanted(player, wantedlevel.Level);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("setPlayerWantedLevel Exception: " + ex.ToString());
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
				if (player.GetFractionId() != 7)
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

	public static Task CheckAndApplyCuffStatusOnLoginAsync(ExtPlayer player)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return Task.CompletedTask;
			}
			int uUID = player.GetUUID();
			if (characterData.DemorganTime > 0)
			{
				DisconnectStatusManager.RemoveDisconnectStatus(uUID);
				return Task.CompletedTask;
			}
			foreach (KeyValuePair<int, (int, int)> item2 in DisconnectStatusManager.GetCuffedByPlayerIdStatus())
			{
				(int, int) value = item2.Value;
				if (value.Item2 != uUID)
				{
					continue;
				}
				int item = value.Item1;
				ExtPlayer playerByUUID = Main.GetPlayerByUUID(item);
				if (playerByUUID != null)
				{
					Log.Write("Applying cuffs to player " + player.Name + " by player " + playerByUUID.Name);
					FractionCommands.SelfCuffCommand2(playerByUUID, player);
					string text = $"Игрок {player.Name} с UUID {uUID} вернулся в игру после отключения. Игрок будет телепортирован к вам или посажен в Т/С если вы находитесь в машине.";
					NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(playerByUUID, 112, text, ServerTime.NowMsk);
					if (playerByUUID.IsInVehicle)
					{
						FractionCommands.CMD_teleport(player, item);
						FractionCommands.playerInCarByServer(playerByUUID, player);
					}
					else
					{
						FractionCommands.CMD_teleport(player, item);
						FractionCommands.targetFollowPlayerServer(playerByUUID, player);
					}
				}
				else
				{
					Log.Write($"CuffedByPlayer with UUID: {item} is not found online.");
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"CheckAndApplyCuffStatusOnLoginAsync Exception: {arg}");
		}
		return Task.CompletedTask;
	}

	[CustomEvent("server.remove.box")]
	public void RemoveBoxCommand(ExtPlayer player, float groundZ = 0f)
	{
		if (!InboundArgs.server_remove_boxArgs.TryParse(new object[1] { groundZ }, out var dto, out var _))
		{
			return;
		}
		groundZ = dto.A0;
		try
		{
			DropBoxOnGround(player, groundZ);
		}
		catch (Exception arg)
		{
			Log.Write($"RemoveBoxCommand Exception: {arg}");
		}
	}

	public void RemoveBox(ExtPlayer player, Vehicle vehicle)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			ExtVehicle extVehicle = ExtVehicle.FromVehicle(vehicle);
			if (sessionData == null || extVehicle == null || !extVehicle.Exists || !player.Exists || player.Dimension != vehicle.Dimension || player.Position.DistanceTo(vehicle.Position) > MaterialSupplyRules.LoadingDistance(extVehicle))
			{
				return;
			}
			int uUID = player.GetUUID();
			if (uUID <= 0 || (BoxLoads.TryGetValue(uUID, out BoxLoad value) && value.InFlight) || MaterialCarryService.TryLoad(player, extVehicle))
			{
				return;
			}
			if (MaterialSupplyRules.IsMajesticFraction(player.GetFractionId()) && (Attachments.HasAttachment(player, Attachments.AttachmentsName.Armybox) || Attachments.HasAttachment(player, Attachments.AttachmentsName.Medbox) || Attachments.HasAttachment(player, Attachments.AttachmentsName.Medboxaz)))
			{
				ItemId crate = (Attachments.HasAttachment(player, Attachments.AttachmentsName.Armybox) ? ItemId.WeaponMaterialCrate : ItemId.MedicalMaterialCrate);
				MaterialCarryService.Acquire(player, crate, player.HasSharedData("PostavkaColshape") && Main.GetSharedData(player, "PostavkaColshape", defaultValue: false), (bool _) =>
				{
				});
				return;
			}
			uint num;
			ItemId itemId;
			int num2;
			if (Attachments.HasAttachment(player, Attachments.AttachmentsName.Armybox))
			{
				num = Attachments.AttachmentsName.Armybox;
				itemId = ItemId.Material;
				num2 = 5000;
			}
			else if (Attachments.HasAttachment(player, Attachments.AttachmentsName.Medboxaz))
			{
				num = Attachments.AttachmentsName.Medboxaz;
				itemId = ItemId.Cocaine;
				num2 = 5;
			}
			else if (Attachments.HasAttachment(player, Attachments.AttachmentsName.Medbox))
			{
				num = Attachments.AttachmentsName.Medbox;
				itemId = ItemId.HealthKit;
				num2 = 25;
			}
			else
			{
				if (!Attachments.HasAttachment(player, Attachments.AttachmentsName.Heavysnipermk2box))
				{
					return;
				}
				num = Attachments.AttachmentsName.Heavysnipermk2box;
				itemId = ItemId.HeavySniperMk2;
				num2 = 1;
			}
			string vehicleToInventory = VehicleManager.GetVehicleToInventory(vehicle.NumberPlate);
			if (value != null && value.Uncertain && (value.Attachment != num || value.DataId != vehicleToInventory))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Предыдущая загрузка ещё не подтверждена. Повторите её у того же транспорта.", 5000);
				return;
			}
			if (itemId == ItemId.Material && (value == null || !value.Uncertain))
			{
				int sharedData = Main.GetSharedData(vehicle, "MATERIAL_COUNT", 0);
				int num3 = Stocks.maxMats(extVehicle);
				int num4 = ((num3 > 0) ? Math.Min(num3, 50000) : 50000);
				if (sharedData + num2 > num4)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"Лимит транспорта: {num4} материалов. Ящик остаётся у вас.", 3000);
					return;
				}
			}
			if (value == null)
			{
				value = new BoxLoad
				{
					OperationKey = $"supply:box:{uUID}:{Guid.NewGuid():N}",
					Attachment = num,
					DataId = vehicleToInventory,
					Tagged = (player.HasSharedData("PostavkaColshape") && Main.GetSharedData(player, "PostavkaColshape", defaultValue: false))
				};
			}
			value.InFlight = true;
			BoxLoads[uUID] = value;
			int value2 = player.Value;
			int sessionGeneration = sessionData.SessionGeneration;
			bool tagged = value.Tagged;
			int maxSlots = vMain.GetMaxSlots(extVehicle);
			int num5 = Stocks.maxMats(extVehicle);
			num5 = ((num5 > 0) ? Math.Min(num5, 50000) : 50000);
			CompleteBoxLoadAsync(value, uUID, value2, sessionGeneration, extVehicle, itemId, num2, tagged, maxSlots, num5);
		}
		catch (Exception arg)
		{
			Log.Write($"RemoveBox: {arg}", nLog.Type.Error);
		}
	}

	private static async Task CompleteBoxLoadAsync(BoxLoad load, int uuid, int playerId, long gen, ExtVehicle vehicle, ItemId item, int count, bool tagged, int maxSlots, int materialLimit)
	{
		InventoryDomainService.ExecuteResult result = null;
		try
		{
			result = await InventoryDomainService.ExecuteAsync(load.OperationKey, "supply_box", uuid, InventoryWriteChannel.OrderedBagKeys(load.DataId), async (MySqlConnection connection, MySqlTransaction tx) =>
			{
				if (item == ItemId.Material && (await ItemLedger.LoadSlotsForUpdateAsync(connection, tx, load.DataId, "vehicle").ConfigureAwait(continueOnCapturedContext: false)).Where((ItemLedger.SlotSnap x) => x.ItemId == 13).Sum((Func<ItemLedger.SlotSnap, long>)((ItemLedger.SlotSnap x) => x.Count)) + count > materialLimit)
				{
					return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:material_limit");
				}
				ItemLedger.CommitPlanResult commitPlanResult = await ItemLedger.TryCommitPlanAsync(connection, tx, load.DataId, "vehicle", item, count, tagged ? "FARMY6789" : "", maxSlots, stack: true, 0).ConfigureAwait(continueOnCapturedContext: false);
				return (Snaps: commitPlanResult.Snaps, ResultJson: commitPlanResult.Ok ? null : ("fail:" + commitPlanResult.Reason));
			}, JsonConvert.SerializeObject(new { load.DataId, item, count, tagged }), recordOperation: true, projectViaOutbox: true).ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (Exception ex)
		{
			Log.Write("Box load receipt=" + load.OperationKey + " type=" + ex.GetType().Name, nLog.Type.Error);
		}
		if (result?.Ok ?? false)
		{
			try
			{
				await InventoryDomainService.ApplyLocalProjectionAsync(result.Snaps).ConfigureAwait(continueOnCapturedContext: false);
			}
			catch (Exception ex2)
			{
				Log.Write("Box load projection receipt=" + load.OperationKey + ": " + ex2.GetType().Name, nLog.Type.Warn);
			}
		}
		await Trigger.RunOnMainThreadAsync(() =>
		{
			load.InFlight = false;
			BoxLoad boxLoad = load;
			int uncertain;
			if (result != null && (result.Error == null || !result.Error.StartsWith("timeout_", StringComparison.Ordinal)))
			{
				InventoryDomainService.ExecuteResult executeResult = result;
				uncertain = (((executeResult == null || !executeResult.Ok) && result?.Error != "no_free_slot" && result?.Error != "material_limit" && result?.Error != "timeout" && result?.Error != "invalid_item") ? 1 : 0);
			}
			else
			{
				uncertain = 1;
			}
			boxLoad.Uncertain = (byte)uncertain != 0;
			InventoryDomainService.ExecuteResult executeResult2 = result;
			if ((executeResult2 != null && executeResult2.Ok) || !load.Uncertain)
			{
				BoxLoads.Remove(uuid);
			}
			if (Trigger.TryResolvePlayer(playerId, gen, requireGeneration: true, out ExtPlayer player) && player.GetUUID() == uuid)
			{
				InventoryDomainService.ExecuteResult executeResult3 = result;
				if (executeResult3 == null || !executeResult3.Ok)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, load.Uncertain ? "Загрузка ещё не подтверждена. Повторите попытку у этого транспорта." : "Не удалось загрузить ящик. Проверьте свободное место в багажнике. Ящик остаётся у вас.", 5000);
				}
				else
				{
					if (Attachments.HasAttachment(player, load.Attachment))
					{
						Attachments.RemoveAttachment(player, load.Attachment);
					}
					Trigger.StopAnimation(player);
					Main.OffAntiAnim(player);
					ClientEvents.OffShowTextPostavka(player);
					if (vehicle.Exists)
					{
						NeptuneEvo.Jobs.Postavka.Repository.UpdateMaterialCountInVehicle(vehicle);
					}
				}
			}
		}, "CompleteBoxLoadAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Police.cs", 1347).ConfigureAwait(continueOnCapturedContext: false);
	}

	[CustomEvent("server.vehicle.load.box")]
	public void LoadBoxToVehicle(ExtPlayer player, ExtVehicle vehicle)
	{
		if (!InboundArgs.server_vehicle_load_boxArgs.TryParse(new object[1] { vehicle }, out var dto, out var _))
		{
			return;
		}
		vehicle = (ExtVehicle)dto.A0;
		try
		{
			if (vehicle == null)
			{
				return;
			}
			if (player.Position.DistanceTo(vehicle.Position) > MaterialSupplyRules.LoadingDistance(vehicle))
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Вы слишком далеко от транспорта", 3000);
				return;
			}
			VehicleLocalData vehicleLocalData = vehicle.GetVehicleLocalData();
			if (vehicleLocalData == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Этот транспорт не поддерживает загрузку ящиков", 3000);
				return;
			}
			if (MaterialCarryService.HasCarry(player))
			{
				MaterialCarryService.TryLoad(player, vehicle);
				return;
			}
			if (MaterialSupplyRules.IsAircraft(vehicle.Model) || MaterialCargoTransfer.IsTransport(vehicle))
			{
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Чтобы взять ящик, откройте через G содержимое багажника и выберите груз.", 4000);
				return;
			}
			if (vehicleLocalData.Access != VehicleAccess.Fraction)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ящики можно загружать только в транспорт фракции", 3000);
				return;
			}
			if (!vehicleLocalData.CanMats && (!MaterialSupplyRules.IsMajesticFraction(player.GetFractionId()) || !vehicleLocalData.CanMedKits))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Этот транспорт не поддерживает материалы", 3000);
				return;
			}
			int fractionId = player.GetFractionId();
			if (fractionId == 0 || vehicleLocalData.Fraction != fractionId)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не состоите в этой фракции", 3000);
				return;
			}
			RemoveBox(player, vehicle);
			if (!MaterialCarryService.HasCarry(player))
			{
				Main.OffAntiAnim(player);
				Trigger.StopAnimation(player);
				ClientEvents.OffShowTextPostavka(player);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"LoadBoxToVehicle Exception: {arg}");
		}
	}

	public void DropBoxOnGround(ExtPlayer player, float groundZ = 0f)
	{
		try
		{
			if (MaterialCarryService.TryDrop(player, groundZ))
			{
				return;
			}
			uint num = 0u;
			uint num2 = 0u;
			string text = "";
			if (Attachments.HasAttachment(player, Attachments.AttachmentsName.Armybox))
			{
				num = Attachments.AttachmentsName.Armybox;
				num2 = NAPI.Util.GetHashKey("prop_box_ammo03a");
				text = "ammobox";
			}
			else if (Attachments.HasAttachment(player, Attachments.AttachmentsName.Medboxaz))
			{
				num = Attachments.AttachmentsName.Medboxaz;
				num2 = NAPI.Util.GetHashKey("mj_prop_addon_medbox");
				text = "medicalboxaz";
			}
			else if (Attachments.HasAttachment(player, Attachments.AttachmentsName.Medbox))
			{
				num = Attachments.AttachmentsName.Medbox;
				num2 = NAPI.Util.GetHashKey("mj_prop_addon_medbox");
				text = "medbox";
			}
			else
			{
				if (!Attachments.HasAttachment(player, Attachments.AttachmentsName.Heavysnipermk2box))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У вас в руках нет ящика", 3000);
					return;
				}
				num = Attachments.AttachmentsName.Heavysnipermk2box;
				num2 = NAPI.Util.GetHashKey("mj_heavy_sniper_mk2_box");
				text = "heavysnipermk2box";
			}
			Attachments.RemoveAttachment(player, num);
			Main.OffAntiAnim(player);
			Trigger.StopAnimation(player);
			ClientEvents.OffShowTextPostavka(player);
			Vector3 position = player.Position;
			Vector3 rotation = player.Rotation;
			Vector3 pos = new Vector3(z: (groundZ == 0f) ? (position.Z - 1f) : groundZ, x: position.X, y: position.Y);
			Vector3 rot = new Vector3(0f, 0f, rotation.Z);
			uint playerDimension = UpdateData.GetPlayerDimension(player);
			GTANetworkAPI.Object boxObj = NAPI.Object.CreateObject(num2, pos, rot, byte.MaxValue, playerDimension);
			Dictionary<string, object> value = new Dictionary<string, object>
			{
				{ "boxType", text },
				{ "boxHash", num },
				{ "pId", player.Value }
			};
			boxObj.SetSharedData("DropData", JsonConvert.SerializeObject(value));
			int boxRemoteId = boxObj.Id;
			lock (SharedSyncLocks.PoliceStateLock)
			{
				DroppedBoxes[boxRemoteId] = num;
			}
			Timers.StartOnce(900000, () =>
			{
				try
				{
					if (boxObj != null && boxObj.Exists)
					{
						lock (SharedSyncLocks.PoliceStateLock)
						{
							DroppedBoxes.Remove(boxRemoteId);
						}
						boxObj.Delete();
					}
				}
				catch
				{
				}
			}, isnapitask: true, "DropBoxOnGround", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Police.cs", 1524);
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы положили ящик на пол", 3000);
		}
		catch (Exception arg)
		{
			NAPI.Util.ConsoleOutput($"DropBoxOnGround Exception: {arg}");
		}
	}

	[CustomEvent("server.pickup.box")]
	public void PickupBox(ExtPlayer player, int objectRemoteId)
	{
		if (!InboundArgs.server_pickup_boxArgs.TryParse(new object[1] { objectRemoteId }, out var dto, out var _))
		{
			return;
		}
		objectRemoteId = dto.A0;
		try
		{
			if (player.GetSessionData() == null || player.GetCharacterData() == null)
			{
				return;
			}
			GTANetworkAPI.Object obj = Entities.Objects.All.FirstOrDefault((GTANetworkAPI.Object o) => o.Id == objectRemoteId);
			if (obj == null || !obj.Exists)
			{
				lock (SharedSyncLocks.PoliceStateLock)
				{
					DroppedBoxes.Remove(objectRemoteId);
				}
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ящик не найден", 3000);
				return;
			}
			if (obj.Dimension != player.Dimension || obj.Position.DistanceTo(player.Position) > 3f)
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Вы слишком далеко от ящика", 3000);
				return;
			}
			if (Attachments.HasAttachment(player, Attachments.AttachmentsName.Armybox) || Attachments.HasAttachment(player, Attachments.AttachmentsName.Medbox) || Attachments.HasAttachment(player, Attachments.AttachmentsName.Medboxaz) || Attachments.HasAttachment(player, Attachments.AttachmentsName.Heavysnipermk2box))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У вас в руках уже есть ящик", 3000);
				return;
			}
			if (player.IsInVehicle)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Нельзя поднять ящик в транспорте", 3000);
				return;
			}
			uint value;
			lock (SharedSyncLocks.PoliceStateLock)
			{
				if (!DroppedBoxes.TryGetValue(objectRemoteId, out value))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Этот ящик нельзя поднять", 3000);
					return;
				}
				DroppedBoxes.Remove(objectRemoteId);
			}
			Attachments.AddAttachment(player, value);
			ClientEvents.ShowTextPostavka(player);
			Trigger.PlayAnimation(player, "anim@heists@box_carry@", "idle", 49);
			if (obj.Exists)
			{
				obj.Delete();
			}
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы подняли ящик", 3000);
		}
		catch (Exception arg)
		{
			NAPI.Util.ConsoleOutput($"PickupBox Exception: {arg}");
		}
	}

	public ExtVehicle? GetClosestVehicle(ExtPlayer player, string vehicleModel)
	{
		return GetClosestVehicle(player, new string[1] { vehicleModel }, float.MaxValue);
	}

	public ExtVehicle? GetClosestVehicle(ExtPlayer player, IEnumerable<string> vehicleModels, float maxDistance)
	{
		ExtVehicle result = null;
		float num = float.MaxValue;
		HashSet<uint> hashSet = new HashSet<uint>();
		foreach (string vehicleModel in vehicleModels)
		{
			if (!string.IsNullOrWhiteSpace(vehicleModel))
			{
				hashSet.Add(NAPI.Util.GetHashKey(vehicleModel));
			}
		}
		if (hashSet.Count == 0)
		{
			return null;
		}
		uint playerDimension = UpdateData.GetPlayerDimension(player);
		Vector3 position = player.Position;
		float num2 = ((maxDistance >= 1.7014117E+38f) ? float.MaxValue : (maxDistance * maxDistance));
		foreach (ExtVehicle item in VehicleWorldSnapshotCache.GetInDimension(playerDimension))
		{
			if (!(item == null) && item.Exists && hashSet.Contains(item.Model))
			{
				float num3 = position.X - item.Position.X;
				float num4 = position.Y - item.Position.Y;
				float num5 = num3 * num3 + num4 * num4;
				if (!(num5 > num2) && num5 < num)
				{
					result = item;
					num = num5;
				}
			}
		}
		return result;
	}

	public void PostavkaStop()
	{
		try
		{
			Manager.sendFractionMessage(1, "!{#F08080}[F] " + LangFunc.GetText(LangType.Ru, DataName.SendStartPostavkaCrime), inChat: true);
			Manager.sendFractionMessage(3, "!{#F08080}[F] " + LangFunc.GetText(LangType.Ru, DataName.SendStartPostavkaCrime), inChat: true);
			Manager.sendFractionMessage(4, "!{#F08080}[F] " + LangFunc.GetText(LangType.Ru, DataName.SendStartPostavkaCrime), inChat: true);
			Manager.sendFractionMessage(2, "!{#F08080}[F] " + LangFunc.GetText(LangType.Ru, DataName.SendStartPostavkaCrime), inChat: true);
			Manager.sendFractionMessage(5, "!{#F08080}[F] " + LangFunc.GetText(LangType.Ru, DataName.SendStartPostavkaCrime), inChat: true);
			Manager.sendFractionMessage(12, "!{#F08080}[F] " + LangFunc.GetText(LangType.Ru, DataName.SendStartPostavkaCrime), inChat: true);
			Manager.sendFractionMessage(11, "!{#F08080}[F] " + LangFunc.GetText(LangType.Ru, DataName.SendStartPostavkaCrime), inChat: true);
			Manager.sendFractionMessage(13, "!{#F08080}[F] " + LangFunc.GetText(LangType.Ru, DataName.SendStartPostavkaCrime), inChat: true);
			Manager.sendFractionMessage(10, "!{#F08080}[F] " + LangFunc.GetText(LangType.Ru, DataName.SendStartPostavkaCrime), inChat: true);
			Manager.sendFractionMessage(7, "!{#F08080}[F] " + LangFunc.GetText(LangType.Ru, DataName.SendStartPostavkaGOS), inChat: true);
			Manager.sendFractionMessage(18, "!{#F08080}[F] " + LangFunc.GetText(LangType.Ru, DataName.SendStartPostavkaGOS), inChat: true);
			Manager.sendFractionMessage(9, "!{#F08080}[F] " + LangFunc.GetText(LangType.Ru, DataName.SendStartPostavkaGOS), inChat: true);
			Manager.sendFractionMessage(14, "!{#F08080}[F] " + LangFunc.GetText(LangType.Ru, DataName.SendStartPostavkaGOS), inChat: true);
			Manager.sendFractionMessage(8, "!{#F08080}[F] " + LangFunc.GetText(LangType.Ru, DataName.SendStartPostavkaGOS), inChat: true);
			Manager.sendFractionMessage(6, "!{#F08080}[F] " + LangFunc.GetText(LangType.Ru, DataName.SendStartPostavkaGOS), inChat: true);
		}
		catch (Exception ex)
		{
			NAPI.Util.ConsoleOutput("PostavkaStop Exception: " + ex.ToString());
		}
	}

	[Interaction(ColShapeEnums.Postavka, false, false)]
	public void Postavo4ka(ExtPlayer player)
	{
		try
		{
			if (!ContainerSpawn.GlobalVariables.isPostavkaStarted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Поставка сейчас не идёт", 3000);
			}
			else if (Attachments.HasAttachment(player, Attachments.AttachmentsName.Armybox) || Attachments.HasAttachment(player, Attachments.AttachmentsName.Medbox) || Attachments.HasAttachment(player, Attachments.AttachmentsName.Medboxaz) || Attachments.HasAttachment(player, Attachments.AttachmentsName.Heavysnipermk2box))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У вас в руках уже есть ящик", 3000);
			}
			else if (!MaterialSupplyRules.CanParticipate(player))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы должны состоять во фракции", 3000);
			}
			else
			{
				if (!NeptuneEvo.Fractions.SupplyRequests.Repository.CanPickUpAtPier(player))
				{
					return;
				}
				if (ContainerSpawn.GlobalVariables.containers.Count == 0)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ящики закончились", 3000);
					return;
				}
				ContainerBoxesSpawner container = ContainerSpawn.GlobalVariables.containers[0];
				if (container == null || !container.TryConsumeBox())
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ящики закончились", 3000);
				}
				else if (!MaterialCarryService.Acquire(player, MaterialSupplyRules.Crate(ContainerSpawn.GlobalVariables.MaterialType), tagged: true, (bool ok) =>
				{
					if (!ok)
					{
						if (ContainerSpawn.GlobalVariables.containers.Contains(container))
						{
							container.ReturnBox();
						}
					}
					else if (ContainerSpawn.GlobalVariables.containers.Contains(container))
					{
						ContainerSpawn.GlobalVariables.totalBoxCount++;
						ContainerSpawn.GlobalVariables.UpdatePostavkaCounter();
						int num = ContainerSpawn.GlobalVariables.containers.Sum((ContainerBoxesSpawner x) => x.GetRemainingBoxesCount());
						if (ContainerSpawn.GlobalVariables.totalBoxCount >= ContainerSpawn.GlobalVariables.maxTotalBoxCount && num == 0)
						{
							ContainerSpawn.GlobalVariables.isPostavkaStarted = false;
							ContainerSpawn.GlobalVariables.ResetPostavkaVisuals();
							PostavkaStop();
							NeptuneEvo.Fractions.SupplyRequests.Repository.OnPierPhaseComplete();
						}
					}
				}, NeptuneEvo.Fractions.SupplyRequests.Repository.ActiveRequestId))
				{
					container.ReturnBox();
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("Postavo4ka Exception: " + ex.ToString());
		}
	}
}
