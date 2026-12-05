using System;
using System.Collections.Generic;

namespace NeptuneEvo.CustomEvents.Generated;

public static class PayloadPlaintextEvents
{
	public static readonly HashSet<string> AllowPlaintextLogical = new HashSet<string>(StringComparer.Ordinal)
	{
		"voice_diff", "add_voice_listener", "remove_voice_listener", "add_voice_listeners", "remove_voice_listeners", "inGreenZone", "outGreenZone", "IsSafeZone", "set_polygon", "inSniperSafeZone",
		"outSniperSafeZone", "server.playersOnline.fps", "server.playersOnline.view", "server.updateAfkStatus", "server.vehicle.updateMileage", "server.fpsync.update", "client.fpsync.update", "setPlayerPropIndex", "invisible.pos", "e-dev.whistle.sync",
		"client.character.accountIsSession", "client.phone.addWeather"
	};

	public static bool IsAllowPlaintextLogical(string logical)
	{
		if (!string.IsNullOrEmpty(logical))
		{
			return AllowPlaintextLogical.Contains(logical);
		}
		return false;
	}
}
