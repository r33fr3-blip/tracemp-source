using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using GTANetworkAPI;
using Localization;
using NeptuneEvo.Anticheat;
using NeptuneEvo.BattlePass;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.MoneySystem;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Utils;
using NeptuneEvo.Utils.Sync;
using NeptuneEvo.VehicleData.LocalData;
using NeptuneEvo.VehicleData.LocalData.Models;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Events;

internal class TankRoyale : Script
{
	private class LobbyData
	{
		[JsonIgnore]
		public Dictionary<int, TRClass> TR_Players = new Dictionary<int, TRClass>();

		[JsonIgnore]
		public List<ExtVehicle> Vehicles = new List<ExtVehicle>();

		public int TR_Bank;

		[JsonIgnore]
		public byte TR_State;

		[JsonIgnore]
		public byte GameStartSeconds = 120;

		[JsonIgnore]
		public bool TR_RandomGun;

		[JsonIgnore]
		public ExtMarker? TR_Marker;

		[JsonIgnore]
		public ExtMarker? TR_LMarker;

		[JsonIgnore]
		public string? TR_ZoneTimer;

		[JsonIgnore]
		public string? TR_Timer;

		[JsonIgnore]
		public int TR_TimerTicks;

		[JsonIgnore]
		public int TR_Stage;

		public int LobbyIndex { get; set; }

		public string LobbyName { get; set; } = "None";

		public int LobbyPrice { get; set; }

		public string? LobbyPassword { get; set; }

		public int LobbyMode { get; set; }

		public int LobbyMap { get; set; }

		public LobbyData(int index, string name, int price, string password, int lobby_map)
		{
			LobbyIndex = index;
			LobbyName = name;
			LobbyPrice = price;
			LobbyPassword = password;
			LobbyMap = lobby_map;
		}
	}

	private class TRClass
	{
		public ExtVehicle? Vehicle { get; set; }

		public int Health { get; set; } = 1;

		public Guid HoldId { get; set; }
	}

	private static readonly nLog Log = new nLog("Events.TankRoyale");

	private static int _winGen;

	private static Dictionary<int, LobbyData> LobbyList = new Dictionary<int, LobbyData>();

	public static List<ExtPlayer> PlayersInLobbyMenu = new List<ExtPlayer>();

	private static float[] TR_Stages = new float[5] { 400f, 330f, 250f, 195f, 100f };

	private static Vector3 TR_Center = new Vector3(978.3693, -3090.363, 5.9007626);

	private static Dictionary<int, Vector3> TR_Vehicles = new Dictionary<int, Vector3>
	{
		{
			0,
			new Vector3(790.40643, -3282.6877, 5.9010344)
		},
		{
			1,
			new Vector3(962.72595, -2913.9973, 5.902138)
		},
		{
			2,
			new Vector3(1264.0676, -3092.2275, 5.903135)
		},
		{
			3,
			new Vector3(1071.1937, -3330.9614, 5.9089413)
		},
		{
			4,
			new Vector3(689.9275, -2829.0178, 5.899025)
		},
		{
			5,
			new Vector3(1262.5812, -3316.303, 5.877872)
		},
		{
			6,
			new Vector3(724.92126, -3178.554, 5.900534)
		},
		{
			7,
			new Vector3(1211.6266, -2970.308, 5.866054)
		},
		{
			8,
			new Vector3(803.6499, -2909.5005, 5.900784)
		},
		{
			9,
			new Vector3(741.02814, -2836.4604, 6.199977)
		},
		{
			10,
			new Vector3(1191.9462, -3201.9702, 6.02804)
		},
		{
			11,
			new Vector3(899.56506, -3329.428, 9.242613)
		},
		{
			12,
			new Vector3(1202.1108, -3046.861, 5.9021406)
		},
		{
			13,
			new Vector3(939.5727, -3007.5347, 5.900763)
		},
		{
			14,
			new Vector3(1168.5721, -3303.3713, 5.905657)
		},
		{
			15,
			new Vector3(1118.6666, -3193.2656, 5.877467)
		},
		{
			16,
			new Vector3(729.9011, -3057.1516, 9.611129)
		},
		{
			17,
			new Vector3(950.8217, -3241.933, 5.8951187)
		},
		{
			18,
			new Vector3(729.9011, -3057.1516, 9.611129)
		},
		{
			19,
			new Vector3(1102.1403, -2950.019, 5.901182)
		},
		{
			20,
			new Vector3(827.0027, -2971.0264, 5.903509)
		},
		{
			21,
			new Vector3(1288.3187, -3220.8394, 5.9037223)
		},
		{
			22,
			new Vector3(763.369, -2981.4387, 5.8007164)
		},
		{
			23,
			new Vector3(840.1113, -3265.7217, 6.0747604)
		},
		{
			24,
			new Vector3(1179.0874, -3141.7935, 5.5373416)
		},
		{
			25,
			new Vector3(1049.4495, -2909.4692, 5.9006004)
		},
		{
			26,
			new Vector3(1202.7927, -3241.3804, 5.9506364)
		},
		{
			27,
			new Vector3(660.46625, -2987.6877, 6.045199)
		},
		{
			28,
			new Vector3(856.28345, -2909.254, 5.9005823)
		},
		{
			29,
			new Vector3(886.813, -3259.28, 5.901121)
		}
	};

	private static int GetPlayerUuid(ExtPlayer player)
	{
		return (player?.GetCharacterData()?.UUID).GetValueOrDefault();
	}

	public static void ClearForPlayer(ExtPlayer player)
	{
		int playerUuid = GetPlayerUuid(player);
		if (playerUuid > 0)
		{
			ClearForUuid(playerUuid);
		}
	}

	public static void ClearForUuid(int uuid)
	{
		if (uuid <= 0)
		{
			return;
		}
		foreach (LobbyData value2 in LobbyList.Values)
		{
			DictionaryExtensions.TryRemove(value2.TR_Players, uuid, out var _);
		}
	}

	private static bool TryGetTrPlayer(Dictionary<int, TRClass> players, ExtPlayer player, out TRClass data)
	{
		data = null;
		int playerUuid = GetPlayerUuid(player);
		if (playerUuid > 0)
		{
			return players.TryGetValue(playerUuid, out data);
		}
		return false;
	}

	private static bool HasTrPlayer(Dictionary<int, TRClass> players, ExtPlayer player)
	{
		int playerUuid = GetPlayerUuid(player);
		if (playerUuid > 0)
		{
			return players.ContainsKey(playerUuid);
		}
		return false;
	}

