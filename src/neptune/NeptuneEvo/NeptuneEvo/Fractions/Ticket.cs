using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Database;
using GTANetworkAPI;
using LinqToDB;
using Localization;
using NeptuneEvo.Accounts;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.CustomEvents.Generated.Payloads;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Fractions.Progress;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Houses;
using NeptuneEvo.Organizations;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Organizations.Player;
using NeptuneEvo.PedSystem;
using NeptuneEvo.PedSystem.Models;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Quests.Models;
using NeptuneEvo.Table.Models;
using NeptuneEvo.Table.Tasks.Models;
using NeptuneEvo.Table.Tasks.Player;
using NeptuneEvo.Utils;
using NeptuneEvo.VehicleData.LocalData;
using NeptuneEvo.VehicleData.LocalData.Models;
using NeptuneEvo.VehicleData.Models;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Fractions;

internal class Ticket : Script
{
	private static readonly nLog Log = new nLog("Fractions.Ticket");

	public static string QuestName = "npc_carevac";

	private static Vector3 ImpoundLotPos = new Vector3(-1084.4608, -831.1775, 4.1334667);

	public static Vector3 PedPos = new Vector3(-1070.735, -825.441, 5.208704);

	private static float PedRot = -149.19778f;

	private static int Cost = 10;

	public static List<VehicleTicket> VehicleTickets = new List<VehicleTicket>();

