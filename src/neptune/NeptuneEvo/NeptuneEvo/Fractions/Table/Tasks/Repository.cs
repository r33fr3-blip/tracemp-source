using System;
using System.Collections.Generic;
using System.Linq;
using GTANetworkAPI;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.CustomEvents.Generated.Payloads;
using NeptuneEvo.Debugs;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Fractions.Table.Tasks.Models;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Table;
using NeptuneEvo.Table.Tasks;
using NeptuneEvo.Table.Tasks.Models;
using NeptuneEvo.Table.Tasks.Patrolling;
using NeptuneEvo.Table.Tasks.Patrolling.Models;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Fractions.Table.Tasks;

public class Repository
{
	private static List<MissionDelay> MissionsDelay = new List<MissionDelay>();

	public static void TasksMyLoad(ExtPlayer player)
	{
		try
		{
			if (player.GetFractionId() == 0)
			{
				return;
			}
			TableTaskPlayerData[] fractionTasksData = player.FractionTasksData;
			if (fractionTasksData == null)
			{
				return;
			}
			List<ClientTableTaskPayload> list = new List<ClientTableTaskPayload>();
			TableTaskPlayerData[] array = fractionTasksData;
			foreach (TableTaskPlayerData tableTaskPlayerData in array)
			{
				if (tableTaskPlayerData != null && NeptuneEvo.Table.Tasks.Repository.TasksList.ContainsKey(tableTaskPlayerData.Id))
				{
					NeptuneEvo.Table.Tasks.Models.TableTaskData tableTaskData = NeptuneEvo.Table.Tasks.Repository.TasksList[tableTaskPlayerData.Id];
					list.Add(new ClientTableTaskPayload
					{
						name = tableTaskData.Name,
						desc = tableTaskData.Desc,
						count = tableTaskPlayerData.Count,
						maxCount = tableTaskData.MaxCount,
						success = tableTaskPlayerData.Success,
						exp = tableTaskData.PersonExp,
						awards = NeptuneEvo.Table.Repository.GetAwards(tableTaskData.Awards),
						time = NeptuneEvo.Table.Tasks.Repository.GetTime(1) - NeptuneEvo.Table.Tasks.Repository.GetTime(0, isRealTime: true)
					});
				}
			}
			ClientEvents.client_frac_main_tasks(player, JsonConvert.SerializeObject(list));
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	public static void TasksLoad(ExtPlayer player)
	{
		try
		{
			FractionMemberData fractionMemberData = player.GetFractionMemberData();
			if (fractionMemberData == null)
			{
				return;
			}
			FractionData fractionData = Manager.GetFractionData(fractionMemberData.Id);
			if (fractionData == null)
			{
				return;
			}
			TableTaskPlayerData[] tasksData = fractionMemberData.TasksData;
			if (tasksData == null)
			{
				return;
			}
			List<ClientTableTaskPayload> list = new List<ClientTableTaskPayload>();
			TableTaskPlayerData[] array = tasksData;
			foreach (TableTaskPlayerData taskData in array)
			{
				if (taskData != null && NeptuneEvo.Table.Tasks.Repository.TasksList.ContainsKey(taskData.Id))
				{
					TableTaskPlayerData tableTaskPlayerData = fractionData.TasksData.FirstOrDefault((TableTaskPlayerData t) => t != null && t.Id == taskData.Id);
					if (tableTaskPlayerData != null)
					{
						NeptuneEvo.Table.Tasks.Models.TableTaskData tableTaskData = NeptuneEvo.Table.Tasks.Repository.TasksList[taskData.Id];
						list.Add(new ClientTableTaskPayload
						{
							name = tableTaskData.Name,
							desc = tableTaskData.Desc,
							count = taskData.Count,
							maxCount = tableTaskData.MaxCount * NeptuneEvo.Table.Tasks.Repository.MaxCountPlayerSuccess,
							success = tableTaskPlayerData.Success,
							exp = tableTaskData.OrgExp,
							awards = NeptuneEvo.Table.Repository.GetAwards(tableTaskData.Awards),
							time = NeptuneEvo.Table.Tasks.Repository.GetTime(1) - NeptuneEvo.Table.Tasks.Repository.GetTime(0, isRealTime: true)
						});
					}
				}
			}
			ClientEvents.client_frac_main_tasks(player, JsonConvert.SerializeObject(list));
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	public static void MissionsLoad(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			NeptuneEvo.Players.Models.TableTaskData tableTaskData = sessionData.TableTaskData;
			FractionMemberData fractionMemberData = player.GetFractionMemberData();
			if (fractionMemberData == null)
			{
				return;
			}
			FractionData fractionData = Manager.GetFractionData(fractionMemberData.Id);
			if (fractionData != null)
			{
				PatrollingData patrollingData = NeptuneEvo.Table.Tasks.Patrolling.Repository.Patrollings[tableTaskData.PatrollingIndex];
				List<ClientTableMissionPayload> list = new List<ClientTableMissionPayload>();
				if (NeptuneEvo.Table.Tasks.Patrolling.Repository.IsFractionPatrolling((NeptuneEvo.Fractions.Models.Fractions)fractionData.Id, isAir: false))
				{
					list.Add(new ClientTableMissionPayload
					{
						id = 0,
						bonus = NeptuneEvo.Table.Tasks.Patrolling.Repository.Payment,
						isShow = true,
						gps = ((tableTaskData.IsPatrolling && !patrollingData.IsAir) ? patrollingData.Position : null),
						isTake = !tableTaskData.IsPatrolling
					});
				}
				else
				{
					list.Add(new ClientTableMissionPayload
					{
						id = 0,
						bonus = NeptuneEvo.Table.Tasks.Patrolling.Repository.Payment,
						isShow = false,
						gps = false,
						isTake = false
					});
				}
				if (NeptuneEvo.Table.Tasks.Patrolling.Repository.IsFractionPatrolling((NeptuneEvo.Fractions.Models.Fractions)fractionData.Id, isAir: true))
				{
					list.Add(new ClientTableMissionPayload
					{
						id = 1,
						bonus = NeptuneEvo.Table.Tasks.Patrolling.Repository.Payment,
						isShow = true,
						gps = ((tableTaskData.IsPatrolling && patrollingData.IsAir) ? patrollingData.Position : null),
						isTake = !tableTaskData.IsPatrolling
					});
				}
				else
				{
					list.Add(new ClientTableMissionPayload
					{
						id = 1,
						bonus = NeptuneEvo.Table.Tasks.Patrolling.Repository.Payment,
						isShow = false,
						gps = false,
						isTake = false
					});
				}
				if (Manager.FractionTypes[fractionData.Id] == FractionsType.Mafia && CarDelivery.MafiaStartDelivery.ContainsKey(fractionData.Id))
				{
					list.Add(new ClientTableMissionPayload
					{
						id = 2,
						bonus = Convert.ToInt32(EconomyConfig.GangCarDelivery / 2),
						isShow = true,
						gps = CarDelivery.MafiaStartDelivery[fractionData.Id],
						isTake = false
					});
				}
				else
				{
					list.Add(new ClientTableMissionPayload
					{
						id = 2,
						bonus = Convert.ToInt32(EconomyConfig.GangCarDelivery / 2),
						isShow = false,
						gps = false,
						isTake = false
					});
				}
				if (fractionData.Id == 8)
				{
					list.Add(new ClientTableMissionPayload
					{
						id = 3,
						bonus = 0,
						isShow = true,
						gps = new Vector3(3595.796, 3661.733, 32.75175),
						isTake = false
					});
				}
				else
				{
					list.Add(new ClientTableMissionPayload
					{
						id = 3,
						bonus = 0,
						isShow = false,
						gps = false,
						isTake = false
					});
				}
				if (fractionData.Id == 14)
				{
					list.Add(new ClientTableMissionPayload
					{
						id = 4,
						bonus = 0,
						isShow = true,
						gps = Army.ArmyCheckpoints[2],
						isTake = false
					});
				}
				else
				{
					list.Add(new ClientTableMissionPayload
					{
						id = 4,
						bonus = 0,
						isShow = false,
						gps = false,
						isTake = false
					});
				}
				list.Add(new ClientTableMissionPayload
				{
					id = 5,
					bonus = 0,
					isShow = true,
					gps = new Vector3(-550.6449, -216.2233, 37.649826),
					isTake = false
				});
				ClientEvents.client_frac_main_missions(player, JsonConvert.SerializeObject(list));
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	public static void MissionUse(ExtPlayer player, int index)
	{
		try
		{
			MissionDelay missionDelay = MissionsDelay.FirstOrDefault((MissionDelay m) => m.Id == index && m.UuId == player.GetUUID());
			if (missionDelay != null && missionDelay.Date > DateTime.Now)
			{
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Вы взяли задание, метка уже стоит на карте.", 7000);
				return;
			}
			bool flag = false;
			switch (index)
			{
			case 0:
				flag = NeptuneEvo.Table.Tasks.Patrolling.Repository.CreatePatrolling(player, isAir: false);
				break;
			case 1:
				flag = NeptuneEvo.Table.Tasks.Patrolling.Repository.CreatePatrolling(player, isAir: true);
				break;
			}
			if (flag)
			{
				MissionsLoad(player);
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	public static void MissionAdd(ExtPlayer player, int index)
	{
		try
		{
			if (MissionsDelay.FirstOrDefault((MissionDelay m) => m.Id == index && m.UuId == player.GetUUID()) == null)
			{
				MissionsDelay.Add(new MissionDelay
				{
					Id = index,
					UuId = player.GetUUID(),
					Date = DateTime.Now.AddHours(3.0)
				});
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}
}
