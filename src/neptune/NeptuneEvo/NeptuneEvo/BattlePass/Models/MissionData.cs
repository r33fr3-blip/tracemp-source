using System.Collections.Generic;

namespace NeptuneEvo.BattlePass.Models;

public class MissionData
{
	public List<MissionTasks> Tasks = new List<MissionTasks>();

	public int Select = -1;
}
