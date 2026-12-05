using System;
using System.Data;
using System.Threading;
using System.Threading.Tasks;
using MySqlConnector;
using NeptuneEvo.Businesses.MarketPlace.Methods;
using NeptuneEvo.Utils;
using Newtonsoft.Json.Linq;
using Redage.SDK;

namespace NeptuneEvo.Core;

public static class PropertyOwnershipRecovery
{
	private static readonly nLog Log = new nLog("Core.PropertyOwnershipRecovery");

	private static int _started;

	private static int _draining;

	public static void Start()
	{
		if (Interlocked.Exchange(ref _started, 1) != 0)
		{
			return;
		}
		EconomyEffects.Register("property:project:", HandleProjectOutboxAsync);
		Timers.Start("propertyOwnershipRecovery", 5000, () =>
		{
			if (!WorldBootGate.ShouldPauseBackgroundWorkers && Interlocked.CompareExchange(ref _draining, 1, 0) == 0 && Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				try
				{
					await DrainOnceAsync().ConfigureAwait(continueOnCapturedContext: false);
				}
				catch (Exception arg)
				{
					Log.Write($"DrainOnceAsync Exception: {arg}");
				}
				finally
				{
					Interlocked.Exchange(ref _draining, 0);
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Start", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\PropertyOwnershipRecovery.cs", 33) != TaskQueueAdmitResult.Accepted)
			{
				Log.Write("PropertyOwnershipRecovery admit rejected");
			}
		});
	}

	private static async Task HandleProjectOutboxAsync(string? payloadJson)
	{
		if (string.IsNullOrWhiteSpace(payloadJson))
		{
			return;
		}
		try
		{
			JObject jObject = JObject.Parse(payloadJson);
			string text = jObject.Value<string>("operation_key") ?? "";
			if (!string.IsNullOrWhiteSpace(text))
			{
				ProjectRam(jObject);
				await MarkProjectedAsync(text).ConfigureAwait(continueOnCapturedContext: false);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"HandleProjectOutboxAsync Exception: {arg}");
			throw;
		}
	}

	public static Task RecoverOnceAsync()
	{
		return DrainOnceAsync();
	}

	private static async Task DrainOnceAsync()
	{
		using MySqlCommand committedCmd = new MySqlCommand("SELECT `op_key`,`payload_json`,`result_json` FROM `economy_ops` WHERE `domain`='property' AND `status`='committed' AND (`next_attempt_at` IS NULL OR `next_attempt_at`<=@now) ORDER BY `id` ASC LIMIT 32");
		committedCmd.Parameters.AddWithValue("@now", ServerTime.NowMsk);
		using DataTable committed = await MySQL.QueryReadAsync(committedCmd).ConfigureAwait(continueOnCapturedContext: false);
		if (committed != null)
		{
			foreach (DataRow row in committed.Rows)
			{
				if (row != null)
				{
					string text = Convert.ToString(row["op_key"]) ?? "";
					if (!string.IsNullOrWhiteSpace(text))
					{
						ProjectRamFromRow(row);
						await MarkProjectedAsync(text).ConfigureAwait(continueOnCapturedContext: false);
					}
				}
			}
		}
		using MySqlCommand projectedCmd = new MySqlCommand("SELECT `op_key`,`payload_json` FROM `economy_ops` WHERE `domain`='property' AND `status`='projected' AND (`next_attempt_at` IS NULL OR `next_attempt_at`<=@now) ORDER BY `id` ASC LIMIT 32");
		projectedCmd.Parameters.AddWithValue("@now", ServerTime.NowMsk);
		using DataTable projected = await MySQL.QueryReadAsync(projectedCmd).ConfigureAwait(continueOnCapturedContext: false);
		if (projected == null)
		{
			return;
		}
		foreach (DataRow row2 in projected.Rows)
		{
			if (row2 == null)
			{
				continue;
			}
			string operationKey = Convert.ToString(row2["op_key"]) ?? "";
			string text2 = ReadPayload(row2)?.Value<string>("credit_key");
			if (string.IsNullOrWhiteSpace(operationKey))
			{
				continue;
			}
			if (!string.IsNullOrWhiteSpace(text2))
			{
				string text3 = await EconomyLedger.ReadStatusByCreditKeyAsync(text2).ConfigureAwait(continueOnCapturedContext: false);
				if (text3 == "pending" || text3 == "missing")
				{
					continue;
				}
			}
			await MarkCompletedAsync(operationKey).ConfigureAwait(continueOnCapturedContext: false);
		}
	}

