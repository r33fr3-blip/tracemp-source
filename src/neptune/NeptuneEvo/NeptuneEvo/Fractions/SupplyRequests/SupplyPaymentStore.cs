using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data;
using System.Threading;
using System.Threading.Tasks;
using MySqlConnector;
using NeptuneEvo.Chars;
using NeptuneEvo.Core;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Utils;
using Redage.SDK;

namespace NeptuneEvo.Fractions.SupplyRequests;

public static class SupplyPaymentStore
{
	private sealed class Attempt
	{
		public readonly SemaphoreSlim Calls = new SemaphoreSlim(1, 1);

		public bool Held;

		public long SourceBefore;

		public long ArmyBefore;

		public bool Captured;

		public bool WorkExecuted;

		public bool Projected;

		public bool Completed;

		public bool Success;

		public int RequestId;
	}

	private static readonly ConcurrentDictionary<string, Attempt> Attempts = new ConcurrentDictionary<string, Attempt>();

	public static async Task<bool?> ApplyAsync(SupplyRequestEntry request, int actorUuid, int approverFraction, string approverName, DateTime scheduledAt, bool refund, string reason = "", Func<bool>? validateActor = null, string? createKey = null)
	{
		CancellationToken ct = SqlExecutionScope.CurrentToken;
		bool create = createKey != null;
		string key = createKey ?? string.Format("supply:{0}:{1}", refund ? "refund" : "approve", request.Id);
		if (!Attempts.ContainsKey(key) && Attempts.Count >= 2048)
		{
			return null;
		}
		Attempt attempt = Attempts.GetOrAdd(key, (string _) => new Attempt());
		await attempt.Calls.WaitAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
		int armyId = 14;
		int sourceId = request.RequesterFractionId;
		int firstId = Math.Min(sourceId, armyId);
		int secondId = Math.Max(sourceId, armyId);
		try
		{
			if (attempt.Completed)
			{
				return attempt.Success;
			}
			if (!attempt.Held)
			{
				await TreasuryBalance.FractionGate(firstId).WaitAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
				try
				{
					if (firstId != secondId)
					{
						await TreasuryBalance.FractionGate(secondId).WaitAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
					}
				}
				catch
				{
					TreasuryBalance.FractionGate(firstId).Release();
					throw;
				}
				attempt.Held = true;
			}
			if (!attempt.Captured)
			{
				await Trigger.RunOnMainThreadAsync(() =>
				{
					attempt.SourceBefore = Manager.GetFractionData(sourceId)?.Money ?? 0;
					attempt.ArmyBefore = Manager.GetFractionData(armyId)?.Money ?? 0;
					attempt.Captured = true;
				}, ct, "ApplyAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\SupplyRequests\\SupplyPaymentStore.cs", 65).ConfigureAwait(continueOnCapturedContext: false);
			}
			InventoryDomainService.ExecuteResult result = await InventoryDomainService.ExecuteAsync(key, "supply_payment", request.RequesterUuid, InventoryWriteChannel.OrderedBagKeys($"fraction_treasury_{sourceId}", $"fraction_treasury_{armyId}"), async (MySqlConnection connection, MySqlTransaction tx) =>
			{
				attempt.WorkExecuted = true;
				if ((validateActor == null) ? (!refund) : (!(await Trigger.RunOnMainThreadAsync(validateActor, SqlExecutionScope.CurrentToken, "ApplyAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\SupplyRequests\\SupplyPaymentStore.cs", 76).ConfigureAwait(continueOnCapturedContext: false))))
				{
					return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:access_denied");
				}
				await SqlTransactionTables.RequireInnoDbAsync(connection, tx, SqlExecutionScope.CurrentToken, "fractions", "fraction_supply_requests", "economy_ops").ConfigureAwait(continueOnCapturedContext: false);
				(List<ItemLedger.MutationSnap> Snaps, string? ResultJson) tuple;
				(List<ItemLedger.MutationSnap> Snaps, string? ResultJson) result2;
				if (create)
				{
					await using (MySqlCommand lockFraction = new MySqlCommand("SELECT id FROM fractions WHERE id=@id FOR UPDATE", connection, tx))
					{
						lockFraction.Parameters.AddWithValue("@id", sourceId);
						if (await lockFraction.ExecuteScalarAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false) == null)
						{
							result2 = (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:fraction_missing");
							goto IL_076c;
						}
						await using (MySqlCommand active = new MySqlCommand("SELECT COUNT(*) FROM fraction_supply_requests WHERE requester_fraction_id=@fid AND status IN ('pending','scheduled')", connection, tx))
						{
							active.Parameters.AddWithValue("@fid", sourceId);
							if (Convert.ToInt64(await active.ExecuteScalarAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false)) > 0)
							{
								tuple = (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:active_request");
								goto IL_0695;
							}
							await using (MySqlCommand insert = new MySqlCommand("INSERT INTO fraction_supply_requests (requester_fraction_id,requester_uuid,requester_name,material_amount,material_type,status) VALUES (@fid,@uuid,@name,@amount,@type,'pending'); SELECT LAST_INSERT_ID();", connection, tx))
							{
								insert.Parameters.AddWithValue("@fid", sourceId);
								insert.Parameters.AddWithValue("@uuid", request.RequesterUuid);
								insert.Parameters.AddWithValue("@name", request.RequesterName ?? "");
								insert.Parameters.AddWithValue("@amount", request.MaterialAmount);
								insert.Parameters.AddWithValue("@type", request.MaterialType);
								Attempt attempt2 = attempt;
								attempt2.RequestId = Convert.ToInt32(await insert.ExecuteScalarAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false));
							}
						}
						tuple = default;
						goto end_IL_0211;
						IL_0695:
						result2 = tuple;
						goto IL_076c;
						end_IL_0211:;
					}
					result2 = default;
				}
				else
				{
					attempt.RequestId = request.Id;
				}
				string type;
				int amount;
				string status;
				long paid;
				int issued;
				await using (MySqlCommand insert = new MySqlCommand("SELECT material_type,material_amount,status,payment_amount,issued_boxes FROM fraction_supply_requests WHERE id=@id AND requester_fraction_id=@fid FOR UPDATE", connection, tx))
				{
					insert.Parameters.AddWithValue("@id", attempt.RequestId);
					insert.Parameters.AddWithValue("@fid", sourceId);
					await using (MySqlDataReader reader = await insert.ExecuteReaderAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
					{
						if (!(await reader.ReadAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false)))
						{
							tuple = (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:invalid_request");
							goto IL_0a6b;
						}
						type = reader.GetString(0);
						amount = reader.GetInt32(1);
						status = reader.GetString(2);
						paid = reader.GetInt64(3);
						issued = reader.GetInt32(4);
					}
					tuple = default;
					goto end_IL_07f7;
					IL_0a6b:
					return tuple;
					end_IL_07f7:;
				}
				result2 = default;
				if ((!refund && status != "pending") || (refund && status != "scheduled"))
				{
					return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:invalid_request");
				}
				if (refund && issued > 0)
				{
					return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:invalid_request");
				}
				if (!MaterialSupplyRules.IsType(type) || amount < 1)
				{
					return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:invalid_request");
				}
				(int Id, long Money)[] array = new (int, long)[2]
				{
					(sourceId, attempt.SourceBefore),
					(armyId, attempt.ArmyBefore)
				};
				for (int i = 0; i < array.Length; i++)
				{
					(int Id, long Money) entry = array[i];
					await using (MySqlCommand insert = new MySqlCommand("SELECT id FROM fractions WHERE id=@id FOR UPDATE", connection, tx))
					{
						insert.Parameters.AddWithValue("@id", entry.Id);
						if (await insert.ExecuteScalarAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false) == null)
						{
							return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:fraction_missing");
						}
						await using (MySqlCommand active = new MySqlCommand("UPDATE fractions SET money=@m WHERE id=@id", connection, tx))
						{
							active.Parameters.AddWithValue("@m", entry.Money);
							active.Parameters.AddWithValue("@id", entry.Id);
							await active.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
						}
					}
					result2 = default;
				}
				long price = ((sourceId == armyId) ? 0 : (refund ? paid : ((long)amount * (long)MaterialSupplyRules.UnitPrice(type))));
				if (price > 0)
				{
					int num = (refund ? armyId : sourceId);
					int i = (refund ? sourceId : armyId);
					await using (MySqlCommand active = new MySqlCommand("UPDATE fractions SET money=money-@n WHERE id=@id AND money>=@n", connection, tx))
					{
						active.Parameters.AddWithValue("@n", price);
						active.Parameters.AddWithValue("@id", num);
						if (await active.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false) != 1)
						{
							result2 = (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:insufficient_funds");
							goto IL_142b;
						}
						await using (MySqlCommand insert = new MySqlCommand("UPDATE fractions SET money=money+@n WHERE id=@id", connection, tx))
						{
							insert.Parameters.AddWithValue("@n", price);
							insert.Parameters.AddWithValue("@id", i);
							if (await insert.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false) != 1)
							{
								tuple = (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:fraction_missing");
								goto IL_1353;
							}
						}
						goto end_IL_10cc;
						IL_1353:
						result2 = tuple;
						goto IL_142b;
						end_IL_10cc:;
					}
					result2 = default;
				}
				await using (MySqlCommand update = new MySqlCommand(refund ? "UPDATE fraction_supply_requests SET status='cancelled',payment_amount=0,reject_reason=@reason WHERE id=@id AND status='scheduled'" : "UPDATE fraction_supply_requests SET status='scheduled',payment_amount=@paid,scheduled_at=@scheduled,approved_by_fraction_id=NULL,approved_by_uuid=NULL,approved_by_name=NULL,approved_at=@now WHERE id=@id AND status='pending'", connection, tx))
				{
					update.Parameters.AddWithValue("@id", attempt.RequestId);
					update.Parameters.AddWithValue("@reason", reason);
					update.Parameters.AddWithValue("@paid", price);
					update.Parameters.AddWithValue("@scheduled", scheduledAt);
					update.Parameters.AddWithValue("@fid", approverFraction);
					update.Parameters.AddWithValue("@uuid", actorUuid);
					update.Parameters.AddWithValue("@name", approverName);
					update.Parameters.AddWithValue("@now", ServerTime.NowMsk);
					result2 = ((await update.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false) == 1) ? (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "[]") : (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:invalid_request"));
				}
				return result2;
				IL_076c:
				return result2;
				IL_142b:
				return result2;
			}, null, recordOperation: true, projectViaOutbox: true).ConfigureAwait(continueOnCapturedContext: false);
			if (!result.Ok && result.Error != "invalid_request" && result.Error != "fraction_missing" && result.Error != "insufficient_funds" && result.Error != "access_denied" && result.Error != "player_changed" && result.Error != "active_request")
			{
				return null;
			}
			if (result.Ok && attempt.WorkExecuted && !attempt.Projected)
			{
				using (MySqlCommand command = new MySqlCommand("SELECT id,money FROM fractions WHERE id=@source OR id=@army"))
				{
					command.Parameters.AddWithValue("@source", sourceId);
					command.Parameters.AddWithValue("@army", armyId);
					DataTable rows = await MySQL.QueryReadAsync(command, ct).ConfigureAwait(continueOnCapturedContext: false);
					try
					{
						if (rows == null)
						{
							return null;
						}
						await Trigger.RunOnMainThreadAsync(() =>
						{
							if (!attempt.Projected)
							{
								foreach (DataRow row in rows.Rows)
								{
									if (row != null)
									{
										int num = Convert.ToInt32(row["id"]);
										FractionData fractionData = Manager.GetFractionData(num);
										if (fractionData != null)
										{
											fractionData.Money = TreasuryBalance.Merge(fractionData.Money, (num == sourceId) ? attempt.SourceBefore : attempt.ArmyBefore, Convert.ToInt64(row["money"]));
										}
									}
								}
								attempt.Projected = true;
							}
						}, ct, "ApplyAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\SupplyRequests\\SupplyPaymentStore.cs", 169).ConfigureAwait(continueOnCapturedContext: false);
					}
					finally
					{
						if (rows != null)
						{
							((IDisposable)rows).Dispose();
						}
					}
				}
			}
			if (result.Ok && attempt.RequestId > 0)
			{
				request.Id = attempt.RequestId;
			}
			attempt.Completed = true;
			attempt.Success = result.Ok;
			attempt.Held = false;
			if (firstId != secondId)
			{
				TreasuryBalance.FractionGate(secondId).Release();
			}
			TreasuryBalance.FractionGate(firstId).Release();
			((ICollection<KeyValuePair<string, Attempt>>)Attempts).Remove(new KeyValuePair<string, Attempt>(key, attempt));
			return result.Ok;
		}
		finally
		{
			attempt.Calls.Release();
		}
	}
}
