using System;
using System.Collections.Generic;
using System.Data;
using System.Threading;
using System.Threading.Tasks;
using MySqlConnector;
using NeptuneEvo.Utils;
using Redage.SDK;
using Redage.SDK.Models;

namespace NeptuneEvo.Core;

public static class EconomyDomainTransaction
{
	public static async Task<string?> PrepareAsync(string operationKey, string domain, string operationType, int actorUuid, string? payloadJson, TimeSpan tokenTtl)
	{
		if (string.IsNullOrWhiteSpace(operationKey))
		{
			throw new ArgumentException("operationKey required", "operationKey");
		}
		if (string.IsNullOrWhiteSpace(domain))
		{
			throw new ArgumentException("domain required", "domain");
		}
		if (string.IsNullOrWhiteSpace(operationType))
		{
			throw new ArgumentException("operationType required", "operationType");
		}
		if (actorUuid <= 0)
		{
			throw new ArgumentException("actorUuid required", "actorUuid");
		}
		if (tokenTtl <= TimeSpan.Zero)
		{
			throw new ArgumentOutOfRangeException("tokenTtl");
		}
		string rawToken = Guid.NewGuid().ToString("N");
		string tokenHash = EconomyOps.HashPayload(rawToken);
		DateTime expiresAt = ServerTime.NowMsk.Add(tokenTtl);
		MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
		string result;
		await using (MySqlConnection connection = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase)))
		{
			await connection.OpenAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			string text;
			await using (MySqlTransaction tx = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
			{
				try
				{
					if (await EconomyOps.EnsureInTransaction(connection, tx, operationKey, domain, operationType, payloadJson).ConfigureAwait(continueOnCapturedContext: false) == null)
					{
						await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
						text = null;
					}
					else
					{
						EconomyOpRow economyOpRow = await EconomyOps.ReadByKeyForUpdateAsync(connection, tx, operationKey).ConfigureAwait(continueOnCapturedContext: false);
						if (economyOpRow == null)
						{
							await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
							text = null;
						}
						else if (EconomyOps.IsTerminalSuccess(economyOpRow.Status))
						{
							await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
							text = null;
						}
						else if (string.Equals(economyOpRow.Status, "failed", StringComparison.Ordinal) || string.Equals(economyOpRow.Status, "dead", StringComparison.Ordinal) || string.Equals(economyOpRow.Status, "cancelled", StringComparison.Ordinal))
						{
							await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
							text = null;
						}
						else
						{
							await EconomyOps.BindActionTokenInTx(connection, tx, economyOpRow.Id, actorUuid, tokenHash, expiresAt).ConfigureAwait(continueOnCapturedContext: false);
							await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
							text = rawToken;
						}
					}
				}
				catch
				{
					try
					{
						await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
					}
					catch
					{
					}
					throw;
				}
			}
			result = text;
		}
		return result;
	}

	public static async Task<bool> CancelAsync(string operationKey, int actorUuid, string? reason = null)
	{
		if (string.IsNullOrWhiteSpace(operationKey))
		{
			throw new ArgumentException("operationKey required", "operationKey");
		}
		if (actorUuid <= 0)
		{
			throw new ArgumentException("actorUuid required", "actorUuid");
		}
		MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
		bool result;
		await using (MySqlConnection connection = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase)))
		{
			await connection.OpenAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			bool flag;
			await using (MySqlTransaction tx = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
			{
				try
				{
					EconomyOpRow economyOpRow = await EconomyOps.ReadByKeyForUpdateAsync(connection, tx, operationKey).ConfigureAwait(continueOnCapturedContext: false);
					if (economyOpRow == null)
					{
						await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
						flag = false;
					}
					else if (EconomyOps.IsTerminalSuccess(economyOpRow.Status) || string.Equals(economyOpRow.Status, "cancelled", StringComparison.Ordinal) || string.Equals(economyOpRow.Status, "failed", StringComparison.Ordinal) || string.Equals(economyOpRow.Status, "dead", StringComparison.Ordinal) || economyOpRow.TokenConsumedAt.HasValue)
					{
						await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
						flag = false;
					}
					else if (economyOpRow.ActorUuid != actorUuid)
					{
						await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
						flag = false;
					}
					else if (!(await EconomyOps.MarkCancelledInTx(connection, tx, economyOpRow.Id, actorUuid, reason).ConfigureAwait(continueOnCapturedContext: false)))
					{
						await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
						flag = false;
					}
					else
					{
						await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
						flag = true;
					}
				}
				catch
				{
					try
					{
						await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
					}
					catch
					{
					}
					throw;
				}
			}
			result = flag;
		}
		return result;
	}

	public static async Task<int> ExpireStalePendingAsync(int limit = 100)
	{
		if (limit <= 0)
		{
			limit = 100;
		}
		MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
		int result;
		await using (MySqlConnection connection = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase)))
		{
			await connection.OpenAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			int num;
			await using (MySqlTransaction tx = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
			{
				try
				{
					int affected = await EconomyOps.ExpireStalePendingInTx(connection, tx, ServerTime.NowMsk, limit).ConfigureAwait(continueOnCapturedContext: false);
					await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
					num = affected;
				}
				catch
				{
					try
					{
						await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
					}
					catch
					{
					}
					throw;
				}
			}
			result = num;
		}
		return result;
	}

	public static async Task<EconomyDomainConfirmResult> ConfirmAsync(string operationKey, string rawToken, IEnumerable<string> gates, Func<MySqlConnection, MySqlTransaction, Task<string?>> work, string? outboxEffectScope = null, string? outboxEffectKey = null, string? outboxActionKey = null, string? outboxPayloadJson = null, int actorUuid = 0)
	{
		if (string.IsNullOrWhiteSpace(operationKey))
		{
			throw new ArgumentException("operationKey required", "operationKey");
		}
		if (string.IsNullOrWhiteSpace(rawToken))
		{
			throw new ArgumentException("rawToken required", "rawToken");
		}
		if (work == null)
		{
			throw new ArgumentNullException("work");
		}
		string tokenHash = EconomyOps.HashPayload(rawToken);
		string eagerEffectKey = null;
		EconomyDomainConfirmResult result = await EconomyWriteCoordinator.RunAsync(gates, async () =>
		{
			MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
			EconomyDomainConfirmResult result2;
			await using (MySqlConnection connection = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase)))
			{
				await connection.OpenAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
				EconomyDomainConfirmResult economyDomainConfirmResult;
				await using (MySqlTransaction tx = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
				{
					try
					{
						EconomyOpRow row = await EconomyOps.ReadByKeyForUpdateAsync(connection, tx, operationKey).ConfigureAwait(continueOnCapturedContext: false);
						if (row == null)
						{
							await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
							economyDomainConfirmResult = Fail("missing_operation");
						}
						else if (EconomyOps.IsTerminalSuccess(row.Status))
						{
							if (row.TokenConsumedAt.HasValue && !string.IsNullOrEmpty(row.ActionTokenHash) && !string.Equals(row.ActionTokenHash, tokenHash, StringComparison.Ordinal))
							{
								await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
								economyDomainConfirmResult = Fail("token_mismatch");
							}
							else if (actorUuid > 0 && row.ActorUuid != actorUuid)
							{
								await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
								economyDomainConfirmResult = Fail("actor_mismatch");
							}
							else
							{
								await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
								economyDomainConfirmResult = new EconomyDomainConfirmResult
								{
									Ok = true,
									Replayed = true,
									OperationId = row.Id,
									ResultJson = row.ResultJson
								};
							}
						}
						else if (string.Equals(row.Status, "cancelled", StringComparison.Ordinal) || string.Equals(row.Status, "failed", StringComparison.Ordinal) || string.Equals(row.Status, "dead", StringComparison.Ordinal))
						{
							await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
							economyDomainConfirmResult = Fail(row.Status);
						}
						else if (row.ActorUuid <= 0)
						{
							await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
							economyDomainConfirmResult = Fail("actor_missing");
						}
						else if (actorUuid > 0 && row.ActorUuid != actorUuid)
						{
							await EconomyOps.IncrementConfirmAttemptsInTx(connection, tx, row.Id).ConfigureAwait(continueOnCapturedContext: false);
							await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
							economyDomainConfirmResult = Fail("actor_mismatch");
						}
						else if (string.IsNullOrEmpty(row.ActionTokenHash) || !string.Equals(row.ActionTokenHash, tokenHash, StringComparison.Ordinal))
						{
							await EconomyOps.IncrementConfirmAttemptsInTx(connection, tx, row.Id).ConfigureAwait(continueOnCapturedContext: false);
							await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
							economyDomainConfirmResult = Fail("token_mismatch");
						}
						else if (row.TokenConsumedAt.HasValue)
						{
							await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
							economyDomainConfirmResult = new EconomyDomainConfirmResult
							{
								Ok = true,
								Replayed = true,
								OperationId = row.Id,
								ResultJson = row.ResultJson
							};
						}
						else
						{
							DateTime nowMsk = ServerTime.NowMsk;
							if (!row.TokenExpiresAt.HasValue || row.TokenExpiresAt.Value < nowMsk)
							{
								await EconomyOps.MarkExpiredInTx(connection, tx, row.Id).ConfigureAwait(continueOnCapturedContext: false);
								await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
								economyDomainConfirmResult = Fail("token_expired");
							}
							else
							{
								string b = EconomyOps.HashPayload(row.PayloadJson);
								if (!string.Equals(row.PayloadHash, b, StringComparison.Ordinal))
								{
									EconomyIntegrityDiagnostics.AlertImpossible("economy_domain_payload_hash_drift", $"op={row.Id}");
									await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
									economyDomainConfirmResult = Fail("payload_mismatch");
								}
								else
								{
									string resultJson;
									try
									{
										resultJson = await work(connection, tx).ConfigureAwait(continueOnCapturedContext: false);
									}
									catch (Exception ex)
									{
										await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
										economyDomainConfirmResult = Fail("work:" + ex.GetType().Name);
										goto end_IL_0228;
									}
									await EconomyOps.MarkCommittedInTx(connection, tx, row.Id, resultJson).ConfigureAwait(continueOnCapturedContext: false);
									if (!string.IsNullOrWhiteSpace(outboxActionKey) && !string.IsNullOrWhiteSpace(outboxEffectScope) && !string.IsNullOrWhiteSpace(outboxEffectKey))
									{
										await EconomyEffects.EnqueueInTransaction(connection, tx, outboxEffectScope, outboxEffectKey, outboxActionKey, outboxPayloadJson ?? resultJson).ConfigureAwait(continueOnCapturedContext: false);
										eagerEffectKey = outboxEffectKey;
									}
									await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
									economyDomainConfirmResult = new EconomyDomainConfirmResult
									{
										Ok = true,
										Replayed = false,
										OperationId = row.Id,
										ResultJson = resultJson
									};
								}
							}
						}
						end_IL_0228:;
					}
					catch
					{
						try
						{
							await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
						}
						catch
						{
						}
						throw;
					}
				}
				result2 = economyDomainConfirmResult;
			}
			return result2;
		}).ConfigureAwait(continueOnCapturedContext: false);
		if (result.Ok && !result.Replayed && !string.IsNullOrWhiteSpace(eagerEffectKey))
		{
			await DispatchCommittedOutboxEager(eagerEffectKey).ConfigureAwait(continueOnCapturedContext: false);
		}
		return result;
	}

	public static Task DispatchCommittedOutboxEager(string effectKey)
	{
		return EconomyEffects.DispatchCommittedByEffectKeyAsync(effectKey);
	}

	private static EconomyDomainConfirmResult Fail(string error)
	{
		return new EconomyDomainConfirmResult
		{
			Ok = false,
			Error = error
		};
	}
}
