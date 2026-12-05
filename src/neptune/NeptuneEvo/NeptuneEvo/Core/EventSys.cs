using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using GTANetworkAPI;
using Localization;
using MySqlConnector;
using NeptuneEvo.Anticheat;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.MoneySystem;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Utils;
using NeptuneEvo.VehicleData.LocalData.Models;
using Redage.SDK;

namespace NeptuneEvo.Core;

internal class EventSys : Script
{
	public class PlayerData
	{
		public Vector3 Position { get; set; } = new Vector3();

		public Vector3 Rotation { get; set; } = new Vector3();

		public int Health { get; set; }

		public uint Dimension { get; set; }
	}

	public class CustomEvent
	{
		public Dictionary<int, PlayerData> EventMembers = new Dictionary<int, PlayerData>();

		public string? Name { get; set; }

		public ExtPlayer? Admin { get; set; }

		public Vector3 Position { get; set; } = new Vector3();

		public uint Dimension { get; set; }

		public ushort MembersLimit { get; set; }

		public ExtPlayer? Winner { get; set; }

		public long Reward { get; set; }

		public ExtColShape? Zone { get; set; }

		public float ZoneRadius { get; set; }

		public byte EventState { get; set; }

		public DateTime Started { get; set; }

		public long RewardLimit { get; set; }
	}

	public static CustomEvent AdminEvent = new CustomEvent();

	private static readonly nLog Log = new nLog("Core.EventSys");

	private const string CoolMsgProposalSubTitle = "Предложение";

