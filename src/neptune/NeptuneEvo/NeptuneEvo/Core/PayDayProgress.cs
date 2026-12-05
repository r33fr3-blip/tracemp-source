using System.Collections.Generic;
using System.Linq;
using NeptuneEvo.BattlePass.Models;

namespace NeptuneEvo.Core;

public static class PayDayProgress
{
	public static PayDayProgressMutation Build(int level, int exp, int amount, BattlePassData? original, IReadOnlyList<BattlePassTask> tasks, int maxLevel)
	{
		PayDayProgressMutation payDayProgressMutation;
		int num;
		checked
		{
			payDayProgressMutation = new PayDayProgressMutation
			{
				Level = level,
				Exp = exp + amount
			};
			num = 3 + level * 3;
		}
		if (payDayProgressMutation.Exp >= num)
		{
			payDayProgressMutation.Exp -= num;
			payDayProgressMutation.Level = checked(level + 1);
		}
		if (original == null)
		{
			return payDayProgressMutation;
		}
		payDayProgressMutation.BattlePass = BuildBattlePass(original, tasks, maxLevel, 60, 158);
		return payDayProgressMutation;
	}

	public static BattlePassData BuildBattlePass(BattlePassData original, IReadOnlyList<BattlePassTask> tasks, int maxLevel, params int[] ids)
	{
		BattlePassData battlePassData = new BattlePassData
		{
			Lvl = original.Lvl,
			Exp = original.Exp,
			TasksCompleted = original.TasksCompleted,
			TasksDay = Clone(original.TasksDay),
			TasksWeek = Clone(original.TasksWeek)
		};
		foreach (int id in ids)
		{
			BattlePassTask battlePassTask = tasks.FirstOrDefault((BattlePassTask task) => task.Id == id);
			BattlePassTasks battlePassTasks = battlePassData.TasksDay.FirstOrDefault((BattlePassTasks item) => item.Index == id && !item.IsDone);
			if (battlePassTask == null || battlePassTasks == null)
			{
				continue;
			}
			checked
			{
				battlePassTasks.Count++;
				if (battlePassTasks.Count < battlePassTask.Count)
				{
					continue;
				}
				battlePassTasks.IsDone = true;
				battlePassData.TasksCompleted++;
				battlePassData.Exp += battlePassTask.Exp;
			}
			while (battlePassData.Lvl < maxLevel && battlePassData.Exp >= Required(battlePassData.Lvl + 1))
			{
				battlePassData.Exp -= Required(battlePassData.Lvl + 1);
				battlePassData.Lvl++;
				if (battlePassData.Lvl >= maxLevel)
				{
					battlePassData.Lvl = maxLevel;
					battlePassData.Exp = 0;
					battlePassData.TasksDay.Clear();
					battlePassData.TasksWeek.Clear();
				}
			}
		}
		return battlePassData;
	}

	private static int Required(int level)
	{
		if (level < 1)
		{
			return 300;
		}
		return checked(300 + (level - 1) * 220);
	}

	private static List<BattlePassTasks> Clone(List<BattlePassTasks> tasks)
	{
		return tasks.Select((BattlePassTasks task) => new BattlePassTasks
		{
			Index = task.Index,
			Count = task.Count,
			IsDone = task.IsDone,
			LastReplaceUnix = task.LastReplaceUnix
		}).ToList();
	}
}
