using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading;
using Database;
using LinqToDB.Data;
using MySqlConnector;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Debugs;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Table.Models.Payloads;
using NeptuneEvo.Table.Models.Payloads.Outbound;
using NeptuneEvo.Utils;
using NeptuneEvo.World.War;
using NeptuneEvo.World.War.Models;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Fractions.Table.Modules;

public static class GangCaptureHistory
{
	private class WarPlayerStats
	{
		public int Uuid { get; set; }

		public string Nickname { get; set; } = "—";

		public bool IsAttack { get; set; }

		public int Kills { get; set; }

		public int Damage { get; set; }
	}

	private class WarStatsBucket
	{
		public ConcurrentDictionary<int, WarPlayerStats> Players { get; } = new ConcurrentDictionary<int, WarPlayerStats>();
	}

	private static readonly nLog Log = new nLog("GangCaptureHistory");

	private static readonly ConcurrentDictionary<(int FractionId, ushort WarId), byte> NotificationReadCache = new ConcurrentDictionary<(int, ushort), byte>();

	private static readonly ConcurrentDictionary<ushort, WarStatsBucket> LiveWarStats = new ConcurrentDictionary<ushort, WarStatsBucket>();

	public static void EnsureWarStats(ushort warId)
	{
		LiveWarStats.GetOrAdd(warId, (ushort _) => new WarStatsBucket());
	}

	public static void RegisterParticipant(ExtPlayer player, NeptuneEvo.World.War.Models.WarData war)
	{
		if (player == null || war == null || war.Type != WarType.Gangs)
		{
			return;
		}
		int fractionId = player.GetFractionId();
		if (fractionId != war.AttackingId && fractionId != war.ProtectingId)
		{
			return;
		}
		EnsureWarStats(war.Id);
		if (LiveWarStats.TryGetValue(war.Id, out WarStatsBucket value))
		{
			int uuid = player.GetUUID();
			bool isAttack = fractionId == war.AttackingId;
			value.Players.GetOrAdd(uuid, (int _) => new WarPlayerStats
			{
				Uuid = uuid,
				Nickname = player.Name,
				IsAttack = isAttack
			});
		}
	}

	public static void RecordDamage(ExtPlayer victim, ExtPlayer attacker, int damage)
	{
		if (damage <= 0 || victim == null || attacker == null)
		{
			return;
		}
		SessionData sessionData = victim.GetSessionData();
		SessionData sessionData2 = attacker.GetSessionData();
		if (sessionData == null || !sessionData.WarData.IsWarZone || sessionData2 == null || !sessionData2.WarData.IsWarZone || sessionData.WarData.WarId != sessionData2.WarData.WarId)
		{
			return;
		}
		ushort warId = sessionData.WarData.WarId;
		NeptuneEvo.World.War.Models.WarData warData = NeptuneEvo.World.War.Repository.Wars.Values.FirstOrDefault((NeptuneEvo.World.War.Models.WarData w) => w.Id == warId && w.Type == WarType.Gangs);
		if (warData == null)
		{
			return;
		}
		EnsureWarStats(warId);
		if (LiveWarStats.TryGetValue(warId, out WarStatsBucket value))
		{
			int attackerUuid = attacker.GetUUID();
			int fractionId = attacker.GetFractionId();
			bool isAttack = fractionId == warData.AttackingId;
			value.Players.GetOrAdd(attackerUuid, (int _) => new WarPlayerStats
			{
				Uuid = attackerUuid,
				Nickname = attacker.Name,
				IsAttack = isAttack
			}).Damage += damage;
		}
	}

	public static void RecordKill(ExtPlayer victim, ExtPlayer killer, NeptuneEvo.World.War.Models.WarData war)
	{
		if (war == null || war.Type != WarType.Gangs || killer == null)
		{
			return;
		}
		EnsureWarStats(war.Id);
		if (LiveWarStats.TryGetValue(war.Id, out WarStatsBucket value))
		{
			int killerUuid = killer.GetUUID();
			int fractionId = killer.GetFractionId();
			bool isAttack = fractionId == war.AttackingId;
			value.Players.GetOrAdd(killerUuid, (int _) => new WarPlayerStats
			{
				Uuid = killerUuid,
				Nickname = killer.Name,
				IsAttack = isAttack
			}).Kills++;
		}
	}

	public static void RecordCancelled(NeptuneEvo.World.War.Models.WarData war)
	{
		if (war != null && war.Type == WarType.Gangs)
		{
			PersistWarResult(war, 0, "cancelled", draw: false);
			LiveWarStats.TryRemove(war.Id, out WarStatsBucket _);
		}
	}

