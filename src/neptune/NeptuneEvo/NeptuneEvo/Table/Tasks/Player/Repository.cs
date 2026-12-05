using System;
using System.Collections.Generic;
using System.Linq;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Debugs;
using NeptuneEvo.Fractions;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Handles;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Organizations.Player;
using NeptuneEvo.Table.Tasks.Models;

namespace NeptuneEvo.Table.Tasks.Player;

public static class Repository
{
	public static void InitTableFraction(this ExtPlayer player, string? fractionMyTasksData, bool isMyUpdate = false, bool isUpdate = false)
	{
		try
		{
			if (player == null)
			{
				return;
			}
			FractionMemberData fractionMemberData = player.GetFractionMemberData();
			if (fractionMemberData == null)
			{
				return;
			}
			FractionData fractionData = Manager.GetFractionData(fractionMemberData.Id);
			if (fractionData != null)
			{
				NeptuneEvo.Fractions.Models.Fractions id = (NeptuneEvo.Fractions.Models.Fractions)fractionData.Id;
				if (NeptuneEvo.Table.Tasks.Repository.FractionTaskIds.ContainsKey(id))
				{
					List<TableTaskId> taskIds = NeptuneEvo.Table.Tasks.Repository.FractionTaskIds[id].ToList();
					fractionMemberData.TasksData = NeptuneEvo.Table.Tasks.Repository.GetData(fractionMemberData.TasksData, fractionData.TasksData, isUpdate);
					player.FractionTasksData = NeptuneEvo.Table.Tasks.Repository.GetData(fractionMyTasksData, taskIds, isMyUpdate);
				}
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	public static void AddTableScore(this ExtPlayer player, TableTaskId tableTaskId)
	{
		try
		{
			if (!(player == null) && NeptuneEvo.Table.Tasks.Repository.TasksList.ContainsKey(tableTaskId))
			{
				TableTaskData task = NeptuneEvo.Table.Tasks.Repository.TasksList[tableTaskId];
				player.AddOrganizationScore(tableTaskId, task);
				player.AddFractionScore(tableTaskId, task);
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	private static void AddOrganizationScore(this ExtPlayer player, TableTaskId tableTaskId, TableTaskData task)
	{
		try
		{
			if (player == null)
			{
				return;
			}
			OrganizationMemberData organizationMemberData = player.GetOrganizationMemberData();
			if (organizationMemberData == null)
			{
				return;
			}
			if (player.OrganizationTasksData != null)
			{
				TableTaskPlayerData tableTaskPlayerData = player.OrganizationTasksData.FirstOrDefault((TableTaskPlayerData t) => t.Id == tableTaskId);
				if (tableTaskPlayerData != null && !tableTaskPlayerData.Success)
				{
					tableTaskPlayerData.Count++;
					if (tableTaskPlayerData.Count >= task.MaxCount)
					{
						tableTaskPlayerData.Count = task.MaxCount;
						tableTaskPlayerData.Success = true;
						ClientEvents.client_battlepass_missionComplite(player, "Фракционное задание выполнено", task.Name ?? "");
						foreach (TableTaskAwards award in task.Awards)
						{
							NeptuneEvo.Table.Tasks.Repository.GiveBonus(player, award, isMessage: true, tableTaskId);
						}
					}
				}
			}
			if (organizationMemberData.TasksData == null)
			{
				return;
			}
			TableTaskPlayerData tableTaskPlayerData2 = organizationMemberData.TasksData.FirstOrDefault((TableTaskPlayerData t) => t.Id == tableTaskId);
			if (tableTaskPlayerData2 != null && !tableTaskPlayerData2.Success)
			{
				tableTaskPlayerData2.Count++;
				if (tableTaskPlayerData2.Count >= task.MaxCount)
				{
					tableTaskPlayerData2.Count = task.MaxCount;
					tableTaskPlayerData2.Success = true;
				}
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	private static void AddFractionScore(this ExtPlayer player, TableTaskId tableTaskId, TableTaskData task)
	{
		try
		{
			if (player == null)
			{
				return;
			}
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
			if (player.FractionTasksData != null)
			{
				TableTaskPlayerData tableTaskPlayerData = player.FractionTasksData.FirstOrDefault((TableTaskPlayerData t) => t != null && t.Id == tableTaskId);
				if (tableTaskPlayerData != null && !tableTaskPlayerData.Success)
				{
					tableTaskPlayerData.Count++;
					if (tableTaskPlayerData.Count >= task.MaxCount)
					{
						tableTaskPlayerData.Count = task.MaxCount;
						tableTaskPlayerData.Success = true;
						ClientEvents.client_battlepass_missionComplite(player, "Фракционное задание выполнено", task.Name ?? "");
						foreach (TableTaskAwards award in task.Awards)
						{
							NeptuneEvo.Table.Tasks.Repository.GiveBonus(player, award, isMessage: true, tableTaskId);
						}
					}
				}
			}
			if (fractionMemberData.TasksData != null)
			{
				TableTaskPlayerData tableTaskPlayerData2 = fractionMemberData.TasksData.FirstOrDefault((TableTaskPlayerData t) => t.Id == tableTaskId);
				if (tableTaskPlayerData2 != null && !tableTaskPlayerData2.Success)
				{
					tableTaskPlayerData2.Count++;
					if (tableTaskPlayerData2.Count >= task.MaxCount)
					{
						tableTaskPlayerData2.Count = task.MaxCount;
						tableTaskPlayerData2.Success = true;
						TableTaskPlayerData tableTaskPlayerData3 = fractionData.TasksData.FirstOrDefault((TableTaskPlayerData t) => t != null && t.Id == tableTaskId);
						if (tableTaskPlayerData3 != null && !tableTaskPlayerData3.Success)
						{
							tableTaskPlayerData3.Count++;
							if (tableTaskPlayerData3.Count >= task.MaxCount * NeptuneEvo.Table.Tasks.Repository.MaxCountPlayerSuccess)
							{
								tableTaskPlayerData3.Success = true;
							}
						}
					}
				}
			}
			fractionMemberData = Manager.GetFractionMemberData(fractionMemberData.UUID, fractionMemberData.Id);
			if (fractionMemberData?.TasksData == null)
			{
				return;
			}
			TableTaskPlayerData tableTaskPlayerData4 = fractionMemberData.TasksData.FirstOrDefault((TableTaskPlayerData t) => t.Id == tableTaskId);
			if (tableTaskPlayerData4 != null && !tableTaskPlayerData4.Success)
			{
				tableTaskPlayerData4.Count++;
				if (tableTaskPlayerData4.Count >= task.MaxCount)
				{
					tableTaskPlayerData4.Count = task.MaxCount;
					tableTaskPlayerData4.Success = true;
				}
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}
}
