using System;
using System.Collections.Generic;
using System.Data;
using System.Threading;
using System.Threading.Tasks;
using MySqlConnector;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Utils;
using Newtonsoft.Json;
using Redage.SDK;
using Redage.SDK.Models;

namespace NeptuneEvo.Events.Halloween;

internal static class HalloweenStore
{
	private static readonly SemaphoreSlim SchemaLock = new SemaphoreSlim(1, 1);

	private static bool ready;

	internal static async Task<HalloweenProgress> UpdateAsync(string season, int uuid, Action<HalloweenProgress>? change = null)
	{
		MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
		HalloweenProgress result;
		await using (MySqlConnection connection = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase)))
		{
			using CancellationTokenSource budget = SqlExecutionScope.CreateBudget(CancellationToken.None);
			CancellationToken token = budget.Token;
			await connection.OpenAsync(token).ConfigureAwait(continueOnCapturedContext: false);
			await SchemaLock.WaitAsync(token).ConfigureAwait(continueOnCapturedContext: false);
			try
			{
				if (!ready)
				{
					using MySqlCommand schema = new MySqlCommand("CREATE TABLE IF NOT EXISTS halloween_progress (season VARCHAR(48) NOT NULL, uuid INT NOT NULL, progress LONGTEXT NOT NULL, PRIMARY KEY(season,uuid)) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4", connection);
					await schema.ExecuteNonQueryAsync(token).ConfigureAwait(continueOnCapturedContext: false);
					ready = true;
				}
			}
			finally
			{
				SchemaLock.Release();
			}
			HalloweenProgress halloweenProgress;
			await using (MySqlTransaction transaction = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, token).ConfigureAwait(continueOnCapturedContext: false))
			{
				HalloweenProgress state = await ReadAsync(connection, transaction, season, uuid, token).ConfigureAwait(continueOnCapturedContext: false);
				change?.Invoke(state);
				state.UpdateCollection();
				await WriteAsync(connection, transaction, season, uuid, state, token).ConfigureAwait(continueOnCapturedContext: false);
				await transaction.CommitAsync(token).ConfigureAwait(continueOnCapturedContext: false);
				halloweenProgress = state;
			}
			result = halloweenProgress;
		}
		return result;
	}

	private static async Task<HalloweenProgress> ReadAsync(MySqlConnection connection, MySqlTransaction transaction, string season, int uuid, CancellationToken token)
	{
		using MySqlCommand insert = new MySqlCommand("INSERT IGNORE INTO halloween_progress(season,uuid,progress) VALUES(@season,@uuid,'{}')", connection, transaction);
		insert.Parameters.AddWithValue("@season", season);
		insert.Parameters.AddWithValue("@uuid", uuid);
		await insert.ExecuteNonQueryAsync(token).ConfigureAwait(continueOnCapturedContext: false);
		using MySqlCommand read = new MySqlCommand("SELECT progress FROM halloween_progress WHERE season=@season AND uuid=@uuid FOR UPDATE", connection, transaction);
		read.Parameters.AddWithValue("@season", season);
		read.Parameters.AddWithValue("@uuid", uuid);
		HalloweenProgress? halloweenProgress = JsonConvert.DeserializeObject<HalloweenProgress>(Convert.ToString(await read.ExecuteScalarAsync(token).ConfigureAwait(continueOnCapturedContext: false)) ?? "{}") ?? throw new InvalidOperationException("Missing Halloween progress");
		halloweenProgress.UpdateCollection();
		HalloweenBloodMoonRules.Normalize(halloweenProgress, ServerTime.NowMsk);
		return halloweenProgress;
	}

	private static async Task WriteAsync(MySqlConnection connection, MySqlTransaction transaction, string season, int uuid, HalloweenProgress state, CancellationToken token)
	{
		using MySqlCommand write = new MySqlCommand("UPDATE halloween_progress SET progress=@progress WHERE season=@season AND uuid=@uuid", connection, transaction);
		write.Parameters.AddWithValue("@season", season);
		write.Parameters.AddWithValue("@uuid", uuid);
		write.Parameters.AddWithValue("@progress", JsonConvert.SerializeObject(state));
		await write.ExecuteNonQueryAsync(token).ConfigureAwait(continueOnCapturedContext: false);
	}

	internal static async Task<HalloweenProgress> ClaimCollectionAsync(string season, int uuid, InventoryDomainService.WarehouseGrantLine[] rewards)
	{
		if (rewards.Length == 0)
		{
			throw new InvalidOperationException("Missing Halloween collection rewards");
		}
		string dataId = $"warehouse_{uuid}";
		InventoryDomainService.ExecuteResult executeResult = await InventoryDomainService.ExecuteAsync($"halloween:collection:{season}:{uuid}", "halloween_collection", uuid, InventoryWriteChannel.OrderedBagKeys(dataId), async (MySqlConnection connection, MySqlTransaction transaction) =>
		{
			CancellationToken token = SqlExecutionScope.CurrentToken;
			HalloweenProgress state = await ReadAsync(connection, transaction, season, uuid, token).ConfigureAwait(continueOnCapturedContext: false);
			if (!state.CanClaimCollection)
			{
				return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:collection_unavailable");
			}
			List<ItemLedger.MutationSnap> snaps = new List<ItemLedger.MutationSnap>();
			InventoryDomainService.WarehouseGrantLine[] array = rewards;
			foreach (InventoryDomainService.WarehouseGrantLine warehouseGrantLine in array)
			{
				string text = warehouseGrantLine.Data;
				if (warehouseGrantLine.ItemId == ItemId.SupernaturalRevolver && string.IsNullOrEmpty(text))
				{
					text = $"HW{Guid.NewGuid():N}_{CustomDamage.WeaponsHP[warehouseGrantLine.ItemId]}";
				}
				ItemLedger.CommitPlanResult commitPlanResult = await ItemLedger.TryCommitPlanAsync(connection, transaction, dataId, "warehouse", warehouseGrantLine.ItemId, warehouseGrantLine.Count, text, 10000, stack: true, 0, initializeFoodData: true).ConfigureAwait(continueOnCapturedContext: false);
				if (!commitPlanResult.Ok)
				{
					return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:" + commitPlanResult.Reason);
				}
				snaps.AddRange(commitPlanResult.Snaps);
			}
			state.CollectionClaimed = true;
			await WriteAsync(connection, transaction, season, uuid, state, token).ConfigureAwait(continueOnCapturedContext: false);
			return ((List<ItemLedger.MutationSnap> Snaps, string? ResultJson))(Snaps: snaps, ResultJson: null);
		}, JsonConvert.SerializeObject(rewards), recordOperation: true, projectViaOutbox: true).ConfigureAwait(continueOnCapturedContext: false);
		if (!executeResult.Ok)
		{
			throw new InvalidOperationException("Halloween collection grant failed: " + executeResult.Error);
		}
		return await UpdateAsync(season, uuid).ConfigureAwait(continueOnCapturedContext: false);
	}

	internal static async Task<(HalloweenProgress Actor, HalloweenProgress Target, string TargetRole)> BloodMoonActionAsync(string season, int actorUuid, int targetUuid, DateTime round, bool bite)
	{
		if (actorUuid <= 0 || targetUuid <= 0 || actorUuid == targetUuid)
		{
			throw new InvalidOperationException("Invalid Blood Moon participants");
		}
		MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
		(HalloweenProgress Actor, HalloweenProgress Target, string TargetRole) result;
		await using (MySqlConnection connection = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase)))
		{
			using CancellationTokenSource budget = SqlExecutionScope.CreateBudget(CancellationToken.None);
			CancellationToken token = budget.Token;
			await connection.OpenAsync(token).ConfigureAwait(continueOnCapturedContext: false);
			(HalloweenProgress Actor, HalloweenProgress Target, string TargetRole) tuple;
			await using (MySqlTransaction transaction = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, token).ConfigureAwait(continueOnCapturedContext: false))
			{
				int firstUuid = Math.Min(actorUuid, targetUuid);
				HalloweenProgress first = await ReadAsync(connection, transaction, season, firstUuid, token).ConfigureAwait(continueOnCapturedContext: false);
				HalloweenProgress halloweenProgress = await ReadAsync(connection, transaction, season, Math.Max(actorUuid, targetUuid), token).ConfigureAwait(continueOnCapturedContext: false);
				HalloweenProgress actor = ((firstUuid == actorUuid) ? first : halloweenProgress);
				HalloweenProgress target = ((firstUuid == targetUuid) ? first : halloweenProgress);
				string victimRole = HalloweenBloodMoonRules.Apply(actor, target, ServerTime.NowMsk, round, bite);
				await WriteAsync(connection, transaction, season, actorUuid, actor, token).ConfigureAwait(continueOnCapturedContext: false);
				await WriteAsync(connection, transaction, season, targetUuid, target, token).ConfigureAwait(continueOnCapturedContext: false);
				await transaction.CommitAsync(token).ConfigureAwait(continueOnCapturedContext: false);
				tuple = (Actor: actor, Target: target, TargetRole: victimRole);
			}
			result = tuple;
		}
		return result;
	}
}
