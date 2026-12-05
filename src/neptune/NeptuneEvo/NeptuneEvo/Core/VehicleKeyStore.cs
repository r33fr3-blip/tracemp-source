using System;
using System.Collections.Generic;
using System.Data;
using System.Threading;
using System.Threading.Tasks;
using GTANetworkAPI;
using MySqlConnector;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Database.Models;
using NeptuneEvo.Utils;
using NeptuneEvo.VehicleData.Models;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Core;

public sealed class VehicleKeyStore : Script
{
	private sealed class Projection
	{
		public int Uuid;

		public int VehicleId;

		public string Number = "";
	}

	private const string ProjectionPrefix = "vehicle:key:";

	[ServerEvent(Event.ResourceStart)]
	public void Register()
	{
		EconomyEffects.Register("vehicle:key:", ProjectAsync);
	}

	public static async Task<InventoryDomainService.ExecuteResult> ChangeAsync(int uuid, NeptuneEvo.VehicleData.Models.VehicleData vehicle)
	{
		int nextKey = checked(vehicle.KeyNum + 1);
		string operationKey = $"vehicle:locks:{uuid}:{vehicle.SqlId}:{nextKey}";
		IReadOnlyList<string> bagKeys = InventoryWriteChannel.OrderedBagKeys($"char_{uuid}");
		IReadOnlyList<string> bagKeys2 = bagKeys;
		Func<CancellationToken, Task<InventoryDomainService.ExecuteResult>> work = (CancellationToken ct) => EconomyWriteCoordinator.RunAsync(new string[2]
		{
			EconomyWriteCoordinator.Character(uuid),
			EconomyWriteCoordinator.Vehicle(vehicle.SqlId)
		}, async () =>
		{
			MoneyFlushResult moneyFlushResult = await Money.FlushMoneyHeldAsync(uuid).ConfigureAwait(continueOnCapturedContext: false);
			if (moneyFlushResult == MoneyFlushResult.TransientFail || moneyFlushResult == MoneyFlushResult.MissingTarget)
			{
				throw new InvalidOperationException("Vehicle key cash flush failed");
			}
			long? cashAfter = null;
			InventoryDomainService.ExecuteResult changed = await InventoryDomainService.ExecuteAsync(operationKey, "car_locks", uuid, bagKeys, async (MySqlConnection connection, MySqlTransaction tx) =>
			{
				List<ItemLedger.MutationSnap> snaps = new List<ItemLedger.MutationSnap>();
				await SqlTransactionTables.RequireInnoDbAsync(connection, tx, ct, "vehicles", "characters", "items_data", "economy_ops", "economy_effects").ConfigureAwait(continueOnCapturedContext: false);
				(List<ItemLedger.MutationSnap> Snaps, string? ResultJson) result2;
				await using (MySqlCommand read = new MySqlCommand("SELECT keynum FROM vehicles WHERE auto_id=@id AND owner_uuid=@uuid FOR UPDATE", connection, tx))
				{
					read.Parameters.AddWithValue("@id", vehicle.SqlId);
					read.Parameters.AddWithValue("@uuid", uuid);
					object obj = await read.ExecuteScalarAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
					if (obj == null || obj == DBNull.Value || Convert.ToInt32(obj) != nextKey - 1)
					{
						result2 = (Snaps: snaps, ResultJson: "fail:access_denied");
					}
					else
					{
						ItemLedger.CommitPlanResult plan = await ItemLedger.TryCommitPlanAsync(connection, tx, $"char_{uuid}", "inventory", ItemId.CarKey, 1, $"{vehicle.SqlId}_{nextKey}", 35, stack: false, 0).ConfigureAwait(continueOnCapturedContext: false);
						if (!plan.Ok)
						{
							result2 = (Snaps: snaps, ResultJson: "fail:inventory_full");
						}
						else
						{
							EconomyMoneyDebitOutcome economyMoneyDebitOutcome = await EconomyMoneyDebit.TryDebitInTx(connection, tx, "character", uuid, 100L).ConfigureAwait(continueOnCapturedContext: false);
							if (!economyMoneyDebitOutcome.Ok)
							{
								result2 = (Snaps: snaps, ResultJson: "fail:insufficient_money");
							}
							else
							{
								cashAfter = economyMoneyDebitOutcome.BalanceAfter;
								(List<ItemLedger.MutationSnap> Snaps, string? ResultJson) tuple;
								await using (MySqlCommand update = new MySqlCommand("UPDATE vehicles SET keynum=@key WHERE auto_id=@id", connection, tx))
								{
									update.Parameters.AddWithValue("@key", nextKey);
									update.Parameters.AddWithValue("@id", vehicle.SqlId);
									await update.ExecuteNonQueryAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
									await EconomyEffects.EnqueueInTransaction(connection, tx, "vehicle", operationKey, "vehicle:key:" + operationKey, JsonConvert.SerializeObject(new
									{
										Uuid = uuid,
										VehicleId = vehicle.SqlId,
										Number = vehicle.Number
									})).ConfigureAwait(continueOnCapturedContext: false);
									tuple = (Snaps: plan.Snaps, ResultJson: null);
								}
								result2 = tuple;
							}
						}
					}
				}
				return result2;
			}, null, recordOperation: true, projectViaOutbox: true).ConfigureAwait(continueOnCapturedContext: false);
			if (changed.Ok && cashAfter.HasValue)
			{
				await Trigger.RunOnMainThreadAsync(() =>
				{
					EconomyRamProjection.SyncMoneyFromSqlHeld(uuid, cashAfter.Value);
					vehicle.KeyNum = nextKey;
					GameLog.Money($"player({uuid})", "server", 100L, "carLocks(" + vehicle.Number + ")");
				}, "ChangeAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\VehicleKeyStore.cs", 71).ConfigureAwait(continueOnCapturedContext: false);
			}
			return changed;
		});
		string operationKey2 = operationKey;
		InventoryDomainService.ExecuteResult result = await InventoryWriteChannel.RunAsync(bagKeys2, work, default, operationKey2).ConfigureAwait(continueOnCapturedContext: false);
		if (result.Ok)
		{
			await EconomyEffects.DispatchCommittedSafeAsync(operationKey).ConfigureAwait(continueOnCapturedContext: false);
		}
		return result;
	}