	private static JObject? ReadPayload(DataRow row)
	{
		string text = ((row["payload_json"] == DBNull.Value) ? null : Convert.ToString(row["payload_json"]));
		if (string.IsNullOrWhiteSpace(text))
		{
			return null;
		}
		try
		{
			return JObject.Parse(text);
		}
		catch (Exception ex)
		{
			Log.Write("ReadPayload Exception: " + ex.Message);
			return null;
		}
	}

	private static void ProjectRamFromRow(DataRow row)
	{
		JObject jObject = ReadPayload(row);
		if (jObject != null && Enum.TryParse<OwnershipAssetKind>(jObject.Value<string>("property_type") ?? "", ignoreCase: true, out var result))
		{
			int valueOrDefault = jObject.Value<int?>("property_id").GetValueOrDefault();
			if (valueOrDefault > 0)
			{
				int valueOrDefault2 = jObject.Value<int?>("to_owner").GetValueOrDefault();
				int valueOrDefault3 = jObject.Value<int?>("from_owner").GetValueOrDefault();
				ApplyRam(result, valueOrDefault, valueOrDefault2, valueOrDefault3);
			}
		}
	}

	private static void ProjectRam(JObject json)
	{
		if (Enum.TryParse<OwnershipAssetKind>(json.Value<string>("property_type") ?? "", ignoreCase: true, out var result))
		{
			int valueOrDefault = json.Value<int?>("property_id").GetValueOrDefault();
			int valueOrDefault2 = json.Value<int?>("to_owner").GetValueOrDefault();
			int valueOrDefault3 = json.Value<int?>("from_owner").GetValueOrDefault();
			if (valueOrDefault > 0)
			{
				ApplyRam(result, valueOrDefault, valueOrDefault2, valueOrDefault3);
			}
		}
	}

	private static void ApplyRam(OwnershipAssetKind kind, int propertyId, int toOwner, int fromOwner)
	{
		Trigger.SetMainTask(() =>
		{
			try
			{
				MarketplaceOwnership.ProjectSet(kind, propertyId, toOwner, fromOwner);
			}
			catch (Exception arg)
			{
				Log.Write($"ApplyRam Exception: {arg}");
			}
		}, "ApplyRam", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\PropertyOwnershipRecovery.cs", 163);
	}

	private static async Task MarkProjectedAsync(string operationKey)
	{
		using MySqlCommand cmd = new MySqlCommand("UPDATE `economy_ops` SET `status`='projected', `updated_at`=@now WHERE `op_key`=@k AND `domain`='property' AND `status`='committed'");
		cmd.Parameters.AddWithValue("@k", operationKey);
		cmd.Parameters.AddWithValue("@now", ServerTime.NowMsk);
		await MySQL.QueryAsyncAffected(cmd).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static async Task MarkCompletedAsync(string operationKey)
	{
		using MySqlCommand cmd = new MySqlCommand("UPDATE `economy_ops` SET `status`='completed', `updated_at`=@now, `completed_at`=@now WHERE `op_key`=@k AND `domain`='property' AND `status`='projected'");
		cmd.Parameters.AddWithValue("@k", operationKey);
		cmd.Parameters.AddWithValue("@now", ServerTime.NowMsk);
		await MySQL.QueryAsyncAffected(cmd).ConfigureAwait(continueOnCapturedContext: false);
	}
}
