using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using GTANetworkAPI;
using Localization;
using NeptuneEvo.Character;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Fractions;
using NeptuneEvo.Fractions.Progress;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Utils.Sync;
using NeptuneEvo.VehicleData.LocalData;
using NeptuneEvo.VehicleData.LocalData.Models;
using Redage.SDK;

namespace NeptuneEvo.Core;

internal class Hijacking : Script
{
	private class HijackState
	{
		public readonly string Receipt = Guid.NewGuid().ToString("N");

		public int OwnerUuid;

		public int OwnerGeneration;

		public ExtVehicle? Veh;

		public Marker? Marker;

		public ExtColShape? DeliveryShape;

		public string? Number;
	}

	private static readonly ConcurrentDictionary<int, HijackState> States = new ConcurrentDictionary<int, HijackState>();

	private static nLog Log = new nLog("HIJACKING");

	private static List<int> Colors = new List<int> { 0, 134, 44, 125, 70, 123, 20, 89 };

	private static List<string> ColorsName = new List<string> { "Черный", "Белый", "Красный", "Зеленый", "Голубой", "Оранжевый", "Серый", "Желтый" };

	private static List<Vector3> SpawnPosition = new List<Vector3>
	{
		new Vector3(286.05154, 150.3633, 104.24346),
		new Vector3(330.34653, 163.18925, 103.52409),
		new Vector3(232.6546, 116.872345, 102.778946),
		new Vector3(220.87799, 174.18686, 105.44652),
		new Vector3(91.448, 183.54625, 104.74335),
		new Vector3(371.45947, 266.818, 103.20544),
		new Vector3(394.11493, 111.21666, 102.04925),
		new Vector3(453.72995, 118.20008, 99.1958),
		new Vector3(1143.2651, -478.33295, 66.345535),
		new Vector3(1162.377, -464.15692, 66.8199),
		new Vector3(1133.3479, -423.77744, 66.668236),
		new Vector3(1135.971, -403.5186, 67.22695),
		new Vector3(1145.1654, -392.61932, 67.29094),
		new Vector3(1060.662, -775.9393, 58.4231),
		new Vector3(1016.9659, -760.40546, 58.146816),
		new Vector3(-1180.8954, -368.5742, 36.74158),
		new Vector3(-1255.1271, -389.60645, 37.46727),
		new Vector3(-1254.5638, -389.105, 42.97005),
		new Vector3(-1212.7767, -376.84772, 48.46921),
		new Vector3(-1255.7703, -385.4172, 48.469948),
		new Vector3(-1230.3757, -386.29276, 53.969997),
		new Vector3(-1223.2935, -382.49347, 59.46494),
		new Vector3(-1201.4923, -361.35278, 59.464905),
		new Vector3(-1376.3784, -449.17993, 34.65544),
		new Vector3(-1389.9889, -483.21893, 31.770359),
		new Vector3(-1521.7712, -419.1343, 35.619625),
		new Vector3(-1528.6445, -426.84088, 35.619717),
		new Vector3(-1455.7185, -385.45804, 38.500748),
		new Vector3(-1277.4507, -1356.7175, 4.482589),
		new Vector3(-1274.2908, -1364.6027, 4.4804626),
		new Vector3(-1182.4229, -1483.8151, 4.5577383),
		new Vector3(-1186.6853, -1490.6162, 4.5573874),
		new Vector3(-1190.4403, -1503.9343, 4.5510426),
		new Vector3(-1129.54, -1609.3094, 4.576397),
		new Vector3(-1125.4401, -1614.0461, 4.58424),
		new Vector3(-1108.3134, -1633.2437, 4.7936516)
	};

