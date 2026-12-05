using GTANetworkAPI;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using Redage.SDK;

namespace NeptuneEvo.Fractions.Cctv;

public class Events : Script
{
	[Command("cctvdomes")]
	public void CmdCctvDomes(ExtPlayer player)
	{
		if (CommandsAccess.CanUseCmd(player, "cctvdomes"))
		{
			CctvDomeDebug.Toggle(player);
		}
	}

	[CustomEvent("server.cctv.measure")]
	public void Measure(ExtPlayer player, int sectorId, string plate, int speedKm, int vehicleRemoteId)
	{
		if (InboundArgs.server_cctv_measureArgs.TryParse(new object[4] { sectorId, plate, speedKm, vehicleRemoteId }, out var dto, out var _))
		{
			sectorId = dto.A0;
			plate = dto.A1;
			speedKm = dto.A2;
			vehicleRemoteId = dto.A3;
			FineService.HandleMeasure(player, (uint)sectorId, plate ?? "", speedKm, vehicleRemoteId);
		}
	}

	[CustomEvent("server.cctv.endSession")]
	public void EndSession(ExtPlayer player)
	{
		SessionManager.EndSessionByPlayer(player, forceExitClient: false);
	}

	[CustomEvent("server.cctv.installComplete")]
	public void InstallComplete(ExtPlayer player, uint sectorId)
	{
		if (InboundArgs.server_cctv_installCompleteArgs.TryParse(new object[1] { sectorId }, out var dto, out var _))
		{
			sectorId = (uint)dto.A0;
			CctvInstallService.OnInstallProgressComplete(player, sectorId);
		}
	}

	[CustomEvent("server.cctv.installCancel")]
	public void InstallCancel(ExtPlayer player)
	{
		CctvInstallService.TryCancelInstall(player);
	}

	[CustomEvent("server.cctv.sabotageStart")]
	public void SabotageStart(ExtPlayer player, uint sectorId, int partnerUuid)
	{
		if (InboundArgs.server_cctv_sabotageStartArgs.TryParse(new object[2] { sectorId, partnerUuid }, out var dto, out var _))
		{
			sectorId = (uint)dto.A0;
			partnerUuid = dto.A1;
			CctvSabotageService.TryStartSabotage(player, sectorId, partnerUuid);
		}
	}

	[CustomEvent("server.cctv.wireReady")]
	public void WireReady(ExtPlayer player, uint sectorId)
	{
		if (InboundArgs.server_cctv_wireReadyArgs.TryParse(new object[1] { sectorId }, out var dto, out var _))
		{
			sectorId = (uint)dto.A0;
			CctvSabotageService.OnWirePanelReady(player, sectorId);
		}
	}

	[CustomEvent("server.cctv.wireCut")]
	public void WireCut(ExtPlayer player, int sectorId, string wireColor)
	{
		if (InboundArgs.server_cctv_wireCutArgs.TryParse(new object[2] { sectorId, wireColor }, out var dto, out var _))
		{
			sectorId = dto.A0;
			wireColor = dto.A1;
			CctvSabotageService.PlayWireCutSound(player);
			if (sectorId > 0)
			{
				CctvSabotageService.OnWireCut(player, (uint)sectorId, wireColor ?? "");
			}
		}
	}

	[CustomEvent("server.cctv.sabotageCancel")]
	public void SabotageCancel(ExtPlayer player, uint sectorId)
	{
		if (InboundArgs.server_cctv_sabotageCancelArgs.TryParse(new object[1] { sectorId }, out var dto, out var _))
		{
			sectorId = (uint)dto.A0;
			CctvSabotageService.CancelSabotage(player, sectorId);
		}
	}

	[CustomEvent("server.cctv.camShot")]
	public void CamShot(ExtPlayer player, uint sectorId)
	{
		if (InboundArgs.server_cctv_camShotArgs.TryParse(new object[1] { sectorId }, out var dto, out var _))
		{
			sectorId = (uint)dto.A0;
			CctvSabotageService.OnCamShot(player, sectorId);
		}
	}

	[CustomEvent("server.cctv.leftZone")]
	public void LeftZone(ExtPlayer player, uint sectorId)
	{
		if (InboundArgs.server_cctv_leftZoneArgs.TryParse(new object[1] { sectorId }, out var dto, out var _))
		{
			sectorId = (uint)dto.A0;
			CctvSabotageService.OnOperatorLeftZone(player, sectorId);
		}
	}

	[CustomEvent("server.cctv.refreshSabotage")]
	public void RefreshSabotage(ExtPlayer player)
	{
		CctvWorldSync.SyncPlayer(player);
	}

	[ServerEvent(Event.PlayerDisconnected)]
	public void OnPlayerDisconnected(ExtPlayer player, DisconnectionType type, string reason)
	{
		CctvInstallService.OnPlayerDisconnected(player);
		CctvSabotageService.OnOperatorDiedOrLeft(player, "Взлом провален — оператор отключился!");
	}

	[ServerEvent(Event.PlayerDeath)]
	public void OnPlayerDeath(ExtPlayer player, ExtPlayer entityKiller, uint weapon)
	{
		CctvSabotageService.OnPlayerDeath(player, entityKiller);
		CctvSabotageService.OnOperatorDiedOrLeft(player, "Взлом провален — вы погибли!");
	}

	[ServerEvent(Event.PlayerConnected)]
	public void OnPlayerConnected(ExtPlayer player)
	{
		int playerId = player.Value;
		int gen = player.SessionData?.SessionGeneration ?? 0;
		bool requireGen = player.SessionData != null;
		Timers.StartOnce(8000, () =>
		{
			Trigger.SetMainTask(() =>
			{
				try
				{
					if (Trigger.TryResolvePlayer(playerId, gen, requireGen, out ExtPlayer player2))
					{
						CctvDomeDebug.SyncPlayer(player2);
					}
				}
				catch
				{
				}
			}, "OnPlayerConnected", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Cctv\\Events.cs", 171);
		}, isnapitask: true, "OnPlayerConnected", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Cctv\\Events.cs", 171);
	}
}
