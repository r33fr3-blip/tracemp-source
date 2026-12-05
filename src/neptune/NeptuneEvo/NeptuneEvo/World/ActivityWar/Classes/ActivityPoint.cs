using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GTANetworkAPI;
using MySqlConnector;
using NeptuneEvo.BattlePass;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Organizations;
using NeptuneEvo.Organizations.Freeze;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Organizations.Player;
using NeptuneEvo.World.ActivityWar.Data;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.World.ActivityWar.Classes;

public class ActivityPoint
{
	private static readonly nLog Log = new nLog("ActivityPoint");

	[JsonIgnore]
	private ColShape? ColShape;

	[JsonIgnore]
	private ExtColShape? PedColShape;

	[JsonIgnore]
	private TextLabel? TextLabel;

	[JsonIgnore]
	private Blip? Blip;

	[JsonIgnore]
	private Ped? Ped;

	public int Owner { get; set; } = -1;

	public int Captured { get; set; } = -1;

	public Vector3? Point { get; set; }

	public string? Name { get; set; }

	public int Radius { get; set; }

	public int Heading { get; set; }

	public string? Timer { get; set; }

	public DateTime LastCapture { get; set; }

	public DateTime StartCapture { get; set; }

	public DateTime Cooldown { get; set; } = DateTime.MinValue;

	public List<ExtPlayer> Players { get; set; } = new List<ExtPlayer>();

	private int GetActivityId()
	{
		KeyValuePair<int, ActivityPoint> keyValuePair = Manager.Activities.FirstOrDefault((KeyValuePair<int, ActivityPoint> x) => x.Value == this);
		if (keyValuePair.Key == 0 && !Manager.Activities.ContainsKey(0))
		{
			return 0;
		}
		return keyValuePair.Key;
	}

