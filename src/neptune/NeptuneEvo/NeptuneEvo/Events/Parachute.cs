using System;
using GTANetworkAPI;
using NeptuneEvo.Character;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using NeptuneEvo.Inventory.Consumables;
using Redage.SDK;

namespace NeptuneEvo.Events;

internal class Parachute : Script
{
	private static readonly nLog Log = new nLog("Events.Parachute");

	[CustomEvent("server.parachute.state")]
	public static void ParachuteState(ExtPlayer player, int state)
	{
		if (!InboundArgs.server_parachute_stateArgs.TryParse(new object[1] { state }, out var dto, out var _))
		{
			return;
		}
		state = dto.A0;
		try
		{
			if (player.IsCharacterData() && state >= -1 && state <= 3)
			{
				ParachuteItemService.UpdateState(player, state);
				if (!player.HasSharedData("PARACHUTE_STATE") || player.GetSharedData<int>("PARACHUTE_STATE") != state)
				{
					player.SetSharedData("PARACHUTE_STATE", state);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("ParachuteState Exception: " + ex.ToString());
		}
	}
}
