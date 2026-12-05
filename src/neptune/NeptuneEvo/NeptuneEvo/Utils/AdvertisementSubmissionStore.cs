using System;
using System.Data;
using System.Threading;
using System.Threading.Tasks;
using Database;
using MySqlConnector;
using NeptuneEvo.Core;
using NeptuneEvo.Database;
using NeptuneEvo.MoneySystem;
using NeptuneEvo.Players.Phone.News.Models;
using Redage.SDK;

namespace NeptuneEvo.Utils;

public static class AdvertisementSubmissionStore
{
	private sealed class PendingReconciliation
	{
		public AdvertisementSubmission Submission;

		public Func<AdvertisementSubmissionStatus, Task> Completed;
	}

	private static readonly nLog Log = new nLog("Utils.AdvertisementSubmissionStore");

	private static readonly KeyedRetryBuffer<PendingReconciliation> Pending = new KeyedRetryBuffer<PendingReconciliation>(1024, 2);

	private static readonly SemaphoreSlim RecoverySlots = new SemaphoreSlim(1024, 1024);

	public static string Metrics => $"adReconcilePending={Pending.Count}";

	internal static bool TryReserveRecovery()
	{
		return RecoverySlots.Wait(0);
	}

	internal static void ReleaseRecovery()
	{
		RecoverySlots.Release();
	}

