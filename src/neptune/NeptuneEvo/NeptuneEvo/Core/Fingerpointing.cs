using System;
using GTANetworkAPI;
using NeptuneEvo.Character;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using Redage.SDK;

namespace NeptuneEvo.Core;

internal class Fingerpointing : Script
{
	private static readonly nLog Log = new nLog("Core.Finger");

	[CustomEvent("server.fpsync.update")]
	public void FingerSyncUpdate(ExtPlayer player, float camPitch, float camHeading)
	{
		if (!InboundArgs.server_fpsync_updateArgs.TryParse(new object[2] { camPitch, camHeading }, out var dto, out var _))
		{
			return;
		}
		camPitch = dto.A0;
		camHeading = dto.A1;
		try
		{
			if (!(player == null) && player.IsCharacterData())
			{
				ClientEvents.client_fpsync_updateInRange(player.Position, 250f, player.Value, camPitch, camHeading);
			}
		}
		catch (Exception ex)
		{
			Log.Write("FingerSyncUpdate Exception: " + ex.ToString());
		}
	}
}
