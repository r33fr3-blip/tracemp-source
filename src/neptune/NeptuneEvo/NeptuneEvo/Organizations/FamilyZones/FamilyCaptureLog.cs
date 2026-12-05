using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Database;
using LinqToDB.Data;
using NeptuneEvo.Debugs;
using NeptuneEvo.Organizations.FamilyZones.Models;
using NeptuneEvo.Utils;
using NeptuneEvo.World.War;
using NeptuneEvo.World.War.Models;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Organizations.FamilyZones;

public static class FamilyCaptureLog
{
	private class HistoryRow
	{
		public int id { get; set; }

		public int zone_id { get; set; }

		public int attacker_id { get; set; }

		public int defender_id { get; set; }

		public int winner_id { get; set; }

		public DateTime start_at { get; set; }

		public string status { get; set; } = "";

		public string? note { get; set; }

		public int attacker_seen { get; set; }

		public int defender_seen { get; set; }
	}

	private sealed class CaptureSnapshot
	{
		public FamilyCaptureHistory.CaptureState State { get; }

		public ushort WarId { get; }

		public ushort ZoneId { get; }

		public ushort AttackerId { get; }

		public ushort DefenderId { get; }

		public DateTime StartAt { get; }

		public DateTime? EndAt { get; }

		public int? Weapon { get; }

		public int WinnerId { get; }

		public string Status { get; }

		public string Selected { get; }

		public string Defenders { get; }

		public FamilyCaptureHistory.WarPlayerStats[] Players { get; }

		public CaptureSnapshot(WarData war, string status, int winnerId)
		{
			State = war.FamilyCapture;
			WarId = war.Id;
			ZoneId = war.ObjectId;
			AttackerId = war.AttackingId;
			DefenderId = war.ProtectingId;
			StartAt = war.Time;
			EndAt = ((status == "scheduled") ? ((DateTime?)null) : new DateTime?(ServerTime.NowMsk));
			Weapon = ((war.WeaponsCategory >= 0) ? new int?(war.WeaponsCategory) : ((int?)null));
			WinnerId = winnerId;
			Status = status;
			Selected = JsonConvert.SerializeObject(State.Extras.SelectedMemberUuids);
			Defenders = JsonConvert.SerializeObject(State.Extras.DefenderMemberUuids);
			Players = ((status == "scheduled") ? Array.Empty<FamilyCaptureHistory.WarPlayerStats>() : State.Players.Values.Select((FamilyCaptureHistory.WarPlayerStats p) => p.Copy()).ToArray());
		}
	}

	private static readonly nLog Log = new nLog("FamilyCaptureLog");

	private static readonly object SaveSync = new object();

	private static readonly Dictionary<ushort, Task> PendingSaves = new Dictionary<ushort, Task>();

