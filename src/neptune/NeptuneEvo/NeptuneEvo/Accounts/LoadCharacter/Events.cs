using System;
using GTANetworkAPI;
using NeptuneEvo.Handles;

namespace NeptuneEvo.Accounts.LoadCharacter;

public class Events : Script
{
	[CustomEvent("server.accounts.load_character")]
	public void TryLoad(ExtPlayer player)
	{
		Repository.Schedule(player, DateTime.Now);
	}
}
