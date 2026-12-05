using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Database;
using LinqToDB.Data;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Debugs;
using NeptuneEvo.Handles;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Table.Models.Payloads;
using NeptuneEvo.Table.Models.Payloads.Outbound;
using NeptuneEvo.Utils;
using NeptuneEvo.World.War;
using NeptuneEvo.World.War.Models;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Organizations.FamilyZones;

public static class FamilyCaptureHistory
{
	internal sealed class WarPlayerStats
	{
		public int Uuid { get; set; }

		public string Nickname { get; set; } = "";

		public bool IsAttack { get; set; }

		public int Kills { get; set; }

		public int Damage { get; set; }

		public WarPlayerStats Copy()
		{
			return new WarPlayerStats
			{
				Uuid = Uuid,
				Nickname = Nickname,
				IsAttack = IsAttack,
				Kills = Kills,
				Damage = Damage
			};
		}
	}

	internal sealed class CaptureState
	{
		public int CaptureId;

		public bool Scheduled;

		public bool Closed;

		public object Sync { get; } = new object();

		public Dictionary<int, WarPlayerStats> Players { get; } = new Dictionary<int, WarPlayerStats>();

		public HashSet<int> DeadPlayers { get; } = new HashSet<int>();

		public FamilyWarExtrasStore.Extras Extras { get; set; } = new FamilyWarExtrasStore.Extras();
	}

	private sealed class CharacterName
	{
		public string? firstname { get; set; }

		public string? lastname { get; set; }
	}

	private class HistoryListRow
	{
		public int id { get; set; }

		public int? war_id { get; set; }

		public int zone_id { get; set; }

		public int attacker_id { get; set; }

		public int defender_id { get; set; }

		public int winner_id { get; set; }

		public DateTime start_at { get; set; }

		public DateTime? end_at { get; set; }

		public string status { get; set; } = "";

		public int? weapons_category { get; set; }
	}

	private class HistoryAuthRow
	{
		public int attacker_id { get; set; }

		public int defender_id { get; set; }

		public string? player_stats { get; set; }
	}

	private class PlayerStatRow
	{
		public int uuid { get; set; }

		public string nickname { get; set; } = "";

		public string side { get; set; } = "";

		public int kills { get; set; }

		public int damage { get; set; }
	}

	public static void RegisterParticipant(ExtPlayer player, NeptuneEvo.World.War.Models.WarData war)
	{
		SessionData sessionData = player?.GetSessionData();
		if (war == null || war.Type != WarType.OrgWarZone || sessionData == null || !sessionData.WarData.IsWarZone || sessionData.WarData.ActiveWar != war || player.Dimension != war.GetDimension() || !NeptuneEvo.World.War.Repository.Wars.TryGetValue(war.Id, out NeptuneEvo.World.War.Models.WarData value) || value != war)
		{
			return;
		}
		CaptureState familyCapture = war.FamilyCapture;
		lock (familyCapture.Sync)
		{
			if (familyCapture.Closed)
			{
				return;
			}
			int uUID = player.GetUUID();
			if (uUID > 0)
			{
				if (!familyCapture.Players.ContainsKey(uUID))
				{
					familyCapture.Players[uUID] = new WarPlayerStats
					{
						Uuid = uUID,
						Nickname = (player.Name ?? ""),
						IsAttack = sessionData.WarData.IsAttacking
					};
				}
				familyCapture.DeadPlayers.Remove(uUID);
			}
		}
	}

	public static bool TryGetActiveWar(ExtPlayer player, out NeptuneEvo.World.War.Models.WarData war)
	{
		war = null;
		SessionData sessionData = player?.GetSessionData();
		NeptuneEvo.World.War.Models.WarData warData = sessionData?.WarData.ActiveWar;
		if (sessionData == null || !sessionData.WarData.IsWarZone || warData == null || sessionData.WarData.WarId != warData.Id || warData.Type != WarType.OrgWarZone || warData.Status != WarStatus.War || !NeptuneEvo.World.War.Repository.Wars.TryGetValue(warData.Id, out NeptuneEvo.World.War.Models.WarData value) || value != warData || player.Dimension != warData.GetDimension())
		{
			return false;
		}
		war = warData;
		return true;
	}

	private static bool TryGetOpponents(ExtPlayer victim, ExtPlayer attacker, NeptuneEvo.World.War.Models.WarData war, out WarPlayerStats victimStats, out WarPlayerStats attackerStats)
	{
		victimStats = null;
		attackerStats = null;
		if (!(victim != attacker) || !TryGetActiveWar(victim, out NeptuneEvo.World.War.Models.WarData war2) || war2 != war || !TryGetActiveWar(attacker, out NeptuneEvo.World.War.Models.WarData war3) || war3 != war || !war.FamilyCapture.Players.TryGetValue(victim.GetUUID(), out WarPlayerStats value) || !war.FamilyCapture.Players.TryGetValue(attacker.GetUUID(), out WarPlayerStats value2) || value.IsAttack == value2.IsAttack)
		{
			return false;
		}
		victimStats = value;
		attackerStats = value2;
		return true;
	}

