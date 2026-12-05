using System;
using System.Collections.Concurrent;
using System.Linq;
using Database;
using GTANetworkAPI;
using LinqToDB;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Fractions.Table.Modules;
using NeptuneEvo.Handles;
using NeptuneEvo.Utils;
using Redage.SDK;

namespace NeptuneEvo.Fractions.Cctv;

public static class CctvInstallService
{
	private static readonly nLog Log = new nLog("Fractions.Cctv.Install");

	private static readonly ConcurrentDictionary<int, uint> InstallByPlayer = new ConcurrentDictionary<int, uint>();

	private static readonly ConcurrentDictionary<uint, string> InstallProgressTimers = new ConcurrentDictionary<uint, string>();

	private static readonly ConcurrentDictionary<uint, string> SetupTimers = new ConcurrentDictionary<uint, string>();

	public static bool TryStartInstall(ExtPlayer player, uint sectorId, bool isReinstall)
	{
		try
		{
			if (!AccessHelper.TryAuthorizeInstall(player, out string error))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, error ?? "", 4000);
				return false;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return false;
			}
			if (InstallByPlayer.ContainsKey(characterData.UUID))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы уже устанавливаете камеру", 4000);
				return false;
			}
			using ServerBD serverBD = ServerDb.OpenMain();
			CctvSectors cctvSectors = serverBD.CctvSectors.FirstOrDefault((CctvSectors s) => s.Id == sectorId && s.Enabled);
			if (cctvSectors == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Слот не найден", 3000);
				return false;
			}
			CctvSectorState cctvSectorState = CctvStateHelper.FromDb(cctvSectors.State);
			if (isReinstall)
			{
				if (CctvSabotageService.IsGovInstallBlocked(sectorId))
				{
					Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Камера недавно атакована — подождите перед установкой (~10 мин)", 5000);
					return false;
				}
				if (cctvSectorState != CctvSectorState.Broken)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Переустановка доступна только для сломанных камер", 4000);
					return false;
				}
			}
			else if (cctvSectorState != CctvSectorState.Slot)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Слот уже занят или недоступен", 4000);
				return false;
			}
			CctvSlotPoints cctvSlotPoints = CctvPointsJsonHelper.FromRow(cctvSectors);
			if (!CctvPointsJsonHelper.IsSlotComplete(cctvSlotPoints))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Слот не настроен администратором (dome/sabotage/view)", 5000);
				return false;
			}
			if (CountActive(serverBD) >= 20)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"Достигнут лимит камер ({20})", 4000);
				return false;
			}
			if (NeptuneEvo.Chars.Repository.isItem(player, "inventory", ItemId.CctvSpeedCamera) == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Нужна камера контроля скорости", 4000);
				return false;
			}
			NeptuneEvo.Chars.Repository.Remove(player, $"char_{characterData.UUID}", "inventory", ItemId.CctvSpeedCamera);
			cctvSectors.State = CctvStateHelper.ToDb(CctvSectorState.Installing);
			cctvSectors.InstallStartedAt = ServerTime.NowMsk;
			cctvSectors.InstalledByUuid = characterData.UUID;
			cctvSectors.SetupEndsAt = null;
			cctvSectors.BrokenAt = null;
			serverBD.Update(cctvSectors);
			InstallByPlayer[characterData.UUID] = sectorId;
			CctvVec3 sabotage = cctvSlotPoints.Sabotage;
			if (sabotage != null)
			{
				ClientEvents.client_cctv_installStart(player, (int)sectorId, sabotage.X, sabotage.Y, sabotage.Z, 120);
			}
			Repository.ReloadCache();
			CctvWorldSync.SyncSector(sectorId);
			CamerasHelper.NotifyCamerasDataChanged(player, broadcastAll: true);
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Приезжайте на маркер и дождитесь установки камеры", 5000);
			return true;
		}
		catch (Exception arg)
		{
			Log.Write($"TryStartInstall Exception: {arg}");
			return false;
		}
	}

	public static void TryCancelInstall(ExtPlayer player)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData != null && InstallByPlayer.TryRemove(characterData.UUID, out var value))
		{
			ResetInstallingSector(value, revertToSlot: true);
			ClientEvents.client_cctv_installCancel(player);
			Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Установка отменена", 3000);
		}
	}

	public static void OnPlayerDisconnected(ExtPlayer player)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData != null && InstallByPlayer.TryRemove(characterData.UUID, out var value))
		{
			ResetInstallingSector(value, revertToSlot: true);
		}
	}

	public static void OnInstallProgressComplete(ExtPlayer player, uint sectorId)
	{
		try
		{
			if (!AccessHelper.TryAuthorizeInstall(player, out string _))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || !InstallByPlayer.TryGetValue(characterData.UUID, out var value) || value != sectorId)
			{
				return;
			}
			using ServerBD serverBD = ServerDb.OpenMain();
			CctvSectors cctvSectors = serverBD.CctvSectors.FirstOrDefault((CctvSectors s) => s.Id == sectorId);
			if (cctvSectors == null || CctvStateHelper.FromDb(cctvSectors.State) != CctvSectorState.Installing)
			{
				return;
			}
			CctvVec3 sabotage = CctvPointsJsonHelper.FromRow(cctvSectors).Sabotage;
			if (sabotage == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы должны находиться у маркера установки", 4000);
				return;
			}
			Vector3 vector = new Vector3(sabotage.X, sabotage.Y, sabotage.Z);
			float num = player.Position.X - vector.X;
			float num2 = player.Position.Y - vector.Y;
			if (Math.Sqrt(num * num + num2 * num2) > 1.5 || Math.Abs(player.Position.Z - vector.Z) > 2.5f)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы должны стоять на маркере установки", 4000);
				return;
			}
			DateTime dateTime = ServerTime.NowMsk.AddMinutes(10.0);
			cctvSectors.State = CctvStateHelper.ToDb(CctvSectorState.Setup);
			cctvSectors.SetupEndsAt = dateTime;
			serverBD.Update(cctvSectors);
			InstallByPlayer.TryRemove(characterData.UUID, out var _);
			ClientEvents.client_cctv_installDone(player);
			ScheduleSetupComplete(sectorId, dateTime);
			Repository.ReloadCache();
			CctvWorldSync.SyncSector(sectorId);
			CamerasHelper.NotifyCamerasDataChanged(player, broadcastAll: true);
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Камера установлена. Настройка: {10} мин", 5000);
		}
		catch (Exception arg)
		{
			Log.Write($"OnInstallProgressComplete Exception: {arg}");
		}
	}

	public static void TickSetupTimers()
	{
		DateTime now = ServerTime.NowMsk;
		if (!Repository.GetAllSectors().Any((CctvSectorData s) => s.Enabled && s.State == CctvSectorState.Setup && s.SetupEndsAt <= now))
		{
			return;
		}
		try
		{
			using ServerBD serverBD = ServerDb.OpenMain();
			foreach (uint item in (from s in serverBD.CctvSectors
				where s.Enabled && s.State == "setup" && s.SetupEndsAt != null && s.SetupEndsAt <= now
				select s.Id).ToList())
			{
				CompleteSetup(item);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"TickSetupTimers Exception: {arg}");
		}
	}

	private static void CompleteSetup(uint sectorId)
	{
		try
		{
			using ServerBD serverBD = ServerDb.OpenMain();
			CctvSectors cctvSectors = serverBD.CctvSectors.FirstOrDefault((CctvSectors s) => s.Id == sectorId);
			if (cctvSectors == null || !cctvSectors.Enabled || CctvStateHelper.FromDb(cctvSectors.State) != CctvSectorState.Setup || !cctvSectors.SetupEndsAt.HasValue || cctvSectors.SetupEndsAt > ServerTime.NowMsk)
			{
				return;
			}
			cctvSectors.State = CctvStateHelper.ToDb(CctvSectorState.Active);
			cctvSectors.SetupEndsAt = null;
			serverBD.Update(cctvSectors);
			if (SetupTimers.TryRemove(sectorId, out string value) && !string.IsNullOrEmpty(value))
			{
				try
				{
					Timers.Stop(value);
				}
				catch
				{
				}
			}
			Repository.ReloadCache();
			CctvWorldSync.SyncSector(sectorId);
			CamerasHelper.NotifyCamerasDataChanged(null, broadcastAll: true);
		}
		catch (Exception arg)
		{
			Log.Write($"CompleteSetup Exception: {arg}");
		}
	}

	private static void ScheduleSetupComplete(uint sectorId, DateTime setupEnds)
	{
		if (SetupTimers.TryRemove(sectorId, out string value) && !string.IsNullOrEmpty(value))
		{
			try
			{
				Timers.Stop(value);
			}
			catch
			{
			}
		}
		int interval = Math.Max(1000, (int)(setupEnds - ServerTime.NowMsk).TotalMilliseconds);
		string text = Timers.StartOnce($"cctv_setup_{sectorId}", interval, () =>
		{
			CompleteSetup(sectorId);
		}, isnapitask: true);
		if (text != null)
		{
			SetupTimers[sectorId] = text;
		}
	}

	private static void ResetInstallingSector(uint sectorId, bool revertToSlot)
	{
		try
		{
			using ServerBD serverBD = ServerDb.OpenMain();
			CctvSectors cctvSectors = serverBD.CctvSectors.FirstOrDefault((CctvSectors s) => s.Id == sectorId);
			if (cctvSectors == null || CctvStateHelper.FromDb(cctvSectors.State) != CctvSectorState.Installing)
			{
				return;
			}
			if (revertToSlot && cctvSectors.InstalledByUuid.HasValue)
			{
				ExtPlayer playerByUUID = Main.GetPlayerByUUID(cctvSectors.InstalledByUuid.Value);
				if (playerByUUID != null && playerByUUID.IsCharacterData())
				{
					CharacterData characterData = playerByUUID.GetCharacterData();
					if (characterData != null)
					{
						NeptuneEvo.Chars.Repository.AddNewItem(playerByUUID, $"char_{characterData.UUID}", "inventory", ItemId.CctvSpeedCamera);
					}
				}
			}
			cctvSectors.State = (revertToSlot ? CctvStateHelper.ToDb(CctvSectorState.Slot) : CctvStateHelper.ToDb(CctvSectorState.Broken));
			cctvSectors.InstallStartedAt = null;
			cctvSectors.InstalledByUuid = null;
			serverBD.Update(cctvSectors);
			Repository.ReloadCache();
			CctvWorldSync.SyncSector(sectorId);
			CamerasHelper.NotifyCamerasDataChanged(null, broadcastAll: true);
		}
		catch (Exception arg)
		{
			Log.Write($"ResetInstallingSector Exception: {arg}");
		}
	}

	public static int CountActive(ServerBD db)
	{
		return db.CctvSectors.Count((CctvSectors s) => s.Enabled && (s.State == "installing" || s.State == "setup" || s.State == "active"));
	}
}
