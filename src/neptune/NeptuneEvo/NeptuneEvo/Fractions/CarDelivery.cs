using System;
using System.Collections.Generic;
using GTANetworkAPI;
using Localization;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Players.Phone.Messages;
using NeptuneEvo.Table.Tasks.Models;
using NeptuneEvo.Table.Tasks.Player;
using NeptuneEvo.Utils;
using NeptuneEvo.Utils.Sync;
using NeptuneEvo.VehicleData.LocalData;
using NeptuneEvo.VehicleData.LocalData.Models;
using Redage.SDK;

namespace NeptuneEvo.Fractions;

internal class CarDelivery : Script
{
	private static readonly nLog Log = new nLog("Fractions.CrimeMissions");

	private static readonly VehicleAccess[] PoliceDeliveryAccesses = new VehicleAccess[3]
	{
		VehicleAccess.DeliveryGang,
		VehicleAccess.DeliveryMafia,
		VehicleAccess.DeliveryBike
	};

	private static readonly VehicleAccess[] GangDeliveryAccesses = new VehicleAccess[1] { VehicleAccess.DeliveryGang };

	private static readonly VehicleAccess[] MafiaDeliveryAccesses = new VehicleAccess[2]
	{
		VehicleAccess.DeliveryMafia,
		VehicleAccess.DeliveryBike
	};

	private static uint[] GangsVehiclesHashes = new uint[15]
	{
		3609690755u, 3005245074u, 2391954683u, 1039032026u, 1221512915u, 1909141499u, 3286105550u, 906642318u, 1337041428u, 80636076u,
		142944341u, 3505073125u, 3900892662u, 3039514899u, 736902334u
	};

	private static Color[] GangsVehiclesColors = new Color[15]
	{
		new Color(0, 0, 0),
		new Color(0, 0, 0),
		new Color(250, 250, 250),
		new Color(200, 0, 0),
		new Color(250, 250, 250),
		new Color(250, 250, 250),
		new Color(0, 0, 200),
		new Color(80, 80, 80),
		new Color(0, 0, 0),
		new Color(230, 90, 0),
		new Color(250, 250, 250),
		new Color(0, 0, 250),
		new Color(80, 80, 80),
		new Color(250, 250, 250),
		new Color(0, 200, 0)
	};

	private static uint[] MafiaVehiclesHashes = new uint[3] { 2112052861u, 121658888u, 904750859u };

	private static uint[] BikerVehiclesHashes = new uint[3] { 2112052861u, 121658888u, 904750859u };

	private static Dictionary<int, DateTime> NextDelivery = new Dictionary<int, DateTime>
	{
		{
			1,
			DateTime.Now
		},
		{
			2,
			DateTime.Now
		},
		{
			3,
			DateTime.Now
		},
		{
			4,
			DateTime.Now
		},
		{
			5,
			DateTime.Now
		},
		{
			10,
			DateTime.Now
		},
		{
			11,
			DateTime.Now
		},
		{
			12,
			DateTime.Now
		},
		{
			13,
			DateTime.Now
		},
		{
			16,
			DateTime.Now
		}
	};

	private static Dictionary<string, bool> VehicleBlipStates = new Dictionary<string, bool>();

	public static Vector3[] GangStartDelivery = new Vector3[5]
	{
		new Vector3(480.9385, -1302.576, 29.12353),
		new Vector3(963.87665, -1830.8271, 32.302399),
		new Vector3(1046.85, -2527.6365, 29.302507),
		new Vector3(-96.573555, -1798.9694, 29.994211),
		new Vector3(-256.2868, -1518.6655, 32.560461)
	};

	public static string[] GangStartDeliveryNames = new string[5] { "Джексон Грин", "Люк Миллер", "Виатт Адамсон", "Дэмиан Моралез", "Саймон Родригез" };

	public static Vector3[] GangSpawnAutos = new Vector3[16]
	{
		new Vector3(814.4807, -747.8201, 26.8163),
		new Vector3(711.6686, -895.5933, 23.6463),
		new Vector3(731.1492, -1291.567, 26.3728),
		new Vector3(-451.0398, -1691.584, 19.04522),
		new Vector3(-559.7632, -1802.013, 22.71108),
		new Vector3(-702.673, -1138.601, 10.7008),
		new Vector3(331.2978, -996.9423, 29.30805),
		new Vector3(295.5413, -1203.21, 29.24488),
		new Vector3(198.8274, -1244.367, 29.34067),
		new Vector3(-478.4023, -757.7425, 35.46944),
		new Vector3(-313.0926, -771.1686, 34.05299),
		new Vector3(-151.8391, -1030.047, 27.3617),
		new Vector3(1000.476, -1532.942, 29.95521),
		new Vector3(969.8792, -1647.465, 29.93223),
		new Vector3(987.3099, -1832.049, 31.16065),
		new Vector3(1265.665, -2563.195, 42.91005)
	};