	public static void RecordDamage(ExtPlayer victim, ExtPlayer attacker, int damage)
	{
		if (damage <= 0 || victim == null || attacker == null || !TryGetActiveWar(victim, out NeptuneEvo.World.War.Models.WarData war))
		{
			return;
		}
		CaptureState familyCapture = war.FamilyCapture;
		lock (familyCapture.Sync)
		{
			if (!familyCapture.Closed && TryGetOpponents(victim, attacker, war, out WarPlayerStats victimStats, out WarPlayerStats attackerStats) && !familyCapture.DeadPlayers.Contains(victimStats.Uuid))
			{
				attackerStats.Damage = (int)Math.Min(2147483647L, (long)attackerStats.Damage + (long)damage);
			}
		}
	}

	public static void RecordKill(ExtPlayer victim, ExtPlayer? killer, NeptuneEvo.World.War.Models.WarData war)
	{
		if (victim == null || war.Type != WarType.OrgWarZone || !TryGetActiveWar(victim, out NeptuneEvo.World.War.Models.WarData war2) || war2 != war)
		{
			return;
		}
		CaptureState familyCapture = war.FamilyCapture;
		lock (familyCapture.Sync)
		{
			if (!familyCapture.Closed && familyCapture.Players.ContainsKey(victim.GetUUID()) && familyCapture.DeadPlayers.Add(victim.GetUUID()) && killer != null && TryGetOpponents(victim, killer, war, out WarPlayerStats _, out WarPlayerStats attackerStats))
			{
				attackerStats.Kills = (int)Math.Min(2147483647L, (long)attackerStats.Kills + 1L);
			}
		}
	}

	internal static async Task<string> SerializePlayerStatsAsync(DataConnection conn, WarPlayerStats[] players)
	{
		foreach (WarPlayerStats player in players)
		{
			if (string.IsNullOrWhiteSpace(player.Nickname) || !(player.Nickname != "—"))
			{
				Main.PlayerNames.TryGetValue(player.Uuid, out string value);
				if (string.IsNullOrWhiteSpace(value) || value == "—")
				{
					CharacterName characterName = (await conn.QueryToListAsync<CharacterName>("SELECT firstname, lastname FROM characters WHERE uuid = @uuid LIMIT 1", new
					{
						uuid = player.Uuid
					})).FirstOrDefault();
					value = ((characterName == null) ? null : (characterName.firstname + "_" + characterName.lastname).Trim('_'));
				}
				player.Nickname = ((string.IsNullOrWhiteSpace(value) || value == "—") ? $"#{player.Uuid}" : value);
			}
		}
		return JsonConvert.SerializeObject(from p in (from p in players
				orderby p.Damage descending, p.Kills descending
				select p).ThenBy((WarPlayerStats p) => p.Nickname, StringComparer.Ordinal)
			select new
			{
				uuid = p.Uuid,
				nickname = p.Nickname,
				side = (p.IsAttack ? "attack" : "defend"),
				kills = p.Kills,
				damage = p.Damage
			});
	}

	public static void FetchHistory(ExtPlayer player, OrganizationData organizationData)
	{
		try
		{
			if (!(player == null) && organizationData != null)
			{
				int orgId = organizationData.Id;
				if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					_ = 1;
					try
					{
						await using ServerBD db = ServerDb.OpenMain();
						List<HistoryListRow> list = await db.QueryToListAsync<HistoryListRow>("SELECT `id`, `war_id`, `zone_id`, `attacker_id`, `defender_id`, `winner_id`, `start_at`, `end_at`, `status`, `weapons_category` FROM `family_capture_history` WHERE (`attacker_id` = @oid OR `defender_id` = @oid) AND `status` IN ('finished','draw','cancelled','claimed','scheduled') ORDER BY CASE WHEN `status` = 'scheduled' THEN 0 ELSE 1 END, COALESCE(`end_at`, `start_at`) DESC LIMIT 50", new
						{
							oid = orgId
						});
						List<object> list2 = new List<object>();
						foreach (HistoryListRow item in list)
						{
							bool flag = item.winner_id > 0 && ((item.attacker_id == orgId && item.winner_id == item.attacker_id) || (item.defender_id == orgId && item.winner_id == item.defender_id));
							bool flag2 = item.winner_id > 0 && (item.attacker_id == orgId || item.defender_id == orgId) && !flag;
							int? weapons_category = item.weapons_category;
							string weaponName = (weapons_category.HasValue ? FamilyCaptureConfig.GetWeaponName(weapons_category.Value) : null);
							string winnerName = ((item.winner_id > 0) ? Manager.GetOrganizationData(item.winner_id)?.Name : null);
							list2.Add(new
							{
								id = item.id,
								warId = item.war_id,
								zoneId = item.zone_id,
								attackerId = item.attacker_id,
								defenderId = item.defender_id,
								attackerName = (Manager.GetOrganizationData(item.attacker_id)?.Name ?? "—"),
								defenderName = (Manager.GetOrganizationData(item.defender_id)?.Name ?? "—"),
								winnerId = item.winner_id,
								winnerName = winnerName,
								startAt = item.start_at.ToString("dd.MM.yyyy HH:mm"),
								endAt = ((item.status == "scheduled") ? null : (item.end_at ?? item.start_at).ToString("dd.MM.yyyy HH:mm")),
								status = item.status,
								statusLabel = StatusLabel(item.status, item.winner_id),
								isWin = (!(item.status == "scheduled") && flag),
								isLoss = (!(item.status == "scheduled") && flag2),
								weaponsCategory = weapons_category,
								weaponName = weaponName
							});
						}
						ClientEvents.client_org_main_captureMapHistory(player, JsonConvert.SerializeObject(new RowsOnlyPayload
						{
							Rows = list2
						}));
					}
					catch (Exception e2)
					{
						NeptuneEvo.Debugs.Repository.Exception(e2);
						ClientEvents.client_org_main_captureMapHistory(player, JsonConvert.SerializeObject(new RowsOnlyPayload
						{
							Rows = Array.Empty<object>()
						}));
					}
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "FetchHistory", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\FamilyZones\\FamilyCaptureHistory.cs", 177) != TaskQueueAdmitResult.Accepted)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
				}
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
			ClientEvents.client_org_main_captureMapHistory(player, JsonConvert.SerializeObject(new RowsOnlyPayload
			{
				Rows = Array.Empty<object>()
			}));
		}
	}

