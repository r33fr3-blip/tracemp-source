using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using GTANetworkAPI;
using Localization;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.CustomEvents.Generated.Payloads;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.PedSystem;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Quests.Models;
using NeptuneEvo.VehicleData.LocalData;
using NeptuneEvo.VehicleData.LocalData.Models;
using NeptuneEvo.VehicleData.Models;
using Redage.SDK;

namespace NeptuneEvo.VehicleModel;

public class AirAutoRoom : Script
{
	public static readonly nLog Log = new nLog("VehicleModel.AirAutoRoom");

	private static List<string> AirCarList = new List<string>
	{
		"akula", "annihilator", "annihilator2", "buzzard", "buzzard2", "cargobob", "cargobob2", "cargobob3", "cargobob4", "conada",
		"frogger", "frogger2", "havok", "hunter", "maverick", "savage", "seasparrow", "seasparrow2", "seasparrow3", "skylift",
		"supervolito", "supervolito2", "swift", "swift2", "valkyrie", "valkyrie2", "volatus", "ah6"
	};

	public static Vector3 NpcBuyPosition = new Vector3(-984.06104, -2640.343, 13.985016);

	private static float NpcBuyRotation = 151.12376f;

	public static Vector3 NpcSpawnPosition = new Vector3(-750.6089, -1510.7106, 5.003792);

	private static float NpcSpawnRotation = -22.12805f;

	public static string NpcName = "npc_airshop";

	private static int SelectAirPosition;

	private static List<(Vector3, Vector3)> AirPositions = new List<(Vector3, Vector3)>
	{
		(new Vector3(-721.88293, -1472.1182, 5.000522), new Vector3(0.00595103, 0.055604856, 139.42119)),
		(new Vector3(-762.0474, -1453.6086, 5.0005232), new Vector3(0.01658115, 0.055898327, 140.61893)),
		(new Vector3(-745.70825, -1433.6156, 5.0005226), new Vector3(0.00092068175, 0.05345805, 140.28339))
	};

	[ServerEvent(Event.ResourceStart)]
	public void Event_ResourceStart()
	{
		if (!ServerBootCoordinator.DeferResourceStart("NeptuneEvo.VehicleModel.AirAutoRoom.Event_ResourceStart", () =>
		{
			Event_ResourceStart();
		}))
		{
			Main.CreateBlip(new Main.BlipData(810, "Автосалон", NpcBuyPosition, 4, shortRange1: true));
			NeptuneEvo.PedSystem.Repository.CreateQuest("csb_reporter", NpcBuyPosition, NpcBuyRotation, 0u, null, ColShapeEnums.AirAutoRoom, "~y~NPC~w~ Продавец воздушного транспорта");
			Main.CreateBlip(new Main.BlipData(602, "HeliPort", NpcSpawnPosition, 60, shortRange1: true));
			NeptuneEvo.PedSystem.Repository.CreateQuest("s_m_y_airworker", NpcSpawnPosition, NpcSpawnRotation, 0u, null, ColShapeEnums.AirSpawn, "~y~NPC~w~ Работник Аэропорта");
		}
	}

	public static bool isAirCar(string model)
	{
		model = model.ToLower();
		return AirCarList.Contains(model);
	}

	public static bool isAirCar(uint model)
	{
		foreach (string airCar in AirCarList)
		{
			if (NAPI.Util.GetHashKey(airCar) == model)
			{
				return true;
			}
		}
		return false;
	}