	public static Vector3[] GangSpawnAutosRot = new Vector3[16]
	{
		new Vector3(-0.1028762, -6.507742E-05, 185.9321),
		new Vector3(-0.03887018, 4.864606, 267.9159),
		new Vector3(0.001559988, 0.06757163, 88.61029),
		new Vector3(-0.4639261, 0.1743369, 164.3215),
		new Vector3(0.1674757, -0.3905835, 331.478),
		new Vector3(0.03815498, 0.0097493, 43.03497),
		new Vector3(-2.474918, 0.1015807, 181.4881),
		new Vector3(0.6146746, 1.624031, 177.8676),
		new Vector3(0.197663, 0.6434172, 85.07928),
		new Vector3(0.02163176, 0.1697985, 88.46164),
		new Vector3(-0.1381722, 0.07952184, 160.3685),
		new Vector3(-0.01273972, 0.0547189, 165.6741),
		new Vector3(0.002720123, -6.338181, 86.91882),
		new Vector3(-5.582367, -0.02341981, 179.5117),
		new Vector3(-0.353688, -1.634855, 354.2626),
		new Vector3(1.573582, 3.525663, 284.0478)
	};

	public static Dictionary<int, Vector3> MafiaStartDelivery = new Dictionary<int, Vector3>
	{
		{
			10,
			new Vector3(1463.797, 1128.923, 114.3969)
		},
		{
			11,
			new Vector3(-1505.2701, 78.29957, 55.54115)
		},
		{
			12,
			new Vector3(-3052.4504, 156.69458, 11.5868435)
		},
		{
			13,
			new Vector3(-1912.2527, 2027.3801, 140.73929)
		}
	};

	private static Dictionary<int, Vector3> MafiaStartDeliveryRot = new Dictionary<int, Vector3>
	{
		{
			10,
			new Vector3(1.19556, 0.2941337, 91.12183)
		},
		{
			11,
			new Vector3(-0.02024388, 0.4382547, 198.8489)
		},
		{
			12,
			new Vector3(0.0, 0.0, 177.61)
		},
		{
			13,
			new Vector3(-0.3686997, -0.2600957, 286.0435)
		}
	};

	public static Vector3[] GangEndDelivery = new Vector3[10]
	{
		new Vector3(-829.0149, -1263.8926, 4.7003767),
		new Vector3(-1242.06, -258.6279, 38.754628),
		new Vector3(-452.39337, 289.41064, 82.85052),
		new Vector3(-71.827614, 211.1988, 96.21683),
		new Vector3(953.3633, -106.82494, 74.05306),
		new Vector3(1100.892, -786.5164, 57.960098),
		new Vector3(1263.9592, -2565.2368, 42.50573),
		new Vector3(323.00296, 267.766, 104.01977),
		new Vector3(-1380.3353, -652.29315, 28.483521),
		new Vector3(-620.63153, -1130.3458, 21.878213)
	};

	public static Vector3[] MafiaEndDelivery = new Vector3[12]
	{
		new Vector3(-1834.286, 4692.507, 0.6031599),
		new Vector3(-2658.842, 2533.021, 1.898514),
		new Vector3(3304.526, 5401.26, 13.62714),
		new Vector3(2834.238, -724.9515, 0.6343195),
		new Vector3(1413.24, 3647.831, 33.24832),
		new Vector3(-1132.995, 2697.909, 18.37682),
		new Vector3(828.0319, -3206.071, 4.78082),
		new Vector3(-337.131, -2462.448, 4.880634),
		new Vector3(1642.278, 4837.864, 40.90576),
		new Vector3(616.3151, 2799.022, 40.80243),
		new Vector3(-1237.381, -1403.953, 3.844509),
		new Vector3(1378.693, -2077.05, 50.87856)
	};

	private static Vector3 PoliceEndDelivery = new Vector3(494.50607, -974.8495, 27.454813);

	private static readonly int[] GangColShapeToFraction = new int[5] { 5, 3, 4, 2, 1 };

	private static List<int> usedSpawnIndexes = new List<int>();

	public static bool TryClaimDeliveryPayout(VehicleLocalData vehicleLocalData, VehicleAccess[] expectedAccesses, out ExtPlayer? whosVeh, int? requiredEnd = null)
	{
		whosVeh = null;
		if (vehicleLocalData == null || expectedAccesses == null || expectedAccesses.Length == 0)
		{
			return false;
		}
		lock (vehicleLocalData)
		{
			bool flag = false;
			for (int i = 0; i < expectedAccesses.Length; i++)
			{
				if (vehicleLocalData.Access == expectedAccesses[i])
				{
					flag = true;
					break;
				}
			}
			if (!flag)
			{
				return false;
			}
			if (requiredEnd.HasValue)
			{
				if (vehicleLocalData.DeliveryData.End != requiredEnd.Value)
				{
					return false;
				}
				if (DateTime.Now < vehicleLocalData.DeliveryData.DataEnd)
				{
					return false;
				}
			}
			whosVeh = vehicleLocalData.DeliveryData?.WhosVeh;
			vehicleLocalData.Access = VehicleAccess.None;
			vehicleLocalData.DeliveryData = new NeptuneEvo.VehicleData.LocalData.Models.DeliveryData();
			return true;
		}
	}