	public static async Task Notify(int orgId, string text)
	{
		if (orgId <= 0 || string.IsNullOrWhiteSpace(text))
		{
			return;
		}
		try
		{
			await using ServerBD db = ServerDb.OpenMain();
			await InsertNotice(db, orgId, text);
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	public static async Task MarkRead(int orgId, int notificationId)
	{
		if (orgId <= 0 || notificationId < 1)
		{
			return;
		}
		try
		{
			await using ServerBD db = ServerDb.OpenMain();
			DataConnection conn = db;
			await conn.ExecuteAsync("UPDATE `family_capture_history` SET `attacker_seen` = 1 WHERE `id` = @nid AND `attacker_id` = @org", new
			{
				org = orgId,
				nid = notificationId
			});
			await conn.ExecuteAsync("UPDATE `family_capture_history` SET `defender_seen` = 1 WHERE `id` = @nid AND `defender_id` = @org", new
			{
				org = orgId,
				nid = notificationId
			});
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	public static async Task RecordClaimed(int orgId, byte zoneId, string zoneName)
	{
		_ = 1;
		try
		{
			await using ServerBD db = ServerDb.OpenMain();
			DateTime nowMsk = ServerTime.NowMsk;
			await db.ExecuteAsync("INSERT INTO `family_capture_history` (`war_id`, `zone_id`, `attacker_id`, `defender_id`, `winner_id`, `start_at`, `end_at`, `status`, `weapons_category`, `note`) VALUES (NULL, @zone, @att, 0, @att, @start, @end, 'claimed', NULL, @note)", new
			{
				zone = (int)zoneId,
				att = orgId,
				start = nowMsk,
				end = nowMsk,
				note = "Зона " + zoneName + " перешла под контроль вашей семьи"
			});
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	public static void RecordScheduled(WarData war)
	{
		if (war.Type != WarType.OrgWarZone)
		{
			return;
		}
		lock (war.FamilyCapture.Sync)
		{
			if (!war.FamilyCapture.Closed && !war.FamilyCapture.Scheduled)
			{
				war.FamilyCapture.Scheduled = true;
				QueueSave(new CaptureSnapshot(war, "scheduled", 0));
			}
		}
	}

	internal static void RecordRosters(WarData war)
	{
		lock (war.FamilyCapture.Sync)
		{
			if (!war.FamilyCapture.Closed)
			{
				war.FamilyCapture.Scheduled = true;
				QueueSave(new CaptureSnapshot(war, "scheduled", 0));
			}
		}
	}

	public static void RecordFinished(WarData war, int winnerId, bool draw)
	{
		RecordTerminal(war, draw ? "draw" : "finished", (!draw) ? winnerId : 0);
	}

	public static void RecordCancelled(WarData war)
	{
		RecordTerminal(war, "cancelled", 0);
	}

	private static void RecordTerminal(WarData war, string status, int winnerId)
	{
		if (war.Type != WarType.OrgWarZone)
		{
			return;
		}
		lock (war.FamilyCapture.Sync)
		{
			if (!war.FamilyCapture.Closed)
			{
				war.FamilyCapture.Closed = true;
				CaptureSnapshot snapshot = new CaptureSnapshot(war, status, winnerId);
				war.FamilyCapture.Players.Clear();
				war.FamilyCapture.DeadPlayers.Clear();
				QueueSave(snapshot);
			}
		}
	}

	private static void QueueSave(CaptureSnapshot snapshot)
	{
		TaskCompletionSource<bool> completion = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
		Task task;
		lock (SaveSync)
		{
			task = (PendingSaves.TryGetValue(snapshot.WarId, out Task value) ? value : Task.CompletedTask);
			PendingSaves[snapshot.WarId] = completion.Task;
		}
		if (task.IsCompleted)
		{
			Admit();
			return;
		}
		task.ContinueWith((Task _) =>
		{
			Admit();
		}, CancellationToken.None, TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
		void Admit()
		{
			try
			{
				TaskQueueAdmitResult taskQueueAdmitResult = Trigger.SetDurabilityTask(async (CancellationToken ct) =>
				{
					_ = 1;
					try
					{
						await using ServerBD db = ServerDb.OpenMain();
						await SaveSnapshotAsync(db, snapshot);
						Complete(saved: true);
					}
					catch (Exception ex2)
					{
						Log.Write($"Save failed captureId={snapshot.State.CaptureId} warId={snapshot.WarId} status={snapshot.Status} reason={ex2}");
						Complete(saved: false);
					}
				}, null, -1, default, 0, TaskQueueWorkPolicy.MustRun, "QueueSave", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\FamilyZones\\FamilyCaptureLog.cs", 202);
				if (taskQueueAdmitResult != TaskQueueAdmitResult.Accepted)
				{
					Log.Write($"Save rejected captureId={snapshot.State.CaptureId} warId={snapshot.WarId} status={snapshot.Status} reason={taskQueueAdmitResult}");
					Complete(saved: false);
				}
			}
			catch (Exception ex)
			{
				Log.Write($"Queue failed captureId={snapshot.State.CaptureId} warId={snapshot.WarId} status={snapshot.Status} reason={ex}");
				Complete(saved: false);
			}
		}
		void Complete(bool saved)
		{
			completion.TrySetResult(saved);
			lock (SaveSync)
			{
				if (PendingSaves.TryGetValue(snapshot.WarId, out Task value2) && value2 == completion.Task)
				{
					PendingSaves.Remove(snapshot.WarId);
				}
			}
		}
	}

	private static async Task SaveSnapshotAsync(DataConnection conn, CaptureSnapshot snapshot)
	{
		string text = ((!(snapshot.Status == "scheduled")) ? (await FamilyCaptureHistory.SerializePlayerStatsAsync(conn, snapshot.Players)) : null);
		string stats = text;
		await using DataConnectionTransaction transaction = await conn.BeginTransactionAsync();
		int captureId = snapshot.State.CaptureId;
		int? wid = ((snapshot.Status == "scheduled" && NeptuneEvo.World.War.Repository.Wars.TryGetValue(snapshot.WarId, out WarData value) && value.FamilyCapture == snapshot.State) ? new int?(snapshot.WarId) : ((int?)null));
		var args = new
		{
			cid = captureId,
			wid = wid,
			zone = (int)snapshot.ZoneId,
			att = (int)snapshot.AttackerId,
			def = (int)snapshot.DefenderId,
			start = snapshot.StartAt,
			end = snapshot.EndAt,
			status = snapshot.Status,
			win = snapshot.WinnerId,
			weapon = snapshot.Weapon,
			selected = snapshot.Selected,
			defenders = snapshot.Defenders,
			stats = stats
		};
		if (captureId == 0)
		{
			if (wid.HasValue)
			{
				await conn.ExecuteAsync("UPDATE family_capture_history SET war_id = NULL WHERE war_id = @wid", args);
			}
			await conn.ExecuteAsync("INSERT INTO family_capture_history (war_id, zone_id, attacker_id, defender_id, start_at, end_at, status, winner_id, weapons_category, selected_uuids, defender_uuids, player_stats) VALUES (@wid, @zone, @att, @def, @start, @end, @status, @win, @weapon, @selected, @defenders, @stats)", args);
			captureId = (await conn.QueryToListAsync<int>("SELECT LAST_INSERT_ID()")).Single();
			if (captureId <= 0)
			{
				throw new InvalidOperationException("History insert returned no capture ID");
			}
		}
		else
		{
			if ((await conn.QueryToListAsync<int>("SELECT id FROM family_capture_history WHERE id = @cid AND status = 'scheduled' FOR UPDATE", args)).Count != 1)
			{
				throw new InvalidOperationException("Bound capture is missing or already terminal");
			}
			await conn.ExecuteAsync("UPDATE family_capture_history SET war_id = @wid, start_at = @start, end_at = @end, status = @status, winner_id = @win, weapons_category = @weapon, selected_uuids = @selected, defender_uuids = @defenders, player_stats = @stats WHERE id = @cid", args);
		}
		await transaction.CommitAsync();
		lock (snapshot.State.Sync)
		{
			snapshot.State.CaptureId = captureId;
		}
	}

	public static async Task<(List<object> Attacks, List<object> Defences, List<object> Notifications, int[] NotificationIds, int[] ReadedNotificationIds)> LoadMapLogs(int orgId)
	{
		(List<object>, List<object>, List<object>, int[], int[]) empty = (new List<object>(), new List<object>(), new List<object>(), Array.Empty<int>(), Array.Empty<int>());
		if (orgId <= 0)
		{
			return empty;
		}
		try
		{
			(List<object> Attacks, List<object> Defences, List<object> Notifications, int[] NotificationIds, int[] ReadedNotificationIds) result;
			await using (ServerBD db = ServerDb.OpenMain())
			{
				List<HistoryRow> list = await db.QueryToListAsync<HistoryRow>("SELECT `id`, `zone_id`, `attacker_id`, `defender_id`, `winner_id`, `start_at`, `status`, `note`, `attacker_seen`, `defender_seen` FROM `family_capture_history` WHERE (`attacker_id` = @org OR `defender_id` = @org) AND `status` IN ('claimed','scheduled','finished','draw','cancelled','notice') ORDER BY `start_at` DESC LIMIT 40", new
				{
					org = orgId
				});
				List<object> list2 = new List<object>();
				List<int> list3 = new List<int>();
				List<int> list4 = new List<int>();
				foreach (HistoryRow item in list)
				{
					string text = NotificationText(orgId, item);
					if (!string.IsNullOrEmpty(text))
					{
						bool flag = ((item.attacker_id == orgId) ? (item.attacker_seen != 0) : (item.defender_seen != 0));
						list2.Add(new
						{
							id = item.id,
							text = text,
							read = flag,
							created = item.start_at
						});
						list3.Add(item.id);
						if (flag)
						{
							list4.Add(item.id);
						}
						if (list2.Count >= 20)
						{
							break;
						}
					}
				}
				result = (Attacks: new List<object>(), Defences: new List<object>(), Notifications: list2, NotificationIds: list3.ToArray(), ReadedNotificationIds: list4.ToArray());
			}
			return result;
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
			return empty;
		}
	}

	private static async Task InsertNotice(DataConnection conn, int orgId, string text)
	{
		if (orgId > 0 && !string.IsNullOrWhiteSpace(text))
		{
			string text2 = text.Trim();
			if (text2.Length > 512)
			{
				text2 = text2.Substring(0, 512);
			}
			DateTime nowMsk = ServerTime.NowMsk;
			await conn.ExecuteAsync("INSERT INTO `family_capture_history` (`war_id`, `zone_id`, `attacker_id`, `defender_id`, `winner_id`, `start_at`, `end_at`, `status`, `note`, `attacker_seen`) VALUES (NULL, 0, @org, 0, 0, @at, @at, 'notice', @text, 0)", new
			{
				org = orgId,
				text = text2,
				at = nowMsk
			});
		}
	}

	private static string NotificationText(int orgId, HistoryRow r)
	{
		if (r.status == "notice")
		{
			return r.note ?? "";
		}
		if (!string.IsNullOrWhiteSpace(r.note) && r.status == "claimed")
		{
			return r.note;
		}
		string text = ZoneName((ushort)r.zone_id);
		string text2 = Manager.GetOrganizationData(r.attacker_id)?.Name ?? "-";
		bool flag = r.attacker_id == orgId;
		switch (r.status)
		{
		case "claimed":
			return "Зона " + text + " перешла под контроль вашей семьи";
		case "scheduled":
			if (flag)
			{
				return $"Атака на зону {text} запланирована на {r.start_at:dd.MM HH:mm}";
			}
			return "На зону " + text + " напала семья " + text2;
		case "draw":
			return "Война за зону " + text + " закончилась ничьей";
		case "cancelled":
			return "Атака на зону " + text + " отменена";
		case "finished":
			if ((r.winner_id == orgId) & flag)
			{
				return "Вы победили и захватили зону " + text;
			}
			if (r.winner_id == orgId)
			{
				return "Вы удержали зону " + text;
			}
			if (flag)
			{
				return "Вы проиграли войну за зону " + text;
			}
			return "Вы проиграли войну и потеряли зону " + text;
		default:
			return "";
		}
	}

	private static string ZoneName(ushort zoneId)
	{
		if (!Repository.FamilyZones.TryGetValue((byte)zoneId, out FamilyZoneData value))
		{
			return $"#{zoneId}";
		}
		return value.Name;
	}
}
