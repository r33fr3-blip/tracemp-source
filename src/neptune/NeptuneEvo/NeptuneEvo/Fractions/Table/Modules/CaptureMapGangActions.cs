using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Threading;
using Database;
using GTANetworkAPI;
using LinqToDB.Data;
using Localization;
using MySqlConnector;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Debugs;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Table.Models;
using NeptuneEvo.Table.Models.Payloads;
using NeptuneEvo.Table.Models.Payloads.Outbound;
using NeptuneEvo.Utils;
using NeptuneEvo.World.War;
using NeptuneEvo.World.War.Models;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Fractions.Table.Modules;

public static class CaptureMapGangActions
{
	private class GangPlanAttackRequest
	{
		public byte ZoneId { get; set; }

		public int Hour { get; set; }

		public int? Minute { get; set; }

		public int CountMembers { get; set; }

		public int CalibreIndex { get; set; }

		public bool Armor { get; set; }

		public bool Resist { get; set; }

		public int[]? SelectedMemberUuids { get; set; }
	}

	public class GangWarExtras
	{
		public int[] SelectedMemberUuids { get; set; } = Array.Empty<int>();

		public int[] DefenderMemberUuids { get; set; } = Array.Empty<int>();

		public bool Armor { get; set; }

		public bool Resist { get; set; }

		public Dictionary<int, int> ArmorSnapshot { get; set; } = new Dictionary<int, int>();
	}

	private class GangSaveEditedRequest
	{
		public byte ZoneId { get; set; }

		public int AdditionalTime { get; set; }

		public int[]? SelectedMemberUuids { get; set; }

		public int CalibreIndex { get; set; }

		public bool Armor { get; set; }

		public bool Resist { get; set; }
	}

	private class BeatMemberDto
	{
		public int uuid { get; set; }

		public string? nickname { get; set; }

		public string? status { get; set; }
	}

	private const int MaxDailyAttacks = 3;

	public const int MaxRosterPostponeCount = 10;

	public const int GangEntryCounting = 60;

	public const int GangCombatCounting = 600;

	public const int GangWarTotalCounting = 600;

	public const int GangExitGraceSeconds = 3;

	public const int GangMinimapFlashBeforeSec = 300;

	public const int GangScheduleMinDelayMinutes = 1;

	public const int GangScheduleMaxDelayMinutes = 60;

	public const float GangWarDomeZTolerance = 50f;

	public const int GangZoneExitIgnoreSeconds = 3;

	private static readonly ConcurrentDictionary<ushort, bool> GangMinimapFlashState = new ConcurrentDictionary<ushort, bool>();

	public const string ForfeitStatusNoRoster = "defender_forfeit";

	public const string ForfeitStatusNoShow = "defender_no_show";

	public const string ForfeitStatusAttackNoRoster = "attacker_forfeit";

	private static readonly nLog Log = new nLog("Fractions.CaptureMapGangActions");

	private static readonly ConcurrentDictionary<ushort, GangWarExtras> WarExtras = new ConcurrentDictionary<ushort, GangWarExtras>();

	private static readonly ConcurrentDictionary<ushort, byte> WarExtrasLoading = new ConcurrentDictionary<ushort, byte>();

	private static readonly ConcurrentDictionary<ushort, DateTime> DefenderRosterNotifyCooldown = new ConcurrentDictionary<ushort, DateTime>();

	private static readonly ConcurrentDictionary<ushort, DateTime> PostponeWaitingNotifyCooldown = new ConcurrentDictionary<ushort, DateTime>();

	private static readonly ConcurrentDictionary<ushort, DateTime> AttackRosterNotifyCooldown = new ConcurrentDictionary<ushort, DateTime>();

	private static readonly ConcurrentDictionary<int, DateTime> ZoneEntryNotifyCooldown = new ConcurrentDictionary<int, DateTime>();

	private static readonly ConcurrentDictionary<int, DateTime> EntryReminderCooldown = new ConcurrentDictionary<int, DateTime>();

	private static int GetMinGangComposition()
	{
		if (Main.ServerNumber != 0)
		{
			return 2;
		}
		return 1;
	}

	public static bool TryGetExtras(ushort warId, [NotNullWhen(true)] out GangWarExtras? extras)
	{
		return WarExtras.TryGetValue(warId, out extras);
	}

	private static bool ShouldPersistWarExtras(NeptuneEvo.World.War.Models.WarData war)
	{
		if (war != null && war.Type == WarType.Gangs)
		{
			return war.AttackingId != 0;
		}
		return false;
	}

	private static void ApplyWarExtrasRow(ushort warId, DataRow row)
	{
		int[] selectedMemberUuids;
		try
		{
			selectedMemberUuids = JsonConvert.DeserializeObject<int[]>(Convert.ToString(row["selected_uuids"]) ?? "[]") ?? Array.Empty<int>();
		}
		catch
		{
			selectedMemberUuids = Array.Empty<int>();
		}
		int[] defenderMemberUuids;
		try
		{
			defenderMemberUuids = JsonConvert.DeserializeObject<int[]>(Convert.ToString(row["defender_uuids"]) ?? "[]") ?? Array.Empty<int>();
		}
		catch
		{
			defenderMemberUuids = Array.Empty<int>();
		}
		WarExtras[warId] = new GangWarExtras
		{
			SelectedMemberUuids = selectedMemberUuids,
			DefenderMemberUuids = defenderMemberUuids,
			Armor = (Convert.ToInt32(row["armor"]) != 0),
			Resist = (Convert.ToInt32(row["resist"]) != 0)
		};
	}