	private static IReadOnlyList<uint> CarsException = new List<uint>
	{
		NAPI.Util.GetHashKey("dinghy"),
		NAPI.Util.GetHashKey("dinghy2"),
		NAPI.Util.GetHashKey("dinghy3"),
		NAPI.Util.GetHashKey("dinghy4"),
		NAPI.Util.GetHashKey("jetmax"),
		NAPI.Util.GetHashKey("marquis"),
		NAPI.Util.GetHashKey("seashark"),
		NAPI.Util.GetHashKey("seashark2"),
		NAPI.Util.GetHashKey("seashark3"),
		NAPI.Util.GetHashKey("speeder"),
		NAPI.Util.GetHashKey("speeder2"),
		NAPI.Util.GetHashKey("squalo"),
		NAPI.Util.GetHashKey("submersible"),
		NAPI.Util.GetHashKey("submersible2"),
		NAPI.Util.GetHashKey("suntrap"),
		NAPI.Util.GetHashKey("toro"),
		NAPI.Util.GetHashKey("toro2"),
		NAPI.Util.GetHashKey("tropic"),
		NAPI.Util.GetHashKey("tropic2"),
		NAPI.Util.GetHashKey("tug"),
		NAPI.Util.GetHashKey("avisa"),
		NAPI.Util.GetHashKey("dinghy5"),
		NAPI.Util.GetHashKey("kosatka"),
		NAPI.Util.GetHashKey("longfin"),
		NAPI.Util.GetHashKey("patrolboat"),
		NAPI.Util.GetHashKey("benson"),
		NAPI.Util.GetHashKey("biff"),
		NAPI.Util.GetHashKey("cerberus"),
		NAPI.Util.GetHashKey("cerberus2"),
		NAPI.Util.GetHashKey("cerberus3"),
		NAPI.Util.GetHashKey("hauler"),
		NAPI.Util.GetHashKey("hauler2"),
		NAPI.Util.GetHashKey("mule"),
		NAPI.Util.GetHashKey("mule2"),
		NAPI.Util.GetHashKey("mule3"),
		NAPI.Util.GetHashKey("mule4"),
		NAPI.Util.GetHashKey("packer"),
		NAPI.Util.GetHashKey("phantom"),
		NAPI.Util.GetHashKey("phantom2"),
		NAPI.Util.GetHashKey("phantom3"),
		NAPI.Util.GetHashKey("pounder"),
		NAPI.Util.GetHashKey("pounder2"),
		NAPI.Util.GetHashKey("stockade3"),
		NAPI.Util.GetHashKey("terbyte"),
		NAPI.Util.GetHashKey("predator"),
		NAPI.Util.GetHashKey("firetruk"),
		NAPI.Util.GetHashKey("akula"),
		NAPI.Util.GetHashKey("annihilator"),
		NAPI.Util.GetHashKey("cargobob"),
		NAPI.Util.GetHashKey("cargobob2"),
		NAPI.Util.GetHashKey("cargobob3"),
		NAPI.Util.GetHashKey("cargobob4"),
		NAPI.Util.GetHashKey("frogger"),
		NAPI.Util.GetHashKey("hunter"),
		NAPI.Util.GetHashKey("savage"),
		NAPI.Util.GetHashKey("skylift"),
		NAPI.Util.GetHashKey("swift"),
		NAPI.Util.GetHashKey("swift2"),
		NAPI.Util.GetHashKey("valkyrie"),
		NAPI.Util.GetHashKey("valkyrie2"),
		NAPI.Util.GetHashKey("volatus"),
		NAPI.Util.GetHashKey("annihilator2"),
		NAPI.Util.GetHashKey("bulldozer"),
		NAPI.Util.GetHashKey("cutter"),
		NAPI.Util.GetHashKey("dump"),
		NAPI.Util.GetHashKey("flatbed"),
		NAPI.Util.GetHashKey("handler"),
		NAPI.Util.GetHashKey("mixer"),
		NAPI.Util.GetHashKey("mixer2"),
		NAPI.Util.GetHashKey("rubble"),
		NAPI.Util.GetHashKey("tiptruck"),
		NAPI.Util.GetHashKey("tiptruck2"),
		NAPI.Util.GetHashKey("barracks"),
		NAPI.Util.GetHashKey("barracks2"),
		NAPI.Util.GetHashKey("barracks3"),
		NAPI.Util.GetHashKey("chernobog"),
		NAPI.Util.GetHashKey("vetir"),
		NAPI.Util.GetHashKey("avenger"),
		NAPI.Util.GetHashKey("avenger2"),
		NAPI.Util.GetHashKey("besra"),
		NAPI.Util.GetHashKey("blimp"),
		NAPI.Util.GetHashKey("blimp2"),
		NAPI.Util.GetHashKey("blimp3"),
		NAPI.Util.GetHashKey("bombushka"),
		NAPI.Util.GetHashKey("cargoplane"),
		NAPI.Util.GetHashKey("cuban800"),
		NAPI.Util.GetHashKey("dodo"),
		NAPI.Util.GetHashKey("hydra"),
		NAPI.Util.GetHashKey("jet"),
		NAPI.Util.GetHashKey("lazer"),
		NAPI.Util.GetHashKey("luxor"),
		NAPI.Util.GetHashKey("luxor2"),
		NAPI.Util.GetHashKey("miljet"),
		NAPI.Util.GetHashKey("nimbus"),
		NAPI.Util.GetHashKey("shamal"),
		NAPI.Util.GetHashKey("strikeforce"),
		NAPI.Util.GetHashKey("titan"),
		NAPI.Util.GetHashKey("tula"),
		NAPI.Util.GetHashKey("volatol"),
		NAPI.Util.GetHashKey("alkonost"),
		NAPI.Util.GetHashKey("airbus"),
		NAPI.Util.GetHashKey("brickade"),
		NAPI.Util.GetHashKey("bus"),
		NAPI.Util.GetHashKey("coach"),
		NAPI.Util.GetHashKey("pbus2"),
		NAPI.Util.GetHashKey("rallytruck"),
		NAPI.Util.GetHashKey("rentalbus"),
		NAPI.Util.GetHashKey("tourbus"),
		NAPI.Util.GetHashKey("trash"),
		NAPI.Util.GetHashKey("trash2"),
		NAPI.Util.GetHashKey("wastelander"),
		NAPI.Util.GetHashKey("armytanker"),
		NAPI.Util.GetHashKey("armytrailer"),
		NAPI.Util.GetHashKey("armytrailer2"),
		NAPI.Util.GetHashKey("baletrailer"),
		NAPI.Util.GetHashKey("boattrailer"),
		NAPI.Util.GetHashKey("cablecar"),
		NAPI.Util.GetHashKey("docktrailer"),
		NAPI.Util.GetHashKey("freighttrailer"),
		NAPI.Util.GetHashKey("graintrailer"),
		NAPI.Util.GetHashKey("proptrailer"),
		NAPI.Util.GetHashKey("raketrailer"),
		NAPI.Util.GetHashKey("tr2"),
		NAPI.Util.GetHashKey("tr3"),
		NAPI.Util.GetHashKey("tr4"),
		NAPI.Util.GetHashKey("trflat"),
		NAPI.Util.GetHashKey("tvtrailer"),
		NAPI.Util.GetHashKey("tanker"),
		NAPI.Util.GetHashKey("tanker2"),
		NAPI.Util.GetHashKey("trailerlarge"),
		NAPI.Util.GetHashKey("trailerlogs"),
		NAPI.Util.GetHashKey("trailersmall"),
		NAPI.Util.GetHashKey("trailers"),
		NAPI.Util.GetHashKey("trailers2"),
		NAPI.Util.GetHashKey("trailers3"),
		NAPI.Util.GetHashKey("trailers4"),
		NAPI.Util.GetHashKey("freight"),
		NAPI.Util.GetHashKey("freightcar"),
		NAPI.Util.GetHashKey("freightcont1"),
		NAPI.Util.GetHashKey("freightcont2"),
		NAPI.Util.GetHashKey("freightgrain"),
		NAPI.Util.GetHashKey("metrotrain"),
		NAPI.Util.GetHashKey("tankercar"),
		NAPI.Util.GetHashKey("slamtruck"),
		NAPI.Util.GetHashKey("scrap")
	};

	private int SelectSpawnIndex;

	private IReadOnlyList<(Vector3, Vector3)> VehicleSpawnPos = new List<(Vector3, Vector3)>
	{
		(new Vector3(-1094.0201, -820.6119, 4.20378), new Vector3(0.21375017, 0.21161205, -142.64499)),
		(new Vector3(-1097.6132, -823.65796, 4.2037983), new Vector3(0.21326761, 0.20759933, -144.5706)),
		(new Vector3(-1100.638, -825.8786, 4.203762), new Vector3(0.21141872, 0.20357035, -143.13544)),
		(new Vector3(-1104.729, -828.92444, 4.203746), new Vector3(0.21084681, 0.20279412, -143.54384)),
		(new Vector3(-1107.8295, -831.18823, 4.2037725), new Vector3(0.21227217, 0.20548712, -143.47514)),
		(new Vector3(-1094.8761, -848.621, 4.203766), new Vector3(0.21142474, 0.2009067, 36.643127)),
		(new Vector3(-1091.782, -846.04913, 4.2037635), new Vector3(0.21059673, 0.19948868, 37.15445)),
		(new Vector3(-1088.3153, -843.3682, 4.2037573), new Vector3(0.21084169, 0.20240048, 35.86984))
	};

