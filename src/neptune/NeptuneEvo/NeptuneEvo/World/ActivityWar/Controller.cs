using System;
using System.Collections.Generic;
using GTANetworkAPI;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.CustomEvents.Generated.Payloads;
using NeptuneEvo.Handles;
using NeptuneEvo.Organizations;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Organizations.Player;
using NeptuneEvo.World.ActivityWar.Classes;
using NeptuneEvo.World.ActivityWar.Data;
using Redage.SDK;

namespace NeptuneEvo.World.ActivityWar;

public class Controller : Script
{
	private static readonly nLog _log = new nLog("Controller");

	[ServerEvent(Event.ResourceStart)]
	public static void OnStart()
	{
		if (!ServerBootCoordinator.DeferResourceStart("NeptuneEvo.World.ActivityWar.Controller.OnStart", () =>
		{
			OnStart();
		}))
		{
			Manager.Initialize();
		}
	}

	[CustomEvent("server.activityWar.open")]
	public static void OpenMenu(ExtPlayer player)
	{
		try
		{
			if (player.GetCharacterData() == null)
			{
				return;
			}
			OrganizationData organizationData = player.GetOrganizationData();
			if (organizationData == null || organizationData.Id == -1)
			{
				return;
			}
			List<ClientactivityWarOpenA2Item> list = new List<ClientactivityWarOpenA2Item>();
			int num = 0;
			if (Manager.Activities != null)
			{
				foreach (KeyValuePair<int, ActivityPoint> activity in Manager.Activities)
				{
					if (activity.Value != null)
					{
						OrganizationData organizationData2 = NeptuneEvo.Organizations.Manager.GetOrganizationData(activity.Value.Owner);
						bool flag = organizationData.Id == activity.Value.Owner;
						ClientactivityWarOpenA2Item item = new ClientactivityWarOpenA2Item
						{
							ID = activity.Key,
							Name = activity.Value.Name,
							Owner = (organizationData2?.Name ?? ""),
							IsMy = flag,
							Date = activity.Value.LastCapture.ToString("HH:mm, dd:MM"),
							TimeLastCaptured = $"{Convert.ToInt32((DateTime.Now - activity.Value.LastCapture).TotalMinutes)} минут",
							PlayersInZone = (activity.Value.GetPlayers(organizationData.Id)?.Count ?? 0)
						};
						if (flag)
						{
							num++;
						}
						list.Add(item);
					}
				}
			}
			if (player.Exists)
			{
				ClientEvents.client_activityWar_open(player, Config.PRICE_FOR_ANY_ACTIVIY, num, EventJson.Of(list));
			}
		}
		catch (Exception ex)
		{
			_log.Write("OpenMenu: " + ex.ToString());
		}
	}

	[CustomEvent("server.activityWar.shootEvent")]
	public static void OnShootEvent(ExtPlayer player, int targetId)
	{
		if (!InboundArgs.server_activityWar_shootEventArgs.TryParse(new object[1] { targetId }, out var dto, out var _))
		{
			return;
		}
		targetId = dto.A0;
		try
		{
			if (targetId < 0 || targetId > 1000)
			{
				return;
			}
			ExtPlayer playerByID = Main.GetPlayerByID(targetId);
			if (!(playerByID == null) && playerByID.Exists && playerByID.HasData("AW_DATA_ACTIVE"))
			{
				ActivityPoint data;
				try
				{
					data = playerByID.GetData<ActivityPoint>("AW_DATA_ACTIVE");
				}
				catch
				{
					return;
				}
				data?.StopCapture(playerByID);
			}
		}
		catch (Exception ex)
		{
			_log.Write("OnShootEvent: " + ex.ToString());
		}
	}

	[ServerEvent(Event.PlayerDeath)]
	public static void OnDeath(ExtPlayer player, ExtPlayer entityKiller, uint weapon)
	{
		try
		{
			if (player.HasData("AW_DATA_ACTIVE"))
			{
				ActivityPoint data;
				try
				{
					data = player.GetData<ActivityPoint>("AW_DATA_ACTIVE");
				}
				catch
				{
					return;
				}
				data?.StopCapture(player);
			}
		}
		catch (Exception ex)
		{
			_log.Write("OnDeath: " + ex.ToString());
		}
	}

	public static void OnPlayerDisconnected(ExtPlayer player)
	{
		try
		{
			if (player == null)
			{
				return;
			}
			if (Manager.Activities != null)
			{
				foreach (ActivityPoint value in Manager.Activities.Values)
				{
					if (value?.Players != null)
					{
						value.Players.RemoveAll((ExtPlayer p) => p == null || p == player);
					}
				}
			}
			try
			{
				player.ResetData("AW_DATA");
			}
			catch
			{
			}
			if (player.HasData("AW_DATA_ACTIVE"))
			{
				ActivityPoint data;
				try
				{
					data = player.GetData<ActivityPoint>("AW_DATA_ACTIVE");
				}
				catch
				{
					return;
				}
				data?.StopCapture(player);
			}
		}
		catch (Exception ex)
		{
			_log.Write("OnPlayerDisconnected: " + ex.ToString());
		}
	}

	[Command("createactivitywar", GreedyArg = true)]
	public static void CMD_CreateActivityPoint(ExtPlayer player, string name)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || characterData.AdminLVL < 8)
			{
				return;
			}
			if (string.IsNullOrWhiteSpace(name))
			{
				player.SendChatMessage("Название активности не может быть пустым!");
				return;
			}
			name = name.Trim();
			if (name.Length > 50)
			{
				player.SendChatMessage("Название активности слишком длинное!");
				return;
			}
			Manager.CreateActivityPoint(new ActivityPoint
			{
				Name = name,
				Owner = -1,
				Radius = 60,
				Heading = Convert.ToInt32(player.Rotation.Z),
				Point = player.Position,
				LastCapture = DateTime.Now
			});
			player.SendChatMessage("Активность " + name + " успешно создана!");
		}
		catch (Exception ex)
		{
			_log.Write("CMD_CreateActivityPoint: " + ex.ToString());
		}
	}
}
