using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GTANetworkAPI;
using MySqlConnector;
using NeptuneEvo.Chars;
using NeptuneEvo.Core;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Utils;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Organizations;

public class MaterialInfluence : Script
{
	private sealed class Award
	{
		public int Organization;

		public int Delta;

		public string Key = "";

		public string Description = "";

		public DateTime Occurred;
	}

	private static readonly ConcurrentDictionary<int, (DateTime Day, string Season, int Score, int Earned, string History)> Summaries = new ConcurrentDictionary<int, (DateTime, string, int, int, string)>();

	public static string Season => $"{ServerTime.NowMsk.Year}-Q{(ServerTime.NowMsk.Month - 1) / 3 + 1}";

	public static string Summary(int organization)
	{
		bool flag = Summaries.TryGetValue(organization, out (DateTime, string, int, int, string) value) && value.Item2 == Season;
		return string.Format("Влияние сезона {0}: {1}. Сегодня: {2} / 150. {3}", Season, flag ? value.Item3 : 0, (flag && value.Item1 == ServerTime.NowMsk.Date) ? value.Item4 : 0, flag ? value.Item5 : "");
	}

	public static async Task Enqueue(MySqlConnection connection, MySqlTransaction tx, int actor, int delta, string key, string description)
	{
		DateTime now = ServerTime.NowMsk;
		if (actor < 0 && now.DayOfWeek != DayOfWeek.Sunday && now.Hour >= 12 && now.Hour < 23 && await Trigger.RunOnMainThreadAsync(() =>
		{
			OrganizationData? organizationData = Manager.GetOrganizationData(-actor);
			return organizationData != null && organizationData.OrgLevel >= 3;
		}, "Enqueue", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\MaterialInfluence.cs", 38).ConfigureAwait(continueOnCapturedContext: false))
		{
			Award value = new Award
			{
				Organization = -actor,
				Delta = delta,
				Key = key,
				Description = description,
				Occurred = now
			};
			await EconomyEffects.EnqueueInTransaction(connection, tx, 0uL, "fort_influence", $"fort:influence_award:{-actor}:{key}", JsonConvert.SerializeObject(value)).ConfigureAwait(continueOnCapturedContext: false);
		}
	}

	public static void Queue(int actor, int delta, string key, string description)
	{
		if (actor >= 0)
		{
			return;
		}
		EconomyGrants.ScheduleCharacterCredit($"material:influence_queue:{actor}:{key}", async (CancellationToken ct) =>
		{
			using (SqlExecutionScope.Enter(ct))
			{
				return (await InventoryDomainService.ExecuteAsync($"material:influence_queue:{actor}:{key}", "material_influence_queue", 0, InventoryWriteChannel.OrderedBagKeys($"organization_influence_{-actor}"), async (MySqlConnection connection, MySqlTransaction tx) =>
				{
					await Enqueue(connection, tx, actor, delta, key, description).ConfigureAwait(continueOnCapturedContext: false);
					return ((List<ItemLedger.MutationSnap> Snaps, string? ResultJson))(Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: null);
				}, null, recordOperation: true).ConfigureAwait(continueOnCapturedContext: false)).Ok;
			}
		}, new DurableWorkOptions
		{
			MaxAttempts = int.MaxValue
		});
	}

	[ServerEvent(Event.ResourceStart)]
	public void Start()
	{
		if (ServerBootCoordinator.DeferResourceStart("Organizations.MaterialInfluence.Start", Start))
		{
			return;
		}
		EconomyEffects.Register("fort:influence_award:", async (string? payload) =>
		{
			await Apply(JsonConvert.DeserializeObject<Award>(payload ?? "") ?? throw new InvalidOperationException("Invalid influence award")).ConfigureAwait(continueOnCapturedContext: false);
		});
		Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			using (SqlExecutionScope.Enter(ct))
			{
				using MySqlCommand command = new MySqlCommand("SELECT DISTINCT organization_id FROM family_material_influence_seasons");
				using DataTable rows = await MySQL.QueryReadAsync(command, ct).ConfigureAwait(continueOnCapturedContext: false);
				if (rows == null)
				{
					throw new InvalidOperationException("Material influence load failed");
				}
				foreach (DataRow item in rows.Rows.Cast<DataRow>())
				{
					await Refresh(Convert.ToInt32(item[0])).ConfigureAwait(continueOnCapturedContext: false);
				}
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Start", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\MaterialInfluence.cs", 67);
	}

	public static async Task Refresh(int organization)
	{
		DateTime now = ServerTime.NowMsk;
		string season = Season;
		using MySqlCommand command = new MySqlCommand("SELECT score,COALESCE((SELECT earned FROM family_material_influence_daily WHERE organization_id=@id AND earned_day=@day),0) FROM family_material_influence_seasons WHERE organization_id=@id AND season=@season");
		command.Parameters.AddWithValue("@id", organization);
		command.Parameters.AddWithValue("@day", now.Date);
		command.Parameters.AddWithValue("@season", season);
		using DataTable rows = await MySQL.QueryReadAsync(command, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
		int score = ((rows != null && rows.Rows.Count > 0) ? Convert.ToInt32(rows.Rows[0][0]) : 0);
		int earned = ((rows != null && rows.Rows.Count > 0) ? Convert.ToInt32(rows.Rows[0][1]) : 0);
		using MySqlCommand history = new MySqlCommand("SELECT occurred_at,delta,description FROM family_material_influence_events WHERE organization_id=@id AND season=@season ORDER BY occurred_at DESC LIMIT 10");
		history.Parameters.AddWithValue("@id", organization);
		history.Parameters.AddWithValue("@season", season);
		using DataTable dataTable = await MySQL.QueryReadAsync(history, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
		Summaries[organization] = (now.Date, season, score, earned, string.Join("; ", ((dataTable != null) ? (from DataRow row in dataTable.Rows
			select $"{Convert.ToDateTime(row[0]):dd.MM HH:mm} {Convert.ToInt32(row[1]):+0;-0;0} — {row[2]}") : null) ?? Enumerable.Empty<string>()));
	}

	private static async Task Apply(Award award)
	{
		int id = award.Organization;
		DateTime now = award.Occurred;
		int delta = award.Delta;
		string description = award.Description;
		string season = $"{now.Year}-Q{(now.Month - 1) / 3 + 1}";
		string operation = $"fort:influence:{id}:{award.Key}";
		CancellationToken ct = SqlExecutionScope.CurrentToken;
		InventoryDomainService.ExecuteResult executeResult = await InventoryDomainService.ExecuteAsync(operation, "fort_material_influence", 0, InventoryWriteChannel.OrderedBagKeys($"organization_influence_{id}"), async (MySqlConnection connection, MySqlTransaction tx) =>
		{
			await SqlTransactionTables.RequireInnoDbAsync(connection, tx, ct, "family_material_influence_seasons", "family_material_influence_daily", "family_material_influence_events").ConfigureAwait(continueOnCapturedContext: false);
			using MySqlCommand seed = new MySqlCommand("INSERT IGNORE INTO family_material_influence_seasons(organization_id,season) VALUES(@id,@season); INSERT IGNORE INTO family_material_influence_daily(organization_id,earned_day) VALUES(@id,@day)", connection, tx);
			seed.Parameters.AddWithValue("@id", id);
			seed.Parameters.AddWithValue("@season", season);
			seed.Parameters.AddWithValue("@day", now.Date);
			await seed.ExecuteNonQueryAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
			using MySqlCommand read = new MySqlCommand("SELECT score FROM family_material_influence_seasons WHERE organization_id=@id AND season=@season FOR UPDATE", connection, tx);
			read.Parameters.AddWithValue("@id", id);
			read.Parameters.AddWithValue("@season", season);
			int score = Convert.ToInt32(await read.ExecuteScalarAsync(ct).ConfigureAwait(continueOnCapturedContext: false));
			using MySqlCommand daily = new MySqlCommand("SELECT earned FROM family_material_influence_daily WHERE organization_id=@id AND earned_day=@day FOR UPDATE", connection, tx);
			daily.Parameters.AddWithValue("@id", id);
			daily.Parameters.AddWithValue("@day", now.Date);
			int num = Convert.ToInt32(await daily.ExecuteScalarAsync(ct).ConfigureAwait(continueOnCapturedContext: false));
			int num2 = ((delta > 0) ? Math.Min(delta, Math.Max(0, 150 - num)) : ((score < 100) ? (delta / 2) : delta));
			using MySqlCommand update = new MySqlCommand("UPDATE family_material_influence_seasons SET score=GREATEST(0,score+@delta) WHERE organization_id=@id AND season=@season; UPDATE family_material_influence_daily SET earned=earned+@earned WHERE organization_id=@id AND earned_day=@day; INSERT INTO family_material_influence_events(operation_key,organization_id,season,occurred_at,delta,description) VALUES(@key,@id,@season,@now,@delta,@description)", connection, tx);
			update.Parameters.AddWithValue("@id", id);
			update.Parameters.AddWithValue("@season", season);
			update.Parameters.AddWithValue("@day", now.Date);
			update.Parameters.AddWithValue("@delta", num2);
			update.Parameters.AddWithValue("@earned", Math.Max(0, num2));
			update.Parameters.AddWithValue("@key", operation);
			update.Parameters.AddWithValue("@now", now);
			update.Parameters.AddWithValue("@description", description);
			await update.ExecuteNonQueryAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
			return ((List<ItemLedger.MutationSnap> Snaps, string? ResultJson))(Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: null);
		}, null, recordOperation: true).ConfigureAwait(continueOnCapturedContext: false);
		if (!executeResult.Ok)
		{
			throw new InvalidOperationException("Influence award failed: " + executeResult.Error);
		}
		await Refresh(id).ConfigureAwait(continueOnCapturedContext: false);
	}
}
