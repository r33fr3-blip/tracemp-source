using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Database;
using GTANetworkAPI;
using LinqToDB;
using NeptuneEvo.Anticheat;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.CustomEvents.Generated.Payloads;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Fractions.Progress;
using NeptuneEvo.Fractions.Table.Modules;
using NeptuneEvo.Handles;
using NeptuneEvo.Inventory.Drop;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Utils;
using Redage.SDK;

namespace NeptuneEvo.Fractions.Cctv;

public static class CctvSabotageService
{
	private enum SabotagePhase
	{
		Wire,
		PowerCut,
		Shoot
	}

	private sealed class SabotageSession
	{
		public string Receipt { get; } = Guid.NewGuid().ToString("N");

		public uint SectorId { get; set; }

		public int OperatorUuid { get; set; }

		public int PartnerUuid { get; set; }

		public int OperatorFractionId { get; set; }

		public string[]? WireColors { get; set; }

		public int CurrentRound { get; set; }

		public int LightCycleIndex { get; set; }

		public string? CurrentLight { get; set; }

		public Dictionary<string, int> CutsByColor { get; } = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
		{
			["green"] = 0,
			["red"] = 0,
			["yellow"] = 0
		};

		public DateTime GameEndsAt { get; set; }

		public DateTime PhaseEndsAt { get; set; }

		public SabotagePhase Phase { get; set; }

		public bool WirePanelReady { get; set; }

		public bool CuttersDamaged { get; set; }

		public bool ScrewdriversRemoved { get; set; }

		public Vector3? SabotagePos { get; set; }

		public Vector3? AirCamPos { get; set; }

		public string? LightCycleTimerId { get; set; }

		public string? GameTimerId { get; set; }

		public string? PhaseTimerId { get; set; }

		public string? ZoneCheckTimerId { get; set; }

		public string? SignalRadiusTimerId { get; set; }

		public GTANetworkAPI.Object? AirCameraObject { get; set; }

		public HashSet<int> SignalViewers { get; } = new HashSet<int>();
	}

	private static readonly nLog Log = new nLog("Fractions.Cctv.Sabotage");

	private static readonly ConcurrentDictionary<uint, SabotageSession> Sessions = new ConcurrentDictionary<uint, SabotageSession>();

	private static readonly ConcurrentDictionary<uint, DateTime> SectorCooldowns = new ConcurrentDictionary<uint, DateTime>();

	private static readonly ConcurrentDictionary<uint, DateTime> GovInstallBlockedUntil = new ConcurrentDictionary<uint, DateTime>();

	private static readonly string[] AllWireColors = new string[3] { "green", "red", "yellow" };

	private static readonly Random LightRng = new Random();

	public static bool IsGovInstallBlocked(uint sectorId)
	{
		if (!GovInstallBlockedUntil.TryGetValue(sectorId, out var value))
		{
			return false;
		}
		if (value > ServerTime.NowMsk)
		{
			return true;
		}
		GovInstallBlockedUntil.TryRemove(sectorId, out var _);
		return false;
	}

	public static bool IsSectorUnderSabotage(uint sectorId)
	{
		return Sessions.ContainsKey(sectorId);
	}

	public static void OnPlayerDeath(ExtPlayer victim, ExtPlayer? killer)
	{
		if (killer == null || killer == victim || !killer.Exists || !victim.Exists || NeptuneEvo.Fractions.Progress.Repository.Branch(killer.GetFractionId()) != "police")
		{
			return;
		}
		SessionData sessionData = killer.GetSessionData();
		if (sessionData != null && sessionData.WorkData.OnDuty && !sessionData.DeathData.InDeath && !sessionData.DeathData.IsDying && killer.Dimension == victim.Dimension && victim.Dimension == 0)
		{
			int uuid = victim.GetUUID();
			SabotageSession sabotageSession = Sessions.Values.FirstOrDefault((SabotageSession active) => active.OperatorUuid == uuid);
			if (sabotageSession != null)
			{
				NeptuneEvo.Fractions.Progress.Repository.Record(killer, "kill_camera_hacker", 1, $"camera:{sabotageSession.Receipt}:{uuid}");
				OnOperatorDiedOrLeft(victim, "Взлом провален — взломщик выведен из строя!");
			}
		}
	}

	public static bool IsSabotageWindowOpen()
	{
		if (Main.ServerNumber == 0)
		{
			return true;
		}
		int hour = ServerTime.NowMsk.Hour;
		if (hour < 14)
		{
			return hour < 1;
		}
		return true;
	}

