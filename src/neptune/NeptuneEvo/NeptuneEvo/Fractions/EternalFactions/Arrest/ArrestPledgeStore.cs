using System;
using System.Data;
using System.Threading;
using System.Threading.Tasks;
using MySqlConnector;
using NeptuneEvo.Core;
using NeptuneEvo.Utils;
using Redage.SDK;

namespace NeptuneEvo.Fractions.EternalFactions.Arrest;

public sealed class ArrestPledgeStore
{
	private static readonly nLog Log = new nLog("Core.ArrestPledgeStore");

	private readonly Func<string> connectionString;

	public ArrestPledgeStore(Func<string> connectionString)
	{
		this.connectionString = connectionString;
	}

	private static void Validate(ArrestPledgeRequest request)
	{
		if (Guid.TryParseExact(request.Id, "N", out var _) && request.Uuid > 0 && request.Amount > 0)
		{
			string? arrestInfo = request.ArrestInfo;
			if (arrestInfo == null || arrestInfo.Length <= 4096)
			{
				return;
			}
		}
		throw new ArgumentException("Invalid pledge request");
	}

	private static bool Committed(EconomyOpRow? receipt, ArrestPledgeRequest request)
	{
		if (receipt == null)
		{
			return false;
		}
		if (receipt.ActorUuid != request.Uuid || receipt.Domain != "arrest" || receipt.OpType != "pledge_pay" || receipt.PayloadHash != EconomyOps.HashPayload(request.Payload))
		{
			throw new InvalidOperationException("Pledge receipt mismatch");
		}
		return receipt.Status == "completed";
	}