	public static void TanksLobbiesStartInterval()
	{
		try
		{
			if (LobbyList.Count < 1)
			{
				return;
			}
			foreach (KeyValuePair<int, LobbyData> lobby in LobbyList)
			{
				if (lobby.Value.TR_State == 1 && lobby.Value.GameStartSeconds > 0)
				{
					lobby.Value.GameStartSeconds--;
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("TanksLobbiesStartInterval Exception: " + ex.ToString());
		}
	}

	public static void CheckLobby(ExtPlayer player)
	{
		try
		{
			if (player.GetCharacterData() == null)
			{
				return;
			}
			if (!FunctionsAccess.IsWorking("CheckLobby"))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.FunctionOffByAdmins), 3000);
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null)
			{
				if (sessionData.WorkData.OnDuty || sessionData.WorkData.OnWork)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MustEndWorkDay), 3000);
				}
				else if (sessionData.CuffedData.Cuffed)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IsCuffed), 3000);
				}
				else if (sessionData.DeathData.InDeath)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IsDying), 3000);
				}
				else if (!Main.IHaveDemorgan(player, withsmg: true))
				{
					ClientEvents.airsoft_lobbyMenuHandler(player, 1, EventJson.Of(LobbyList.Values), "tanks");
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CheckLobby Exception: " + ex.ToString());
		}
	}

	[CustomEvent("tanks_createLobby_server")]
	public static void CreateLobby(ExtPlayer player, string lobby_name, int lobby_price, string lobby_password, int gameMap)
	{
		if (!InboundArgs.tanks_createLobby_serverArgs.TryParse(new object[4] { lobby_name, lobby_price, lobby_password, gameMap }, out var dto, out var _))
		{
			return;
		}
		lobby_name = dto.A0;
		lobby_price = dto.A1;
		lobby_password = dto.A2;
		gameMap = dto.A3;
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			if (!FunctionsAccess.IsWorking("CreateLobby"))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.FunctionOffByAdmins), 3000);
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			if (sessionData.WorkData.OnDuty || sessionData.WorkData.OnWork)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MustEndWorkDay), 3000);
			}
			else if (sessionData.CuffedData.Cuffed)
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
				if (LobbyList.ContainsKey(player.Value))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.LobbyAlreadyCreated), 3000);
					return;
				}
				if (characterData.Money < lobby_price)
				{
					Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.GameStartPrice, lobby_price), 3000);
					return;
				}
				if (sessionData.InTanksLobby >= 0)
				{
					OutTanksLobbyZone(player, needMsg: false);
				}
				LobbyList.Add(player.Value, new LobbyData(player.Value, (lobby_name.Length < 1) ? player.Name.Split("_")[0] : lobby_name, lobby_price, lobby_password, gameMap));
				LobbyList[player.Value].TR_Players.TryAdd(GetPlayerUuid(player), new TRClass());
				sessionData.InTanksLobby = player.Value;
				UpdateLobbyList();
				LobbyList[player.Value].TR_State = 1;
				LobbyList[player.Value].TR_Stage = 0;
				LobbyList[player.Value].TR_TimerTicks = 0;
				LobbyList[player.Value].TR_Timer = Timers.Start("TR_Tick", 30000, () =>
				{
					TankRoyale_Tick(player.Value);
				}, isnapitask: true);
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NowWaitOthers), 5000);
				ClientEvents.airsoft_lobbyMenuHandler(player, 3, EventJson.Of(new int[3]
				{
					LobbyList[player.Value].TR_Players.Count,
					2,
					30
				}), "tanks", LobbyList[player.Value].GameStartSeconds);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CreateLobby Exception: " + ex.ToString());
		}
	}

	public static void DeathCheck(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			int inTanksLobby = sessionData.InTanksLobby;
			if (inTanksLobby >= 0 && LobbyList.ContainsKey(inTanksLobby) && HasTrPlayer(LobbyList[inTanksLobby].TR_Players, player) && LobbyList[inTanksLobby].TR_State == 2)
			{
				AnticheatTac.SetPlayerHealth(player, 100);
				AnticheatTac.SetPlayerArmor(player, 0);
				NeptuneEvo.Chars.Repository.SyncEquippedBodyArmorItemData(player, persistSql: false, notifyClient: true);
				PlayerExitFromTR(player, dc: false, restoremoney: false, checkwinner: false, killlist: true);
				if (LobbyList[inTanksLobby].TR_Players.Count == 1)
				{
					Winner(inTanksLobby);
				}
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouLeftFromMp), 3000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("DeathCheck Exception: " + ex.ToString());
		}
	}

	public static void PlayerExitFromTR(ExtPlayer player, bool dc = false, bool restoremoney = false, bool checkwinner = false, bool killlist = false)
	{
		try
		{
			if (PlayersInLobbyMenu.Contains(player))
			{
				PlayersInLobbyMenu.Remove(player);
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			int inTanksLobby = sessionData.InTanksLobby;
			if (inTanksLobby < 0 || !LobbyList.ContainsKey(inTanksLobby) || !HasTrPlayer(LobbyList[inTanksLobby].TR_Players, player))
			{
				return;
			}
			if (LobbyList[inTanksLobby].TR_State == 2)
			{
				if (restoremoney)
				{
					Guid holdId = Guid.Empty;
					if (TryGetTrPlayer(LobbyList[inTanksLobby].TR_Players, player, out TRClass data))
					{
						holdId = data.HoldId;
						data.HoldId = Guid.Empty;
					}
					if (holdId != Guid.Empty)
					{
						ExtPlayer playerRef = player;
						int uuid = characterData.UUID;
						int price = LobbyList[inTanksLobby].LobbyPrice;
						if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
						{
							try
							{
								if (await BetEscrow.ReleaseAsync(holdId, playerRef).ConfigureAwait(continueOnCapturedContext: false))
								{
									GameLog.Money("server", $"player({uuid})", price, "TankRoyaleRestore");
								}
							}
							catch (Exception arg)
							{
								Log.Write($"PlayerExitFromTR ReleaseAsync: {arg}");
							}
						}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "PlayerExitFromTR", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\TankRoyale.cs", 356) != TaskQueueAdmitResult.Accepted)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
						}
					}
				}
				ExtVehicle extVehicle = null;
				if (TryGetTrPlayer(LobbyList[inTanksLobby].TR_Players, player, out TRClass data2))
				{
					extVehicle = data2.Vehicle;
				}
				if (extVehicle != null)
				{
					VehicleStreaming.DeleteVehicle(extVehicle);
					if (LobbyList[inTanksLobby].Vehicles.Contains(extVehicle))
					{
						LobbyList[inTanksLobby].Vehicles.Remove(extVehicle);
					}
					if (TryGetTrPlayer(LobbyList[inTanksLobby].TR_Players, player, out TRClass data3))
					{
						data3.Vehicle = null;
					}
				}
				if (!dc)
				{
					VehicleManager.WarpPlayerOutOfVehicle(player);
					NeptuneEvo.BattlePass.Repository.UpdateReward(player, 132);
					NeptuneEvo.BattlePass.Repository.UpdateReward(player, 131);
					TeleportDetectMonitor.SpawnPlayerAtWithDimensionAndVoiceReset(player, new Vector3(-264.86273, -2018.8616, 30.140831), 0u, instancedFullVoiceAndRadioReset: false);
					AnticheatTac.SetPlayerHealth(player, 100);
					if (killlist)
					{
						lock (LobbyList[inTanksLobby].TR_Players)
						{
							foreach (int item in LobbyList[inTanksLobby].TR_Players.Keys.ToList())
							{
								ExtPlayer playerByUUID = Main.GetPlayerByUUID(item);
								if (!(playerByUUID == null) && playerByUUID.IsCharacterData())
								{
									NAPI.Notification.SendNotificationToPlayer(playerByUUID, "~r~" + player.Name.Replace('_', ' ') + " ~s~выбыл из игры", flashing: true);
								}
							}
						}
					}
				}
			}
			DictionaryExtensions.TryRemove(LobbyList[inTanksLobby].TR_Players, GetPlayerUuid(player), out var _);
			sessionData.InTanksLobby = -1;
			if (checkwinner && LobbyList[inTanksLobby].TR_Players.Count == 1)
			{
				Winner(inTanksLobby);
			}
			UpdateTanksLobbyStats(inTanksLobby);
		}
		catch (Exception ex)
		{
			Log.Write("PlayerExitFromTR Exception: " + ex.ToString());
		}
	}

	[CustomEvent("tanks_joinLobby_server")]
	public static void RegisterAccept(ExtPlayer player, int index, string password)
	{
		if (!InboundArgs.tanks_joinLobby_serverArgs.TryParse(new object[2] { index, password }, out var dto, out var _))
		{
			return;
		}
		index = dto.A0;
		password = dto.A1;
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			if (!LobbyList.ContainsKey(index))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.LobbyNotFound), 3000);
				return;
			}
			if (sessionData.InTanksLobby >= 0 && sessionData.InTanksLobby == index)
			{
				ClientEvents.airsoft_lobbyMenuHandler(player, 3, EventJson.Of(new int[3]
				{
					LobbyList[index].TR_Players.Count,
					2,
					30
				}), "tanks", LobbyList[index].GameStartSeconds);
				return;
			}
			if (LobbyList[index].LobbyPassword != null && LobbyList[index].LobbyPassword != password)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.LobbyIncorrectPassowrd), 3000);
				return;
			}
			if (LobbyList[index].TR_Players.Count >= 30)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.TankRoyaleMaxP), 5000);
				return;
			}
			if (characterData.Money < LobbyList[index].LobbyPrice)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.RegisterRoyaleCost, Wallet.Format(LobbyList[index].LobbyPrice)), 3000);
				return;
			}
			if (LobbyList[index].TR_State != 1)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.GameIsOn), 3000);
				return;
			}
			if (sessionData.InTanksLobby >= 0)
			{
				OutTanksLobbyZone(player, needMsg: false);
			}
			LobbyList[index].TR_Players.TryAdd(GetPlayerUuid(player), new TRClass());
			sessionData.InTanksLobby = index;
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.TankSucRegister), 5000);
			UpdateTanksLobbyStats(index);
			if (LobbyList[index].TR_TimerTicks < 18)
			{
				LobbyList[index].TR_TimerTicks = 18;
			}
		}
		catch (Exception ex)
		{
			Log.Write("RegisterAccept Exception: " + ex.ToString());
		}
	}

	[CustomEvent("TanksUpdateServerPlayersInLobbyMenuList")]
	public static void TanksUpdateServerPlayersInLobbyMenuList(ExtPlayer player, int state)
	{
		if (!InboundArgs.TanksUpdateServerPlayersInLobbyMenuListArgs.TryParse(new object[1] { state }, out var dto, out var _))
		{
			return;
		}
		state = dto.A0;
		try
		{
			if (player.IsCharacterData())
			{
				if (state == 1 && !PlayersInLobbyMenu.Contains(player))
				{
					PlayersInLobbyMenu.Add(player);
				}
				else if (state == 2 && PlayersInLobbyMenu.Contains(player))
				{
					PlayersInLobbyMenu.Remove(player);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("TanksUpdateServerPlayersInLobbyMenuList Exception: " + ex.ToString());
		}
	}

	public static void UpdateLobbyList()
	{
		try
		{
			lock (PlayersInLobbyMenu)
			{
				foreach (ExtPlayer item in PlayersInLobbyMenu)
				{
					if (item.IsCharacterData())
					{
						ClientEvents.airsoft_updateLobbyList_client(item, EventJson.Of(LobbyList), "tanks");
					}
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("UpdateLobbyList Exception: " + ex.ToString());
		}
	}

	public static void UpdateTanksLobbyStats(int index)
	{
		try
		{
			if (!LobbyList.ContainsKey(index) || LobbyList[index].TR_State != 1 || LobbyList[index].TR_Players.Count < 1)
			{
				return;
			}
			foreach (int item in LobbyList[index].TR_Players.Keys.ToList())
			{
				ExtPlayer playerByUUID = Main.GetPlayerByUUID(item);
				if (!(playerByUUID == null) && playerByUUID.IsCharacterData())
				{
					ClientEvents.airsoft_lobbyMenuHandler(playerByUUID, 3, EventJson.Of(new int[3]
					{
						LobbyList[index].TR_Players.Count,
						2,
						30
					}), "tanks", LobbyList[index].GameStartSeconds);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("UpdateTanksLobbyStats Exception: " + ex.ToString());
		}
	}

	public static void OutTanksLobbyZone(ExtPlayer player, bool needMsg = true)
	{
		try
		{
			if (!player.IsCharacterData())
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			int inTanksLobby = sessionData.InTanksLobby;
			if (inTanksLobby < 0 || !LobbyList.ContainsKey(inTanksLobby) || LobbyList[inTanksLobby].TR_State != 1 || !HasTrPlayer(LobbyList[inTanksLobby].TR_Players, player))
			{
				return;
			}
			sessionData.InTanksLobby = -1;
			DictionaryExtensions.TryRemove(LobbyList[inTanksLobby].TR_Players, GetPlayerUuid(player), out var _);
			if (needMsg)
			{
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.LeftLobby), 3000);
			}
			if (LobbyList[inTanksLobby].TR_Players.Count < 1)
			{
				if (LobbyList[inTanksLobby].TR_Timer != null)
				{
					StopTimerIfAny(LobbyList[inTanksLobby].TR_Timer);
					LobbyList[inTanksLobby].TR_Timer = null;
				}
				if (LobbyList[inTanksLobby].TR_ZoneTimer != null)
				{
					StopTimerIfAny(LobbyList[inTanksLobby].TR_ZoneTimer);
					LobbyList[inTanksLobby].TR_ZoneTimer = null;
				}
				LobbyList.Remove(inTanksLobby);
				UpdateLobbyList();
			}
			else
			{
				UpdateTanksLobbyStats(inTanksLobby);
			}
		}
		catch (Exception ex)
		{
			Log.Write("OutTanksLobbyZone Exception: " + ex.ToString());
		}
	}

	[ServerEvent(Event.VehicleDamage)]
	public static void OnVehicleDamageHandler(ExtVehicle vehicle, float bodyHealthLoss, float engineHealthLoss)
	{
		try
		{
			foreach (KeyValuePair<int, LobbyData> lobby in LobbyList)
			{
				KeyValuePair<int, TRClass> keyValuePair = LobbyList[lobby.Key].TR_Players.FirstOrDefault((KeyValuePair<int, TRClass> p) => p.Value.Vehicle == vehicle);
				if (lobby.Key < 0 || !LobbyList.ContainsKey(lobby.Key) || LobbyList[lobby.Key].TR_State != 2 || !LobbyList[lobby.Key].Vehicles.Contains(vehicle))
				{
					continue;
				}
				if (keyValuePair.Value == null || keyValuePair.Value.Vehicle == null)
				{
					break;
				}
				keyValuePair.Value.Health--;
				ExtPlayer playerByUUID = Main.GetPlayerByUUID(keyValuePair.Key);
				if (!(playerByUUID != null) || !playerByUUID.IsCharacterData())
				{
					continue;
				}
				if (!LobbyList[lobby.Key].TR_RandomGun)
				{
					if (playerByUUID.Health - 2 >= 5)
					{
						AnticheatTac.AddPlayerHealth(playerByUUID, -2);
					}
				}
				else if (playerByUUID.Health - 1 >= 5)
				{
					AnticheatTac.AddPlayerHealth(playerByUUID, -1);
				}
				if (playerByUUID.Health > 7 && keyValuePair.Value.Health > 5)
				{
					continue;
				}
				PlayerExitFromTR(playerByUUID, dc: false, restoremoney: false, checkwinner: false, killlist: true);
				if (playerByUUID != null)
				{
					Notify.Send(playerByUUID, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouLeftFromMp), 5000);
				}
				lock (LobbyList[lobby.Key].TR_Players)
				{
					int count = LobbyList[lobby.Key].TR_Players.Count;
					if (count == 0)
					{
						if (LobbyList[lobby.Key].TR_Players.Keys.Count >= 1)
						{
							foreach (ExtPlayer item in (from p in LobbyList[lobby.Key].TR_Players.Keys.Select(Main.GetPlayerByUUID)
								where p != null
								select p).ToList())
							{
								if (item.IsCharacterData())
								{
									Trigger.SendChatMessage(item, "~o~[Tank Royale] Мероприятие было завершено без победителя.");
								}
							}
						}
						EndGame(lobby.Key);
						break;
					}
					if (count == 1)
					{
						Winner(lobby.Key);
					}
					else
					{
						if (count < 2)
						{
							continue;
						}
						foreach (int item2 in LobbyList[lobby.Key].TR_Players.Keys.ToList())
						{
							ExtPlayer playerByUUID2 = Main.GetPlayerByUUID(item2);
							if (!(playerByUUID2 == null) && playerByUUID2.IsCharacterData())
							{
								Trigger.SendChatMessage(playerByUUID2, $"~o~[Tank Royale] В игре осталось {LobbyList[lobby.Key].TR_Players.Count} танков!");
							}
						}
						continue;
					}
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("OnVehicleDamageHandler Exception: " + ex.ToString());
		}
	}

	private static void Winner(int index)
	{
		try
		{
			if (!LobbyList.ContainsKey(index))
			{
				return;
			}
			List<KeyValuePair<int, TRClass>> list = LobbyList[index].TR_Players.ToList();
			if (list.Count == 0)
			{
				return;
			}
			ExtPlayer playerByUUID = Main.GetPlayerByUUID(list[0].Key);
			if (playerByUUID == null)
			{
				if (LobbyList[index].TR_Players.Keys.Count >= 1)
				{
					foreach (ExtPlayer item in (from p in LobbyList[index].TR_Players.Keys.Select(Main.GetPlayerByUUID)
						where p != null
						select p).ToList())
					{
						if (item.IsCharacterData())
						{
							Trigger.SendChatMessage(item, "~o~[Tank Royale] Мероприятие было завершено без победителя.");
						}
					}
				}
				EndGame(index);
				return;
			}
			CharacterData characterData = playerByUUID.GetCharacterData();
			if (characterData == null)
			{
				if (LobbyList[index].TR_Players.Keys.Count >= 1)
				{
					foreach (ExtPlayer item2 in (from p in LobbyList[index].TR_Players.Keys.Select(Main.GetPlayerByUUID)
						where p != null
						select p).ToList())
					{
						if (item2.IsCharacterData())
						{
							Trigger.SendChatMessage(item2, "~o~[Tank Royale] Мероприятие было завершено без победителя.");
						}
					}
				}
				EndGame(index);
				return;
			}
			long bank;
			lock (LobbyList[index])
			{
				bank = LobbyList[index].TR_Bank;
				LobbyList[index].TR_Bank = 0;
			}
			if (bank <= 0)
			{
				EndGame(index);
				return;
			}
			Guid winnerHold = Guid.Empty;
			List<Guid> burnHolds = new List<Guid>();
			lock (LobbyList[index].TR_Players)
			{
				foreach (TRClass value in LobbyList[index].TR_Players.Values)
				{
					if (!(value.HoldId == Guid.Empty))
					{
						if (TryGetTrPlayer(LobbyList[index].TR_Players, playerByUUID, out TRClass data) && value == data)
						{
							winnerHold = value.HoldId;
						}
						else
						{
							burnHolds.Add(value.HoldId);
						}
						value.HoldId = Guid.Empty;
					}
				}
			}
			int num = Interlocked.Increment(ref _winGen);
			int winnerUuid = characterData.UUID;
			ExtPlayer winnerRef = playerByUUID;
			string opKey = $"tankroyale:win:{index}:{winnerUuid}:g{num}";
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				_ = 2;
				try
				{
					if (winnerHold != Guid.Empty)
					{
						await BetEscrow.ReleaseAsync(winnerHold, winnerRef).ConfigureAwait(continueOnCapturedContext: false);
					}
					if (!(await BetEscrow.TryBurnOrReleaseEachAsync(burnHolds).ConfigureAwait(continueOnCapturedContext: false)))
					{
						Log.Write($"TankRoyale burn failed lobby={index} skip win credit", nLog.Type.Warn);
					}
					else if (!(await EconomyGrants.CreditCharacterAsync(opKey, "tankroyale", "win", winnerUuid, bank, "tankroyale_win").ConfigureAwait(continueOnCapturedContext: false)))
					{
						Log.Write("TankRoyale Winner credit rejected key=" + opKey, nLog.Type.Warn);
					}
					else
					{
						GameLog.Money("system", $"player({winnerUuid})", bank, "TankRoyaleWinner");
					}
				}
				catch (Exception arg)
				{
					Log.Write($"Winner settle: {arg}");
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Winner", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\TankRoyale.cs", 751) != TaskQueueAdmitResult.Accepted)
			{
				Log.Write("TankRoyale admit rejected");
			}
			if (LobbyList[index].TR_Players.Keys.Count >= 1)
			{
				foreach (ExtPlayer item3 in (from p in LobbyList[index].TR_Players.Keys.Select(Main.GetPlayerByUUID)
					where p != null
					select p).ToList())
				{
					if (item3.IsCharacterData())
					{
						int num2 = (TryGetTrPlayer(LobbyList[index].TR_Players, playerByUUID, out TRClass data2) ? data2.Health : 0);
						Trigger.SendChatMessage(item3, $"~o~[Tank Royale] Победитель {playerByUUID.Name.Replace('_', ' ')} выжил с {num2}HP и получил {Wallet.Format(bank)}$.");
					}
				}
			}
			EndGame(index);
		}
		catch (Exception ex)
		{
			Log.Write("Winner Exception: " + ex.ToString());
		}
	}

	private static void DeleteMarkerIfExists(ExtMarker? marker)
	{
		if (marker != null && marker.Exists)
		{
			marker.Delete();
		}
	}

	private static void StopTimerIfAny(string? timerId)
	{
		if (timerId != null)
		{
			Timers.Stop(timerId);
		}
	}

	private static void EndGame(int index, bool withplayers = true)
	{
		try
		{
			if (!LobbyList.ContainsKey(index))
			{
				return;
			}
			if (withplayers && LobbyList[index].TR_Players.Keys.Count >= 1)
			{
				foreach (ExtPlayer item in (from p in LobbyList[index].TR_Players.Keys.Select(Main.GetPlayerByUUID)
					where p != null
					select p).ToList())
				{
					if (item.IsCharacterData())
					{
						PlayerExitFromTR(item);
					}
				}
			}
			DeleteAllVehicles(index);
			DeleteMarkerIfExists(LobbyList[index].TR_Marker);
			LobbyList[index].TR_Marker = null;
			DeleteMarkerIfExists(LobbyList[index].TR_LMarker);
			LobbyList[index].TR_LMarker = null;
			if (LobbyList[index].TR_Timer != null)
			{
				StopTimerIfAny(LobbyList[index].TR_Timer);
				LobbyList[index].TR_Timer = null;
			}
			if (LobbyList[index].TR_ZoneTimer != null)
			{
				StopTimerIfAny(LobbyList[index].TR_ZoneTimer);
				LobbyList[index].TR_ZoneTimer = null;
			}
			LobbyList[index].TR_TimerTicks = 0;
			LobbyList[index].TR_Stage = 0;
			LobbyList[index].TR_State = 0;
			LobbyList[index].TR_Bank = 0;
			LobbyList[index].TR_Players = new Dictionary<int, TRClass>();
			LobbyList.Remove(index);
			UpdateLobbyList();
		}
		catch (Exception ex)
		{
			Log.Write("EndGame Exception: " + ex.ToString());
		}
	}

	private static void DeleteAllVehicles(int index)
	{
		try
		{
			if (LobbyList[index].Vehicles.Count >= 1)
			{
				foreach (ExtVehicle vehicle in LobbyList[index].Vehicles)
				{
					VehicleStreaming.DeleteVehicle(vehicle);
				}
			}
			LobbyList[index].Vehicles = new List<ExtVehicle>();
		}
		catch (Exception ex)
		{
			Log.Write("DeleteAllVehicles Exception: " + ex.ToString());
		}
	}

	private static void ApplyTankRoyaleHoldsAndStart(int index, List<(int Uuid, Guid HoldId)> held, int price)
	{
		try
		{
			if (!LobbyList.ContainsKey(index))
			{
				foreach (var item in held)
				{
					if (!(item.HoldId == Guid.Empty))
					{
						Guid holdId = item.HoldId;
						if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
						{
							try
							{
								await BetEscrow.ReleaseAsync(holdId).ConfigureAwait(continueOnCapturedContext: false);
							}
							catch
							{
							}
						}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "ApplyTankRoyaleHoldsAndStart", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\TankRoyale.cs", 877) != TaskQueueAdmitResult.Accepted)
						{
							Log.Write("TankRoyale admit rejected");
						}
					}
				}
				return;
			}
			Dictionary<int, Guid> dictionary = held.Where(((int Uuid, Guid HoldId) h) => h.HoldId != Guid.Empty).ToDictionary(((int Uuid, Guid HoldId) h) => h.Uuid, ((int Uuid, Guid HoldId) h) => h.HoldId);
			foreach (int item2 in LobbyList[index].TR_Players.Keys.ToList())
			{
				if (!dictionary.ContainsKey(item2))
				{
					DictionaryExtensions.TryRemove(LobbyList[index].TR_Players, item2, out var _);
					SessionData sessionData = Main.GetPlayerByUUID(item2)?.GetSessionData();
					if (sessionData != null)
					{
						sessionData.InTanksLobby = -1;
					}
				}
			}
			foreach (KeyValuePair<int, Guid> item3 in dictionary)
			{
				if (!LobbyList[index].TR_Players.TryGetValue(item3.Key, out TRClass value2))
				{
					Guid releaseHold = item3.Value;
					if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
					{
						try
						{
							await BetEscrow.ReleaseAsync(releaseHold).ConfigureAwait(continueOnCapturedContext: false);
						}
						catch
						{
						}
					}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "ApplyTankRoyaleHoldsAndStart", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\TankRoyale.cs", 905) != TaskQueueAdmitResult.Accepted)
					{
						Log.Write("TankRoyale admit rejected");
					}
					continue;
				}
				value2.HoldId = item3.Value;
				LobbyList[index].TR_Bank += Convert.ToInt32((double)price * 0.7);
				GameLog.Money($"player({item3.Key})", "system", price, "TankRoyaleRegister");
				ExtPlayer playerByUUID = Main.GetPlayerByUUID(item3.Key);
				if (playerByUUID != null && playerByUUID.IsCharacterData())
				{
					Notify.Send(playerByUUID, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.TargetLastAlive), 3000);
					Notify.Send(playerByUUID, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.LoseIfDamage), 5000);
				}
			}
			if (LobbyList[index].TR_Players.Count >= 2)
			{
				LobbyList[index].TR_Stage = 0;
				LobbyList[index].TR_ZoneTimer = Timers.Start(1000, () =>
				{
					if (LobbyList[index].TR_State == 2)
					{
						foreach (ExtPlayer item4 in (from extPlayer in LobbyList[index].TR_Players.Keys.Select(Main.GetPlayerByUUID)
							where extPlayer != null
							select extPlayer).ToList())
						{
							if (item4.Position.DistanceTo2D(TR_Center) > TR_Stages[LobbyList[index].TR_Stage] / 2f && HasTrPlayer(LobbyList[index].TR_Players, item4) && TryGetTrPlayer(LobbyList[index].TR_Players, item4, out TRClass data2))
							{
								ExtVehicle vehicle = data2.Vehicle;
								if (vehicle != null)
								{
									OnVehicleDamageHandler(vehicle, 0f, 0f);
								}
							}
						}
					}
				}, isnapitask: true, "ApplyTankRoyaleHoldsAndStart", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\TankRoyale.cs", 930);
				LobbyList[index].TR_Marker = (ExtMarker)NAPI.Marker.CreateMarker(28, TR_Center, new Vector3(), new Vector3(), TR_Stages[0], new Color(255, 0, 0, 50), bobUpAndDown: false, 10u);
				LobbyList[index].TR_State = 2;
				LobbyList[index].TR_RandomGun = ThreadSafeRandom.Next(0, 10) > 7;
				int num = 0;
				lock (LobbyList[index].TR_Players)
				{
					foreach (int item5 in LobbyList[index].TR_Players.Keys.ToList())
					{
						ExtPlayer playerByUUID2 = Main.GetPlayerByUUID(item5);
						if (playerByUUID2 == null)
						{
							continue;
						}
						CharacterData characterData = playerByUUID2.GetCharacterData();
						if (characterData == null)
						{
							continue;
						}
						ClientEvents.airsoft_lobbyMenuHandler(playerByUUID2, 2);
						ClientEvents.VehicleEnterToggle(playerByUUID2, false);
						ClientEvents.freeze(playerByUUID2, true);
						string numberPlate = VehicleManager.GenerateNumber(VehicleAccess.Tank, "TANK-");
						ExtVehicle extVehicle = VehicleStreaming.CreateVehicle(NAPI.Util.GetHashKey("rhino"), TR_Vehicles[num], 0f, 0, 0, numberPlate, byte.MaxValue, locked: false, engine: true, 10u, 200, -1, cm: false, cd: false, cmk: false, "NONE", VehicleAccess.Tank, -1, num);
						if (!(extVehicle == null))
						{
							if (LobbyList[index].TR_RandomGun)
							{
								extVehicle.SetMod(10, 2);
							}
							extVehicle.Repair();
							extVehicle.SetSharedData("tyreBurstMask", 0);
							TeleportDetectMonitor.RelocatePlayerWithDimensionAndVoiceReset(playerByUUID2, TR_Vehicles[num], 10u, instancedFullVoiceAndRadioReset: false);
							AnticheatTac.SetPlayerHealth(playerByUUID2, 100);
							if (TryGetTrPlayer(LobbyList[index].TR_Players, playerByUUID2, out TRClass data))
							{
								data.Vehicle = extVehicle;
								data.Health = ((!LobbyList[index].TR_RandomGun) ? 50 : 100);
							}
							LobbyList[index].Vehicles.Add(extVehicle);
							VehicleManager.SafeSetIntoVehicle(playerByUUID2, extVehicle);
							if (!characterData.Achievements[2])
							{
								characterData.Achievements[2] = true;
								Notify.Send(playerByUUID2, NotifyType.Alert, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.HowToJump), 5000);
							}
							num++;
						}
					}
					VehicleSlapperDetectMonitor.ExtendSlapperSilenceNearPosition(TR_Center, 10u, 80f, 15.0);
				}
				Timers.StartOnce(2000, () =>
				{
					foreach (int item6 in LobbyList[index].TR_Players.Keys.ToList())
					{
						ExtPlayer playerByUUID3 = Main.GetPlayerByUUID(item6);
						if (!(playerByUUID3 == null) && playerByUUID3.IsCharacterData())
						{
							ClientEvents.VehicleEnterToggle(playerByUUID3, true);
							ClientEvents.freeze(playerByUUID3, false);
							ExtVehicle extVehicle2 = null;
							if (TryGetTrPlayer(LobbyList[index].TR_Players, playerByUUID3, out TRClass data2))
							{
								extVehicle2 = data2.Vehicle;
							}
							if (!(extVehicle2 == null))
							{
								VehicleLocalData vehicleLocalData = extVehicle2.GetVehicleLocalData();
								if (vehicleLocalData != null && playerByUUID3.Position.DistanceTo2D(TR_Center) > TR_Stages[0] / 2f)
								{
									ExtVehicle extVehicle3 = ExtVehicle.FromVehicle(extVehicle2);
									if (extVehicle3 != null && extVehicle3.Exists)
									{
										VehicleSlapperDetectMonitor.BeforeServerMovedVehicle(extVehicle3);
									}
									else
									{
										try
										{
											List<Entity> vehicleOccupants = NAPI.Vehicle.GetVehicleOccupants(extVehicle2);
											if (vehicleOccupants != null)
											{
												foreach (Entity item7 in vehicleOccupants)
												{
													ExtPlayer extPlayer = ExtPlayer.FromEntity(item7);
													if (extPlayer != null && extPlayer.Exists)
													{
														TeleportDetectMonitor.ArmServerTeleport(extPlayer);
													}
												}
											}
										}
										catch
										{
										}
										TeleportDetectMonitor.ArmServerTeleport(playerByUUID3);
									}
									extVehicle2.Position = TR_Vehicles[vehicleLocalData.Number];
									if (extVehicle3 != null && extVehicle3.Exists)
									{
										VehicleSlapperDetectMonitor.AfterServerMovedVehicle(extVehicle3);
									}
									VehicleManager.SafeSetIntoVehicle(playerByUUID3, extVehicle2);
								}
							}
						}
					}
				}, isnapitask: true, "ApplyTankRoyaleHoldsAndStart", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\TankRoyale.cs", 989);
				return;
			}
			foreach (KeyValuePair<int, TRClass> item8 in LobbyList[index].TR_Players.ToList())
			{
				if (!(item8.Value.HoldId == Guid.Empty))
				{
					Guid holdId2 = item8.Value.HoldId;
					item8.Value.HoldId = Guid.Empty;
					ExtPlayer p = Main.GetPlayerByUUID(item8.Key);
					if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
					{
						try
						{
							await BetEscrow.ReleaseAsync(holdId2, p).ConfigureAwait(continueOnCapturedContext: false);
						}
						catch
						{
						}
					}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "ApplyTankRoyaleHoldsAndStart", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\TankRoyale.cs", 1042) != TaskQueueAdmitResult.Accepted)
					{
						Log.Write("TankRoyale admit rejected");
					}
				}
			}
			if (LobbyList[index].TR_Players.Keys.Count >= 1)
			{
				foreach (ExtPlayer item9 in (from extPlayer in LobbyList[index].TR_Players.Keys.Select(Main.GetPlayerByUUID)
					where extPlayer != null
					select extPlayer).ToList())
				{
					if (item9.IsCharacterData())
					{
						Trigger.SendChatMessage(item9, LangFunc.GetText(LangType.Ru, DataName.TooNotManyPlayers));
					}
				}
			}
			EndGame(index, withplayers: false);
		}
		catch (Exception arg)
		{
			Log.Write($"ApplyTankRoyaleHoldsAndStart Exception: {arg}");
		}
	}

	private static void TankRoyale_Tick(int index)
	{
		try
		{
			if (!LobbyList.ContainsKey(index))
			{
				return;
			}
			LobbyList[index].TR_TimerTicks++;
			switch (LobbyList[index].TR_State)
			{
			case 0:
				if (LobbyList[index].TR_Timer != null)
				{
					StopTimerIfAny(LobbyList[index].TR_Timer);
					LobbyList[index].TR_Timer = null;
				}
				if (LobbyList[index].TR_ZoneTimer != null)
				{
					StopTimerIfAny(LobbyList[index].TR_ZoneTimer);
					LobbyList[index].TR_ZoneTimer = null;
				}
				break;
			case 1:
				if (LobbyList[index].TR_TimerTicks == 19)
				{
					foreach (ExtPlayer item2 in (from p in LobbyList[index].TR_Players.Keys.Select(Main.GetPlayerByUUID)
						where p != null
						select p).ToList())
					{
						SessionData sessionData = item2.GetSessionData();
						if (sessionData != null)
						{
							if (!SafeZones.IsSafeZone(sessionData.InsideSafeZone, SafeZones.ZoneName.newarena))
							{
								Notify.Send(item2, NotifyType.Info, NotifyPosition.BottomCenter, "Если Вы будете вне Зелёной Зоны мероприятия, то не попадёте на мероприятие.", 3000);
							}
							else if (item2.IsInVehicle)
							{
								Notify.Send(item2, NotifyType.Info, NotifyPosition.BottomCenter, "Если Вы будете сидеть в машине, то не попадёте на мероприятие.", 3000);
							}
						}
					}
					break;
				}
				if (LobbyList[index].TR_TimerTicks != 20)
				{
					break;
				}
				if (LobbyList[index].TR_Players.Count >= 2)
				{
					List<ExtPlayer?> list = (from p in LobbyList[index].TR_Players.Keys.Select(Main.GetPlayerByUUID)
						where p != null
						select p).ToList();
					List<ExtPlayer> list2 = new List<ExtPlayer>();
					foreach (ExtPlayer item3 in list)
					{
						if (!HasTrPlayer(LobbyList[index].TR_Players, item3))
						{
							continue;
						}
						SessionData sessionData2 = item3.GetSessionData();
						if (sessionData2 != null)
						{
							TRClass value;
							if (item3.GetCharacterData() == null)
							{
								DictionaryExtensions.TryRemove(LobbyList[index].TR_Players, GetPlayerUuid(item3), out value);
								sessionData2.InTanksLobby = -1;
							}
							else if (!SafeZones.IsSafeZone(sessionData2.InsideSafeZone, SafeZones.ZoneName.newarena))
							{
								Notify.Send(item3, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MpLeftCuzFar), 6000);
								DictionaryExtensions.TryRemove(LobbyList[index].TR_Players, GetPlayerUuid(item3), out value);
								sessionData2.InTanksLobby = -1;
							}
							else if (item3.IsInVehicle)
							{
								Notify.Send(item3, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MpLeftCuzVeh), 6000);
								DictionaryExtensions.TryRemove(LobbyList[index].TR_Players, GetPlayerUuid(item3), out value);
								sessionData2.InTanksLobby = -1;
							}
							else if (UpdateData.CanIChange(item3, LobbyList[index].LobbyPrice, errortext: true) != byte.MaxValue)
							{
								DictionaryExtensions.TryRemove(LobbyList[index].TR_Players, GetPlayerUuid(item3), out value);
								sessionData2.InTanksLobby = -1;
							}
							else
							{
								list2.Add(item3);
							}
						}
					}
					if (list2.Count >= 2)
					{
						int lobbyIndex = index;
						int price = LobbyList[index].LobbyPrice;
						List<int> eligibleUuids = (from u in list2.Select(GetPlayerUuid)
							where u > 0
							select u).Distinct().ToList();
						if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
						{
							List<(int Uuid, Guid HoldId)> held = new List<(int, Guid)>();
							try
							{
								foreach (int uuid in eligibleUuids)
								{
									ExtPlayer playerByUUID2 = Main.GetPlayerByUUID(uuid);
									if (!(playerByUUID2 == null))
									{
										var (flag, item) = await BetEscrow.TryHoldAsync(playerByUUID2, price).ConfigureAwait(continueOnCapturedContext: false);
										if (flag)
										{
											held.Add((uuid, item));
										}
									}
								}
								await Trigger.RunOnMainThreadAsync(() =>
								{
									ApplyTankRoyaleHoldsAndStart(lobbyIndex, held, price);
								}, "TankRoyale_Tick", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\TankRoyale.cs", 1164).ConfigureAwait(continueOnCapturedContext: false);
							}
							catch (Exception arg)
							{
								Log.Write($"TankRoyale fees hold: {arg}");
								foreach (var item4 in held)
								{
									try
									{
										await BetEscrow.ReleaseAsync(item4.HoldId).ConfigureAwait(continueOnCapturedContext: false);
									}
									catch
									{
									}
								}
							}
						}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "TankRoyale_Tick", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\TankRoyale.cs", 1150) != TaskQueueAdmitResult.Accepted)
						{
							Log.Write("TankRoyale admit rejected");
						}
						break;
					}
					if (LobbyList[index].TR_Players.Keys.Count >= 1)
					{
						foreach (ExtPlayer item5 in (from p in LobbyList[index].TR_Players.Keys.Select(Main.GetPlayerByUUID)
							where p != null
							select p).ToList())
						{
							if (item5.IsCharacterData())
							{
								Trigger.SendChatMessage(item5, LangFunc.GetText(LangType.Ru, DataName.TooNotManyPlayers));
							}
						}
					}
					EndGame(index, withplayers: false);
					break;
				}
				if (LobbyList[index].TR_Players.Keys.Count >= 1)
				{
					foreach (ExtPlayer item6 in (from p in LobbyList[index].TR_Players.Keys.Select(Main.GetPlayerByUUID)
						where p != null
						select p).ToList())
					{
						if (item6.IsCharacterData())
						{
							Trigger.SendChatMessage(item6, LangFunc.GetText(LangType.Ru, DataName.TooNotManyPlayers));
						}
					}
				}
				EndGame(index, withplayers: false);
				break;
			case 2:
				switch (LobbyList[index].TR_TimerTicks)
				{
				case 21:
					LobbyList[index].TR_LMarker = (ExtMarker)NAPI.Marker.CreateMarker(28, TR_Center, new Vector3(), new Vector3(), TR_Stages[1], new Color(0, 255, 0, 50), bobUpAndDown: false, 10u);
					lock (LobbyList[index].TR_Players)
					{
						foreach (int item7 in LobbyList[index].TR_Players.Keys.ToList())
						{
							ExtPlayer playerByUUID = Main.GetPlayerByUUID(item7);
							if (!(playerByUUID == null) && playerByUUID.IsCharacterData())
							{
								Notify.Send(playerByUUID, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.RedCircleHp), 10000);
							}
						}
						break;
					}
				case 22:
					DeleteMarkerIfExists(LobbyList[index].TR_Marker);
					LobbyList[index].TR_Marker = null;
					LobbyList[index].TR_Stage = 1;
					LobbyList[index].TR_Marker = (ExtMarker)NAPI.Marker.CreateMarker(28, TR_Center, new Vector3(), new Vector3(), TR_Stages[1], new Color(255, 0, 0, 50), bobUpAndDown: false, 10u);
					break;
				case 23:
					DeleteMarkerIfExists(LobbyList[index].TR_LMarker);
					LobbyList[index].TR_LMarker = null;
					LobbyList[index].TR_LMarker = (ExtMarker)NAPI.Marker.CreateMarker(28, TR_Center, new Vector3(), new Vector3(), TR_Stages[2], new Color(0, 255, 0, 50), bobUpAndDown: false, 10u);
					break;
				case 24:
					DeleteMarkerIfExists(LobbyList[index].TR_Marker);
					LobbyList[index].TR_Marker = null;
					LobbyList[index].TR_Stage = 2;
					LobbyList[index].TR_Marker = (ExtMarker)NAPI.Marker.CreateMarker(28, TR_Center, new Vector3(), new Vector3(), TR_Stages[2], new Color(255, 0, 0, 50), bobUpAndDown: false, 10u);
					break;
				case 25:
					DeleteMarkerIfExists(LobbyList[index].TR_LMarker);
					LobbyList[index].TR_LMarker = null;
					LobbyList[index].TR_LMarker = (ExtMarker)NAPI.Marker.CreateMarker(28, TR_Center, new Vector3(), new Vector3(), TR_Stages[3], new Color(0, 255, 0, 50), bobUpAndDown: false, 10u);
					break;
				case 26:
					DeleteMarkerIfExists(LobbyList[index].TR_Marker);
					LobbyList[index].TR_Marker = null;
					LobbyList[index].TR_Stage = 3;
					LobbyList[index].TR_Marker = (ExtMarker)NAPI.Marker.CreateMarker(28, TR_Center, new Vector3(), new Vector3(), TR_Stages[3], new Color(255, 0, 0, 50), bobUpAndDown: false, 10u);
					break;
				case 27:
					DeleteMarkerIfExists(LobbyList[index].TR_LMarker);
					LobbyList[index].TR_LMarker = null;
					LobbyList[index].TR_LMarker = (ExtMarker)NAPI.Marker.CreateMarker(28, TR_Center, new Vector3(), new Vector3(), TR_Stages[4], new Color(0, 255, 0, 50), bobUpAndDown: false, 10u);
					break;
				case 28:
					DeleteMarkerIfExists(LobbyList[index].TR_Marker);
					LobbyList[index].TR_Marker = null;
					LobbyList[index].TR_Stage = 4;
					LobbyList[index].TR_Marker = (ExtMarker)NAPI.Marker.CreateMarker(28, TR_Center, new Vector3(), new Vector3(), TR_Stages[4], new Color(255, 0, 0, 50), bobUpAndDown: false, 10u);
					break;
				case 40:
					DeleteMarkerIfExists(LobbyList[index].TR_Marker);
					LobbyList[index].TR_Marker = null;
					DeleteMarkerIfExists(LobbyList[index].TR_LMarker);
					LobbyList[index].TR_LMarker = null;
					if (LobbyList[index].TR_Players.Keys.Count >= 1)
					{
						foreach (ExtPlayer item8 in (from p in LobbyList[index].TR_Players.Keys.Select(Main.GetPlayerByUUID)
							where p != null
							select p).ToList())
						{
							if (item8.IsCharacterData())
							{
								Trigger.SendChatMessage(item8, LangFunc.GetText(LangType.Ru, DataName.NoWinnerWin));
							}
						}
					}
					EndGame(index);
					break;
				}
				break;
			}
		}
		catch (Exception ex)
		{
			Log.Write("TankRoyale_Tick Exception: " + ex.ToString());
		}
	}
}
