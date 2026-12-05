using NeptuneEvo.Chars;
using NeptuneEvo.Handles;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Utils;

namespace NeptuneEvo.Players.Disconnect;

public static class PlayerDisconnectCleanup
{
	public static void RunEconomyGates(ExtPlayer player, SessionData? sessionData, int uuid)
	{
		InventoryOpenCoordinator.Cancel(player.Value);
		TransactionHelper.ClearAllOperations(player);
		if (sessionData != null)
		{
			PlayerOfferGate.ClearOfferState(player);
		}
	}
}