	public static bool TryEnsureWarExtras(ushort warId)
	{
		if (WarExtras.ContainsKey(warId))
		{
			return true;
		}
		if (!NeptuneEvo.World.War.Repository.Wars.TryGetValue(warId, out NeptuneEvo.World.War.Models.WarData value) || value.Type != WarType.Gangs)
		{
			return false;
		}
		if (!Trigger.IsOnMainThread)
		{
			if (!WarExtrasLoading.TryAdd(warId, 0))
			{
				return WarExtras.ContainsKey(warId);
			}
			try
			{
				using MySqlCommand mySqlCommand = new MySqlCommand("SELECT `selected_uuids`, `defender_uuids`, `armor`, `resist` FROM `gang_war_extras` WHERE `war_id` = @wid LIMIT 1");
				mySqlCommand.Parameters.AddWithValue("@wid", warId);
				using DataTable dataTable = MySQL.QueryRead(mySqlCommand);
				if (dataTable != null && dataTable.Rows.Count > 0)
				{
					ApplyWarExtrasRow(warId, dataTable.Rows[0]);
				}
				else
				{
					WarExtras.TryAdd(warId, new GangWarExtras());
				}
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
			finally
			{
				WarExtrasLoading.TryRemove(warId, out var _);
			}
			return WarExtras.ContainsKey(warId);
		}
		if (!WarExtrasLoading.TryAdd(warId, 0))
		{
			return WarExtras.ContainsKey(warId);
		}
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			try
			{
				using MySqlCommand cmd = new MySqlCommand("SELECT `selected_uuids`, `defender_uuids`, `armor`, `resist` FROM `gang_war_extras` WHERE `war_id` = @wid LIMIT 1");
				cmd.Parameters.AddWithValue("@wid", warId);
				using DataTable dataTable2 = await MySQL.QueryReadAsync(cmd);
				if (dataTable2 != null && dataTable2.Rows.Count > 0)
				{
					ApplyWarExtrasRow(warId, dataTable2.Rows[0]);
				}
				else
				{
					WarExtras.TryAdd(warId, new GangWarExtras());
				}
			}
			catch (Exception e2)
			{
				NeptuneEvo.Debugs.Repository.Exception(e2);
			}
			finally
			{
				WarExtrasLoading.TryRemove(warId, out var _);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "TryEnsureWarExtras", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Table\\Modules\\CaptureMapGangActions.cs", 156) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("CaptureMapGangActions admit rejected");
		}
		return WarExtras.ContainsKey(warId);
	}

	public static void LoadAllGangWarExtrasFromDb()
	{
		try
		{
			using MySqlCommand command = new MySqlCommand("SELECT `war_id`, `selected_uuids`, `defender_uuids`, `armor`, `resist` FROM `gang_war_extras`");
			using DataTable dataTable = MySQL.QueryRead(command);
			if (dataTable == null)
			{
				return;
			}
			foreach (DataRow row in dataTable.Rows)
			{
				if (row == null)
				{
					continue;
				}
				ushort num = Convert.ToUInt16(row["war_id"]);
				if (NeptuneEvo.World.War.Repository.Wars.TryGetValue(num, out NeptuneEvo.World.War.Models.WarData value) && value.Type == WarType.Gangs)
				{
					int[] selectedMemberUuids;
					try
					{
						selectedMemberUuids = JsonConvert.DeserializeObject<int[]>(Convert.ToString(row["selected_uuids"]) ?? "[]") ?? Array.Empty<int>();
					}
					catch
					{
						Log.Write($"Gang war extras: invalid roster JSON for war {num}", nLog.Type.Warn);
						selectedMemberUuids = Array.Empty<int>();
					}
					int[] defenderMemberUuids;
					try
					{
						defenderMemberUuids = JsonConvert.DeserializeObject<int[]>(Convert.ToString(row["defender_uuids"]) ?? "[]") ?? Array.Empty<int>();
					}
					catch
					{
						defenderMemberUuids = Array.Empty<int>();
					}
					WarExtras[num] = new GangWarExtras
					{
						SelectedMemberUuids = selectedMemberUuids,
						DefenderMemberUuids = defenderMemberUuids,
						Armor = (Convert.ToInt32(row["armor"]) != 0),
						Resist = (Convert.ToInt32(row["resist"]) != 0)
					};
					WarAudienceIndex.RebuildOnlineRoster(value);
				}
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	private static void SaveWarExtrasToDb(ushort warId, GangWarExtras extras)
	{
		if (extras != null)
		{
			string uuidsJson = JsonConvert.SerializeObject(extras.SelectedMemberUuids ?? Array.Empty<int>());
			string defenderJson = JsonConvert.SerializeObject(extras.DefenderMemberUuids ?? Array.Empty<int>());
			int armor = (extras.Armor ? 1 : 0);
			int resist = (extras.Resist ? 1 : 0);
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				_ = 1;
				try
				{
					await using ServerBD db = ServerDb.OpenMain();
					await db.ExecuteAsync("INSERT INTO `gang_war_extras` (`war_id`, `selected_uuids`, `defender_uuids`, `armor`, `resist`) VALUES (@wid, @uuids, @defUuids, @armor, @resist) ON DUPLICATE KEY UPDATE `selected_uuids` = VALUES(`selected_uuids`), `defender_uuids` = VALUES(`defender_uuids`), `armor` = VALUES(`armor`), `resist` = VALUES(`resist`)", new
					{
						wid = warId,
						uuids = uuidsJson,
						defUuids = defenderJson,
						armor = armor,
						resist = resist
					});
				}
				catch (Exception e)
				{
					NeptuneEvo.Debugs.Repository.Exception(e);
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "SaveWarExtrasToDb", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Table\\Modules\\CaptureMapGangActions.cs", 249) != TaskQueueAdmitResult.Accepted)
			{
				Log.Write("CaptureMapGangActions admit rejected");
			}
		}
	}

	private static void DeleteWarExtrasFromDb(ushort warId)
	{
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 1;
			try
			{
				await using ServerBD db = ServerDb.OpenMain();
				await db.ExecuteAsync("DELETE FROM `gang_war_extras` WHERE `war_id` = @wid", new
				{
					wid = warId
				});
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "DeleteWarExtrasFromDb", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Table\\Modules\\CaptureMapGangActions.cs", 275) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("CaptureMapGangActions admit rejected");
		}
	}

	private static void PersistWarExtrasIfScheduled(NeptuneEvo.World.War.Models.WarData war, GangWarExtras extras)
	{
		if (ShouldPersistWarExtras(war) && extras != null)
		{
			SaveWarExtrasToDb(war.Id, extras);
		}
	}

	public static void FetchBeatMembers(ExtPlayer player, FractionData fractionData)
	{
		try
		{
			if (!player.IsFractionAccess(RankToAccess.Capture, notify: false))
			{
				ClientEvents.client_frac_main_captureMapBeatMembers(player, JsonConvert.SerializeObject(new RowsOnlyPayload
				{
					Rows = Array.Empty<object>()
				}));
			}
			else
			{
				string a = JsonConvert.SerializeObject(new RowsOnlyPayload
				{
					Rows = GetBeatMembers(fractionData.Id)
				});
				ClientEvents.client_frac_main_captureMapBeatMembers(player, a);
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
			ClientEvents.client_frac_main_captureMapBeatMembers(player, JsonConvert.SerializeObject(new RowsOnlyPayload
			{
				Rows = Array.Empty<object>()
			}));
		}
	}

	private static void UnlockCaptureMapAction(ExtPlayer player)
	{
		Trigger.SetMainTask(() =>
		{
			try
			{
				if (!(player == null) && Main.SafeEntityExists(player))
				{
					ClientEvents.client_captureMapActionUnlock(player);
				}
			}
			catch (Exception)
			{
			}
		}, "UnlockCaptureMapAction", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Table\\Modules\\CaptureMapGangActions.cs", 326);
	}

	public static bool HandlePlanAttack(ExtPlayer player, FractionData fractionData, string payload)
	{
		if (TryParseGangPlanAttack(payload, out GangPlanAttackRequest dto) && dto.Hour >= 0 && dto.ZoneId > 0)
		{
			return ScheduleGangAttack(player, fractionData, dto);
		}
		UnlockCaptureMapAction(player);
		return false;
	}

	public static void FetchWarInfo(ExtPlayer player, FractionData fractionData, string payload)
	{
		try
		{
			int num = ParseZoneId(payload);
			if (num <= 0)
			{
				ClientEvents.client_frac_main_captureMapWarInfo(player, "{}");
				return;
			}
			NeptuneEvo.World.War.Models.WarData warData = FindGangWarByZone(num);
			if (warData == null)
			{
				ClientEvents.client_frac_main_captureMapWarInfo(player, "{}");
				return;
			}
			int id = fractionData.Id;
			bool flag = warData.AttackingId == id;
			bool flag2 = warData.ProtectingId == id;
			GangWarExtras gangWarExtras = (WarExtras.TryGetValue(warData.Id, out GangWarExtras value) ? value : new GangWarExtras());
			ushort fracId = (flag2 ? warData.ProtectingId : warData.AttackingId);
			int[] activeRoster = (flag2 ? (gangWarExtras.DefenderMemberUuids ?? Array.Empty<int>()) : (gangWarExtras.SelectedMemberUuids ?? Array.Empty<int>()));
			List<BeatMemberDto> beatMembers = GetBeatMembers(fracId);
			List<BeatMemberDto> selectedMembers = beatMembers.Where((BeatMemberDto m) => activeRoster.Contains(m.uuid)).ToList();
			List<BeatMemberDto> nonSelectedMembers = beatMembers.Where((BeatMemberDto m) => !activeRoster.Contains(m.uuid)).ToList();
			bool flag3 = warData.Time.AddSeconds(-120.0) > ServerTime.NowMsk;
			bool flag4 = flag2 && !IsDefenderRosterReady(warData);
			bool canEditRoster = player.IsFractionAccess(RankToAccess.Capture, notify: false) && (flag | flag2) && (flag4 | flag3);
			var value2 = new
			{
				index = num,
				id = num,
				attackGangName = Manager.GetName(warData.AttackingId),
				defendGangName = Manager.GetName(warData.ProtectingId),
				attacker = Manager.GetName(warData.AttackingId),
				defendGang = Manager.GetName(warData.ProtectingId),
				fractionName = Manager.GetName(warData.ProtectingId),
				countMembers = ((warData.Composition > 0) ? warData.Composition : GetMinGangComposition()),
				calibreIndex = warData.WeaponsCategory,
				hour = warData.Time.Hour,
				minute = warData.Time.Minute,
				startDate = warData.Time.ToString("dd.MM HH:mm"),
				startTime = new DateTimeOffset(warData.Time).ToUnixTimeMilliseconds(),
				isOwner = (flag && player.IsFractionAccess(RankToAccess.Capture, notify: false)),
				isDefender = flag2,
				canEdit = (flag3 && player.IsFractionAccess(RankToAccess.Capture, notify: false) && (flag | flag2)),
				canEditRoster = canEditRoster,
				canCancel = ((flag3 & flag) && player.IsFractionAccess(RankToAccess.Capture, notify: false)),
				buttonsTimeActive = flag3,
				armor = gangWarExtras.Armor,
				resist = gangWarExtras.Resist,
				selectedMembers = selectedMembers,
				nonSelectedMembers = nonSelectedMembers,
				requiredComposition = GetRequiredGangComposition(warData),
				defenderRosterReady = IsDefenderRosterReady(warData),
				defenderRosterCount = (gangWarExtras.DefenderMemberUuids ?? Array.Empty<int>()).Length,
				attackRosterReady = IsAttackRosterReady(warData),
				rosterPostponeCount = warData.RosterPostponeCount,
				rosterPostponeRemaining = Math.Max(0, 10 - warData.RosterPostponeCount),
				rosterPostponeWaiting = (warData.Status == WarStatus.Create && warData.RosterPostponeCount > 0 && !IsDefenderRosterReady(warData))
			};
			ClientEvents.client_frac_main_captureMapWarInfo(player, JsonConvert.SerializeObject(value2));
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
			ClientEvents.client_frac_main_captureMapWarInfo(player, "{}");
		}
	}

	public static bool CancelWar(ExtPlayer player, FractionData fractionData, string payload)
	{
		try
		{
			if (!player.IsFractionAccess(RankToAccess.Capture))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно прав", 3000);
				UnlockCaptureMapAction(player);
				return false;
			}
			int num = ParseZoneId(payload);
			if (num <= 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Зона не найдена", 3000);
				UnlockCaptureMapAction(player);
				return false;
			}
			NeptuneEvo.World.War.Models.WarData warData = FindGangWarByZone(num);
			if (warData == null || warData.Status != WarStatus.Create)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Запланированная атака не найдена", 3000);
				UnlockCaptureMapAction(player);
				return false;
			}
			if (warData.AttackingId != fractionData.Id)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Отменить может только атакующая сторона", 3000);
				UnlockCaptureMapAction(player);
				return false;
			}
			if (NeptuneEvo.World.War.Repository.Wars.TryRemove(warData.Id, out NeptuneEvo.World.War.Models.WarData _))
			{
				warData.Delete();
				CleanupWarExtras(warData.Id);
				GangCaptureHistory.RecordCancelled(warData);
				CleanupGangWarVisuals(warData);
				NeptuneEvo.World.War.Repository.ClearWarNotificationMilestones(warData.Id);
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Атака отменена", 3000);
				return true;
			}
			UnlockCaptureMapAction(player);
			return false;
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
			UnlockCaptureMapAction(player);
			return false;
		}
	}

	public static bool SaveEditedAttack(ExtPlayer player, FractionData fractionData, string payload)
	{
		try
		{
			if (!player.IsFractionAccess(RankToAccess.Capture))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно прав", 3000);
				UnlockCaptureMapAction(player);
				return false;
			}
			GangSaveEditedRequest gangSaveEditedRequest = null;
			if (!string.IsNullOrWhiteSpace(payload) && payload.TrimStart().StartsWith("{"))
			{
				try
				{
					gangSaveEditedRequest = JsonConvert.DeserializeObject<GangSaveEditedRequest>(payload);
				}
				catch
				{
				}
			}
			if (gangSaveEditedRequest == null || gangSaveEditedRequest.ZoneId <= 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Некорректные данные", 3000);
				UnlockCaptureMapAction(player);
				return false;
			}
			NeptuneEvo.World.War.Models.WarData warData = FindGangWarByZone(gangSaveEditedRequest.ZoneId);
			if (warData == null || warData.Status != WarStatus.Create)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Запланированная атака не найдена", 3000);
				UnlockCaptureMapAction(player);
				return false;
			}
			int id = fractionData.Id;
			if ((warData.ProtectingId != id || gangSaveEditedRequest.SelectedMemberUuids == null || gangSaveEditedRequest.SelectedMemberUuids.Length == 0 || IsDefenderRosterReady(warData)) && warData.Time.AddSeconds(-120.0) <= ServerTime.NowMsk)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Редактирование недоступно менее чем за 2 минуты до начала", 3000);
				UnlockCaptureMapAction(player);
				return false;
			}
			if (warData.ProtectingId == id)
			{
				if (gangSaveEditedRequest.AdditionalTime != 0)
				{
					warData.Time = warData.Time.AddSeconds(gangSaveEditedRequest.AdditionalTime);
					if (warData.Time <= ServerTime.NowMsk.AddMinutes(1.0))
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Некорректное время начала", 3000);
						UnlockCaptureMapAction(player);
						return false;
					}
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Время атаки изменено: {warData.Time:dd.MM HH:mm}", 3000);
					warData.UpdateSchedule();
					NeptuneEvo.World.War.Repository.ClearWarNotificationMilestones(warData.Id);
					return true;
				}
				if (gangSaveEditedRequest.SelectedMemberUuids != null && gangSaveEditedRequest.SelectedMemberUuids.Length != 0)
				{
					if (!WarExtras.TryGetValue(warData.Id, out GangWarExtras value))
					{
						value = new GangWarExtras();
						WarExtras[warData.Id] = value;
					}
					int num = ((warData.Composition > 0) ? warData.Composition : GetMinGangComposition());
					if (gangSaveEditedRequest.SelectedMemberUuids.Length != num)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"Выберите ровно {num} участник(ов)", 3000);
						UnlockCaptureMapAction(player);
						return false;
					}
					if (!ValidateSelectedMembers(id, gangSaveEditedRequest.SelectedMemberUuids))
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Некорректный состав участников", 3000);
						UnlockCaptureMapAction(player);
						return false;
					}
					int[] array = gangSaveEditedRequest.SelectedMemberUuids.ToArray();
					int[] second = value.DefenderMemberUuids ?? Array.Empty<int>();
					if (array.SequenceEqual(second))
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Нечего изменить", 3000);
						UnlockCaptureMapAction(player);
						return false;
					}
					value.DefenderMemberUuids = array;
					PersistWarExtrasIfScheduled(warData, value);
					WarAudienceIndex.RebuildOnlineRoster(warData);
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Состав защиты обновлён", 3000);
					SyncGangWarNametagIcons(warData);
					TryStartGangWarLive(warData);
					return true;
				}
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Нечего изменить", 3000);
				UnlockCaptureMapAction(player);
				return false;
			}
			if (warData.AttackingId == id)
			{
				bool flag = false;
				if (!WarExtras.TryGetValue(warData.Id, out GangWarExtras value2))
				{
					value2 = new GangWarExtras();
					WarExtras[warData.Id] = value2;
				}
				if (gangSaveEditedRequest.SelectedMemberUuids != null && gangSaveEditedRequest.SelectedMemberUuids.Length != 0)
				{
					int num2 = ((warData.Composition > 0) ? warData.Composition : GetMinGangComposition());
					if (gangSaveEditedRequest.SelectedMemberUuids.Length != num2)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"Выберите ровно {num2} участник(ов)", 3000);
						UnlockCaptureMapAction(player);
						return false;
					}
					if (!ValidateSelectedMembers(id, gangSaveEditedRequest.SelectedMemberUuids))
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Некорректный состав участников", 3000);
						UnlockCaptureMapAction(player);
						return false;
					}
					int[] array2 = gangSaveEditedRequest.SelectedMemberUuids.ToArray();
					int[] second2 = value2.SelectedMemberUuids ?? Array.Empty<int>();
					if (!array2.SequenceEqual(second2))
					{
						value2.SelectedMemberUuids = array2;
						flag = true;
					}
				}
				sbyte b = (sbyte)GangCaptureWeapons.ClampIndex(gangSaveEditedRequest.CalibreIndex);
				if (warData.WeaponsCategory != b)
				{
					warData.WeaponsCategory = b;
					flag = true;
				}
				if (value2.Armor != gangSaveEditedRequest.Armor)
				{
					value2.Armor = gangSaveEditedRequest.Armor;
					flag = true;
				}
				if (value2.Resist != gangSaveEditedRequest.Resist)
				{
					value2.Resist = gangSaveEditedRequest.Resist;
					flag = true;
				}
				if (!flag)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Нечего изменить", 3000);
					UnlockCaptureMapAction(player);
					return false;
				}
				warData.UpdateSchedule();
				PersistWarExtrasIfScheduled(warData, value2);
				WarAudienceIndex.RebuildOnlineRoster(warData);
				string displayName = GangCaptureWeapons.GetDisplayName(warData.WeaponsCategory);
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Параметры атаки обновлены — " + displayName, 3000);
				SyncGangWarNametagIcons(warData);
				TryStartGangWarLive(warData);
				return true;
			}
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Нечего изменить", 3000);
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
			UnlockCaptureMapAction(player);
			return false;
		}
		UnlockCaptureMapAction(player);
		return false;
	}

	public static int GetRequiredGangComposition(NeptuneEvo.World.War.Models.WarData war)
	{
		if (war == null || war.Composition <= 0)
		{
			return GetMinGangComposition();
		}
		return war.Composition;
	}

	public static bool IsAttackRosterReady(NeptuneEvo.World.War.Models.WarData war)
	{
		if (war == null || war.Type != WarType.Gangs)
		{
			return true;
		}
		TryEnsureWarExtras(war.Id);
		int requiredGangComposition = GetRequiredGangComposition(war);
		if (!WarExtras.TryGetValue(war.Id, out GangWarExtras value))
		{
			return false;
		}
		int[] array = value.SelectedMemberUuids ?? Array.Empty<int>();
		if (array.Length == requiredGangComposition)
		{
			return array.Distinct().Count() == array.Length;
		}
		return false;
	}

	public static bool IsDefenderRosterReady(NeptuneEvo.World.War.Models.WarData war)
	{
		if (war == null || war.Type != WarType.Gangs)
		{
			return true;
		}
		TryEnsureWarExtras(war.Id);
		int requiredGangComposition = GetRequiredGangComposition(war);
		if (!WarExtras.TryGetValue(war.Id, out GangWarExtras value))
		{
			return false;
		}
		int[] array = value.DefenderMemberUuids ?? Array.Empty<int>();
		if (array.Length == requiredGangComposition)
		{
			return array.Distinct().Count() == array.Length;
		}
		return false;
	}

	public static bool IsGangWarGoLiveDue(NeptuneEvo.World.War.Models.WarData war)
	{
		if (war == null || war.Status != WarStatus.Create)
		{
			return false;
		}
		if (!(war.Time <= ServerTime.NowMsk))
		{
			return war.RosterPostponeCount > 0;
		}
		return true;
	}

	public static void NotifyPostponeWaiting(NeptuneEvo.World.War.Models.WarData war)
	{
		if (war != null && war.Type == WarType.Gangs)
		{
			DateTime now = DateTime.Now;
			if (!PostponeWaitingNotifyCooldown.TryGetValue(war.Id, out var value) || !((now - value).TotalSeconds < 55.0))
			{
				PostponeWaitingNotifyCooldown[war.Id] = now;
				int num = Math.Max(0, 10 - war.RosterPostponeCount);
				Manager.SendCoolFractionMsg(war.AttackingId, "Капт", "Ожидание", $"Ожидание состава защиты — капт ещё не начался ({war.RosterPostponeCount}/{10} мин)", "", 10000);
				Manager.SendCoolFractionMsg(war.ProtectingId, "Капт", "Состав защиты", $"Назначьте состав в iPad — до автопобеды атаки осталось {num} мин", "", 10000);
			}
		}
	}

	public static void NotifyAttackRosterRequired(NeptuneEvo.World.War.Models.WarData war)
	{
		if (war != null && war.Type == WarType.Gangs)
		{
			DateTime now = DateTime.Now;
			if (!AttackRosterNotifyCooldown.TryGetValue(war.Id, out var value) || !((now - value).TotalSeconds < 60.0))
			{
				AttackRosterNotifyCooldown[war.Id] = now;
				int requiredGangComposition = GetRequiredGangComposition(war);
				Manager.SendCoolFractionMsg(war.AttackingId, "Капт", "Состав атаки", $"Назначьте {requiredGangComposition} атакующих в iPad до начала капта", "", 10000);
				Manager.SendCoolFractionMsg(war.ProtectingId, "Капт", "Ожидание", "Ожидание состава атаки — капт ещё не начался", "", 10000);
			}
		}
	}

	public static void NotifyAttackPostponeWaiting(NeptuneEvo.World.War.Models.WarData war)
	{
		if (war != null && war.Type == WarType.Gangs)
		{
			DateTime now = DateTime.Now;
			if (!PostponeWaitingNotifyCooldown.TryGetValue(war.Id, out var value) || !((now - value).TotalSeconds < 55.0))
			{
				PostponeWaitingNotifyCooldown[war.Id] = now;
				int num = Math.Max(0, 10 - war.RosterPostponeCount);
				Manager.SendCoolFractionMsg(war.AttackingId, "Капт", "Состав атаки", $"Назначьте состав в iPad — до отмены капта осталось {num} мин", "", 10000);
				Manager.SendCoolFractionMsg(war.ProtectingId, "Капт", "Ожидание", $"Ожидание состава атаки ({war.RosterPostponeCount}/{10} мин)", "", 10000);
			}
		}
	}

	public static void NotifyGangWarForfeit(NeptuneEvo.World.War.Models.WarData war, string forfeitStatus)
	{
		if (war != null && war.Type == WarType.Gangs)
		{
			switch (forfeitStatus)
			{
			case "defender_forfeit":
				Manager.SendCoolFractionMsg(war.AttackingId, "Капт", "Победа", "Защита не назначила состав — территория ваша", "", 10000);
				Manager.SendCoolFractionMsg(war.ProtectingId, "Капт", "Поражение", "Территория потеряна — состав защиты не был назначен", "", 10000);
				break;
			case "defender_no_show":
				Manager.SendCoolFractionMsg(war.AttackingId, "Капт", "Победа", "Защита не явилась в купол — территория ваша", "", 10000);
				Manager.SendCoolFractionMsg(war.ProtectingId, "Капт", "Поражение", "Территория потеряна — никто из защиты не зашёл в зону", "", 10000);
				break;
			case "attacker_forfeit":
				Manager.SendCoolFractionMsg(war.ProtectingId, "Капт", "Победа", "Атака не назначила состав — территория удержана", "", 10000);
				Manager.SendCoolFractionMsg(war.AttackingId, "Капт", "Поражение", "Капт отменён — состав атаки не был назначен", "", 10000);
				break;
			}
			PostponeWaitingNotifyCooldown.TryRemove(war.Id, out var value);
			DefenderRosterNotifyCooldown.TryRemove(war.Id, out value);
			AttackRosterNotifyCooldown.TryRemove(war.Id, out value);
		}
	}

	public static void CleanupGangWarVisuals(NeptuneEvo.World.War.Models.WarData war, bool closePhaseHud = true)
	{
		if (war == null || war.Type != WarType.Gangs)
		{
			return;
		}
		SetGangWarMinimapFlash(war, active: false);
		ClearGangMinimapFlashState(war.Id);
		ClearGangWarNametagIcons(war);
		NeptuneEvo.World.War.Repository.DestroyWarDimensionColShape(war.Id);
		WarAudienceIndex.ForEachOnlineWarSide(war, (ExtPlayer player) =>
		{
			ClientEvents.destroyWarZone(player, war.Id.ToString());
			ClientEvents.warZoneEnded(player, war.Id.ToString(), war.ObjectId.ToString());
			ClientEvents.client_captureMapReload(player);
			if (closePhaseHud)
			{
				ClientEvents.gangCapturePhase(player, 0, 0, 0, false, "", "", 0);
			}
		});
	}

	public static bool ShouldFlashGangWarMinimap(NeptuneEvo.World.War.Models.WarData war)
	{
		if (war == null || war.Type != WarType.Gangs || war.AttackingId == 0)
		{
			return false;
		}
		if (war.Status == WarStatus.War)
		{
			return true;
		}
		if (war.Status != WarStatus.Create)
		{
			return false;
		}
		DateTime now = DateTime.Now;
		if (war.Time <= now)
		{
			return true;
		}
		return (war.Time - now).TotalSeconds <= 300.0;
	}

	public static bool ShouldShowGangWarNametagIcon(NeptuneEvo.World.War.Models.WarData war)
	{
		return ShouldFlashGangWarMinimap(war);
	}

	public static ushort GetGangWarNametagTypeForPlayer(ExtPlayer player)
	{
		if (player == null)
		{
			return 0;
		}
		int fractionId = player.GetFractionId();
		if (fractionId == 0)
		{
			return 0;
		}
		foreach (NeptuneEvo.World.War.Models.WarData value in NeptuneEvo.World.War.Repository.Wars.Values)
		{
			if (value.Type == WarType.Gangs && value.AttackingId != 0 && (fractionId == value.AttackingId || fractionId == value.ProtectingId) && ShouldShowGangWarNametagIcon(value) && IsPlayerInGangWarRoster(player, value))
			{
				return (ushort)((fractionId != value.AttackingId) ? 1u : 2u);
			}
		}
		return 0;
	}

	public static void SyncGangWarNametagForPlayer(ExtPlayer player)
	{
		if (!(player == null))
		{
			ushort gangWarNametagTypeForPlayer = GetGangWarNametagTypeForPlayer(player);
			if (Main.GetSharedData((Entity)player, "warType", (ushort)0) != gangWarNametagTypeForPlayer)
			{
				player.SetSharedData("warType", gangWarNametagTypeForPlayer);
			}
		}
	}

	public static void SyncGangWarNametagIcons(NeptuneEvo.World.War.Models.WarData war)
	{
		if (war != null && war.Type == WarType.Gangs && war.AttackingId != 0)
		{
			TryEnsureWarExtras(war.Id);
			WarAudienceIndex.ForEachOnlineWarSide(war, SyncGangWarNametagForPlayer);
		}
	}

	public static void SyncAllGangWarNametagIcons()
	{
		foreach (NeptuneEvo.World.War.Models.WarData value in NeptuneEvo.World.War.Repository.Wars.Values)
		{
			if (value.Type == WarType.Gangs && value.AttackingId != 0)
			{
				SyncGangWarNametagIcons(value);
			}
		}
	}

	public static void ClearGangWarNametagIcons(NeptuneEvo.World.War.Models.WarData war)
	{
		if (war == null || war.Type != WarType.Gangs || war.AttackingId == 0 || !WarExtras.TryGetValue(war.Id, out GangWarExtras extras))
		{
			return;
		}
		WarAudienceIndex.ForEachOnlineRoster(war.Id, (ExtPlayer player) =>
		{
			if (IsPlayerInGangWarRoster(player, war, extras))
			{
				player.SetSharedData("warType", 0);
			}
		});
	}

	private static void SetGangWarMinimapFlash(NeptuneEvo.World.War.Models.WarData war, bool active)
	{
		if (war != null && war.Type == WarType.Gangs)
		{
			GangMinimapFlashState[war.Id] = active;
			int num = (GangsCapture.gangPointsColor.TryGetValue(war.ProtectingId, out var value) ? value : 0);
			ClientEvents.setZoneFlashForAll(war.ObjectId, active, num);
		}
	}

	public static void ClearGangMinimapFlashState(ushort warId)
	{
		GangMinimapFlashState.TryRemove(warId, out var _);
	}

	public static void SyncGangWarMinimapFlash(NeptuneEvo.World.War.Models.WarData war)
	{
		if (war != null && war.Type == WarType.Gangs && war.AttackingId != 0)
		{
			bool flag = ShouldFlashGangWarMinimap(war);
			bool flag2 = GangMinimapFlashState.TryGetValue(war.Id, out var value) & value;
			if (flag != flag2)
			{
				SetGangWarMinimapFlash(war, flag);
				SyncGangWarNametagIcons(war);
			}
		}
	}

	public static void SyncAllGangWarMinimapFlashes()
	{
		foreach (NeptuneEvo.World.War.Models.WarData value in NeptuneEvo.World.War.Repository.Wars.Values)
		{
			if (value.Type == WarType.Gangs && value.AttackingId != 0)
			{
				SyncGangWarMinimapFlash(value);
			}
		}
		SyncAllGangWarNametagIcons();
	}

	public static void NotifyGangWarZoneEntryBlocked(ExtPlayer player, NeptuneEvo.World.War.Models.WarData war)
	{
		if (war == null || war.Type != WarType.Gangs || player == null)
		{
			return;
		}
		int uUID = player.GetUUID();
		DateTime now = DateTime.Now;
		if (ZoneEntryNotifyCooldown.TryGetValue(uUID, out var value) && (now - value).TotalSeconds < 3.0)
		{
			return;
		}
		ZoneEntryNotifyCooldown[uUID] = now;
		int fractionId = player.GetFractionId();
		bool flag = fractionId == war.AttackingId;
		bool flag2 = fractionId == war.ProtectingId;
		if (!flag && !flag2)
		{
			return;
		}
		int requiredGangComposition = GetRequiredGangComposition(war);
		if (war.RetiredUuId.Contains(uUID))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы уже выбыли из этого капта", 4000);
			return;
		}
		if (flag && war.Composition > 0 && war.AttackingPlayersInZone >= war.Composition)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Состав атаки в зоне уже заполнен", 4000);
			return;
		}
		if (flag2 && war.Composition > 0 && war.ProtectingPlayersInZone >= war.Composition)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Состав защиты в зоне уже заполнен", 4000);
			return;
		}
		if (!WarExtras.TryGetValue(war.Id, out GangWarExtras value2))
		{
			if (flag2)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"Назначьте состав защиты в iPad ({requiredGangComposition} чел.)", 4000);
			}
			else
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"Назначьте состав атаки в iPad ({requiredGangComposition} чел.)", 4000);
			}
			return;
		}
		int[] source = value2.SelectedMemberUuids ?? Array.Empty<int>();
		int[] source2 = value2.DefenderMemberUuids ?? Array.Empty<int>();
		if (flag)
		{
			if (!IsAttackRosterReady(war))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"Назначьте состав атаки в iPad ({requiredGangComposition} чел.)", 4000);
				return;
			}
			if (!source.Contains(uUID))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не в составе атаки", 4000);
				return;
			}
		}
		if (flag2)
		{
			if (!IsDefenderRosterReady(war))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"Назначьте состав защиты в iPad ({requiredGangComposition} чел.)", 4000);
				return;
			}
			if (!source2.Contains(uUID))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не в составе защиты", 4000);
				return;
			}
		}
		ItemId itemId2;
		if (flag && TryGetAllowedWeaponItemId(war, out var itemId) && !GangCaptureRules.PlayerHasAllowedWeapon(player, itemId))
		{
			string displayName = GangCaptureWeapons.GetDisplayName(war.WeaponsCategory);
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Нужно оружие: " + displayName + " — возьмите в инвентарь перед входом", 4500);
		}
		else if (flag2 && TryGetAllowedWeaponItemId(war, out itemId2) && !GangCaptureRules.PlayerHasAllowedWeapon(player, itemId2))
		{
			string displayName2 = GangCaptureWeapons.GetDisplayName(war.WeaponsCategory);
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Нужно оружие: " + displayName2 + " — возьмите в инвентарь перед входом", 4500);
		}
	}

	private static bool TryGetAllowedWeaponItemId(NeptuneEvo.World.War.Models.WarData war, out ItemId itemId)
	{
		return GangCaptureRules.TryGetAllowedWeaponItemId(war, out itemId);
	}

	public static void NotifyDefenderRosterRequired(NeptuneEvo.World.War.Models.WarData war)
	{
		if (war != null && war.Type == WarType.Gangs)
		{
			DateTime now = DateTime.Now;
			if (!DefenderRosterNotifyCooldown.TryGetValue(war.Id, out var value) || !((now - value).TotalSeconds < 60.0))
			{
				DefenderRosterNotifyCooldown[war.Id] = now;
				int requiredGangComposition = GetRequiredGangComposition(war);
				Manager.SendCoolFractionMsg(war.ProtectingId, "Капт", "Состав защиты", $"Назначьте {requiredGangComposition} защитников в iPad до начала капта", "", 10000);
				Manager.SendCoolFractionMsg(war.AttackingId, "Капт", "Ожидание", "Ожидание состава защиты", "", 10000);
			}
		}
	}

	public static void NotifyGangCapturePhaseTransition(NeptuneEvo.World.War.Models.WarData war, bool defensePhase)
	{
		if (war == null || war.Type != WarType.Gangs)
		{
			return;
		}
		if (!WarExtras.TryGetValue(war.Id, out GangWarExtras extras))
		{
			TryEnsureWarExtras(war.Id);
			WarExtras.TryGetValue(war.Id, out extras);
		}
		WarAudienceIndex.ForEachOnlineRoster(war.Id, (ExtPlayer player) =>
		{
			if (IsPlayerInGangWarRoster(player, war, extras))
			{
				SessionData sessionData = player.GetSessionData();
				if (sessionData != null && sessionData.WarData.IsWarZone && sessionData.WarData.WarId == war.Id)
				{
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Капт начался — 10 мин", 8000);
				}
				else if (!war.EntryWindowClosed)
				{
					Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "1 мин на заход в купол — идите на метку", 8000);
					if (war.Position != null)
					{
						ClientEvents.createWaypoint(player, war.Position.X, war.Position.Y);
					}
				}
			}
		});
		PlayGangCaptureAlertSound(war, defensePhase ? 1 : 2);
	}

	public static bool IsPlayerInGangWarRoster(ExtPlayer player, NeptuneEvo.World.War.Models.WarData war, GangWarExtras? extras = null)
	{
		if (player == null || war == null || war.Type != WarType.Gangs)
		{
			return false;
		}
		if (extras == null && !WarExtras.TryGetValue(war.Id, out extras))
		{
			return false;
		}
		int fractionId = player.GetFractionId();
		int uUID = player.GetUUID();
		int[] source = extras.SelectedMemberUuids ?? Array.Empty<int>();
		int[] source2 = extras.DefenderMemberUuids ?? Array.Empty<int>();
		if (fractionId != war.AttackingId || !source.Contains(uUID))
		{
			if (fractionId == war.ProtectingId)
			{
				return source2.Contains(uUID);
			}
			return false;
		}
		return true;
	}

	public static bool IsSideRosterAssigned(NeptuneEvo.World.War.Models.WarData war, bool isAttack)
	{
		if (war == null || war.Type != WarType.Gangs)
		{
			return false;
		}
		if (!WarExtras.TryGetValue(war.Id, out GangWarExtras value))
		{
			return false;
		}
		return (isAttack ? (value.SelectedMemberUuids ?? Array.Empty<int>()) : (value.DefenderMemberUuids ?? Array.Empty<int>())).Length != 0;
	}

	private static void PlayGangCaptureAlertSound(NeptuneEvo.World.War.Models.WarData war, int phase)
	{
		if (war == null || war.Type != WarType.Gangs || !WarExtras.TryGetValue(war.Id, out GangWarExtras extras))
		{
			return;
		}
		WarAudienceIndex.ForEachOnlineRoster(war.Id, (ExtPlayer player) =>
		{
			if (IsPlayerInGangWarRoster(player, war, extras))
			{
				ClientEvents.gangCaptureNotifySound(player, phase);
			}
		});
	}

	public static bool TryStartGangWarLive(NeptuneEvo.World.War.Models.WarData war)
	{
		if (war == null || war.Type != WarType.Gangs || war.Status != WarStatus.Create)
		{
			return false;
		}
		TryEnsureWarExtras(war.Id);
		if (!IsDefenderRosterReady(war) || !IsAttackRosterReady(war))
		{
			return false;
		}
		if (!IsGangWarGoLiveDue(war))
		{
			return false;
		}
		StartGangWarLive(war);
		return true;
	}

	public static void StartGangWarLive(NeptuneEvo.World.War.Models.WarData war)
	{
		if (war == null || war.Type != WarType.Gangs || war.AttackingId == 0)
		{
			return;
		}
		bool flag = war.Status == WarStatus.Create;
		bool flag2 = war.Status == WarStatus.Protection;
		if (!flag && !flag2)
		{
			return;
		}
		war.RosterPostponeCount = 0;
		if (flag)
		{
			war.Delete();
		}
		war.Status = WarStatus.War;
		war.Counting = 600;
		war.EntryWindowLeft = 60;
		war.EntryWindowClosed = false;
		war.EnteredRosterUuids = new HashSet<int>();
		war.CaptureStartedAt = ServerTime.NowMsk;
		SyncWarZoneGeometry(war);
		GangCaptureHistory.EnsureWarStats(war.Id);
		TryEnsureWarExtras(war.Id);
		WarAudienceIndex.RebuildOnlineRoster(war);
		NotifyGangCapturePhaseTransition(war, defensePhase: true);
		BroadcastCapturePhaseHud(war);
		if (!WarExtras.TryGetValue(war.Id, out GangWarExtras extras))
		{
			TryEnsureWarExtras(war.Id);
		}
		WarExtras.TryGetValue(war.Id, out extras);
		WarAudienceIndex.ForEachOnlineRoster(war.Id, (ExtPlayer foreachPlayer) =>
		{
			if (IsPlayerInGangWarRoster(foreachPlayer, war, extras))
			{
				NeptuneEvo.World.War.Repository.SendWarZoneVisual(foreachPlayer, war);
			}
		});
		NeptuneEvo.World.War.Repository.OnWarZoneGoLive(war);
		NotifyGangCaptureGoLiveRoster(war, extras);
		SyncGangWarNametagIcons(war);
	}

	public static bool TryMigrateLegacyGangProtectionWar(NeptuneEvo.World.War.Models.WarData war)
	{
		if (war == null || war.Type != WarType.Gangs || war.Status != WarStatus.Protection)
		{
			return false;
		}
		TryEnsureWarExtras(war.Id);
		if (!IsDefenderRosterReady(war) || !IsAttackRosterReady(war))
		{
			Log.Write($"Gang capture legacy Protection cancel: war #{war.Id} zone #{war.ObjectId} (roster not ready)", nLog.Type.Warn);
			ForceCancelGangWar(war.ObjectId, null, "legacy_protection_roster");
			return true;
		}
		Log.Write($"Gang capture legacy Protection migrate: war #{war.Id} zone #{war.ObjectId} → go-live");
		StartGangWarLive(war);
		return true;
	}

	public static void CleanupLegacyGangProtectionWarsOnBoot()
	{
		try
		{
			foreach (NeptuneEvo.World.War.Models.WarData item in NeptuneEvo.World.War.Repository.Wars.Values.ToList())
			{
				if (item.Type == WarType.Gangs && item.Status == WarStatus.Protection)
				{
					TryMigrateLegacyGangProtectionWar(item);
				}
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	private static void NotifyGangCaptureGoLiveRoster(NeptuneEvo.World.War.Models.WarData war, GangWarExtras? extras)
	{
		if (war == null || extras == null)
		{
			return;
		}
		WarAudienceIndex.ForEachOnlineRoster(war.Id, (ExtPlayer player) =>
		{
			if (IsPlayerInGangWarRoster(player, war, extras))
			{
				SessionData sessionData = player.GetSessionData();
				if (sessionData == null || !sessionData.WarData.IsWarZone || sessionData.WarData.WarId != war.Id)
				{
					Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Капт начался — 1 мин на заход в купол", 8000);
					if (war.Position != null)
					{
						ClientEvents.createWaypoint(player, war.Position.X, war.Position.Y);
					}
				}
			}
		});
	}

	public static void TickGangEntryReminders(NeptuneEvo.World.War.Models.WarData war)
	{
		if (war == null || war.Type != WarType.Gangs || war.EntryWindowClosed || war.EntryWindowLeft <= 0)
		{
			return;
		}
		TickGangEntryAttempts(war);
		if (!WarExtras.TryGetValue(war.Id, out GangWarExtras extras))
		{
			return;
		}
		int entryLeft = war.EntryWindowLeft;
		WarAudienceIndex.ForEachOnlineRoster(war.Id, (ExtPlayer player) =>
		{
			if (IsPlayerInGangWarRoster(player, war, extras))
			{
				SessionData sessionData = player.GetSessionData();
				if (sessionData == null || !sessionData.WarData.IsWarZone || sessionData.WarData.WarId != war.Id)
				{
					if (entryLeft == 30 || entryLeft == 10)
					{
						string msg = ((entryLeft == 30) ? "30 сек на заход в купол" : "10 сек на заход в купол");
						Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, msg, 5000);
						if (war.Position != null)
						{
							ClientEvents.createWaypoint(player, war.Position.X, war.Position.Y);
						}
						if (entryLeft == 10)
						{
							ClientEvents.gangCaptureNotifySound(player, 1);
						}
					}
					else if (entryLeft % 20 == 0)
					{
						int uUID = player.GetUUID();
						DateTime now = DateTime.Now;
						if (!EntryReminderCooldown.TryGetValue(uUID, out var value) || !((now - value).TotalSeconds < 20.0))
						{
							EntryReminderCooldown[uUID] = now;
							Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Зайдите в купол — время захода истекает", 4000);
						}
					}
				}
			}
		});
	}

	public static void TickGangEntryAttempts(NeptuneEvo.World.War.Models.WarData war)
	{
		if (war == null || war.Type != WarType.Gangs || (war.EntryWindowClosed && war.EntryWindowLeft <= 0))
		{
			return;
		}
		if (!WarExtras.TryGetValue(war.Id, out GangWarExtras extras))
		{
			TryEnsureWarExtras(war.Id);
			WarExtras.TryGetValue(war.Id, out extras);
		}
		if (extras == null)
		{
			return;
		}
		WarAudienceIndex.ForEachOnlineRoster(war.Id, (ExtPlayer player) =>
		{
			if (player.IsCharacterData())
			{
				SessionData sessionData = player.GetSessionData();
				if ((sessionData == null || !sessionData.WarData.IsWarZone || sessionData.WarData.WarId != war.Id) && IsPlayerInGangWarRoster(player, war, extras) && !war.RetiredUuId.Contains(player.GetUUID()) && IsInGangWarDome(player, war))
				{
					NeptuneEvo.World.War.Repository.EntryZone(player, war.Id);
				}
			}
		});
	}

	public static void CloseGangEntryWindow(NeptuneEvo.World.War.Models.WarData war)
	{
		if (war == null || war.Type != WarType.Gangs || war.EntryWindowClosed)
		{
			return;
		}
		war.EntryWindowClosed = true;
		war.EntryWindowLeft = 0;
		if (!WarExtras.TryGetValue(war.Id, out GangWarExtras value))
		{
			TryEnsureWarExtras(war.Id);
		}
		WarExtras.TryGetValue(war.Id, out value);
		if (value == null)
		{
			return;
		}
		int[] first = value.SelectedMemberUuids ?? Array.Empty<int>();
		int[] second = value.DefenderMemberUuids ?? Array.Empty<int>();
		foreach (int item in first.Concat(second))
		{
			if (!war.EnteredRosterUuids.Contains(item))
			{
				if (!war.RetiredUuId.Contains(item))
				{
					war.RetiredUuId.Add(item);
				}
				ExtPlayer playerByUUID = Main.GetPlayerByUUID(item);
				if (!(playerByUUID == null))
				{
					Notify.Send(playerByUUID, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не успели зайти — выбыли из капта", 6000);
					BroadcastCapturePhaseHud(war, playerByUUID);
				}
			}
		}
		if (IsDefenderRosterReady(war) && war.ProtectingPlayersInZoneCount == 0 && war.AttackingPlayersInZone > 0)
		{
			NeptuneEvo.World.War.Repository.EndGangWarForfeit(war.Id, "defender_no_show");
		}
		else
		{
			NeptuneEvo.World.War.Repository.TryFinishGangCaptureWar(war.Id);
		}
	}

	public static int CountGangWarGracePending(NeptuneEvo.World.War.Models.WarData war, bool isAttack)
	{
		if (war == null)
		{
			return 0;
		}
		return WarAudienceIndex.CountGracePending(war.Id, isAttack);
	}

	public static int CountGangWarEnteredRoster(NeptuneEvo.World.War.Models.WarData war, bool isAttack)
	{
		if (war?.EnteredRosterUuids == null || war.EnteredRosterUuids.Count == 0)
		{
			return 0;
		}
		if (!WarExtras.TryGetValue(war.Id, out GangWarExtras value))
		{
			return 0;
		}
		return (isAttack ? (value.SelectedMemberUuids ?? Array.Empty<int>()) : (value.DefenderMemberUuids ?? Array.Empty<int>())).Count((int uuid) => war.EnteredRosterUuids.Contains(uuid));
	}

	public static void SyncWarZoneGeometry(NeptuneEvo.World.War.Models.WarData war)
	{
		NeptuneEvo.World.War.Repository.SyncWarZoneGeometry(war);
	}

	public static bool IsInGangWarDome(ExtPlayer player, NeptuneEvo.World.War.Models.WarData war)
	{
		return NeptuneEvo.World.War.Repository.IsInWarDome(player, war);
	}

	public static void EnsureWarDimensionColShape(NeptuneEvo.World.War.Models.WarData war)
	{
		NeptuneEvo.World.War.Repository.EnsureWarDimensionColShape(war);
	}

	public static void DestroyWarDimensionColShape(ushort warId)
	{
		NeptuneEvo.World.War.Repository.DestroyWarDimensionColShape(warId);
	}

	public static void LogGangWarZoneEntry(ExtPlayer player, NeptuneEvo.World.War.Models.WarData war, string reason, bool success = false)
	{
		NeptuneEvo.World.War.Repository.LogWarZoneEntry(player, war, reason, success);
	}

	public static void AutoEnterRosterPlayersInWarZone(NeptuneEvo.World.War.Models.WarData war)
	{
		NeptuneEvo.World.War.Repository.AutoEnterPlayersInWarZone(war);
	}

	public static void BroadcastCapturePhaseHud(NeptuneEvo.World.War.Models.WarData war, bool close = false)
	{
		if (war != null && war.Type == WarType.Gangs)
		{
			if (!WarExtras.TryGetValue(war.Id, out GangWarExtras extras))
			{
				TryEnsureWarExtras(war.Id);
				WarExtras.TryGetValue(war.Id, out extras);
			}
			WarAudienceIndex.ForEachOnlineRoster(war.Id, (ExtPlayer player) =>
			{
				BroadcastCapturePhaseHud(war, player, close, extras);
			});
		}
	}

	public static void BroadcastCapturePhaseHud(NeptuneEvo.World.War.Models.WarData war, ExtPlayer player, bool close = false, GangWarExtras? extras = null)
	{
		if (war != null && war.Type == WarType.Gangs && !(player == null) && (extras != null || WarExtras.TryGetValue(war.Id, out extras)) && IsPlayerInGangWarRoster(player, war, extras))
		{
			if (close)
			{
				ClientEvents.gangCapturePhase(player, 0, 0, 0, false, "", "", 0, false, 0, 0);
				return;
			}
			SessionData sessionData = player.GetSessionData();
			bool flag = sessionData != null && sessionData.WarData.IsWarZone && sessionData.WarData.WarId == war.Id;
			int num = Math.Max(0, (int)war.EntryWindowLeft);
			int num2 = Math.Max(0, (int)war.Counting);
			int num3 = (flag ? 2 : ((num > 0 && !war.EntryWindowClosed) ? 1 : 0));
			int num4 = (flag ? num2 : num);
			string name = Manager.GetName(war.AttackingId);
			string name2 = Manager.GetName(war.ProtectingId);
			bool flag2 = player.GetFractionId() == war.AttackingId;
			ClientEvents.gangCapturePhase(player, (num3 > 0) ? 1 : 0, num3, num4, flag2, name, name2, war.ObjectId, flag, num, num2);
		}
	}

	public static bool TryEnterGangWarZone(ExtPlayer player, NeptuneEvo.World.War.Models.WarData war)
	{
		if (war == null || war.Type != WarType.Gangs)
		{
			return true;
		}
		if (war.GripType == WarGripType.Destroy || !NeptuneEvo.World.War.Repository.Wars.ContainsKey(war.Id))
		{
			LogGangWarZoneEntry(player, war, "war_destroyed");
			return false;
		}
		int fractionId = player.GetFractionId();
		if (!WarExtras.TryGetValue(war.Id, out GangWarExtras value))
		{
			TryEnsureWarExtras(war.Id);
			WarExtras.TryGetValue(war.Id, out value);
		}
		if (value == null)
		{
			int fractionId2 = player.GetFractionId();
			if (fractionId2 == war.ProtectingId || fractionId2 == war.AttackingId)
			{
				int requiredGangComposition = GetRequiredGangComposition(war);
				if (fractionId2 == war.ProtectingId)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"Назначьте состав защиты в iPad ({requiredGangComposition} чел.)", 3000);
					LogGangWarZoneEntry(player, war, "extras_missing_defend");
					return false;
				}
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"Назначьте состав атаки в iPad ({requiredGangComposition} чел.)", 3000);
				LogGangWarZoneEntry(player, war, "extras_missing_attack");
				return false;
			}
			return true;
		}
		int uUID = player.GetUUID();
		fractionId = player.GetFractionId();
		SessionData sessionData = player.GetSessionData();
		if (sessionData != null && sessionData.WarData.IsWarZone && sessionData.WarData.WarId == war.Id)
		{
			return true;
		}
		if ((war.EntryWindowClosed || war.EntryWindowLeft <= 0) && !war.EnteredRosterUuids.Contains(uUID))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Время захода истекло", 4000);
			LogGangWarZoneEntry(player, war, "entry_window_closed");
			return false;
		}
		int requiredGangComposition2 = GetRequiredGangComposition(war);
		int[] source = value.SelectedMemberUuids ?? Array.Empty<int>();
		int[] source2 = value.DefenderMemberUuids ?? Array.Empty<int>();
		if (fractionId == war.AttackingId)
		{
			if (!IsAttackRosterReady(war))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"Назначьте состав атаки в iPad ({requiredGangComposition2} чел.)", 3000);
				LogGangWarZoneEntry(player, war, "attack_roster_not_ready");
				return false;
			}
			if (!source.Contains(uUID))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не в составе атаки", 3000);
				LogGangWarZoneEntry(player, war, "not_in_attack_roster");
				return false;
			}
		}
		if (fractionId == war.ProtectingId)
		{
			if (!IsDefenderRosterReady(war))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"Назначьте состав защиты в iPad ({requiredGangComposition2} чел.)", 3000);
				LogGangWarZoneEntry(player, war, "defend_roster_not_ready");
				return false;
			}
			if (!source2.Contains(uUID))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не в составе защиты", 3000);
				LogGangWarZoneEntry(player, war, "not_in_defend_roster");
				return false;
			}
		}
		if (!GangCaptureRules.ValidateZoneEntry(player, war, value))
		{
			LogGangWarZoneEntry(player, war, "weapon");
			return false;
		}
		GangCaptureHistory.RegisterParticipant(player, war);
		GangCaptureRules.EnforceOnZoneEntry(player, war, value);
		return true;
	}

	public static void EnforceGangCaptureRulesOnRevive(ExtPlayer player)
	{
		try
		{
			GangCaptureRules.EnforceOnRevive(player);
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	public static void OnGangWarExit(ExtPlayer player, NeptuneEvo.World.War.Models.WarData war)
	{
		if (war != null && war.Type == WarType.Gangs && WarExtras.TryGetValue(war.Id, out GangWarExtras value))
		{
			WeaponRepository.RemoveHands(player);
			GangCaptureRules.RestoreOnZoneExit(player, value);
		}
	}

	public static void CleanupAllGangWarBuffs(NeptuneEvo.World.War.Models.WarData war)
	{
		if (war == null || war.Type != WarType.Gangs || !WarExtras.TryGetValue(war.Id, out GangWarExtras value))
		{
			return;
		}
		int[] array = value.ArmorSnapshot.Keys.ToArray();
		for (int i = 0; i < array.Length; i++)
		{
			ExtPlayer playerByUUID = Main.GetPlayerByUUID(array[i]);
			if (!(playerByUUID == null) && playerByUUID.Exists)
			{
				GangCaptureRules.RestoreOnZoneExit(playerByUUID, value);
			}
		}
	}

	public static void CleanupStaleGangWarsOnBoot()
	{
		try
		{
			DateTime nowMsk = ServerTime.NowMsk;
			DateTime dateTime = nowMsk.AddMinutes(-10.0);
			foreach (NeptuneEvo.World.War.Models.WarData item in NeptuneEvo.World.War.Repository.Wars.Values.ToList())
			{
				if (item.Type == WarType.Gangs && item.Status == WarStatus.Create && !(item.Time > nowMsk))
				{
					TryEnsureWarExtras(item.Id);
					if (!IsDefenderRosterReady(item) && item.Time <= dateTime)
					{
						Log.Write($"Gang capture boot cleanup: forfeit war #{item.Id} zone #{item.ObjectId} (no defender roster, stale)");
						NeptuneEvo.World.War.Repository.EndGangWarForfeit(item.Id, "defender_forfeit");
					}
					else if (!IsAttackRosterReady(item) && item.Time <= dateTime)
					{
						Log.Write($"Gang capture boot cleanup: forfeit war #{item.Id} zone #{item.ObjectId} (no attack roster, stale)");
						NeptuneEvo.World.War.Repository.EndGangWarForfeit(item.Id, "attacker_forfeit");
					}
					else if (IsDefenderRosterReady(item) && IsAttackRosterReady(item))
					{
						Log.Write($"Gang capture boot cleanup: go-live war #{item.Id} zone #{item.ObjectId}");
						TryStartGangWarLive(item);
					}
					else
					{
						Log.Write($"Gang capture boot cleanup: resume war #{item.Id} zone #{item.ObjectId} (Time={nowMsk:HH:mm:ss})");
						item.Time = nowMsk;
					}
				}
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	public static bool ForceCancelGangWar(int zoneId, ExtPlayer? admin = null, string reason = "admin")
	{
		try
		{
			NeptuneEvo.World.War.Models.WarData war = ((zoneId > 0 && zoneId <= 65535) ? FindGangWarByZone((byte)zoneId) : null);
			if (war == null)
			{
				war = NeptuneEvo.World.War.Repository.Wars.Values.FirstOrDefault((NeptuneEvo.World.War.Models.WarData w) => w.Type == WarType.Gangs && w.Id == (ushort)zoneId);
			}
			if (war == null || war.Type != WarType.Gangs)
			{
				return false;
			}
			Log.Write(string.Format("Gang capture force cancel: war #{0} zone #{1} status={2} reason={3} admin={4}", war.Id, war.ObjectId, war.Status, reason, admin?.Name ?? "system"), nLog.Type.Warn);
			WarAudienceIndex.ForEachInZone(war.Id, (ExtPlayer player) =>
			{
				SessionData sessionData = player.GetSessionData();
				if (sessionData != null && sessionData.WarData.IsWarZone && sessionData.WarData.WarId == war.Id)
				{
					NeptuneEvo.World.War.Repository.OutWarZone(player, WarType.Gangs, war.MapId);
				}
			});
			CleanupGangWarVisuals(war);
			BroadcastCapturePhaseHud(war, close: true);
			if (war.Status == WarStatus.Create)
			{
				war.Delete();
				GangCaptureHistory.RecordCancelled(war);
			}
			CleanupAllGangWarBuffs(war);
			CleanupWarExtras(war.Id);
			NeptuneEvo.World.War.Repository.ClearWarNotificationMilestones(war.Id);
			NeptuneEvo.World.War.Repository.Wars.TryRemove(war.Id, out NeptuneEvo.World.War.Models.WarData _);
			ClearGangMinimapFlashState(war.Id);
			ClientEvents.setZoneFlashForAll(war.ObjectId, false, 0);
			if (admin != null)
			{
				Notify.Send(admin, NotifyType.Success, NotifyPosition.BottomCenter, $"Капт на зоне #{war.ObjectId} снят", 4000);
			}
			return true;
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
			return false;
		}
	}

	public static void LogGangWarForfeit(NeptuneEvo.World.War.Models.WarData war, string forfeitStatus, int winnerId)
	{
		if (war != null)
		{
			Log.Write($"Gang capture forfeit: war #{war.Id} zone #{war.ObjectId} status={forfeitStatus} winner={winnerId} attacker={war.AttackingId} defender={war.ProtectingId}");
		}
	}

	public static List<List<object>> BuildGangWarsJson(int fractionId)
	{
		List<List<object>> list = new List<List<object>>();
		if (fractionId <= 0)
		{
			return list;
		}
		foreach (NeptuneEvo.World.War.Models.WarData item2 in (from w in NeptuneEvo.World.War.Repository.Wars.Values
			where w.Type == WarType.Gangs
			where w.AttackingId == fractionId || w.ProtectingId == fractionId
			where w.Status == WarStatus.Protection || w.Status == WarStatus.War || w.Time > ServerTime.NowMsk
			orderby w.Time
			select w).ToList())
		{
			bool flag = item2.AttackingId == fractionId;
			ushort fracId = (flag ? item2.ProtectingId : item2.AttackingId);
			string text = (flag ? "атакуете" : "защищаете");
			string displayName = GangCaptureWeapons.GetDisplayName(item2.WeaponsCategory);
			GangWarExtras gangWarExtras = (WarExtras.TryGetValue(item2.Id, out GangWarExtras value) ? value : null);
			List<object> list2 = new List<object>();
			list2.Add(flag);
			list2.Add($"Вы {text} зону #{item2.ObjectId} от {Manager.GetName(fracId)} в {item2.Time:dd.MM HH:mm}, {displayName}");
			list2.Add(item2.GripType);
			list2.Add(item2.WeaponsCategory);
			list2.Add(item2.Time);
			list2.Add(gangWarExtras?.Armor ?? false);
			list2.Add(gangWarExtras?.Resist ?? false);
			list2.Add(item2.ObjectId);
			list2.Add((int)item2.Status);
			list2.Add(IsDefenderRosterReady(item2));
			list2.Add((gangWarExtras?.DefenderMemberUuids ?? Array.Empty<int>()).Length);
			list2.Add(GetRequiredGangComposition(item2));
			list2.Add(item2.RosterPostponeCount);
			list2.Add(Math.Max(0, 10 - item2.RosterPostponeCount));
			List<object> item = list2;
			list.Add(item);
		}
		return list;
	}

	public static void CleanupWarExtras(ushort warId)
	{
		WarExtras.TryRemove(warId, out GangWarExtras _);
		DeleteWarExtrasFromDb(warId);
		WarAudienceIndex.ClearWar(warId);
	}

	private static bool ScheduleGangAttack(ExtPlayer player, FractionData fractionData, GangPlanAttackRequest dto)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			UnlockCaptureMapAction(player);
			return false;
		}
		if (!player.IsFractionAccess(RankToAccess.Capture))
		{
			UnlockCaptureMapAction(player);
			return false;
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			UnlockCaptureMapAction(player);
			return false;
		}
		if (characterData.IsBannedCrime)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вам ограничили доступ к системам capture и bizwar. Причина: " + characterData.BanCrimeReason + ".", 5000);
			UnlockCaptureMapAction(player);
			return false;
		}
		if (!GangsCapture.TryValidateScheduledAttack(player, dto.ZoneId, dto.Hour))
		{
			UnlockCaptureMapAction(player);
			return false;
		}
		if (!GangsCapture.GangPoints.TryGetValue(dto.ZoneId, out GangsCapture.GangPoint value) || value.GangOwner == fractionData.Id)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouCantClaimYourRegion), 3000);
			UnlockCaptureMapAction(player);
			return false;
		}
		if (CountGangAttacksToday(fractionData.Id) >= 3)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Исчерпан дневной лимит атак", 3000);
			UnlockCaptureMapAction(player);
			return false;
		}
		GangsCapture.GangPoint gangPoint = GangsCapture.GangPoints[dto.ZoneId];
		int id = fractionData.Id;
		int num = Math.Clamp(dto.CountMembers, GetMinGangComposition(), 10);
		int[] array = dto.SelectedMemberUuids ?? Array.Empty<int>();
		if (array.Length != num)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"Выберите ровно {num} участник(ов)", 3000);
			UnlockCaptureMapAction(player);
			return false;
		}
		if (!ValidateSelectedMembers(id, array))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Некорректный состав участников", 3000);
			UnlockCaptureMapAction(player);
			return false;
		}
		NeptuneEvo.Players.Models.WarData warData = sessionData.WarData;
		warData.ObjectId = dto.ZoneId;
		warData.Type = WarType.Gangs;
		warData.MapName = string.Empty;
		warData.MapId = dto.ZoneId;
		warData.Position = GangsCapture.gangZones[dto.ZoneId];
		warData.Range = GangsCapture.WarZoneRange;
		warData.AttackingId = (ushort)id;
		warData.ProtectingId = (ushort)gangPoint.GangOwner;
		DateTime nowMsk = ServerTime.NowMsk;
		int num2 = Math.Clamp(dto.Hour, 0, 23);
		int num3 = Math.Clamp(dto.Minute.GetValueOrDefault(), 0, 59);
		if (!NeptuneEvo.World.War.Repository.TryBuildScheduledWarTime(nowMsk, num2, num3, 0, out var time))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Неверное время.", 3000);
			UnlockCaptureMapAction(player);
			return false;
		}
		sbyte day = ((time <= nowMsk) ? ((sbyte)1) : ((sbyte)0));
		sbyte b = (sbyte)GangCaptureWeapons.ClampIndex(dto.CalibreIndex);
		string displayName = GangCaptureWeapons.GetDisplayName(b);
		ushort num4 = NeptuneEvo.World.War.Repository.War(player, warData, 3, (sbyte)num, b, day, (sbyte)num2, (sbyte)num3);
		if (num4 == 0)
		{
			UnlockCaptureMapAction(player);
			return false;
		}
		GangCaptureHistory.EnsureWarStats(num4);
		WarExtras[num4] = new GangWarExtras
		{
			SelectedMemberUuids = array.ToArray(),
			Armor = dto.Armor,
			Resist = dto.Resist
		};
		if (NeptuneEvo.World.War.Repository.Wars.TryGetValue(num4, out NeptuneEvo.World.War.Models.WarData value2))
		{
			PersistWarExtrasIfScheduled(value2, WarExtras[num4]);
			WarAudienceIndex.RebuildOnlineRoster(value2);
		}
		Manager.SendCoolFractionMsg(warData.ProtectingId, "Капт", "Запланирована атака!", LangFunc.GetText(LangType.Ru, DataName.CaptureAlertDefend, Manager.GetName(warData.AttackingId)), "", 10000);
		Manager.SendCoolFractionMsg(warData.ProtectingId, "Капт", "Состав защиты", "На вашу территорию запланирован капт — назначьте состав защиты в iPad", "", 10000);
		Manager.SendCoolFractionMsg(warData.AttackingId, "Капт", "Атака запланирована", $"Зона #{dto.ZoneId} — {time:dd.MM HH:mm}, {displayName}", "", 10000);
		return true;
	}

	private static List<BeatMemberDto> GetBeatMembers(int fracId)
	{
		List<BeatMemberDto> list = new List<BeatMemberDto>();
		Manager.EnsureFracMembers(fracId);
		if (!Manager.AllMembers.ContainsKey(fracId))
		{
			return list;
		}
		foreach (FractionMemberData item in Manager.AllMembers[fracId])
		{
			list.Add(new BeatMemberDto
			{
				uuid = item.UUID,
				nickname = item.Name,
				status = ((item.PlayerId != -1) ? "online" : "offline")
			});
		}
		list.Sort((BeatMemberDto a, BeatMemberDto b) =>
		{
			int num = (b.status == "online").CompareTo(a.status == "online");
			return (num != 0) ? num : string.Compare(a.nickname, b.nickname, StringComparison.OrdinalIgnoreCase);
		});
		return list;
	}

	private static bool ValidateSelectedMembers(int fracId, int[] uuids)
	{
		Manager.EnsureFracMembers(fracId);
		if (!Manager.AllMembers.ContainsKey(fracId))
		{
			return false;
		}
		HashSet<int> members = Manager.AllMembers[fracId].Select((FractionMemberData m) => m.UUID).ToHashSet();
		if (uuids.All((int u) => members.Contains(u)))
		{
			return uuids.Distinct().Count() == uuids.Length;
		}
		return false;
	}

	private static NeptuneEvo.World.War.Models.WarData FindGangWarByZone(int zoneId)
	{
		return NeptuneEvo.World.War.Repository.Wars.Values.FirstOrDefault((NeptuneEvo.World.War.Models.WarData w) => w.Type == WarType.Gangs && w.ObjectId == zoneId);
	}

	private static int CountGangAttacksToday(int fractionId)
	{
		return Enumerable.Count(NeptuneEvo.World.War.Repository.Wars.Values, (NeptuneEvo.World.War.Models.WarData w) => w.Type == WarType.Gangs && w.AttackingId == fractionId && w.Time.Date == ServerTime.NowMsk.Date);
	}

	private static int ParseZoneId(string payload)
	{
		if (string.IsNullOrWhiteSpace(payload))
		{
			return 0;
		}
		if (ModulePayloadParser.TryParse<CaptureMapActionPayload>(payload, out CaptureMapActionPayload result, out string _) && result.ZoneId > 0)
		{
			return result.ZoneId;
		}
		return 0;
	}

	private static bool TryParseGangPlanAttack(string payload, [NotNullWhen(true)] out GangPlanAttackRequest? dto)
	{
		dto = null;
		if (string.IsNullOrWhiteSpace(payload) || !payload.TrimStart().StartsWith("{"))
		{
			return false;
		}
		try
		{
			dto = JsonConvert.DeserializeObject<GangPlanAttackRequest>(payload);
			return dto != null && dto.ZoneId > 0;
		}
		catch
		{
			return false;
		}
	}
}