	public static bool TryStartSabotage(ExtPlayer player, uint sectorId, int partnerUuid)
	{
		try
		{
			if (!IsSabotageWindowOpen())
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Взлом камер доступен с 14:00 до 01:00 (МСК)", 5000);
				return false;
			}
			if (!TryAuthorizeGang(player, out string error))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, error ?? "", 4000);
				return false;
			}
			if (SectorCooldowns.TryGetValue(sectorId, out var value) && value > ServerTime.NowMsk)
			{
				int val = (int)Math.Ceiling((value - ServerTime.NowMsk).TotalMinutes);
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"Эта камера на откате ещё ~{Math.Max(1, val)} мин.", 4000);
				return false;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return false;
			}
			FractionMemberData fractionMemberData = player.GetFractionMemberData();
			if (fractionMemberData == null)
			{
				return false;
			}
			ExtPlayer extPlayer = Main.GetPlayerByUUID(partnerUuid);
			if ((extPlayer == null || !extPlayer.IsCharacterData()) && partnerUuid <= 0)
			{
				extPlayer = FindNearestGangPartner(player);
			}
			if (extPlayer == null || !extPlayer.IsCharacterData())
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Напарник не найден (нужен соклановец рядом)", 4000);
				return false;
			}
			partnerUuid = extPlayer.GetCharacterData()?.UUID ?? partnerUuid;
			if (!TryAuthorizeGang(extPlayer, out string _))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Напарник должен быть в банде", 4000);
				return false;
			}
			if (player.Position.DistanceTo(extPlayer.Position) > 15f)
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Напарник слишком далеко", 4000);
				return false;
			}
			if (!TryFindUsableWireCutters(player, out ItemStruct _) || NeptuneEvo.Chars.Repository.isItem(player, "inventory", ItemId.ScrewdriverSet) == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Нужны кусачки и набор отверток", 4000);
				return false;
			}
			using ServerBD serverBD = ServerDb.OpenMain();
			CctvSectors cctvSectors = serverBD.CctvSectors.FirstOrDefault((CctvSectors s) => s.Id == sectorId && s.Enabled);
			if (cctvSectors == null || CctvStateHelper.FromDb(cctvSectors.State) != CctvSectorState.Active)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Камера недоступна для взлома", 4000);
				return false;
			}
			CctvSlotPoints cctvSlotPoints = CctvPointsJsonHelper.FromRow(cctvSectors);
			if (cctvSlotPoints?.Sabotage == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Точка взлома не настроена", 4000);
				return false;
			}
			Vector3 vector = new Vector3(cctvSlotPoints.Sabotage.X, cctvSlotPoints.Sabotage.Y, cctvSlotPoints.Sabotage.Z);
			if (player.Position.DistanceTo(vector) > 3.5f)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Подойдите к точке взлома", 4000);
				return false;
			}
			if (Sessions.ContainsKey(sectorId))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Взлом уже идёт", 4000);
				return false;
			}
			Vector3 airCamPos = vector + new Vector3(0f, 0f, 4.5f);
			SabotageSession sabotageSession = new SabotageSession
			{
				SectorId = sectorId,
				OperatorUuid = characterData.UUID,
				PartnerUuid = partnerUuid,
				OperatorFractionId = fractionMemberData.Id,
				WireColors = AllWireColors.ToArray(),
				CurrentRound = 0,
				LightCycleIndex = 0,
				CurrentLight = PickRandomLight(),
				GameEndsAt = DateTime.MaxValue,
				Phase = SabotagePhase.Wire,
				WirePanelReady = false,
				SabotagePos = vector,
				AirCamPos = airCamPos
			};
			Sessions[sectorId] = sabotageSession;
			SessionManager.EndSession(sectorId, forceExitClient: true, "Камера под атакой — сеанс просмотра прерван");
			CamerasHelper.NotifyCamerasDataChanged(null, broadcastAll: true);
			ClientEvents.client_cctv_sabotageOpen(player, EventJson.Of(new ClientcctvSabotageOpenA0Payload
			{
				sectorId = sectorId,
				wires = sabotageSession.WireColors,
				rounds = 9,
				round = 1,
				gameSeconds = 240,
				phaseSeconds = 240
			}));
			Trigger.PlayAnimation(player, "anim@amb@clubhouse@tutorial@bkr_tut_ig3@", "machinic_loop_mechandplayer", 39);
			return true;
		}
		catch (Exception arg)
		{
			Log.Write($"TryStartSabotage Exception: {arg}");
			return false;
		}
	}

	public static void OnWirePanelReady(ExtPlayer player, uint sectorId)
	{
		try
		{
			if (Sessions.TryGetValue(sectorId, out SabotageSession value) && value.Phase == SabotagePhase.Wire && !value.WirePanelReady)
			{
				CharacterData characterData = player.GetCharacterData();
				if (characterData != null && characterData.UUID == value.OperatorUuid)
				{
					value.WirePanelReady = true;
					value.GameEndsAt = DateTime.Now.AddSeconds(240.0);
					value.CurrentLight = PickRandomLight();
					value.LightCycleIndex = 0;
					ApplyWireCuttersWearOnce(value, player);
					RemoveScrewdriverSetOnce(value, player);
					NotifyNearbyFaction(value, "Следите за светофором и подсказывайте напарнику", openSignalUi: true);
					StartWireTimers(value);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"OnWirePanelReady Exception: {arg}");
		}
	}

	public static void OnWireCut(ExtPlayer player, uint sectorId, string wireColor)
	{
		try
		{
			if (!Sessions.TryGetValue(sectorId, out SabotageSession value) || value.Phase != SabotagePhase.Wire || !value.WirePanelReady)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || characterData.UUID != value.OperatorUuid)
			{
				return;
			}
			if (!ValidatePartnerInRange(value, out string error))
			{
				FailSabotage(value, error, restoreActive: false, electrocute: true);
				return;
			}
			if (DateTime.Now > value.GameEndsAt)
			{
				FailSabotage(value, "Время вышло! Взлом провален!", restoreActive: false, electrocute: true);
				return;
			}
			string text = MapLightToWire(value.CurrentLight);
			if (!string.Equals(wireColor?.Trim(), text, StringComparison.OrdinalIgnoreCase))
			{
				FailSabotage(value, "Вы перерезали неправильный провод! Взлом провален!", restoreActive: false, electrocute: true);
				return;
			}
			if (!value.CutsByColor.TryGetValue(text, out var value2))
			{
				value2 = 0;
			}
			if (value2 >= 3)
			{
				ClientEvents.client_cctv_wireFail(player);
				return;
			}
			value.CutsByColor[text] = value2 + 1;
			value.CurrentRound++;
			ClientEvents.client_cctv_wireRoundOk(player, value.CurrentRound, text);
			if (value.CurrentRound >= 9)
			{
				BeginPowerCutPhase(value);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"OnWireCut Exception: {arg}");
		}
	}

	public static void CancelSabotage(ExtPlayer player, uint sectorId)
	{
		if (Sessions.TryGetValue(sectorId, out SabotageSession value))
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null && characterData.UUID == value.OperatorUuid)
			{
				bool restoreActive = value.Phase == SabotagePhase.PowerCut || value.Phase == SabotagePhase.Shoot;
				FailSabotage(value, "Взлом отменён", restoreActive);
			}
		}
	}

	public static void OnOperatorDiedOrLeft(ExtPlayer player, string? reason = null)
	{
		try
		{
			if (player == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			SabotageSession sabotageSession = null;
			foreach (SabotageSession value in Sessions.Values)
			{
				if (value.OperatorUuid == characterData.UUID)
				{
					sabotageSession = value;
					break;
				}
			}
			if (sabotageSession != null)
			{
				FailSabotage(sabotageSession, string.IsNullOrWhiteSpace(reason) ? "Взлом провален — оператор выведен из строя!" : reason, restoreActive: true);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"OnOperatorDiedOrLeft Exception: {arg}");
		}
	}

	public static void OnOperatorLeftZone(ExtPlayer player, uint sectorId)
	{
		if (Sessions.TryGetValue(sectorId, out SabotageSession value))
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null && characterData.UUID == value.OperatorUuid && value.Phase == SabotagePhase.PowerCut)
			{
				FailSabotage(value, "Вы покинули зону взлома! Взлом провален!", restoreActive: true);
			}
		}
	}

	public static void OnCamShot(ExtPlayer player, uint sectorId)
	{
		try
		{
			if (!Sessions.TryGetValue(sectorId, out SabotageSession value) || value.Phase != SabotagePhase.Shoot)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null && characterData.UUID == value.OperatorUuid)
			{
				if (player.Position.DistanceTo(value.AirCamPos) > 120f)
				{
					Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Слишком далеко от камеры", 3000);
				}
				else if (DateTime.Now > value.PhaseEndsAt)
				{
					FailSabotage(value, "Время вышло! Питание восстановилось!", restoreActive: true);
				}
				else
				{
					CompleteSabotageSuccess(value);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"OnCamShot Exception: {arg}");
		}
	}

	private static void BeginPowerCutPhase(SabotageSession session)
	{
		try
		{
			StopWireTimers(session);
			session.Phase = SabotagePhase.PowerCut;
			session.PhaseEndsAt = DateTime.Now.AddSeconds(120.0);
			using ServerBD serverBD = ServerDb.OpenMain();
			CctvSectors cctvSectors = serverBD.CctvSectors.FirstOrDefault((CctvSectors s) => s.Id == session.SectorId);
			if (cctvSectors == null)
			{
				FailSabotage(session, "Камера не найдена", restoreActive: false);
				return;
			}
			if (CctvStateHelper.FromDb(cctvSectors.State) == CctvSectorState.PowerCut)
			{
				cctvSectors.State = CctvStateHelper.ToDb(CctvSectorState.Active);
				cctvSectors.BrokenAt = null;
				serverBD.Update(cctvSectors);
				Repository.ReloadCache();
				CctvWorldSync.SyncSector(session.SectorId);
			}
			CamerasHelper.NotifyCamerasDataChanged(null, broadcastAll: true);
			NotifyGovAttack(session.SectorId);
			ExtPlayer playerByUUID = Main.GetPlayerByUUID(session.OperatorUuid);
			if (playerByUUID != null && playerByUUID.IsCharacterData())
			{
				StopOperatorHackAnim(playerByUUID);
				ClientEvents.client_cctv_sabotageClose(playerByUUID);
				Vector3 sabotagePos = session.SabotagePos;
				if (sabotagePos != null)
				{
					ClientEvents.client_cctv_powerCutStart(playerByUUID, (int)session.SectorId, sabotagePos.X, sabotagePos.Y, sabotagePos.Z, 120);
				}
				Notify.Send(playerByUUID, NotifyType.Success, NotifyPosition.BottomCenter, "Идет процесс отключения резервного питания. Не покидайте зону взлома камеры.", 6000);
			}
			CloseAllSignalUis(session);
			session.PhaseTimerId = Timers.StartOnce($"cctv_powercut_{session.SectorId}", 120000, () =>
			{
				if (Sessions.TryGetValue(session.SectorId, out SabotageSession value) && value.Phase == SabotagePhase.PowerCut)
				{
					BeginShootPhase(value);
				}
			}, isnapitask: true);
			StartZoneAndSignalTicks(session);
		}
		catch (Exception arg)
		{
			Log.Write($"BeginPowerCutPhase Exception: {arg}");
		}
	}

	private static void BeginShootPhase(SabotageSession session)
	{
		try
		{
			StopPhaseTimerOnly(session);
			session.Phase = SabotagePhase.Shoot;
			session.PhaseEndsAt = DateTime.Now.AddSeconds(30.0);
			DestroyAirCamera(session);
			ExtPlayer playerByUUID = Main.GetPlayerByUUID(session.OperatorUuid);
			uint dimension = ((playerByUUID != null && playerByUUID.Exists) ? playerByUUID.Dimension : 0u);
			uint model = NAPI.Util.GetHashKey("prop_cctv_cam_05a");
			if (NeptuneEvo.Chars.Repository.ItemsInfo.TryGetValue(ItemId.CctvDamaged, out ItemsInfo value) && value.Model != 0)
			{
				model = value.Model;
			}
			Vector3 vector = session.SabotagePos + new Vector3(0f, 0f, 4.5f);
			session.AirCamPos = vector;
			try
			{
				session.AirCameraObject = NAPI.Object.CreateObject(model, vector, new Vector3(0f, 0f, 0f), byte.MaxValue, dimension);
				if (session.AirCameraObject != null && session.AirCameraObject.Exists)
				{
					session.AirCameraObject.SetSharedData("cctvAirCam", (int)session.SectorId);
				}
			}
			catch (Exception arg)
			{
				Log.Write($"BeginShootPhase CreateObject Exception: {arg}");
			}
			if (playerByUUID != null && playerByUUID.IsCharacterData())
			{
				Vector3 airCamPos = session.AirCamPos;
				Vector3 sabotagePos = session.SabotagePos;
				if (airCamPos != null && sabotagePos != null)
				{
					ClientEvents.client_cctv_shootPhaseStart(playerByUUID, (int)session.SectorId, airCamPos.X, airCamPos.Y, airCamPos.Z, sabotagePos.X, sabotagePos.Y, sabotagePos.Z, 30);
				}
				Notify.Send(playerByUUID, NotifyType.Warning, NotifyPosition.BottomCenter, "Резервное питание отключено. Скорее выстрелите в камеру!", 6000);
			}
			session.PhaseTimerId = Timers.StartOnce($"cctv_shoot_{session.SectorId}", 30000, () =>
			{
				if (Sessions.TryGetValue(session.SectorId, out SabotageSession value2) && value2.Phase == SabotagePhase.Shoot)
				{
					FailSabotage(value2, "Время вышло! Питание восстановилось!", restoreActive: true);
				}
			}, isnapitask: true);
		}
		catch (Exception arg2)
		{
			Log.Write($"BeginShootPhase Exception: {arg2}");
		}
	}

	private static void CompleteSabotageSuccess(SabotageSession session)
	{
		try
		{
			StopAllSessionTimers(session);
			DestroyAirCamera(session);
			Sessions.TryRemove(session.SectorId, out SabotageSession _);
			using ServerBD serverBD = ServerDb.OpenMain();
			CctvSectors cctvSectors = serverBD.CctvSectors.FirstOrDefault((CctvSectors s) => s.Id == session.SectorId);
			if (cctvSectors == null)
			{
				return;
			}
			cctvSectors.State = CctvStateHelper.ToDb(CctvSectorState.Broken);
			cctvSectors.BrokenAt = ServerTime.NowMsk;
			cctvSectors.SetupEndsAt = null;
			serverBD.Update(cctvSectors);
			SectorCooldowns[session.SectorId] = ServerTime.NowMsk.AddMinutes(30.0);
			GovInstallBlockedUntil[session.SectorId] = ServerTime.NowMsk.AddMinutes(10.0);
			ExtPlayer playerByUUID = Main.GetPlayerByUUID(session.OperatorUuid);
			if (playerByUUID != null && playerByUUID.IsCharacterData())
			{
				InventoryItemData dropItem = new InventoryItemData(0, ItemId.CctvDamaged, 1, "");
				Vector3 dropPos = session.SabotagePos + new Vector3(0.3f, 0.2f, 0.05f);
				ExtPlayer operatorPlayer = playerByUUID;
				if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					try
					{
						await NeptuneEvo.Inventory.Drop.Repository.PutToObjectAsync(operatorPlayer, dropItem, dropPos.X, dropPos.Y, dropPos.Z, 0f, 0f, 0f).ConfigureAwait(continueOnCapturedContext: false);
					}
					catch (Exception arg2)
					{
						Log.Write($"CompleteSabotageSuccess PutToObject Exception: {arg2}");
					}
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "CompleteSabotageSuccess", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Cctv\\CctvSabotageService.cs", 620) != TaskQueueAdmitResult.Accepted)
				{
					Log.Write("CctvSabotageService admit rejected");
				}
				ClientEvents.client_cctv_sabotagePhaseEnd(playerByUUID);
				Notify.Send(playerByUUID, NotifyType.Success, NotifyPosition.BottomCenter, "Камера сбита — подберите повреждённое оборудование с земли", 6000);
				CctvWorldSync.SyncPlayer(playerByUUID);
			}
			CloseAllSignalUis(session);
			LogSabotage(serverBD, session.SectorId, session.OperatorUuid, session.PartnerUuid, shotSuccess: true);
			Repository.ReloadCache();
			CctvWorldSync.SyncSector(session.SectorId);
			CamerasHelper.NotifyCamerasDataChanged(null, broadcastAll: true);
		}
		catch (Exception arg)
		{
			Log.Write($"CompleteSabotageSuccess Exception: {arg}");
		}
	}

	private static void FailSabotage(SabotageSession session, string? reason, bool restoreActive, bool electrocute = false)
	{
		StopAllSessionTimers(session);
		DestroyAirCamera(session);
		Sessions.TryRemove(session.SectorId, out SabotageSession _);
		SectorCooldowns[session.SectorId] = ServerTime.NowMsk.AddMinutes(10.0);
		try
		{
			using ServerBD serverBD = ServerDb.OpenMain();
			LogSabotage(serverBD, session.SectorId, session.OperatorUuid, session.PartnerUuid, shotSuccess: false);
			CctvSectors cctvSectors = serverBD.CctvSectors.FirstOrDefault((CctvSectors s) => s.Id == session.SectorId);
			if (cctvSectors != null)
			{
				CctvSectorState cctvSectorState = CctvStateHelper.FromDb(cctvSectors.State);
				if (restoreActive || cctvSectorState == CctvSectorState.PowerCut)
				{
					cctvSectors.State = CctvStateHelper.ToDb(CctvSectorState.Active);
					cctvSectors.BrokenAt = null;
					serverBD.Update(cctvSectors);
					Repository.ReloadCache();
					CctvWorldSync.SyncSector(session.SectorId);
				}
				CamerasHelper.NotifyCamerasDataChanged(null, broadcastAll: true);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"FailSabotage log Exception: {arg}");
		}
		string text = (string.IsNullOrWhiteSpace(reason) ? "Взлом провален!" : reason);
		ExtPlayer playerByUUID = Main.GetPlayerByUUID(session.OperatorUuid);
		if (playerByUUID != null && playerByUUID.IsCharacterData())
		{
			StopOperatorHackAnim(playerByUUID);
			if (electrocute)
			{
				ApplyWireFailShock(playerByUUID);
			}
			ClientEvents.client_cctv_wireFail(playerByUUID, text);
			ClientEvents.client_cctv_sabotageClose(playerByUUID);
			ClientEvents.client_cctv_sabotagePhaseEnd(playerByUUID);
			Notify.Send(playerByUUID, NotifyType.Error, NotifyPosition.BottomCenter, text, 5000);
		}
		CloseAllSignalUis(session);
	}

	private static void ApplyWireCuttersWearOnce(SabotageSession session, ExtPlayer player)
	{
		if (session != null && !session.CuttersDamaged && !(player == null))
		{
			session.CuttersDamaged = true;
			DamageWireCutters(player, 20);
		}
	}

	private static void RemoveScrewdriverSetOnce(SabotageSession session, ExtPlayer player)
	{
		try
		{
			if (session != null && !session.ScrewdriversRemoved && !(player == null))
			{
				CharacterData characterData = player.GetCharacterData();
				if (characterData != null && NeptuneEvo.Chars.Repository.isItem(player, "inventory", ItemId.ScrewdriverSet) != null)
				{
					session.ScrewdriversRemoved = true;
					NeptuneEvo.Chars.Repository.Remove(player, $"char_{characterData.UUID}", "inventory", ItemId.ScrewdriverSet);
					Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Набор отверток израсходован", 3500);
					CctvWorldSync.SyncPlayer(player);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"RemoveScrewdriverSetOnce Exception: {arg}");
		}
	}

	private static void ApplyWireFailShock(ExtPlayer player)
	{
		try
		{
			if (!(player == null) && player.IsCharacterData())
			{
				SessionData sessionData = player.GetSessionData();
				if (sessionData != null)
				{
					sessionData.TaserStunUntilMsk = ServerTime.NowMsk.AddSeconds(4.0);
				}
				int health = Math.Max(0, player.Health - 15);
				AnticheatTac.SetPlayerHealth(player, health);
				CharacterData characterData = player.GetCharacterData();
				if (characterData != null)
				{
					characterData.Health = health;
				}
				ClientEvents.client_cctv_wireShock(player, 4);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"ApplyWireFailShock Exception: {arg}");
		}
	}

	private static void NotifyGovAttack(uint sectorId)
	{
		try
		{
			string message = $"!{{#64B4FF}}Камера {sectorId} подверглась нападению!";
			Manager.sendFractionMessage(7, message, inChat: true);
			Manager.sendFractionMessage(9, message, inChat: true);
		}
		catch (Exception arg)
		{
			Log.Write($"NotifyGovAttack Exception: {arg}");
		}
	}

	public static void PlayWireCutSound(ExtPlayer player)
	{
		try
		{
			if (player == null || !player.Exists)
			{
				return;
			}
			int playerId = player.Value;
			int gen = player.SessionData?.SessionGeneration ?? 0;
			bool requireGen = player.SessionData != null;
			Trigger.SetMainTask(() =>
			{
				try
				{
					if (Trigger.TryResolvePlayer(playerId, gen, requireGen, out ExtPlayer player2))
					{
						Sounds.Play3d(player2.Position, 25f, $"cctv_wire_{player2.Value}_{ServerTime.NowMsk.Ticks}", "cloud/sound/minigames/radar/ckick.ogg", new SoundData
						{
							volume = 1.0,
							maxDistance = 25,
							fade = 80,
							looped = false,
							loop = false,
							dimension = (int)player2.Dimension,
							pannerAttr = new PannerAttr
							{
								panningModel = "HRTF",
								distanceModel = "inverse"
							},
							rolloffFactor = 2,
							refDistance = 5
						});
					}
				}
				catch (Exception arg2)
				{
					Log.Write($"PlayWireCutSound.play Exception: {arg2}");
				}
			}, "PlayWireCutSound", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Cctv\\CctvSabotageService.cs", 797);
		}
		catch (Exception arg)
		{
			Log.Write($"PlayWireCutSound Exception: {arg}");
		}
	}

	private static void DamageWireCutters(ExtPlayer player, int percentLoss)
	{
		try
		{
			if (!TryFindUsableWireCutters(player, out ItemStruct itemStruct) || itemStruct?.Item == null || itemStruct.Item.ItemId != ItemId.WireCutters)
			{
				return;
			}
			InventoryItemData item = itemStruct.Item;
			int num = ParseWireCuttersHp(item.Data);
			num = Math.Max(0, num - percentLoss);
			if (player.GetCharacterData() == null)
			{
				return;
			}
			if (num <= 0)
			{
				if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					await NeptuneEvo.Chars.Repository.RemoveIndexAsync(player, itemStruct.Location, itemStruct.Index).ConfigureAwait(continueOnCapturedContext: false);
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "DamageWireCutters", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Cctv\\CctvSabotageService.cs", 860) != TaskQueueAdmitResult.Accepted)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
				}
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Кусачки сломались", 4000);
				CctvWorldSync.SyncPlayer(player);
			}
			else
			{
				item.Data = num.ToString();
				NeptuneEvo.Chars.Repository.SetItemData(player, itemStruct.Location ?? "", itemStruct.Index, item, send: true);
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, $"Кусачки изношены: {num}%", 3500);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"DamageWireCutters Exception: {arg}");
		}
	}

	private static bool TryFindUsableWireCutters(ExtPlayer player, out ItemStruct? found)
	{
		found = null;
		try
		{
			if (player == null)
			{
				return false;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return false;
			}
			string key = $"char_{characterData.UUID}";
			if (!NeptuneEvo.Chars.Repository.ItemsData.TryGetValue(key, out ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>> value) || value == null)
			{
				return false;
			}
			if (TryScanWireCuttersLocation(value, "inventory", out found))
			{
				return true;
			}
			if (TryScanWireCuttersLocation(value, "fastSlots", out found))
			{
				return true;
			}
			InventoryItemData itemData = NeptuneEvo.Chars.Repository.GetItemData(player, "accessories", 8);
			if (itemData != null && itemData.ItemId == ItemId.Bag && itemData.SqlId > 0)
			{
				string key2 = $"backpack_{itemData.SqlId}";
				if (NeptuneEvo.Chars.Repository.ItemsData.TryGetValue(key2, out ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>> value2) && value2 != null && TryScanWireCuttersLocation(value2, "backpack", out found))
				{
					return true;
				}
			}
			return false;
		}
		catch (Exception arg)
		{
			Log.Write($"TryFindUsableWireCutters Exception: {arg}");
			found = null;
			return false;
		}
	}

	private static bool TryScanWireCuttersLocation(ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>> locations, string locationKey, out ItemStruct? found)
	{
		found = null;
		if (locations == null || !locations.TryGetValue(locationKey, out ConcurrentDictionary<int, InventoryItemData> value) || value == null)
		{
			return false;
		}
		foreach (KeyValuePair<int, InventoryItemData> item in value)
		{
			InventoryItemData value2 = item.Value;
			if (value2 != null && value2.ItemId == ItemId.WireCutters && ParseWireCuttersHp(value2.Data) > 0)
			{
				found = new ItemStruct(locationKey, item.Key, value2);
				return true;
			}
		}
		return false;
	}

	private static int ParseWireCuttersHp(string? data)
	{
		if (string.IsNullOrWhiteSpace(data))
		{
			return 100;
		}
		if (int.TryParse(data.Trim(), out var result))
		{
			return Math.Min(100, Math.Max(0, result));
		}
		string[] array = data.Split('_');
		if (array.Length >= 2 && int.TryParse(array[^1], out var result2))
		{
			return Math.Min(100, Math.Max(0, result2));
		}
		return 100;
	}

	private static void StopOperatorHackAnim(ExtPlayer player)
	{
		if (player == null || !player.IsCharacterData())
		{
			return;
		}
		try
		{
			Trigger.StopAnimation(player);
		}
		catch
		{
		}
	}

	private static void DestroyAirCamera(SabotageSession session)
	{
		try
		{
			if (session.AirCameraObject != null && session.AirCameraObject.Exists)
			{
				session.AirCameraObject.Delete();
			}
		}
		catch
		{
		}
		session.AirCameraObject = null;
	}

	private static bool ValidatePartnerInRange(SabotageSession session, out string? error)
	{
		error = null;
		ExtPlayer playerByUUID = Main.GetPlayerByUUID(session.OperatorUuid);
		if (playerByUUID == null || !playerByUUID.IsCharacterData())
		{
			error = "Оператор отключился";
			return false;
		}
		foreach (ExtPlayer player in NeptuneEvo.Character.Repository.GetPlayers())
		{
			if (!(player == null) && player.IsCharacterData() && !(player == playerByUUID))
			{
				FractionMemberData fractionMemberData = player.GetFractionMemberData();
				if (fractionMemberData != null && fractionMemberData.Id == session.OperatorFractionId && TryAuthorizeGang(player, out string _) && playerByUUID.Position.DistanceTo(player.Position) <= 15f)
				{
					return true;
				}
			}
		}
		error = "Напарник слишком далеко";
		return false;
	}

	private static void StartWireTimers(SabotageSession session)
	{
		if (!ValidatePartnerInRange(session, out string error))
		{
			FailSabotage(session, error, restoreActive: false, electrocute: true);
			return;
		}
		StopWireTimers(session);
		if (string.IsNullOrEmpty(session.CurrentLight))
		{
			session.CurrentLight = PickRandomLight();
		}
		SyncSignalRadius(session);
		ExtPlayer playerByUUID = Main.GetPlayerByUUID(session.OperatorUuid);
		if (playerByUUID != null && playerByUUID.IsCharacterData())
		{
			int value = Math.Max(1, (int)Math.Ceiling((session.GameEndsAt - DateTime.Now).TotalSeconds));
			ClientEvents.client_cctv_sabotagePhase(playerByUUID, session.CurrentRound + 1, value);
		}
		session.LightCycleTimerId = Timers.Start($"cctv_light_{session.SectorId}", 3000, () =>
		{
			if (Sessions.TryGetValue(session.SectorId, out SabotageSession value2) && value2.Phase == SabotagePhase.Wire)
			{
				if (!ValidatePartnerInRange(value2, out string error2))
				{
					FailSabotage(value2, error2, restoreActive: false, electrocute: true);
				}
				else
				{
					value2.LightCycleIndex++;
					value2.CurrentLight = PickRandomLight();
					PushLightToViewers(value2);
				}
			}
		}, isnapitask: true);
		int interval = Math.Max(1000, (int)(session.GameEndsAt - DateTime.Now).TotalMilliseconds);
		session.GameTimerId = Timers.StartOnce($"cctv_game_{session.SectorId}", interval, () =>
		{
			if (Sessions.TryGetValue(session.SectorId, out SabotageSession value2) && value2.Phase == SabotagePhase.Wire)
			{
				FailSabotage(value2, "Время вышло! Взлом провален!", restoreActive: false, electrocute: true);
			}
		}, isnapitask: true);
		StartZoneAndSignalTicks(session);
	}

	private static void StartZoneAndSignalTicks(SabotageSession session)
	{
		if (!string.IsNullOrEmpty(session.ZoneCheckTimerId))
		{
			return;
		}
		session.ZoneCheckTimerId = Timers.Start($"cctv_zone_{session.SectorId}", 1000, () =>
		{
			if (Sessions.TryGetValue(session.SectorId, out SabotageSession value))
			{
				if (value.Phase == SabotagePhase.PowerCut)
				{
					ExtPlayer playerByUUID = Main.GetPlayerByUUID(value.OperatorUuid);
					if (playerByUUID == null || !playerByUUID.IsCharacterData())
					{
						FailSabotage(value, "Оператор отключился", restoreActive: true);
						return;
					}
					if (playerByUUID.Position.DistanceTo(value.SabotagePos) > 4f)
					{
						FailSabotage(value, "Вы покинули зону взлома! Взлом провален!", restoreActive: true);
						return;
					}
				}
				if (value.Phase == SabotagePhase.Wire)
				{
					SyncSignalRadius(value);
				}
			}
		}, isnapitask: true);
	}

	private static void SyncSignalRadius(SabotageSession session)
	{
		string text = session.CurrentLight ?? "red";
		HashSet<int> hashSet = new HashSet<int>();
		foreach (ExtPlayer player in NeptuneEvo.Character.Repository.GetPlayers())
		{
			if (player == null || !player.IsCharacterData())
			{
				continue;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || characterData.UUID == session.OperatorUuid)
			{
				continue;
			}
			FractionMemberData fractionMemberData = player.GetFractionMemberData();
			if (fractionMemberData != null && fractionMemberData.Id == session.OperatorFractionId && TryAuthorizeGang(player, out string _) && !(player.Position.DistanceTo(session.SabotagePos) > 10f))
			{
				hashSet.Add(characterData.UUID);
				if (!session.SignalViewers.Contains(characterData.UUID))
				{
					ClientEvents.client_cctv_sabotagePartnerOpen(player, EventJson.Of(new ClientcctvSabotagePartnerOpenA0Payload
					{
						sectorId = session.SectorId,
						rounds = 9,
						initialLight = text,
						gameSeconds = 240
					}));
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Следите за светофором и подсказывайте напарнику", 4000);
				}
				else
				{
					ClientEvents.client_cctv_sabotageSignal(player, text);
				}
			}
		}
		foreach (int item in session.SignalViewers.ToList())
		{
			if (!hashSet.Contains(item))
			{
				ExtPlayer playerByUUID = Main.GetPlayerByUUID(item);
				if (playerByUUID != null && playerByUUID.IsCharacterData())
				{
					ClientEvents.client_cctv_sabotagePartnerClose(playerByUUID);
					ClientEvents.client_cctv_sabotageSignal(playerByUUID, "off");
				}
				session.SignalViewers.Remove(item);
			}
		}
		foreach (int item2 in hashSet)
		{
			session.SignalViewers.Add(item2);
		}
	}

	private static void PushLightToViewers(SabotageSession session)
	{
		string a = session.CurrentLight ?? "red";
		foreach (int item in session.SignalViewers.ToList())
		{
			ExtPlayer playerByUUID = Main.GetPlayerByUUID(item);
			if (playerByUUID != null && playerByUUID.IsCharacterData())
			{
				ClientEvents.client_cctv_sabotageSignal(playerByUUID, a);
			}
		}
	}

	private static void NotifyNearbyFaction(SabotageSession session, string message, bool openSignalUi)
	{
		foreach (ExtPlayer player in NeptuneEvo.Character.Repository.GetPlayers())
		{
			if (player == null || !player.IsCharacterData())
			{
				continue;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || characterData.UUID == session.OperatorUuid)
			{
				continue;
			}
			FractionMemberData fractionMemberData = player.GetFractionMemberData();
			if (fractionMemberData != null && fractionMemberData.Id == session.OperatorFractionId && TryAuthorizeGang(player, out string _) && !(player.Position.DistanceTo(session.SabotagePos) > 10f))
			{
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, message, 5000);
				if (openSignalUi)
				{
					ClientEvents.client_cctv_sabotagePartnerOpen(player, EventJson.Of(new ClientcctvSabotagePartnerOpenA0Payload
					{
						sectorId = session.SectorId,
						rounds = 9,
						initialLight = session.CurrentLight,
						gameSeconds = 240
					}));
					session.SignalViewers.Add(characterData.UUID);
				}
			}
		}
	}

	private static void CloseAllSignalUis(SabotageSession session)
	{
		foreach (int item in session.SignalViewers.ToList())
		{
			ExtPlayer playerByUUID = Main.GetPlayerByUUID(item);
			if (playerByUUID != null && playerByUUID.IsCharacterData())
			{
				ClientEvents.client_cctv_sabotagePartnerClose(playerByUUID);
				ClientEvents.client_cctv_sabotageSignal(playerByUUID, "off");
			}
		}
		session.SignalViewers.Clear();
		ExtPlayer playerByUUID2 = Main.GetPlayerByUUID(session.PartnerUuid);
		if (playerByUUID2 != null && playerByUUID2.IsCharacterData())
		{
			ClientEvents.client_cctv_sabotagePartnerClose(playerByUUID2);
			ClientEvents.client_cctv_sabotageSignal(playerByUUID2, "off");
		}
	}

	private static void StopPhaseTimerOnly(SabotageSession session)
	{
		if (!string.IsNullOrEmpty(session.PhaseTimerId))
		{
			try
			{
				Timers.Stop(session.PhaseTimerId);
			}
			catch
			{
			}
			session.PhaseTimerId = null;
		}
	}

	private static void StopWireTimers(SabotageSession session)
	{
		if (!string.IsNullOrEmpty(session.LightCycleTimerId))
		{
			try
			{
				Timers.Stop(session.LightCycleTimerId);
			}
			catch
			{
			}
			session.LightCycleTimerId = null;
		}
		if (!string.IsNullOrEmpty(session.GameTimerId))
		{
			try
			{
				Timers.Stop(session.GameTimerId);
			}
			catch
			{
			}
			session.GameTimerId = null;
		}
	}

	private static void StopAllSessionTimers(SabotageSession session)
	{
		StopWireTimers(session);
		StopPhaseTimerOnly(session);
		if (!string.IsNullOrEmpty(session.ZoneCheckTimerId))
		{
			try
			{
				Timers.Stop(session.ZoneCheckTimerId);
			}
			catch
			{
			}
			session.ZoneCheckTimerId = null;
		}
		if (!string.IsNullOrEmpty(session.SignalRadiusTimerId))
		{
			try
			{
				Timers.Stop(session.SignalRadiusTimerId);
			}
			catch
			{
			}
			session.SignalRadiusTimerId = null;
		}
	}

	private static string PickRandomLight()
	{
		lock (LightRng)
		{
			return AllWireColors[LightRng.Next(AllWireColors.Length)];
		}
	}

	private static string MapLightToWire(string? light)
	{
		return light?.ToLowerInvariant() switch
		{
			"red" => "red", 
			"yellow" => "yellow", 
			"green" => "green", 
			_ => "green", 
		};
	}

	private static ExtPlayer? FindNearestGangPartner(ExtPlayer player)
	{
		ExtPlayer result = null;
		float num = 15f;
		FractionMemberData fractionMemberData = player.GetFractionMemberData();
		if (fractionMemberData == null)
		{
			return null;
		}
		foreach (ExtPlayer player2 in NeptuneEvo.Character.Repository.GetPlayers())
		{
			if (player2 == null || !player2.IsCharacterData() || player2 == player || !TryAuthorizeGang(player2, out string _))
			{
				continue;
			}
			FractionMemberData fractionMemberData2 = player2.GetFractionMemberData();
			if (fractionMemberData2 != null && fractionMemberData2.Id == fractionMemberData.Id)
			{
				float num2 = player.Position.DistanceTo(player2.Position);
				if (!(num2 >= num))
				{
					num = num2;
					result = player2;
				}
			}
		}
		return result;
	}

	private static bool TryAuthorizeGang(ExtPlayer player, out string? error)
	{
		error = null;
		FractionMemberData fractionMemberData = player.GetFractionMemberData();
		if (fractionMemberData == null)
		{
			error = "Вы не состоите во фракции";
			return false;
		}
		if (!IsCrimeFraction(fractionMemberData.Id))
		{
			error = "Доступно только криминальным фракциям";
			return false;
		}
		return true;
	}

	public static bool IsCrimeFraction(int fractionId)
	{
		if (!Manager.FractionTypes.TryGetValue(fractionId, out var value))
		{
			return false;
		}
		if (value != FractionsType.Gangs)
		{
			return value == FractionsType.Mafia;
		}
		return true;
	}

	public static bool CanSeeSabotageMarkers(ExtPlayer player)
	{
		if (player == null || !player.Exists || !player.IsCharacterData())
		{
			return false;
		}
		if (!TryAuthorizeGang(player, out string _))
		{
			return false;
		}
		ItemStruct found;
		return TryFindUsableWireCutters(player, out found);
	}

	private static void LogSabotage(ServerBD db, uint sectorId, int operatorUuid, int partnerUuid, bool shotSuccess)
	{
		try
		{
			db.Insert(new CctvSabotageLogs
			{
				SectorId = sectorId,
				OperatorUuid = operatorUuid,
				PartnerUuid = partnerUuid,
				Success = shotSuccess,
				CreatedAt = ServerTime.NowMsk
			});
		}
		catch (Exception arg)
		{
			Log.Write($"LogSabotage Exception: {arg}");
		}
	}
}