	public static bool RetryReconciliation(AdvertisementSubmission submission, Func<AdvertisementSubmissionStatus, Task> completed)
	{
		if (!Pending.TryAdd(submission.Advert.ID.ToString(), new PendingReconciliation
		{
			Submission = submission,
			Completed = completed
		}))
		{
			Log.Write($"reconcile admission rejected advert={submission.Advert.ID}", nLog.Type.Error);
			return false;
		}
		using (SqlExecutionScope.Enter(CancellationToken.None))
		{
			WorkerLifecycle.Start("AdvertisementSubmissionRecovery", async (CancellationToken ct) =>
			{
				while (!Admin.IsServerStoping && !ct.IsCancellationRequested)
				{
					int completedCount = 0;
					await Pending.DrainAsync(async (PendingReconciliation pending, CancellationToken token) =>
					{
						CancellationTokenSource budget = SqlExecutionScope.CreateBudget(token, 5000);
						try
						{
							using (SqlExecutionScope.Enter(budget.Token))
							{
								AdvertisementSubmissionStatus advertisementSubmissionStatus = await EconomyWriteCoordinator.RunAsync(new string[1] { EconomyWriteCoordinator.Bank(pending.Submission.BankId) }, () => ReconcileHeldAsync(pending.Submission, budget.Token), 5000, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
								if (advertisementSubmissionStatus == AdvertisementSubmissionStatus.Unknown)
								{
									return false;
								}
								await pending.Completed(advertisementSubmissionStatus).ConfigureAwait(continueOnCapturedContext: false);
								Interlocked.Increment(ref completedCount);
								return true;
							}
						}
						finally
						{
							if (budget != null)
							{
								((IDisposable)budget).Dispose();
							}
						}
					}, ct).ConfigureAwait(continueOnCapturedContext: false);
					if (completedCount > 0)
					{
						RecoverySlots.Release(completedCount);
					}
					await Task.Delay(1000, ct).ConfigureAwait(continueOnCapturedContext: false);
				}
			});
			return true;
		}
	}

	public static async Task<AdvertisementSubmissionStatus> SubmitAsync(AdvertisementSubmission submission, CancellationToken cancellationToken)
	{
		AdvertData advert = submission.Advert;
		int bankId = submission.BankId;
		int price = submission.Price;
		if (advert == null || bankId <= 0 || price <= 0)
		{
			return AdvertisementSubmissionStatus.Failed;
		}
		CancellationTokenSource budget = SqlExecutionScope.CreateBudget(cancellationToken);
		try
		{
			using (SqlExecutionScope.Enter(budget.Token))
			{
				try
				{
					return await EconomyWriteCoordinator.RunAsync(new string[1] { EconomyWriteCoordinator.Bank(bankId) }, async () =>
					{
						using (ServerBD db = ServerDb.OpenMain())
						{
							Bank.BankFlushOutcome bankFlushOutcome = await Bank.SaveHeldAsync(db, bankId).ConfigureAwait(continueOnCapturedContext: false);
							if (bankFlushOutcome != Bank.BankFlushOutcome.Applied && bankFlushOutcome != Bank.BankFlushOutcome.NotLoaded)
							{
								return AdvertisementSubmissionStatus.Failed;
							}
						}
						(AdvertisementSubmissionStatus, long?) tuple = await SubmitSqlAsync(MySQL.GetMainConnectionString(), submission, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
						try
						{
							if (tuple.Item2.HasValue)
							{
								Bank.SyncBalanceFromSqlHeld(bankId, tuple.Item2.Value);
							}
							else if (tuple.Item1 == AdvertisementSubmissionStatus.Unknown)
							{
								Bank.InvalidateSqlBalanceHeld(bankId);
							}
						}
						catch (Exception arg2)
						{
							Log.Write($"submit projection bank={bankId} advert={advert.ID}: {arg2}");
							Bank.InvalidateSqlBalanceHeld(bankId);
						}
						return tuple.Item1;
					}, 5000, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch (Exception arg)
				{
					Log.Write($"submit bank={bankId}: {arg}");
					return AdvertisementSubmissionStatus.Failed;
				}
			}
		}
		finally
		{
			if (budget != null)
			{
				((IDisposable)budget).Dispose();
			}
		}
	}

	public static async Task<(AdvertisementSubmissionStatus Status, long? BalanceAfter)> SubmitSqlAsync(string connectionString, AdvertisementSubmission submission, CancellationToken cancellationToken)
	{
		if (submission?.Advert == null || submission.BankId <= 0 || submission.Price <= 0 || submission.Advert.ID < 0)
		{
			return (Status: AdvertisementSubmissionStatus.Failed, BalanceAfter: null);
		}
		if (submission.Advert.ID > 0)
		{
			return await ReconcileSqlAsync(connectionString, submission, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
		}
		using CancellationTokenSource budget = SqlExecutionScope.CreateBudget(cancellationToken);
		using (SqlExecutionScope.Enter(budget.Token))
		{
			AdvertData advert = submission.Advert;
			bool commitStarted = false;
			bool committed = false;
			long balanceAfter = 0L;
			try
			{
				(AdvertisementSubmissionStatus InsufficientFunds, long?) result;
				await using (MySqlConnection connection = new MySqlConnection(connectionString))
				{
					await connection.OpenAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
					(AdvertisementSubmissionStatus InsufficientFunds, long?) tuple;
					await using (MySqlTransaction transaction = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, budget.Token).ConfigureAwait(continueOnCapturedContext: false))
					{
						await SqlTransactionTables.RequireInnoDbAsync(connection, transaction, budget.Token, "advertised", "money").ConfigureAwait(continueOnCapturedContext: false);
						BankMoneyOutcome bankMoneyOutcome = await BankTransferStore.DebitInTx(connection, transaction, submission.BankId, submission.Price).ConfigureAwait(continueOnCapturedContext: false);
						(AdvertisementSubmissionStatus AlreadyQueued, long?) tuple2;
						if (!bankMoneyOutcome.Ok)
						{
							tuple = (InsufficientFunds: AdvertisementSubmissionStatus.InsufficientFunds, null);
						}
						else
						{
							balanceAfter = bankMoneyOutcome.BalanceAfter;
							await using (MySqlCommand duplicate = new MySqlCommand("SELECT EXISTS(SELECT 1 FROM `advertised` WHERE `Author`=@author AND `Status`=0)", connection, transaction))
							{
								duplicate.Parameters.AddWithValue("@author", advert.Author);
								if (Convert.ToInt32(await duplicate.ExecuteScalarAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false)) != 0)
								{
									tuple2 = (AlreadyQueued: AdvertisementSubmissionStatus.AlreadyQueued, null);
									goto IL_05f2;
								}
							}
							await using (MySqlCommand insert = new MySqlCommand("INSERT INTO `advertised` (`Author`,`AuthorSIM`,`AD`,`Link`,`Editor`,`EditedAD`,`Opened`,`Closed`,`Status`,`Type`,`IsPremium`) VALUES (@author,@sim,@text,@link,'','',@opened,@closed,0,@type,@premium)", connection, transaction))
							{
								insert.Parameters.AddWithValue("@author", advert.Author);
								insert.Parameters.AddWithValue("@sim", advert.AuthorSIM);
								insert.Parameters.AddWithValue("@text", advert.AD);
								insert.Parameters.AddWithValue("@link", advert.Link);
								insert.Parameters.AddWithValue("@opened", advert.Opened);
								insert.Parameters.AddWithValue("@closed", advert.Closed);
								insert.Parameters.AddWithValue("@type", advert.Type);
								insert.Parameters.AddWithValue("@premium", advert.IsPremium);
								await insert.ExecuteNonQueryAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
								advert.ID = checked((int)insert.LastInsertedId);
								budget.Token.ThrowIfCancellationRequested();
								commitStarted = true;
								await transaction.CommitAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
								committed = true;
								tuple2 = (AlreadyQueued: AdvertisementSubmissionStatus.Committed, balanceAfter);
							}
							tuple = tuple2;
						}
						goto end_IL_0306;
						IL_05f2:
						tuple = tuple2;
						end_IL_0306:;
					}
					result = tuple;
				}
				return result;
			}
			catch (Exception ex)
			{
				Log.Write($"submit bank={submission.BankId} advert={advert.ID} commitStarted={commitStarted} committed={committed}: {ex}");
				if (committed)
				{
					return (Status: AdvertisementSubmissionStatus.Committed, BalanceAfter: balanceAfter);
				}
				if (!commitStarted)
				{
					return (Status: AdvertisementSubmissionStatus.Failed, BalanceAfter: null);
				}
				using CancellationTokenSource recovery = new CancellationTokenSource(5000);
				return await ReconcileSqlAsync(connectionString, submission, recovery.Token).ConfigureAwait(continueOnCapturedContext: false);
			}
		}
	}

	private static async Task<AdvertisementSubmissionStatus> ReconcileHeldAsync(AdvertisementSubmission submission, CancellationToken cancellationToken)
	{
		int bankId = submission.BankId;
		EconomyWriteCoordinator.AssertHeld(EconomyWriteCoordinator.Bank(bankId));
		(AdvertisementSubmissionStatus, long?) tuple = await ReconcileSqlAsync(MySQL.GetMainConnectionString(), submission, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
		try
		{
			if (tuple.Item2.HasValue)
			{
				Bank.SyncBalanceFromSqlHeld(bankId, tuple.Item2.Value);
			}
			else
			{
				Bank.InvalidateSqlBalanceHeld(bankId);
			}
			return tuple.Item1;
		}
		catch (Exception arg)
		{
			Log.Write($"reconcile projection bank={bankId} advert={submission.Advert.ID}: {arg}");
			Bank.InvalidateSqlBalanceHeld(bankId);
			return AdvertisementSubmissionStatus.Unknown;
		}
	}

	public static async Task<(AdvertisementSubmissionStatus Status, long? BalanceAfter)> ReconcileSqlAsync(string connectionString, AdvertisementSubmission submission, CancellationToken cancellationToken)
	{
		if (submission?.Advert == null || submission.BankId <= 0 || submission.Advert.ID <= 0)
		{
			return (Status: AdvertisementSubmissionStatus.Failed, BalanceAfter: null);
		}
		try
		{
			using (SqlExecutionScope.Enter(cancellationToken))
			{
				using CancellationTokenSource budget = SqlExecutionScope.CreateBudget(cancellationToken, 5000);
				using (SqlExecutionScope.Enter(budget.Token))
				{
					(AdvertisementSubmissionStatus Failed, long?) result;
					await using (MySqlConnection connection = new MySqlConnection(connectionString))
					{
						await connection.OpenAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
						(AdvertisementSubmissionStatus Failed, long?) tuple4;
						await using (MySqlTransaction transaction = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, budget.Token).ConfigureAwait(continueOnCapturedContext: false))
						{
							(AdvertisementSubmissionStatus Failed, long?) tuple3;
							await using (MySqlCommand read = new MySqlCommand("SELECT `balance` FROM `money` WHERE `id`=@bank FOR UPDATE", connection, transaction))
							{
								read.Parameters.AddWithValue("@bank", submission.BankId);
								object balance = await read.ExecuteScalarAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
								if (balance == null || balance == DBNull.Value)
								{
									throw new InvalidOperationException("Advertisement bank account was not found");
								}
								(AdvertisementSubmissionStatus Failed, long?) tuple2;
								await using (MySqlCommand exists = new MySqlCommand("SELECT `Status`,`Author`,`AuthorSIM`,`AD`,`Link`,`Type`,`IsPremium` FROM `advertised` WHERE `ID`=@advert", connection, transaction))
								{
									exists.Parameters.AddWithValue("@advert", submission.Advert.ID);
									(AdvertisementSubmissionStatus Failed, long?) tuple;
									await using (MySqlDataReader rows = await exists.ExecuteReaderAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false))
									{
										if (!(await rows.ReadAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false)))
										{
											tuple = (Failed: AdvertisementSubmissionStatus.Failed, Convert.ToInt64(balance));
										}
										else
										{
											AdvertData advert = submission.Advert;
											if ((rows.IsDBNull(1) ? null : rows.GetString(1)) != advert.Author || rows.GetInt32(2) != advert.AuthorSIM || (rows.IsDBNull(3) ? null : rows.GetString(3)) != advert.AD || (rows.IsDBNull(4) ? null : rows.GetString(4)) != advert.Link || rows.GetInt32(5) != advert.Type || rows.GetBoolean(6) != advert.IsPremium)
											{
												throw new InvalidOperationException("Advertisement confirmation identity does not match the submitted record");
											}
											if (rows.GetBoolean(0))
											{
												submission.ProjectionDone = true;
											}
											tuple = (Failed: AdvertisementSubmissionStatus.Committed, Convert.ToInt64(balance));
										}
									}
									tuple2 = tuple;
								}
								tuple3 = tuple2;
							}
							tuple4 = tuple3;
						}
						result = tuple4;
					}
					return result;
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"reconcile bank={submission.BankId} advert={submission.Advert.ID}: {arg}");
			return (Status: AdvertisementSubmissionStatus.Unknown, BalanceAfter: null);
		}
	}
}
