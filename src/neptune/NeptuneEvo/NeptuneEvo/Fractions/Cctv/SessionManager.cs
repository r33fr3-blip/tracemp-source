using System;
using System.Collections.Concurrent;
using System.Linq;
using GTANetworkAPI;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.CustomEvents.Generated.Payloads;
using NeptuneEvo.Events;
using NeptuneEvo.Fractions.Table.Modules;
using NeptuneEvo.Handles;
using Redage.SDK;

namespace NeptuneEvo.Fractions.Cctv;

public class SessionManager : Script
{
	private static readonly nLog Log = new nLog("Fractions.Cctv.Session");

	private static readonly ConcurrentDictionary<uint, CctvSession> SessionsBySector = new ConcurrentDictionary<uint, CctvSession>();

	private static readonly ConcurrentDictionary<int, uint> SectorByPlayerUuid = new ConcurrentDictionary<int, uint>();

	public const int SessionMinutes = 15;

	public static bool TryGetOccupant(uint sectorId, out string? officerName)
	{
		officerName = null;
		if (!SessionsBySector.TryGetValue(sectorId, out CctvSession value))
		{
			return false;
		}
		officerName = value.OfficerName;
		return true;
	}

	public static bool IsSectorBusy(uint sectorId)
	{
		return SessionsBySector.ContainsKey(sectorId);
	}

	public static bool TryGetSessionByPlayer(int uuid, out CctvSession? session)
	{
		session = null;
		if (!SectorByPlayerUuid.TryGetValue(uuid, out var value))
		{
			return false;
		}
		return SessionsBySector.TryGetValue(value, out session);
	}

