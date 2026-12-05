using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using Database;
using GTANetworkAPI;
using Localization;
using NeptuneEvo.Character;
using NeptuneEvo.Chars.WeaponAttachments;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.CustomEvents.Generated.Payloads;
using NeptuneEvo.Debugs;
using NeptuneEvo.Fractions;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Fractions.Table.Modules;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Organizations;
using NeptuneEvo.Organizations.Create;
using NeptuneEvo.Organizations.FamilyZones;
using NeptuneEvo.Organizations.FamilyZones.Models;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Organizations.Player;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Players.Popup.List;
using NeptuneEvo.Players.Popup.List.Models;
using NeptuneEvo.Table.Models;
using NeptuneEvo.Table.Tasks.Models;
using NeptuneEvo.Table.Tasks.Player;
using NeptuneEvo.Utils;
using NeptuneEvo.World.War.Models;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.World.War;

public class Repository
{
	public static ConcurrentDictionary<ushort, NeptuneEvo.World.War.Models.WarData> Wars = new ConcurrentDictionary<ushort, NeptuneEvo.World.War.Models.WarData>();

	public static uint DefaultDimension = 250000u;

	private static ushort ProtectionCounting = 60;

	private static ushort WarCounting = 600;

	private static readonly ConcurrentDictionary<ushort, HashSet<int>> WarNotifiedMilestones = new ConcurrentDictionary<ushort, HashSet<int>>();

	private static readonly int[] WarNotifyMilestones = new int[11]
	{
		15, 30, 60, 120, 180, 240, 300, 600, 900, 1800,
		3600
	};

	private static readonly ConcurrentDictionary<int, DateTime> OrgWarZoneEntryNotifyCooldown = new ConcurrentDictionary<int, DateTime>();

	public const float WarDomeZTolerance = 50f;

	public const int ZoneExitIgnoreSeconds = 3;

	private static readonly ConcurrentDictionary<ushort, ExtColShape> WarDimensionColShapes = new ConcurrentDictionary<ushort, ExtColShape>();

	private static readonly ConcurrentDictionary<int, DateTime> WarZoneEntryLogCooldown = new ConcurrentDictionary<int, DateTime>();

	private static readonly nLog WarDomeLog = new nLog("World.War.Dome");

	private static IReadOnlyDictionary<uint, ushort> WeaponPoints = new Dictionary<uint, ushort>
	{
		{ 2725352035u, 5 },
		{ 2578778090u, 3 },
		{ 1737195953u, 3 },
		{ 1317494643u, 3 },
		{ 2508868239u, 3 },
		{ 2227010557u, 3 },
		{ 1141786504u, 3 },
		{ 4192643659u, 3 },
		{ 2460120199u, 3 },
		{ 4191993645u, 3 },
		{ 3638508604u, 3 },
		{ 3713923289u, 3 },
		{ 2343591895u, 3 },
		{ 3756226112u, 3 },
		{ 2484171525u, 3 },
		{ 419712736u, 3 },
		{ 3441901897u, 3 },
		{ 940833800u, 3 },
		{ 453432689u, 2 },
		{ 1593441988u, 2 },
		{ 2578377531u, 2 },
		{ 3218215474u, 2 },
		{ 3523564046u, 2 },
		{ 137902532u, 2 },
		{ 3696079510u, 2 },
		{ 3249783761u, 2 },
		{ 584646201u, 2 },
		{ 911657153u, 2 },
		{ 1198879012u, 2 },
		{ 2548703416u, 2 },
		{ 3219281620u, 2 },
		{ 2285322324u, 2 },
		{ 3415619887u, 2 },
		{ 2939590305u, 2 },
		{ 727643628u, 2 },
		{ 2441047180u, 2 },
		{ 1969216953u, 2 },
		{ 324215364u, 1 },
		{ 3675956304u, 1 },
		{ 736523883u, 1 },
		{ 4024951519u, 1 },
		{ 171789620u, 1 },
		{ 2634544996u, 1 },
		{ 2144741730u, 1 },
		{ 1627465347u, 1 },
		{ 3173288789u, 1 },
		{ 2024373456u, 1 },
		{ 3686625920u, 1 },
		{ 1198256469u, 1 },
		{ 3220176749u, 1 },
		{ 2210333304u, 1 },
		{ 2937143193u, 1 },
		{ 3231910285u, 1 },
		{ 2132975508u, 1 },
		{ 1649403952u, 1 },
		{ 961495388u, 1 },
		{ 4208062921u, 1 },
		{ 2526821735u, 1 },
		{ 2228681469u, 1 },
		{ 100416529u, 2 },
		{ 205991906u, 2 },
		{ 3342088282u, 2 },
		{ 177293209u, 2 },
		{ 1785463520u, 2 },
		{ 2636060646u, 2 },
		{ 487013001u, 2 },
		{ 2017895192u, 2 },
		{ 2640438543u, 2 },
		{ 3800352039u, 2 },
		{ 2828843422u, 2 },
		{ 984333226u, 2 },
		{ 4019527611u, 2 },
		{ 317205821u, 2 },
		{ 1432025498u, 2 },
		{ 2726580491u, 1 },
		{ 2982836145u, 1 },
		{ 1119849093u, 1 },
		{ 2138347493u, 1 },
		{ 1834241177u, 1 },
		{ 1672152130u, 1 },
		{ 1305664598u, 1 },
		{ 125959754u, 1 },
		{ 3056410471u, 1 },
		{ 2481070269u, 1 },
		{ 741814745u, 1 },
		{ 2381443905u, 1 },
		{ 2694266206u, 1 },
		{ 615608432u, 1 },
		{ 101631238u, 1 },
		{ 883325847u, 1 },
		{ 1233104067u, 1 },
		{ 600439132u, 1 },
		{ 126349499u, 1 },
		{ 4256991824u, 1 },
		{ 3125143736u, 1 },
		{ 4222310262u, 1 }
	};

	private static List<ushort>? _unixWarIds;

	private static int _unixWarCursor;

	private const int UnixWarBatchSize = 8;

	public static void ClearWarNotificationMilestones(ushort warId)
	{
		WarNotifiedMilestones.TryRemove(warId, out HashSet<int> _);
	}

	public static bool HasWarDome(WarType type)
	{
		if (type != WarType.Gangs && type != WarType.Mafia)
		{
			return type == WarType.OrgWarZone;
		}
		return true;
	}

	public static bool TryGetWarZoneColShapeEnum(WarType type, out ColShapeEnums colShapeEnums)
	{
		switch (type)
		{
		case WarType.Gangs:
			colShapeEnums = ColShapeEnums.WarGangZone;
			return true;
		case WarType.Mafia:
			colShapeEnums = ColShapeEnums.WarPoint;
			return true;
		case WarType.OrgWarZone:
			colShapeEnums = ColShapeEnums.FamilyZone;
			return true;
		default:
			colShapeEnums = ColShapeEnums.None;
			return false;
		}
	}

	public static void SyncWarZoneGeometry(NeptuneEvo.World.War.Models.WarData war)
	{
		if (war == null || !HasWarDome(war.Type))
		{
			return;
		}
		if (war.Type == WarType.Gangs)
		{
			if (war.MapId < GangsCapture.gangZones.Length)
			{
				war.Position = GangsCapture.gangZones[war.MapId];
				war.Range = GangsCapture.WarZoneRange;
			}
		}
		else if (war.Type == WarType.Mafia)
		{
			if (MafiaWars.TryGetWarPoint(war.MapId, out Vector3 point))
			{
				war.Position = point;
				war.Range = MafiaWars.WarZoneRange;
			}
		}
		else if (war.Type == WarType.OrgWarZone)
		{
			if (NeptuneEvo.Organizations.FamilyZones.Repository.FamilyZones.TryGetValue((byte)war.ObjectId, out FamilyZoneData value))
			{
				war.Position = value.Position;
			}
			if (war.Range <= 0f)
			{
				war.Range = 150f;
			}
		}
	}

	public static bool IsInWarDome(ExtPlayer player, NeptuneEvo.World.War.Models.WarData war)
	{
		if (player == null || war == null || !HasWarDome(war.Type))
		{
			return false;
		}
		if (war.Position == null)
		{
			return false;
		}
		float num = ((war.Range > 0f) ? war.Range : 75f);
		Vector3 position = player.Position;
		float num2 = position.X - war.Position.X;
		float num3 = position.Y - war.Position.Y;
		if (num2 * num2 + num3 * num3 > num * num)
		{
			return false;
		}
		return Math.Abs(position.Z - war.Position.Z) <= 50f;
	}

	public static void EnsureWarDimensionColShape(NeptuneEvo.World.War.Models.WarData war)
	{
		if (war != null && TryGetWarZoneColShapeEnum(war.Type, out var colShapeEnums) && (!WarDimensionColShapes.TryGetValue(war.Id, out ExtColShape value) || !(value != null) || !value.Exists))
		{
			SyncWarZoneGeometry(war);
			DestroyWarDimensionColShape(war.Id);
			ExtColShape value2 = CustomColShape.CreateSphereColShape(war.Position, (war.Range > 0f) ? war.Range : 75f, war.GetDimension(), colShapeEnums, war.MapId);
			WarDimensionColShapes[war.Id] = value2;
		}
	}

	public static void DestroyWarDimensionColShape(ushort warId)
	{
		if (WarDimensionColShapes.TryRemove(warId, out ExtColShape value))
		{
			CustomColShape.DeleteColShape(value);
		}
	}

	public static void LogWarZoneEntry(ExtPlayer player, NeptuneEvo.World.War.Models.WarData war, string reason, bool success = false)
	{
		if (player == null || war == null)
		{
			return;
		}
		int uUID = player.GetUUID();
		if (!success)
		{
			DateTime nowMsk = ServerTime.NowMsk;
			if (WarZoneEntryLogCooldown.TryGetValue(uUID, out var value) && (nowMsk - value).TotalSeconds < 3.0)
			{
				return;
			}
			WarZoneEntryLogCooldown[uUID] = nowMsk;
		}
		Vector3 position = player.Position;
		double num = ((war.Position != null) ? Math.Sqrt(Math.Pow(position.X - war.Position.X, 2.0) + Math.Pow(position.Y - war.Position.Y, 2.0) + Math.Pow(position.Z - war.Position.Z, 2.0)) : (-1.0));
		WarDomeLog.Write(string.Format("War zone entry {0}: type={1} war #{2} map #{3} uuid={4} dim={5} dist={6:F1} reason={7}", success ? "ok" : "deny", war.Type, war.Id, war.MapId, uUID, player.Dimension, num, reason));
	}

	public static void SendWarZoneVisual(ExtPlayer player, NeptuneEvo.World.War.Models.WarData war)
	{
		if (!(player == null) && war != null && HasWarDome(war.Type))
		{
			SyncWarZoneGeometry(war);
			if (!(war.Position == null))
			{
				float num = ((war.Range > 0f) ? war.Range : 75f);
				ClientEvent.EventSync(player, "createWarZone", (int)war.Id, war.Position.X, war.Position.Y, war.Position.Z, num);
			}
		}
	}