	private static List<Vector3> SpawnRotation = new List<Vector3>
	{
		new Vector3(-0.7785859, 0.010205129, -110.00212),
		new Vector3(1.3986064, 0.05890426, 70.33218),
		new Vector3(0.28896704, -0.08269749, -20.097967),
		new Vector3(-0.670204, -0.24243982, -114.55817),
		new Vector3(2.581168, -0.81041247, 160.24596),
		new Vector3(0.6689477, 0.28677288, -20.07758),
		new Vector3(-2.8246896, -0.0073503503, -110.85293),
		new Vector3(3.2780187, -0.093480885, 70.418915),
		new Vector3(0.17576467, 4.322993, -105.39578),
		new Vector3(-0.3770248, -2.3164847, 166.11703),
		new Vector3(0.2723467, 0.0010786763, -12.972105),
		new Vector3(0.22374266, -0.009463847, -81.37421),
		new Vector3(-1.681152, -0.6623257, 56.484688),
		new Vector3(-0.46088597, 0.04107991, -4.3239517),
		new Vector3(0.3122588, 1.3114654, -137.47433),
		new Vector3(-3.0044188, -0.67643714, 94.60416),
		new Vector3(0.22024153, 0.013342908, -59.59641),
		new Vector3(0.21109882, 0.017326994, -59.8096),
		new Vector3(0.2917024, 0.00070767157, 30.018764),
		new Vector3(0.251202, 0.022468926, -60.387352),
		new Vector3(0.3121692, 0.0011496327, 29.630611),
		new Vector3(0.2957245, 0.0020774712, 28.633995),
		new Vector3(0.28412458, 0.0059589054, 91.791626),
		new Vector3(0.19809473, -0.0010329528, -142.94626),
		new Vector3(0.2129345, -0.0013305064, 8.473756),
		new Vector3(0.272394, -0.017957807, -132.0792),
		new Vector3(0.26339287, 0.019783981, -127.95651),
		new Vector3(0.15271392, 6.2903, -55.42914),
		new Vector3(0.24015626, 0.0146592725, -70.41437),
		new Vector3(0.26142162, 0.004809133, -72.67287),
		new Vector3(0.20912634, 0.017892322, 123.368034),
		new Vector3(0.24573226, 0.012875013, 124.844635),
		new Vector3(0.4428138, -0.012769597, -53.71847),
		new Vector3(0.2664922, 0.022358516, -54.408436),
		new Vector3(-0.07327878, 0.520644, -53.451378),
		new Vector3(-1108.3134, -1633.2437, 4.7936516)
	};

	public static bool TryReturnVehicle(ExtPlayer officer, ExtVehicle vehicle)
	{
		if (PoliceInteractionService.CanInteract(officer) && vehicle.Exists && vehicle.Dimension == officer.Dimension && !(officer.Position.DistanceTo(vehicle.Position) > 5f))
		{
			VehicleLocalData vehicleLocalData = vehicle.GetVehicleLocalData();
			if (vehicleLocalData != null && vehicleLocalData.Occupants.Count <= 0)
			{
				KeyValuePair<int, HijackState> match = States.FirstOrDefault((KeyValuePair<int, HijackState> entry) => entry.Value.Veh == vehicle);
				if (match.Value == null || !States.TryRemove(match.Key, out HijackState state))
				{
					return false;
				}
				ClearDeliveryCheckpoint(state);
				VehicleStreaming.DeleteVehicle(vehicle);
				ExtPlayer extPlayer = NeptuneEvo.Character.Repository.GetPlayers().FirstOrDefault((ExtPlayer player) => player.Value == match.Key && player.GetUUID() == state.OwnerUuid && player.GetSessionData()?.SessionGeneration == state.OwnerGeneration);
				if (extPlayer != null)
				{
					if (extPlayer.HasData("VEHICLE_ONEMS"))
					{
						Timers.Stop(extPlayer.GetData<string>("VEHICLE_ONEMS"));
					}
					extPlayer.ResetData("HijackingPlayer");
					extPlayer.ResetData("VEHICLE_ONEMS");
					extPlayer.ResetData("VEHICLE_ONEMSTIMER");
					ClientEvents.BlipsHijacking(extPlayer, false, 0f, 0f, 0f);
					Notify.Send(extPlayer, NotifyType.Warning, NotifyPosition.BottomCenter, "Угнанный автомобиль возвращён владельцу полицией", 5000);
				}
				NeptuneEvo.Fractions.Progress.Repository.Record(officer, "return_hijacker_veh", 1, "hijack:" + state.Receipt);
				Notify.Send(officer, NotifyType.Success, NotifyPosition.BottomCenter, "Угнанный автомобиль возвращён владельцу", 5000);
				return true;
			}
		}
		return false;
	}

	private static void ClearDeliveryCheckpoint(HijackState state)
	{
		if (state == null)
		{
			return;
		}
		if (state.Marker != null)
		{
			try
			{
				state.Marker.Delete();
			}
			catch
			{
			}
			state.Marker = null;
		}
		if (!(state.DeliveryShape != null))
		{
			return;
		}
		try
		{
			if (state.DeliveryShape.Exists)
			{
				CustomColShape.DeleteColShape(state.DeliveryShape);
			}
		}
		catch
		{
		}
		state.DeliveryShape = null;
	}

	private static void ClearState(ExtPlayer player, bool deleteVehicle)
	{
		if (player == null || !States.TryRemove(player.Value, out HijackState value) || value == null)
		{
			return;
		}
		ClearDeliveryCheckpoint(value);
		if (deleteVehicle && value.Veh != null)
		{
			try
			{
				if (value.Veh.Exists)
				{
					value.Veh.Delete();
				}
			}
			catch
			{
			}
		}
		value.Veh = null;
	}

