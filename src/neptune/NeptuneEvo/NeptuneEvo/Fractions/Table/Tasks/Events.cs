using GTANetworkAPI;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;

namespace NeptuneEvo.Fractions.Table.Tasks;

public class Events : Script
{
	[CustomEvent("server.frac.main.tasksMyLoad")]
	public void TasksMyLoad(ExtPlayer player)
	{
		Repository.TasksMyLoad(player);
	}

	[CustomEvent("server.frac.main.tasksLoad")]
	public void TasksLoad(ExtPlayer player)
	{
		Repository.TasksLoad(player);
	}

	[CustomEvent("server.frac.main.missionsLoad")]
	public void MissionsLoad(ExtPlayer player)
	{
		Repository.MissionsLoad(player);
	}

	[CustomEvent("server.frac.main.missionUse")]
	public void MissionUse(ExtPlayer player, int index)
	{
		if (InboundArgs.server_frac_main_missionUseArgs.TryParse(new object[1] { index }, out var dto, out var _))
		{
			index = dto.A0;
			Repository.MissionUse(player, index);
		}
	}
}