	public static async Task OnResourceStart()
	{
		await using ServerBD serverBD = ServerDb.OpenMain();
		foreach (Vehicletickets item in serverBD.Vehicleticket.Where((Vehicletickets vt) => !vt.Toggled).ToList())
		{
			VehicleTickets.Add(new VehicleTicket
			{
				AutoId = item.AutoId,
				VehAutoId = item.VehAutoId,
				VehNumber = item.VehNumber,
				Model = item.Model,
				HolderAutoId = item.HolderAutoId,
				HolderName = item.HolderName,
				PolicAutoId = item.PolicAutoId,
				PolicName = item.PolicName,
				Text = item.Text,
				Link = item.Link,
				Time = item.Time,
				Price = item.Price,
				IsEvac = item.IsEvac,
				Type = (VehicleTicketType)item.Type
			});
		}
		CustomColShape.CreateSphereColShape(ImpoundLotPos, 5f, 0u, ColShapeEnums.ImpoundLot);
		NAPI.Marker.CreateMarker(36, ImpoundLotPos, new Vector3(), new Vector3(), 3.5f, new Color(255, 255, 255, 220));
		NeptuneEvo.PedSystem.Repository.CreateQuest("s_m_m_ciasec_01", PedPos, PedRot, 0u, QuestName, ColShapeEnums.ImpoundLotPed, "~y~NPC~w~ Роберт\nСотрудник полиции", isBlipVisible: true, new PedBlipData
		{
			BlipId = 783,
			BlipName = "Штрафстоянка",
			BlipColor = 59
		});
	}