	[Interaction(ColShapeEnums.AirAutoRoom, false, false)]
	public static void OpenDialog(ExtPlayer player, int index)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null && player.IsCharacterData())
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
					player.SelectQuest(new PlayerQuestModel(NpcName, 0, 0, Complete: false, DateTime.Now));
					ClientEvents.client_quest_open(player, index, NpcName, 0, 0, 0);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("OpenDialog Exception: " + ex.ToString());
		}
	}

	public static void Perform(ExtPlayer player)
	{
		try
		{
			if (!FunctionsAccess.IsWorking("OpenAirAutoRoom"))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.FunctionOffByAdmins), 3000);
				return;
			}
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
				List<string> list = (from b in BusinessManager.VehInfosData
					where b.Value.salon == BusinessManager.AutoSaloType.Air
					where b.Value.price > 0
					select b.Key).ToList();
				if (list.Count < 1)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoVehAccessed), 3000);
					return;
				}
				characterData.ExteriorPos = player.Position;
				Trigger.UniqueDimension(player);
				AutoshopShowroomPositions.SyncPlayerToShowroom(player);
				CarRoom.OpenCarromMenuGos(player, list);
			}
		}
		catch (Exception ex)
		{
			Log.Write("Perform Exception: " + ex.ToString());
		}
	}

	public static (Vector3, Vector3) GetSpawnPosition()
	{
		(Vector3, Vector3) result = AirPositions[SelectAirPosition];
		SelectAirPosition++;
		if (SelectAirPosition >= AirPositions.Count)
		{
			SelectAirPosition = 0;
		}
		return result;
	}

	public static bool IsVehicleToSpawn(Vector3 position)
	{
		foreach (var airPosition in AirPositions)
		{
			if (position.DistanceTo2D(airPosition.Item1) < 10f)
			{
				return true;
			}
		}
		return false;
	}

	public static bool IsPlayerNearAirSpawn(ExtPlayer player)
	{
		if (player == null || !Main.SafeEntityExists(player))
		{
			return false;
		}
		if (player.Position.DistanceTo(NpcSpawnPosition) <= 20f)
		{
			return true;
		}
		return IsVehicleToSpawn(player.Position);
	}

	[Interaction(ColShapeEnums.AirSpawn, false, false)]
	public static void OpenAirSpawn(ExtPlayer player, int index)
	{
		if (player.GetSessionData() == null || !player.IsCharacterData())
		{
			return;
		}
		if (!FunctionsAccess.IsWorking("airspawn"))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.FunctionOffByAdmins), 3000);
			return;
		}
		List<ClientvehicleairOpenA0Item> list = new List<ClientvehicleairOpenA0Item>();
		List<string> vehiclesAirNumberToPlayer = VehicleManager.GetVehiclesAirNumberToPlayer(player.GetCharacterData()?.UUID ?? 0);
		if (Trigger.IsOnMainThread && vehiclesAirNumberToPlayer.Any((string n) => VehicleManager.NeedsVehicleLoadByNumber(n)))
		{
			List<string> hopNumbers = vehiclesAirNumberToPlayer.ToList();
			if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
			{
				foreach (string item in hopNumbers)
				{
					await VehicleManager.EnsureVehicleLoadedAsync(item).ConfigureAwait(continueOnCapturedContext: false);
				}
				Trigger.SetMainTask(() =>
				{
					OpenAirSpawn(live, index);
				}, "OpenAirSpawn", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\VehicleModel\\AirAutoRoom.cs", 235);
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "OpenAirSpawn", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\VehicleModel\\AirAutoRoom.cs", 231) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
			return;
		}
		foreach (string item2 in vehiclesAirNumberToPlayer)
		{
			NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumber = VehicleManager.GetVehicleToNumber(item2);
			if (vehicleToNumber == null)
			{
				if (VehicleManager.TryGetVehicleMeta(item2, out VehicleMeta meta) && meta != null && !string.IsNullOrEmpty(meta.Model))
				{
					long num = 0L;
					if (BusinessManager.VehInfosData.ContainsKey(meta.Model))
					{
						num = VehicleGovSellPricing.CalcFlatPayout(BusinessManager.VehInfosData[meta.Model].price);
					}
					list.Add(new ClientvehicleairOpenA0Item
					{
						Model = meta.Model,
						Number = item2,
						IsSpawn = NeptuneEvo.VehicleData.LocalData.Repository.IsVehicleToNumber(VehicleAccess.Personal, item2),
						Price = num
					});
				}
			}
			else
			{
				long num2 = 0L;
				if (!string.IsNullOrEmpty(vehicleToNumber.Model) && BusinessManager.VehInfosData.ContainsKey(vehicleToNumber.Model))
				{
					num2 = VehicleGovSellPricing.CalcFlatPayout(BusinessManager.VehInfosData[vehicleToNumber.Model].price);
				}
				list.Add(new ClientvehicleairOpenA0Item
				{
					Model = vehicleToNumber.Model,
					Number = item2,
					IsSpawn = NeptuneEvo.VehicleData.LocalData.Repository.IsVehicleToNumber(VehicleAccess.Personal, item2),
					Price = num2
				});
			}
		}
		ClientEvents.client_vehicleair_open(player, EventJson.Of(list));
	}
}