	public static bool TryStart(ExtPlayer player, uint sectorId)
	{
		try
		{
			if (!AccessHelper.TryAuthorizeView(player, out string error, out int fractionId))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, error ?? "", 4000);
				return false;
			}
			if (!Repository.TryGetSector(sectorId, out CctvSectorData sector) || sector == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сектор не найден", 3000);
				return false;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return false;
			}
			if (TryGetSessionByPlayer(characterData.UUID, out CctvSession session) && session != null)
			{
				EndSession(session.SectorId, forceExitClient: false);
			}
			if (SessionsBySector.TryGetValue(sectorId, out CctvSession value) && value.PlayerUuid != characterData.UUID)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сектор занят: " + value.OfficerName, 4000);
				return false;
			}
			if (!sector.IsOperational)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Камера не активна", 3000);
				return false;
			}
			if (CctvSabotageService.IsSectorUnderSabotage(sectorId))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Камера под атакой — просмотр недоступен", 4000);
				return false;
			}
			DateTime now = DateTime.Now;
			DateTime endsAt = now.AddMinutes(15.0);
			string timerId = Timers.StartOnce($"cctv_session_{sectorId}_{characterData.UUID}", 900000, () =>
			{
				EndSession(sectorId, forceExitClient: true);
			}, isnapitask: true);
			Vector3 position = player.Position;
			Vector3 vector = ResolveStandPosition(sector, position);
			CctvSession cctvSession = new CctvSession
			{
				PlayerUuid = characterData.UUID,
				SectorId = sectorId,
				StartedAt = now,
				EndsAt = endsAt,
				TimerId = timerId,
				OfficerFractionId = fractionId,
				OfficerName = (player.Name?.Replace('_', ' ') ?? "Сотрудник"),
				ReturnX = position.X,
				ReturnY = position.Y,
				ReturnZ = position.Z,
				ReturnHeading = player.Heading,
				ReturnDimension = player.Dimension,
				StandX = vector.X,
				StandY = vector.Y,
				StandZ = vector.Z
			};
			SessionsBySector[sectorId] = cctvSession;
			SectorByPlayerUuid[characterData.UUID] = sectorId;
			ApplyCctvGhost(player, enable: true, vector);
			ClienttableCamerasSessionStartA0Payload value2 = BuildSessionPayload(sector, cctvSession);
			ClientEvents.client_table_cameras_sessionStart(player, EventJson.Of(value2));
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, $"Камеры: {sector.Name} (до {15} мин)", 4000);
			CamerasHelper.NotifySectorStatusChanged();
			return true;
		}
		catch (Exception arg)
		{
			Log.Write($"TryStart Exception: {arg}");
			return false;
		}
	}

	public static void EndSessionByPlayer(ExtPlayer player, bool forceExitClient, string? notifyMessage = null)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData != null && TryGetSessionByPlayer(characterData.UUID, out CctvSession session) && session != null)
		{
			EndSession(session.SectorId, forceExitClient, notifyMessage);
		}
	}

	public static void EndSession(uint sectorId, bool forceExitClient, string? notifyMessage = null)
	{
		try
		{
			if (!SessionsBySector.TryRemove(sectorId, out CctvSession value))
			{
				return;
			}
			SectorByPlayerUuid.TryRemove(value.PlayerUuid, out var _);
			if (!string.IsNullOrEmpty(value.TimerId))
			{
				try
				{
					Timers.Stop(value.TimerId);
				}
				catch
				{
				}
			}
			ExtPlayer playerByUUID = Main.GetPlayerByUUID(value.PlayerUuid);
			if (playerByUUID != null && playerByUUID.IsCharacterData())
			{
				Vector3 position = new Vector3(value.ReturnX, value.ReturnY, value.ReturnZ);
				ApplyCctvGhost(playerByUUID, enable: false, position, value.ReturnHeading, value.ReturnDimension);
				if (forceExitClient)
				{
					ClientEvents.client_table_cameras_forceExit(playerByUUID);
				}
				else
				{
					ClientEvents.client_table_cameras_sessionEnd(playerByUUID);
				}
				if (!string.IsNullOrWhiteSpace(notifyMessage))
				{
					Notify.Send(playerByUUID, NotifyType.Warning, NotifyPosition.BottomCenter, notifyMessage, 4000);
				}
				else if (forceExitClient)
				{
					Notify.Send(playerByUUID, NotifyType.Warning, NotifyPosition.BottomCenter, "Время просмотра камеры истекло", 4000);
				}
			}
			CamerasHelper.NotifySectorStatusChanged();
		}
		catch (Exception arg)
		{
			Log.Write($"EndSession Exception: {arg}");
		}
	}

	public static void OnOfficerLeftGreenZone(ExtPlayer player)
	{
	}

	public static void CheckPlayerGreenZone(ExtPlayer player)
	{
		OnOfficerLeftGreenZone(player);
	}

	private static void GuardActiveSessions()
	{
		try
		{
			foreach (CctvSession item in SessionsBySector.Values.ToList())
			{
				ExtPlayer playerByUUID = Main.GetPlayerByUUID(item.PlayerUuid);
				if (playerByUUID == null || !playerByUUID.IsCharacterData())
				{
					EndSession(item.SectorId, forceExitClient: false);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"GuardActiveSessions Exception: {arg}");
		}
	}

	[ServerEvent(Event.ResourceStart)]
	public void OnResourceStart()
	{
		if (!ServerBootCoordinator.DeferResourceStart("NeptuneEvo.Fractions.Cctv.SessionManager.OnResourceStart", () =>
		{
			OnResourceStart();
		}))
		{
			Timers.Start("cctvSessionGuard", 3000, GuardActiveSessions, isnapitask: true);
		}
	}

	[ServerEvent(Event.PlayerDisconnected)]
	public void OnPlayerDisconnected(ExtPlayer player, DisconnectionType type, string reason)
	{
		try
		{
			EndSessionByPlayer(player, forceExitClient: false);
		}
		catch (Exception arg)
		{
			Log.Write($"OnPlayerDisconnected Exception: {arg}");
		}
	}

	[ServerEvent(Event.PlayerDeath)]
	public void OnPlayerDeath(ExtPlayer player, ExtPlayer entityKiller, uint weapon)
	{
		try
		{
			EndSessionByPlayer(player, forceExitClient: true);
		}
		catch (Exception arg)
		{
			Log.Write($"OnPlayerDeath Exception: {arg}");
		}
	}

	private static ClienttableCamerasSessionStartA0Payload BuildSessionPayload(CctvSectorData sector, CctvSession session)
	{
		ClienttableCamerasSessionStartCameraItem clienttableCamerasSessionStartCameraItem = new ClienttableCamerasSessionStartCameraItem
		{
			id = sector.Id.ToString(),
			index = 0,
			slot = 1,
			label = "1",
			title = sector.CamTitle,
			x = (sector.View?.X ?? 0f),
			y = (sector.View?.Y ?? 0f),
			z = (sector.View?.Z ?? 0f),
			rotX = (sector.View?.Rx ?? 0f),
			rotY = (sector.View?.Ry ?? 0f),
			rotZ = (sector.View?.Rz ?? 0f),
			fov = sector.CamFov
		};
		ClienttableCamerasSessionStartA0Payload clienttableCamerasSessionStartA0Payload = new ClienttableCamerasSessionStartA0Payload();
		clienttableCamerasSessionStartA0Payload.sectorId = sector.Id;
		clienttableCamerasSessionStartA0Payload.sectorName = sector.Name;
		clienttableCamerasSessionStartA0Payload.index = 0;
		clienttableCamerasSessionStartA0Payload.sessionEndsAt = new DateTimeOffset(session.EndsAt).ToUnixTimeMilliseconds();
		clienttableCamerasSessionStartA0Payload.cameras = new ClienttableCamerasSessionStartCameraItem[1] { clienttableCamerasSessionStartCameraItem };
		clienttableCamerasSessionStartA0Payload.standX = session.StandX;
		clienttableCamerasSessionStartA0Payload.standY = session.StandY;
		clienttableCamerasSessionStartA0Payload.standZ = session.StandZ;
		clienttableCamerasSessionStartA0Payload.returnX = session.ReturnX;
		clienttableCamerasSessionStartA0Payload.returnY = session.ReturnY;
		clienttableCamerasSessionStartA0Payload.returnZ = session.ReturnZ;
		clienttableCamerasSessionStartA0Payload.returnHeading = session.ReturnHeading;
		clienttableCamerasSessionStartA0Payload.returnDimension = session.ReturnDimension;
		return clienttableCamerasSessionStartA0Payload;
	}

	private static Vector3 ResolveStandPosition(CctvSectorData sector, Vector3 fallback)
	{
		CctvVec3 cctvVec = sector.Points?.Sabotage;
		if (cctvVec != null && (Math.Abs(cctvVec.X) > 0.01f || Math.Abs(cctvVec.Y) > 0.01f))
		{
			return new Vector3(cctvVec.X, cctvVec.Y, cctvVec.Z);
		}
		CctvVec3 dome = sector.Dome;
		if (dome != null && (Math.Abs(dome.X) > 0.01f || Math.Abs(dome.Y) > 0.01f))
		{
			return new Vector3(dome.X, dome.Y, dome.Z);
		}
		return fallback;
	}

	private static void ApplyCctvGhost(ExtPlayer player, bool enable, Vector3 position, float? heading = null, uint? dimension = null)
	{
		try
		{
			if (player == null || !player.IsCharacterData())
			{
				return;
			}
			if (enable)
			{
				AdminWorldIsolation.EnterCctvGhost(player, position);
				if (heading.HasValue)
				{
					player.Heading = heading.Value;
				}
				return;
			}
			if (AdminWorldIsolation.IsActive(player))
			{
				AdminWorldIsolation.Exit(player, new AdminWorldIsolation.ExitOptions
				{
					RestoreInvisible = false,
					RelocatePos = position,
					HasRelocatePos = true,
					RelocateDim = dimension.GetValueOrDefault(),
					RelocateHeading = heading,
					TriggerClientFly = false,
					ClearCctvDamageDisable = true
				});
				return;
			}
			TeleportDetectMonitor.RelocatePlayerWithDimensionAndVoiceReset(player, position, dimension.GetValueOrDefault(), instancedFullVoiceAndRadioReset: true);
			if (heading.HasValue)
			{
				player.Heading = heading.Value;
			}
			AdminWorldIsolation.ApplyRestoredVisuals(player, invisible: false);
			Trigger.DamageDisable(player, trigger: false);
			try
			{
				Airsoft.RefreshCombatLevelProtection(player);
			}
			catch
			{
			}
		}
		catch (Exception arg)
		{
			Log.Write($"ApplyCctvGhost Exception: {arg}");
		}
	}
}