	public static void StartHijacking(ExtPlayer player)
	{
		try
		{
			if (player.HasData("HijackingPlayer") || States.ContainsKey(player.Value))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы уже взяли заказ на угон авто.", 3000);
				return;
			}
			if (GangHitman.IsBusyWithGangMission(player))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.HitmanMissionBusy), 3000);
				return;
			}
			int index = ThreadSafeRandom.Next(0, 36);
			int num = ThreadSafeRandom.Next(0, 4);
			int num2 = ThreadSafeRandom.Next(150, 200);
			int num3 = ThreadSafeRandom.Next(150, 200);
			int index2 = ThreadSafeRandom.Next(0, 8);
			string text = (from b in BusinessManager.VehInfosData
				where b.Value.salon == BusinessManager.AutoSaloType.Passenger
				where b.Value.price > 0
				select b.Key).ToList()[num];
			string text2 = VehicleManager.GenerateNumber();
			Vector3 vector = SpawnPosition[index];
			ExtVehicle extVehicle = VehicleStreaming.CreateVehicle(NAPI.Util.GetHashKey(text), vector, SpawnRotation[index].Z, Colors[index2], Colors[index2], text2, byte.MaxValue, locked: false, engine: true, 0u, 50);
			if (!(extVehicle == null))
			{
				ClientEvents.BlipsHijacking(player, true, (vector + new Vector3(num2, num3, num)).X, (vector + new Vector3(num2, num3, num)).Y, (vector + new Vector3(num2, num3, num)).Z);
				extVehicle.SetData("Hijacking", value: true);
				VehicleStreaming.SetEngineState(extVehicle, status: false);
				States[player.Value] = new HijackState
				{
					Veh = extVehicle,
					Number = text2,
					OwnerUuid = player.GetUUID(),
					OwnerGeneration = (player.GetSessionData()?.SessionGeneration ?? 0)
				};
				player.SetData("HijackingPlayer", value: true);
				NAPI.Data.SetEntityData(player, "VEHICLE_ONEMSTIMER", 0);
				NAPI.Data.SetEntityData(player, "VEHICLE_ONEMS", Timers.Start(1000, () =>
				{
					timer_playerStartHikacking(player);
				}, isnapitask: true, "StartHijacking", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Hijacking.cs", 148));
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы взяли заказ на угон авто. Теперь едьте и найдите его.", 3000);
				player.SendChatMessage("Сейчас тебе придется угнать авто марки - !{#9898e6}" + text + " ~w~с номером - !{#9898e6}" + text2 + ".~w~ Цвет - " + ColorsName[index2] + ".");
				player.SendChatMessage("Чтобы взломать замок зажигания: !{#9898e6} /hacking");
			}
		}
		catch (Exception ex)
		{
			Log.Write("StartHijacking : " + ex.Message);
		}
	}

	private static void timer_playerStartHikacking(ExtPlayer player)
	{
		try
		{
			if (!(player == null) && player.Exists && player.HasData("VEHICLE_ONEMS"))
			{
				if (!((NAPI.Data.GetEntityData(player, "VEHICLE_ONEMSTIMER") > 1800) ? true : false) || !player.HasData("HijackingPlayer"))
				{
					NAPI.Data.SetEntityData(player, "VEHICLE_ONEMSTIMER", NAPI.Data.GetEntityData(player, "VEHICLE_ONEMSTIMER") + 1);
					return;
				}
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы не успели сдать авто вовремя.", 3000);
				ClearState(player, deleteVehicle: true);
				ClientEvents.BlipsHijacking(player, false, new Vector3().X, new Vector3().Y, new Vector3().Z);
				player.ResetData("HijackingPlayer");
				player.ResetData("VEHICLE_ONEMSTIMER");
				player.ResetData("VEHICLE_ONEMS");
			}
		}
		catch (Exception ex)
		{
			Log.Write("exitVehicleTimer: " + ex.Message);
		}
	}

	public static void Event_OnPlayerDisconnected(ExtPlayer player)
	{
		try
		{
			if (player == null || (!player.HasData("HijackingPlayer") && !States.ContainsKey(player.Value)))
			{
				return;
			}
			ClearState(player, deleteVehicle: true);
			try
			{
				player.ResetData("HijackingPlayer");
				ClientEvents.BlipsHijacking(player, false, new Vector3().X, new Vector3().Y, new Vector3().Z);
			}
			catch
			{
			}
		}
		catch (Exception ex)
		{
			Log.Write("PlayerDisconnected: " + ex.Message, nLog.Type.Error);
		}
	}

	[Command("hacking")]
	public static void CMD_HackingCarAsync(ExtPlayer player)
	{
		if (!player.IsInVehicle || player.Vehicle == null || !States.TryGetValue(player.Value, out HijackState value) || value?.Veh == null || !value.Veh.Exists || !player.HasData("HijackingPlayer") || !player.Vehicle.HasData("Hijacking") || player.Vehicle.Handle != value.Veh.Handle)
		{
			return;
		}
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null || sessionData.LastPointTime > DateTime.Now)
		{
			return;
		}
		sessionData.LastPointTime = DateTime.Now.AddMilliseconds(8000.0);
		int value2 = ThreadSafeRandom.Next(1, 4);
		Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Вы начали взлом авто!", 3000);
		int hijackPlayerId = player.Value;
		int hijackGen = sessionData.SessionGeneration;
		Timers.StartOnce(5000, () =>
		{
			Trigger.SetMainTask(() =>
			{
				if (Trigger.TryResolvePlayer(hijackPlayerId, hijackGen, requireGeneration: true, out ExtPlayer player2) && States.TryGetValue(player2.Value, out HijackState value3) && value3 != null)
				{
					if (value2 == 2)
					{
						ExtVehicle extVehicle = ((player2.Vehicle != null) ? ExtVehicle.FromVehicle(player2.Vehicle) : null);
						if (extVehicle != null && extVehicle.Exists)
						{
							VehicleStreaming.SetEngineState(extVehicle, status: true);
						}
						Notify.Send(player2, NotifyType.Success, NotifyPosition.BottomCenter, "Доставьте автомобиль в гараж отмеченный на GPS", 3000);
						Vector3 vector = new Vector3(1540.4772, 6336.3423, 22.955172);
						ClearDeliveryCheckpoint(value3);
						value3.Marker = NAPI.Marker.CreateMarker(1, vector, new Vector3(), new Vector3(), 5f, new Color(163, 131, 188));
						value3.DeliveryShape = CustomColShape.CreateCylinderColShape(vector, 5f, 2f, 0u, ColShapeEnums.HijackingCar);
						ClientEvents.createWaypoint(player2, vector.X, vector.Y);
						ClientEvents.BlipsHijacking(player2, false, new Vector3().X, new Vector3().Y, new Vector3().Z);
					}
					else
					{
						Notify.Send(player2, NotifyType.Error, NotifyPosition.BottomCenter, "У Вас не получилось завести машину", 3000);
					}
				}
			}, "CMD_HackingCarAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Hijacking.cs", 220);
		}, isnapitask: true, "CMD_HackingCarAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Hijacking.cs", 220);
	}

	[Interaction(ColShapeEnums.HijackingCar, false, false)]
	public static void EnterCheckpoint(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || sessionData.LastPointTime > DateTime.Now || !player.IsInVehicle || player.Vehicle == null || !States.TryGetValue(player.Value, out HijackState value) || value?.Veh == null || !value.Veh.Exists || !player.Vehicle.HasData("Hijacking") || player.Vehicle.Handle != value.Veh.Handle || !States.TryRemove(player.Value, out HijackState value2) || value2 == null)
			{
				return;
			}
			sessionData.LastPointTime = DateTime.Now.AddMilliseconds(15000.0);
			int num = 1000000 * ThreadSafeRandom.Next(0, 12) + ThreadSafeRandom.Next(100000, 900000);
			int uUID = player.GetUUID();
			if (num > 0 && uUID > 0)
			{
				string businessId = value2.Number ?? "nopalate";
				EconomyGrants.EnqueueCharacterCredit(EconomyRewardTicks.BuildReceiptKey("hijacking", "deliver", uUID, uUID, businessId), "hijacking", "deliver", uUID, num, "hijacking_deliver");
			}
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Вы успешно довезли авто и получили {num}$.", 3000);
			Sounds.PlayLocal(player, "hijackers/win", new SoundData
			{
				volume = 0.5
			});
			ExtVehicle veh = value2.Veh;
			value2.Veh = null;
			player.ResetData("HijackingPlayer");
			ClearDeliveryCheckpoint(value2);
			ClientEvents.BlipsHijacking(player, false, new Vector3().X, new Vector3().Y, new Vector3().Z);
			VehicleManager.WarpPlayerOutOfVehicle(player);
			if (!(veh != null) || !veh.Exists)
			{
				return;
			}
			try
			{
				veh.Delete();
			}
			catch
			{
			}
		}
		catch (Exception ex)
		{
			Log.Write("EnterCheckpoint: " + ex.Message, nLog.Type.Error);
		}
	}
}