	private static async Task ProjectAsync(string? json)
	{
		Projection projection = JsonConvert.DeserializeObject<Projection>(json ?? "") ?? throw new ArgumentException("Missing vehicle key projection");
		await EconomyWriteCoordinator.RunAsync(new string[2]
		{
			EconomyWriteCoordinator.Character(projection.Uuid),
			EconomyWriteCoordinator.Vehicle(projection.VehicleId)
		}, async () =>
		{
			if (!(await EconomyLedger.DrainCharacterAsync(projection.Uuid).ConfigureAwait(continueOnCapturedContext: false)))
			{
				throw new InvalidOperationException("Vehicle key cash ledger pending");
			}
			MoneyFlushResult moneyFlushResult = await Money.FlushMoneyHeldAsync(projection.Uuid).ConfigureAwait(continueOnCapturedContext: false);
			if (moneyFlushResult == MoneyFlushResult.TransientFail || moneyFlushResult == MoneyFlushResult.MissingTarget)
			{
				throw new InvalidOperationException("Vehicle key projection cash flush failed");
			}
			using MySqlCommand cmd = new MySqlCommand("SELECT c.money,v.keynum FROM characters c LEFT JOIN vehicles v ON v.auto_id=@id WHERE c.uuid=@uuid");
			cmd.Parameters.AddWithValue("@id", projection.VehicleId);
			cmd.Parameters.AddWithValue("@uuid", projection.Uuid);
			using DataTable rows = await MySQL.QueryReadAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
			if (rows == null)
			{
				throw new InvalidOperationException("Vehicle key projection read failed");
			}
			if (rows.Rows.Count != 0)
			{
				long cash = Convert.ToInt64(rows.Rows[0][0]);
				int? key = ((rows.Rows[0][1] == DBNull.Value) ? ((int?)null) : new int?(Convert.ToInt32(rows.Rows[0][1])));
				await Trigger.RunOnMainThreadAsync(() =>
				{
					EconomyRamProjection.SyncMoneyFromSqlHeld(projection.Uuid, cash);
					NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumberCached = VehicleManager.GetVehicleToNumberCached(projection.Number);
					if (key.HasValue && vehicleToNumberCached?.SqlId == projection.VehicleId)
					{
						vehicleToNumberCached.KeyNum = key.Value;
					}
				}, "ProjectAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\VehicleKeyStore.cs", 115).ConfigureAwait(continueOnCapturedContext: false);
			}
		}).ConfigureAwait(continueOnCapturedContext: false);
	}
}