	private static string? AdminMpZoneWatchTimerId;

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
		if (uuid > 0)
		{
			DictionaryExtensions.TryRemove(AdminEvent.EventMembers, uuid, out var _);
		}
	}

	private static bool IsEventMember(ExtPlayer player)
	{
		int playerUuid = GetPlayerUuid(player);
		if (playerUuid > 0)
		{
			return AdminEvent.EventMembers.ContainsKey(playerUuid);
		}
		return false;
	}

	public static void Init()
	{
		AdminEvent.RewardLimit = Main.ServerSettings.EventRewardLimit;
	}

	private static void StartAdminMpZoneWatch()
	{
		StopAdminMpZoneWatch();
		if (!(AdminEvent.Zone == null) && !(AdminEvent.ZoneRadius < 10f))
		{
			AdminMpZoneWatchTimerId = Timers.Start("adminMpZoneWatch", 750, TickAdminMpZoneExit, isnapitask: true);
		}
	}

	private static void StopAdminMpZoneWatch()
	{
		if (!string.IsNullOrEmpty(AdminMpZoneWatchTimerId))
		{
			Timers.Stop(AdminMpZoneWatchTimerId);
			AdminMpZoneWatchTimerId = null;
		}
	}

	private static void TickAdminMpZoneExit()
	{
		try
		{
			if (AdminEvent.EventState != 2 || AdminEvent.Zone == null || AdminEvent.ZoneRadius < 10f)
			{
				return;
			}
			Vector3 position = AdminEvent.Position;
			float zoneRadius = AdminEvent.ZoneRadius;
			float num = zoneRadius * zoneRadius;
			foreach (int item in AdminEvent.EventMembers.Keys.ToList())
			{
				ExtPlayer playerByUUID = Main.GetPlayerByUUID(item);
				if (playerByUUID == null || !playerByUUID.Exists || !playerByUUID.IsCharacterData())
				{
					continue;
				}
				if (playerByUUID.Dimension != AdminEvent.Dimension)
				{
					OutAdminMP(playerByUUID);
					continue;
				}
				Vector3 position2 = playerByUUID.Position;
				float num2 = position2.X - position.X;
				float num3 = position2.Y - position.Y;
				float num4 = position2.Z - position.Z;
				if (num2 * num2 + num3 * num3 + num4 * num4 > num)
				{
					OutAdminMP(playerByUUID);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"TickAdminMpZoneExit Exception: {arg}");
		}
	}

	private static void DeleteClientFromEvent(ExtPlayer player)
	{
		int playerUuid = GetPlayerUuid(player);
		if (playerUuid > 0)
		{
			DictionaryExtensions.TryRemove(AdminEvent.EventMembers, playerUuid, out var _);
		}
	}

	public static void OnPlayerDisconnected(ExtPlayer player)
	{
		try
		{
			if (player == null || AdminEvent.EventState == 0)
			{
				return;
			}
			if (AdminEvent.Admin != null && AdminEvent.Admin == player)
			{
				ForceCleanupAdminEvent();
			}
			else if (IsEventMember(player))
			{
				DeleteClientFromEvent(player);
				if (AdminEvent.EventState == 2 && AdminEvent.EventMembers.Count == 0)
				{
					CloseAdminEvent(AdminEvent.Admin, 0L, -1, 0L, -1, 0L);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("OnPlayerDisconnected Exception: " + ex.ToString());
		}
	}

	private static void ForceCleanupAdminEvent()
	{
		StopAdminMpZoneWatch();
		if (AdminEvent.Zone != null && AdminEvent.Zone.Exists)
		{
			CustomColShape.DeleteColShape(AdminEvent.Zone);
		}
		AdminEvent.Zone = null;
		foreach (int item in AdminEvent.EventMembers.Keys.ToList())
		{
			ExtPlayer playerByUUID = Main.GetPlayerByUUID(item);
			if (!(playerByUUID == null) && playerByUUID.Exists)
			{
				ExitFromMP(playerByUUID, check: false);
			}
		}
		AdminEvent = new CustomEvent();
		AdminEvent.RewardLimit = Main.ServerSettings.EventRewardLimit;
	}

	public static bool ExitFromMP(ExtPlayer player, bool check = true)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return true;
			}
			if (IsEventMember(player))
			{
				int playerUuid = GetPlayerUuid(player);
				if (playerUuid <= 0 || !AdminEvent.EventMembers.TryGetValue(playerUuid, out PlayerData value))
				{
					return true;
				}
				if (sessionData.AdminSkin)
				{
					sessionData.AdminSkin = false;
					player.SetDefaultSkin();
				}
				DeleteClientFromEvent(player);
				if (check && AdminEvent.EventState == 2 && AdminEvent.EventMembers.Count == 0)
				{
					CloseAdminEvent(AdminEvent.Admin, 0L, -1, 0L, -1, 0L);
				}
				TeleportDetectMonitor.SpawnPlayerAtWithDimensionAndVoiceReset(player, new Vector3(value.Position.X, value.Position.Y, value.Position.Z), value.Dimension, instancedFullVoiceAndRadioReset: false);
				AnticheatTac.SetPlayerHealth(player, value.Health);
				return true;
			}
		}
		catch (Exception ex)
		{
			Log.Write("ExitFromMP Exception: " + ex.ToString());
		}
		return false;
	}

	[Command("createmp", "Используйте: /createmp [Лимит участников] [Радиус зоны] [Название мероприятия]", GreedyArg = true)]
	public static void CreateEvent(ExtPlayer player, ushort members, float radius, string eventname)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "createmp"))
			{
				return;
			}
			if (AdminEvent.EventState == 0)
			{
				if (eventname.Length < 50)
				{
					if (radius >= 10f)
					{
						AdminEvent.Zone = CustomColShape.CreateSphereColShape(player.Position, radius, UpdateData.GetPlayerDimension(player), ColShapeEnums.AdminMP);
					}
					AdminEvent.ZoneRadius = ((radius >= 10f) ? radius : 0f);
					AdminEvent.EventState = 1;
					AdminEvent.EventMembers = new Dictionary<int, PlayerData>();
					if (members >= NAPI.Server.GetMaxPlayers())
					{
						members = 0;
					}
					AdminEvent.Started = DateTime.Now;
					AdminEvent.MembersLimit = members;
					AdminEvent.Name = eventname;
					AdminEvent.Winner = null;
					AdminEvent.Position = player.Position;
					AdminEvent.Dimension = UpdateData.GetPlayerDimension(player);
					AdminEvent.Admin = player;
					AddAdminEventLog();
					NAPI.Chat.SendChatMessageToAll(LangFunc.GetText(LangType.Ru, DataName.EventStart, ChatColors.AMP, eventname));
					if (members != 0)
					{
						NAPI.Chat.SendChatMessageToAll(LangFunc.GetText(LangType.Ru, DataName.EventMemberLimit, ChatColors.AMP, members));
					}
					else
					{
						NAPI.Chat.SendChatMessageToAll(LangFunc.GetText(LangType.Ru, DataName.LimitMemberNoStart, ChatColors.AMP));
					}
					if (AdminEvent.Zone != null)
					{
						NAPI.Chat.SendChatMessageToAll(LangFunc.GetText(LangType.Ru, DataName.MpRadiusTp, ChatColors.AMP, radius));
					}
					NAPI.Chat.SendChatMessageToAll(LangFunc.GetText(LangType.Ru, DataName.TpMpTp, ChatColors.AMP));
				}
				else
				{
					Trigger.SendChatMessage(player, LangFunc.GetText(LangType.Ru, DataName.TooLongMpName));
				}
			}
			else
			{
				Trigger.SendChatMessage(player, LangFunc.GetText(LangType.Ru, DataName.OneMpExists));
			}
		}
		catch (Exception ex)
		{
			Log.Write("CreateEvent Exception: " + ex.ToString());
		}
	}

	public static void SendPlayersToEvent(string subTitle, string title, string desc, string image, ushort timeWait, string fromStatic = "")
	{
		foreach (ExtPlayer player in NeptuneEvo.Character.Repository.GetPlayers())
		{
			if (player.IsCharacterData())
			{
				ClientEvents.hud_event(player, subTitle, title, desc, image, timeWait, fromStatic ?? "");
			}
		}
	}

	public static void SendCoolMsg(ExtPlayer player, string subTitle, string title, string desc, string image, ushort timeWait, string fromStatic = "")
	{
		if (player == null)
		{
			return;
		}
		if (Thread.CurrentThread.Name != "Main")
		{
			Trigger.SetMainTask(() =>
			{
				SendCoolMsg(player, subTitle, title, desc, image, timeWait, fromStatic);
			}, "SendCoolMsg", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\EventSys.cs", 287);
		}
		else if (player.IsCharacterData())
		{
			if (subTitle == "Предложение")
			{
				ClientEvents.hud_event_proposal_cool(player, subTitle, title, desc, image, timeWait, fromStatic ?? "");
			}
			else
			{
				ClientEvents.hud_event_cool(player, subTitle, title, desc, image, timeWait, fromStatic ?? "");
			}
		}
	}

	[Interaction(ColShapeEnums.AdminMP, false, true)]
	public static void OutAdminMP(ExtPlayer player)
	{
		if (player.IsCharacterData() && AdminEvent.EventState == 2 && IsEventMember(player))
		{
			ExitFromMP(player);
			Trigger.SendChatMessage(player, LangFunc.GetText(LangType.Ru, DataName.LeftMpTer));
		}
	}

	[Command("startmp")]
	public static void StartEvent(ExtPlayer player)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "startmp"))
			{
				return;
			}
			if (AdminEvent.EventState == 1)
			{
				if (AdminEvent.EventMembers.Count >= 1)
				{
					AdminEvent.EventState = 2;
					StartAdminMpZoneWatch();
					NAPI.Chat.SendChatMessageToAll(LangFunc.GetText(LangType.Ru, DataName.MpNameStarted, ChatColors.AMP, AdminEvent.Name));
					NAPI.Chat.SendChatMessageToAll(LangFunc.GetText(LangType.Ru, DataName.MpPlayers, ChatColors.AMP, AdminEvent.EventMembers.Count));
				}
				else
				{
					Trigger.SendChatMessage(player, LangFunc.GetText(LangType.Ru, DataName.CantStartMpWithout));
				}
			}
			else
			{
				Trigger.SendChatMessage(player, LangFunc.GetText(LangType.Ru, DataName.MpNotStarted));
			}
		}
		catch (Exception ex)
		{
			Log.Write("StartEvent Exception: " + ex.ToString());
		}
	}

	[Command("stopmp", "Используйте: /stopmp [ID Победителя] [Награда #1] [ID Победителя2?] [Награда #2?] [ID Победителя3?] [Награда #3?]")]
	public static void MPReward(ExtPlayer player, int pid, long reward, int pid2 = -1, long reward2 = 0L, int pid3 = -1, long reward3 = 0L)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "stopmp") || pid < 0)
			{
				return;
			}
			if (pid2 != -1 && (pid == pid2 || (pid3 != -1 && (pid2 == pid3 || pid == pid3))))
			{
				Trigger.SendChatMessage(player, LangFunc.GetText(LangType.Ru, DataName.OneWinnerMpCant));
			}
			else if (AdminEvent.EventState == 2)
			{
				if (reward >= 0 && reward <= AdminEvent.RewardLimit)
				{
					if (AdminEvent.Winner == null)
					{
						ExtPlayer playerByID = Main.GetPlayerByID(pid);
						if (playerByID != null)
						{
							if ((GetPlayerUuid(playerByID) > 0 && AdminEvent.EventMembers.ContainsKey(GetPlayerUuid(playerByID))) || AdminEvent.Admin == playerByID)
							{
								CloseAdminEvent(playerByID, reward, pid2, reward2, pid3, reward3);
							}
							else
							{
								Trigger.SendChatMessage(player, LangFunc.GetText(LangType.Ru, DataName.PlayerNotFoundMp));
							}
						}
						else
						{
							Trigger.SendChatMessage(player, LangFunc.GetText(LangType.Ru, DataName.CantFindPlayerWithId));
						}
					}
					else
					{
						Trigger.SendChatMessage(player, LangFunc.GetText(LangType.Ru, DataName.WinnerBilNaznachen));
					}
				}
				else
				{
					Trigger.SendChatMessage(player, "Награда не может превышать выставленный лимит: " + AdminEvent.RewardLimit + ".");
				}
			}
			else
			{
				Trigger.SendChatMessage(player, LangFunc.GetText(LangType.Ru, DataName.MpNotStarted));
			}
		}
		catch (Exception ex)
		{
			Log.Write("MPReward Exception: " + ex.ToString());
		}
	}

	[Command("mpveh", "Используйте: /mpveh [Название модели] [Цвет] [Цвет] [Количество машин]")]
	public static void CreateMPVehs(ExtPlayer player, string model, byte c1, byte c2, byte count)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "mpveh"))
			{
				return;
			}
			if (UpdateData.GetPlayerDimension(player) == 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantUse0Dim), 3000);
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			if (AdminEvent.EventState >= 1)
			{
				if (count >= 1 && count <= 10)
				{
					uint num = (uint)NAPI.Util.VehicleNameToModel(model);
					if (num != 0)
					{
						for (byte b = 0; b != count; b++)
						{
							ExtVehicle extVehicle = VehicleStreaming.CreateVehicle(num, new Vector3(player.Position.X + (float)(4 * b), player.Position.Y, player.Position.Z), player.Rotation.Z, c1, c2, "EVENTCAR", byte.MaxValue, locked: false, engine: true, UpdateData.GetPlayerDimension(player), 9999, -1, cm: false, cd: false, cmk: false, "NONE", VehicleAccess.Event, -1, -2);
							if (!(extVehicle == null))
							{
								extVehicle.PrimaryColor = c1;
								extVehicle.SecondaryColor = c2;
							}
						}
						AdminEvent.Admin = player;
						return;
					}
					if (characterData.AdminLVL <= 5)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoVehThatName), 3000);
						return;
					}
					uint hashKey = NAPI.Util.GetHashKey(model);
					for (byte b2 = 0; b2 != count; b2++)
					{
						ExtVehicle extVehicle2 = VehicleStreaming.CreateVehicle(hashKey, new Vector3(player.Position.X + (float)(4 * b2), player.Position.Y, player.Position.Z), player.Rotation.Z, c1, c2, "EVENTCAR", byte.MaxValue, locked: false, engine: true, UpdateData.GetPlayerDimension(player), 9999, -1, cm: false, cd: false, cmk: false, "NONE", VehicleAccess.Event, -1, -2);
						if (!(extVehicle2 == null))
						{
							extVehicle2.PrimaryColor = c1;
							extVehicle2.SecondaryColor = c2;
						}
					}
					AdminEvent.Admin = player;
				}
				else
				{
					Trigger.SendChatMessage(player, LangFunc.GetText(LangType.Ru, DataName.OneTime10vehs));
				}
			}
			else
			{
				Trigger.SendChatMessage(player, LangFunc.GetText(LangType.Ru, DataName.VehOnlyMp));
			}
		}
		catch (Exception ex)
		{
			Log.Write("CreateMPVehs Exception: " + ex.ToString());
		}
	}

	[Command("mpskin", "Используйте: /mpskin [ID] [SKIN]")]
	public static void GiveMPSkin(ExtPlayer player, int pid, string pedModel)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "mpskin"))
			{
				return;
			}
			if (UpdateData.GetPlayerDimension(player) == 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantUse0Dim), 3000);
				return;
			}
			ExtPlayer playerByID = Main.GetPlayerByID(pid);
			if (playerByID != null)
			{
				SessionData sessionData = playerByID.GetSessionData();
				if (sessionData == null)
				{
					return;
				}
				if (GetPlayerUuid(playerByID) > 0 && AdminEvent.EventMembers.ContainsKey(GetPlayerUuid(playerByID)))
				{
					AdminEvent.Admin = player;
					Trigger.SendToAdmins(1, LangFunc.GetText(LangType.Ru, DataName.AdminMpChangedSkin, ChatColors.AMP, AdminEvent.Name, player.Name, playerByID.Name, pedModel), 0);
					if (pedModel.Equals("-1"))
					{
						if (sessionData.AdminSkin)
						{
							sessionData.AdminSkin = false;
							playerByID.SetDefaultSkin();
							Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VisualPlayerReturned), 3000);
						}
						else
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VisualPlayerNotChanged), 3000);
						}
						return;
					}
					PedHash pedHash = NAPI.Util.PedNameToModel(pedModel);
					if (pedHash != 0)
					{
						sessionData.AdminSkin = true;
						playerByID.SetSkin(pedHash);
					}
					else
					{
						sessionData.AdminSkin = true;
						playerByID.SetSkin(NAPI.Util.GetHashKey(pedModel));
					}
				}
				else
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerIdFoundButNotMp), 3000);
				}
			}
			else
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindPlayerWithId), 3000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("GiveMPSkin Exception: " + ex.ToString());
		}
	}

	[Command("mpskins", "Используйте: /mpskins [SKIN] [RADIUS]", GreedyArg = true)]
	public static void GiveMPSkins(ExtPlayer player, string args)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "mpskins"))
			{
				return;
			}
			string[] array = CommandArgs.Split(args);
			if (array.Length < 2 || !CommandArgs.TryParseInt(array[^1], out var value))
			{
				CommandArgs.NotifyUsage(player, "Используйте: /mpskins [SKIN] [RADIUS]");
				return;
			}
			string text = string.Join(" ", array, 0, array.Length - 1);
			if (UpdateData.GetPlayerDimension(player) == 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantUse0Dim), 3000);
				return;
			}
			AdminEvent.Admin = player;
			if (text.Equals("-1"))
			{
				foreach (ExtPlayer item in Main.GetPlayersInRadiusOfPosition(player.Position, value, UpdateData.GetPlayerDimension(player)))
				{
					SessionData sessionData = item.GetSessionData();
					if (sessionData != null && item.Value != player.Value && sessionData.AdminSkin)
					{
						sessionData.AdminSkin = false;
						item.SetDefaultSkin();
					}
				}
			}
			else
			{
				PedHash pedHash = NAPI.Util.PedNameToModel(text);
				foreach (ExtPlayer item2 in Main.GetPlayersInRadiusOfPosition(player.Position, value, UpdateData.GetPlayerDimension(player)))
				{
					SessionData sessionData2 = item2.GetSessionData();
					if (sessionData2 != null && item2.Value != player.Value)
					{
						if (pedHash != 0)
						{
							sessionData2.AdminSkin = true;
							item2.SetSkin(pedHash);
						}
						else
						{
							sessionData2.AdminSkin = true;
							item2.SetSkin(NAPI.Util.GetHashKey(text));
						}
					}
				}
			}
			Trigger.SendToAdmins(1, LangFunc.GetText(LangType.Ru, DataName.AdminMpChangedSkinRadius, ChatColors.AMP, AdminEvent.Name, player.Name, text, value), 0);
		}
		catch (Exception ex)
		{
			Log.Write("GiveMPSkins Exception: " + ex.ToString());
		}
	}

	[Command("mppos")]
	public static void MPAdminPos(ExtPlayer player)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "mppos"))
			{
				return;
			}
			if (UpdateData.GetPlayerDimension(player) == 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantUse0Dim), 3000);
			}
			else if (AdminEvent.EventState == 1)
			{
				AdminEvent.Admin = player;
				foreach (int key in AdminEvent.EventMembers.Keys)
				{
					ExtPlayer playerByUUID = Main.GetPlayerByUUID(key);
					if (!(playerByUUID == null))
					{
						ClientEvents.createMPWaypoint(playerByUUID, player.Value, player.Position.X, player.Position.Y, (int)UpdateData.GetPlayerDimension(player));
					}
				}
				ClientEvents.createMPWaypoint(player, player.Value, player.Position.X, player.Position.Y, (int)UpdateData.GetPlayerDimension(player));
				Trigger.SendToAdmins(1, LangFunc.GetText(LangType.Ru, DataName.PostavilMetkuVsem, ChatColors.AMP, AdminEvent.Name, player.Name), 0);
			}
			else
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MetkuCanPostaviTposleMp), 3000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("MPAdminPos Exception: " + ex.ToString());
		}
	}

	[Command("mpreward", "Используйте: /mpreward [Новый лимит]")]
	public static void SetMPReward(ExtPlayer player, long newreward)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "mpreward"))
			{
				return;
			}
			if (newreward < 0 || newreward > 10000000000L)
			{
				Trigger.SendChatMessage(player, LangFunc.GetText(LangType.Ru, DataName.MpRewardLimit));
				return;
			}
			AdminEvent.RewardLimit = newreward;
			Main.ServerSettings.EventRewardLimit = newreward;
			Main.SaveServerSettings();
			try
			{
				using MySqlCommand mySqlCommand = new MySqlCommand
				{
					CommandText = "UPDATE `eventcfg` SET `RewardLimit`=@val0"
				};
				mySqlCommand.Parameters.AddWithValue("@val0", newreward);
				MySQL.Query(mySqlCommand);
			}
			catch (Exception ex)
			{
				Log.Write("SetMPReward #2 Exception: " + ex.ToString());
			}
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MpReward, newreward), 3000);
		}
		catch (Exception ex2)
		{
			Log.Write("SetMPReward Exception: " + ex2.ToString());
		}
	}

	[Command("mpo", GreedyArg = true)]
	public static void CMD_MPGlobal(ExtPlayer player, string text)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "mpo"))
			{
				return;
			}
			if (AdminEvent.EventState >= 1)
			{
				Trigger.SendChatMessage(player, ChatColors.AMP + "[" + AdminEvent.Name + "] " + player.Name + ": " + text);
				lock (AdminEvent.EventMembers)
				{
					foreach (int key in AdminEvent.EventMembers.Keys)
					{
						ExtPlayer playerByUUID = Main.GetPlayerByUUID(key);
						if (!(playerByUUID == null))
						{
							Trigger.SendChatMessage(playerByUUID, ChatColors.AMP + "[" + AdminEvent.Name + "] " + player.Name + ": " + text);
							SendCoolMsg(playerByUUID, AdminEvent.Name ?? "", player.Name, text ?? "", "", 10000);
						}
					}
					return;
				}
			}
			Trigger.SendChatMessage(player, LangFunc.GetText(LangType.Ru, DataName.MpGlobalrError));
		}
		catch (Exception ex)
		{
			Log.Write("CMD_MPGlobal Exception: " + ex.ToString());
		}
	}

	[Command("mp")]
	public static void TpToMp(ExtPlayer player)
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
			if (characterData.IsBannedMP)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.BlacklistedMp, characterData.BanMPReason), 5000);
			}
			else if (characterData.InsideHouseID == -1 && player.Dimension == 0 && characterData.DemorganTime <= 0 && characterData.ArrestTime <= 0 && !sessionData.CuffedData.Cuffed && !sessionData.DeathData.InDeath && sessionData.SitPos == -1 && sessionData.InTanksLobby == -1)
			{
				if (AdminEvent.EventState == 1)
				{
					if (!IsEventMember(player))
					{
						if (AdminEvent.MembersLimit == 0 || AdminEvent.EventMembers.Count < AdminEvent.MembersLimit)
						{
							AdminEvent.EventMembers.TryAdd(characterData.UUID, new PlayerData
							{
								Position = player.Position,
								Rotation = player.Rotation,
								Health = player.Health,
								Dimension = player.Dimension
							});
							TeleportDetectMonitor.RelocatePlayerWithDimensionAndVoiceReset(player, AdminEvent.Position, AdminEvent.Dimension, instancedFullVoiceAndRadioReset: false);
							Trigger.SendChatMessage(player, LangFunc.GetText(LangType.Ru, DataName.YouTpedMp, AdminEvent.Name));
						}
						else
						{
							Trigger.SendChatMessage(player, LangFunc.GetText(LangType.Ru, DataName.MpListFull));
						}
					}
					else
					{
						Trigger.SendChatMessage(player, LangFunc.GetText(LangType.Ru, DataName.YouAlreadyMped));
					}
				}
				else
				{
					Trigger.SendChatMessage(player, LangFunc.GetText(LangType.Ru, DataName.TpClosed));
				}
			}
			else
			{
				Trigger.SendChatMessage(player, LangFunc.GetText(LangType.Ru, DataName.TpUnavaible));
			}
		}
		catch (Exception ex)
		{
			Log.Write("TpToMp Exception: " + ex.ToString());
		}
	}

	[Command("mpkick", "Используйте: /mpkick [ID игрока] [Причина]", GreedyArg = true)]
	public static void MPKick(ExtPlayer player, int pid, string reason)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "mpkick"))
			{
				return;
			}
			if (AdminEvent.EventState == 1)
			{
				ExtPlayer playerByID = Main.GetPlayerByID(pid);
				if (playerByID != null)
				{
					if (GetPlayerUuid(playerByID) > 0 && AdminEvent.EventMembers.ContainsKey(GetPlayerUuid(playerByID)))
					{
						AdminEvent.Admin = player;
						Trigger.SendToAdmins(1, LangFunc.GetText(LangType.Ru, DataName.AdminKickedMpS, ChatColors.AMP, AdminEvent.Name, player.Name, playerByID.Name, reason), 0);
						lock (AdminEvent.EventMembers)
						{
							foreach (int key in AdminEvent.EventMembers.Keys)
							{
								ExtPlayer playerByUUID = Main.GetPlayerByUUID(key);
								if (!(playerByUUID == null))
								{
									Trigger.SendChatMessage(playerByUUID, LangFunc.GetText(LangType.Ru, DataName.AdminKickedMpS, ChatColors.AMP, AdminEvent.Name, player.Name, playerByID.Name, reason));
								}
							}
						}
						ExitFromMP(playerByID);
					}
					else
					{
						Trigger.SendChatMessage(player, LangFunc.GetText(LangType.Ru, DataName.PlayerIdFoundButNotMp));
					}
				}
				else
				{
					Trigger.SendChatMessage(player, LangFunc.GetText(LangType.Ru, DataName.CantFindPlayerWithId));
				}
			}
			else
			{
				Trigger.SendChatMessage(player, LangFunc.GetText(LangType.Ru, DataName.VignatMozhno));
			}
		}
		catch (Exception ex)
		{
			Log.Write("MPKick Exception: " + ex.ToString());
		}
	}

	[Command("banmp", "Используйте: /banmp [ID игрока] [Причина]", GreedyArg = true)]
	public static void BanMP(ExtPlayer player, int pid, string reason)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "banmp"))
			{
				return;
			}
			ExtPlayer playerByID = Main.GetPlayerByID(pid);
			CharacterData characterData = playerByID.GetCharacterData();
			if (playerByID != null && characterData != null)
			{
				if (characterData.IsBannedMP)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerBlocked), 5000);
					return;
				}
				Trigger.SendPunishment(LangFunc.GetText(LangType.Ru, DataName.AdminBlockedMpS, CommandsAccess.AdminPrefix, player.Name, playerByID.Name, playerByID.Value, reason), playerByID);
				GameLog.Admin(player.GetCharacterData()?.UUID, "banmp(" + reason + ")", playerByID.GetCharacterData()?.UUID);
				characterData.IsBannedMP = true;
				characterData.BanMPReason = reason;
				if (AdminEvent.EventState == 1 && GetPlayerUuid(playerByID) > 0 && AdminEvent.EventMembers.ContainsKey(GetPlayerUuid(playerByID)))
				{
					ExitFromMP(playerByID);
				}
			}
			else
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindPlayerWithId), 5000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("BanMP Exception: " + ex.ToString());
		}
	}

	[Command("unbanmp", "Используйте: /unbanmp [ID игрока]")]
	public static void UnbanMP(ExtPlayer player, int pid)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "unbanmp") || player.GetCharacterData() == null)
			{
				return;
			}
			ExtPlayer playerByID = Main.GetPlayerByID(pid);
			CharacterData characterData = playerByID.GetCharacterData();
			if (playerByID != null && characterData != null)
			{
				if (!characterData.IsBannedMP)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerHasntBlocked), 5000);
					return;
				}
				Trigger.SendToAdmins(1, LangFunc.GetText(LangType.Ru, DataName.AdminUnblockedMp, player.Name, player.Value, playerByID.Name, playerByID.Value), 0);
				Trigger.SendChatMessage(playerByID, LangFunc.GetText(LangType.Ru, DataName.AdminBlockedMp, player.Name));
				characterData.IsBannedMP = false;
				characterData.BanMPReason = "";
			}
			else
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindPlayerWithId), 5000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("UnbanMP Exception: " + ex.ToString());
		}
	}

	[Command("mpleave")]
	public static void MPLeave(ExtPlayer player)
	{
		try
		{
			if (player.IsCharacterData() && AdminEvent.EventState != 0 && IsEventMember(player))
			{
				ExitFromMP(player);
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SucLeaveMp), 5000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("MPLeave Exception: " + ex.ToString());
		}
	}

	[Command("mphp", "Используйте: /mphp [Количество HP]")]
	public static void MPHeal(ExtPlayer player, byte health)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "mphp"))
			{
				return;
			}
			if (AdminEvent.EventState >= 1)
			{
				if (health >= 1 && health <= 100)
				{
					AdminEvent.Admin = player;
					foreach (int key in AdminEvent.EventMembers.Keys)
					{
						ExtPlayer playerByUUID = Main.GetPlayerByUUID(key);
						if (!(playerByUUID == null))
						{
							AnticheatTac.SetPlayerHealth(playerByUUID, health);
						}
					}
					Trigger.SendChatMessage(player, LangFunc.GetText(LangType.Ru, DataName.YouFilledHp, health));
				}
				else
				{
					Trigger.SendChatMessage(player, LangFunc.GetText(LangType.Ru, DataName.HpOneTo100));
				}
			}
			else
			{
				Trigger.SendChatMessage(player, LangFunc.GetText(LangType.Ru, DataName.HpOnlyUnderStart));
			}
		}
		catch (Exception ex)
		{
			Log.Write("MPHeal Exception: " + ex.ToString());
		}
	}

	[Command("mpplayers")]
	public static void MpPlayerList(ExtPlayer player)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "mpplayers"))
			{
				return;
			}
			if (AdminEvent.EventState != 0)
			{
				short num = Convert.ToInt16(AdminEvent.EventMembers.Count);
				if (num > 0)
				{
					if (num <= 15)
					{
						foreach (int key in AdminEvent.EventMembers.Keys)
						{
							ExtPlayer playerByUUID = Main.GetPlayerByUUID(key);
							if (!(playerByUUID == null))
							{
								Trigger.SendChatMessage(player, "ID: " + playerByUUID.Value + " | Имя: " + playerByUUID.Name);
							}
						}
						Trigger.SendChatMessage(player, LangFunc.GetText(LangType.Ru, DataName.PlayersOnMp, num));
					}
					else
					{
						Trigger.SendChatMessage(player, LangFunc.GetText(LangType.Ru, DataName.PlayersOnMp, num));
					}
				}
				else
				{
					Trigger.SendChatMessage(player, LangFunc.GetText(LangType.Ru, DataName.NoMpPlayers));
				}
			}
			else
			{
				Trigger.SendChatMessage(player, LangFunc.GetText(LangType.Ru, DataName.MpNotSozdano));
			}
		}
		catch (Exception ex)
		{
			Log.Write("MpPlayerList Exception: " + ex.ToString());
		}
	}

	public static void Event_PlayerDeath(ExtPlayer player, ExtPlayer? entityKiller, uint weapon)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null && sessionData.AdminSkin)
			{
				sessionData.AdminSkin = false;
				player.SetDefaultSkin();
			}
		}
		catch (Exception ex)
		{
			Log.Write("Event_PlayerDeath Exception: " + ex.ToString());
		}
	}

	private static void AddAdminEventLog()
	{
		ExtPlayer admin = AdminEvent.Admin;
		if (!(admin == null))
		{
			GameLog.EventLogAdd(admin.Name, AdminEvent.Name ?? "", AdminEvent.MembersLimit, MySQL.ConvertTime(AdminEvent.Started));
		}
	}

	private static void UpdateLastAdminEventLog()
	{
		ExtPlayer admin = AdminEvent.Admin;
		ExtPlayer winner = AdminEvent.Winner;
		if (!(admin == null))
		{
			GameLog.EventLogUpdate(admin.Name, AdminEvent.EventMembers.Count, winner?.Name ?? "", AdminEvent.Reward, MySQL.ConvertTime(DateTime.Now), AdminEvent.RewardLimit, AdminEvent.MembersLimit, AdminEvent.Name ?? "");
		}
	}

	public static void CloseAdminEvent(ExtPlayer? winner, long reward, int winnerid2, long reward2, int winnerid3, long reward3)
	{
		try
		{
			StopAdminMpZoneWatch();
			CustomColShape.DeleteColShape(AdminEvent.Zone);
			AdminEvent.Zone = null;
			List<ExtVehicle> list = new List<ExtVehicle>();
			foreach (Vehicle allVehicle in NAPI.Pools.GetAllVehicles())
			{
				ExtVehicle extVehicle = ExtVehicle.FromVehicle(allVehicle);
				if (extVehicle?.VehicleLocalData != null && extVehicle.VehicleLocalData.Access == VehicleAccess.Event)
				{
					list.Add(extVehicle);
				}
			}
			foreach (ExtVehicle item in list)
			{
				VehicleStreaming.DeleteVehicle(item);
			}
			AdminEvent.Winner = winner;
			AdminEvent.Reward = reward;
			AdminEvent.EventState = 0;
			UpdateLastAdminEventLog();
			NAPI.Chat.SendChatMessageToAll(LangFunc.GetText(LangType.Ru, DataName.MpEnded, ChatColors.AMP, AdminEvent.Name));
			if (winner != null && winner != AdminEvent.Admin)
			{
				if (reward != 0L)
				{
					NAPI.Chat.SendChatMessageToAll(LangFunc.GetText(LangType.Ru, DataName.MpWinner1, ChatColors.AMP, winner.Name, Wallet.Format(reward)));
					int uUID = winner.GetUUID();
					long ticks = AdminEvent.Started.Ticks;
					if (uUID > 0)
					{
						EconomyGrants.EnqueueCharacterCredit($"adminevent:win1:{uUID}:t{ticks}", "adminevent", "win", uUID, reward, "admin_mp_win1");
					}
				}
				else
				{
					NAPI.Chat.SendChatMessageToAll(LangFunc.GetText(LangType.Ru, DataName.WinnerMp1, ChatColors.AMP, winner.Name));
				}
				int num = 2;
				if (winnerid2 != -1)
				{
					ExtPlayer playerByID = Main.GetPlayerByID(winnerid2);
					if (playerByID != null && playerByID != AdminEvent.Admin)
					{
						if (reward2 != 0L && reward2 <= AdminEvent.RewardLimit)
						{
							NAPI.Chat.SendChatMessageToAll(LangFunc.GetText(LangType.Ru, DataName.MpWinner, ChatColors.AMP, num, playerByID.Name, Wallet.Format(reward2)));
							int uUID2 = playerByID.GetUUID();
							if (uUID2 > 0)
							{
								EconomyGrants.EnqueueCharacterCredit($"adminevent:win2:{uUID2}:t{AdminEvent.Started.Ticks}", "adminevent", "win", uUID2, reward2, "admin_mp_win2");
							}
						}
						else
						{
							NAPI.Chat.SendChatMessageToAll(LangFunc.GetText(LangType.Ru, DataName.WinnerMp, ChatColors.AMP, num, playerByID.Name));
						}
						num++;
					}
				}
				if (winnerid3 != -1)
				{
					ExtPlayer playerByID2 = Main.GetPlayerByID(winnerid3);
					if (playerByID2 != null && playerByID2 != AdminEvent.Admin)
					{
						if (reward3 != 0L && reward3 <= AdminEvent.RewardLimit)
						{
							NAPI.Chat.SendChatMessageToAll(LangFunc.GetText(LangType.Ru, DataName.MpWinner, ChatColors.AMP, num, playerByID2.Name, Wallet.Format(reward3)));
							int uUID3 = playerByID2.GetUUID();
							if (uUID3 > 0)
							{
								EconomyGrants.EnqueueCharacterCredit($"adminevent:win3:{uUID3}:t{AdminEvent.Started.Ticks}", "adminevent", "win", uUID3, reward3, "admin_mp_win3");
							}
						}
						else
						{
							NAPI.Chat.SendChatMessageToAll(LangFunc.GetText(LangType.Ru, DataName.WinnerMp, ChatColors.AMP, num, playerByID2.Name));
						}
					}
				}
			}
			if (AdminEvent.EventMembers.Count != 0)
			{
				lock (AdminEvent.EventMembers)
				{
					foreach (int key in AdminEvent.EventMembers.Keys)
					{
						ExtPlayer playerByUUID = Main.GetPlayerByUUID(key);
						if (!(playerByUUID == null))
						{
							ExitFromMP(playerByUUID, check: false);
							SendCoolMsg(playerByUUID, "Мероприятие", AdminEvent.Name ?? "", LangFunc.GetText(LangType.Ru, DataName.SpsMp) ?? "", "", 10000);
						}
					}
				}
			}
			AdminEvent = new CustomEvent();
			AdminEvent.RewardLimit = Main.ServerSettings.EventRewardLimit;
		}
		catch (Exception ex)
		{
			Log.Write("CloseAdminEvent Exception: " + ex.ToString());
		}
	}
}
