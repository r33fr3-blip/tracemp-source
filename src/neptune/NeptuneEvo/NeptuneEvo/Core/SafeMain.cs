using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GTANetworkAPI;
using Localization;
using MySqlConnector;
using NeptuneEvo.BattlePass;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core.ClientEventHandlers;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.CustomEvents.Generated.Payloads;
using NeptuneEvo.Fractions;
using NeptuneEvo.Fractions.Cctv;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Houses;
using NeptuneEvo.PedSystem;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Players.Popup.List;
using NeptuneEvo.Players.Popup.List.Models;
using NeptuneEvo.Premium;
using NeptuneEvo.Quests;
using NeptuneEvo.Table.Tasks.Models;
using NeptuneEvo.Table.Tasks.Player;
using NeptuneEvo.Utils;
using NeptuneEvo.Utils.Sync;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Core;

public class SafeMain : Script
{
	private static int _moneyAttemptSeq;

	public static int SafeRespawnTime = 10800;

	public static int SafeMinLoot = 150;

	public static int SafeMaxLoot = 500;

	public static string SafeDir = "Safes";

	public static int MaxMoneyInBag = 50000000;

	public static DateTime NextRobbery = default;

	public static int NowRobberyID = -1;

	public static bool isCracking;

	private static ExtTextLabel? label;

	private static int secondsLeft;

	public static bool isOpen;

	public static bool canBeClosed = true;

	private static GTANetworkAPI.Object? safeDrill;

	private static string? timer;

	public static List<Safe> Safes = new List<Safe>();

	public static Dictionary<int, int> SafeGreenZoneMap = new Dictionary<int, int>
	{
		{ 5, 89 },
		{ 18, 65 },
		{ 19, 103 },
		{ 20, 95 },
		{ 21, 76 },
		{ 22, 58 },
		{ 23, 47 },
		{ 24, 54 },
		{ 25, 100 },
		{ 26, 94 },
		{ 27, 102 },
		{ 28, 99 },
		{ 29, 92 },
		{ 30, 101 },
		{ 31, -1 },
		{ 32, 97 },
		{ 33, 98 }
	};

	public static List<Vector3> salutePoints = new List<Vector3>
	{
		new Vector3(-1012.2672, -480.37427, 39.970657)
	};

	private static readonly List<string> saluteBotName = new List<string> { "Продавец фейерверков" };

	public static readonly nLog Log = new nLog("Core.Robbery");

	public object? LogCat { get; private set; }

	public static Vector3 XYInFrontOfPoint(Vector3 pos, float angle, float distance)
	{
		angle *= (float)Math.PI / 180f;
		pos.X += distance * (float)Math.Sin(0f - angle);
		pos.Y += distance * (float)Math.Cos(0f - angle);
		return pos;
	}

