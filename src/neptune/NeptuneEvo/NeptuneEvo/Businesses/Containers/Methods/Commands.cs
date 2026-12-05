using System;
using GTANetworkAPI;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;

namespace NeptuneEvo.Businesses.Containers.Methods;

public class Commands : Script
{
	[Command("startcont")]
	public void OnCommand_StartAuction(ExtPlayer player)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "startcont"))
			{
				Manager.TryStart();
			}
		}
		catch (Exception arg)
		{
			Console.WriteLine(string.Format("{0}: {1} [{2}]", "OnCommand_StartAuction", arg, "Commands"));
		}
	}
}