	[Interaction(ColShapeEnums.ImpoundLot, true, false)]
	public static void OnImpoundLot(ExtPlayer player)
	{
		try
		{
			if (!player.IsFractionAccess(RankToAccess.VehicleTicket))
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || player.GetAccountData() == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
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
			if (extVehicle.Model != NAPI.Util.GetHashKey("flatbed"))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MustEvac), 3000);
			}
			else if (vehicleLocalData.IsFbAttach)
			{
				vehicleLocalData.IsFbAttach = false;
				extVehicle.SetSharedData("fbAttach", false);
				NeptuneEvo.Fractions.Progress.Repository.Record(player, "evac_vehicle");
				int num = Convert.ToInt32(sessionData.TicketCost * Cost * Main.ServerSettings.MoneyMultiplier);
				int num2 = 4000 * Main.ServerSettings.MoneyMultiplier;
				if (num > num2)
				{
					num = num2;
				}
				if (num > 0)
				{
					string arg = extVehicle.NumberPlate ?? "nopalate";
					EconomyGrants.EnqueueCharacterCredit($"ticket:impound:{characterData.UUID}:{arg}:p{num}", "ticket", "impound", characterData.UUID, num, "ImpoundLot");
				}
				GameLog.Money($"player({characterData.UUID})", "server", num, "ImpoundLot");
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SucEvac, num), 3000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("Interaction Exception: " + ex.ToString());
		}
	}

	[Interaction(ColShapeEnums.ImpoundLotPed, false, false)]
	private static void Open(ExtPlayer player, int index)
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
				player.SelectQuest(new PlayerQuestModel(QuestName, 0, 0, Complete: false, DateTime.Now));
				ClientEvents.client_quest_open(player, index, QuestName, 0, 0, 0);
			}
		}
	}

	public static bool CarException(uint model)
	{
		return CarsException.Contains(model);
	}

	public static void OpenTicket(ExtPlayer player, ExtVehicle vehicle)
	{
		if (!player.IsFractionAccess(RankToAccess.VehicleTicket))
		{
			return;
		}
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			return;
		}
		VehicleLocalData vehicleLocalData = vehicle.GetVehicleLocalData();
		if (vehicleLocalData == null)
		{
			return;
		}
		if (vehicle.Model == NAPI.Util.GetHashKey("flatbed"))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoEvacEvac), 5000);
			return;
		}
		if (CarException(vehicle.Model))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantEvac), 5000);
			return;
		}
		ExtVehicle nearestVehicle = VehicleManager.getNearestVehicle(player, 10, NAPI.Util.GetHashKey("flatbed"));
		if (nearestVehicle == null || nearestVehicle == vehicle)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoEvac), 3000);
			return;
		}
		VehicleLocalData vehicleLocalData2 = nearestVehicle.GetVehicleLocalData();
		if (vehicleLocalData2 == null)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoEvac), 3000);
			return;
		}
		if (vehicleLocalData2.IsFbAttach)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoEvacPlace), 3000);
			return;
		}
		Dictionary<string, object> dictionary = new Dictionary<string, object>
		{
			{ "number", vehicle.NumberPlate },
			{ "model", vehicle.Model }
		};
		switch (vehicleLocalData.Access)
		{
		case VehicleAccess.Garage:
		case VehicleAccess.Personal:
		{
			if (VehicleManager.NeedsVehicleLoadByNumber(vehicleLocalData.NumberPlate) && Trigger.IsOnMainThread)
			{
				ExtVehicle hopVehicle = vehicle;
				if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
				{
					await VehicleManager.EnsureVehicleLoadedAsync(hopVehicle.NumberPlate).ConfigureAwait(continueOnCapturedContext: false);
					Trigger.SetMainTask(() =>
					{
						OpenTicket(live, hopVehicle);
					}, "OpenTicket", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Ticket.cs", 397);
				}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "OpenTicket", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Ticket.cs", 394) != TaskQueueAdmitResult.Accepted)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
				}
				return;
			}
			NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumber = VehicleManager.GetVehicleToNumber(vehicleLocalData.NumberPlate);
			if (vehicleToNumber == null)
			{
				return;
			}
			dictionary["holder"] = vehicleToNumber.Holder;
			break;
		}
		case VehicleAccess.Fraction:
		{
			FractionData fractionData = Manager.GetFractionData(vehicleLocalData.Fraction);
			if (fractionData == null || !fractionData.Vehicles.ContainsKey(vehicle.NumberPlate))
			{
				return;
			}
			dictionary["holder"] = (NeptuneEvo.Fractions.Models.Fractions)fractionData.Id;
			switch ((SafeZones.ZoneName)sessionData.InsideSafeZone)
			{
			case SafeZones.ZoneName.EMS:
			case SafeZones.ZoneName.EMSpark:
				if (fractionData.Id == 8)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantEvac), 3000);
					return;
				}
				break;
			case SafeZones.ZoneName.Cityhall:
				if (fractionData.Id == 6)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantEvac), 3000);
					return;
				}
				break;
			case SafeZones.ZoneName.lspd:
				if (fractionData.Id == 7)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantEvac), 3000);
					return;
				}
				break;
			case SafeZones.ZoneName.govfib:
				if (fractionData.Id == 9 || fractionData.Id == 6)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantEvac), 3000);
					return;
				}
				break;
			case SafeZones.ZoneName.lsnews:
				if (fractionData.Id == 15)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantEvac), 3000);
					return;
				}
				break;
			case SafeZones.ZoneName.Sheriffs2:
			case SafeZones.ZoneName.Sheriffs:
				if (fractionData.Id == 18)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantEvac), 3000);
					return;
				}
				break;
			case SafeZones.ZoneName.RM:
				if (fractionData.Id == 11)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantEvac), 3000);
					return;
				}
				break;
			case SafeZones.ZoneName.AM:
				if (fractionData.Id == 13)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantEvac), 3000);
					return;
				}
				break;
			case SafeZones.ZoneName.YAK:
				if (fractionData.Id == 12)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantEvac), 3000);
					return;
				}
				break;
			case SafeZones.ZoneName.LCN:
				if (fractionData.Id == 10)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantEvac), 3000);
					return;
				}
				break;
			case SafeZones.ZoneName.Ballas:
				if (fractionData.Id == 2)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantEvac), 3000);
					return;
				}
				break;
			case SafeZones.ZoneName.MG13:
				if (fractionData.Id == 4)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantEvac), 3000);
					return;
				}
				break;
			case SafeZones.ZoneName.Families:
				if (fractionData.Id == 1)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantEvac), 3000);
					return;
				}
				break;
			case SafeZones.ZoneName.Bloods:
				if (fractionData.Id == 5)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantEvac), 3000);
					return;
				}
				break;
			case SafeZones.ZoneName.vagos:
				if (fractionData.Id == 3)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantEvac), 3000);
					return;
				}
				break;
			}
			break;
		}
		case VehicleAccess.Organization:
		{
			OrganizationData organizationData = NeptuneEvo.Organizations.Manager.GetOrganizationData(vehicleLocalData.Fraction);
			if (organizationData == null)
			{
				return;
			}
			dictionary["holder"] = LangFunc.GetText(LangType.Ru, DataName.OrgWithName, organizationData.Name);
			break;
		}
		default:
			dictionary["holder"] = vehicleLocalData.Access.ToString();
			break;
		}
		sessionData.TicketVehicle = vehicle;
		ClientEvents.client_ticket_open(player, EventJson.Of(EventJson.From<ClientticketOpenA0Payload>(dictionary)));
	}

	[CustomEvent("server.ticket.end")]
	public void OnTicketEnd(ExtPlayer player, string ticketText, int ticketPrice, string cameraLink, bool isEvac)
	{
		if (!InboundArgs.server_ticket_endArgs.TryParse(new object[4] { ticketText, ticketPrice, cameraLink, isEvac }, out var dto, out var _))
		{
			return;
		}
		ticketText = dto.A0;
		ticketPrice = dto.A1;
		cameraLink = dto.A2;
		isEvac = dto.A3;
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			return;
		}
		ExtVehicle ticketVehicle = sessionData.TicketVehicle;
		if (ticketVehicle == null || player.GetCharacterData() == null || !player.IsFractionAccess(RankToAccess.VehicleTicket))
		{
			return;
		}
		if (ticketPrice < 100 || ticketPrice > 500)
		{
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.EvacSum), 5000);
			return;
		}
		if (cameraLink.Length < 1 || ticketText.Length >= 45)
		{
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.EvacSymbols), 3000);
			return;
		}
		ticketText = Main.BlockSymbols(ticketText);
		if (!string.IsNullOrEmpty(ticketText))
		{
			ticketText = ticketText.Replace("<", string.Empty).Replace(">", string.Empty);
		}
		if (!string.IsNullOrEmpty(cameraLink))
		{
			cameraLink = cameraLink.Replace("<", string.Empty).Replace(">", string.Empty);
		}
		VehicleLocalData vehicleLocalData = ticketVehicle.GetVehicleLocalData();
		VehicleLocalStateData vehicleLocalStateData = ticketVehicle.GetVehicleLocalStateData();
		if (vehicleLocalData == null)
		{
			return;
		}
		if ((vehicleLocalData.Access == VehicleAccess.Garage || vehicleLocalData.Access == VehicleAccess.Personal) && VehicleManager.NeedsVehicleLoadByNumber(vehicleLocalData.NumberPlate) && Trigger.IsOnMainThread)
		{
			string hopText = ticketText;
			int hopPrice = ticketPrice;
			string hopLink = cameraLink;
			bool hopEvac = isEvac;
			string hopPlate = vehicleLocalData.NumberPlate;
			if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
			{
				await VehicleManager.EnsureVehicleLoadedAsync(hopPlate).ConfigureAwait(continueOnCapturedContext: false);
				Trigger.SetMainTask(() =>
				{
					OnTicketEnd(live, hopText, hopPrice, hopLink, hopEvac);
				}, "OnTicketEnd", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Ticket.cs", 619);
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "OnTicketEnd", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Ticket.cs", 616) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
			return;
		}
		sessionData.TicketVehicle = null;
		ExtVehicle extVehicle = null;
		VehicleLocalData vehicleLocalData2 = null;
		if (isEvac)
		{
			if (vehicleLocalData.ExitTime > DateTime.Now)
			{
				long num = vehicleLocalData.ExitTime.Ticks - DateTime.Now.Ticks;
				if (num > 0)
				{
					DateTime dateTime = new DateTime(num);
					if (dateTime.Hour >= 1)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoEvac1Hours, dateTime.Hour, dateTime.Minute, dateTime.Second), 10000);
					}
					else
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoEvac0Hours, dateTime.Minute, dateTime.Second), 10000);
					}
				}
				return;
			}
			if (VehicleManager.HasLiveOccupants(ticketVehicle) || player.Position.DistanceTo(ticketVehicle.Position) > 10f)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoEvacSidit), 7000);
				return;
			}
			extVehicle = VehicleManager.getNearestVehicle(player, 10, NAPI.Util.GetHashKey("flatbed"));
			if (extVehicle == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoEvac), 3000);
				return;
			}
			vehicleLocalData2 = extVehicle.GetVehicleLocalData();
			if (vehicleLocalData2 == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoEvac), 3000);
				return;
			}
			if (vehicleLocalData2.IsFbAttach)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoEvacPlace), 3000);
				return;
			}
		}
		VehicleCustomization vehicleCustomization = new VehicleCustomization();
		ExtPlayer player2 = null;
		switch (vehicleLocalData.Access)
		{
		case VehicleAccess.Garage:
		case VehicleAccess.Personal:
		{
			NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumber = VehicleManager.GetVehicleToNumber(vehicleLocalData.NumberPlate);
			if (vehicleToNumber == null)
			{
				return;
			}
			int ownerUuid = vehicleToNumber.OwnerUuid;
			if (ownerUuid > 0)
			{
				player2 = Main.GetPlayerByUUID(ownerUuid);
			}
			Insert(player, ticketText, ticketPrice, cameraLink, isEvac, VehicleTicketType.Player, ownerUuid, vehicleToNumber.Holder, vehicleToNumber.SqlId, vehicleLocalData.NumberPlate, ticketVehicle.Model.ToString());
			if (vehicleLocalStateData != null)
			{
				vehicleToNumber.Dirt = vehicleLocalStateData.Dirt;
			}
			if (isEvac)
			{
				VehicleManager.EnsureComponentsLoaded(vehicleToNumber);
				vehicleCustomization = vehicleToNumber.Components ?? new VehicleCustomization();
				vehicleCustomization.Hash = ticketVehicle.Model;
				VehicleStreaming.DeleteVehicle(ticketVehicle);
			}
			break;
		}
		case VehicleAccess.Rent:
		case VehicleAccess.Work:
		{
			string holder = (Main.PlayerNames.ContainsKey(vehicleLocalData.WorkDriver) ? Main.PlayerNames[vehicleLocalData.WorkDriver] : "");
			Insert(player, ticketText, ticketPrice, cameraLink, isEvac, VehicleTicketType.Player, vehicleLocalData.WorkDriver, holder, -1, vehicleLocalData.NumberPlate, ticketVehicle.Model.ToString());
			player2 = Rentcar.Event_vehicleDeath(ticketVehicle, string.Empty);
			if (isEvac)
			{
				vehicleCustomization.Hash = ticketVehicle.Model;
				VehicleStreaming.DeleteVehicle(ticketVehicle);
			}
			break;
		}
		case VehicleAccess.Hotel:
		{
			player2 = vehicleLocalData.Owner;
			CharacterData characterData = vehicleLocalData.Owner.GetCharacterData();
			SessionData sessionData2 = vehicleLocalData.Owner.GetSessionData();
			if (sessionData2 != null && characterData != null && sessionData2.HotelData != null && sessionData2.HotelData.Car == ticketVehicle)
			{
				sessionData2.HotelData.Car = null;
				Insert(player, ticketText, ticketPrice, cameraLink, isEvac, VehicleTicketType.Player, characterData.UUID, characterData.FirstName + "_" + characterData.LastName, -1, vehicleLocalData.NumberPlate, ticketVehicle.Model.ToString());
			}
			if (isEvac)
			{
				vehicleCustomization.Hash = ticketVehicle.Model;
				VehicleStreaming.DeleteVehicle(ticketVehicle);
			}
			break;
		}
		case VehicleAccess.Fraction:
		{
			FractionData fractionData = Manager.GetFractionData(vehicleLocalData.Fraction);
			if (fractionData == null || !fractionData.Vehicles.ContainsKey(ticketVehicle.NumberPlate))
			{
				return;
			}
			if (isEvac)
			{
				vehicleCustomization = fractionData.Vehicles[ticketVehicle.NumberPlate].customization ?? new VehicleCustomization();
				vehicleCustomization.Hash = ticketVehicle.Model;
				Admin.RespawnFractionCar(ticketVehicle);
				Manager.sendFractionMessage(fractionData.Id, LangFunc.GetText(LangType.Ru, DataName.EvacShtrafS, (player.Name ?? "").Replace("_", " "), ticketVehicle.NumberPlate));
			}
			else
			{
				Manager.sendFractionMessage(fractionData.Id, LangFunc.GetText(LangType.Ru, DataName.EvacShtraf, ticketPrice));
			}
			player.AddTableScore(TableTaskId.Item9);
			player.AddTableScore(TableTaskId.Item15);
			break;
		}
		case VehicleAccess.Organization:
		{
			int fraction = vehicleLocalData.Fraction;
			OrganizationData organizationData = NeptuneEvo.Organizations.Manager.GetOrganizationData(fraction);
			if (organizationData == null || !organizationData.Vehicles.ContainsKey(vehicleLocalData.NumberPlate))
			{
				return;
			}
			Insert(player, ticketText, ticketPrice, cameraLink, isEvac, VehicleTicketType.Organization, fraction, organizationData.Name, 0, vehicleLocalData.NumberPlate, ticketVehicle.Model.ToString());
			if (isEvac)
			{
				vehicleCustomization = organizationData.Vehicles[vehicleLocalData.NumberPlate].customization ?? new VehicleCustomization();
				vehicleCustomization.Hash = ticketVehicle.Model;
				VehicleStreaming.DeleteVehicle(ticketVehicle);
				Manager.sendOrganizationMessage(fraction, LangFunc.GetText(LangType.Ru, DataName.EvacShtrafS, (player.Name ?? "").Replace("_", " "), ticketVehicle.NumberPlate));
			}
			else
			{
				Manager.sendOrganizationMessage(fraction, LangFunc.GetText(LangType.Ru, DataName.EvacShtraf, ticketPrice));
			}
			player.AddTableScore(TableTaskId.Item9);
			player.AddTableScore(TableTaskId.Item15);
			break;
		}
		default:
			if (isEvac)
			{
				vehicleCustomization.Hash = ticketVehicle.Model;
				VehicleStreaming.DeleteVehicle(ticketVehicle);
			}
			break;
		}
		if (player2.IsCharacterData())
		{
			Notify.Send(player2, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.EvacShtraf, ticketPrice), 6000);
		}
		player.AddTableScore(TableTaskId.Item9);
		player.AddTableScore(TableTaskId.Item15);
		if (isEvac)
		{
			if (player2.IsCharacterData())
			{
				Notify.Send(player2, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.EvacShtrafS, (player.Name ?? "").Replace("_", " "), ticketVehicle.NumberPlate), 10000);
			}
			sessionData.TicketCost = Convert.ToInt32(player.Position.DistanceTo2D(PedPos) / 100f);
			Army.onVehicleDeath(ticketVehicle);
			VehicleManager.Event_vehicleDeath(ticketVehicle);
			if (!(extVehicle == null) && vehicleLocalData2 != null)
			{
				extVehicle.SetSharedData("fbAttach", JsonConvert.SerializeObject(vehicleCustomization));
				vehicleLocalData2.IsFbAttach = true;
				ClientEvents.createWaypoint(player, PedPos.X, PedPos.Y);
			}
		}
	}

	private static void Insert(ExtPlayer player, string ticketText, int ticketPrice, string cameraLink, bool isEvac, VehicleTicketType type, int uuid, string? holder, int vehSqlId, string vehNumber, string model)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			return;
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData != null)
		{
			int progressPlayerId = player.Value;
			int progressGeneration = sessionData.SessionGeneration;
			int progressFractionId = player.GetFractionId();
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				_ = 2;
				try
				{
					await using ServerBD db = ServerDb.OpenMain();
					DateTime time = DateTime.Now;
					model = model.ToUpper();
					int sqlId = await db.InsertWithInt32IdentityAsync(new Vehicletickets
					{
						VehAutoId = vehSqlId,
						VehNumber = vehNumber,
						Model = model,
						HolderAutoId = uuid,
						HolderName = holder,
						PolicAutoId = characterData.UUID,
						PolicName = sessionData.Name,
						Text = ticketText,
						Link = cameraLink,
						Time = time,
						Price = ticketPrice,
						IsEvac = isEvac,
						Toggled = false,
						Type = (sbyte)type
					});
					VehicleTickets.Add(new VehicleTicket
					{
						AutoId = sqlId,
						VehAutoId = vehSqlId,
						VehNumber = vehNumber,
						Model = model,
						HolderAutoId = uuid,
						HolderName = holder,
						PolicAutoId = characterData.UUID,
						PolicName = sessionData.Name,
						Text = ticketText,
						Link = cameraLink,
						Time = time,
						Price = ticketPrice,
						IsEvac = isEvac,
						Type = type
					});
					if (sqlId > 0)
					{
						await Trigger.RunOnMainThreadAsync(() =>
						{
							if (Trigger.TryResolvePlayer(progressPlayerId, progressGeneration, requireGeneration: true, out ExtPlayer player2) && player2.GetCharacterData() == characterData && player2.GetFractionId() == progressFractionId)
							{
								NeptuneEvo.Fractions.Progress.Repository.Record(player2, "vehicle_fine", 1, $"vehicle_ticket:{sqlId}");
							}
						}, ct, "Insert", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Ticket.cs", 865).ConfigureAwait(continueOnCapturedContext: false);
					}
				}
				catch (Exception ex)
				{
					Log.Write("AddAdvert Exception: " + ex.ToString());
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Insert", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Ticket.cs", 820) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
	}

	private static void Delete(int autoId)
	{
		VehicleTicket vehicleTicket = VehicleTickets.FirstOrDefault((VehicleTicket vt) => vt.AutoId == autoId);
		if (vehicleTicket != null)
		{
			if (!string.IsNullOrEmpty(vehicleTicket.Link) && vehicleTicket.Link.StartsWith("https://cloud.trace-rp.com/uploads/", StringComparison.OrdinalIgnoreCase))
			{
				ImageDeleteHelper.DeleteImage(vehicleTicket.Link);
			}
			VehicleTickets.Remove(vehicleTicket);
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				_ = 1;
				try
				{
					await using ServerBD db = ServerDb.OpenMain();
					await db.Vehicleticket.Where((Vehicletickets vt) => vt.AutoId == autoId).Set((Vehicletickets vt) => vt.Toggled, value: true).UpdateAsync();
				}
				catch (Exception ex)
				{
					Log.Write("AddAdvert Exception: " + ex.ToString());
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Delete", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Ticket.cs", 897) != TaskQueueAdmitResult.Accepted)
			{
				Log.Write("Ticket admit rejected");
			}
		}
	}

	public static bool IsVehicleTickets(int sqlId, VehicleTicketType type = VehicleTicketType.Player)
	{
		return VehicleTickets.Any((VehicleTicket vt) => vt.Type == type && vt.VehAutoId == sqlId && vt.IsEvac);
	}

	public static bool IsVehicleTickets(string number, VehicleTicketType type = VehicleTicketType.Player)
	{
		return VehicleTickets.Any((VehicleTicket vt) => vt.Type == type && vt.VehNumber == number && vt.IsEvac);
	}

	private static List<string> GetMyVehicleNumber(ExtPlayer player)
	{
		List<string> result = new List<string>();
		CharacterData characterData = player.GetCharacterData();
		if (characterData != null)
		{
			House house = HouseManager.GetHouse(player);
			house?.GetGarageData();
			result = ((house == null) ? VehicleManager.GetVehiclesCarAndAirNumberToPlayer(characterData.UUID) : house.GetVehiclesCarAndAirNumber());
		}
		return result;
	}

	private static List<int> PlayersUUID(ExtPlayer player)
	{
		List<int> list = new List<int>();
		CharacterData characterData = player.GetCharacterData();
		if (characterData != null)
		{
			list.Add(characterData.UUID);
			House house = HouseManager.GetHouse(player);
			if (house != null)
			{
				if (house.OwnerUuid > 0 && !list.Contains(house.OwnerUuid))
				{
					list.Add(house.OwnerUuid);
				}
				foreach (int key in house.Roommates.Keys)
				{
					if (!list.Contains(key))
					{
						list.Add(key);
					}
				}
			}
		}
		return list;
	}

	public static void OpenTickets(ExtPlayer player, VehicleTicketType type = VehicleTicketType.Player)
	{
		if (player.GetSessionData() == null || player.GetCharacterData() == null)
		{
			return;
		}
		List<string> vehiclesNumber = GetMyVehicleNumber(player);
		new List<string>();
		int orgid = -1;
		int orgrank = 0;
		Dictionary<string, OrganizationVehicleData> vehiclesOrgData = new Dictionary<string, OrganizationVehicleData>();
		OrganizationMemberData organizationMemberData = player.GetOrganizationMemberData();
		if (organizationMemberData != null)
		{
			OrganizationData organizationData = NeptuneEvo.Organizations.Manager.GetOrganizationData(organizationMemberData.Id);
			if (organizationData != null)
			{
				orgid = organizationMemberData.Id;
				orgrank = organizationMemberData.Rank;
				vehiclesOrgData = organizationData.Vehicles;
			}
		}
		List<VehicleTicket> source = VehicleTickets.Where((VehicleTicket vt) => (vt.Type == VehicleTicketType.Player && vt.VehNumber != null && vehiclesNumber.Contains(vt.VehNumber)) || (vt.Type == VehicleTicketType.Organization && vt.HolderAutoId == orgid && vt.VehNumber != null && vehiclesOrgData.ContainsKey(vt.VehNumber) && orgrank >= vehiclesOrgData[vt.VehNumber].rank)).ToList();
		ClientEvents.client_ticket_myOpen(player, EventJson.Of(source.Select((VehicleTicket vt) => new ClientticketMyOpenA0Item
		{
			AutoId = vt.AutoId,
			VehAutoId = vt.VehAutoId,
			VehNumber = vt.VehNumber,
			Model = vt.Model,
			HolderAutoId = vt.HolderAutoId,
			HolderName = vt.HolderName,
			PolicAutoId = vt.PolicAutoId,
			PolicName = vt.PolicName,
			Text = vt.Text,
			Link = vt.Link,
			Time = vt.Time,
			Price = vt.Price,
			IsEvac = vt.IsEvac,
			Type = vt.Type
		}).ToList()));
	}

	[CustomEvent("server.ticket.payment")]
	public async Task OnTicketPayment(ExtPlayer player, int autoId)
	{
		if (Thread.CurrentThread.Name == "Main")
		{
			if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
			{
				await OnTicketPayment(live, autoId);
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "OnTicketPayment", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Ticket.cs", 1051) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
		else
		{
			if (!InboundArgs.server_ticket_paymentArgs.TryParse(new object[1] { autoId }, out var dto, out var _))
			{
				return;
			}
			autoId = Convert.ToInt32(dto.A0);
			if (player.GetSessionData() == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			VehicleTicket vehicleTicket = VehicleTickets.FirstOrDefault((VehicleTicket vt) => vt.AutoId == autoId);
			if (vehicleTicket != null)
			{
				if (vehicleTicket.Type == VehicleTicketType.Player)
				{
					List<string> myVehicleNumber = GetMyVehicleNumber(player);
					if (vehicleTicket.VehNumber != null && myVehicleNumber.Contains(vehicleTicket.VehNumber))
					{
						if (UpdateData.CanIChange(player, vehicleTicket.Price, errortext: true) != byte.MaxValue)
						{
							return;
						}
						string operationKey = $"fraction:vehticket:{characterData.UUID}:{autoId}:{vehicleTicket.Price}";
						if (!(await EconomyMoneyDebit.TryDebitCharacterAsync(player, operationKey, "fraction", "vehicle_ticket", vehicleTicket.Price, "VehicleTicketType.Player")))
						{
							return;
						}
						GameLog.Money($"player({characterData.UUID})", "system", vehicleTicket.Price, $"VehicleTicketType.Player({vehicleTicket.Price})");
						Delete(autoId);
						Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Вы выкупили авто со штрафстоянки.", 3000);
						NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumber = VehicleManager.GetVehicleToNumber(vehicleTicket.VehNumber);
						if (vehicleToNumber != null)
						{
							vehicleToNumber.Position = JsonConvert.SerializeObject(VehicleSpawnPos[SelectSpawnIndex].Item1);
							vehicleToNumber.Rotation = JsonConvert.SerializeObject(VehicleSpawnPos[SelectSpawnIndex].Item2);
							if (++SelectSpawnIndex >= VehicleSpawnPos.Count)
							{
								SelectSpawnIndex = 0;
							}
							(HouseManager.GetHouse(player, checkOwner: true)?.GetGarageData())?.SpawnCar(vehicleTicket.VehNumber);
						}
						return;
					}
				}
				if (vehicleTicket.Type == VehicleTicketType.Organization)
				{
					OrganizationMemberData organizationMemberData = player.GetOrganizationMemberData();
					if (organizationMemberData != null)
					{
						OrganizationData organizationData = NeptuneEvo.Organizations.Manager.GetOrganizationData(organizationMemberData.Id);
						if (organizationData != null && vehicleTicket.VehNumber != null && organizationData.Vehicles.ContainsKey(vehicleTicket.VehNumber) && organizationMemberData.Rank >= organizationData.Vehicles[vehicleTicket.VehNumber].rank)
						{
							if (UpdateData.CanIChange(player, vehicleTicket.Price, errortext: true) != byte.MaxValue)
							{
								return;
							}
							string operationKey2 = $"fraction:vehticketorg:{characterData.UUID}:{organizationData.Id}:{autoId}";
							if (await EconomyMoneyDebit.TryDebitCharacterAsync(player, operationKey2, "fraction", "vehicle_ticket_org", vehicleTicket.Price, "VehicleTicketType.Organization"))
							{
								GameLog.Money($"player({characterData.UUID})", "system", vehicleTicket.Price, $"VehicleTicketType.Organization(OrgId:{organizationData.Id})({vehicleTicket.Price})");
								Delete(autoId);
								Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы выкупили авто со штрафстоянки.", 3000);
								NeptuneEvo.Organizations.Manager.SpawnOrganizationCar(organizationData.Id, vehicleTicket.VehNumber, organizationData.Vehicles[vehicleTicket.VehNumber]);
								if (++SelectSpawnIndex >= VehicleSpawnPos.Count)
								{
									SelectSpawnIndex = 0;
								}
							}
							return;
						}
					}
				}
			}
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SomethingWrong), 5000);
		}
	}
}
