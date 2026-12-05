using System;
using System.Data;
using System.Threading.Tasks;
using MySqlConnector;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Database.Models;
using NeptuneEvo.Handles;
using Redage.SDK;
using Redage.SDK.Models;

namespace NeptuneEvo.Core;

public static class PeerTransferStore
{
	private static readonly nLog Log = new nLog("Core.PeerTransferStore");

	public static async Task<bool> TryPeerCashTransferAsync(ExtPlayer from, ExtPlayer to, long amount, string domain = "transfer", string actionType = "cash", string? receiptKey = null)
	{
		try
		{
			if (from == null || to == null || amount <= 0)
			{
				return false;
			}
			CharacterData characterData = from.GetCharacterData();
			CharacterData characterData2 = to.GetCharacterData();
			if (characterData == null || characterData2 == null)
			{
				return false;
			}
			int fromUuid = characterData.UUID;
			int toUuid = characterData2.UUID;
			if (fromUuid <= 0 || toUuid <= 0 || fromUuid == toUuid)
			{
				return false;
			}
			return await EconomyWriteCoordinator.RunAsync(new string[2]
			{
				EconomyWriteCoordinator.Character(Math.Min(fromUuid, toUuid)),
				EconomyWriteCoordinator.Character(Math.Max(fromUuid, toUuid))
			}, async () =>
			{
				if (!string.IsNullOrWhiteSpace(receiptKey))
				{
					EconomyOpRow economyOpRow = await EconomyOps.FindByKeyAsync(receiptKey).ConfigureAwait(continueOnCapturedContext: false);
					if (economyOpRow != null && EconomyOps.IsTerminalSuccess(economyOpRow.Status))
					{
						using (MySqlCommand read = new MySqlCommand("SELECT `uuid`,`money` FROM `characters` WHERE `uuid` IN (@a,@b)"))
						{
							read.Parameters.AddWithValue("@a", fromUuid);
							read.Parameters.AddWithValue("@b", toUuid);
							using DataTable dataTable = await MySQL.QueryReadAsync(read).ConfigureAwait(continueOnCapturedContext: false);
							if (dataTable != null)
							{
								foreach (object row in dataTable.Rows)
								{
									if (row is DataRow dataRow)
									{
										object obj = dataRow["uuid"];
										object obj2 = dataRow["money"];
										bool flag = ((obj == null || obj is DBNull) ? true : false);
										bool flag2 = flag;
										if (!flag2)
										{
											bool flag3 = ((obj2 == null || obj2 is DBNull) ? true : false);
											flag2 = flag3;
										}
										if (!flag2)
										{
											EconomyRamProjection.SyncMoneyFromSqlHeld(Convert.ToInt32(obj), Convert.ToInt64(obj2));
										}
									}
								}
							}
							return true;
						}
					}
				}
				await Money.FlushMoneyHeldAsync(fromUuid).ConfigureAwait(continueOnCapturedContext: false);
				await Money.FlushMoneyHeldAsync(toUuid).ConfigureAwait(continueOnCapturedContext: false);
				MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
				bool result;
				await using (MySqlConnection connection = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase)))
				{
					await connection.OpenAsync().ConfigureAwait(continueOnCapturedContext: false);
					bool flag4;
					await using (MySqlTransaction tx = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted).ConfigureAwait(continueOnCapturedContext: false))
					{
						try
						{
							PeerCashTransferOutcome outcome = await PeerCashTransferInTx(connection, tx, fromUuid, toUuid, amount, receiptKey, domain, actionType).ConfigureAwait(continueOnCapturedContext: false);
							if (!outcome.Ok)
							{
								await tx.RollbackAsync().ConfigureAwait(continueOnCapturedContext: false);
								flag4 = false;
							}
							else
							{
								await tx.CommitAsync().ConfigureAwait(continueOnCapturedContext: false);
								EconomyRamProjection.SyncMoneyFromSqlHeld(fromUuid, outcome.FromBalanceAfter);
								EconomyRamProjection.SyncMoneyFromSqlHeld(toUuid, outcome.ToBalanceAfter);
								flag4 = true;
							}
						}
						catch
						{
							try
							{
								await tx.RollbackAsync().ConfigureAwait(continueOnCapturedContext: false);
							}
							catch
							{
							}
							throw;
						}
					}
					result = flag4;
				}
				return result;
			}).ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (Exception arg)
		{
			Log.Write($"TryPeerCashTransferAsync Exception: {arg}");
			return false;
		}
	}

	public static async Task<PeerCashTransferOutcome> PeerCashTransferInTx(MySqlConnection connection, MySqlTransaction tx, int fromUuid, int toUuid, long amount, string? receiptKey = null, string domain = "transfer", string actionType = "cash", ulong? operationId = null, string? payloadJson = null)
	{
		if (connection == null)
		{
			throw new ArgumentNullException("connection");
		}
		if (tx == null)
		{
			throw new ArgumentNullException("tx");
		}
		if (fromUuid <= 0 || toUuid <= 0 || fromUuid == toUuid || amount <= 0)
		{
			return PeerCashTransferOutcome.Fail(0L, 0L);
		}
		int num = Math.Min(fromUuid, toUuid);
		int second = Math.Max(fromUuid, toUuid);
		EconomyWriteCoordinator.AssertHeld(EconomyWriteCoordinator.Character(num), EconomyWriteCoordinator.Character(second));
		if (!(await EconomyMoneyDebit.TryDebitInTx(connection, tx, "character", num, 0L, requireFunds: false).ConfigureAwait(continueOnCapturedContext: false)).Ok)
		{
			return PeerCashTransferOutcome.Fail(0L, 0L);
		}
		if (!(await EconomyMoneyDebit.TryDebitInTx(connection, tx, "character", second, 0L, requireFunds: false).ConfigureAwait(continueOnCapturedContext: false)).Ok)
		{
			return PeerCashTransferOutcome.Fail(0L, 0L);
		}
		EconomyOpRow receipt = null;
		if (!string.IsNullOrWhiteSpace(receiptKey))
		{
			receipt = await EconomyOps.EnsureInTransaction(connection, tx, receiptKey, domain, actionType, payloadJson ?? ReceiptPayload(fromUuid, toUuid, amount), fromUuid, toUuid, operationId.HasValue ? new long?((long)operationId.Value) : ((long?)null), "reserved", string.Equals(domain, "trade", StringComparison.Ordinal) ? null : "receipt").ConfigureAwait(continueOnCapturedContext: false);
			if (receipt == null)
			{
				return PeerCashTransferOutcome.Fail(0L, 0L);
			}
			if (EconomyOps.IsTerminalSuccess(receipt.Status))
			{
				await ReleaseTradeReceiptLockInTx(connection, tx, domain, receipt.Id).ConfigureAwait(continueOnCapturedContext: false);
				EconomyMoneyDebitOutcome fromBal = await EconomyMoneyDebit.TryDebitInTx(connection, tx, "character", fromUuid, 0L, requireFunds: false).ConfigureAwait(continueOnCapturedContext: false);
				EconomyMoneyDebitOutcome economyMoneyDebitOutcome = await EconomyMoneyDebit.TryDebitInTx(connection, tx, "character", toUuid, 0L, requireFunds: false).ConfigureAwait(continueOnCapturedContext: false);
				return PeerCashTransferOutcome.Success(fromBal.BalanceAfter, economyMoneyDebitOutcome.BalanceAfter);
			}
			if (!string.Equals(receipt.Status, "reserved", StringComparison.Ordinal))
			{
				return PeerCashTransferOutcome.Fail(0L, 0L);
			}
		}
		EconomyMoneyDebitOutcome debit = await EconomyMoneyDebit.TryDebitInTx(connection, tx, "character", fromUuid, amount).ConfigureAwait(continueOnCapturedContext: false);
		if (!debit.Ok)
		{
			return PeerCashTransferOutcome.Fail(debit.BalanceAfter, 0L);
		}
		EconomyMoneyDebitOutcome credit = await EconomyMoneyDebit.TryCreditInTx(connection, tx, "character", toUuid, amount).ConfigureAwait(continueOnCapturedContext: false);
		if (!credit.Ok)
		{
			return PeerCashTransferOutcome.Fail(debit.BalanceAfter, credit.BalanceAfter);
		}
		bool flag = receipt != null;
		if (flag)
		{
			flag = !(await EconomyOps.MarkStatusInTransaction(connection, tx, receipt.Id, "reserved", "completed").ConfigureAwait(continueOnCapturedContext: false));
		}
		if (flag)
		{
			return PeerCashTransferOutcome.Fail(debit.BalanceAfter, credit.BalanceAfter);
		}
		if (receipt != null)
		{
			await ReleaseTradeReceiptLockInTx(connection, tx, domain, receipt.Id).ConfigureAwait(continueOnCapturedContext: false);
		}
		return PeerCashTransferOutcome.Success(debit.BalanceAfter, credit.BalanceAfter);
	}

	private static async Task ReleaseTradeReceiptLockInTx(MySqlConnection connection, MySqlTransaction tx, string domain, ulong receiptId)
	{
		if (!string.Equals(domain, "trade", StringComparison.Ordinal) || receiptId == 0L)
		{
			return;
		}
		await using MySqlCommand clear = new MySqlCommand("UPDATE `economy_ops` SET `active_key`=NULL WHERE `id`=@id AND `domain`='trade' AND `active_key` IS NOT NULL", connection, tx);
		clear.Parameters.AddWithValue("@id", receiptId);
		await clear.ExecuteNonQueryAsync().ConfigureAwait(continueOnCapturedContext: false);
	}

	public static string ReceiptPayload(int fromUuid, int toUuid, long amount)
	{
		return $"{{\"from\":{fromUuid},\"to\":{toUuid},\"amount\":{amount}}}";
	}
}
