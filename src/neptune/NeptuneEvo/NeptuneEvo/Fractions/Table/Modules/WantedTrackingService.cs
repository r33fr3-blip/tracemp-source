using System;
using System.Collections.Concurrent;
using System.Linq;
using GTANetworkAPI;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Debugs;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Fractions.Table.Logs;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Table.Hub;
using Redage.SDK;

namespace NeptuneEvo.Fractions.Table.Modules;

public static class WantedTrackingService
{
	private const int BlipUpdateIntervalMs = 15000;

	private static readonly ConcurrentDictionary<int, WantedTrackSession> ActiveByTrackerUuid = new ConcurrentDictionary<int, WantedTrackSession>();

	public static bool HasDatabaseModule(int fractionId)
	{
		string[] fractionCategories = NeptuneEvo.Table.Hub.Repository.GetFractionCategories(fractionId);
		if (fractionCategories != null)
		{
			return fractionCategories.Contains("database");
		}
		return false;
	}

	public static bool IsTracking(int trackerUuid, int targetUuid)
	{
		if (ActiveByTrackerUuid.TryGetValue(trackerUuid, out WantedTrackSession value))
		{
			return value.TargetUuid == targetUuid;
		}
		return false;
	}

	public static bool IsTrackingAny(int trackerUuid)
	{
		return ActiveByTrackerUuid.ContainsKey(trackerUuid);
	}