	[ServerEvent(Event.ResourceStart)]
	public void Event_ResourceStart()
	{
		if (ServerBootCoordinator.DeferResourceStart("NeptuneEvo.Fractions.CarDelivery.Event_ResourceStart", () =>
		{
			Event_ResourceStart();
		}))
		{
			return;
		}
		try
		{
			int num = 0;
			Vector3[] gangStartDelivery = GangStartDelivery;
			foreach (Vector3 vector in gangStartDelivery)
			{
				CustomColShape.CreateCylinderColShape(vector, 2f, 3f, NAPI.GlobalDimension, ColShapeEnums.CrimeGang, num);
				NAPI.TextLabel.CreateTextLabel("~w~" + GangStartDeliveryNames[num], vector, 5f, 0.4f, 0, new Color(255, 255, 255), entitySeethrough: true, NAPI.GlobalDimension);
				num++;
			}
			num = 0;
			foreach (KeyValuePair<int, Vector3> item in MafiaStartDelivery)
			{
				CustomColShape.CreateCylinderColShape(item.Value, 3f, 3f, NAPI.GlobalDimension, ColShapeEnums.CrimeMafia, item.Key);
				NAPI.Marker.CreateMarker(1, item.Value - new Vector3(0.0, 0.0, 2.7), new Vector3(), new Vector3(), 3f, new Color(255, 0, 0, 220), bobUpAndDown: false, NAPI.GlobalDimension);
				NAPI.TextLabel.CreateTextLabel("~w~Взять миссию по доставке", item.Value, 5f, 0.4f, 0, new Color(255, 255, 255));
			}
			CustomColShape.CreateCylinderColShape(PoliceEndDelivery, 3f, 4f, NAPI.GlobalDimension, ColShapeEnums.PoliceDropDelivery);
			NAPI.Marker.CreateMarker(39, PoliceEndDelivery - new Vector3(0f, 0f, 0.05f), new Vector3(), new Vector3(0f, 0f, 125.6615f), 1f, new Color(255, 255, 255, 220), bobUpAndDown: false, NAPI.GlobalDimension);
			num = 0;
			gangStartDelivery = GangEndDelivery;
			foreach (Vector3 vector2 in gangStartDelivery)
			{
				CustomColShape.CreateCylinderColShape(vector2, 5f, 3f, NAPI.GlobalDimension, ColShapeEnums.GangEndDelivery, num);
				NAPI.Marker.CreateMarker(39, vector2 + new Vector3(0f, 0f, 1.05f), new Vector3(), new Vector3(), 1f, new Color(255, 255, 255, 220), bobUpAndDown: false, NAPI.GlobalDimension);
				num++;
			}
			num = 0;
			gangStartDelivery = MafiaEndDelivery;
			foreach (Vector3 vector3 in gangStartDelivery)
			{
				CustomColShape.CreateCylinderColShape(vector3, 5f, 3f, NAPI.GlobalDimension, ColShapeEnums.MafiaEndDelivery, num);
				NAPI.Marker.CreateMarker(39, vector3 + new Vector3(0f, 0f, 1.05f), new Vector3(), new Vector3(), 1f, new Color(255, 255, 255, 220), bobUpAndDown: false, NAPI.GlobalDimension);
				num++;
			}
		}
		catch (Exception ex)
		{
			Log.Write("Event_ResourceStart Exception: " + ex.ToString());
		}
	}

