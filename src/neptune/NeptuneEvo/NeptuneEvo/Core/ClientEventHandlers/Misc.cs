using System;
using GTANetworkAPI;
using NeptuneEvo.Accounts;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using Redage.SDK;

namespace NeptuneEvo.Core.ClientEventHandlers;

public class Misc : Script
{
	private static readonly nLog Log = new nLog("ClientEventHandlers.Misc");

	[CustomEvent("server.telemetry.session")]
	public void ClientTelemetrySession(ExtPlayer player, string sid)
	{
		if (player == null || !InboundArgs.server_telemetry_sessionArgs.TryParse(new object[1] { sid }, out var dto, out var _))
		{
			return;
		}
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			return;
		}
		string text = dto.A0 ?? "";
		if (text.Length == 0 || text.Length > 64)
		{
			return;
		}
		foreach (char c in text)
		{
			if ((c < '0' || c > '9') && (c < 'a' || c > 'f'))
			{
				return;
			}
		}
		sessionData.ClientSessionId = text;
	}

	[CustomEvent("server.spawn.clientReady")]
	public void ClientSpawnReady(ExtPlayer player)
	{
		if (!(player == null))
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null && sessionData.SpawnOutcome == SpawnOutcome.Success && sessionData.SpawnClientReadyAt == DateTime.MinValue)
			{
				sessionData.SpawnClientReadyAt = DateTime.UtcNow;
			}
		}
	}

	[CustomEvent("kickclient")]
	public void ClientEvent_Kick(ExtPlayer player)
	{
		try
		{
			if (!(player == null) && WorldBootGate.IsAcceptingPlayers && !WorldBootGate.IsWaiting(player) && player.IsAccountData())
			{
				player.Kick();
			}
		}
		catch (Exception ex)
		{
			Log.Write("ClientEvent_Kick Exception: " + ex.ToString());
		}
	}

	[CustomEvent("client_trycatch")]
	public void ClientEvent_TryCatch(ExtPlayer player, string path, string callback, string msg)
	{
		if (!InboundArgs.client_trycatchArgs.TryParse(new object[3] { path, callback, msg }, out var dto, out var _))
		{
			return;
		}
		path = dto.A0;
		callback = dto.A1;
		msg = dto.A2;
		SessionData sessionData = player.GetSessionData();
		if (sessionData != null)
		{
			switch (path)
			{
			case "render":
			case "client/renderFreeze":
			case "utils/streamingAssets.ts":
				sessionData.LastClientStallAt = DateTime.UtcNow;
				break;
			}
		}
		GameLog.ClientTryCatch(path, callback, msg);
	}

	[CustomEvent("server.updateAfkStatus")]
	public void UpdateAFKStatus(ExtPlayer player, bool status = false)
	{
		if (!InboundArgs.server_updateAfkStatusArgs.TryParse(new object[1] { status }, out var dto, out var _))
		{
			return;
		}
		status = dto.A0;
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null)
			{
				AfkData afkData = sessionData.AfkData;
				afkData.IsAfk = status;
				player.SetSharedData("AFK_STATUS", status);
				if (status)
				{
					afkData.Time = DateTime.Now;
				}
				else
				{
					afkData.PayDayMinute += (DateTime.Now - afkData.Time).Minutes + 1;
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("UpdateAFKStatus Exception: " + ex.ToString());
		}
	}

	[CustomEvent("server.appearance.readyHandled")]
	public static void AppearanceReadyHandled(ExtPlayer player)
	{
	}
}
