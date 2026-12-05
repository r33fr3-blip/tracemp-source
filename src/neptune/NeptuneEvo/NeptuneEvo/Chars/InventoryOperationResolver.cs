using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MySqlConnector;
using NeptuneEvo.Core;
using Newtonsoft.Json;
using Redage.SDK;
using Redage.SDK.Models;

namespace NeptuneEvo.Chars;

public static class InventoryOperationResolver
{
	private static readonly nLog Log = new nLog("Chars.InventoryOperationResolver");

	public static async Task<InventoryOperationResolveResult> ResolveAsync(string operationKey, bool projectIfCommitted = true, string? expectedOperationType = null, string? expectedPayloadJson = null, int? expectedActorUuid = null)
	{
		try
		{
			MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
			return await ResolveAsync(MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase), operationKey, projectIfCommitted, SqlExecutionScope.CurrentToken, expectedOperationType, expectedPayloadJson, expectedActorUuid).ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (Exception arg)
		{
			Log.Write($"ResolveAsync Exception op={operationKey}: {arg}");
			return new InventoryOperationResolveResult
			{
				Status = InventoryOperationResolveStatus.Unknown
			};
		}
	}

	public static async Task<InventoryOperationResolveResult> ResolveAsync(string connectionString, string operationKey, bool projectIfCommitted, CancellationToken cancellationToken, string? expectedOperationType = null, string? expectedPayloadJson = null, int? expectedActorUuid = null)
	{
		InventoryOperationResolveResult result = new InventoryOperationResolveResult
		{
			Status = InventoryOperationResolveStatus.Missing
		};
		if (string.IsNullOrWhiteSpace(operationKey))
		{
			result.Status = InventoryOperationResolveStatus.Unknown;
			return result;
		}
		try
		{
			InventoryOperationResolveResult result2;
			await using (MySqlConnection connection = new MySqlConnection(connectionString))
			{
				await connection.OpenAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
				InventoryOperationResolveResult inventoryOperationResolveResult2;
				await using (MySqlCommand cmd = new MySqlCommand("SELECT `status`,`result_json`,`op_type`,`payload_hash`,`actor_uuid` FROM `economy_ops` WHERE `op_key`=@k AND `domain`='inventory' LIMIT 1", connection))
				{
					cmd.Parameters.AddWithValue("@k", operationKey);
					InventoryOperationResolveResult inventoryOperationResolveResult;
					await using (MySqlDataReader reader = await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false))
					{
						if (!(await reader.ReadAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false)))
						{
							inventoryOperationResolveResult = result;
						}
						else if ((expectedOperationType != null && (!string.Equals(reader.GetString(2), expectedOperationType, StringComparison.Ordinal) || !string.Equals(reader.GetString(3), EconomyOps.HashPayload(EconomyOps.NormalizePayloadJson(expectedPayloadJson)), StringComparison.Ordinal))) || (expectedActorUuid.HasValue && reader.GetInt32(4) != expectedActorUuid.Value))
						{
							result.Status = InventoryOperationResolveStatus.Unknown;
							inventoryOperationResolveResult = result;
						}
						else
						{
							string a = (reader.IsDBNull(0) ? "" : reader.GetString(0));
							result.ResultJson = (reader.IsDBNull(1) ? null : reader.GetString(1));
							if ((string.Equals(a, "committed", StringComparison.OrdinalIgnoreCase) || string.Equals(a, "projected", StringComparison.OrdinalIgnoreCase) || string.Equals(a, "completed", StringComparison.OrdinalIgnoreCase)) && !TryReadSnaps(result.ResultJson, out result.Snaps))
							{
								result.ResultJson = null;
								result.Status = InventoryOperationResolveStatus.Unknown;
								inventoryOperationResolveResult = result;
							}
							else if (string.Equals(a, "projected", StringComparison.OrdinalIgnoreCase) || string.Equals(a, "completed", StringComparison.OrdinalIgnoreCase))
							{
								result.Status = InventoryOperationResolveStatus.Projected;
								inventoryOperationResolveResult = result;
							}
							else if (string.Equals(a, "committed", StringComparison.OrdinalIgnoreCase))
							{
								result.Status = InventoryOperationResolveStatus.Committed;
								await reader.DisposeAsync().ConfigureAwait(continueOnCapturedContext: false);
								if (projectIfCommitted)
								{
									await EconomyEffects.DispatchCommittedByEffectKeyAsync(operationKey).ConfigureAwait(continueOnCapturedContext: false);
									result.Status = InventoryOperationResolveStatus.Projected;
								}
								inventoryOperationResolveResult = result;
							}
							else if (string.Equals(a, "failed", StringComparison.OrdinalIgnoreCase) || string.Equals(a, "dead", StringComparison.OrdinalIgnoreCase))
							{
								result.Status = InventoryOperationResolveStatus.Failed;
								inventoryOperationResolveResult = result;
							}
							else
							{
								result.Status = InventoryOperationResolveStatus.Unknown;
								inventoryOperationResolveResult = result;
							}
						}
					}
					inventoryOperationResolveResult2 = inventoryOperationResolveResult;
				}
				result2 = inventoryOperationResolveResult2;
			}
			return result2;
		}
		catch (Exception arg)
		{
			Log.Write($"ResolveAsync Exception op={operationKey}: {arg}");
			result.Status = InventoryOperationResolveStatus.Unknown;
			return result;
		}
	}

	internal static bool TryReadSnaps(string? resultJson, out List<ItemLedger.MutationSnap> snaps)
	{
		snaps = new List<ItemLedger.MutationSnap>();
		if (string.IsNullOrWhiteSpace(resultJson))
		{
			return true;
		}
		if (resultJson == "saved_epinephrine")
		{
			return true;
		}
		try
		{
			List<ItemLedger.MutationSnap> list = JsonConvert.DeserializeObject<List<ItemLedger.MutationSnap>>(resultJson);
			if (list == null || list.Any((ItemLedger.MutationSnap snap) => snap == null || snap.AutoId <= 0 || string.IsNullOrEmpty(snap.DataId) || string.IsNullOrEmpty(snap.Location) || snap.Count < 0))
			{
				return false;
			}
			snaps = list;
			return true;
		}
		catch (JsonException)
		{
			return false;
		}
	}
}