	public static void RecordFinished(NeptuneEvo.World.War.Models.WarData war, int winnerId, bool draw)
	{
		if (war != null && war.Type == WarType.Gangs)
		{
			string status = (draw ? "draw" : "finished");
			PersistWarResult(war, winnerId, status, draw);
			LiveWarStats.TryRemove(war.Id, out WarStatsBucket _);
		}
	}

	public static void RecordForfeit(NeptuneEvo.World.War.Models.WarData war, int winnerId, string status)
	{
		if (war != null && war.Type == WarType.Gangs)
		{
			PersistWarResult(war, winnerId, status, draw: false);
			LiveWarStats.TryRemove(war.Id, out WarStatsBucket _);
		}
	}

	public static string GetStatusLabel(string? status, int winnerId = 0, bool draw = false)
	{
		if (string.IsNullOrWhiteSpace(status))
		{
			return "—";
		}
		switch (status)
		{
		case "defender_forfeit":
			return "Защита не назначила состав";
		case "attacker_forfeit":
			return "Атака не назначила состав";
		case "defender_no_show":
			return "Защита не явилась";
		case "cancelled":
			return "Отменён";
		case "draw":
			return "Ничья";
		case "finished":
			if (draw || winnerId <= 0)
			{
				return "Ничья";
			}
			return "Победа: " + Manager.GetName(winnerId);
		default:
			return status;
		}
	}

	private static void PersistWarResult(NeptuneEvo.World.War.Models.WarData war, int winnerId, string status, bool draw)
	{
		LiveWarStats.TryGetValue(war.Id, out WarStatsBucket value);
		List<WarPlayerStats> players = BuildFinalPlayerStats(war, value);
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 3;
			try
			{
				DateTime nowMsk = ServerTime.NowMsk;
				await using ServerBD db = ServerDb.OpenMain();
				DataConnection conn = db;
				await conn.ExecuteAsync("INSERT INTO `gang_capture_history` (`zone_id`, `attacker_id`, `defender_id`, `winner_id`, `start_at`, `end_at`, `status`, `weapons_category`) VALUES (@zone, @att, @def, @win, @start, @end, @status, @weapon)", new
				{
					zone = war.ObjectId,
					att = war.AttackingId,
					def = war.ProtectingId,
					win = ((!draw) ? winnerId : 0),
					start = ((war.CaptureStartedAt != default(DateTime)) ? war.CaptureStartedAt : war.Time),
					end = nowMsk,
					status = status,
					weapon = ((war.WeaponsCategory >= 0) ? new int?(war.WeaponsCategory) : ((int?)null))
				});
				int captureId = (await conn.QueryToListAsync<int>("SELECT LAST_INSERT_ID()")).FirstOrDefault();
				if (captureId <= 0)
				{
					return;
				}
				foreach (WarPlayerStats item in players)
				{
					await conn.ExecuteAsync("INSERT INTO `gang_capture_player_stats` (`capture_id`, `uuid`, `nickname`, `side`, `kills`, `damage`) VALUES (@cid, @uuid, @nick, @side, @kills, @dmg)", new
					{
						cid = captureId,
						uuid = item.Uuid,
						nick = (item.Nickname ?? "—"),
						side = (item.IsAttack ? "attack" : "defend"),
						kills = item.Kills,
						dmg = item.Damage
					});
				}
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "PersistWarResult", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Table\\Modules\\GangCaptureHistory.cs", 179) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("GangCaptureHistory admit rejected");
		}
	}

	private static List<WarPlayerStats> BuildFinalPlayerStats(NeptuneEvo.World.War.Models.WarData war, WarStatsBucket? bucket)
	{
		Dictionary<int, WarPlayerStats> dictionary = new Dictionary<int, WarPlayerStats>();
		if (bucket != null)
		{
			foreach (WarPlayerStats value in bucket.Players.Values)
			{
				dictionary[value.Uuid] = value;
			}
		}
		if (CaptureMapGangActions.TryGetExtras(war.Id, out CaptureMapGangActions.GangWarExtras extras) && extras != null)
		{
			int[] selectedMemberUuids = extras.SelectedMemberUuids;
			if (selectedMemberUuids != null && selectedMemberUuids.Length != 0)
			{
				int[] selectedMemberUuids2 = extras.SelectedMemberUuids;
				foreach (int num in selectedMemberUuids2)
				{
					if (!dictionary.ContainsKey(num))
					{
						dictionary[num] = new WarPlayerStats
						{
							Uuid = num,
							Nickname = ResolveMemberNickname(war.AttackingId, num),
							IsAttack = true
						};
					}
				}
			}
		}
		if (CaptureMapGangActions.TryGetExtras(war.Id, out extras) && extras != null)
		{
			int[] defenderMemberUuids = extras.DefenderMemberUuids;
			if (defenderMemberUuids != null && defenderMemberUuids.Length != 0)
			{
				int[] selectedMemberUuids2 = extras.DefenderMemberUuids;
				foreach (int num2 in selectedMemberUuids2)
				{
					if (!dictionary.ContainsKey(num2))
					{
						dictionary[num2] = new WarPlayerStats
						{
							Uuid = num2,
							Nickname = ResolveMemberNickname(war.ProtectingId, num2),
							IsAttack = false
						};
					}
				}
			}
		}
		return dictionary.Values.ToList();
	}

