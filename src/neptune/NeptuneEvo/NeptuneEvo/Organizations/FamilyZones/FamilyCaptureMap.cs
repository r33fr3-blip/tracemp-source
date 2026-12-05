using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NeptuneEvo.Character;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Debugs;
using NeptuneEvo.Fractions;
using NeptuneEvo.Fractions.Table.Modules;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Organizations.FamilyZones.Models;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Organizations.Player;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Table.Models;
using NeptuneEvo.Table.Models.Payloads;
using NeptuneEvo.Table.Models.Payloads.Outbound;
using NeptuneEvo.Utils;
using NeptuneEvo.World.War;
using NeptuneEvo.World.War.Models;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Redage.SDK;

namespace NeptuneEvo.Organizations.FamilyZones;

public static class FamilyCaptureMap
{
	private class PlanAttackRequest
	{
		public byte ZoneId { get; set; }

		public int Hour { get; set; }

		public int? Minute { get; set; }

		public int CountMembers { get; set; }

		public int CalibreIndex { get; set; }

		public int? GripType { get; set; }

		public int? AttackerId { get; set; }

		public int? DefenderId { get; set; }

		[JsonProperty("selectedMemberUuids")]
		public int[] SelectedUuids { get; set; } = Array.Empty<int>();

		[JsonProperty("defenderUuids")]
		public int[] DefenderUuids { get; set; } = Array.Empty<int>();
	}

	private static readonly nLog Log = new nLog("FamilyCaptureMap");

