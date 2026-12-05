using System.Collections.Generic;

namespace NeptuneEvo.BattlePass.Models;

public class BattlePassData
{
	public List<BattlePassTasks> TasksDay = new List<BattlePassTasks>();

	public List<BattlePassTasks> TasksWeek = new List<BattlePassTasks>();

	public int Lvl;

	public int Exp;

	public bool IsPremium;

	public int PremiumUnlockedUpToLevel;

	public List<int> TookReward = new List<int>();

	public List<int> TookRewardPremium = new List<int>();

	public bool KingStartBought;

	public int TasksCompleted;

	public long LastDayTaskReplaceUnix;
}