	[Interaction(ColShapeEnums.PoliceDropDelivery, true, false)]
	public static void InPoliceDropDelivery(ExtPlayer player)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || !player.IsInVehicle || player.Vehicle == null)
			{
				return;
			}
			ExtVehicle extVehicle = ExtVehicle.FromVehicle(player.Vehicle);
			if (extVehicle == null)
			{
				return;
			}
			VehicleLocalData vehicleLocalData = extVehicle.GetVehicleLocalData();
			if (vehicleLocalData == null || !TryClaimDeliveryPayout(vehicleLocalData, PoliceDeliveryAccesses, out ExtPlayer whosVeh))
			{
				return;
			}
			int value = extVehicle.Value;
			VehicleStreaming.DeleteVehicle(extVehicle);
			SessionData sessionData = whosVeh?.GetSessionData();
			if (sessionData != null)
			{
				sessionData.DeliveryData.Vehicle = null;
				ClientEvents.client_delivery_gangzone_remove(whosVeh);
			}
			EconomyGrants.EnqueueCharacterCredit($"crime:arrestCar:{characterData.UUID}:v{value}", "crime", "arrest_car", characterData.UUID, 45000000L, "arrestCar");
			GameLog.Money("server", $"player({characterData.UUID})", 45000000L, "arrestCar");
			FractionData fractionData = player.GetFractionData();
			if (fractionData != null)
			{
				lock (Manager.GetStockLock(fractionData.Id))
				{
					fractionData.Money += 5000000L;
				}
				GameLog.Money("server", $"frac({fractionData.Id})", 5000000L, "arrestCar");
			}
			ClientEvents.remove_blip_delivery(player);
			foreach (ExtPlayer player2 in NeptuneEvo.Character.Repository.GetPlayers())
			{
				FractionMemberData fractionMemberData = player2.GetFractionMemberData();
				if (fractionMemberData != null && (fractionMemberData.Id == 7 || fractionMemberData.Id == 18 || fractionMemberData.Id == 9))
				{
					ClientEvents.remove_blip_delivery(player2);
				}
			}
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы арестовали машину", 3000);
		}
		catch (Exception ex)
		{
			Log.Write("InPoliceDropDelivery Exception: " + ex.ToString());
		}
	}

	[Interaction(ColShapeEnums.GangEndDelivery, true, false)]
	public static void InGangEndDelivery(ExtPlayer player, int index)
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
			if (fractionData == null || !player.IsInVehicle || player.Vehicle == null)
			{
				return;
			}
			ExtVehicle extVehicle = ExtVehicle.FromVehicle(player.Vehicle);
			if (extVehicle == null)
			{
				return;
			}
			VehicleLocalData vehicleLocalData = extVehicle.GetVehicleLocalData();
			if (vehicleLocalData == null)
			{
				return;
			}
			ExtPlayer whosVeh;
			if (vehicleLocalData.Access == VehicleAccess.DeliveryGang && vehicleLocalData.DeliveryData.End == index && DateTime.Now < vehicleLocalData.DeliveryData.DataEnd)
			{
				TimeSpan timeSpan = vehicleLocalData.DeliveryData.DataEnd - DateTime.Now;
				int num = (int)timeSpan.TotalHours;
				int minutes = timeSpan.Minutes;
				string text = ((num > 0) ? $"через {num} ч. {minutes} мин." : $"через {minutes} мин.");
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Попробуйте чуть позже (" + text + ")", 5000);
			}
			else if (TryClaimDeliveryPayout(vehicleLocalData, GangDeliveryAccesses, out whosVeh, index))
			{
				int value = extVehicle.Value;
				VehicleStreaming.DeleteVehicle(extVehicle);
				sessionData.DeliveryData.Point = -1;
				sessionData.DeliveryData.Vehicle = null;
				ClientEvents.client_delivery_gangzone_remove(player);
				EconomyGrants.EnqueueCharacterCredit($"crime:dropCar:{characterData.UUID}:v{value}", "crime", "drop_car", characterData.UUID, 25000000L, "dropCar");
				GameLog.Money("server", $"player({characterData.UUID})", 25000000L, "dropCar");
				lock (Manager.GetStockLock(fractionData.Id))
				{
					fractionData.Money += 5000000L;
				}
				GameLog.Money("server", $"frac({fractionData.Id})", 5000000L, "dropCar");
				Trigger.SendChatMessage(player, "Сдача машины: !{#00FF00}25000000$ ~w~тебе в карман и !{#00FF00}5000000$ ~w~в общак банды. (" + ServerTime.FormatPlayer(ServerTime.NowMsk) + ")");
				player.AddTableScore(TableTaskId.Item27);
			}
		}
		catch (Exception ex)
		{
			Log.Write("InGangEndDelivery Exception: " + ex.ToString());
		}
	}

	[Interaction(ColShapeEnums.MafiaEndDelivery, true, false)]
	public static void InMafiaEndDelivery(ExtPlayer player, int index)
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
			if (fractionData == null || !player.IsInVehicle || player.Vehicle == null)
			{
				return;
			}
			ExtVehicle extVehicle = ExtVehicle.FromVehicle(player.Vehicle);
			if (extVehicle == null)
			{
				return;
			}
			VehicleLocalData vehicleLocalData = extVehicle.GetVehicleLocalData();
			if (vehicleLocalData == null)
			{
				return;
			}
			ExtPlayer whosVeh;
			if ((vehicleLocalData.Access == VehicleAccess.DeliveryMafia || vehicleLocalData.Access == VehicleAccess.DeliveryBike) && vehicleLocalData.DeliveryData.End == index && DateTime.Now < vehicleLocalData.DeliveryData.DataEnd)
			{
				TimeSpan timeSpan = vehicleLocalData.DeliveryData.DataEnd - DateTime.Now;
				int num = (int)timeSpan.TotalHours;
				int minutes = timeSpan.Minutes;
				string text = ((num > 0) ? $"через {num} ч. {minutes} мин." : $"через {minutes} мин.");
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Попробуйте чуть позже (" + text + ")", 5000);
			}
			else if (TryClaimDeliveryPayout(vehicleLocalData, MafiaDeliveryAccesses, out whosVeh, index))
			{
				int value = extVehicle.Value;
				VehicleStreaming.DeleteVehicle(extVehicle);
				sessionData.DeliveryData.Point = -1;
				sessionData.DeliveryData.Vehicle = null;
				int num2 = Convert.ToInt32(EconomyConfig.MafAntiCheatarDelivery / 2);
				EconomyGrants.EnqueueCharacterCredit($"crime:mafiaDrop:{characterData.UUID}:v{value}", "crime", "mafia_drop", characterData.UUID, num2, "dropCar");
				lock (Manager.GetStockLock(fractionData.Id))
				{
					fractionData.Money += num2;
				}
				GameLog.Money("server", $"frac({fractionData.Id})", num2, "dropCar");
				Trigger.SendChatMessage(player, "Сдача фургона: !{#00FF00}" + num2 + "$ ~w~были отправлены в общак группировки и еще столько же тебе в карман. (" + ServerTime.FormatPlayer(ServerTime.NowMsk) + ")");
				player.AddTableScore(TableTaskId.Item27);
			}
		}
		catch (Exception ex)
		{
			Log.Write("InMafiaEndDelivery Exception: " + ex.ToString());
		}
	}

	[ServerEvent(Event.PlayerEnterVehicle)]
	public void Event_PlayerEnterVehicle(ExtPlayer player, Vehicle vehicle, sbyte seat)
	{
		try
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
			if (sessionData == null || player.GetCharacterData() == null)
			{
				return;
			}
			VehicleLocalData vehicleLocalData = extVehicle.GetVehicleLocalData();
			if (vehicleLocalData == null)
			{
				return;
			}
			int fractionId = player.GetFractionId();
			switch (vehicleLocalData.Access)
			{
			case VehicleAccess.DeliveryGang:
			{
				if (Configs.IsFractionPolic(fractionId))
				{
					ClientEvents.createWaypoint(player, PoliceEndDelivery.X, PoliceEndDelivery.Y);
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Отвезите машину в полицейский участок", 3000);
					ExtPlayer whosVeh = vehicleLocalData.DeliveryData.WhosVeh;
					if (whosVeh != null)
					{
						ClientEvents.client_delivery_gangzone_remove(whosVeh);
					}
					{
						foreach (ExtPlayer player2 in NeptuneEvo.Character.Repository.GetPlayers())
						{
							FractionMemberData fractionMemberData = player2.GetFractionMemberData();
							if (fractionMemberData != null && (fractionMemberData.Id == 7 || fractionMemberData.Id == 18 || fractionMemberData.Id == 9))
							{
								UpdateVehicleBlipAsync(player2, extVehicle);
								VehicleLocalData? vehicleLocalData2 = extVehicle.GetVehicleLocalData();
								if (vehicleLocalData2 != null && vehicleLocalData2.Access == VehicleAccess.DeliveryGang)
								{
									extVehicle.SetSharedData("isTicket", true);
									sessionData.IsTicketRender = true;
									ClientEvents.client_ticket_addRender(player2);
								}
							}
						}
						break;
					}
				}
				if (fractionId != vehicleLocalData.DeliveryData.Fraction)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoDostup), 3000);
					VehicleManager.WarpPlayerOutOfVehicle(player);
					break;
				}
				int end2 = vehicleLocalData.DeliveryData.End;
				vehicleLocalData.DeliveryData.JStage = true;
				ClientEvents.createWaypoint(player, GangEndDelivery[end2].X, GangEndDelivery[end2].Y);
				sessionData.DeliveryData.Point = end2;
				Trigger.SendChatMessage(player, "Если вдруг Вы сбили точку доставки, то напишите в чат /mypoint");
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Доставьте машину в точку, отмеченную на карте", 3000);
				foreach (ExtPlayer player3 in NeptuneEvo.Character.Repository.GetPlayers())
				{
					FractionMemberData fractionMemberData2 = player3.GetFractionMemberData();
					if (fractionMemberData2 != null && (fractionMemberData2.Id == 7 || fractionMemberData2.Id == 18 || fractionMemberData2.Id == 9))
					{
						UpdateVehicleBlipAsync(player3, extVehicle);
						VehicleLocalData? vehicleLocalData3 = extVehicle.GetVehicleLocalData();
						if (vehicleLocalData3 != null && vehicleLocalData3.Access == VehicleAccess.DeliveryGang)
						{
							extVehicle.SetSharedData("isTicket", true);
							sessionData.IsTicketRender = true;
							ClientEvents.client_ticket_addRender(player3);
						}
					}
				}
				ClientEvents.client_delivery_gangzone_remove(player);
				break;
			}
			case VehicleAccess.DeliveryMafia:
			case VehicleAccess.VZH:
			{
				int fractionId2 = player.GetFractionId();
				if (Stocks.matsCoords.ContainsKey(fractionId2))
				{
					Vector3 vector = Stocks.matsCoords[fractionId2];
					ClientEvents.createWaypoint(player, vector.X, vector.Y);
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Доставьте это авто на склад фракции", 3000);
				}
				break;
			}
			case VehicleAccess.DeliveryBike:
			{
				if (Configs.IsFractionPolic(fractionId))
				{
					ClientEvents.createWaypoint(player, PoliceEndDelivery.X, PoliceEndDelivery.Y);
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Отвезите машину в полицейский участок", 3000);
					break;
				}
				if (fractionId != vehicleLocalData.DeliveryData.Fraction)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoDostup), 3000);
					VehicleManager.WarpPlayerOutOfVehicle(player);
					break;
				}
				int end = vehicleLocalData.DeliveryData.End;
				vehicleLocalData.DeliveryData.JStage = true;
				ClientEvents.createWaypoint(player, MafiaEndDelivery[end].X, MafiaEndDelivery[end].Y);
				sessionData.DeliveryData.Point = end;
				Trigger.SendChatMessage(player, "Если вдруг Вы сбили точку доставки, то напишите в чат /mypoint");
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Доставьте машину в точку, отмеченную на карте", 3000);
				break;
			}
			case VehicleAccess.School:
			case VehicleAccess.Tank:
			case VehicleAccess.Event:
				break;
			}
		}
		catch (Exception ex)
		{
			Log.Write("Event_PlayerEnterVehicle Exception: " + ex.ToString());
		}
	}

	public static void Event_PlayerDisconnected(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null && player.IsCharacterData())
			{
				ClientEvents.client_delivery_gangzone_remove(player);
				ExtVehicle vehicle = sessionData.DeliveryData.Vehicle;
				if (vehicle != null)
				{
					VehicleStreaming.DeleteVehicle(vehicle);
					sessionData.DeliveryData.Vehicle = null;
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("Event_PlayerDisconnected Exception: " + ex.ToString());
		}
	}

	[Interaction(ColShapeEnums.CrimeGang, false, false)]
	public static void OnCrimeGang(ExtPlayer player, int index)
	{
		try
		{
			int fractionId = player.GetFractionId();
			if (Manager.FractionTypes[fractionId] == FractionsType.Gangs && index >= 0 && index < GangColShapeToFraction.Length && fractionId == GangColShapeToFraction[index])
			{
				Manager.OpenFractionSM(player, "gang");
			}
		}
		catch (Exception ex)
		{
			Log.Write("OnCrimeGang Exception: " + ex.ToString());
		}
	}

	[Interaction(ColShapeEnums.CrimeMafia, false, false)]
	public static void OnCrimeMafia(ExtPlayer player, int id)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null && !player.IsInVehicle && player.GetFractionId() == id)
			{
				sessionData.OnMafiaID = id;
				Manager.OpenFractionSM(player, "mafia");
			}
		}
		catch (Exception ex)
		{
			Log.Write("OnCrimeMafia Exception: " + ex.ToString());
		}
	}

	[Interaction(ColShapeEnums.CrimeBiker, false, false)]
	public static void OnCrimeBiker(ExtPlayer player, int id)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null && !player.IsInVehicle && player.GetFractionId() == id)
			{
				sessionData.OnBikerID = id;
				Manager.OpenFractionSM(player, "biker");
			}
		}
		catch (Exception ex)
		{
			Log.Write("OnCrimeBiker Exception: " + ex.ToString());
		}
	}

	public static void Event_gangMission(ExtPlayer player, int id)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			int fractionId = player.GetFractionId();
			if (!NextDelivery.ContainsKey(fractionId))
			{
				NextDelivery[fractionId] = DateTime.MinValue;
			}
			if ((uint)id > 1u)
			{
				return;
			}
			if (DateTime.Now < NextDelivery[fractionId])
			{
				TimeSpan timeSpan = NextDelivery[fractionId] - DateTime.Now;
				int num = (int)timeSpan.TotalHours;
				int minutes = timeSpan.Minutes;
				string text = ((num > 0) ? $"через {num} ч. {minutes} мин." : $"через {minutes} мин.");
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Попробуйте позже (" + text + ")", 5000);
				return;
			}
			if (sessionData.DeliveryData.Vehicle != null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы должны сначала доставить предыдущую машину", 3000);
				return;
			}
			if (GangHitman.IsBusyWithGangMission(player))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.HitmanMissionBusy), 3000);
				return;
			}
			if (!sessionData.DeliveryData.TryBeginSpawn())
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы должны сначала доставить предыдущую машину", 3000);
				return;
			}
			try
			{
				if (CreateAndTrackDeliveryVehicle(player, sessionData) == null)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ошибка создания транспорта. Попробуйте позже", 3000);
					Log.Write("Failed to create delivery vehicle in Event_gangMission");
				}
			}
			finally
			{
				sessionData.DeliveryData.FinishSpawn();
			}
		}
		catch (Exception ex)
		{
			Log.Write("Event_gangMission Exception: " + ex.ToString());
		}
	}

	private static ExtVehicle? CreateAndTrackDeliveryVehicle(ExtPlayer player, SessionData sessionData)
	{
		if (!Trigger.IsOnMainThread)
		{
			return Trigger.RunOnMainThreadAsync(() => CreateAndTrackDeliveryVehicle(player, sessionData), "CreateAndTrackDeliveryVehicle", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\CrimeMissions.cs", 748).ConfigureAwait(continueOnCapturedContext: false).GetAwaiter()
				.GetResult();
		}
		int fractionId = player.GetFractionId();
		Color[] array = new Color[3]
		{
			new Color(255, 255, 0),
			new Color(0, 255, 0),
			new Color(0, 0, 255)
		};
		int num = ThreadSafeRandom.Next(0, GangsVehiclesHashes.Length);
		uint model = GangsVehiclesHashes[num];
		string numberPlate = "XXXXXX";
		Vector3 randomSpawnPosition = GetRandomSpawnPosition();
		ExtVehicle extVehicle = VehicleStreaming.CreateVehicle(model, new Vector3(randomSpawnPosition.X, randomSpawnPosition.Y, randomSpawnPosition.Z), 0f, 0, 0, numberPlate, byte.MaxValue, locked: true, engine: false, 0u, 100, -1, cm: false, cd: false, cmk: false, "NONE", VehicleAccess.DeliveryGang);
		if (extVehicle == null || !extVehicle.Exists)
		{
			Log.Write("Failed to create vehicle for delivery.");
			return null;
		}
		string text = BusinessManager.GetVehInfoData(extVehicle.Model.ToString())?.name ?? extVehicle.Model.ToString();
		sessionData.DeliveryData.Vehicle = extVehicle;
		Color color = (extVehicle.CustomSecondaryColor = (extVehicle.CustomPrimaryColor = array[ThreadSafeRandom.Next(0, array.Length)]));
		var anon = new
		{
			x = extVehicle.Position.X,
			y = extVehicle.Position.Y,
			z = extVehicle.Position.Z
		};
		TeleportDetectMonitor.ArmServerTeleport(player);
		ClientEvents.client_delivery_gangzone_create(player, anon.x, anon.y, anon.z, 145, 1);
		ClientEvents.createWaypoint(player, randomSpawnPosition.X, randomSpawnPosition.Y);
		VehicleLocalData vehicleLocalData = extVehicle.GetVehicleLocalData();
		if (vehicleLocalData == null)
		{
			return null;
		}
		NeptuneEvo.VehicleData.LocalData.Models.DeliveryData deliveryData = vehicleLocalData.DeliveryData;
		deliveryData.End = ThreadSafeRandom.Next(0, GangEndDelivery.Length);
		deliveryData.Fraction = fractionId;
		deliveryData.DataEnd = DateTime.Now.AddSeconds(extVehicle.Position.DistanceTo(GangEndDelivery[deliveryData.End]) / 100f * 2f);
		deliveryData.JStage = false;
		deliveryData.WhosVeh = player;
		sessionData.DeliveryData.Vehicle = extVehicle;
		NextDelivery[fractionId] = DateTime.Now.AddMinutes(5.0);
		string colorNameFromHex = GetColorNameFromHex(ColorToHex(color));
		string text2 = "модель машины: " + text + ", цвет: " + colorNameFromHex + ", номерные знаки: " + extVehicle.NumberPlate;
		string format = "Привет, вот некая информация которая тебе поможет для угона авто, для того что бы взломать авто вам понадобится Отмычка для замков. Найти транспортное средство можно по синему кругу на карте. Информация о транспортном средстве: " + text2;
		NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(player, 99999999, LangFunc.GetText(format), ServerTime.NowMsk);
		return extVehicle;
	}

	public static string ColorToHex(Color color)
	{
		return $"#{color.Red:X2}{color.Green:X2}{color.Blue:X2}";
	}

	public static string GetColorNameFromHex(string hexColor)
	{
		string result = "Неизвестный цвет";
		switch (hexColor.ToUpper())
		{
		case "#000000":
			result = "Черный";
			break;
		case "#FFFFFF":
			result = "Белый";
			break;
		case "#FF0000":
			result = "Красный";
			break;
		case "#00FF00":
			result = "Зеленый";
			break;
		case "#0000FF":
			result = "Синий";
			break;
		case "#FFFF00":
			result = "Желтый";
			break;
		case "#FF00FF":
			result = "Фиолетовый";
			break;
		case "#00FFFF":
			result = "Голубой";
			break;
		case "#800000":
			result = "Темно-красный";
			break;
		case "#808080":
			result = "Серый";
			break;
		}
		return result;
	}

	private static Vector3 GetRandomSpawnPosition()
	{
		if (GangSpawnAutos == null || GangSpawnAutos.Length == 0)
		{
			throw new Exception("GangSpawnAutos array is not initialized or empty.");
		}
		if (usedSpawnIndexes.Count >= GangSpawnAutos.Length)
		{
			usedSpawnIndexes.Clear();
		}
		int num = ThreadSafeRandom.Next(0, GangSpawnAutos.Length);
		int num2 = 0;
		while (usedSpawnIndexes.Contains(num) && num2 < 100)
		{
			num = ThreadSafeRandom.Next(0, GangSpawnAutos.Length);
			num2++;
		}
		if (num2 >= 100)
		{
			usedSpawnIndexes.Clear();
			num = ThreadSafeRandom.Next(0, GangSpawnAutos.Length);
		}
		usedSpawnIndexes.Add(num);
		return GangSpawnAutos[num];
	}

	private static void UpdateVehicleBlipAsync(ExtPlayer player, ExtVehicle vehicle)
	{
		string key = $"{player.Value}_{vehicle.Value}";
		if (!VehicleBlipStates.ContainsKey(key))
		{
			VehicleBlipStates[key] = false;
		}
		UpdateVehicleBlipLoop(player, vehicle);
	}

	private static void UpdateVehicleBlipLoop(ExtPlayer player, ExtVehicle vehicle)
	{
		string key = $"{player.Value}_{vehicle.Value}";
		Trigger.SetMainTask(() =>
		{
			try
			{
				if (!Main.SafeEntityExists(player) || !Main.SafeEntityExists(vehicle))
				{
					if (VehicleBlipStates.ContainsKey(key) && VehicleBlipStates[key])
					{
						ClientEvents.remove_blip_delivery(player);
						VehicleBlipStates.Remove(key);
					}
				}
				else
				{
					Vector3 position = player.Position;
					Vector3 position2 = vehicle.Position;
					float num = position.DistanceTo(position2);
					bool flag = VehicleBlipStates.ContainsKey(key) && VehicleBlipStates[key];
					if (num <= 100f)
					{
						if (!flag)
						{
							ClientEvents.create_blip_delivery(player, position2.X, position2.Y, position2.Z);
							VehicleBlipStates[key] = true;
						}
						else
						{
							ClientEvents.update_blip_delivery(player, position2.X, position2.Y, position2.Z);
						}
					}
					else if (flag)
					{
						ClientEvents.remove_blip_delivery(player);
						VehicleBlipStates[key] = false;
					}
					Timers.StartOnce(1000, () =>
					{
						Trigger.SetMainTask(() =>
						{
							UpdateVehicleBlipLoop(player, vehicle);
						}, "UpdateVehicleBlipLoop", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\CrimeMissions.cs", 975);
					}, isnapitask: true, "UpdateVehicleBlipLoop", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\CrimeMissions.cs", 975);
				}
			}
			catch (Exception ex)
			{
				Log.Write("UpdateVehicleBlipLoop Exception: " + ex.ToString());
				if (VehicleBlipStates.ContainsKey(key) && VehicleBlipStates[key])
				{
					try
					{
						ClientEvents.remove_blip_delivery(player);
						VehicleBlipStates.Remove(key);
						return;
					}
					catch
					{
						return;
					}
				}
			}
		}, "UpdateVehicleBlipLoop", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\CrimeMissions.cs", 934);
	}

	public static void Event_mafiaMission(ExtPlayer player, int id)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || player.IsInVehicle)
			{
				return;
			}
			int onMafiaID = sessionData.OnMafiaID;
			if (onMafiaID == -1 || player.Position.DistanceTo(MafiaStartDelivery[onMafiaID]) > 6f)
			{
				return;
			}
			int fractionId = player.GetFractionId();
			if (!NextDelivery.ContainsKey(fractionId) || DateTime.Now < NextDelivery[fractionId])
			{
				string msg = "Попробуйте позже";
				if (NextDelivery.ContainsKey(fractionId) && DateTime.Now < NextDelivery[fractionId])
				{
					TimeSpan timeSpan = NextDelivery[fractionId] - DateTime.Now;
					int num = (int)timeSpan.TotalHours;
					int minutes = timeSpan.Minutes;
					string text = ((num > 0) ? $"через {num} ч. {minutes} мин." : $"через {minutes} мин.");
					msg = "Попробуйте позже (" + text + ")";
				}
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, msg, 5000);
			}
			else if (sessionData.DeliveryData.Vehicle != null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы должны сначала доставить предыдущую машину", 3000);
			}
			else
			{
				if (id < 0 || id > 2)
				{
					return;
				}
				uint model = MafiaVehiclesHashes[0];
				string text2 = "";
				switch (id)
				{
				default:
					return;
				case 0:
					text2 = "оружием";
					break;
				case 1:
					text2 = "деньгами";
					model = MafiaVehiclesHashes[1];
					break;
				case 2:
					text2 = "трупами";
					model = MafiaVehiclesHashes[2];
					break;
				}
				if (sessionData.DeliveryData.TryBeginSpawn())
				{
					try
					{
						ExtVehicle extVehicle = VehicleStreaming.CreateVehicle(model, MafiaStartDelivery[onMafiaID] + new Vector3(0f, 0f, 1f), MafiaStartDeliveryRot[onMafiaID].Z, 0, 0, "xxxxx", byte.MaxValue, locked: false, engine: false, 0u, 100, -1, cm: false, cd: false, cmk: false, "NONE", VehicleAccess.DeliveryMafia);
						if (!(extVehicle == null))
						{
							extVehicle.CustomPrimaryColor = new Color(0, 0, 0);
							extVehicle.CustomSecondaryColor = new Color(0, 0, 0);
							int num2 = ThreadSafeRandom.Next(0, 12);
							VehicleLocalData vehicleLocalData = extVehicle.GetVehicleLocalData();
							if (vehicleLocalData != null)
							{
								NeptuneEvo.VehicleData.LocalData.Models.DeliveryData deliveryData = vehicleLocalData.DeliveryData;
								deliveryData.End = num2;
								deliveryData.Fraction = fractionId;
								deliveryData.DataEnd = DateTime.Now.AddSeconds(extVehicle.Position.DistanceTo(MafiaEndDelivery[num2]) / 100f * 2f);
								deliveryData.JStage = false;
								deliveryData.WhosVeh = player;
								sessionData.DeliveryData.Point = num2;
								sessionData.DeliveryData.Vehicle = extVehicle;
								VehicleStreaming.SetEngineState(extVehicle, status: true);
								NextDelivery[fractionId] = DateTime.Now.AddMinutes(5.0);
								Trigger.SendChatMessage(player, "Если вдруг Вы сбили координаты машины, то напишите в чат /mypoint");
								Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Вы получили фургон с " + text2 + " для транспортировки. Отвезите его в указанное на карте место", 3000);
								player.AddTableScore(TableTaskId.Item27);
								ClientEvents.createWaypoint(player, MafiaEndDelivery[num2].X, MafiaEndDelivery[num2].Y);
								VehicleManager.SafeSetIntoVehicle(player, extVehicle);
							}
						}
						return;
					}
					finally
					{
						sessionData.DeliveryData.FinishSpawn();
					}
				}
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы должны сначала доставить предыдущую машину", 3000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("Event_mafiaMission Exception: " + ex.ToString());
		}
	}
}