	public static void CreateSafe(int i, Vector3 position, float rotation, int minamount, int maxamount, string address)
	{
		try
		{
			Safe safe = new Safe(i, position, rotation, minamount, maxamount, address);
			Safes.Add(safe);
			string text = JsonConvert.SerializeObject(position);
			safe.Create();
			int hopMin = minamount;
			int hopMax = maxamount;
			string hopPos = text;
			string hopAddr = address;
			float hopRot = rotation;
			Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				try
				{
					using MySqlCommand cmd = new MySqlCommand
					{
						CommandText = "INSERT INTO safes (minamount, maxamount, pos, address, rotation) VALUES (@val0,@val1,@val2,@val3,@val4)"
					};
					cmd.Parameters.AddWithValue("@val0", hopMin);
					cmd.Parameters.AddWithValue("@val1", hopMax);
					cmd.Parameters.AddWithValue("@val2", hopPos);
					cmd.Parameters.AddWithValue("@val3", hopAddr);
					cmd.Parameters.AddWithValue("@val4", hopRot);
					await MySQL.QueryAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch (Exception arg2)
				{
					Log.Write($"CreateSafe DB Exception: {arg2}");
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "CreateSafe", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Robbery.cs", 138);
		}
		catch (Exception arg)
		{
			Log.Write($"CreateSafe Exception: {arg}");
		}
	}

	public static void RemoveSafe(int ID)
	{
		try
		{
			Safe safe = Safes.FirstOrDefault((Safe s) => s.ID == ID);
			if (safe == null)
			{
				return;
			}
			safe.Destroy(check_players: true);
			Safes.Remove(safe);
			int hopId = ID;
			Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				try
				{
					using MySqlCommand cmd = new MySqlCommand
					{
						CommandText = "DELETE FROM safes WHERE id=@val0"
					};
					cmd.Parameters.AddWithValue("@val0", hopId);
					await MySQL.QueryAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch (Exception arg2)
				{
					Log.Write($"RemoveSafe DB Exception: {arg2}");
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "RemoveSafe", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Robbery.cs", 174);
		}
		catch (Exception arg)
		{
			Log.Write($"RemoveSafe Exception: {arg}");
		}
	}

	public static void StartSafeDoorCracking(ExtPlayer player)
	{
		try
		{
			if (!player.IsCharacterData())
			{
				return;
			}
			ItemId itemId = NeptuneEvo.Chars.Repository.GetItemData(player, "accessories", 8).ItemId;
			ItemStruct itemStruct = NeptuneEvo.Chars.Repository.isItem(player, "inventory", ItemId.Drill1500w);
			SessionData sessionData = player.GetSessionData();
			bool flag = itemStruct?.Item != null && itemStruct.Item.Count > 0 && !itemStruct.Item.Locked && (sessionData == null || sessionData.ItemsTrade?.IsSqlReserved(itemStruct.Item.SqlId) != true);
			if (itemId != ItemId.BagWithDrill && !flag)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У Вас нет дрели для взлома", 3000);
			}
			else if (isCracking)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Взлом уже начат", 3000);
			}
			else if (isOpen)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Дверь в хранилище уже открыта", 3000);
			}
			else
			{
				if (timer != null || sessionData == null || sessionData.DeathData.InDeath || sessionData.CuffedData.Cuffed || player.IsInVehicle || player.Dimension != 0 || player.Position.DistanceTo(new Vector3(253.9534, 225.2, 102.22)) > 5f)
				{
					return;
				}
				if (!flag)
				{
					Trigger.SetDefaultTask(async (CancellationToken ct) =>
					{
						await NeptuneEvo.Chars.Repository.RemoveIndexAsync(player, "accessories", 8).ConfigureAwait(continueOnCapturedContext: false);
					}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "StartSafeDoorCracking", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Robbery.cs", 228);
				}
				isCracking = true;
				safeDrill = NAPI.Object.CreateObject(-443429795, new Vector3(253.9534, 225.2, 102.22), new Vector3(0f, 0f, -18f), byte.MaxValue, 0u);
				label = (ExtTextLabel)NAPI.TextLabel.CreateTextLabel("~r~8:00", new Vector3(253.9534, 225.2, 102.22), 4f, 0.3f, 0, new Color(255, 255, 255));
				secondsLeft = 480;
				timer = Timers.Start("DoorCracking", 1000, () =>
				{
					UpdateDoorCracking();
				}, isnapitask: true);
				canBeClosed = false;
				Manager.sendFractionMessage(6, "Кто-то пытается взломать дверь в хранилище мэрии.");
				Manager.sendFractionMessage(7, "Кто-то пытается взломать дверь в хранилище мэрии.");
				Manager.sendFractionMessage(18, "Кто-то пытается взломать дверь в хранилище мэрии.");
				Manager.sendFractionMessage(9, "Кто-то пытается взломать дверь в хранилище мэрии.");
				Manager.sendFractionMessage(14, "Кто-то пытается взломать дверь в хранилище мэрии.");
			}
		}
		catch (Exception arg)
		{
			Log.Write($"StartSafeDoorCracking Exception: {arg}");
		}
	}

	private static void UpdateDoorCracking()
	{
		try
		{
			secondsLeft--;
			if (secondsLeft == 0)
			{
				try
				{
					if (label != null && label.Exists)
					{
						label.Delete();
					}
					label = null;
					if (safeDrill != null && safeDrill.Exists)
					{
						safeDrill.Delete();
					}
					safeDrill = null;
				}
				catch (Exception arg)
				{
					Log.Write($"UpdateDoorCracking #2 Exception: {arg}");
				}
				isCracking = false;
				Timers.StartOnce("bankTimer", 600000, () =>
				{
					canBeClosed = true;
				});
				Doors.SetVaultDoorAngle(0.5f);
				if (timer != null)
				{
					Timers.Stop(timer);
					timer = null;
				}
			}
			else
			{
				int num = secondsLeft / 60;
				int num2 = secondsLeft % 60;
				if (!(label == null))
				{
					label.Text = $"~r~{num}:{num2}";
				}
			}
		}
		catch (Exception arg2)
		{
			Log.Write($"UpdateDoorCracking Exception: {arg2}");
		}
	}

	[ServerEvent(Event.PlayerEnterVehicle)]
	public void OnPlayerEnterVehicle(ExtPlayer player, Vehicle vehicle, sbyte _)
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
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			ItemId itemId = NeptuneEvo.Chars.Repository.GetItemData(player, "accessories", 8).ItemId;
			if ((itemId == ItemId.BagWithDrill || itemId == ItemId.BagWithMoney) && player.VehicleSeat == 0)
			{
				VehicleManager.WarpPlayerOutOfVehicle(player);
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не можете сесть на водительское место с " + NeptuneEvo.Chars.Repository.ItemsInfo[itemId].Name + ".", 3000);
			}
			if (!characterData.Gender)
			{
				InventoryItemData itemData = NeptuneEvo.Chars.Repository.GetItemData(player, "accessories", 5);
				Dictionary<string, int> data = itemData.GetData();
				if (data["Variation"] == 394 && !itemData.GetGender())
				{
					itemData.Data = string.Format("407_{0}_False", data["Texture"]);
					NeptuneEvo.Chars.Repository.SetItemData(player, "accessories", 5, itemData, send: true);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"OnPlayerEnterVehicle Exception: {arg}");
		}
	}

	[ServerEvent(Event.PlayerExitVehicle)]
	public void OnPlayerExitVehicle(ExtPlayer player, Vehicle vehicle)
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
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null && !characterData.Gender)
			{
				InventoryItemData itemData = NeptuneEvo.Chars.Repository.GetItemData(player, "accessories", 5);
				Dictionary<string, int> data = itemData.GetData();
				if (data["Variation"] == 407 && !itemData.GetGender())
				{
					itemData.Data = string.Format("394_{0}_False", data["Texture"]);
					NeptuneEvo.Chars.Repository.SetItemData(player, "accessories", 5, itemData, send: true);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"Event_OnPlayerExitVehicle Exception: {arg}");
		}
	}

	[ServerEvent(Event.ResourceStart)]
	public void SafeCracker_Init()
	{
		if (ServerBootCoordinator.DeferResourceStart("NeptuneEvo.Core.SafeMain.SafeCracker_Init", () =>
		{
			SafeCracker_Init();
		}))
		{
			return;
		}
		try
		{
			CustomColShape.CreateCylinderColShape(new Vector3(2433.5588, 4974.1875, 46.571384), 1.5f, 2f, 0u, ColShapeEnums.BlackMarket);
			NAPI.TextLabel.CreateTextLabel(Main.StringToU16("Нажмите \n'Взаимодействие'\n~g~Valery\n~g~Бандос"), new Vector3(2433.5588, 4974.1875, 46.571384), 5f, 0.8f, 0, new Color(255, 255, 255));
			NeptuneEvo.PedSystem.Repository.CreateQuest("a_m_m_polynesian_01", new Vector3(2433.5588, 4974.1875, 46.571384), -4.892642f, 0u, null, ColShapeEnums.BlackMarket);
			for (int num = 0; num < salutePoints.Count; num++)
			{
				NeptuneEvo.PedSystem.Repository.CreateQuest("ig_ramp_hic", salutePoints[num], 112.649635f, 0u, null, ColShapeEnums.SaluteShop, "~y~NPC~w~ Сергей\nПродавец фейерверков");
				Main.CreateBlip(new Main.BlipData(654, "Салют", salutePoints[num], 32, shortRange1: true));
			}
			using MySqlCommand command = new MySqlCommand
			{
				CommandText = "SELECT * FROM `safes`"
			};
			using DataTable dataTable = MySQL.QueryRead(command);
			if (dataTable == null || dataTable.Rows.Count == 0)
			{
				Log.Write("DB return null result.", nLog.Type.Warn);
				return;
			}
			foreach (DataRow row in dataTable.Rows)
			{
				try
				{
					if (row == null)
					{
						continue;
					}
					int id = Convert.ToInt32(row["id"]);
					string value = row["pos"]?.ToString();
					if (!string.IsNullOrEmpty(value))
					{
						Vector3 vector = JsonConvert.DeserializeObject<Vector3>(value);
						if (!(vector == null))
						{
							float rotation = Convert.ToSingle(row["rotation"]);
							string address = row["address"]?.ToString() ?? "";
							Safe safe = new Safe(id, vector, rotation, Convert.ToInt32(row["minamount"]), Convert.ToInt32(row["maxamount"]), address);
							Safes.Add(safe);
							safe.Create();
						}
					}
				}
				catch (Exception arg)
				{
					Log.Write($"SafeCracker_Init Foreach Exception: {arg}");
				}
			}
		}
		catch (Exception arg2)
		{
			Log.Write($"SafeCracker_Init Exception: {arg2}");
		}
	}

	[CustomEvent("dialPress")]
	public static void OpenSafe(ExtPlayer player, bool success)
	{
		if (!InboundArgs.dialPressArgs.TryParse(new object[1] { success }, out var dto, out var _))
		{
			return;
		}
		success = dto.A0;
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null && sessionData.TempSafeID == -1)
			{
				HouseManager.houseHijack(player, success);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"OpenSafe Exception: {arg}");
		}
	}

	[Interaction(ColShapeEnums.HouseSafe, false, false)]
	public static void OnHouseSafe(ExtPlayer player, int _)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || sessionData.TempSafeID == -1)
			{
				return;
			}
			Safe safe = Safes.FirstOrDefault((Safe s) => s.ID == sessionData.TempSafeID);
			if (safe == null)
			{
				return;
			}
			if (safe.IsOpen)
			{
				safe.Loot(player);
				return;
			}
			if (!player.HasSharedData("IS_MASK") || !Main.GetSharedData(player, "IS_MASK", defaultValue: false))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Взлом возможен только в маске", 3000);
				return;
			}
			if (safe.Occupier != null && NAPI.Player.GetPlayerFromHandle(safe.Occupier) != null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Этот сейф уже взламывают", 3000);
				return;
			}
			int fractionId = player.GetFractionId();
			if (Manager.FractionTypes[fractionId] != FractionsType.Gangs && Manager.FractionTypes[fractionId] != FractionsType.Bikers)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Доступно только для банд", 5000);
				return;
			}
			if ((NeptuneEvo.Chars.Repository.isItem(player, "inventory", ItemId.Lockpick)?.Item?.Count).GetValueOrDefault() == 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Для взлома нужна отмычка. Купить её можно на черном рынке. (GPS-Прочее)", 5000);
				return;
			}
			if (DateTime.Now < NextRobbery && NowRobberyID != safe.ID)
			{
				long num = NextRobbery.Ticks - DateTime.Now.Ticks;
				if (num > 0)
				{
					DateTime dateTime = new DateTime(num);
					if (dateTime.Hour >= 1)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"Попробуйте через {dateTime.Hour}:{dateTime.Minute}:{dateTime.Second}", 3000);
					}
					else
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"Попробуйте через {dateTime.Minute}:{dateTime.Second}", 3000);
					}
				}
				return;
			}
			List<ExtPlayer> playersInRadiusOfPosition = Main.GetPlayersInRadiusOfPosition(player.Position, 7f);
			int num2 = 0;
			foreach (ExtPlayer item in playersInRadiusOfPosition)
			{
				FractionMemberData fractionMemberData = item.GetFractionMemberData();
				if (fractionMemberData != null && !(player == item) && (Manager.FractionTypes[fractionMemberData.Id] == FractionsType.Gangs || Manager.FractionTypes[fractionMemberData.Id] == FractionsType.Bikers))
				{
					num2++;
				}
			}
			if (num2 == 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Для начала нужен минимум еще 1 человек.", 3000);
				return;
			}
			safe.Occupier = player;
			player.GetCharacterData();
			if (SafeGreenZoneMap.ContainsKey(safe.ID))
			{
				int num3 = SafeGreenZoneMap[safe.ID];
				if (num3 != -1)
				{
					SafeZones.SetGreenZoneDisabled(num3, disabled: true);
				}
			}
			Trigger.PlayAnimation(player, "mini@safe_cracking", "idle_base", 49);
			Commands.RPChat("sme", player, "взламывает сейф");
			ClientEvents.fullblockMove(player, true);
			ClientEvents.freeze(player, true);
			ClientEvents.cache_showProgressBar(player, 120);
			Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "С минуты на минуту сюда прибудут копы.", 3000);
			Manager.sendFractionMessage(7, "!{#F08080}[F] " + $"Сейф №{safe.ID} по адресу {safe.Address} пытаются взломать.", inChat: true);
			Manager.sendFractionMessage(18, "!{#F08080}[F] " + $"Сейф №{safe.ID} по адресу {safe.Address} пытаются взломать.", inChat: true);
			Manager.sendFractionMessage(9, "!{#F08080}[F] " + $"Сейф №{safe.ID} по адресу {safe.Address} пытаются взломать.", inChat: true);
			if (NowRobberyID != safe.ID)
			{
				NextRobbery = DateTime.Now.AddMinutes(15.0);
			}
			NowRobberyID = safe.ID;
			if (DateTime.Now >= safe.BlipSet)
			{
				safe.Blip = (ExtBlip)NAPI.Blip.CreateBlip(0, safe.Position, 1f, 38, "Robbery", 0, 0f, shortRange: true, 0, 0u);
				safe.Blip.Transparency = 0;
				Police.PoliceSafesCalls[safe.ID] = safe.Blip;
				foreach (ExtPlayer player3 in NeptuneEvo.Character.Repository.GetPlayers())
				{
					FractionMemberData fractionMemberData2 = player3.GetFractionMemberData();
					if (fractionMemberData2 != null && Configs.IsFractionPolic(fractionMemberData2.Id))
					{
						ClientEvents.changeBlipAlpha(player3, safe.Blip, 255);
					}
				}
				safe.BlipSet = DateTime.Now.AddMinutes(15.0);
				player.AddTableScore(TableTaskId.Item32);
				Timers.StartOnce(900000, () =>
				{
					Trigger.SetMainTask(() =>
					{
						try
						{
							if (safe.Blip != null && safe.Blip.Exists)
							{
								safe.Blip.Delete();
							}
							safe.Blip = null;
						}
						catch (Exception arg2)
						{
							Log.Write($"interactSafe Task Exception: {arg2}");
						}
					}, "OnHouseSafe", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Robbery.cs", 558);
				}, isnapitask: true, "OnHouseSafe", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Robbery.cs", 558);
			}
			if (player.HasSharedData("IS_MASK") && !Main.GetSharedData(player, "IS_MASK", defaultValue: false))
			{
				WantedLevel wantedlevel = new WantedLevel(4, LangFunc.GetText(LangType.Ru, DataName.Police), DateTime.Now, "Ограбление сейфа");
				Police.setPlayerWantedLevel(player, wantedlevel);
			}
			int hackPlayerId = player.Value;
			int hackGen = player.SessionData?.SessionGeneration ?? 0;
			bool hackRequireGen = player.SessionData != null;
			Timers.StartOnce(120000, () =>
			{
				Trigger.SetMainTask(() =>
				{
					if (Trigger.TryResolvePlayer(hackPlayerId, hackGen, hackRequireGen, out ExtPlayer player2))
					{
						CompleteSafeHacking(player2, safe);
					}
				}, "OnHouseSafe", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Robbery.cs", 581);
			}, isnapitask: true, "OnHouseSafe", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Robbery.cs", 581);
		}
		catch (Exception arg)
		{
			Log.Write($"OnHouseSafe Exception: {arg}");
		}
	}

	private static void CompleteSafeHacking(ExtPlayer player, Safe safe)
	{
		try
		{
			if (!player.IsCharacterData() || !player.Exists || player.GetSessionData() == null)
			{
				return;
			}
			Safe safe2 = Safes.FirstOrDefault((Safe s) => s.ID == safe.ID);
			if (safe2 == null || safe2 != safe || safe2.Occupier != player || safe2.IsOpen)
			{
				if (safe2 == null || !(safe2.Occupier == player) || safe2.IsOpen)
				{
					return;
				}
				ClientEvents.fullblockMove(player, false);
				ClientEvents.freeze(player, false);
				ClientEvents.cache_hideProgressBar(player);
				Trigger.StopAnimation(player);
				if (SafeGreenZoneMap.ContainsKey(safe2.ID))
				{
					int num = SafeGreenZoneMap[safe2.ID];
					if (num != -1)
					{
						SafeZones.SetGreenZoneDisabled(num, disabled: false);
					}
				}
				safe2.Occupier = null;
			}
			else
			{
				CharacterData characterData = player.GetCharacterData();
				if (characterData != null)
				{
					safe2.SafeLoot = ThreadSafeRandom.Next(safe2.MinAmount * Main.ServerSettings.MoneyMultiplier, safe2.MaxAmount * Main.ServerSettings.MoneyMultiplier);
					safe2.SetDoorOpen(is_open: true);
					safe2.Occupier = null;
					NeptuneEvo.Chars.Repository.Remove(player, $"char_{characterData.UUID}", "inventory", ItemId.Lockpick);
					ClientEvents.fullblockMove(player, false);
					ClientEvents.freeze(player, false);
					ClientEvents.cache_hideProgressBar(player);
					Trigger.StopAnimation(player);
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы успешно взломали сейф", 2000);
					player.Eval("mp.game.audio.playSoundFrontend(-1, \"Drill_Pin_Break\", \"DLC_HEIST_FLEECA_SOUNDSET\", true);");
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"CompleteSafeHacking Exception: {arg}");
		}
	}

	[Interaction(ColShapeEnums.HouseSafe, true, false)]
	public static void InHouseSafe(ExtPlayer player, int index)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData != null)
		{
			sessionData.TempSafeID = index;
		}
	}

	[Interaction(ColShapeEnums.HouseSafe, false, true)]
	public static void OutHouseSafe(ExtPlayer player, int index)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			return;
		}
		Safe safe = Safes.FirstOrDefault((Safe s) => s.ID == index);
		if (safe != null && player == safe.Occupier)
		{
			if (!safe.IsOpen)
			{
				ClientEvents.fullblockMove(player, false);
				ClientEvents.freeze(player, false);
				ClientEvents.cache_hideProgressBar(player);
				Trigger.StopAnimation(player);
				if (SafeGreenZoneMap.ContainsKey(safe.ID))
				{
					int num = SafeGreenZoneMap[safe.ID];
					if (num != -1)
					{
						SafeZones.SetGreenZoneDisabled(num, disabled: false);
					}
				}
			}
			safe.Occupier = null;
		}
		sessionData.TempSafeID = -1;
	}

	public static void MoneyFlow(ExtPlayer player)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			InventoryItemData itemData = NeptuneEvo.Chars.Repository.GetItemData(player, "accessories", 8);
			if (itemData.ItemId == ItemId.BagWithMoney && long.TryParse(itemData.Data, out var result) && result > 0)
			{
				int sqlId = itemData.SqlId;
				if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					await NeptuneEvo.Chars.Repository.RemoveIndexAsync(player, "accessories", 8).ConfigureAwait(continueOnCapturedContext: false);
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "MoneyFlow", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Robbery.cs", 698) != TaskQueueAdmitResult.Accepted)
				{
					Log.Write("Robbery admit rejected");
				}
				long num = (long)((double)result * 0.97);
				long num2 = result - num;
				EconomyGrants.EnqueueCharacterCredit(EconomyRewardTicks.BuildReceiptKey("robbery", "money_flow", characterData.UUID, characterData.UUID, (sqlId > 0) ? $"bag:{sqlId}" : $"bagamt:{result}"), "robbery", "money_flow", characterData.UUID, num, "moneyFlow");
				GameLog.Money("server", $"player({characterData.UUID})", num, "moneyFlow");
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Вы отмыли {num}$. Человек забрал {num2}$ за свои услуги", 3000);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"MoneyFlow Exception: {arg}");
		}
	}

	public static void SafeCracker_Disconnect(ExtPlayer player, DisconnectionType _, string _1)
	{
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
			if (NeptuneEvo.Chars.Repository.GetItemData(player, "accessories", 8).ItemId == ItemId.BagWithMoney && Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				await NeptuneEvo.Chars.Repository.ItemsDropToIndexAsync(player, "accessories", 8).ConfigureAwait(continueOnCapturedContext: false);
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "SafeCracker_Disconnect", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Robbery.cs", 732) != TaskQueueAdmitResult.Accepted)
			{
				Log.Write("Robbery admit rejected");
			}
			Safe safe = Safes.FirstOrDefault((Safe s) => s.Occupier == player);
			if (safe == null)
			{
				return;
			}
			NeptuneEvo.Chars.Repository.Remove(player, $"char_{characterData.UUID}", "inventory", ItemId.Lockpick);
			if (!safe.IsOpen)
			{
				ClientEvents.fullblockMove(player, false);
				ClientEvents.freeze(player, false);
				ClientEvents.cache_hideProgressBar(player);
				Trigger.StopAnimation(player);
				if (SafeGreenZoneMap.ContainsKey(safe.ID))
				{
					int num = SafeGreenZoneMap[safe.ID];
					if (num != -1)
					{
						SafeZones.SetGreenZoneDisabled(num, disabled: false);
					}
				}
			}
			safe.Occupier = null;
		}
		catch (Exception arg)
		{
			Log.Write($"SafeCracker_Disconnect Exception: {arg}");
		}
	}

	[ServerEvent(Event.ResourceStop)]
	public void SafeCracker_Exit()
	{
		try
		{
			foreach (Safe safe in Safes)
			{
				safe.Destroy();
			}
			Safes.Clear();
		}
		catch (Exception arg)
		{
			Log.Write($"SafeCracker_Exit Exception: {arg}");
		}
	}

	public static void CMD_CreateSafe(ExtPlayer player, int id, float distance, int minamount, int maxamount, string address)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "createsafe"))
			{
				if (Safes.FirstOrDefault((Safe s) => s.ID == id) != null)
				{
					NAPI.Chat.SendChatMessageToPlayer(player, "~r~[Ошибка] ~w~Сейф с таким ID уже существует.");
					return;
				}
				Vector3 position = XYInFrontOfPoint(player.Position, player.Rotation.Z, distance) - new Vector3(0.0, 0.0, 0.25);
				CreateSafe(id, position, player.Rotation.Z, minamount, maxamount, address);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"CMD_CreateSafe Exception: {arg}");
		}
	}

	public static void CMD_RemoveSafe(ExtPlayer player)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "removesafe"))
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null)
			{
				if (sessionData.TempSafeID == -1)
				{
					Trigger.SendChatMessage(player, "~r~[Ошибка] ~w~Вы должны быть возле сейфа.");
				}
				else
				{
					RemoveSafe(sessionData.TempSafeID);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"CMD_RemoveSafe Exception: {arg}");
		}
	}

	public static void OnPlayerDeathHandler(ExtPlayer player, ExtPlayer? _, uint _1)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			ItemId itemId = NeptuneEvo.Chars.Repository.GetItemData(player, "accessories", 8).ItemId;
			if ((itemId == ItemId.BagWithMoney || itemId == ItemId.BagWithDrill) && Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				await NeptuneEvo.Chars.Repository.ItemsDropToIndexAsync(player, "accessories", 8).ConfigureAwait(continueOnCapturedContext: false);
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "OnPlayerDeathHandler", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Robbery.cs", 838) != TaskQueueAdmitResult.Accepted)
			{
				Log.Write("Robbery admit rejected");
			}
			if (sessionData.TempSafeID == -1)
			{
				return;
			}
			Safe safe = Safes.FirstOrDefault((Safe s) => s.ID == sessionData.TempSafeID);
			if (safe == null)
			{
				return;
			}
			if (!safe.IsOpen && safe.Occupier == player)
			{
				ClientEvents.fullblockMove(player, false);
				ClientEvents.freeze(player, false);
				ClientEvents.cache_hideProgressBar(player);
				Trigger.StopAnimation(player);
				if (SafeGreenZoneMap.ContainsKey(safe.ID))
				{
					int num = SafeGreenZoneMap[safe.ID];
					if (num != -1)
					{
						SafeZones.SetGreenZoneDisabled(num, disabled: false);
					}
				}
			}
			safe.Occupier = null;
		}
		catch (Exception arg)
		{
			Log.Write($"OnPlayerDeathHandler Exception: {arg}");
		}
	}

	[Interaction(ColShapeEnums.BlackMarket, false, false)]
	public static void OnBlackMarket(ExtPlayer player)
	{
		try
		{
			if (!player.IsCharacterData() || Manager.FractionDataMats.Count == 0)
			{
				return;
			}
			List<int> list = new List<int>
			{
				0, 1, 2, 3, 4, 5, 6, 7, 69, 78,
				79, 80, 102, 103, 104, 106
			};
			List<ClientsmOpenShopA0Item> list2 = new List<ClientsmOpenShopA0Item>();
			foreach (int item in list)
			{
				if (Manager.FractionDataMats.ContainsKey(item))
				{
					Manager.FracMatsData fracMatsData = Manager.FractionDataMats[item];
					list2.Add(new ClientsmOpenShopA0Item
					{
						Id = fracMatsData.Id,
						Name = fracMatsData.Name,
						Icon = fracMatsData.Icon,
						Price = fracMatsData.Price,
						ItemId = fracMatsData.ItemId,
						MaterialsCost = fracMatsData.MaterialsCost,
						MaterialsCostText = fracMatsData.MaterialsCostText
					});
				}
			}
			ClientEvents.client_sm_openBlack(player, EventJson.Of(list2));
		}
		catch (Exception arg)
		{
			Log.Write($"OnBlackMarket Exception: {arg}");
		}
	}

	[CustomEvent("server.sm.black")]
	public static async Task CallbackMoneyFlow(ExtPlayer player, int index, int count = 1)
	{
		if (!InboundArgs.server_sm_blackArgs.TryParse(new object[2] { index, count }, out var dto, out var _))
		{
			BusinessManager.UnlockSmBuy(player);
			return;
		}
		index = Convert.ToInt32(dto.A0);
		count = Convert.ToInt32(dto.A1);
		if (Thread.CurrentThread.Name == "Main")
		{
			int hopIndex = index;
			int hopCount = count;
			if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
			{
				await CallbackMoneyFlow(live, hopIndex, hopCount);
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "CallbackMoneyFlow", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Robbery.cs", 929) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
			return;
		}
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || !EconomyInputValidation.IsPositiveAmount(count, 100))
			{
				return;
			}
			if (index == 0 || index == 1 || index == 6 || index == 7 || index == 69 || index == 78 || index == 79 || index == 80 || index == 104)
			{
				count = 1;
			}
			NeptuneEvo.BattlePass.Repository.UpdateReward(player, 153);
			switch (index)
			{
			case 0:
				MoneyFlow(player);
				break;
			case 1:
				if (NeptuneEvo.Chars.Repository.isFreeSlots(player, ItemId.BagWithDrill) == 0 && UpdateData.CanIChange(player, EconomyConfig.BlackMarketDrill, errortext: true) == byte.MaxValue)
				{
					string opKey3 = EconomyOperationKeys.ForAttempt("robbery", "mavr_buy", characterData.UUID, "drill", Interlocked.Increment(ref _moneyAttemptSeq).ToString());
					int price = EconomyConfig.BlackMarketDrill;
					int uuid = characterData.UUID;
					if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
					{
						_ = 3;
						try
						{
							if (await EconomyMoneyDebit.TryDebitCharacterAsync(player, opKey3, "robbery", "mavr_buy", price, "buyMavr(drill)").ConfigureAwait(continueOnCapturedContext: false))
							{
								if (!(await NeptuneEvo.Chars.Repository.ChangeAccessoriesItemAsync(player, 8, "", UpdateSlot: true, ItemId.BagWithDrill).ConfigureAwait(continueOnCapturedContext: false)))
								{
									EconomyMoneyDebit.EnqueueRefund(opKey3, "robbery", uuid, price, "buyMavrRefund(drill)");
									await Trigger.RunOnMainThreadAsync(() =>
									{
										Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoSpaceInventory), 3000);
									}, "CallbackMoneyFlow", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Robbery.cs", 969).ConfigureAwait(continueOnCapturedContext: false);
								}
								else
								{
									await Trigger.RunOnMainThreadAsync(() =>
									{
										NeptuneEvo.Chars.Repository.AccessoriesUse(player, 8);
										ClothesComponents.UpdateClothes(player);
										GameLog.Money($"player({uuid})", "server", price, "buyMavr(drill)");
										Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы купили сумку с дрелью для ограблений", 3000);
									}, "CallbackMoneyFlow", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Robbery.cs", 975).ConfigureAwait(continueOnCapturedContext: false);
								}
							}
						}
						catch (Exception arg2)
						{
							Log.Write($"buyMavr drill Task Exception: {arg2}");
						}
					}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "CallbackMoneyFlow", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Robbery.cs", 960) != TaskQueueAdmitResult.Accepted)
					{
						Log.Write("Robbery admit rejected");
					}
				}
				break;
			case 2:
			{
				int unit = EconomyConfig.BlackMarketLockPick;
				int total = unit * count;
				if (NeptuneEvo.Chars.Repository.isFreeSlots(player, ItemId.Lockpick, count) != 0)
				{
					break;
				}
				string opKey2 = EconomyOperationKeys.ForAttempt("robbery", "mavr_buy", characterData.UUID, $"lockpick:{count}", Interlocked.Increment(ref _moneyAttemptSeq).ToString());
				if (!(await EconomyMoneyDebit.TryDebitCharacterAsync(player, opKey2, "robbery", "mavr_buy", total, $"buyMavr(lockpickx{count})")))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно денег", 3000);
					break;
				}
				(int, int) tuple3 = await NeptuneEvo.Chars.Repository.AddNewItemAsync(player, $"char_{characterData.UUID}", "inventory", ItemId.Lockpick, count).ConfigureAwait(continueOnCapturedContext: false);
				int item3 = tuple3.Item2;
				if (tuple3.Item1 == -1)
				{
					EconomyMoneyDebit.EnqueueRefund(opKey2, "robbery", characterData.UUID, total, "buyMavrRefund(lockpick)");
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoSpaceInventory), 3000);
					break;
				}
				int num2 = count - item3;
				if (item3 > 0)
				{
					EconomyMoneyDebit.EnqueueRefund(opKey2 + $":rem{item3}", "robbery", characterData.UUID, item3 * unit, "buyMavrRefund(lockpickPartial)");
				}
				if (num2 > 0)
				{
					GameLog.Money($"player({characterData.UUID})", "server", num2 * unit, $"buyMavr(lockpickx{num2})");
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, (num2 > 1) ? $"Вы купили отмычку x{num2}" : "Вы купили отмычку для замков", 3000);
				}
				break;
			}
			case 102:
			case 106:
			{
				ItemId toolType = ((index == 106) ? ItemId.SteelMultitool : ItemId.WireCutters);
				string opKey2 = NeptuneEvo.Chars.Repository.ItemsInfo[toolType].Name;
				int total = EconomyConfig.BlackMarketCctvTools;
				int num4 = total * count;
				if (NeptuneEvo.Chars.Repository.isFreeSlots(player, toolType, count) != 0)
				{
					break;
				}
				string opKey = EconomyOperationKeys.ForAttempt("robbery", "mavr_buy", characterData.UUID, $"{toolType}:{count}", Interlocked.Increment(ref _moneyAttemptSeq).ToString());
				if (!(await EconomyMoneyDebit.TryDebitCharacterAsync(player, opKey, "robbery", "mavr_buy", num4, $"buyMavr({toolType}x{count})")))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно денег", 3000);
					break;
				}
				int unit = 0;
				for (int i = 0; i < count; i++)
				{
					if ((await NeptuneEvo.Chars.Repository.AddNewItemAsync(player, $"char_{characterData.UUID}", "inventory", toolType, 1, "100").ConfigureAwait(continueOnCapturedContext: false)).Item1 == -1)
					{
						break;
					}
					unit++;
				}
				if (unit < count)
				{
					EconomyMoneyDebit.EnqueueRefund(opKey + $":rem{count - unit}", "robbery", characterData.UUID, (count - unit) * total, "buyMavrRefund(wirecuttersPartial)");
				}
				if (unit <= 0)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoSpaceInventory), 3000);
					break;
				}
				GameLog.Money($"player({characterData.UUID})", "server", unit * total, $"buyMavr({toolType}x{unit})");
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Вы купили {opKey2} x{unit}", 3000);
				CctvWorldSync.SyncPlayer(player);
				break;
			}
			case 103:
			{
				int unit = EconomyConfig.BlackMarketCctvTools;
				int total = unit * count;
				if (NeptuneEvo.Chars.Repository.isFreeSlots(player, ItemId.ScrewdriverSet, count) != 0)
				{
					break;
				}
				string opKey = EconomyOperationKeys.ForAttempt("robbery", "mavr_buy", characterData.UUID, $"screwdrivers:{count}", Interlocked.Increment(ref _moneyAttemptSeq).ToString());
				if (!(await EconomyMoneyDebit.TryDebitCharacterAsync(player, opKey, "robbery", "mavr_buy", total, $"buyMavr(screwdriversx{count})")))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно денег", 3000);
					break;
				}
				(int, int) tuple4 = await NeptuneEvo.Chars.Repository.AddNewItemAsync(player, $"char_{characterData.UUID}", "inventory", ItemId.ScrewdriverSet, count).ConfigureAwait(continueOnCapturedContext: false);
				int item4 = tuple4.Item2;
				if (tuple4.Item1 == -1)
				{
					EconomyMoneyDebit.EnqueueRefund(opKey, "robbery", characterData.UUID, total, "buyMavrRefund(screwdrivers)");
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoSpaceInventory), 3000);
					break;
				}
				int num3 = count - item4;
				if (item4 > 0)
				{
					EconomyMoneyDebit.EnqueueRefund(opKey + $":rem{item4}", "robbery", characterData.UUID, item4 * unit, "buyMavrRefund(screwdriversPartial)");
				}
				if (num3 > 0)
				{
					GameLog.Money($"player({characterData.UUID})", "server", num3 * unit, $"buyMavr(screwdriversx{num3})");
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, (num3 > 1) ? $"Вы купили набор отверток x{num3}" : "Вы купили набор отверток", 3000);
				}
				break;
			}
			case 104:
			{
				if (NeptuneEvo.Chars.Repository.isItem(player, "inventory", ItemId.CctvDamaged) == null)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У вас нет повреждённой камеры", 3000);
					break;
				}
				int valueOrDefault = (NeptuneEvo.Chars.Repository.isItem(player, "inventory", ItemId.CctvDamaged)?.Item?.SqlId).GetValueOrDefault();
				NeptuneEvo.Chars.Repository.Remove(player, $"char_{characterData.UUID}", "inventory", ItemId.CctvDamaged);
				int num6 = Convert.ToInt32((float)EconomyConfig.BlackMarketCctvDamaged * NeptuneEvo.Premium.Repository.GetJobPayMultiplier(player));
				EconomyGrants.EnqueueCharacterCredit(EconomyRewardTicks.BuildReceiptKey("robbery", "sell_cctv", characterData.UUID, characterData.UUID, (valueOrDefault > 0) ? $"cctv:{valueOrDefault}" : $"cctvpay:{num6}:{Interlocked.Increment(ref _moneyAttemptSeq)}"), "robbery", "sell_cctv", characterData.UUID, num6, "sellMavr(cctvDamaged)");
				GameLog.Money("server", $"player({characterData.UUID})", num6, "sellMavr(cctvDamaged)");
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Вы сдали повреждённую камеру за ${num6}", 3000);
				break;
			}
			case 3:
			{
				int total = EconomyConfig.BlackMarketArmyLockPick;
				int unit = total * count;
				if (UpdateData.CanIChange(player, unit, errortext: true) != byte.MaxValue || NeptuneEvo.Chars.Repository.isFreeSlots(player, ItemId.ArmyLockpick, count) != 0)
				{
					break;
				}
				string opKey = EconomyOperationKeys.ForAttempt("robbery", "mavr_buy", characterData.UUID, $"armylockpick:{count}", Interlocked.Increment(ref _moneyAttemptSeq).ToString());
				if (!(await EconomyMoneyDebit.TryDebitCharacterAsync(player, opKey, "robbery", "mavr_buy", unit, $"buyMavr(armylockpickx{count})")))
				{
					break;
				}
				(int, int) tuple6 = await NeptuneEvo.Chars.Repository.AddNewItemAsync(player, $"char_{characterData.UUID}", "inventory", ItemId.ArmyLockpick, count).ConfigureAwait(continueOnCapturedContext: false);
				int item6 = tuple6.Item2;
				if (tuple6.Item1 == -1)
				{
					EconomyMoneyDebit.EnqueueRefund(opKey, "robbery", characterData.UUID, unit, "buyMavrRefund(armylockpick)");
					break;
				}
				int num7 = count - item6;
				if (item6 > 0)
				{
					EconomyMoneyDebit.EnqueueRefund(opKey + $":rem{item6}", "robbery", characterData.UUID, item6 * total, "buyMavrRefund(armylockpickPartial)");
				}
				if (num7 > 0)
				{
					GameLog.Money($"player({characterData.UUID})", "server", num7 * total, $"buyMavr(armylockpickx{num7})");
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, (num7 > 1) ? $"Вы купили военную отмычку x{num7}" : "Вы купили военную отмычку", 3000);
				}
				break;
			}
			case 4:
			{
				int unit = EconomyConfig.BlackMarketCuffs;
				int total = unit * count;
				if (UpdateData.CanIChange(player, total, errortext: true) != byte.MaxValue || NeptuneEvo.Chars.Repository.isFreeSlots(player, ItemId.Cuffs, count) != 0)
				{
					break;
				}
				string opKey = EconomyOperationKeys.ForAttempt("robbery", "mavr_buy", characterData.UUID, $"cuffs:{count}", Interlocked.Increment(ref _moneyAttemptSeq).ToString());
				if (!(await EconomyMoneyDebit.TryDebitCharacterAsync(player, opKey, "robbery", "mavr_buy", total, $"buyMavr(cuffsx{count})")))
				{
					break;
				}
				(int, int) tuple2 = await NeptuneEvo.Chars.Repository.AddNewItemAsync(player, $"char_{characterData.UUID}", "inventory", ItemId.Cuffs, count).ConfigureAwait(continueOnCapturedContext: false);
				int item2 = tuple2.Item2;
				if (tuple2.Item1 == -1)
				{
					EconomyMoneyDebit.EnqueueRefund(opKey, "robbery", characterData.UUID, total, "buyMavrRefund(cuffs)");
					break;
				}
				int num = count - item2;
				if (item2 > 0)
				{
					EconomyMoneyDebit.EnqueueRefund(opKey + $":rem{item2}", "robbery", characterData.UUID, item2 * unit, "buyMavrRefund(cuffsPartial)");
				}
				if (num > 0)
				{
					GameLog.Money($"player({characterData.UUID})", "server", num * unit, $"buyMavr(cuffsx{num})");
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, (num > 1) ? $"Вы купили стяжки x{num}" : "Вы купили стяжки для рук", 3000);
				}
				break;
			}
			case 5:
			{
				int total = EconomyConfig.BlackMarketPocket;
				int unit = total * count;
				if (UpdateData.CanIChange(player, unit, errortext: true) != byte.MaxValue || NeptuneEvo.Chars.Repository.isFreeSlots(player, ItemId.Pocket, count) != 0)
				{
					break;
				}
				string opKey = EconomyOperationKeys.ForAttempt("robbery", "mavr_buy", characterData.UUID, $"pocket:{count}", Interlocked.Increment(ref _moneyAttemptSeq).ToString());
				if (!(await EconomyMoneyDebit.TryDebitCharacterAsync(player, opKey, "robbery", "mavr_buy", unit, $"buyMavr(pocketx{count})")))
				{
					break;
				}
				(int, int) tuple5 = await NeptuneEvo.Chars.Repository.AddNewItemAsync(player, $"char_{characterData.UUID}", "inventory", ItemId.Pocket, count).ConfigureAwait(continueOnCapturedContext: false);
				int item5 = tuple5.Item2;
				if (tuple5.Item1 == -1)
				{
					EconomyMoneyDebit.EnqueueRefund(opKey, "robbery", characterData.UUID, unit, "buyMavrRefund(pocket)");
					break;
				}
				int num5 = count - item5;
				if (item5 > 0)
				{
					EconomyMoneyDebit.EnqueueRefund(opKey + $":rem{item5}", "robbery", characterData.UUID, item5 * total, "buyMavrRefund(pocketPartial)");
				}
				if (num5 > 0)
				{
					GameLog.Money($"player({characterData.UUID})", "server", num5 * total, $"buyMavr(pocketx{num5})");
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, (num5 > 1) ? $"Вы купили мешок x{num5}" : "Вы купили мешок на голову", 3000);
				}
				break;
			}
			case 6:
				if (characterData.WantedLVL == null)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не находитесь в розыске", 3000);
				}
				else
				{
					if (UpdateData.CanIChange(player, EconomyConfig.BlackMarketWanted, errortext: true) != byte.MaxValue)
					{
						break;
					}
					int unit = EconomyConfig.BlackMarketWanted;
					string operationKey3 = EconomyOperationKeys.ForAttempt("robbery", "mavr_buy", characterData.UUID, "wanted", Interlocked.Increment(ref _moneyAttemptSeq).ToString());
					if (await EconomyMoneyDebit.TryDebitCharacterAsync(player, operationKey3, "robbery", "mavr_buy", unit, "buyMavr(wanted)"))
					{
						GameLog.Money($"player({characterData.UUID})", "server", unit, "buyMavr(wanted)");
						characterData.WantedLVL.Level--;
						if (characterData.WantedLVL.Level == 0)
						{
							characterData.WantedLVL = null;
						}
						Police.setPlayerWantedLevel(player, characterData.WantedLVL);
					}
				}
				break;
			case 7:
				ClientEvents.client_sm_exit(player);
				Trigger.OpenConfirmDialog(player, "CONFIRM_BUY_BODYARMOUR", "Вы действительно хотите скрафтить бронежилет, стомостью 150 материалов?");
				break;
			case 69:
				if (!sessionData.CuffedData.Cuffed)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "На Вас нет наручников", 3000);
				}
				else if (UpdateData.CanIChange(player, EconomyConfig.BlackMarketUnCuff, errortext: true) == byte.MaxValue)
				{
					int unit = EconomyConfig.BlackMarketUnCuff;
					string operationKey = EconomyOperationKeys.ForAttempt("robbery", "mavr_buy", characterData.UUID, "uncuff", Interlocked.Increment(ref _moneyAttemptSeq).ToString());
					if (await EconomyMoneyDebit.TryDebitCharacterAsync(player, operationKey, "robbery", "mavr_buy", unit, "buyMavr(uncuff)"))
					{
						GameLog.Money($"player({characterData.UUID})", "server", unit, "buyMavr(uncuff)");
						FractionCommands.unCuffPlayer(player);
						sessionData.CuffedData.CuffedByCop = false;
						sessionData.CuffedData.CuffedByMafia = false;
					}
				}
				break;
			case 78:
				if (characterData.Licenses[6])
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У Вас уже есть лицензия на оружие", 3000);
				}
				else if (UpdateData.CanIChange(player, EconomyConfig.BlackMarketGunLic, errortext: true) == byte.MaxValue)
				{
					int unit = EconomyConfig.BlackMarketGunLic;
					string operationKey4 = EconomyOperationKeys.ForAttempt("robbery", "mavr_buy", characterData.UUID, "gunlic", Interlocked.Increment(ref _moneyAttemptSeq).ToString());
					if (await EconomyMoneyDebit.TryDebitCharacterAsync(player, operationKey4, "robbery", "mavr_buy", unit, "buyMavr(gunlic)"))
					{
						GameLog.Money($"player({characterData.UUID})", "server", unit, "buyMavr(gunlic)");
						Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы купили лицензию на оружие", 3000);
						characterData.Licenses[6] = true;
						Zdobich.TryComplete(player, zdobich_quests.GunLicense);
					}
				}
				break;
			case 79:
				if (characterData.Licenses[7])
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У Вас уже есть мед. карта", 3000);
				}
				else if (UpdateData.CanIChange(player, EconomyConfig.BlackMarketMedCard, errortext: true) == byte.MaxValue)
				{
					int unit = EconomyConfig.BlackMarketMedCard;
					string operationKey2 = EconomyOperationKeys.ForAttempt("robbery", "mavr_buy", characterData.UUID, "medcard", Interlocked.Increment(ref _moneyAttemptSeq).ToString());
					if (await EconomyMoneyDebit.TryDebitCharacterAsync(player, operationKey2, "robbery", "mavr_buy", unit, "buyMavr(medcard)"))
					{
						GameLog.Money($"player({characterData.UUID})", "server", unit, "buyMavr(medcard)");
						Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы купили мед. карту", 3000);
						characterData.Licenses[7] = true;
						Zdobich.TryComplete(player, zdobich_quests.MedCard);
					}
				}
				break;
			case 80:
				if (NeptuneEvo.Chars.Repository.isItem(player, "inventory", ItemId.QrFake) != null)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouAlreadyHaveQrMavr), 5000);
				}
				else
				{
					if (UpdateData.CanIChange(player, EconomyConfig.BlackQrFake, errortext: true) != byte.MaxValue)
					{
						break;
					}
					int unit = EconomyConfig.BlackQrFake;
					string opKey = EconomyOperationKeys.ForAttempt("robbery", "mavr_buy", characterData.UUID, "qr", Interlocked.Increment(ref _moneyAttemptSeq).ToString());
					if (await EconomyMoneyDebit.TryDebitCharacterAsync(player, opKey, "robbery", "mavr_buy", unit, "buyMavr(qr)"))
					{
						(int, int) tuple = await NeptuneEvo.Chars.Repository.AddNewItemAsync(player, $"char_{characterData.UUID}", "inventory", ItemId.QrFake, 1).ConfigureAwait(continueOnCapturedContext: false);
						int item = tuple.Item2;
						if (tuple.Item1 == -1)
						{
							EconomyMoneyDebit.EnqueueRefund(opKey, "robbery", characterData.UUID, unit, "buyMavrRefund(qr)");
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoSpaceInventory), 3000);
						}
						else if (item > 0)
						{
							EconomyMoneyDebit.EnqueueRefund(opKey, "robbery", characterData.UUID, unit, "buyMavrRefund(qr)");
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoSpaceInventory), 3000);
						}
						else
						{
							GameLog.Money($"player({characterData.UUID})", "server", unit, "buyMavr(qr)");
							Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы купили поддельный QR-код", 5000);
						}
					}
				}
				break;
			}
		}
		catch (Exception arg)
		{
			Log.Write($"CallbackMoneyFlow Exception: {arg}");
		}
		finally
		{
			BusinessManager.UnlockSmBuy(player);
		}
	}

	[Interaction(ColShapeEnums.SaluteShop, false, false)]
	public static void OnSaluteShop(ExtPlayer player)
	{
		if (Thread.CurrentThread.Name == "Main")
		{
			if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
			{
				OnSaluteShop(live);
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "OnSaluteShop", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Robbery.cs", 1291) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
			return;
		}
		try
		{
			if (!player.IsCharacterData() || Manager.FractionDataMats.Count == 0)
			{
				return;
			}
			List<int> list = new List<int> { 70, 71, 72, 73 };
			List<ClientsmOpenShopA0Item> list2 = new List<ClientsmOpenShopA0Item>();
			foreach (int item in list)
			{
				if (Manager.FractionDataMats.ContainsKey(item))
				{
					Manager.FracMatsData fracMatsData = Manager.FractionDataMats[item];
					list2.Add(new ClientsmOpenShopA0Item
					{
						Id = fracMatsData.Id,
						Name = fracMatsData.Name,
						Icon = fracMatsData.Icon,
						Price = fracMatsData.Price,
						ItemId = fracMatsData.ItemId,
						MaterialsCost = fracMatsData.MaterialsCost,
						MaterialsCostText = fracMatsData.MaterialsCostText
					});
				}
			}
			ClientEvents.client_sm_openSaluteShop(player, EventJson.Of(list2));
		}
		catch (Exception arg)
		{
			Log.Write($"OnSaluteShop Exception: {arg}");
		}
	}

	[CustomEvent("server.sm.saluteShop")]
	public static async Task CallbackSaluteShop(ExtPlayer player, int index, int count = 1)
	{
		if (Thread.CurrentThread.Name == "Main")
		{
			if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
			{
				await CallbackSaluteShop(live, index, count);
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "CallbackSaluteShop", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Robbery.cs", 1337) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
			return;
		}
		if (!InboundArgs.server_sm_saluteShopArgs.TryParse(new object[2] { index, count }, out var dto, out var _))
		{
			BusinessManager.UnlockSmBuy(player);
			return;
		}
		index = Convert.ToInt32(dto.A0);
		count = Convert.ToInt32(dto.A1);
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || !EconomyInputValidation.IsPositiveAmount(count, 100))
			{
				return;
			}
			NeptuneEvo.BattlePass.Repository.UpdateReward(player, 150);
			ItemId itemId;
			int priceIndex;
			switch (index)
			{
			default:
				return;
			case 70:
				itemId = ItemId.Firework1;
				priceIndex = 0;
				break;
			case 71:
				itemId = ItemId.Firework2;
				priceIndex = 1;
				break;
			case 72:
				itemId = ItemId.Firework3;
				priceIndex = 2;
				break;
			case 73:
				itemId = ItemId.Firework4;
				priceIndex = 3;
				break;
			}
			int unit = Main.PricesSettings.FireworkPrices[priceIndex];
			int total = unit * count;
			if (UpdateData.CanIChange(player, total, errortext: true) != byte.MaxValue || NeptuneEvo.Chars.Repository.isFreeSlots(player, itemId, count) != 0)
			{
				return;
			}
			string opKey = EconomyOperationKeys.ForAttempt("robbery", "salute_buy", characterData.UUID, $"{priceIndex}:{count}", Interlocked.Increment(ref _moneyAttemptSeq).ToString());
			if (!(await EconomyMoneyDebit.TryDebitCharacterAsync(player, opKey, "robbery", "salute_buy", total, $"buySaluteShop({priceIndex + 1}x{count})")))
			{
				return;
			}
			(int, int) tuple = await NeptuneEvo.Chars.Repository.AddNewItemAsync(player, $"char_{characterData.UUID}", "inventory", itemId, count).ConfigureAwait(continueOnCapturedContext: false);
			int item = tuple.Item2;
			if (tuple.Item1 == -1)
			{
				EconomyMoneyDebit.EnqueueRefund(opKey, "robbery", characterData.UUID, total, "buySaluteRefund");
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoSpaceInventory), 3000);
				return;
			}
			int num = count - item;
			if (item > 0)
			{
				EconomyMoneyDebit.EnqueueRefund(opKey + $":rem{item}", "robbery", characterData.UUID, item * unit, "buySaluteRefundPartial");
			}
			if (num > 0)
			{
				GameLog.Money($"player({characterData.UUID})", "server", num * unit, $"buySaluteShop({priceIndex + 1}x{num})");
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, (num > 1) ? $"Вы купили фейерверк x{num}" : "Вы купили фейерверк", 3000);
				NeptuneEvo.BattlePass.Repository.UpdateReward(player, 28);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"CallbackSaluteShop Exception: {arg}");
		}
		finally
		{
			BusinessManager.UnlockSmBuy(player);
		}
	}

	public static void OpenSafedoorMenu(ExtPlayer player)
	{
		try
		{
			if (player.IsCharacterData())
			{
				FrameListData frameListData = new FrameListData
				{
					Header = "Дверь хранилища",
					Callback = CallbackSafedoor,
					List = 
					{
						new ListData(LangFunc.GetText(LangType.Ru, DataName.OpenClose), "change"),
						new ListData(LangFunc.GetText(LangType.Ru, DataName.Hack), "crack")
					}
				};
				NeptuneEvo.Players.Popup.List.Repository.Open(player, frameListData);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"OpenSafedoorMenu Exception: {arg}");
		}
	}

	private static void CallbackSafedoor(ExtPlayer player, string listItem)
	{
		try
		{
			if (string.IsNullOrEmpty(listItem) || !player.IsCharacterData())
			{
				return;
			}
			if (!(listItem == "change"))
			{
				if (listItem == "crack")
				{
					StartSafeDoorCracking(player);
				}
				return;
			}
			FractionMemberData fractionMemberData = player.GetFractionMemberData();
			if (fractionMemberData != null && fractionMemberData.Id == 6 && fractionMemberData.Rank >= 19)
			{
				if (isCracking)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantDoThisNow), 3000);
					return;
				}
				if (!canBeClosed)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantDoThisNow), 3000);
					return;
				}
				if (isOpen)
				{
					isOpen = false;
					Doors.SetVaultDoorAngle(0f);
				}
				else
				{
					isOpen = true;
					Doors.SetVaultDoorAngle(45f);
				}
				string msg = "Вы закрыли дверь";
				if (isOpen)
				{
					msg = "Вы открыли дверь";
				}
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, msg, 3000);
			}
			else
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantDoThisNow), 3000);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"CallbackSafedoor Exception: {arg}");
		}
	}
}