	public static void StartTracking(ExtPlayer tracker, int targetUuid)
	{
		try
		{
			if (!Trigger.IsOnMainThread)
			{
				int trackerId = tracker?.Value ?? (-1);
				int generation = (tracker?.GetSessionData()?.SessionGeneration).GetValueOrDefault();
				Trigger.SetMainTask(() =>
				{
					if (Trigger.TryGetPlayerGeneration(trackerId, generation, out ExtPlayer player))
					{
						StartTracking(player, targetUuid);
					}
				}, "StartTracking", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Table\\Modules\\WantedTrackingService.cs", 54);
			}
			else
			{
				if (tracker == null || !tracker.IsCharacterData())
				{
					return;
				}
				FractionMemberData fractionMemberData = tracker.GetFractionMemberData();
				if (fractionMemberData == null)
				{
					return;
				}
				if (!HasDatabaseModule(fractionMemberData.Id))
				{
					Notify.Send(tracker, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно прав", 3000);
					return;
				}
				int trackerUuid = tracker.GetUUID();
				if (trackerUuid == targetUuid)
				{
					return;
				}
				ExtPlayer playerByUUID = Main.GetPlayerByUUID(targetUuid);
				if (playerByUUID == null || !playerByUUID.IsCharacterData())
				{
					Notify.Send(tracker, NotifyType.Error, NotifyPosition.BottomCenter, "Игрок не в сети — отслеживание недоступно", 3000);
					return;
				}
				CharacterData characterData = playerByUUID.GetCharacterData();
				if (characterData?.WantedLVL == null || characterData.WantedLVL.Level <= 0)
				{
					Notify.Send(tracker, NotifyType.Error, NotifyPosition.BottomCenter, "У игрока нет активного розыска", 3000);
					return;
				}
				StopTracking(trackerUuid, notify: false);
				string text = playerByUUID.GetName().Replace('_', ' ');
				string a = "Розыск: " + text;
				Vector3 position = playerByUUID.Position;
				WantedTrackSession value = new WantedTrackSession
				{
					TrackerUuid = trackerUuid,
					TargetUuid = targetUuid,
					BlipTimerId = Timers.Start($"wanted_track_blip_{trackerUuid}", 15000, () =>
					{
						BlipUpdateTick(trackerUuid);
					}, isnapitask: true)
				};
				ActiveByTrackerUuid[trackerUuid] = value;
				ClientEvents.wantedTrack_blip_create(tracker, position.X, position.Y, position.Z, a);
				Notify.Send(tracker, NotifyType.Success, NotifyPosition.BottomCenter, "Отслеживание: " + text, 3000);
				NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(tracker, FractionLogsType.Su, $"Отслеживание (iPad): {text} #{targetUuid}");
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	public static void StopTracking(int trackerUuid, bool notify = true, string? notifyMessage = null)
	{
		try
		{
			if (!Trigger.IsOnMainThread)
			{
				Trigger.SetMainTask(() =>
				{
					StopTracking(trackerUuid, notify, notifyMessage);
				}, "StopTracking", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Table\\Modules\\WantedTrackingService.cs", 134);
			}
			else
			{
				if (!ActiveByTrackerUuid.TryRemove(trackerUuid, out WantedTrackSession value))
				{
					return;
				}
				if (!string.IsNullOrEmpty(value.BlipTimerId))
				{
					Timers.Stop(value.BlipTimerId);
				}
				ExtPlayer playerByUUID = Main.GetPlayerByUUID(trackerUuid);
				if (playerByUUID != null && Main.SafeEntityExists(playerByUUID))
				{
					ClientEvents.wantedTrack_blip_remove(playerByUUID);
					if (notify)
					{
						Notify.Send(playerByUUID, NotifyType.Info, NotifyPosition.BottomCenter, notifyMessage ?? "Отслеживание прекращено", 3000);
					}
				}
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	public static void StopTrackingForTarget(int targetUuid, string? reason = null)
	{
		if (!Trigger.IsOnMainThread)
		{
			Trigger.SetMainTask(() =>
			{
				StopTrackingForTarget(targetUuid, reason);
			}, "StopTrackingForTarget", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Table\\Modules\\WantedTrackingService.cs", 165);
			return;
		}
		foreach (int item in ActiveByTrackerUuid.Keys.ToList())
		{
			if (ActiveByTrackerUuid.TryGetValue(item, out WantedTrackSession value) && value.TargetUuid == targetUuid)
			{
				StopTracking(item, notify: true, reason ?? "Розыск снят — отслеживание прекращено");
			}
		}
	}

	public static void OnPlayerDisconnect(ExtPlayer player)
	{
		try
		{
			if (!(player == null))
			{
				int uUID = player.GetUUID();
				StopTracking(uUID, notify: false);
				StopTrackingForTarget(uUID, "Цель вышла из сети");
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	private static void BlipUpdateTick(int trackerUuid)
	{
		if (!Trigger.IsOnMainThread)
		{
			Trigger.SetMainTask(() =>
			{
				BlipUpdateTick(trackerUuid);
			}, "BlipUpdateTick", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Table\\Modules\\WantedTrackingService.cs", 203);
			return;
		}
		try
		{
			if (!ActiveByTrackerUuid.TryGetValue(trackerUuid, out WantedTrackSession value))
			{
				return;
			}
			ExtPlayer playerByUUID = Main.GetPlayerByUUID(value.TargetUuid);
			if (playerByUUID == null || !Main.SafeEntityExists(playerByUUID) || !playerByUUID.IsCharacterData())
			{
				StopTracking(trackerUuid, notify: true, "Цель вышла из сети");
				return;
			}
			CharacterData characterData = playerByUUID.GetCharacterData();
			if (characterData?.WantedLVL == null || characterData.WantedLVL.Level <= 0)
			{
				StopTracking(trackerUuid, notify: true, "Розыск снят — отслеживание прекращено");
				return;
			}
			ExtPlayer playerByUUID2 = Main.GetPlayerByUUID(trackerUuid);
			if (playerByUUID2 == null || !Main.SafeEntityExists(playerByUUID2))
			{
				StopTracking(trackerUuid, notify: false);
				return;
			}
			Vector3 position = playerByUUID.Position;
			ClientEvents.wantedTrack_blip_update(playerByUUID2, position.X, position.Y, position.Z);
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}
}