	public async Task<(bool Committed, bool OutcomeKnown)> PayAsync(ArrestPledgeRequest request, CancellationToken ct)
	{
		Validate(request);
		EconomyWriteCoordinator.AssertHeld(EconomyWriteCoordinator.Character(request.Uuid));
		using CancellationTokenSource budget = SqlExecutionScope.CreateBudget(ct);
		using (SqlExecutionScope.Enter(budget.Token))
		{
			bool commitAttempted = false;
			(bool Committed, bool OutcomeKnown) result;
			await using (MySqlConnection connection = new MySqlConnection(connectionString()))
			{
				await connection.OpenAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
				(bool Committed, bool OutcomeKnown) tuple3;
				await using (MySqlTransaction tx = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, budget.Token).ConfigureAwait(continueOnCapturedContext: false))
				{
					try
					{
						await SqlTransactionTables.RequireInnoDbAsync(connection, tx, budget.Token, "characters", "economy_ops", "economy_ledger", "economy_effects").ConfigureAwait(continueOnCapturedContext: false);
						int arrest;
						string arrestInfo;
						int demorgan;
						(bool Committed, bool OutcomeKnown) tuple2;
						await using (MySqlCommand locked = new MySqlCommand("SELECT arrest,arrestinfo,demorgan FROM characters WHERE uuid=@u FOR UPDATE", connection, tx))
						{
							locked.Parameters.AddWithValue("@u", request.Uuid);
							(bool Committed, bool OutcomeKnown) tuple;
							await using (MySqlDataReader rows = await locked.ExecuteReaderAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false))
							{
								if (!(await rows.ReadAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false)))
								{
									tuple = (Committed: false, OutcomeKnown: true);
									goto IL_05d8;
								}
								arrest = ((!rows.IsDBNull(0)) ? rows.GetInt32(0) : 0);
								arrestInfo = (rows.IsDBNull(1) ? null : rows.GetString(1));
								demorgan = ((!rows.IsDBNull(2)) ? rows.GetInt32(2) : 0);
							}
							goto end_IL_0375;
							IL_05d8:
							tuple2 = tuple;
							goto IL_06aa;
							end_IL_0375:;
						}
						EconomyOpRow economyOpRow = await EconomyOps.ReadByKeyForUpdateAsync(connection, tx, request.Key).ConfigureAwait(continueOnCapturedContext: false);
						if (economyOpRow != null)
						{
							tuple3 = (Committed: Committed(economyOpRow, request), OutcomeKnown: true);
						}
						else if (arrest <= 0 || demorgan > 0 || !string.Equals(arrestInfo, request.ArrestInfo, StringComparison.Ordinal))
						{
							tuple3 = (Committed: false, OutcomeKnown: true);
						}
						else
						{
							EconomyOpRow receipt = await EconomyOps.EnsureInTransaction(connection, tx, request.Key, "arrest", "pledge_pay", request.Payload, request.Uuid).ConfigureAwait(continueOnCapturedContext: false);
							if (receipt == null)
							{
								throw new InvalidOperationException("Pledge receipt unavailable");
							}
							string debitKey = request.Key + ":debit";
							bool flag = !(await EconomyLedger.EnqueueInTransaction(connection, tx, debitKey, "character", request.Uuid, -request.Amount, "arrestPledge", requireFunds: true, null, null, "cash", budget.Token).ConfigureAwait(continueOnCapturedContext: false));
							if (!flag)
							{
								flag = !(await EconomyLedger.TryApplyCharacterCreditByKeyInTx(connection, tx, debitKey).ConfigureAwait(continueOnCapturedContext: false));
							}
							if (flag)
							{
								tuple3 = (Committed: false, OutcomeKnown: true);
							}
							else
							{
								await using (MySqlCommand locked = new MySqlCommand("UPDATE characters SET arrest=0,arrestinfo=NULL,demorgan=0,demorganinfo=NULL WHERE uuid=@u", connection, tx))
								{
									locked.Parameters.AddWithValue("@u", request.Uuid);
									if (await locked.ExecuteNonQueryAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false) != 1)
									{
										throw new InvalidOperationException("Pledge custody update failed");
									}
								}
								if (!(await EconomyOps.MarkStatusInTransaction(connection, tx, receipt.Id, "pending", "completed").ConfigureAwait(continueOnCapturedContext: false)))
								{
									throw new InvalidOperationException("Pledge receipt completion failed");
								}
								await EconomyEffects.EnqueueInTransaction(connection, tx, receipt.Id, "arrest", request.ProjectionKey, request.Payload).ConfigureAwait(continueOnCapturedContext: false);
								budget.Token.ThrowIfCancellationRequested();
								commitAttempted = true;
								await tx.CommitAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
								tuple3 = (Committed: true, OutcomeKnown: true);
							}
						}
						goto end_IL_0295;
						IL_06aa:
						tuple3 = tuple2;
						end_IL_0295:;
					}
					catch (Exception ex)
					{
						Log.Write($"Pledge payment uuid={request.Uuid} operation={request.Id}: {ex.GetType().Name}: {ex.Message}");
						try
						{
							await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
						}
						catch
						{
						}
						tuple3 = (commitAttempted ? (await ResolveAsync(request, CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false)) : (Committed: false, OutcomeKnown: true));
					}
				}
				result = tuple3;
			}
			return result;
		}
	}

	public async Task<(bool Committed, bool OutcomeKnown)> ResolveAsync(ArrestPledgeRequest request, CancellationToken ct)
	{
		Validate(request);
		using CancellationTokenSource budget = SqlExecutionScope.CreateBudget(ct, 5000);
		using (SqlExecutionScope.Enter(budget.Token))
		{
			_ = 6;
			try
			{
				(bool Committed, bool OutcomeKnown) result;
				await using (MySqlConnection connection = new MySqlConnection(connectionString()))
				{
					await connection.OpenAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
					(bool Committed, bool OutcomeKnown) tuple2;
					await using (MySqlTransaction tx = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, budget.Token).ConfigureAwait(continueOnCapturedContext: false))
					{
						(bool Committed, bool OutcomeKnown) tuple;
						await using (MySqlCommand locked = new MySqlCommand("SELECT uuid FROM characters WHERE uuid=@u FOR UPDATE", connection, tx))
						{
							locked.Parameters.AddWithValue("@u", request.Uuid);
							if (await locked.ExecuteScalarAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false) == null)
							{
								tuple = (Committed: false, OutcomeKnown: true);
								goto IL_035c;
							}
						}
						tuple2 = (Committed: Committed(await EconomyOps.ReadByKeyForUpdateAsync(connection, tx, request.Key).ConfigureAwait(continueOnCapturedContext: false), request), OutcomeKnown: true);
						goto end_IL_01c8;
						IL_035c:
						tuple2 = tuple;
						end_IL_01c8:;
					}
					result = tuple2;
				}
				return result;
			}
			catch
			{
				return (Committed: false, OutcomeKnown: false);
			}
		}
	}
}