	public static void CleanupWarDomeVisuals(NeptuneEvo.World.War.Models.WarData war)
	{
		if (war == null || !HasWarDome(war.Type) || war.Type == WarType.Gangs)
		{
			return;
		}
		WarAudienceIndex.ForEachOnlineWarSide(war, (ExtPlayer player) =>
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null)
			{
				ClientEvents.destroyWarZone(player, war.Id.ToString());
				ClientEvents.warZoneEnded(player, war.Id.ToString(), war.ObjectId.ToString());
				ClientEvents.client_captureMapReload(player);
				if (war.Type == WarType.OrgWarZone)
				{
					ClientEvents.familyCapturePhase(player, 0, 0, 0, false, "", "", 0, false, 0, 0);
				}
				sessionData.IsWarMarker = false;
				player.SetSharedData("warType", 0);
			}
		});
	}

	private static void CloseLegacyFamilyEntryWindow(NeptuneEvo.World.War.Models.WarData war)
	{
		if (war != null && war.Type == WarType.OrgWarZone && (!war.EntryWindowClosed || war.EntryWindowLeft > 0))
		{
			war.EntryWindowLeft = 0;
			war.EntryWindowClosed = true;
		}
	}

	private static void BroadcastFamilyCapturePhaseHud(NeptuneEvo.World.War.Models.WarData war, bool close = false)
	{
		string attackName;
		string defendName;
		if (war != null && war.Type == WarType.OrgWarZone)
		{
			attackName = NeptuneEvo.Organizations.Manager.GetOrganizationData(war.AttackingId)?.Name ?? "";
			defendName = NeptuneEvo.Organizations.Manager.GetOrganizationData(war.ProtectingId)?.Name ?? "";
			WarAudienceIndex.ForEachOnlineRoster(war.Id, SendTo);
		}
		void SendTo(ExtPlayer player)
		{
			OrganizationMemberData organizationMemberData = player.GetOrganizationMemberData();
			if (organizationMemberData != null && (organizationMemberData.Id == war.AttackingId || organizationMemberData.Id == war.ProtectingId) && player.IsOrganizationAccess(RankToAccess.IsWar, notify: false))
			{
				if (close)
				{
					ClientEvents.familyCapturePhase(player, 0, 0, 0, false, "", "", 0, false, 0, 0);
				}
				else
				{
					SessionData sessionData = player.GetSessionData();
					bool flag = sessionData != null && sessionData.WarData.IsWarZone && sessionData.WarData.WarId == war.Id;
					bool flag2 = organizationMemberData.Id == war.AttackingId;
					int num = Math.Max(0, (int)war.Counting);
					int num2;
					int num3;
					if (war.Status == WarStatus.Protection)
					{
						num2 = num;
						num3 = ((!flag) ? ((!flag2) ? 1 : 3) : 2);
					}
					else
					{
						if (war.Status != WarStatus.War)
						{
							ClientEvents.familyCapturePhase(player, 0, 0, 0, false, "", "", 0, false, 0, 0);
							return;
						}
						num2 = 0;
						num3 = (flag ? 2 : 0);
					}
					if (num3 == 0 && !flag)
					{
						ClientEvents.familyCapturePhase(player, 0, 0, 0, false, "", "", 0, false, 0, 0);
					}
					else
					{
						int num4 = ((flag || war.Status == WarStatus.War) ? num : num2);
						ClientEvents.familyCapturePhase(player, 1, num3, num4, flag2, attackName, defendName, war.ObjectId, flag, num2, num);
					}
				}
			}
		}
	}

	public static bool IsPlayerEligibleForWarZone(ExtPlayer player, NeptuneEvo.World.War.Models.WarData war)
	{
		if (player == null || war == null || !HasWarDome(war.Type))
		{
			return false;
		}
		if (war.RetiredUuId.Contains(player.GetUUID()))
		{
			return false;
		}
		if (war.Type == WarType.Gangs)
		{
			return CaptureMapGangActions.IsPlayerInGangWarRoster(player, war);
		}
		if (war.Type == WarType.Mafia)
		{
			int fractionId = player.GetFractionId();
			if (fractionId != war.AttackingId && fractionId != war.ProtectingId)
			{
				return false;
			}
			return player.IsFractionAccess(RankToAccess.BizwarJoin, notify: false);
		}
		if (war.Type == WarType.OrgWarZone)
		{
			OrganizationMemberData organizationMemberData = player.GetOrganizationMemberData();
			if (organizationMemberData == null)
			{
				return false;
			}
			if (organizationMemberData.Id != war.AttackingId && organizationMemberData.Id != war.ProtectingId)
			{
				return false;
			}
			if (!player.IsOrganizationAccess(RankToAccess.IsWar, notify: false))
			{
				return false;
			}
			return FamilyWarExtrasStore.IsPlayerInFamilyWarRoster(player, war);
		}
		return false;
	}

	private static bool CanEnterFamilyWarZone(ExtPlayer player, NeptuneEvo.World.War.Models.WarData war)
	{
		if (player == null || war == null || war.Type != WarType.OrgWarZone)
		{
			return false;
		}
		if (war.Status == WarStatus.War)
		{
			return true;
		}
		if (war.Status != WarStatus.Protection)
		{
			return false;
		}
		OrganizationMemberData organizationMemberData = player.GetOrganizationMemberData();
		if (organizationMemberData != null)
		{
			return organizationMemberData.Id == war.ProtectingId;
		}
		return false;
	}

	private static void TryNotifyFamilyProtectionAttackBlocked(ExtPlayer player, NeptuneEvo.World.War.Models.WarData war)
	{
		if (!(player == null) && war != null && war.Type == WarType.OrgWarZone && war.Status == WarStatus.Protection)
		{
			int uUID = player.GetUUID();
			DateTime now = DateTime.Now;
			if (!OrgWarZoneEntryNotifyCooldown.TryGetValue(uUID, out var value) || !((now - value).TotalSeconds < 3.0))
			{
				OrgWarZoneEntryNotifyCooldown[uUID] = now;
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сейчас подготовка защиты. Атака войдёт после открытия боя.", 4000);
			}
		}
	}

	private static void TryNotifyOrgWarZoneEntryBlocked(ExtPlayer player, NeptuneEvo.World.War.Models.WarData war)
	{
		if (player == null || war == null || war.Type != WarType.OrgWarZone || (war.Status != WarStatus.Protection && war.Status != WarStatus.War))
		{
			return;
		}
		OrganizationMemberData organizationMemberData = player.GetOrganizationMemberData();
		if (organizationMemberData == null || (organizationMemberData.Id != war.AttackingId && organizationMemberData.Id != war.ProtectingId))
		{
			return;
		}
		int uUID = player.GetUUID();
		DateTime now = DateTime.Now;
		if (!OrgWarZoneEntryNotifyCooldown.TryGetValue(uUID, out var value) || !((now - value).TotalSeconds < 3.0))
		{
			OrgWarZoneEntryNotifyCooldown[uUID] = now;
			if (!player.IsOrganizationAccess(RankToAccess.IsWar, notify: false))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно прав для участия в войне за зону", 4000);
			}
			else if (FamilyCaptureConfig.IsLimitedComposition(war.Composition) && !FamilyWarExtrasStore.IsPlayerInFamilyWarRoster(player, war))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вас нет в составе на этот капт", 4000);
			}
		}
	}

	public static void AutoEnterPlayersInWarZone(NeptuneEvo.World.War.Models.WarData war)
	{
		if (war != null && HasWarDome(war.Type))
		{
			SyncWarZoneGeometry(war);
			if (war.Type == WarType.Gangs || war.Type == WarType.OrgWarZone)
			{
				WarAudienceIndex.ForEachOnlineRoster(war.Id, TryEnter);
			}
			else if (war.Type == WarType.Mafia)
			{
				NeptuneEvo.Fractions.Manager.ForEachOnlineFractionMember(war.AttackingId, TryEnter);
				NeptuneEvo.Fractions.Manager.ForEachOnlineFractionMember(war.ProtectingId, TryEnter);
			}
		}
		void TryEnter(ExtPlayer player)
		{
			if (player.IsCharacterData())
			{
				SessionData sessionData = player.GetSessionData();
				if ((sessionData == null || !sessionData.WarData.IsWarZone || sessionData.WarData.WarId != war.Id) && IsPlayerEligibleForWarZone(player, war) && (war.Type != WarType.OrgWarZone || CanEnterFamilyWarZone(player, war)) && IsInWarDome(player, war))
				{
					EntryZone(player, war.Id);
				}
			}
		}
	}

	public static void TickWarZoneEntryAttempts(NeptuneEvo.World.War.Models.WarData war)
	{
		if (war != null && HasWarDome(war.Type) && war.Type != WarType.Gangs && (war.Status == WarStatus.War || war.Status == WarStatus.Protection))
		{
			AutoEnterPlayersInWarZone(war);
		}
	}

	public static void OnWarZoneGoLive(NeptuneEvo.World.War.Models.WarData war)
	{
		if (war != null && HasWarDome(war.Type))
		{
			WarAudienceIndex.RebuildOnlineRoster(war);
			SyncWarZoneGeometry(war);
			EnsureWarDimensionColShape(war);
			AutoEnterPlayersInWarZone(war);
			if (war.Type == WarType.OrgWarZone)
			{
				BroadcastFamilyCapturePhaseHud(war);
			}
		}
	}

	private static bool TryNotifyWarMilestone(ushort warId, int getTime)
	{
		if (getTime <= 0)
		{
			return false;
		}
		bool flag = false;
		int[] warNotifyMilestones = WarNotifyMilestones;
		foreach (int num in warNotifyMilestones)
		{
			if (getTime == num)
			{
				flag = true;
				break;
			}
		}
		if (!flag)
		{
			return false;
		}
		HashSet<int> orAdd = WarNotifiedMilestones.GetOrAdd(warId, (ushort _) => new HashSet<int>());
		lock (orAdd)
		{
			if (!orAdd.Add(getTime))
			{
				return false;
			}
		}
		return true;
	}

	public static void EndGangWarForfeit(ushort warId, string forfeitStatus)
	{
		try
		{
			if (!Wars.TryGetValue(warId, out NeptuneEvo.World.War.Models.WarData war) || war.Type != WarType.Gangs)
			{
				return;
			}
			war.GripType = WarGripType.Destroy;
			WarAudienceIndex.ForEachInZone(warId, (ExtPlayer foreachPlayer) =>
			{
				SessionData sessionData = foreachPlayer.GetSessionData();
				if (sessionData != null)
				{
					NeptuneEvo.Players.Models.WarData warData = sessionData.WarData;
					if (warData.IsWarZone && warId == warData.WarId)
					{
						ExitZone(foreachPlayer, war);
					}
				}
			});
			CaptureMapGangActions.NotifyGangWarForfeit(war, forfeitStatus);
			ushort num = ((forfeitStatus == "attacker_forfeit") ? war.ProtectingId : war.AttackingId);
			CaptureMapGangActions.LogGangWarForfeit(war, forfeitStatus, num);
			CaptureMapGangActions.CleanupGangWarVisuals(war);
			CaptureMapGangActions.BroadcastCapturePhaseHud(war, close: true);
			if (war.Status == WarStatus.Create)
			{
				war.Delete();
			}
			WarAudienceIndex.ForEachOnlineWarSide(war, ResetTp);
			if (num > 0)
			{
				NeptuneEvo.Fractions.Manager.ForEachOnlineFractionMember(num, (ExtPlayer foreachPlayer) =>
				{
					int uUID = foreachPlayer.GetUUID();
					int captureWin = EconomyConfig.CaptureWin;
					if (captureWin > 0 && uUID > 0)
					{
						EconomyGrants.EnqueueCharacterCredit($"war:forfeit:{warId}:{uUID}", "war", "capture_forfeit", uUID, captureWin, "winCaptureForfeit");
					}
					GameLog.Money("server", $"player({uUID})", captureWin, "winCaptureForfeit");
				});
			}
			GangsCapture.Update((byte)war.ObjectId, num, war.AttackingId, war.ProtectingId);
			GangCaptureHistory.RecordForfeit(war, num, forfeitStatus);
			CaptureMapGangActions.CleanupAllGangWarBuffs(war);
			CaptureMapGangActions.CleanupWarExtras(warId);
			ClearWarNotificationMilestones(warId);
			Wars.TryRemove(warId, out NeptuneEvo.World.War.Models.WarData _);
			WarAudienceIndex.ClearWar(warId);
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
		static void ResetTp(ExtPlayer foreachPlayer)
		{
			SessionData sessionData = foreachPlayer.GetSessionData();
			if (sessionData != null)
			{
				sessionData.UsedTPOnCaptureOrBizwar = 0;
			}
		}
	}

	public static void OnResource()
	{
		using ServerBD serverBD = ServerDb.OpenMain();
		foreach (Wars item in serverBD.Wars.ToList())
		{
			ushort num = Convert.ToUInt16(item.Id);
			NeptuneEvo.World.War.Models.WarData warData = new NeptuneEvo.World.War.Models.WarData();
			warData.Id = num;
			warData.ObjectId = Convert.ToUInt16(item.ObjectId);
			warData.Type = (WarType)Convert.ToSByte(item.Type);
			warData.AttackingId = Convert.ToUInt16(item.AttackingId);
			warData.ProtectingId = Convert.ToUInt16(item.ProtectingId);
			warData.MapName = item.MapName;
			warData.MapId = Convert.ToUInt16(item.MapId);
			warData.Position = JsonConvert.DeserializeObject<Vector3>(item.Position);
			warData.Range = Convert.ToSingle(item.Range);
			if (warData.Type == WarType.Gangs)
			{
				warData.Range = GangsCapture.WarZoneRange;
			}
			warData.GripType = (WarGripType)Convert.ToSByte(item.GripType);
			warData.Composition = Convert.ToSByte(item.Composition);
			warData.WeaponsCategory = Convert.ToSByte(item.WeaponsCategory);
			warData.Time = Convert.ToDateTime(item.Time);
			warData.OriginalScheduledTime = warData.Time;
			warData.RetiredUuId = new List<int>();
			warData.EnteredRosterUuids = new HashSet<int>();
			warData.EntryWindowLeft = 0;
			warData.EntryWindowClosed = false;
			warData.Status = WarStatus.Create;
			Wars.TryAdd(num, warData);
		}
		CaptureMapGangActions.LoadAllGangWarExtrasFromDb();
		FamilyWarExtrasStore.LoadAllFromDb();
		CaptureMapGangActions.CleanupStaleGangWarsOnBoot();
		CaptureMapGangActions.CleanupLegacyGangProtectionWarsOnBoot();
		CaptureMapGangActions.SyncAllGangWarMinimapFlashes();
	}

	private static ushort GetId()
	{
		try
		{
			ushort num = 0;
			do
			{
				num++;
			}
			while (Wars.ContainsKey(num));
			return num;
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
		return ushort.MaxValue;
	}

	public static int GetTime(DateTime time1, DateTime time2)
	{
		int num = (int)time1.Subtract(new DateTime(1970, 1, 1)).TotalMinutes;
		int num2 = (int)time2.Subtract(new DateTime(1970, 1, 1)).TotalMinutes;
		if (num > num2)
		{
			return num - num2;
		}
		return num2 - num;
	}

	private static int GetTimeSec(DateTime time1, DateTime time2)
	{
		int num = (int)time1.Subtract(new DateTime(1970, 1, 1)).TotalSeconds;
		int num2 = (int)time2.Subtract(new DateTime(1970, 1, 1)).TotalSeconds;
		if (num > num2)
		{
			return num - num2;
		}
		return num2 - num;
	}

	private static bool TryValidateScheduledWarTime(ExtPlayer player, WarType type, DateTime time)
	{
		DateTime nowMsk = ServerTime.NowMsk;
		if (type == WarType.Gangs || type == WarType.OrgWarZone)
		{
			if (Main.ServerNumber == 0)
			{
				if (time <= nowMsk)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Неверное время.", 3000);
					return false;
				}
				return true;
			}
			if (time <= nowMsk.AddMinutes(1.0))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Время должно быть не раньше чем через минуту", 3000);
				return false;
			}
			if (time > nowMsk.AddMinutes(60.0))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"Максимальная задержка — {60} мин", 3000);
				return false;
			}
			return true;
		}
		if (Main.ServerNumber != 0 && nowMsk.AddHours(2.0) > time)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Стрелку можно забить минимум за два часа", 3000);
			return false;
		}
		if (Main.ServerNumber == 0 && time <= nowMsk)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Неверное время.", 3000);
			return false;
		}
		return true;
	}

	public static bool TryBuildScheduledWarTime(DateTime now, int hour, int minute, int day, out DateTime time)
	{
		time = default;
		if (day != 0 && day != 1)
		{
			return false;
		}
		if ((uint)hour > 23u || (uint)minute > 59u)
		{
			return false;
		}
		time = new DateTime(now.Year, now.Month, now.Day, hour, minute, 0).AddDays(day);
		return true;
	}

	public static ushort War(ExtPlayer player, NeptuneEvo.Players.Models.WarData warData, sbyte typeBattle, sbyte composition, sbyte weaponsCategory, sbyte day = 0, sbyte hour = 0, sbyte min = 0, bool isCheckTime = true)
	{
		if (!player.IsCharacterData())
		{
			return 0;
		}
		ushort id = GetId();
		try
		{
			if (id == ushort.MaxValue)
			{
				return 0;
			}
			DateTime time = ServerTime.NowMsk;
			if (isCheckTime)
			{
				if (!TryBuildScheduledWarTime(time, hour, min, day, out time))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Неверное время.", 6000);
					return 0;
				}
				if (ServerTime.NowMsk > time)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Неверное время.", 6000);
					return 0;
				}
				if (!TryValidateScheduledWarTime(player, warData.Type, time))
				{
					return 0;
				}
			}
			if (Wars.Values.Any((NeptuneEvo.World.War.Models.WarData w) => w.Type == warData.Type && w.ObjectId == warData.ObjectId))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Эта зона уже находится в процессе захвата.", 8000);
				return 0;
			}
			if (warData.Type == WarType.OrgWarZone && !NeptuneEvo.Organizations.FamilyZones.Repository.TryCanAttack(player, time, day, warData.AttackingId, warData.ProtectingId))
			{
				return 0;
			}
			if (warData.Type == WarType.OrgWarZone || warData.Type == WarType.OrgHouse)
			{
				if (warData.AttackingId > 0)
				{
					OrganizationData organizationData = NeptuneEvo.Organizations.Manager.GetOrganizationData(warData.AttackingId);
					if (organizationData != null && organizationData.IsFrozen())
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Семья " + organizationData.Name + " заморожена и не может участвовать в войнах", 5000);
						return 0;
					}
				}
				if (warData.ProtectingId > 0)
				{
					OrganizationData organizationData2 = NeptuneEvo.Organizations.Manager.GetOrganizationData(warData.ProtectingId);
					if (organizationData2 != null && organizationData2.IsFrozen())
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Семья " + organizationData2.Name + " заморожена и не может участвовать в войнах", 5000);
						return 0;
					}
				}
			}
			NeptuneEvo.World.War.Models.WarData warData2 = new NeptuneEvo.World.War.Models.WarData();
			warData2.Id = id;
			warData2.ObjectId = warData.ObjectId;
			warData2.Type = warData.Type;
			warData2.AttackingId = warData.AttackingId;
			warData2.ProtectingId = warData.ProtectingId;
			warData2.MapName = warData.MapName;
			warData2.MapId = warData.MapId;
			warData2.Position = warData.Position;
			warData2.Range = warData.Range;
			if (warData.Type == WarType.Gangs)
			{
				warData2.Range = GangsCapture.WarZoneRange;
			}
			warData2.GripType = (WarGripType)typeBattle;
			if (warData2.Type == WarType.OrgWarZone && FamilyCaptureConfig.IsLimitedComposition(composition))
			{
				warData2.GripType = WarGripType.LastSurvivor;
			}
			if (composition == 0)
			{
				warData2.Composition = -1;
			}
			else
			{
				warData2.Composition = composition;
			}
			warData2.WeaponsCategory = weaponsCategory;
			warData2.Time = time;
			warData2.OriginalScheduledTime = time;
			warData2.RetiredUuId = new List<int>();
			warData2.EnteredRosterUuids = new HashSet<int>();
			warData2.EntryWindowLeft = 0;
			warData2.EntryWindowClosed = false;
			warData2.Status = WarStatus.Create;
			warData2.Insert();
			if (!Wars.TryAdd(id, warData2))
			{
				warData2.Delete();
				return 0;
			}
			if (warData.Type == WarType.OrgWarZone)
			{
				NeptuneEvo.Organizations.FamilyZones.Repository.CommitAttackSlots(day, warData.AttackingId, warData.ProtectingId);
				FamilyCaptureLog.RecordScheduled(warData2);
			}
			if (warData.Type != WarType.OrgWarZone)
			{
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы забили стрелку.", 15000);
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
		return id;
	}

	private static List<NeptuneEvo.World.War.Models.WarData> GetWars(WarType type, int mapId, int uuid, int fractionId, int organizationId, bool isProtection = true, bool isCreate = false)
	{
		List<NeptuneEvo.World.War.Models.WarData> list = new List<NeptuneEvo.World.War.Models.WarData>();
		foreach (NeptuneEvo.World.War.Models.WarData item in Wars.Values.ToList())
		{
			if ((isCreate || item.Status != WarStatus.Create) && (!isCreate || item.Status == WarStatus.Create) && (type == WarType.None || item.Type == type) && (mapId == -1 || item.MapId == mapId) && !item.RetiredUuId.Contains(uuid) && (!isProtection || item.Status != WarStatus.Protection || item.ProtectingId == fractionId || item.ProtectingId == organizationId) && ((item.Type != WarType.Gangs && item.Type != WarType.Mafia) || item.AttackingId == fractionId || item.ProtectingId == fractionId) && ((item.Type != WarType.OrgWarZone && item.Type != WarType.OrgHouse) || item.AttackingId == organizationId || item.ProtectingId == organizationId) && (item.Composition <= 0 || item.AttackingPlayersInZone < item.Composition || (item.AttackingId != fractionId && item.AttackingId != organizationId)) && (item.Composition <= 0 || item.ProtectingPlayersInZone < item.Composition || (item.ProtectingId != fractionId && item.ProtectingId != organizationId)))
			{
				list.Add(item);
			}
		}
		return list;
	}

	public static void InWarZone(ExtPlayer player, WarType type, int index)
	{
		try
		{
			FractionMemberData fractionMemberData = player.GetFractionMemberData();
			OrganizationMemberData organizationMemberData = player.GetOrganizationMemberData();
			if (fractionMemberData == null && organizationMemberData == null)
			{
				return;
			}
			List<NeptuneEvo.World.War.Models.WarData> wars = GetWars(type, index, player.GetUUID(), fractionMemberData?.Id ?? (-1), organizationMemberData?.Id ?? (-1));
			if (wars == null || wars.Count == 0)
			{
				if (type == WarType.Gangs && index >= 0)
				{
					int fracId = fractionMemberData?.Id ?? (-1);
					NeptuneEvo.World.War.Models.WarData warData = Wars.Values.FirstOrDefault((NeptuneEvo.World.War.Models.WarData w) => w.Type == WarType.Gangs && w.MapId == index && (w.AttackingId == fracId || w.ProtectingId == fracId) && w.Status != WarStatus.Create);
					if (warData != null)
					{
						CaptureMapGangActions.NotifyGangWarZoneEntryBlocked(player, warData);
						CaptureMapGangActions.LogGangWarZoneEntry(player, warData, "getwars_empty");
					}
				}
				return;
			}
			if (wars.Count == 1)
			{
				EntryZone(player, wars[0].Id);
				return;
			}
			FrameListData frameListData = new FrameListData();
			frameListData.Header = "Выбор Зоны войны";
			frameListData.Callback = CallbackEntryZone;
			foreach (NeptuneEvo.World.War.Models.WarData item in wars)
			{
				string arg = "";
				if (item.Type == WarType.Gangs)
				{
					arg = "Война за зону";
				}
				else if (item.Type == WarType.Mafia)
				{
					arg = "Война за бизнес";
				}
				else if (item.Type == WarType.OrgWarZone)
				{
					arg = "Война за зону";
				}
				else if (item.Type == WarType.OrgHouse)
				{
					arg = "Война за дом";
				}
				frameListData.List.Add(new ListData($"{arg} - {item.ObjectId}", item.Id));
			}
			NeptuneEvo.Players.Popup.List.Repository.Open(player, frameListData);
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	private static void CallbackEntryZone(ExtPlayer player, string listItem)
	{
		try
		{
			if (player.IsCharacterData() && listItem != null && ushort.TryParse(listItem, out var result))
			{
				EntryZone(player, result);
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	public static void EntryZone(ExtPlayer player, ushort warId)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			NeptuneEvo.Players.Models.WarData warData = sessionData.WarData;
			if (!Wars.ContainsKey(warId))
			{
				return;
			}
			NeptuneEvo.World.War.Models.WarData war = Wars[warId];
			if (warData.IsWarZone && warData.WarId == warId && (war.Type != WarType.OrgWarZone || warData.ActiveWar == war))
			{
				if (HasWarDome(war.Type) && warData.PendingZoneExit)
				{
					CancelGangZoneExitGrace(player, war);
				}
			}
			else
			{
				if (war.Type == WarType.Gangs && !CaptureMapGangActions.TryEnterGangWarZone(player, war))
				{
					return;
				}
				if (war.RetiredUuId.Contains(player.GetUUID()))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы уже выбыли из этого капта", 4000);
					return;
				}
				if (war.Type == WarType.OrgWarZone && !IsPlayerEligibleForWarZone(player, war))
				{
					TryNotifyOrgWarZoneEntryBlocked(player, war);
					return;
				}
				if (war.Type == WarType.OrgWarZone && !CanEnterFamilyWarZone(player, war))
				{
					if (war.Status == WarStatus.Protection)
					{
						TryNotifyFamilyProtectionAttackBlocked(player, war);
					}
					else
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Война за зону ещё не началась", 4000);
					}
					return;
				}
				string name = "";
				string name2 = "";
				if (war.Type == WarType.Gangs || war.Type == WarType.Mafia)
				{
					FractionData fractionData = NeptuneEvo.Fractions.Manager.GetFractionData(war.AttackingId);
					if (fractionData != null)
					{
						name = fractionData.Name;
					}
					FractionData fractionData2 = NeptuneEvo.Fractions.Manager.GetFractionData(war.ProtectingId);
					if (fractionData2 != null)
					{
						name2 = fractionData2.Name;
					}
					if (player.GetFractionId() == war.AttackingId)
					{
						warData.IsAttacking = true;
					}
					else
					{
						warData.IsAttacking = false;
					}
				}
				else
				{
					OrganizationData organizationData = NeptuneEvo.Organizations.Manager.GetOrganizationData(war.AttackingId);
					if (organizationData != null)
					{
						name = organizationData.Name;
					}
					OrganizationData organizationData2 = NeptuneEvo.Organizations.Manager.GetOrganizationData(war.ProtectingId);
					if (organizationData2 != null)
					{
						name2 = organizationData2.Name;
					}
					OrganizationMemberData organizationMemberData = player.GetOrganizationMemberData();
					if (organizationMemberData == null)
					{
						return;
					}
					if (organizationMemberData.Id == war.AttackingId)
					{
						warData.IsAttacking = true;
					}
					else
					{
						warData.IsAttacking = false;
					}
				}
				warData.WarId = warId;
				warData.ActiveWar = war;
				warData.IsWarZone = true;
				warData.IgnoreZoneExitUntil = ServerTime.NowMsk.AddSeconds(3.0);
				if (war.Type == WarType.Gangs)
				{
					war.EnteredRosterUuids.Add(player.GetUUID());
				}
				if (warData.IsAttacking)
				{
					war.AttackingPlayersInZone++;
					war.AttackingPlayersInZoneCount++;
				}
				else
				{
					war.ProtectingPlayersInZone++;
					war.ProtectingPlayersInZoneCount++;
				}
				if (war.AttackingPlayersInZone > 0 && war.ProtectingPlayersInZone > 0)
				{
					war.IsStartWar = true;
				}
				TeleportDetectMonitor.ChangeDimensionArmed(player, war.GetDimension());
				EnsureWarDimensionColShape(war);
				LogWarZoneEntry(player, war, "entered", success: true);
				if (HasWarDome(war.Type))
				{
					SendWarZoneVisual(player, war);
				}
				object a = BuildWarHudSide(war.Type, war.AttackingId, name);
				object a2 = BuildWarHudSide(war.Type, war.ProtectingId, name2);
				ushort counting = war.Counting;
				int value = ((war.Type == WarType.Gangs) ? GangCaptureRules.GetAllowedWeaponHash(war) : ((war.Type == WarType.OrgWarZone) ? FamilyCaptureRules.GetAllowedWeaponHash(war) : 0));
				if (war.Type == WarType.OrgWarZone)
				{
					FamilyCaptureRules.EnforceOnZoneEntry(player, war);
					FamilyCaptureHistory.RegisterParticipant(player, war);
				}
				ClientEvents.inWarZone(player, (int)war.Type, (int)war.GripType, a, a2, counting, war.AttackingCount, war.ProtectingCount, war.WeaponsCategory, war.AttackingPlayersInZone, war.ProtectingPlayersInZone, value);
				WarAudienceIndex.OnEnteredZone(player, war);
				WarAudienceIndex.ForEachInZone(warId, (ExtPlayer foreachPlayer) =>
				{
					ClientEvents.playersWarZone(foreachPlayer, war.AttackingPlayersInZone, war.ProtectingPlayersInZone);
				});
				if (war.Type == WarType.Gangs)
				{
					CaptureMapGangActions.BroadcastCapturePhaseHud(war);
					player.AddTableScore(TableTaskId.Item30);
				}
				if (war.Type == WarType.OrgWarZone)
				{
					BroadcastFamilyCapturePhaseHud(war);
				}
				if (war.Type == WarType.Mafia)
				{
					player.AddTableScore(TableTaskId.Item24);
				}
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	public static void OutWarZone(ExtPlayer player, WarType type, int index)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			NeptuneEvo.Players.Models.WarData warData = sessionData.WarData;
			ushort warId = warData.WarId;
			if (warData.IsWarZone && Wars.ContainsKey(warId))
			{
				NeptuneEvo.World.War.Models.WarData warData2 = Wars[warId];
				if (warData2.Type == type && warData2.MapId == index && (!HasWarDome(warData2.Type) || !(warData.IgnoreZoneExitUntil > ServerTime.NowMsk)) && (!HasWarDome(warData2.Type) || player.Dimension != warData2.GetDimension() || !IsInWarDome(player, warData2)) && (!HasWarDome(warData2.Type) || warData2.GripType != WarGripType.LastSurvivor || !warData.PendingZoneExit) && (!HasWarDome(warData2.Type) || warData2.GripType != WarGripType.LastSurvivor || !TryBeginWarZoneExitGrace(player, warData2)))
				{
					ExitZone(player, warData2, type);
				}
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	public static void TryFinishGangCaptureWar(ushort warId)
	{
		TryFinishGangLastSurvivorWar(warId);
	}

	private static bool TryBeginWarZoneExitGrace(ExtPlayer player, NeptuneEvo.World.War.Models.WarData war)
	{
		try
		{
			if (player == null || war == null || !HasWarDome(war.Type))
			{
				return false;
			}
			if (war.GripType != WarGripType.LastSurvivor)
			{
				return false;
			}
			if (war.Type == WarType.Gangs && !CaptureMapGangActions.IsPlayerInGangWarRoster(player, war))
			{
				return false;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return false;
			}
			NeptuneEvo.Players.Models.WarData warData = sessionData.WarData;
			if (!warData.IsWarZone || warData.WarId != war.Id)
			{
				return false;
			}
			if (war.RetiredUuId.Contains(player.GetUUID()))
			{
				return false;
			}
			warData.PendingZoneExit = true;
			if (warData.IsAttacking)
			{
				war.AttackingPlayersInZone--;
			}
			else
			{
				war.ProtectingPlayersInZone--;
			}
			WarAudienceIndex.OnGraceBegin(war, warData.IsAttacking);
			BroadcastPlayersWarZoneCounts(war);
			if (!string.IsNullOrEmpty(warData.ExitGraceTimerId))
			{
				Timers.Stop(warData.ExitGraceTimerId);
			}
			int timerPlayerId = player.Value;
			int timerGeneration = sessionData.SessionGeneration;
			ushort warId = war.Id;
			warData.ExitGraceTimerId = Timers.StartOnce(3000, () =>
			{
				if (Trigger.TryGetPlayerGeneration(timerPlayerId, timerGeneration, out ExtPlayer player2) && player2.IsCharacterData() && Wars.TryGetValue(warId, out NeptuneEvo.World.War.Models.WarData value))
				{
					FinalizeWarZoneExitGrace(player2, value);
				}
			}, isnapitask: true, "TryBeginWarZoneExitGrace", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\World\\War\\Repository.cs", 1260);
			ClientEvents.gangCaptureExitGrace(player, 3);
			if (war.Type == WarType.Gangs)
			{
				TryFinishGangLastSurvivorWar(war.Id);
			}
			else if (war.Type == WarType.OrgWarZone)
			{
				TryFinishFamilyLastSurvivorWar(war.Id);
			}
			return true;
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
			return false;
		}
	}

	private static bool TryBeginGangZoneExitGrace(ExtPlayer player, NeptuneEvo.World.War.Models.WarData war)
	{
		return TryBeginWarZoneExitGrace(player, war);
	}

	private static void CancelGangZoneExitGrace(ExtPlayer player, NeptuneEvo.World.War.Models.WarData war)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			NeptuneEvo.Players.Models.WarData warData = sessionData.WarData;
			if (warData.PendingZoneExit && warData.WarId == war.Id)
			{
				ClearGangZoneExitGraceTimer(player, restoreZoneCount: true, war);
				ClientEvents.gangCaptureExitGrace(player, 0);
				BroadcastPlayersWarZoneCounts(war);
				if (war.Type == WarType.Gangs)
				{
					CaptureMapGangActions.BroadcastCapturePhaseHud(war, player);
				}
				if (war.Type == WarType.Gangs)
				{
					TryFinishGangLastSurvivorWar(war.Id);
				}
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	private static void TickWarDomeExitChecks(NeptuneEvo.World.War.Models.WarData war)
	{
		if (war == null || !HasWarDome(war.Type) || (war.Status != WarStatus.War && war.Status != WarStatus.Protection))
		{
			return;
		}
		WarAudienceIndex.ForEachInZone(war.Id, (ExtPlayer player) =>
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null)
			{
				NeptuneEvo.Players.Models.WarData warData = sessionData.WarData;
				if (warData.IsWarZone && warData.WarId == war.Id && !(warData.IgnoreZoneExitUntil > ServerTime.NowMsk))
				{
					bool flag = IsInWarDome(player, war);
					if (!flag && !warData.PendingZoneExit)
					{
						if (war.GripType == WarGripType.LastSurvivor)
						{
							TryBeginWarZoneExitGrace(player, war);
						}
						else
						{
							ExitZone(player, war);
						}
					}
					else if (flag && warData.PendingZoneExit)
					{
						CancelGangZoneExitGrace(player, war);
					}
				}
			}
		});
	}

	private static void TickGangWarDomeExitChecks(NeptuneEvo.World.War.Models.WarData war)
	{
		TickWarDomeExitChecks(war);
	}

	private static void FinalizeWarZoneExitGrace(ExtPlayer player, NeptuneEvo.World.War.Models.WarData war)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null)
			{
				NeptuneEvo.Players.Models.WarData warData = sessionData.WarData;
				if (warData.PendingZoneExit && warData.WarId == war.Id)
				{
					ClearGangZoneExitGraceTimer(player, restoreZoneCount: false, war);
					ClientEvents.gangCaptureExitGrace(player, 0);
					ExitZone(player, war, WarType.None, isDisconnect: false, fromGraceFinalize: true);
				}
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	private static void FinalizeGangZoneExit(ExtPlayer player, NeptuneEvo.World.War.Models.WarData war)
	{
		FinalizeWarZoneExitGrace(player, war);
	}

	private static void ClearGangZoneExitGraceTimer(ExtPlayer player, bool restoreZoneCount, NeptuneEvo.World.War.Models.WarData war)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			return;
		}
		NeptuneEvo.Players.Models.WarData warData = sessionData.WarData;
		if (!string.IsNullOrEmpty(warData.ExitGraceTimerId))
		{
			Timers.Stop(warData.ExitGraceTimerId);
			warData.ExitGraceTimerId = null;
		}
		if (!warData.PendingZoneExit)
		{
			return;
		}
		if (war != null)
		{
			WarAudienceIndex.OnGraceEnd(war, warData.IsAttacking);
		}
		if (restoreZoneCount && war != null)
		{
			if (warData.IsAttacking)
			{
				war.AttackingPlayersInZone++;
			}
			else
			{
				war.ProtectingPlayersInZone++;
			}
		}
		warData.PendingZoneExit = false;
	}

	private static void BroadcastPlayersWarZoneCounts(NeptuneEvo.World.War.Models.WarData war)
	{
		if (war != null && war.GripType != WarGripType.Destroy)
		{
			WarAudienceIndex.ForEachInZone(war.Id, (ExtPlayer foreachPlayer) =>
			{
				ClientEvents.playersWarZone(foreachPlayer, war.AttackingPlayersInZone, war.ProtectingPlayersInZone);
			});
		}
	}

	private static void ExitZone(ExtPlayer player, NeptuneEvo.World.War.Models.WarData war, WarType type = WarType.None, bool isDisconnect = false, bool fromGraceFinalize = false)
	{
		try
		{
			if (type != WarType.None && type != war.Type)
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			NeptuneEvo.Players.Models.WarData warData = sessionData.WarData;
			bool pendingZoneExit = warData.PendingZoneExit;
			ClearGangZoneExitGraceTimer(player, restoreZoneCount: false, war);
			if (war.RetiredUuId.Contains(player.GetUUID()))
			{
				if (war.Type == WarType.Gangs && warData.IsWarZone && warData.WarId == war.Id)
				{
					CaptureMapGangActions.OnGangWarExit(player, war);
				}
				return;
			}
			if (war.GripType == WarGripType.LastSurvivor)
			{
				war.RetiredUuId.Add(player.GetUUID());
			}
			ushort warId = warData.WarId;
			if (!isDisconnect)
			{
				TeleportDetectMonitor.ChangeDimensionArmed(player);
				ClientEvents.outWarZone(player, warId);
				ClientEvents.gangCaptureExitGrace(player, 0);
			}
			if (!(pendingZoneExit | fromGraceFinalize))
			{
				if (warData.IsAttacking)
				{
					war.AttackingPlayersInZone--;
				}
				else
				{
					war.ProtectingPlayersInZone--;
				}
			}
			if (war.GripType != WarGripType.Destroy)
			{
				BroadcastPlayersWarZoneCounts(war);
			}
			warData.IsWarZone = false;
			warData.WarId = 0;
			warData.ActiveWar = null;
			WarAudienceIndex.OnExitedZone(player, war);
			if (war.Type == WarType.Gangs)
			{
				CaptureMapGangActions.OnGangWarExit(player, war);
			}
			if (war.GripType == WarGripType.LastSurvivor && war.Type == WarType.Gangs)
			{
				TryFinishGangLastSurvivorWar(war.Id);
			}
			else if (war.GripType == WarGripType.LastSurvivor && war.Type == WarType.OrgWarZone)
			{
				TryFinishFamilyLastSurvivorWar(war.Id);
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	private static void ForceEliminateGangWarStragglers(NeptuneEvo.World.War.Models.WarData war, bool attackersWiped)
	{
		WarAudienceIndex.ForEachInZone(war.Id, (ExtPlayer foreachPlayer) =>
		{
			SessionData sessionData = foreachPlayer.GetSessionData();
			if (sessionData != null)
			{
				NeptuneEvo.Players.Models.WarData warData = sessionData.WarData;
				if (warData.IsWarZone && warData.WarId == war.Id && (attackersWiped ? warData.IsAttacking : (!warData.IsAttacking)) && (sessionData.DeathData.InDeath || sessionData.DeathData.IsDying))
				{
					FractionMemberData fractionMemberData = foreachPlayer.GetFractionMemberData();
					if (fractionMemberData != null)
					{
						TeleportDetectMonitor.SpawnPlayerWithReset(foreachPlayer, NeptuneEvo.Fractions.Manager.FractionSpawns[fractionMemberData.Id]);
					}
					sessionData.DeathData.InDeath = false;
					sessionData.DeathData.IsDying = false;
					foreachPlayer.SetSharedData("InDeath", false);
					foreachPlayer.SetSharedData("IsDying", false);
					foreachPlayer.SetSharedData("AirsoftWaitingRespawn", false);
					Controller.SyncFromFastSlots(foreachPlayer);
					if (!war.RetiredUuId.Contains(foreachPlayer.GetUUID()))
					{
						ExitZone(foreachPlayer, war);
					}
				}
			}
		});
	}

	private static void TryFinishGangLastSurvivorWar(ushort warId)
	{
		if (!Wars.TryGetValue(warId, out NeptuneEvo.World.War.Models.WarData value) || value.Type != WarType.Gangs || value.GripType == WarGripType.Destroy || value.GripType != WarGripType.LastSurvivor || value.Status == WarStatus.Create)
		{
			return;
		}
		int num = value.AttackingPlayersInZone + WarAudienceIndex.CountGracePending(value.Id, isAttack: true);
		int num2 = value.ProtectingPlayersInZone + WarAudienceIndex.CountGracePending(value.Id, isAttack: false);
		if (num > 0 && num2 > 0)
		{
			return;
		}
		int num3 = CaptureMapGangActions.CountGangWarEnteredRoster(value, isAttack: true);
		int num4 = CaptureMapGangActions.CountGangWarEnteredRoster(value, isAttack: false);
		if (num <= 0 && num3 > 0)
		{
			ForceEliminateGangWarStragglers(value, attackersWiped: true);
			EndWar(warId);
		}
		else if (num2 <= 0 && num4 > 0)
		{
			ForceEliminateGangWarStragglers(value, attackersWiped: false);
			EndWar(warId);
		}
		else if (num <= 0 && num2 <= 0 && (num3 > 0 || num4 > 0))
		{
			if (value.EntryWindowClosed && CaptureMapGangActions.IsDefenderRosterReady(value) && num4 <= 0 && num <= 0 && num3 > 0)
			{
				EndGangWarForfeit(warId, "defender_no_show");
			}
			else if (value.EntryWindowClosed && num3 <= 0 && num4 <= 0)
			{
				EndWar(warId);
			}
		}
	}

	private static void TickGangWarCountdown(NeptuneEvo.World.War.Models.WarData war, ushort warId)
	{
		int counting = war.Counting;
		counting--;
		if (counting <= 0)
		{
			war.Counting = 0;
			EndWar(warId);
			return;
		}
		war.Counting = (ushort)counting;
		if (war.Type == WarType.Gangs)
		{
			CaptureMapGangActions.BroadcastCapturePhaseHud(war);
		}
		else if (war.Type == WarType.OrgWarZone)
		{
			BroadcastOrgWarZoneTimer(war);
		}
	}

	private static void BroadcastOrgWarZoneTimer(NeptuneEvo.World.War.Models.WarData war)
	{
		if (war != null)
		{
			string name = null;
			string name2 = null;
			OrganizationData organizationData = NeptuneEvo.Organizations.Manager.GetOrganizationData(war.AttackingId);
			if (organizationData != null)
			{
				name = organizationData.Name;
			}
			OrganizationData organizationData2 = NeptuneEvo.Organizations.Manager.GetOrganizationData(war.ProtectingId);
			if (organizationData2 != null)
			{
				name2 = organizationData2.Name;
			}
			object attackSide = BuildWarHudSide(war.Type, war.AttackingId, name);
			object protectingSide = BuildWarHudSide(war.Type, war.ProtectingId, name2);
			WarAudienceIndex.ForEachInZone(war.Id, (ExtPlayer foreachPlayer) =>
			{
				ClientEvents.inWarZone(foreachPlayer, (int)war.Type, (int)war.GripType, attackSide, protectingSide, war.Counting, war.AttackingCount, war.ProtectingCount, war.WeaponsCategory, war.AttackingPlayersInZone, war.ProtectingPlayersInZone, 0);
			});
			BroadcastFamilyCapturePhaseHud(war);
		}
	}

	private static object BuildWarHudSide(WarType type, int sideId, string? name)
	{
		string value = name ?? "";
		string value2 = "";
		if (type == WarType.OrgWarZone || type == WarType.OrgHouse)
		{
			OrganizationData organizationData = NeptuneEvo.Organizations.Manager.GetOrganizationData(sideId);
			if (organizationData != null)
			{
				if (string.IsNullOrEmpty(value))
				{
					value = organizationData.Name ?? "";
				}
				value2 = organizationData.LogoUrl ?? "";
			}
		}
		return new Dictionary<string, object>
		{
			["n"] = value,
			["l"] = value2
		};
	}

	private static void AddZonePoint(NeptuneEvo.World.War.Models.WarData war, uint weapon, bool isAttacking = false)
	{
		if (war != null && war.GripType != WarGripType.RetentionTerritory)
		{
			ushort num = 1;
			if (war.GripType == WarGripType.WeaponPoints && WeaponPoints.ContainsKey(weapon))
			{
				num = WeaponPoints[weapon];
			}
			if (!isAttacking)
			{
				war.AttackingCount += num;
			}
			else
			{
				war.ProtectingCount += num;
			}
		}
	}

	public static void OnPlayerSpawn(ExtPlayer player)
	{
		try
		{
			WarAudienceIndex.OnPlayerSpawn(player);
			if (!player.IsFractionAccess(RankToAccess.IsWar, notify: false) && !player.IsOrganizationAccess(RankToAccess.IsWar, notify: false))
			{
				return;
			}
			FractionMemberData fractionMemberData = player.GetFractionMemberData();
			OrganizationMemberData organizationMemberData = player.GetOrganizationMemberData();
			if (fractionMemberData == null && organizationMemberData == null)
			{
				return;
			}
			foreach (NeptuneEvo.World.War.Models.WarData war in GetWars(WarType.None, -1, player.GetUUID(), fractionMemberData?.Id ?? (-1), organizationMemberData?.Id ?? (-1)))
			{
				SendWarZoneVisual(player, war);
			}
			List<NeptuneEvo.World.War.Models.WarData> wars = GetWars(WarType.None, -1, player.GetUUID(), fractionMemberData?.Id ?? (-1), organizationMemberData?.Id ?? (-1), isProtection: true, isCreate: true);
			DateTime nowMsk = ServerTime.NowMsk;
			List<WarZoneRow> list = new List<WarZoneRow>();
			foreach (NeptuneEvo.World.War.Models.WarData item in wars)
			{
				if (!ShouldReceiveWarInfoToast(player, item))
				{
					continue;
				}
				bool flag = (fractionMemberData != null && fractionMemberData.Id == item.AttackingId) || (organizationMemberData != null && organizationMemberData.Id == item.AttackingId);
				list.Add(new WarZoneRow
				{
					isAttack = flag,
					mapName = item.MapName,
					gripType = item.GripType,
					time = item.Time.ToString("dd.MM HH:mm"),
					composition = item.Composition,
					weaponsCategory = item.WeaponsCategory,
					warType = (int)item.Type,
					objectId = item.ObjectId,
					id = item.Id
				});
				int timeSec = GetTimeSec(nowMsk, item.Time);
				if (item.Type != WarType.Gangs || item.RosterPostponeCount <= 0)
				{
					if (timeSec == 15 && TryNotifyWarMilestone(item.Id, timeSec))
					{
						Notification(player, item, null, timeSec, flag, item.Position);
					}
					else if (timeSec == 30 && TryNotifyWarMilestone(item.Id, timeSec))
					{
						Notification(player, item, null, timeSec, flag, item.Position);
					}
					else if (timeSec == 60 && TryNotifyWarMilestone(item.Id, timeSec))
					{
						Notification(player, item, null, timeSec, flag, item.Position);
					}
					else if (timeSec == 120 && TryNotifyWarMilestone(item.Id, timeSec))
					{
						Notification(player, item, null, timeSec, flag, item.Position);
					}
					else if (timeSec == 180 && TryNotifyWarMilestone(item.Id, timeSec))
					{
						Notification(player, item, null, timeSec, flag, item.Position);
					}
					else if (timeSec == 240 && TryNotifyWarMilestone(item.Id, timeSec))
					{
						Notification(player, item, null, timeSec, flag, item.Position);
					}
					else if (timeSec == 300 && TryNotifyWarMilestone(item.Id, timeSec))
					{
						Notification(player, item, null, timeSec, flag, item.Position);
					}
					else if (timeSec == 600 && TryNotifyWarMilestone(item.Id, timeSec))
					{
						Notification(player, item, null, timeSec, flag, item.Position);
					}
					else if (timeSec == 900 && TryNotifyWarMilestone(item.Id, timeSec))
					{
						Notification(player, item, null, timeSec, flag, item.Position);
					}
					else if (timeSec == 1800 && TryNotifyWarMilestone(item.Id, timeSec))
					{
						Notification(player, item, null, timeSec, flag);
					}
					else if (timeSec == 3600 && TryNotifyWarMilestone(item.Id, timeSec))
					{
						Notification(player, item, null, timeSec, flag);
					}
				}
			}
			if (list.Count > 0)
			{
				ClientEvents.initWarZone(player, EventJson.Of(list));
			}
			CaptureMapGangActions.SyncGangWarNametagForPlayer(player);
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	public static void OnPlayerDisconnect(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null)
			{
				NeptuneEvo.Players.Models.WarData warData = sessionData.WarData;
				if (warData.IsWarZone)
				{
					ushort warId = warData.WarId;
					if (Wars.ContainsKey(warId))
					{
						ExitZone(player, Wars[warId], WarType.None, isDisconnect: true);
					}
				}
			}
			WarAudienceIndex.OnPlayerDisconnect(player);
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	public static bool OnPlayerDeath(ExtPlayer player, ExtPlayer? killer, uint weapon)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return false;
			}
			NeptuneEvo.Players.Models.WarData warData = sessionData.WarData;
			if (!warData.IsWarZone)
			{
				return false;
			}
			ushort warId = warData.WarId;
			if (!Wars.ContainsKey(warId))
			{
				return false;
			}
			NeptuneEvo.World.War.Models.WarData war = Wars[warId];
			if (killer != null)
			{
				if (war.Type == WarType.Gangs)
				{
					killer.AddTableScore(TableTaskId.Item31);
					GangCaptureHistory.RecordKill(player, killer, war);
				}
				if (war.Type == WarType.Mafia)
				{
					killer.AddTableScore(TableTaskId.Item25);
				}
			}
			if (war.Type == WarType.OrgWarZone)
			{
				FamilyCaptureHistory.RecordKill(player, killer, war);
			}
			if (war.Type == WarType.Gangs || war.Type == WarType.Mafia)
			{
				FractionMemberData fractionMemberData = player.GetFractionMemberData();
				if (fractionMemberData != null)
				{
					TeleportDetectMonitor.SpawnPlayerWithReset(player, NeptuneEvo.Fractions.Manager.FractionSpawns[fractionMemberData.Id]);
				}
			}
			else
			{
				OrganizationData organizationData = player.GetOrganizationData();
				if (organizationData == null)
				{
					return false;
				}
				TeleportDetectMonitor.SpawnPlayerWithReset(player, Config.ResolveOrgMapPosition(organizationData));
			}
			AddZonePoint(war, weapon, warData.IsAttacking);
			ExitZone(player, war);
			if (war.GripType == WarGripType.RetentionTerritory)
			{
				return true;
			}
			int killerId = ((killer != null) ? killer.Id : (-1));
			ushort playerId = player.Id;
			WarAudienceIndex.ForEachInZone(warId, (ExtPlayer foreachPlayer) =>
			{
				ClientEvents.countWarZone(foreachPlayer, war.AttackingCount, war.ProtectingCount, killerId, playerId, weapon.ToString());
			});
			TryFinishGangLastSurvivorWar(warId);
			if (war.Type == WarType.OrgWarZone)
			{
				TryFinishFamilyLastSurvivorWar(warId);
			}
			return true;
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
		return false;
	}

	internal static bool EvaluateWarInfoToastAccess(WarType type, bool sideRosterAssigned, bool inRoster, bool hasAssignRight, bool hasIsWar)
	{
		switch (type)
		{
		case WarType.Gangs:
			if (!sideRosterAssigned)
			{
				return hasAssignRight | hasIsWar;
			}
			return inRoster;
		case WarType.Mafia:
		case WarType.OrgWarZone:
		case WarType.OrgHouse:
			return hasAssignRight | hasIsWar;
		default:
			return true;
		}
	}

	public static bool ShouldReceiveWarInfoToast(ExtPlayer player, NeptuneEvo.World.War.Models.WarData war)
	{
		if (player == null || war == null)
		{
			return false;
		}
		switch (war.Type)
		{
		case WarType.Gangs:
		{
			int fractionId = player.GetFractionId();
			if (fractionId != war.AttackingId && fractionId != war.ProtectingId)
			{
				return false;
			}
			bool isAttack = fractionId == war.AttackingId;
			bool flag = CaptureMapGangActions.IsSideRosterAssigned(war, isAttack);
			bool inRoster = flag && CaptureMapGangActions.IsPlayerInGangWarRoster(player, war);
			bool hasAssignRight3 = player.IsFractionAccess(RankToAccess.Capture, notify: false);
			bool hasIsWar3 = player.IsFractionAccess(RankToAccess.IsWar, notify: false);
			return EvaluateWarInfoToastAccess(war.Type, flag, inRoster, hasAssignRight3, hasIsWar3);
		}
		case WarType.Mafia:
		{
			bool hasAssignRight2 = player.IsFractionAccess(RankToAccess.BizWar, notify: false);
			bool hasIsWar2 = player.IsFractionAccess(RankToAccess.IsWar, notify: false);
			return EvaluateWarInfoToastAccess(war.Type, sideRosterAssigned: false, inRoster: false, hasAssignRight2, hasIsWar2);
		}
		case WarType.OrgWarZone:
		case WarType.OrgHouse:
		{
			bool hasAssignRight = player.IsOrganizationAccess(RankToAccess.FamilyZone, notify: false);
			bool hasIsWar = player.IsOrganizationAccess(RankToAccess.IsWar, notify: false);
			return EvaluateWarInfoToastAccess(war.Type, sideRosterAssigned: false, inRoster: false, hasAssignRight, hasIsWar);
		}
		default:
			return true;
		}
	}

	private static bool ShouldReceiveWarDomeEnterToast(ExtPlayer player, NeptuneEvo.World.War.Models.WarData war, bool isAttack)
	{
		if (!IsPlayerEligibleForWarZone(player, war))
		{
			return false;
		}
		if ((war.Status == WarStatus.Protection) & isAttack)
		{
			return false;
		}
		SessionData sessionData = player.GetSessionData();
		if (sessionData != null && sessionData.WarData.IsWarZone && sessionData.WarData.WarId == war.Id)
		{
			return false;
		}
		if (IsInWarDome(player, war))
		{
			return false;
		}
		return true;
	}

	private static void NotificationDomePhase(ushort warId, string? attackText, string? protectText)
	{
		try
		{
			if (!Wars.TryGetValue(warId, out NeptuneEvo.World.War.Models.WarData war) || war == null)
			{
				return;
			}
			bool isFraction = war.Type == WarType.Gangs || war.Type == WarType.Mafia;
			WarAudienceIndex.ForEachOnlineWarSide(war, (ExtPlayer foreachPlayer) =>
			{
				bool flag;
				if (isFraction)
				{
					int fractionId = foreachPlayer.GetFractionId();
					if (fractionId == 0)
					{
						return;
					}
					flag = fractionId == war.AttackingId;
				}
				else
				{
					OrganizationMemberData organizationMemberData = foreachPlayer.GetOrganizationMemberData();
					if (organizationMemberData == null)
					{
						return;
					}
					flag = organizationMemberData.Id == war.AttackingId;
				}
				if (ShouldReceiveWarDomeEnterToast(foreachPlayer, war, flag))
				{
					string text = (flag ? attackText : protectText);
					if (!string.IsNullOrEmpty(text))
					{
						Notification(foreachPlayer, war, text, 0, flag);
					}
				}
			});
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	private static void Notification(ushort warId, string? text = null, bool isWarZone = false, int minute = 0, Vector3? wayPoint = null)
	{
		NeptuneEvo.World.War.Models.WarData war;
		try
		{
			if (!Wars.ContainsKey(warId))
			{
				return;
			}
			war = Wars[warId];
			if (isWarZone)
			{
				WarAudienceIndex.ForEachInZone(warId, (ExtPlayer foreachPlayer) =>
				{
					SessionData sessionData = foreachPlayer.GetSessionData();
					if (sessionData != null)
					{
						NeptuneEvo.Players.Models.WarData warData = sessionData.WarData;
						if (warData.IsWarZone && warId == warData.WarId)
						{
							SendTo(foreachPlayer, warData.IsAttacking);
						}
					}
				});
				return;
			}
			bool isFraction = war.Type == WarType.Gangs || war.Type == WarType.Mafia;
			WarAudienceIndex.ForEachOnlineWarSide(war, (ExtPlayer foreachPlayer) =>
			{
				bool isAttack;
				if (isFraction)
				{
					int fractionId = foreachPlayer.GetFractionId();
					if (fractionId == 0)
					{
						return;
					}
					isAttack = fractionId == war.AttackingId;
				}
				else
				{
					OrganizationMemberData organizationMemberData = foreachPlayer.GetOrganizationMemberData();
					if (organizationMemberData == null)
					{
						return;
					}
					isAttack = organizationMemberData.Id == war.AttackingId;
				}
				SendTo(foreachPlayer, isAttack);
			});
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
		void SendTo(ExtPlayer foreachPlayer, bool isAttack)
		{
			if (ShouldReceiveWarInfoToast(foreachPlayer, war))
			{
				Notification(foreachPlayer, war, text, minute, isAttack, wayPoint);
			}
		}
	}

	private static void Notification(ExtPlayer player, NeptuneEvo.World.War.Models.WarData war, string? text = null, int minute = 0, bool isAttack = false, Vector3? wayPoint = null)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			if (text == null)
			{
				string a = war.Time.ToString("dd.MM HH:mm");
				if (minute == 60)
				{
					a = "Минута";
				}
				if (minute == 30)
				{
					a = "30 секунд";
				}
				if (minute == 15)
				{
					a = "15 секунд";
				}
				if (wayPoint != null)
				{
					ClientEvents.infoWarZone(player, -1, isAttack, war.MapName, (int)war.GripType, a, war.Composition, war.WeaponsCategory, (int)war.Type, wayPoint.X, wayPoint.Y);
				}
				else
				{
					ClientEvents.infoWarZone(player, -1, isAttack, war.MapName, (int)war.GripType, a, war.Composition, war.WeaponsCategory, (int)war.Type);
				}
			}
			else
			{
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, text, 6000);
			}
			if (wayPoint != null)
			{
				ClientEvents.createWaypoint(player, wayPoint.X, wayPoint.Y);
				if (war.Type != WarType.Gangs && !sessionData.IsWarMarker)
				{
					sessionData.IsWarMarker = true;
					player.SetSharedData("warType", (ushort)((!isAttack) ? 1u : 2u));
				}
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	private static void UpdateWar(ushort warId)
	{
		try
		{
			if (!Wars.ContainsKey(warId))
			{
				return;
			}
			DateTime nowMsk = ServerTime.NowMsk;
			NeptuneEvo.World.War.Models.WarData war = Wars[warId];
			if (war.Type == WarType.Gangs && war.AttackingId != 0)
			{
				CaptureMapGangActions.SyncGangWarMinimapFlash(war);
			}
			if (war.Status == WarStatus.Create)
			{
				if (war.Time <= nowMsk)
				{
					if (war.Type == WarType.Gangs && war.AttackingId != 0)
					{
						CaptureMapGangActions.TryEnsureWarExtras(warId);
						if (!CaptureMapGangActions.IsDefenderRosterReady(war))
						{
							war.RosterPostponeCount++;
							if (war.RosterPostponeCount >= 10)
							{
								EndGangWarForfeit(warId, "defender_forfeit");
								return;
							}
							war.Time = nowMsk.AddMinutes(1.0);
							war.UpdateSchedule();
							CaptureMapGangActions.NotifyDefenderRosterRequired(war);
							CaptureMapGangActions.NotifyPostponeWaiting(war);
						}
						else if (!CaptureMapGangActions.IsAttackRosterReady(war))
						{
							war.RosterPostponeCount++;
							if (war.RosterPostponeCount >= 10)
							{
								EndGangWarForfeit(warId, "attacker_forfeit");
								return;
							}
							war.Time = nowMsk.AddMinutes(1.0);
							war.UpdateSchedule();
							CaptureMapGangActions.NotifyAttackRosterRequired(war);
							CaptureMapGangActions.NotifyAttackPostponeWaiting(war);
						}
						else
						{
							CaptureMapGangActions.TryStartGangWarLive(war);
						}
					}
					else
					{
						if (war.Type == WarType.Gangs)
						{
							return;
						}
						war.RosterPostponeCount = 0;
						war.Delete();
						if (war.AttackingId == 0)
						{
							EndWar(warId);
							return;
						}
						if (war.GripType == WarGripType.RetentionTerritory)
						{
							war.Status = WarStatus.War;
							war.Counting = WarCounting;
							war.EntryWindowLeft = 0;
							war.EntryWindowClosed = true;
							NotificationDomePhase(war.Id, "Вы можете зайти в купол.", "Вы можете зайти в купол.");
						}
						else if (war.Type == WarType.OrgWarZone)
						{
							war.Status = WarStatus.Protection;
							war.Counting = 60;
							war.EntryWindowLeft = 0;
							war.EntryWindowClosed = true;
							NotificationDomePhase(war.Id, null, "Вы можете зайти в купол.");
						}
						else
						{
							war.Status = WarStatus.Protection;
							war.Counting = ProtectionCounting;
							NotificationDomePhase(war.Id, null, "Вы можете зайти в купол.");
						}
						if (war.Type == WarType.Gangs)
						{
							GangCaptureHistory.EnsureWarStats(warId);
							CaptureMapGangActions.TryEnsureWarExtras(warId);
						}
						WarAudienceIndex.RebuildOnlineRoster(war);
						SyncWarZoneGeometry(war);
						WarAudienceIndex.ForEachOnlineWarSide(war, (ExtPlayer foreachPlayer) =>
						{
							SendWarZoneVisual(foreachPlayer, war);
						});
						OnWarZoneGoLive(war);
					}
					return;
				}
				int timeSec = GetTimeSec(nowMsk, war.Time);
				if (war.Type != WarType.Gangs || war.RosterPostponeCount <= 0)
				{
					if (timeSec == 15 && TryNotifyWarMilestone(warId, timeSec))
					{
						Notification(war.Id, null, isWarZone: false, timeSec, war.Position);
					}
					if (timeSec == 30 && TryNotifyWarMilestone(warId, timeSec))
					{
						Notification(war.Id, null, isWarZone: false, timeSec, war.Position);
					}
					if (timeSec == 60 && TryNotifyWarMilestone(warId, timeSec))
					{
						Notification(war.Id, null, isWarZone: false, timeSec, war.Position);
					}
					if (timeSec == 120 && TryNotifyWarMilestone(warId, timeSec))
					{
						Notification(war.Id, null, isWarZone: false, 0, war.Position);
					}
					if (timeSec == 180 && TryNotifyWarMilestone(warId, timeSec))
					{
						Notification(war.Id, null, isWarZone: false, 0, war.Position);
					}
					if (timeSec == 240 && TryNotifyWarMilestone(warId, timeSec))
					{
						Notification(war.Id, null, isWarZone: false, 0, war.Position);
					}
					if (timeSec == 300 && TryNotifyWarMilestone(warId, timeSec))
					{
						Notification(war.Id, null, isWarZone: false, 0, war.Position);
					}
					if (timeSec == 600 && TryNotifyWarMilestone(warId, timeSec))
					{
						Notification(war.Id, null, isWarZone: false, 0, war.Position);
					}
					if (timeSec == 900 && TryNotifyWarMilestone(warId, timeSec))
					{
						Notification(war.Id, null, isWarZone: false, 0, war.Position);
					}
					if (timeSec == 1800 && TryNotifyWarMilestone(warId, timeSec))
					{
						Notification(war.Id);
					}
					if (timeSec == 3600 && TryNotifyWarMilestone(warId, timeSec))
					{
						Notification(war.Id);
					}
				}
			}
			else if (war.Status == WarStatus.Protection)
			{
				if (war.Type == WarType.Gangs)
				{
					CaptureMapGangActions.TryMigrateLegacyGangProtectionWar(war);
					return;
				}
				int counting = war.Counting;
				counting--;
				if (counting <= 0)
				{
					war.Status = WarStatus.War;
					war.Counting = WarCounting;
					war.EntryWindowLeft = 0;
					war.EntryWindowClosed = true;
					if (war.Type == WarType.OrgWarZone)
					{
						NotificationDomePhase(war.Id, "Вы можете зайти в купол.", "Вы можете зайти в купол.");
						OnWarZoneGoLive(war);
					}
					else
					{
						NotificationDomePhase(war.Id, "Вы можете зайти в купол.", null);
						OnWarZoneGoLive(war);
					}
				}
				else
				{
					war.Counting = (ushort)counting;
					TickWarZoneEntryAttempts(war);
					TickWarDomeExitChecks(war);
					if (war.Type == WarType.OrgWarZone)
					{
						BroadcastFamilyCapturePhaseHud(war);
					}
				}
			}
			else
			{
				if (war.Status != WarStatus.War)
				{
					return;
				}
				if (war.Type == WarType.Gangs)
				{
					if (!war.EntryWindowClosed && war.EntryWindowLeft > 0)
					{
						CaptureMapGangActions.TickGangEntryReminders(war);
						war.EntryWindowLeft--;
						if (war.EntryWindowLeft <= 0)
						{
							CaptureMapGangActions.TickGangEntryAttempts(war);
							CaptureMapGangActions.CloseGangEntryWindow(war);
						}
						if (!Wars.ContainsKey(warId))
						{
							return;
						}
					}
					TickGangWarDomeExitChecks(war);
					TickGangWarCountdown(war, warId);
					if (Wars.ContainsKey(warId) && war.GripType == WarGripType.LastSurvivor)
					{
						TryFinishGangLastSurvivorWar(warId);
					}
					return;
				}
				if (war.Type == WarType.Gangs && war.GripType == WarGripType.LastSurvivor && CaptureMapGangActions.IsDefenderRosterReady(war) && war.ProtectingPlayersInZoneCount == 0 && war.AttackingPlayersInZone > 0 && !war.IsStartWar)
				{
					EndGangWarForfeit(warId, "defender_no_show");
					return;
				}
				if (war.Type == WarType.OrgWarZone)
				{
					CloseLegacyFamilyEntryWindow(war);
				}
				if (war.Type != WarType.OrgWarZone || war.GripType != WarGripType.LastSurvivor || !TryFinishFamilyLastSurvivorWar(warId))
				{
					if (war.GripType == WarGripType.RetentionTerritory)
					{
						UpdateRetentionTerritory(warId);
					}
					TickWarZoneEntryAttempts(war);
					TickWarDomeExitChecks(war);
					TickGangWarCountdown(war, warId);
					if (Wars.ContainsKey(warId) && war.Type == WarType.Gangs && war.GripType == WarGripType.LastSurvivor)
					{
						TryFinishGangLastSurvivorWar(warId);
					}
				}
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	private static bool TryFinishFamilyLastSurvivorWar(ushort warId)
	{
		if (!Wars.TryGetValue(warId, out NeptuneEvo.World.War.Models.WarData value))
		{
			return false;
		}
		if (value.Type != WarType.OrgWarZone || value.GripType != WarGripType.LastSurvivor)
		{
			return false;
		}
		if (value.Status != WarStatus.War)
		{
			return false;
		}
		if (!value.IsStartWar)
		{
			return false;
		}
		if (value.AttackingPlayersInZone > 0 && value.ProtectingPlayersInZone > 0)
		{
			return false;
		}
		if (value.AttackingPlayersInZone <= 0 && value.ProtectingPlayersInZone <= 0)
		{
			return false;
		}
		if (value.AttackingPlayersInZone <= 0)
		{
			value.AttackingCount = 0;
			if (value.ProtectingCount == 0)
			{
				value.ProtectingCount = 1;
			}
		}
		else
		{
			value.ProtectingCount = 0;
			if (value.AttackingCount == 0)
			{
				value.AttackingCount = 1;
			}
		}
		EndWar(warId);
		return true;
	}

	private static void UpdateRetentionTerritory(ushort warId)
	{
		try
		{
			if (!Wars.ContainsKey(warId))
			{
				return;
			}
			NeptuneEvo.World.War.Models.WarData war = Wars[warId];
			if (war.Counting % 10 != 0)
			{
				return;
			}
			WarAudienceIndex.ForEachInZone(warId, (ExtPlayer foreachPlayer) =>
			{
				SessionData sessionData = foreachPlayer.GetSessionData();
				if (sessionData != null)
				{
					NeptuneEvo.Players.Models.WarData warData = sessionData.WarData;
					if (warData.IsWarZone && warId == warData.WarId)
					{
						if (warData.IsAttacking)
						{
							war.AttackingCount++;
						}
						else
						{
							war.ProtectingCount++;
						}
					}
				}
			});
			WarAudienceIndex.ForEachInZone(warId, (ExtPlayer foreachPlayer) =>
			{
				ClientEvents.countWarZone(foreachPlayer, war.AttackingCount, war.ProtectingCount);
			});
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	private static void EndWar(ushort warId)
	{
		try
		{
			if (!Wars.ContainsKey(warId))
			{
				return;
			}
			NeptuneEvo.World.War.Models.WarData war = Wars[warId];
			WarGripType gripType = war.GripType;
			war.GripType = WarGripType.Destroy;
			bool flag = war.AttackingCount == war.ProtectingCount;
			bool flag2 = war.AttackingCount > war.ProtectingCount || war.ProtectingId == 0;
			if (war.Type == WarType.OrgWarZone && gripType == WarGripType.LastSurvivor)
			{
				if (war.AttackingPlayersInZone > 0 && war.ProtectingPlayersInZone <= 0)
				{
					flag2 = true;
					flag = false;
				}
				else if (war.ProtectingPlayersInZone > 0 && war.AttackingPlayersInZone <= 0)
				{
					flag2 = false;
					flag = false;
				}
				else if (war.AttackingPlayersInZone > 0 && war.ProtectingPlayersInZoneCount == 0)
				{
					flag2 = true;
					flag = false;
				}
			}
			if (war.Type == WarType.Gangs && gripType == WarGripType.LastSurvivor && war.AttackingPlayersInZone > 0 && war.ProtectingPlayersInZone <= 0)
			{
				flag2 = true;
				flag = false;
			}
			else if (war.Type == WarType.Gangs && gripType == WarGripType.LastSurvivor && war.IsStartWar && (war.AttackingPlayersInZone <= 0 || war.ProtectingPlayersInZone <= 0) && (war.AttackingPlayersInZone > 0 || war.ProtectingPlayersInZone > 0))
			{
				flag2 = war.AttackingPlayersInZone > 0;
				flag = false;
			}
			else if (flag && gripType == WarGripType.LastSurvivor && war.ProtectingId != 0 && war.AttackingPlayersInZone > war.ProtectingPlayersInZone)
			{
				flag2 = true;
			}
			if (war.Type == WarType.Gangs && gripType == WarGripType.LastSurvivor)
			{
				int num = WarAudienceIndex.CountGracePending(war.Id, isAttack: true);
				int num2 = WarAudienceIndex.CountGracePending(war.Id, isAttack: false);
				int num3 = war.AttackingPlayersInZone + num;
				int num4 = war.ProtectingPlayersInZone + num2;
				int num5 = CaptureMapGangActions.CountGangWarEnteredRoster(war, isAttack: true);
				int num6 = CaptureMapGangActions.CountGangWarEnteredRoster(war, isAttack: false);
				if (num5 > 0 && num3 <= 0)
				{
					flag2 = num4 <= 0 && num6 > 0 && war.AttackingCount > war.ProtectingCount;
					flag = false;
				}
				else if (num6 > 0 && num4 <= 0)
				{
					flag2 = num3 > 0 || num5 <= 0 || war.AttackingCount > war.ProtectingCount;
					flag = false;
				}
				else if (num3 <= 0 && num4 <= 0 && (num5 > 0 || num6 > 0) && war.AttackingCount != war.ProtectingCount)
				{
					flag2 = war.AttackingCount > war.ProtectingCount;
					flag = false;
				}
			}
			ushort num7 = (flag2 ? war.AttackingId : war.ProtectingId);
			if (war.Type == WarType.OrgWarZone)
			{
				FamilyCaptureLog.RecordFinished(war, num7, flag);
			}
			WarAudienceIndex.ForEachInZone(warId, (ExtPlayer foreachPlayer) =>
			{
				SessionData sessionData = foreachPlayer.GetSessionData();
				if (sessionData != null)
				{
					NeptuneEvo.Players.Models.WarData warData = sessionData.WarData;
					if (warData.IsWarZone && warId == warData.WarId)
					{
						ExitZone(foreachPlayer, war);
					}
				}
			});
			WarAudienceIndex.ForEachOnlineWarSide(war, (ExtPlayer foreachPlayer) =>
			{
				SessionData sessionData = foreachPlayer.GetSessionData();
				if (sessionData != null)
				{
					ClientEvents.destroyWarZone(foreachPlayer, war.Id.ToString());
					if (sessionData.IsWarMarker)
					{
						sessionData.IsWarMarker = false;
						foreachPlayer.SetSharedData("warType", 0);
					}
				}
			});
			switch (war.Type)
			{
			case WarType.OrgWarZone:
				if (flag)
				{
					NeptuneEvo.Fractions.Manager.SendCoolOrganizationMsg(war.ProtectingId, "Война", "Ничья", "Вы сыграли в ничью.", "", 10000);
					NeptuneEvo.Fractions.Manager.SendCoolOrganizationMsg(war.AttackingId, "Война", "Ничья", "Вы сыграли в ничью.", "", 10000);
				}
				else if (flag2)
				{
					NeptuneEvo.Fractions.Manager.SendCoolOrganizationMsg(war.ProtectingId, "Война", "Поражение", "Вы проиграли войну и потеряли территорию :(", "", 10000);
					NeptuneEvo.Fractions.Manager.SendCoolOrganizationMsg(war.AttackingId, "Война", "Победа", "Вы победили! Территория переходит под ваш контроль, поздравляем!", "", 10000);
				}
				else
				{
					NeptuneEvo.Fractions.Manager.SendCoolOrganizationMsg(war.ProtectingId, "Война", "Победа", "Вы удержали территорию! Поздравляем!", "", 10000);
					NeptuneEvo.Fractions.Manager.SendCoolOrganizationMsg(war.AttackingId, "Война", "Поражение", "Вы проиграли! Территория остаётся у стороны защиты.", "", 10000);
				}
				break;
			case WarType.Gangs:
				if (flag2)
				{
					NeptuneEvo.Fractions.Manager.SendCoolFractionMsg(war.ProtectingId, "Капт", "Поражение", LangFunc.GetText(LangType.Ru, DataName.CaptureLoseByDef), "", 10000);
					NeptuneEvo.Fractions.Manager.SendCoolFractionMsg(war.AttackingId, "Капт", "Победа", LangFunc.GetText(LangType.Ru, DataName.CaptureWinByAttack), "", 10000);
				}
				else
				{
					NeptuneEvo.Fractions.Manager.SendCoolFractionMsg(war.ProtectingId, "Капт", "Победа", LangFunc.GetText(LangType.Ru, DataName.CaptureWinByDef), "", 10000);
					NeptuneEvo.Fractions.Manager.SendCoolFractionMsg(war.AttackingId, "Капт", "Поражение", LangFunc.GetText(LangType.Ru, DataName.CaptureLoseByAttack), "", 10000);
				}
				WarAudienceIndex.ForEachOnlineWarSide(war, (ExtPlayer foreachPlayer) =>
				{
					SessionData sessionData = foreachPlayer.GetSessionData();
					if (sessionData != null)
					{
						sessionData.UsedTPOnCaptureOrBizwar = 0;
					}
				});
				if (num7 <= 0)
				{
					break;
				}
				NeptuneEvo.Fractions.Manager.ForEachOnlineFractionMember(num7, (ExtPlayer foreachPlayer) =>
				{
					int uUID = foreachPlayer.GetUUID();
					int captureWin = EconomyConfig.CaptureWin;
					if (captureWin > 0 && uUID > 0)
					{
						EconomyGrants.EnqueueCharacterCredit($"war:capture:{warId}:{uUID}", "war", "capture_win", uUID, captureWin, "winCapture");
					}
					GameLog.Money("server", $"player({uUID})", captureWin, "winCapture");
				});
				break;
			case WarType.Mafia:
				if (flag2)
				{
					NeptuneEvo.Fractions.Manager.sendFractionMessage(war.ProtectingId, LangFunc.GetText(LangType.Ru, DataName.DefLoseBizWar));
					NeptuneEvo.Fractions.Manager.sendFractionMessage(war.AttackingId, LangFunc.GetText(LangType.Ru, DataName.AttackWinBizWar));
				}
				else
				{
					NeptuneEvo.Fractions.Manager.sendFractionMessage(war.ProtectingId, LangFunc.GetText(LangType.Ru, DataName.DefWinBizWar));
					NeptuneEvo.Fractions.Manager.sendFractionMessage(war.AttackingId, LangFunc.GetText(LangType.Ru, DataName.AttackLoseBizWar));
				}
				if (BusinessManager.BizList.ContainsKey(war.ObjectId))
				{
					Business business = BusinessManager.BizList[war.ObjectId];
					if (!flag)
					{
					}
					if (business.Type >= 0 && business.Type < BusinessManager.BusinessTypeNames.Length)
					{
						_ = BusinessManager.BusinessTypeNames[business.Type];
					}
					_ = business.Mafia;
				}
				WarAudienceIndex.ForEachOnlineWarSide(war, (ExtPlayer foreachPlayer) =>
				{
					SessionData sessionData = foreachPlayer.GetSessionData();
					if (sessionData != null)
					{
						sessionData.UsedTPOnCaptureOrBizwar = 0;
					}
				});
				if (num7 <= 0)
				{
					break;
				}
				NeptuneEvo.Fractions.Manager.ForEachOnlineFractionMember(num7, (ExtPlayer foreachPlayer) =>
				{
					int uUID = foreachPlayer.GetUUID();
					int bizwarWin = EconomyConfig.BizwarWin;
					if (bizwarWin > 0 && uUID > 0)
					{
						EconomyGrants.EnqueueCharacterCredit($"war:bizwar:{warId}:{uUID}", "war", "bizwar_win", uUID, bizwarWin, "winBiz");
					}
					GameLog.Money("server", $"player({uUID})", bizwarWin, "winBiz");
				});
				break;
			}
			switch (war.Type)
			{
			case WarType.OrgWarZone:
				NeptuneEvo.Organizations.FamilyZones.Repository.Update((byte)war.ObjectId, num7);
				break;
			case WarType.Gangs:
				GangsCapture.Update((byte)war.ObjectId, num7, war.AttackingId, war.ProtectingId);
				break;
			case WarType.Mafia:
				MafiaWars.Update((byte)war.ObjectId, num7, war.MapId, war.AttackingId, war.ProtectingId);
				if (flag2)
				{
					FractionData fractionData = NeptuneEvo.Fractions.Manager.GetFractionData(num7);
					if (fractionData != null)
					{
						FractionContractsHelper.TryBumpFromGameplay(fractionData, "bizwar");
					}
				}
				break;
			}
			if (war.Type == WarType.Gangs)
			{
				CaptureMapGangActions.CleanupGangWarVisuals(war, closePhaseHud: false);
				CaptureMapGangActions.BroadcastCapturePhaseHud(war, close: true);
				GangCaptureHistory.RecordFinished(war, num7, flag);
				CaptureMapGangActions.CleanupAllGangWarBuffs(war);
				CaptureMapGangActions.CleanupWarExtras(warId);
				ClearWarNotificationMilestones(warId);
			}
			else if (HasWarDome(war.Type))
			{
				CleanupWarDomeVisuals(war);
			}
			DestroyWarDimensionColShape(warId);
			Wars.TryRemove(warId, out NeptuneEvo.World.War.Models.WarData _);
			WarAudienceIndex.ClearWar(warId);
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	public static void Unix()
	{
		try
		{
			if (_unixWarIds == null || _unixWarCursor >= _unixWarIds.Count)
			{
				_unixWarIds = Wars.Keys.ToList();
				_unixWarCursor = 0;
				if (_unixWarIds.Count == 0)
				{
					_unixWarIds = null;
					return;
				}
			}
			int num = Math.Min(_unixWarCursor + 8, _unixWarIds.Count);
			while (_unixWarCursor < num)
			{
				UpdateWar(_unixWarIds[_unixWarCursor]);
				_unixWarCursor++;
			}
			if (_unixWarCursor >= _unixWarIds.Count)
			{
				_unixWarIds = null;
			}
		}
		catch (Exception e)
		{
			_unixWarIds = null;
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}
}