	private static string ResolveMemberNickname(int fractionId, int uuid)
	{
		Manager.EnsureFracMembers(fractionId);
		if (Manager.AllMembers.TryGetValue(fractionId, out List<FractionMemberData> value))
		{
			FractionMemberData fractionMemberData = value.FirstOrDefault((FractionMemberData m) => m.UUID == uuid);
			if (fractionMemberData != null && !string.IsNullOrWhiteSpace(fractionMemberData.Name))
			{
				return fractionMemberData.Name;
			}
		}
		return "—";
	}

	public static void FetchHistory(ExtPlayer player, FractionData fractionData)
	{
		try
		{
			int fracId = fractionData.Id;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				try
				{
					using MySqlCommand cmd = new MySqlCommand("SELECT `id`, `zone_id`, `attacker_id`, `defender_id`, `winner_id`, `start_at`, `end_at`, `status`, `weapons_category` FROM `gang_capture_history` WHERE `attacker_id` = @fid OR `defender_id` = @fid ORDER BY `end_at` DESC LIMIT 50");
					cmd.Parameters.AddWithValue("@fid", fracId);
					using DataTable dataTable = await MySQL.QueryReadAsync(cmd);
					List<object> list = new List<object>();
					if (dataTable != null)
					{
						for (int i = 0; i < dataTable.Rows.Count; i++)
						{
							DataRow dataRow = dataTable.Rows[i];
							if (dataRow != null)
							{
								int num = Convert.ToInt32(dataRow["attacker_id"]);
								int num2 = Convert.ToInt32(dataRow["defender_id"]);
								int num3 = Convert.ToInt32(dataRow["winner_id"]);
								bool flag = num3 > 0 && ((num == fracId && num3 == num) || (num2 == fracId && num3 == num2));
								bool isLoss = num3 > 0 && (num == fracId || num2 == fracId) && !flag;
								int? weaponsCategory = null;
								if (dataRow["weapons_category"] != DBNull.Value)
								{
									weaponsCategory = Convert.ToInt32(dataRow["weapons_category"]);
								}
								string weaponName = (weaponsCategory.HasValue ? GangCaptureWeapons.GetDisplayName((sbyte)weaponsCategory.Value) : null);
								string text = Convert.ToString(dataRow["status"]);
								string winnerName = ((num3 <= 0) ? null : ((num3 == num) ? Manager.GetName(num) : Manager.GetName(num2)));
								list.Add(new
								{
									id = Convert.ToInt32(dataRow["id"]),
									zoneId = Convert.ToInt32(dataRow["zone_id"]),
									attackerId = num,
									defenderId = num2,
									attackerName = Manager.GetName(num),
									defenderName = Manager.GetName(num2),
									winnerId = num3,
									winnerName = winnerName,
									startAt = Convert.ToDateTime(dataRow["start_at"]).ToString("dd.MM.yyyy HH:mm"),
									endAt = Convert.ToDateTime(dataRow["end_at"]).ToString("dd.MM.yyyy HH:mm"),
									status = text,
									statusLabel = GetStatusLabel(text, num3, text == "draw"),
									isWin = flag,
									isLoss = isLoss,
									weaponsCategory = weaponsCategory,
									weaponName = weaponName
								});
							}
						}
					}
					ClientEvents.client_frac_main_captureMapHistory(player, JsonConvert.SerializeObject(new RowsOnlyPayload
					{
						Rows = list
					}));
				}
				catch (Exception e2)
				{
					NeptuneEvo.Debugs.Repository.Exception(e2);
					ClientEvents.client_frac_main_captureMapHistory(player, JsonConvert.SerializeObject(new RowsOnlyPayload
					{
						Rows = Array.Empty<object>()
					}));
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "FetchHistory", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Table\\Modules\\GangCaptureHistory.cs", 293) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
			ClientEvents.client_frac_main_captureMapHistory(player, JsonConvert.SerializeObject(new RowsOnlyPayload
			{
				Rows = Array.Empty<object>()
			}));
		}
	}

	public static void FetchDetails(ExtPlayer player, FractionData fractionData, string payload)
	{
		try
		{
			if (!ModulePayloadParser.TryParse<CaptureMapActionPayload>(payload, out CaptureMapActionPayload result, out string _) || result.CaptureId <= 0)
			{
				ClientEvents.client_frac_main_captureMapHistoryDetails(player, JsonConvert.SerializeObject(new RowsOnlyPayload
				{
					Rows = Array.Empty<object>()
				}));
				return;
			}
			int captureId = result.CaptureId;
			int fracId = fractionData.Id;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				_ = 1;
				try
				{
					using (MySqlCommand authCmd = new MySqlCommand("SELECT `attacker_id`, `defender_id` FROM `gang_capture_history` WHERE `id` = @cid LIMIT 1"))
					{
						authCmd.Parameters.AddWithValue("@cid", captureId);
						using DataTable dataTable = await MySQL.QueryReadAsync(authCmd);
						if (dataTable == null || dataTable.Rows.Count == 0)
						{
							ClientEvents.client_frac_main_captureMapHistoryDetails(player, JsonConvert.SerializeObject(new RowsOnlyPayload
							{
								Rows = Array.Empty<object>()
							}));
							return;
						}
						int num = Convert.ToInt32(dataTable.Rows[0]["attacker_id"]);
						int num2 = Convert.ToInt32(dataTable.Rows[0]["defender_id"]);
						if (fracId != num && fracId != num2)
						{
							ClientEvents.client_frac_main_captureMapHistoryDetails(player, JsonConvert.SerializeObject(new RowsOnlyPayload
							{
								Rows = Array.Empty<object>()
							}));
							return;
						}
					}
					using MySqlCommand cmd = new MySqlCommand("SELECT `uuid`, `nickname`, `side`, `kills`, `damage` FROM `gang_capture_player_stats` WHERE `capture_id` = @cid ORDER BY `damage` DESC, `kills` DESC, `nickname` ASC");
					cmd.Parameters.AddWithValue("@cid", captureId);
					using DataTable dataTable2 = await MySQL.QueryReadAsync(cmd);
					List<object> list = new List<object>();
					if (dataTable2 != null)
					{
						for (int i = 0; i < dataTable2.Rows.Count; i++)
						{
							DataRow dataRow = dataTable2.Rows[i];
							if (dataRow != null)
							{
								list.Add(new
								{
									uuid = Convert.ToInt32(dataRow["uuid"]),
									nickname = Convert.ToString(dataRow["nickname"]),
									side = Convert.ToString(dataRow["side"]),
									kills = Convert.ToInt32(dataRow["kills"]),
									damage = Convert.ToInt32(dataRow["damage"])
								});
							}
						}
					}
					ClientEvents.client_frac_main_captureMapHistoryDetails(player, JsonConvert.SerializeObject(new RowsOnlyPayload
					{
						Rows = list
					}));
				}
				catch (Exception e2)
				{
					NeptuneEvo.Debugs.Repository.Exception(e2);
					ClientEvents.client_frac_main_captureMapHistoryDetails(player, JsonConvert.SerializeObject(new RowsOnlyPayload
					{
						Rows = Array.Empty<object>()
					}));
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "FetchDetails", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Table\\Modules\\GangCaptureHistory.cs", 381) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
			ClientEvents.client_frac_main_captureMapHistoryDetails(player, JsonConvert.SerializeObject(new RowsOnlyPayload
			{
				Rows = Array.Empty<object>()
			}));
		}
	}

	public static bool IsNotificationRead(int fractionId, ushort warId)
	{
		try
		{
			if (NotificationReadCache.ContainsKey((fractionId, warId)))
			{
				return true;
			}
			using MySqlCommand mySqlCommand = new MySqlCommand("SELECT 1 FROM `gang_capture_notification_read` WHERE `fraction_id` = @fid AND `war_id` = @wid LIMIT 1");
			mySqlCommand.Parameters.AddWithValue("@fid", fractionId);
			mySqlCommand.Parameters.AddWithValue("@wid", warId);
			using DataTable dataTable = MySQL.QueryRead(mySqlCommand);
			if (dataTable != null && dataTable.Rows.Count > 0)
			{
				NotificationReadCache.TryAdd((fractionId, warId), 0);
				return true;
			}
			return false;
		}
		catch
		{
			return false;
		}
	}

	public static void MarkNotificationRead(int fractionId, ushort warId)
	{
		NotificationReadCache.TryAdd((fractionId, warId), 0);
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 1;
			try
			{
				await using ServerBD db = ServerDb.OpenMain();
				await db.ExecuteAsync("INSERT IGNORE INTO `gang_capture_notification_read` (`fraction_id`, `war_id`) VALUES (@fid, @wid)", new
				{
					fid = fractionId,
					wid = warId
				});
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "MarkNotificationRead", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Table\\Modules\\GangCaptureHistory.cs", 474) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("GangCaptureHistory admit rejected");
		}
	}
}