	public static void FetchDetails(ExtPlayer player, OrganizationData organizationData, string payload)
	{
		try
		{
			if (player == null || organizationData == null)
			{
				return;
			}
			if (!ModulePayloadParser.TryParse<CaptureMapActionPayload>(payload, out CaptureMapActionPayload result, out string _) || result.CaptureId <= 0)
			{
				ClientEvents.client_org_main_captureMapHistoryDetails(player, JsonConvert.SerializeObject(new RowsOnlyPayload
				{
					Rows = Array.Empty<object>()
				}));
				return;
			}
			int captureId = result.CaptureId;
			int orgId = organizationData.Id;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				_ = 1;
				try
				{
					await using ServerBD db = ServerDb.OpenMain();
					HistoryAuthRow historyAuthRow = (await db.QueryToListAsync<HistoryAuthRow>("SELECT `attacker_id`, `defender_id`, `player_stats` FROM `family_capture_history` WHERE `id` = @cid LIMIT 1", new
					{
						cid = captureId
					})).FirstOrDefault();
					if (historyAuthRow == null || (orgId != historyAuthRow.attacker_id && orgId != historyAuthRow.defender_id))
					{
						ClientEvents.client_org_main_captureMapHistoryDetails(player, JsonConvert.SerializeObject(new RowsOnlyPayload
						{
							Rows = Array.Empty<object>()
						}));
						return;
					}
					List<object> rows = ParsePlayerStatsJson(historyAuthRow.player_stats);
					ClientEvents.client_org_main_captureMapHistoryDetails(player, JsonConvert.SerializeObject(new RowsOnlyPayload
					{
						Rows = rows
					}));
				}
				catch (Exception e2)
				{
					NeptuneEvo.Debugs.Repository.Exception(e2);
					ClientEvents.client_org_main_captureMapHistoryDetails(player, JsonConvert.SerializeObject(new RowsOnlyPayload
					{
						Rows = Array.Empty<object>()
					}));
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "FetchDetails", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\FamilyZones\\FamilyCaptureHistory.cs", 267) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
			ClientEvents.client_org_main_captureMapHistoryDetails(player, JsonConvert.SerializeObject(new RowsOnlyPayload
			{
				Rows = Array.Empty<object>()
			}));
		}
	}

	private static string StatusLabel(string status, int winnerId)
	{
		switch (status)
		{
		case "scheduled":
			return "Запланировано";
		case "cancelled":
			return "Отменён";
		case "draw":
			return "Ничья";
		case "claimed":
			return "Захвачена";
		case "finished":
			if (winnerId <= 0)
			{
				return "Ничья";
			}
			return "Победа: " + (Manager.GetOrganizationData(winnerId)?.Name ?? "—");
		default:
			return status ?? "—";
		}
	}

	private static List<object> ParsePlayerStatsJson(string? statsJson)
	{
		if (string.IsNullOrWhiteSpace(statsJson))
		{
			return new List<object>();
		}
		try
		{
			List<PlayerStatRow> list = JsonConvert.DeserializeObject<List<PlayerStatRow>>(statsJson);
			if (list == null || list.Count == 0)
			{
				return new List<object>();
			}
			return ((IEnumerable<PlayerStatRow>)(from s in list
				orderby s.damage descending, s.kills descending
				select s).ThenBy((PlayerStatRow s) => s.nickname, StringComparer.Ordinal)).Select((Func<PlayerStatRow, object>)((PlayerStatRow s) => new
			{
				uuid = s.uuid,
				nickname = (s.nickname ?? "—"),
				side = (s.side ?? ""),
				kills = s.kills,
				damage = s.damage
			})).ToList();
		}
		catch
		{
			return new List<object>();
		}
	}
}
