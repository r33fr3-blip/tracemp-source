using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Debugs;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Handles;
using NeptuneEvo.Organizations.FamilyZones;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Table.Models;
using NeptuneEvo.Table.Models.Payloads;
using NeptuneEvo.Utils;
using NeptuneEvo.World.War;
using NeptuneEvo.World.War.Models;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Fractions.Table.Modules;

public static class CaptureMapHelper
{
	private static readonly string[] DefaultCalibres = new string[3] { "9mm", "7.62", "12.7mm" };

	private static readonly ConcurrentDictionary<int, HashSet<int>> ReadGangNotificationIds = new ConcurrentDictionary<int, HashSet<int>>();

	public static void LoadFamilyAsync(ExtPlayer player, OrganizationData organizationData)
	{
		FamilyCaptureMap.LoadFamilyAsync(player, organizationData);
	}

	public static void LoadFractionAsync(ExtPlayer player, FractionData fractionData)
	{
		Trigger.SetTask(() =>
		{
			try
			{
				GangHitman.GetDailyStatsText();
				object value = BuildGangPayload(player, fractionData);
				ClientEvents.client_frac_main_captureMapInit(player, JsonConvert.SerializeObject(value));
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
		}, "LoadFractionAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Table\\Modules\\CaptureMapHelper.cs", 81);
	}

	public static void HandleAction(ExtPlayer player, OrganizationData organizationData, string action, string payload)
	{
		FamilyCaptureMap.HandleAction(player, organizationData, action, payload);
	}

	public static void HandleFractionAction(ExtPlayer player, FractionData fractionData, string action, string payload)
	{
		switch (action)
		{
		case "fetchBeatMembers":
			CaptureMapGangActions.FetchBeatMembers(player, fractionData);
			return;
		case "fetchWarInfo":
			CaptureMapGangActions.FetchWarInfo(player, fractionData, payload);
			return;
		case "fetchCaptureHistory":
			GangCaptureHistory.FetchHistory(player, fractionData);
			return;
		case "fetchCaptureDetails":
			GangCaptureHistory.FetchDetails(player, fractionData, payload);
			return;
		case "saveEditedAttack":
			if (!CaptureMapGangActions.SaveEditedAttack(player, fractionData, payload))
			{
				return;
			}
			break;
		case "planAttack":
			if (!CaptureMapGangActions.HandlePlanAttack(player, fractionData, payload))
			{
				return;
			}
			break;
		case "cancelWar":
			if (!CaptureMapGangActions.CancelWar(player, fractionData, payload))
			{
				return;
			}
			break;
		case "notificationMarkAsRead":
			HandleGangNotificationMarkAsRead(player, fractionData, payload);
			break;
		default:
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Выберите территорию на карте", 3000);
			ClientEvents.client_captureMapActionUnlock(player);
			return;
		case "fetchNotifications":
			break;
		}
		LoadFractionAsync(player, fractionData);
	}

	private static void HandleGangNotificationMarkAsRead(ExtPlayer player, FractionData fractionData, string payload)
	{
		if (!ModulePayloadParser.TryParse<CaptureMapActionPayload>(payload, out CaptureMapActionPayload result, out string _) || result.NotificationId < 1)
		{
			return;
		}
		int notificationId = result.NotificationId;
		GangCaptureHistory.MarkNotificationRead(fractionData.Id, (ushort)notificationId);
		HashSet<int> orAdd = ReadGangNotificationIds.GetOrAdd(fractionData.Id, (int _) => new HashSet<int>());
		lock (orAdd)
		{
			orAdd.Add(notificationId);
		}
	}

	private static object BuildGangPayload(ExtPlayer player, FractionData fractionData)
	{
		bool flag = Manager.FractionTypes.TryGetValue(fractionData.Id, out var value) && value == FractionsType.Gangs;
		int ownedZones = Enumerable.Count(GangsCapture.GangPoints.Values, (GangsCapture.GangPoint r) => r.GangOwner == fractionData.Id);
		Dictionary<ushort, WarData> gangWarsByZone = (from w in NeptuneEvo.World.War.Repository.Wars.Values
			where w.Type == WarType.Gangs
			group w by w.ObjectId).ToDictionary((IGrouping<ushort, WarData> g) => g.Key, (IGrouping<ushort, WarData> g) => g.First());
		var zones = GangsCapture.GangPoints.Values.Select((GangsCapture.GangPoint p) => new
		{
			id = p.ID,
			owner = Manager.GetName(p.GangOwner),
			ownerId = p.GangOwner,
			gangSlug = GetGangSlug(p.GangOwner),
			isOwn = (p.GangOwner == fractionData.Id),
			attackable = (p.GangOwner != fractionData.Id),
			colorIndex = (GangsCapture.gangPointsColor.TryGetValue(p.GangOwner, out var value2) ? value2 : 0),
			inWar = gangWarsByZone.ContainsKey((ushort)p.ID),
			squareIndex = p.ID
		}).ToList();
		List<string> topNames = (from x in GangsCapture.gangPointsColor.Keys.Select((int fid) =>
			{
				int num3 = Enumerable.Count(GangsCapture.GangPoints.Values, (GangsCapture.GangPoint p) => p.GangOwner == fid);
				string name = Manager.GetName(fid);
				string arg = ((fid == fractionData.Id) ? " (вы)" : "");
				return new
				{
					count = num3,
					label = $"{name} ({num3}){arg}"
				};
			})
			orderby x.count descending
			select x).Take(5).Select((x, i) => $"{i + 1}. {x.label}").ToList();
		int num = CountGangAttacks(fractionData.Id);
		int num2 = CountGangDefences(fractionData.Id);
		List<object> notifications = BuildGangNotifications(fractionData.Id);
		List<object> attacksLog = BuildGangAttacksLog(fractionData.Id);
		List<object> defencesLog = BuildGangDefencesLog(fractionData.Id);
		return new
		{
			calibres = DefaultCalibres,
			weapons = GangCaptureWeapons.GetDisplayNames(),
			isAdmin = false,
			isFamily = false,
			canConfigureZone = false,
			fightAttack = Math.Max(0, 3 - num),
			fightAttackEndTime = ResolveGangDailyResetEndTime(num),
			fightDefence = Math.Max(0, 3 - num2),
			fightDefenceEndTime = ResolveGangDailyResetEndTime(num2),
			selfAction = BuildSelfAction(fractionData.Id, isFamily: false),
			zoneControl = new
			{
				warZoneIds = ((IEnumerable<ushort>)gangWarsByZone.Keys).Select((Func<ushort, int>)((ushort k) => k)).ToArray(),
				flashZoneIds = gangWarsByZone.Values.Where(CaptureMapGangActions.ShouldFlashGangWarMinimap).Select((Func<WarData, int>)((WarData w) => w.ObjectId)).ToArray(),
				highlightedZoneId = ((gangWarsByZone.Keys.Count > 0) ? new int?(gangWarsByZone.Keys.Min()) : ((int?)null))
			},
			zonesData = CaptureMapZoneBuilder.BuildGangZonesData(),
			gridLayout = CaptureMapZoneBuilder.BuildGangGridLayout(),
			notificationIds = NeptuneEvo.World.War.Repository.Wars.Values.Where((WarData w) => w.Type == WarType.Gangs && (w.AttackingId == fractionData.Id || w.ProtectingId == fractionData.Id)).Select((Func<WarData, int>)((WarData w) => w.Id)).ToArray(),
			readedNotificationIds = GetGangReadIds(fractionData.Id).ToArray(),
			maxDelayCaptureMinutes = ((Main.ServerNumber != 0) ? 60 : 0),
			zones = zones,
			topNames = topNames,
			wars = CaptureMapGangActions.BuildGangWarsJson(fractionData.Id),
			freezeActive = false,
			canEdit = (flag && player.IsFractionAccess(RankToAccess.Capture, notify: false)),
			fractionId = fractionData.Id,
			zonesAmount = GangsCapture.GangPoints.Count,
			ownedZones = ownedZones,
			maxAttacks = 3,
			maxDefences = 3,
			attacksLog = attacksLog,
			defencesLog = defencesLog,
			notifications = notifications,
			cefAcceleration = false,
			rebuildMap = true
		};
	}

	private static string GetGangSlug(int fractionId)
	{
		return fractionId switch
		{
			1 => "families", 
			2 => "ballas", 
			3 => "vagos", 
			4 => "marabunta", 
			5 => "bloods", 
			_ => "empty", 
		};
	}

	private static HashSet<int> GetGangReadIds(int fractionId)
	{
		return ReadGangNotificationIds.GetOrAdd(fractionId, (int _) => new HashSet<int>());
	}

	private static List<object> BuildGangNotifications(int fractionId)
	{
		List<object> list = new List<object>();
		HashSet<int> gangReadIds = GetGangReadIds(fractionId);
		List<WarData> list2 = (from w in NeptuneEvo.World.War.Repository.Wars.Values
			where w.Type == WarType.Gangs && (w.AttackingId == fractionId || w.ProtectingId == fractionId)
			orderby w.Time
			select w).ToList();
		int num = 1;
		foreach (WarData item in list2)
		{
			bool flag = item.AttackingId == fractionId;
			string text = (flag ? "Атака" : "Защита");
			string name = Manager.GetName(flag ? item.ProtectingId : item.AttackingId);
			int id = item.Id;
			list.Add(new
			{
				id = id,
				text = $"{text} зоны #{item.ObjectId} vs {name} — {item.Time:dd.MM HH:mm}, {GangCaptureWeapons.GetDisplayName(item.WeaponsCategory)}",
				read = (GangCaptureHistory.IsNotificationRead(fractionId, item.Id) || gangReadIds.Contains(id)),
				created = item.Time
			});
			num++;
		}
		return list;
	}

	private static List<object> BuildGangAttacksLog(int fractionId)
	{
		return (from w in NeptuneEvo.World.War.Repository.Wars.Values
			where w.Type == WarType.Gangs && w.AttackingId == fractionId
			orderby w.Time descending
			select w).Take(10).Select((Func<WarData, object>)((WarData w) => new
		{
			zoneId = w.ObjectId,
			zoneName = $"Зона #{w.ObjectId}",
			time = w.Time,
			opponentId = w.ProtectingId,
			opponent = Manager.GetName(w.ProtectingId),
			status = w.Status.ToString()
		})).ToList();
	}

	private static List<object> BuildGangDefencesLog(int fractionId)
	{
		return (from w in NeptuneEvo.World.War.Repository.Wars.Values
			where w.Type == WarType.Gangs && w.ProtectingId == fractionId
			orderby w.Time descending
			select w).Take(10).Select((Func<WarData, object>)((WarData w) => new
		{
			zoneId = w.ObjectId,
			zoneName = $"Зона #{w.ObjectId}",
			time = w.Time,
			opponentId = w.AttackingId,
			opponent = Manager.GetName(w.AttackingId),
			status = w.Status.ToString()
		})).ToList();
	}

	private static int CountGangAttacks(int fractionId)
	{
		return Enumerable.Count(NeptuneEvo.World.War.Repository.Wars.Values, (WarData w) => w.Type == WarType.Gangs && w.AttackingId == fractionId && w.Time.Date == ServerTime.NowMsk.Date);
	}

	private static int CountGangDefences(int fractionId)
	{
		return Enumerable.Count(NeptuneEvo.World.War.Repository.Wars.Values, (WarData w) => w.Type == WarType.Gangs && w.ProtectingId == fractionId && w.Time.Date == ServerTime.NowMsk.Date);
	}

	private static long ResolveGangDailyResetEndTime(int usedToday, int maxSlots = 3)
	{
		if (usedToday < maxSlots)
		{
			return -1L;
		}
		return new DateTimeOffset(DateTime.SpecifyKind(ServerTime.NowMsk.Date.AddDays(1.0), DateTimeKind.Unspecified), TimeSpan.FromHours(3.0)).ToUnixTimeMilliseconds();
	}

	private static object? BuildSelfAction(int entityId, bool isFamily)
	{
		WarData warData = ((!isFamily) ? NeptuneEvo.World.War.Repository.Wars.Values.FirstOrDefault((WarData w) => w.Type == WarType.Gangs && (w.AttackingId == entityId || w.ProtectingId == entityId) && (w.Status == WarStatus.War || w.Status == WarStatus.Create)) : NeptuneEvo.World.War.Repository.Wars.Values.FirstOrDefault((WarData w) => w.Type == WarType.OrgWarZone && (w.AttackingId == entityId || w.ProtectingId == entityId) && w.Status != WarStatus.Protection));
		if (warData == null)
		{
			return null;
		}
		return new
		{
			type = ((warData.AttackingId == entityId) ? "attack" : "defense"),
			zoneId = (int)warData.ObjectId,
			startTime = new DateTimeOffset(warData.Time).ToUnixTimeMilliseconds()
		};
	}
}