	public void InteractionNpc(ExtPlayer player)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || !characterData.IsAlive)
			{
				return;
			}
			OrganizationData organizationMemberData = player.GetOrganizationData();
			if (organizationMemberData == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не член какой-то семьи...", 3000);
				return;
			}
			OrganizationData organizationData = NeptuneEvo.Organizations.Manager.GetOrganizationData(organizationMemberData.Id);
			if (organizationData != null && organizationData.IsFrozen())
			{
				NeptuneEvo.Organizations.Freeze.Repository.OrganizationFreezeData freezeData = NeptuneEvo.Organizations.Freeze.Repository.GetFreezeData(organizationMemberData.Id);
				string msg = "Ваша семья заморожена и не может участвовать в захвате точек";
				if (freezeData != null)
				{
					msg = $"Ваша семья заморожена до {freezeData.EndDate:dd.MM.yyyy-HH:mm}. Причина: {freezeData.Reason}. Не можете участвовать в захвате точек";
				}
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, msg, 8000);
				return;
			}
			if (organizationMemberData.Id == Owner)
			{
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Територия и так ваша!", 3000);
				return;
			}
			if (Captured != -1)
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Какая-то семья уже захватывает точку", 3000);
				return;
			}
			if (Cooldown > DateTime.Now)
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Недавно пытались захватить точку, подождите некоторое время!", 3000);
				return;
			}
			if (GetPlayers(organizationMemberData.Id).Count < Config.MINIMAL_PLAYERS_FROM_ORGANIZATION_TO_START)
			{
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, $"Для захвата точки необходимо минимум {Config.MINIMAL_PLAYERS_FROM_ORGANIZATION_TO_START} человека из вашей семьи", 3000);
				return;
			}
			if (Owner == -1)
			{
				Owner = organizationMemberData.Id;
				NeptuneEvo.Organizations.Manager.SendMessageToAllPlayers(Owner, "~b~[СЕМЬЯ] Ваша семья захватила точку " + Name);
				NeptuneEvo.Organizations.Manager.SendMessageToAllPlayers(Owner, "Ваша семья захватила точку " + Name + ". Ура!", isNotify: true);
				LastCapture = DateTime.Now;
				Save();
				NeptuneEvo.BattlePass.Repository.UpdateReward(player, 157);
				GetActivityId();
				NeptuneEvo.Organizations.Manager.GetOrganizationData(organizationMemberData.Id);
				return;
			}
			OrganizationData organizationData2 = NeptuneEvo.Organizations.Manager.GetOrganizationData(Owner);
			if (organizationData2 == null)
			{
				Owner = -1;
				InteractionNpc(player);
				return;
			}
			if (organizationData2.IsFrozen())
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Семья, владеющая этой точкой, заморожена", 5000);
				return;
			}
			if (Manager.GetActiveCaptureCount(organizationMemberData.Id) >= Config.MAX_SIMULTANEOUS_CAPTURES)
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, $"Семья уже захватывает максимум точек одновременно ({Config.MAX_SIMULTANEOUS_CAPTURES})", 3000);
				return;
			}
			Captured = organizationMemberData.Id;
			NeptuneEvo.Organizations.Manager.SendMessageToAllPlayers(Owner, "~b~[СЕМЬЯ] Вашу точку " + Name + " решили захватить " + organizationMemberData.Name + ". Дайте им пизды!");
			NeptuneEvo.Organizations.Manager.SendMessageToAllPlayers(Owner, "Вашу точку " + Name + " решили захватить " + organizationMemberData.Name, isNotify: true);
			NeptuneEvo.Organizations.Manager.SendMessageToAllPlayers(Captured, "~b~[СЕМЬЯ] Ваша семья напала на " + organizationData2.Name + " точка: " + Name);
			player.SetData("AW_DATA_ACTIVE", this);
			Trigger.SetSharedData(player, "IS_PLAYER_AW_CAPTURED", true);
			ClientEvents.client_activityWar_setCaptured(player, true);
			StartCapture = DateTime.Now;
			GetActivityId();
			NeptuneEvo.Organizations.Manager.GetOrganizationData(organizationMemberData.Id);
			foreach (ExtPlayer item in NeptuneEvo.Organizations.Manager.GetMembersInOrganization(Owner))
			{
				Manager.UpdateTime(item);
			}
			foreach (ExtPlayer item2 in NeptuneEvo.Organizations.Manager.GetMembersInOrganization(Captured))
			{
				Manager.UpdateTime(item2);
			}
			int capturedOrgId = Captured;
			int oldOwnerId = Owner;
			OrganizationData attackerOrgForLog = NeptuneEvo.Organizations.Manager.GetOrganizationData(organizationMemberData.Id);
			OrganizationData defenderOrgForLog = organizationData2;
			int playerUuidForLog = characterData.UUID;
			string playerNameForLog = characterData.FirstName + " " + characterData.LastName;
			int timerPlayerId = player.Value;
			int timerGeneration = player.SessionData?.SessionGeneration ?? 0;
			Timer = Timers.StartOnce(Config.TIME_TO_WAR * 1000, () =>
			{
				try
				{
					StopTimer();
					if (Trigger.TryGetPlayerGeneration(timerPlayerId, timerGeneration, out ExtPlayer player2))
					{
						player2.ResetData("AW_DATA_ACTIVE");
						Trigger.SetSharedData(player2, "IS_PLAYER_AW_CAPTURED", false);
						ClientEvents.client_activityWar_setCaptured(player2, false);
						NeptuneEvo.Organizations.Manager.SendMessageToAllPlayers(Owner, "~b~[СЕМЬЯ] Ваша семья не смогла отстоять точку: " + Name);
						NeptuneEvo.Organizations.Manager.SendMessageToAllPlayers(Owner, "Ваша семья не смогла отстоять точку: " + Name, isNotify: true);
						NeptuneEvo.Organizations.Manager.SendMessageToAllPlayers(Captured, "~b~[СЕМЬЯ] Ваша семья захватила точку: " + Name);
						NeptuneEvo.Organizations.Manager.SendMessageToAllPlayers(Captured, "Ваша семья захватила точку: " + Name, isNotify: true);
						Owner = organizationMemberData.Id;
						Captured = -1;
						LastCapture = DateTime.Now;
						GetActivityId();
						ClientEvents.client_activityWar_stopForAll(Manager.Activities.FirstOrDefault((KeyValuePair<int, ActivityPoint> x) => x.Value == this).Key);
						Save();
						foreach (ExtPlayer item3 in NeptuneEvo.Organizations.Manager.GetMembersInOrganization(capturedOrgId))
						{
							if (item3 != null && item3.IsCharacterData())
							{
								NeptuneEvo.BattlePass.Repository.UpdateReward(item3, 157);
							}
						}
						_ = capturedOrgId;
						_ = oldOwnerId;
						_ = attackerOrgForLog;
						_ = defenderOrgForLog;
						_ = playerUuidForLog;
						_ = playerNameForLog;
					}
				}
				catch (Exception ex2)
				{
					Log.Write("StartWar.Task: " + ex2.ToString());
				}
			}, isnapitask: true, "InteractionNpc", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\World\\ActivityWar\\Classes\\ActivityPoint.cs", 359);
		}
		catch (Exception ex)
		{
			Log.Write("StartWar: " + ex.ToString());
		}
	}

	public void Save()
	{
		int owner = Owner;
		DateTime lastCapture = LastCapture;
		int id = Manager.Activities.FirstOrDefault((KeyValuePair<int, ActivityPoint> x) => x.Value == this).Key;
		if (Trigger.IsOnMainThread)
		{
			Trigger.SetDefaultTask((CancellationToken ct) =>
			{
				using (MySqlCommand mySqlCommand2 = new MySqlCommand())
				{
					mySqlCommand2.CommandText = "UPDATE `family_activities` SET `owner` = @owner, `lastcapture` = @lastCapture WHERE `id` = @id";
					mySqlCommand2.Parameters.AddWithValue("@owner", owner);
					mySqlCommand2.Parameters.AddWithValue("@lastCapture", lastCapture);
					mySqlCommand2.Parameters.AddWithValue("@id", id);
					MySQL.Query(mySqlCommand2);
				}
				return Task.CompletedTask;
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Save", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\World\\ActivityWar\\Classes\\ActivityPoint.cs", 453);
			return;
		}
		using MySqlCommand mySqlCommand = new MySqlCommand();
		mySqlCommand.CommandText = "UPDATE `family_activities` SET `owner` = @owner, `lastcapture` = @lastCapture WHERE `id` = @id";
		mySqlCommand.Parameters.AddWithValue("@owner", owner);
		mySqlCommand.Parameters.AddWithValue("@lastCapture", lastCapture);
		mySqlCommand.Parameters.AddWithValue("@id", id);
		MySQL.Query(mySqlCommand);
	}

	private void StopTimer()
	{
		if (!string.IsNullOrEmpty(Timer))
		{
			Timers.Stop(Timer);
			Timer = string.Empty;
		}
	}

	public void StopCapture(ExtPlayer? player = null)
	{
		try
		{
			StopTimer();
			if (player != null && Main.SafeEntityExists(player))
			{
				player.ResetData("AW_DATA_ACTIVE");
				Trigger.SetSharedData(player, "IS_PLAYER_AW_CAPTURED", false);
				ClientEvents.client_activityWar_setCaptured(player, false);
			}
			if (Captured == -1)
			{
				return;
			}
			int captured = Captured;
			int owner = Owner;
			int activityId = GetActivityId();
			OrganizationData organizationData = NeptuneEvo.Organizations.Manager.GetOrganizationData(captured);
			OrganizationData organizationData2 = NeptuneEvo.Organizations.Manager.GetOrganizationData(owner);
			int num = 0;
			string text = "";
			if (player != null && player.Exists)
			{
				CharacterData characterData = player.GetCharacterData();
				if (characterData != null)
				{
					num = characterData.UUID;
					text = characterData.FirstName + " " + characterData.LastName;
				}
			}
			NeptuneEvo.Organizations.Manager.SendMessageToAllPlayers(Owner, "~b~[СЕМЬЯ] Ваша семья отстояла точку " + Name);
			NeptuneEvo.Organizations.Manager.SendMessageToAllPlayers(Owner, "Ваша семья отстояла точку " + Name + ". Ура!", isNotify: true);
			NeptuneEvo.Organizations.Manager.SendMessageToAllPlayers(Captured, "~b~[СЕМЬЯ] Ваша семья не смогла захватить точку " + Name);
			NeptuneEvo.Organizations.Manager.SendMessageToAllPlayers(Captured, "Ваша семья проиграла в захвате точки " + Name, isNotify: true);
			Captured = -1;
			LastCapture = DateTime.Now;
			Cooldown = DateTime.Now.AddSeconds(10.0);
			ClientEvents.client_activityWar_stopForAll(Manager.Activities.FirstOrDefault((KeyValuePair<int, ActivityPoint> x) => x.Value == this).Key);
		}
		catch (Exception ex)
		{
			Log.Write("StopCapture: " + ex.ToString());
		}
	}

	public List<ExtPlayer> GetPlayers(int organizationId)
	{
		return Players.Where((ExtPlayer x) =>
		{
			if (x.IsOrganizationMemberData())
			{
				OrganizationData? organizationData = x.GetOrganizationData();
				if (organizationData == null)
				{
					return false;
				}
				return organizationData.Id == organizationId;
			}
			return false;
		}).ToList();
	}

	public void GTAElements()
	{
		Blip = NAPI.Blip.CreateBlip(642, Point, 1f, 4, "Корпорация: " + Name, byte.MaxValue, 0f, shortRange: true, 0, 0u);
		Ped = NAPI.Ped.CreatePed(NAPI.Util.GetHashKey("cs_barry"), Point, Heading, dynamic: false, invincible: true, frozen: true, controlLocked: true, 0u);
		TextLabel = NAPI.TextLabel.CreateTextLabel("Корпорация: \n~y~" + Name, Point + new Vector3(0.0, 0.0, 0.5), 10f, 1f, 0, new Color(255, 255, 255), entitySeethrough: false, 0u);
		PedColShape = CustomColShape.CreateCylinderColShape(Point, 2f, 2f, 0u, ColShapeEnums.OrganizationActivityWar);
		ColShape = NAPI.ColShape.CreateSphereColShape(Point, Radius, 0u);
		ColShape.OnEntityEnterColShape += (ColShape s, Player e) =>
		{
			try
			{
				if (e is ExtPlayer extPlayer)
				{
					extPlayer.SetData("AW_DATA", this);
					OrganizationData organizationData = extPlayer.GetOrganizationData();
					if (organizationData != null)
					{
						if (!Players.Contains(extPlayer))
						{
							Players.Add(extPlayer);
						}
						if (Owner == -1)
						{
							OrganizationData organizationData2 = NeptuneEvo.Organizations.Manager.GetOrganizationData(Owner);
							if (organizationData2 == null)
							{
								Notify.Send(extPlayer, NotifyType.Info, NotifyPosition.BottomCenter, "Вы попали на свободную територию " + Name + "!", 3000);
							}
							else if (Owner != organizationData.Id)
							{
								Notify.Send(extPlayer, NotifyType.Info, NotifyPosition.BottomCenter, "Вы попали на територию семьи " + organizationData2.Name + "!", 3000);
							}
							else
							{
								Notify.Send(extPlayer, NotifyType.Info, NotifyPosition.BottomCenter, "Вы попали на територию своей семьи, добро пожаловать!", 3000);
							}
						}
					}
				}
			}
			catch (Exception ex)
			{
				Log.Write("OnEntityEnterColShape: " + ex.ToString());
			}
		};
		ColShape.OnEntityExitColShape += (ColShape s, Player e) =>
		{
			try
			{
				if (e is ExtPlayer extPlayer)
				{
					extPlayer.ResetData("AW_DATA");
					if (Players.Contains(extPlayer))
					{
						Players.Remove(extPlayer);
					}
				}
			}
			catch (Exception ex)
			{
				Log.Write("OnEntityExitColShape: " + ex.ToString());
			}
		};
	}
}