	public static void LoadFamilyAsync(ExtPlayer player, OrganizationData organizationData)
	{
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			try
			{
				await SendFamilyPayloadAsync(player, organizationData);
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "LoadFamilyAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\FamilyZones\\FamilyCaptureMap.cs", 50) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("FamilyCaptureMap admit rejected");
		}
	}

	private static async Task SendFamilyPayloadAsync(ExtPlayer player, OrganizationData organizationData)
	{
		if (!CanOpenCaptureMap(player, organizationData, notify: true))
		{
			return;
		}
		CaptureMapAdminStore.EnsureLoaded(organizationData.Id);
		object payload = await BuildFamilyPayloadAsync(player, organizationData);
		await Trigger.RunOnMainThreadAsync(() =>
		{
			if (Main.SafeEntityExists(player))
			{
				ClientEvents.client_org_main_captureMapInit(player, JsonConvert.SerializeObject(payload));
				ClientEvents.client_captureMapActionUnlock(player);
			}
		}, "SendFamilyPayloadAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\FamilyZones\\FamilyCaptureMap.cs", 73).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static void HandleAction(ExtPlayer player, OrganizationData organizationData, string action, string payload)
	{
		if (!CanOpenCaptureMap(player, organizationData, notify: true))
		{
			return;
		}
		switch (action)
		{
		case "planAttack":
			HandleFamilyPlanAttack(player, organizationData, payload);
			break;
		case "searchFamily":
			HandleSearchFamily(player, payload);
			break;
		case "broadcastMessage":
			HandleBroadcastMessage(player, organizationData, payload);
			break;
		case "notificationMarkAsRead":
			HandleNotificationMarkAsRead(player, organizationData, payload);
			break;
		case "fetchNotifications":
			LoadFamilyAsync(player, organizationData);
			break;
		case "fetchCaptureHistory":
			FamilyCaptureHistory.FetchHistory(player, organizationData);
			break;
		case "fetchCaptureDetails":
			FamilyCaptureHistory.FetchDetails(player, organizationData, payload);
			break;
		case "fetchBeatMembers":
			FamilyWarExtrasStore.FetchBeatMembers(player, organizationData);
			break;
		case "fetchWarInfo":
			FamilyWarExtrasStore.FetchWarInfo(player, organizationData, payload);
			break;
		case "saveAttackRoster":
			HandleSaveRoster(player, organizationData, payload, attack: true);
			break;
		case "saveDefendRoster":
			HandleSaveRoster(player, organizationData, payload, attack: false);
			break;
		case "cancelWar":
			HandleCancelWar(player, organizationData, payload);
			break;
		case "adminPlanAttack":
			HandleAdminPlanAttack(player, organizationData, payload);
			break;
		case "configureZone":
			if (!IsCaptureAdmin(player))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно прав", 3000);
				Unlock(player);
			}
			else
			{
				HandleConfigureZone(player, payload);
				LoadFamilyAsync(player, organizationData);
			}
			break;
		case "repaintZone":
			if (!IsCaptureAdmin(player))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно прав", 3000);
				Unlock(player);
			}
			else
			{
				HandleRepaintZone(player, payload);
				LoadFamilyAsync(player, organizationData);
			}
			break;
		case "saveConfig":
		case "saveEditedAttack":
		case "updateNumbersHideZones":
		case "executeAdminAction":
		case "processEffect":
			if (!IsCaptureAdmin(player))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно прав", 3000);
				Unlock(player);
			}
			else
			{
				CaptureMapAdminStore.SaveAction(organizationData.Id, action, payload ?? "");
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Настройки карты сохранены", 3000);
				LoadFamilyAsync(player, organizationData);
			}
			break;
		default:
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Неизвестное действие", 3000);
			Unlock(player);
			break;
		}
	}

	public static bool ClaimUnowned(ExtPlayer player, byte zoneId)
	{
		if (!player.IsOrganizationAccess(RankToAccess.FamilyZone))
		{
			Unlock(player);
			return false;
		}
		OrganizationMemberData member = player.GetOrganizationMemberData();
		if (member == null)
		{
			Fail(player, "Вы не состоите в семье");
			return false;
		}
		OrganizationData organizationData = Manager.GetOrganizationData(member.Id);
		if (organizationData == null)
		{
			Fail(player, "Вы не состоите в семье");
			return false;
		}
		if (organizationData.IsFrozen())
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ваша семья заморожена и не может участвовать в войнах за зоны", 8000);
			Unlock(player);
			return false;
		}
		if (!Repository.FamilyZones.TryGetValue(zoneId, out FamilyZoneData familyZone))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Зона не найдена", 3000);
			Unlock(player);
			return false;
		}
		if (familyZone.OrganizationId == member.Id)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Эта зона и так ваша", 3000);
			Unlock(player);
			return false;
		}
		if (familyZone.OrganizationId > 0)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Зона уже занята — запланируйте атаку", 3000);
			Unlock(player);
			return false;
		}
		if (HasActiveOrgWarOnZone(zoneId))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "На данную зону уже идет захват", 3000);
			Unlock(player);
			return false;
		}
		if (!Repository.TryCanAttack(player, ServerTime.NowMsk, 0, (ushort)member.Id, 0))
		{
			Unlock(player);
			return false;
		}
		Repository.Update(zoneId, member.Id);
		Repository.CommitAttackSlots(0, (ushort)member.Id, 0);
		Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Зона " + familyZone.Name + " перешла под контроль вашей семьи", 5000);
		NeptuneEvo.Fractions.Manager.SendCoolOrganizationMsg(member.Id, "Капт", "Зона захвачена", "Зона " + familyZone.Name + " перешла под контроль вашей семьи", "", 10000);
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 1;
			try
			{
				await FamilyCaptureLog.RecordClaimed(member.Id, zoneId, familyZone.Name);
				await SendFamilyPayloadAsync(player, organizationData);
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "ClaimUnowned", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\FamilyZones\\FamilyCaptureMap.cs", 241) != TaskQueueAdmitResult.Accepted)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
		}
		return true;
	}

	private static bool CanOpenCaptureMap(ExtPlayer player, OrganizationData organizationData, bool notify)
	{
		if (organizationData == null || !MaterialPerks.Has(organizationData.Id, "controlWar"))
		{
			if (notify)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Откройте улучшение «Контроль территорий»", 3000);
				Unlock(player);
			}
			return false;
		}
		if (IsCaptureAdmin(player) || player.IsOrganizationAccess(RankToAccess.FamilyZone, notify: false) || player.IsOrganizationAccess(RankToAccess.IsWar, notify: false))
		{
			return true;
		}
		if (notify)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно прав для карты захвата", 3000);
			Unlock(player);
		}
		return false;
	}

	private static bool IsCaptureAdmin(ExtPlayer player)
	{
		return CommandsAccess.HasMinAdminRank(player, "familycaptureadmin");
	}

	private static void Unlock(ExtPlayer player)
	{
		if (player == null)
		{
			return;
		}
		Trigger.SetMainTask(() =>
		{
			if (Main.SafeEntityExists(player))
			{
				ClientEvents.client_captureMapActionUnlock(player);
			}
		}, "Unlock", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\FamilyZones\\FamilyCaptureMap.cs", 292);
	}

	private static void Fail(ExtPlayer player, string message)
	{
		Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, message, 3000);
		Unlock(player);
	}

	private static void HandleFamilyPlanAttack(ExtPlayer player, OrganizationData organizationData, string payload)
	{
		if (!TryParsePlanAttack(payload, out PlanAttackRequest dto))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Неверные параметры атаки", 3000);
			Unlock(player);
		}
		else if (!Repository.FamilyZones.ContainsKey(dto.ZoneId))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Зона не найдена", 3000);
			Unlock(player);
		}
		else if (Repository.FamilyZones[dto.ZoneId].OrganizationId == 0)
		{
			ClaimUnowned(player, dto.ZoneId);
		}
		else
		{
			ScheduleFamilyAttack(player, organizationData, dto);
		}
	}

	private static void ScheduleFamilyAttack(ExtPlayer player, OrganizationData organizationData, PlanAttackRequest dto)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			Fail(player, "Не удалось запланировать атаку");
			return;
		}
		if (!player.IsOrganizationAccess(RankToAccess.FamilyZone))
		{
			Unlock(player);
			return;
		}
		OrganizationMemberData organizationMemberData = player.GetOrganizationMemberData();
		if (organizationMemberData == null)
		{
			Fail(player, "Вы не состоите в семье");
			return;
		}
		if (!Repository.FamilyZones.TryGetValue(dto.ZoneId, out FamilyZoneData value))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Зона не найдена", 3000);
			Unlock(player);
			return;
		}
		if (value.OrganizationId == organizationMemberData.Id)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Эта зона и так ваша", 3000);
			Unlock(player);
			return;
		}
		if (value.OrganizationId <= 0)
		{
			ClaimUnowned(player, dto.ZoneId);
			return;
		}
		if (HasActiveOrgWarOnZone(value.Id))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "На данную зону уже идет захват", 3000);
			Unlock(player);
			return;
		}
		FillWarData(sessionData, value, (ushort)organizationMemberData.Id, (ushort)value.OrganizationId);
		if (!TryScheduleWar(player, organizationData, dto, isAdmin: false))
		{
			Unlock(player);
		}
	}

	private static void HandleAdminPlanAttack(ExtPlayer player, OrganizationData organizationData, string payload)
	{
		if (!IsCaptureAdmin(player))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно прав", 3000);
			Unlock(player);
			return;
		}
		if (!TryParsePlanAttack(payload, out PlanAttackRequest dto) || !Repository.FamilyZones.ContainsKey(dto.ZoneId))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Неверные параметры атаки", 3000);
			Unlock(player);
			return;
		}
		FamilyZoneData familyZoneData = Repository.FamilyZones[dto.ZoneId];
		int num = dto.AttackerId ?? organizationData.Id;
		int num2 = dto.DefenderId.GetValueOrDefault();
		if (num2 <= 0)
		{
			num2 = familyZoneData.OrganizationId;
		}
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			Fail(player, "Не удалось запланировать атаку");
			return;
		}
		FillWarData(sessionData, familyZoneData, (ushort)num, (ushort)Math.Max(0, num2));
		if (HasActiveOrgWarOnZone(familyZoneData.Id))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "На данную зону уже идет захват", 3000);
			Unlock(player);
		}
		else if (!TryScheduleWar(player, organizationData, dto, isAdmin: true))
		{
			Unlock(player);
		}
		else
		{
			GameLog.Admin(player.GetCharacterData()?.UUID, $"familycaptureadmin adminPlanAttack zone={dto.ZoneId} attacker={num} defender={num2}");
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Админ-атака запланирована", 3000);
		}
	}

	private static void HandleCancelWar(ExtPlayer player, OrganizationData organizationData, string payload)
	{
		if (!player.IsOrganizationAccess(RankToAccess.FamilyZone))
		{
			Unlock(player);
			return;
		}
		if (!ModulePayloadParser.TryParse<CaptureMapActionPayload>(payload, out CaptureMapActionPayload result, out string _) || result.ZoneId < 0 || result.ZoneId > 255 || !Repository.FamilyZones.TryGetValue((byte)result.ZoneId, out FamilyZoneData familyZone))
		{
			Fail(player, "Зона не найдена");
			return;
		}
		NeptuneEvo.World.War.Models.WarData warData = NeptuneEvo.World.War.Repository.Wars.Values.FirstOrDefault((NeptuneEvo.World.War.Models.WarData w) => w.Type == WarType.OrgWarZone && w.ObjectId == familyZone.Id);
		if (warData == null)
		{
			Fail(player, "Запланированная атака не найдена");
			return;
		}
		if (warData.AttackingId != organizationData.Id)
		{
			Fail(player, "Отменить может только атакующая сторона");
			return;
		}
		if (warData.Status != WarStatus.Create)
		{
			Fail(player, "Война уже началась");
			return;
		}
		if (!NeptuneEvo.World.War.Repository.Wars.TryRemove(warData.Id, out NeptuneEvo.World.War.Models.WarData value))
		{
			Fail(player, "Не удалось отменить атаку");
			return;
		}
		if (value.Status != WarStatus.Create)
		{
			if (!NeptuneEvo.World.War.Repository.Wars.TryAdd(value.Id, value))
			{
				NeptuneEvo.Debugs.Repository.Exception(new InvalidOperationException($"family cancel: war {value.Id} already started and could not be restored"));
			}
			Fail(player, "Война уже началась");
			return;
		}
		value.Delete();
		string name = familyZone.Name;
		NeptuneEvo.Fractions.Manager.SendCoolOrganizationMsg(warData.AttackingId, "Капт", "Атака отменена", "Атака на зону " + name + " отменена", "", 10000);
		if (warData.ProtectingId > 0)
		{
			NeptuneEvo.Fractions.Manager.SendCoolOrganizationMsg(warData.ProtectingId, "Капт", "Атака отменена", "Атака на зону " + name + " отменена", "", 10000);
		}
		Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Атака отменена", 3000);
		FamilyCaptureLog.RecordCancelled(warData);
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			try
			{
				await SendFamilyPayloadAsync(player, organizationData);
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "HandleCancelWar", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\FamilyZones\\FamilyCaptureMap.cs", 500) != TaskQueueAdmitResult.Accepted)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
		}
	}

	private static void FillWarData(SessionData sessionData, FamilyZoneData familyZone, ushort attackingId, ushort protectingId)
	{
		NeptuneEvo.Players.Models.WarData warData = sessionData.WarData;
		warData.ObjectId = familyZone.Id;
		warData.MapId = familyZone.Id;
		warData.MapName = familyZone.Name;
		warData.Position = familyZone.Position;
		warData.Range = 150f;
		warData.Type = WarType.OrgWarZone;
		warData.AttackingId = attackingId;
		warData.ProtectingId = protectingId;
	}

	private static bool HasActiveOrgWarOnZone(int zoneId)
	{
		return NeptuneEvo.World.War.Repository.Wars.Values.Any((NeptuneEvo.World.War.Models.WarData w) => w.Type == WarType.OrgWarZone && w.ObjectId == zoneId);
	}

	private static bool TryScheduleWar(ExtPlayer player, OrganizationData organizationData, PlanAttackRequest dto, bool isAdmin)
	{
		DateTime nowMsk = ServerTime.NowMsk;
		int num = Math.Clamp(dto.Hour, 0, 23);
		int num2 = Math.Clamp(dto.Minute.GetValueOrDefault(), 0, 59);
		if (!NeptuneEvo.World.War.Repository.TryBuildScheduledWarTime(nowMsk, num, num2, 0, out var time))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Неверное время.", 3000);
			return false;
		}
		sbyte day = ((time <= nowMsk) ? ((sbyte)1) : ((sbyte)0));
		sbyte b = (sbyte)Math.Clamp(dto.CountMembers, 0, 10);
		sbyte typeBattle = (sbyte)FamilyCaptureConfig.ResolveGripType(dto.GripType.GetValueOrDefault(), b);
		sbyte weaponsCategory = FamilyCaptureConfig.EncodeWeaponIndex(dto.CalibreIndex);
		if (!isAdmin && FamilyCaptureConfig.IsLimitedComposition(b) && (dto.SelectedUuids == null || dto.SelectedUuids.Length != b))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"Выберите ровно {b} участников состава", 4000);
			return false;
		}
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось запланировать атаку", 3000);
			return false;
		}
		ushort num3 = NeptuneEvo.World.War.Repository.War(player, sessionData.WarData, typeBattle, b, weaponsCategory, day, (sbyte)num, (sbyte)num2, !isAdmin || Main.ServerNumber == 0);
		if (num3 == 0)
		{
			return false;
		}
		if (FamilyCaptureConfig.IsLimitedComposition(b) && dto.SelectedUuids != null)
		{
			FamilyWarExtrasStore.TrySaveAttackRoster(organizationData, num3, dto.SelectedUuids);
		}
		NotifySidesScheduled(sessionData.WarData, time);
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			try
			{
				await SendFamilyPayloadAsync(player, organizationData);
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "TryScheduleWar", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\FamilyZones\\FamilyCaptureMap.cs", 572) != TaskQueueAdmitResult.Accepted)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
		}
		return true;
	}

	private static void NotifySidesScheduled(NeptuneEvo.Players.Models.WarData warData, DateTime target)
	{
		string text = warData.MapName ?? $"#{warData.ObjectId}";
		string text2 = Manager.GetOrganizationData(warData.AttackingId)?.Name ?? "-";
		if (warData.ProtectingId > 0)
		{
			NeptuneEvo.Fractions.Manager.SendCoolOrganizationMsg(warData.ProtectingId, "Капт", "Запланирована атака!", "На зону " + text + " напала семья " + text2, "", 10000);
		}
		NeptuneEvo.Fractions.Manager.SendCoolOrganizationMsg(warData.AttackingId, "Капт", "Атака запланирована", $"Зона {text} — {target:dd.MM HH:mm}", "", 10000);
	}

	private static void HandleBroadcastMessage(ExtPlayer player, OrganizationData organizationData, string message)
	{
		if (!IsCaptureAdmin(player))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно прав", 3000);
			Unlock(player);
			return;
		}
		if (string.IsNullOrWhiteSpace(message))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Введите сообщение", 3000);
			Unlock(player);
			return;
		}
		string text = message.Trim();
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 1;
			try
			{
				await FamilyCaptureLog.Notify(organizationData.Id, text);
				await SendFamilyPayloadAsync(player, organizationData);
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "HandleBroadcastMessage", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\FamilyZones\\FamilyCaptureMap.cs", 618) != TaskQueueAdmitResult.Accepted)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
		}
		NeptuneEvo.Fractions.Manager.sendOrganizationMessage(organizationData.Id, "!{#4d7bff}[Capture] " + text);
		GameLog.Admin(player.GetCharacterData()?.UUID, $"familycaptureadmin broadcast org={organizationData.Id}");
		Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Сообщение отправлено семье", 3000);
	}

	private static void HandleSaveRoster(ExtPlayer player, OrganizationData organizationData, string payload, bool attack)
	{
		if (!player.IsOrganizationAccess(RankToAccess.FamilyZone, notify: false))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно прав", 3000);
			Unlock(player);
			return;
		}
		try
		{
			JObject jObject = (string.IsNullOrWhiteSpace(payload) ? null : JObject.Parse(payload));
			ushort num = jObject?.Value<ushort?>("warId") ?? (jObject?.Value<ushort?>("WarId")).GetValueOrDefault();
			int[] uuids = jObject?["selectedUuids"]?.ToObject<int[]>() ?? jObject?["SelectedUuids"]?.ToObject<int[]>() ?? jObject?["defenderUuids"]?.ToObject<int[]>() ?? Array.Empty<int>();
			if (num == 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Война не найдена", 3000);
				Unlock(player);
			}
			else if (!(attack ? FamilyWarExtrasStore.TrySaveAttackRoster(organizationData, num, uuids) : FamilyWarExtrasStore.TrySaveDefendRoster(organizationData, num, uuids)))
			{
				int num2 = 0;
				if (NeptuneEvo.World.War.Repository.Wars.TryGetValue(num, out NeptuneEvo.World.War.Models.WarData value) && FamilyCaptureConfig.IsLimitedComposition(value.Composition))
				{
					num2 = value.Composition;
				}
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, (num2 > 0) ? $"Нужно выбрать ровно {num2} участников" : "Не удалось сохранить состав", 3000);
				Unlock(player);
			}
			else
			{
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Состав сохранён", 3000);
				LoadFamilyAsync(player, organizationData);
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
			Unlock(player);
		}
	}

	private static void HandleNotificationMarkAsRead(ExtPlayer player, OrganizationData organizationData, string payload)
	{
		if (!ModulePayloadParser.TryParse<CaptureMapActionPayload>(payload, out CaptureMapActionPayload dto, out string _) || dto.NotificationId < 1)
		{
			Unlock(player);
		}
		else if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 1;
			try
			{
				await FamilyCaptureLog.MarkRead(organizationData.Id, dto.NotificationId);
				await SendFamilyPayloadAsync(player, organizationData);
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "HandleNotificationMarkAsRead", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\FamilyZones\\FamilyCaptureMap.cs", 699) != TaskQueueAdmitResult.Accepted)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
		}
	}

	private static void HandleSearchFamily(ExtPlayer player, string payload)
	{
		try
		{
			string[] array = (payload ?? "").Split('|');
			string query = ((array.Length != 0) ? array[0].Trim() : "");
			if (string.IsNullOrEmpty(query))
			{
				ClientEvents.client_org_main_captureMapSearchResult(player, JsonConvert.SerializeObject(new RowsOnlyPayload
				{
					Rows = Array.Empty<object>()
				}));
				return;
			}
			IEnumerable<OrganizationData> source;
			if (int.TryParse(query, out var result))
			{
				OrganizationData organizationData = Manager.GetOrganizationData(result);
				source = ((organizationData == null) ? Array.Empty<OrganizationData>() : new OrganizationData[1] { organizationData });
			}
			else
			{
				source = (from o in Manager.EnumerateOrganizations()
					where o.Name != null && o.Name.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0
					select o).Take(10);
			}
			var rows = source.Select((OrganizationData o) => new
			{
				id = o.Id,
				name = o.Name
			}).ToArray();
			ClientEvents.client_org_main_captureMapSearchResult(player, JsonConvert.SerializeObject(new RowsOnlyPayload
			{
				Rows = rows
			}));
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	private static bool TryParsePlanAttack(string payload, [NotNullWhen(true)] out PlanAttackRequest? dto)
	{
		dto = null;
		if (string.IsNullOrWhiteSpace(payload) || !payload.TrimStart().StartsWith("{"))
		{
			return false;
		}
		try
		{
			dto = JsonConvert.DeserializeObject<PlanAttackRequest>(payload);
			return dto != null;
		}
		catch
		{
			return false;
		}
	}

	private static async Task<object> BuildFamilyPayloadAsync(ExtPlayer player, OrganizationData organizationData)
	{
		int orgId = player.GetOrganizationMemberData()?.Id ?? organizationData.Id;
		bool isAdmin = IsCaptureAdmin(player);
		int attackCount = FamilyCaptureConfig.UsedAttacks(organizationData);
		int defenceCount = FamilyCaptureConfig.UsedDefences(organizationData);
		(List<object>, List<object>, List<object>, int[], int[]) tuple = await FamilyCaptureLog.LoadMapLogs(orgId);
		return new
		{
			weapons = FamilyCaptureConfig.WeaponsCategory,
			compositions = FamilyCaptureConfig.Composition,
			gripTypes = FamilyCaptureConfig.TypeBattle,
			isAdmin = isAdmin,
			isFamily = true,
			organizationId = orgId,
			canConfigureZone = isAdmin,
			fightAttack = Math.Max(0, 3 - attackCount),
			fightAttackEndTime = ResolveDailyResetEndTime(attackCount, 3),
			fightDefence = Math.Max(0, 3 - defenceCount),
			fightDefenceEndTime = ResolveDailyResetEndTime(defenceCount, 3),
			selfAction = BuildSelfAction(orgId),
			zoneControl = CaptureMapZoneBuilder.BuildZoneControl(orgId),
			zonesData = CaptureMapZoneBuilder.BuildZonesData(),
			notificationIds = tuple.Item4,
			readedNotificationIds = tuple.Item5,
			maxDelayCaptureMinutes = ((Main.ServerNumber != 0) ? 60 : 0),
			zones = CaptureMapZoneBuilder.BuildFamilyZones(orgId),
			topNames = CaptureMapZoneBuilder.BuildTopNames(orgId),
			wars = BuildWarsJson(orgId),
			freezeActive = organizationData.IsFrozen(),
			canEdit = player.IsOrganizationAccess(RankToAccess.FamilyZone, notify: false),
			zonesAmount = Repository.FamilyZones.Count,
			ownedZones = Enumerable.Count(Repository.FamilyZones.Values, (FamilyZoneData z) => z.OrganizationId == organizationData.Id),
			holdRewardMoney = Repository.FamilyZoneMoney,
			holdRewardReputation = 1,
			maxAttacks = 3,
			maxDefences = 3,
			attacksLog = tuple.Item1,
			defencesLog = tuple.Item2,
			notifications = tuple.Item3,
			cefAcceleration = false,
			rebuildMap = true
		};
	}

	private static long ResolveDailyResetEndTime(int usedToday, int maxSlots)
	{
		if (usedToday < maxSlots)
		{
			return -1L;
		}
		return new DateTimeOffset(DateTime.SpecifyKind(ServerTime.NowMsk.Date.AddDays(1.0), DateTimeKind.Unspecified), TimeSpan.FromHours(3.0)).ToUnixTimeMilliseconds();
	}

	private static object? BuildSelfAction(int orgId)
	{
		NeptuneEvo.World.War.Models.WarData warData = NeptuneEvo.World.War.Repository.Wars.Values.FirstOrDefault((NeptuneEvo.World.War.Models.WarData w) => w.Type == WarType.OrgWarZone && (w.AttackingId == orgId || w.ProtectingId == orgId) && w.Status != WarStatus.Protection);
		if (warData == null)
		{
			return null;
		}
		return new
		{
			type = ((warData.AttackingId == orgId) ? "attack" : "defense"),
			zoneId = (int)warData.ObjectId,
			startTime = new DateTimeOffset(warData.Time).ToUnixTimeMilliseconds(),
			canCancel = (warData.AttackingId == orgId && warData.Status == WarStatus.Create)
		};
	}

	private static List<List<object>> BuildWarsJson(int orgId)
	{
		List<List<object>> list = new List<List<object>>();
		if (orgId <= 0)
		{
			return list;
		}
		foreach (NeptuneEvo.World.War.Models.WarData item in NeptuneEvo.World.War.Repository.Wars.Values.Where((NeptuneEvo.World.War.Models.WarData w) => w.Type == WarType.OrgWarZone && (w.AttackingId == orgId || w.ProtectingId == orgId)))
		{
			if (Repository.FamilyZones.TryGetValue((byte)item.ObjectId, out FamilyZoneData value))
			{
				bool flag = item.AttackingId == orgId;
				OrganizationData organizationData = Manager.GetOrganizationData(flag ? item.ProtectingId : item.AttackingId);
				string text = (flag ? "Атака" : "Защита");
				int num = (FamilyWarExtrasStore.GetOrEmpty(item).DefenderMemberUuids ?? Array.Empty<int>()).Length;
				bool flag2 = FamilyCaptureConfig.IsLimitedComposition(item.Composition);
				int num2 = (flag2 ? item.Composition : 0);
				list.Add(new List<object>
				{
					flag,
					string.Format("Вы {0} зоны {1} против {2} в {3:dd.MM HH:mm}", text.ToLower(), value.Name, organizationData?.Name ?? "-", item.Time),
					(int)item.GripType,
					FamilyCaptureConfig.DecodeWeaponIndex(item.WeaponsCategory),
					item.Time,
					false,
					false,
					(int)item.ObjectId,
					(int)item.Status,
					!flag2 || num >= num2,
					num,
					num2,
					0,
					0,
					false,
					(int)item.Id
				});
			}
		}
		return list;
	}

	private static bool TryGetZoneId(JToken? token, out byte zoneId)
	{
		zoneId = 0;
		if (token == null || token.Type == JTokenType.Null)
		{
			return false;
		}
		int result;
		if (token.Type == JTokenType.Integer)
		{
			result = token.Value<int>();
		}
		else if (!int.TryParse(token.ToString(), out result))
		{
			return false;
		}
		if (result < 0 || result > 255)
		{
			return false;
		}
		zoneId = (byte)result;
		return Repository.FamilyZones.ContainsKey(zoneId);
	}

	private static void HandleConfigureZone(ExtPlayer player, string payload)
	{
		try
		{
			if (string.IsNullOrWhiteSpace(payload) || !payload.TrimStart().StartsWith("{"))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Некорректные данные зоны", 3000);
				Unlock(player);
				return;
			}
			JObject jObject = JObject.Parse(payload);
			if (!TryGetZoneId(jObject["zoneId"], out var zoneId))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Зона не найдена", 3000);
				Unlock(player);
				return;
			}
			int num = 0;
			JToken jToken = jObject["orgId"];
			if (jToken != null && int.TryParse(jToken.ToString(), out var result))
			{
				num = result;
			}
			Repository.Update(zoneId, num);
			GameLog.Admin(player.GetCharacterData()?.UUID, $"familycaptureadmin configureZone zone={zoneId} org={num}");
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, (num > 0) ? "Зона назначена организации" : "Зона освобождена", 3000);
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ошибка настройки зоны", 3000);
			Unlock(player);
		}
	}

	private static int[]? ParseCaptureColor(JToken? token)
	{
		if (token == null || token.Type == JTokenType.Null)
		{
			return null;
		}
		if (token.Type == JTokenType.Array)
		{
			if (!(token is JArray { Count: >=3 } jArray))
			{
				return null;
			}
			if (!int.TryParse(jArray[0]?.ToString(), out var result) || !int.TryParse(jArray[1]?.ToString(), out var result2) || !int.TryParse(jArray[2]?.ToString(), out var result3))
			{
				return null;
			}
			return new int[3]
			{
				Math.Clamp(result, 0, 255),
				Math.Clamp(result2, 0, 255),
				Math.Clamp(result3, 0, 255)
			};
		}
		if (token.Type != JTokenType.String)
		{
			return null;
		}
		string text = token.Value<string>()?.Trim().TrimStart('#');
		if (string.IsNullOrEmpty(text) || text.Length != 6)
		{
			return null;
		}
		try
		{
			return new int[3]
			{
				Convert.ToInt32(text.Substring(0, 2), 16),
				Convert.ToInt32(text.Substring(2, 2), 16),
				Convert.ToInt32(text.Substring(4, 2), 16)
			};
		}
		catch
		{
			return null;
		}
	}

	private static void HandleRepaintZone(ExtPlayer player, string payload)
	{
		try
		{
			if (string.IsNullOrWhiteSpace(payload) || !payload.TrimStart().StartsWith("{"))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Некорректные данные", 3000);
				Unlock(player);
				return;
			}
			JObject jObject = JObject.Parse(payload);
			int[] array = ParseCaptureColor(jObject["color"]);
			if (!TryGetZoneId(jObject["zoneId"], out var zoneId) || array == null || array.Length < 3)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Укажите зону и цвет", 3000);
				Unlock(player);
				return;
			}
			if (!Repository.FamilyZones.TryGetValue(zoneId, out FamilyZoneData value) || value.OrganizationId <= 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У зоны нет владельца", 3000);
				Unlock(player);
				return;
			}
			OrganizationData organizationData = Manager.GetOrganizationData(value.OrganizationId);
			if (organizationData == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Организация не найдена", 3000);
				Unlock(player);
				return;
			}
			organizationData.Color.Red = (byte)Math.Clamp(array[0], 0, 255);
			organizationData.Color.Green = (byte)Math.Clamp(array[1], 0, 255);
			organizationData.Color.Blue = (byte)Math.Clamp(array[2], 0, 255);
			string text = $"#{organizationData.Color.Red:X2}{organizationData.Color.Green:X2}{organizationData.Color.Blue:X2}";
			if (organizationData.ColorSchema != null)
			{
				organizationData.ColorSchema.MainColor = text;
			}
			organizationData.SaveAppearance();
			foreach (ExtPlayer item in Manager.GetMembersInOrganization(organizationData.Id))
			{
				if (!(item == null) && item.IsCharacterData())
				{
					LoadFamilyAsync(item, organizationData);
				}
			}
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Цвет зоны обновлён", 3000);
			GameLog.Admin(player.GetCharacterData()?.UUID, $"familycaptureadmin repaintZone zone={zoneId} org={organizationData.Id} color={text}");
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e, "HandleRepaintZone");
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ошибка перекраски", 3000);
			Unlock(player);
		}
	}
}
