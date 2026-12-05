using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MySqlConnector;
using NeptuneEvo.Character.Change;
using NeptuneEvo.Core;
using NeptuneEvo.Utils;
using Redage.SDK;

namespace NeptuneEvo.Quests;

public sealed class WeddingStore
{
	private static readonly nLog Log = new nLog("Quests.WeddingStore");

	private readonly Func<string> connectionString;

	public WeddingStore(Func<string> connectionString)
	{
		this.connectionString = connectionString;
	}

	private static void Validate(WeddingRequest request)
	{
		if (request == null || !Guid.TryParseExact(request.Id, "N", out var _) || request.ActorUuid <= 0 || request.PeerUuid <= 0 || request.ActorUuid == request.PeerUuid || string.IsNullOrEmpty(request.ActorName) || request.PeerName == null || request.ActorName.Length > 49 || request.PeerName.Length > 49 || request.ActorName.Split('_').Length != 2 || (request.PeerName.Length > 0 && request.PeerName.Split('_').Length != 2) || (request.PeerName.Length == 0 && (request.Action != "divorce" || request.Price != Wedding.DivorcioOnePrice || request.PeerWeddingUuid != 0)) || request.TypeSurname < 0 || request.TypeSurname > 2 || request.ActorWeddingUuid < 0 || request.PeerWeddingUuid < 0 || (request.Action != "marry" && request.Action != "divorce") || (request.Action == "marry" && (request.Price != Wedding.WeddingPrice || request.ActorWeddingUuid != 0 || request.PeerWeddingUuid != 0)) || (request.Action == "divorce" && ((request.Price != Wedding.DivorcioPrice && request.Price != Wedding.DivorcioOnePrice) || request.ActorWeddingUuid != request.PeerUuid)))
		{
			throw new ArgumentException("Invalid wedding request");
		}
	}

	private static bool Committed(EconomyOpRow? receipt, WeddingRequest request)
	{
		if (receipt == null)
		{
			return false;
		}
		if (receipt.ActorUuid != request.ActorUuid || receipt.Domain != "wedding" || receipt.OpType != request.Action || receipt.PayloadHash != EconomyOps.HashPayload(request.Payload))
		{
			throw new InvalidOperationException("Wedding receipt mismatch");
		}
		return EconomyOps.IsTerminalSuccess(receipt.Status);
	}

	public async Task<(bool Committed, bool OutcomeKnown)> BeginAsync(WeddingRequest request, CancellationToken ct, Func<CancellationToken, Task<bool>>? sourceGuard = null)
	{
		try
		{
			Validate(request);
		}
		catch (ArgumentException)
		{
			return (Committed: false, OutcomeKnown: true);
		}
		EconomyWriteCoordinator.AssertHeld(EconomyWriteCoordinator.Character(request.ActorUuid), EconomyWriteCoordinator.Character(request.PeerUuid));
		using CancellationTokenSource budget = SqlExecutionScope.CreateBudget(ct);
		ct = budget.Token;
		using (SqlExecutionScope.Enter(ct))
		{
			bool commitStarted = false;
			(bool Committed, bool OutcomeKnown) result;
			await using (MySqlConnection connection = new MySqlConnection(connectionString()))
			{
				try
				{
					bool flag = sourceGuard != null;
					if (flag)
					{
						flag = !(await sourceGuard(ct).ConfigureAwait(continueOnCapturedContext: false));
					}
					if (flag)
					{
						result = (Committed: false, OutcomeKnown: true);
					}
					else
					{
						string actorName = request.ActorName;
						string peerName = request.PeerName;
						int renameUuid = 0;
						string oldName = "";
						string newName = "";
						if (request.Action == "marry")
						{
							if (request.TypeSurname == 0)
							{
								peerName = request.PeerName.Split('_')[0] + "_" + request.ActorName.Split('_')[1];
							}
							if (request.TypeSurname == 1)
							{
								actorName = request.ActorName.Split('_')[0] + "_" + request.PeerName.Split('_')[1];
							}
							if (!string.Equals(actorName, request.ActorName, StringComparison.OrdinalIgnoreCase))
							{
								renameUuid = request.ActorUuid;
								oldName = request.ActorName;
								newName = actorName;
							}
							else if (!string.Equals(peerName, request.PeerName, StringComparison.OrdinalIgnoreCase))
							{
								renameUuid = request.PeerUuid;
								oldName = request.PeerName;
								newName = peerName;
							}
							else
							{
								actorName = request.ActorName;
								peerName = request.PeerName;
							}
						}
						await connection.OpenAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
						StorefrontPurchaseStore.UniqueLease uniqueLease = ((renameUuid != 0) ? (await StorefrontPurchaseStore.UniqueLease.AcquireNameAsync(connection, newName, ct).ConfigureAwait(continueOnCapturedContext: false)) : null);
						(bool Committed, bool OutcomeKnown) tuple;
						await using (StorefrontPurchaseStore.UniqueLease lease = uniqueLease)
						{
							if (renameUuid != 0 && lease == null)
							{
								tuple = (Committed: false, OutcomeKnown: true);
							}
							else
							{
								(bool Committed, bool OutcomeKnown) tuple2;
								await using (MySqlTransaction tx = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct).ConfigureAwait(continueOnCapturedContext: false))
								{
									try
									{
										await SqlTransactionTables.RequireInnoDbAsync(connection, tx, ct, "characters", "economy_ops", "economy_ledger", "economy_effects").ConfigureAwait(continueOnCapturedContext: false);
										IReadOnlyList<WeddingCharacterState> current = await ReadAsync(connection, tx, request.ActorUuid, request.PeerUuid, lockRows: true, ct).ConfigureAwait(continueOnCapturedContext: false);
										EconomyOpRow economyOpRow = await EconomyOps.ReadByKeyForUpdateAsync(connection, tx, request.Key).ConfigureAwait(continueOnCapturedContext: false);
										if (economyOpRow != null)
										{
											tuple2 = (Committed: Committed(economyOpRow, request), OutcomeKnown: true);
										}
										else
										{
											WeddingCharacterState weddingCharacterState = current.SingleOrDefault((WeddingCharacterState row) => row.Uuid == request.ActorUuid);
											WeddingCharacterState peer = current.SingleOrDefault((WeddingCharacterState row) => row.Uuid == request.PeerUuid);
											if (weddingCharacterState == null || weddingCharacterState.Name != request.ActorName || weddingCharacterState.WeddingUuid != request.ActorWeddingUuid || ((peer != null) ? (peer.Name != request.PeerName || peer.WeddingUuid != request.PeerWeddingUuid) : (request.Action != "divorce" || request.Price != Wedding.DivorcioOnePrice || request.PeerName.Length != 0 || request.PeerWeddingUuid != 0)))
											{
												tuple2 = (Committed: false, OutcomeKnown: true);
											}
											else
											{
												flag = await CharacterWipeJobs.IsWalletPhaseBlockedInTransactionAsync(connection, tx, request.ActorUuid, ct).ConfigureAwait(continueOnCapturedContext: false);
												if (!flag)
												{
													flag = await CharacterWipeJobs.IsWalletPhaseBlockedInTransactionAsync(connection, tx, request.PeerUuid, ct).ConfigureAwait(continueOnCapturedContext: false);
												}
												if (flag)
												{
													tuple2 = (Committed: false, OutcomeKnown: true);
												}
												else
												{
													EconomyOpRow receipt = (await EconomyOps.EnsureInTransaction(connection, tx, request.Key, "wedding", request.Action, request.Payload, request.ActorUuid, request.PeerUuid).ConfigureAwait(continueOnCapturedContext: false)) ?? throw new InvalidOperationException("Wedding receipt unavailable");
													if (Committed(receipt, request) || receipt.Status != "pending")
													{
														throw new InvalidOperationException("Wedding receipt state conflict");
													}
													string debitKey = request.Key + ":debit";
													flag = !(await EconomyLedger.EnqueueInTransaction(connection, tx, debitKey, "character", request.ActorUuid, -request.Price, (request.Action == "marry") ? "Wedding" : "Divorce", requireFunds: true, null, null, "cash", ct).ConfigureAwait(continueOnCapturedContext: false));
													if (!flag)
													{
														flag = !(await EconomyLedger.TryApplyCharacterCreditByKeyInTx(connection, tx, debitKey).ConfigureAwait(continueOnCapturedContext: false));
													}
													if (flag)
													{
														tuple2 = (Committed: false, OutcomeKnown: true);
													}
													else
													{
														flag = renameUuid != 0;
														if (flag)
														{
															flag = !(await NeptuneEvo.Character.Change.Repository.RenameInTransactionAsync(connection, tx, renameUuid, oldName, newName, ct).ConfigureAwait(continueOnCapturedContext: false));
														}
														if (flag)
														{
															tuple2 = (Committed: false, OutcomeKnown: true);
														}
														else
														{
															await WriteWeddingAsync(connection, tx, request.ActorUuid, (request.Action == "marry") ? request.PeerUuid : 0, (request.Action == "marry") ? peerName : null, ct).ConfigureAwait(continueOnCapturedContext: false);
															if (request.Action == "marry" || peer?.WeddingUuid == request.ActorUuid)
															{
																await WriteWeddingAsync(connection, tx, request.PeerUuid, (request.Action == "marry") ? request.ActorUuid : 0, (request.Action == "marry") ? actorName : null, ct).ConfigureAwait(continueOnCapturedContext: false);
															}
															if (!(await EconomyOps.MarkStatusInTransaction(connection, tx, receipt.Id, "pending", "completed").ConfigureAwait(continueOnCapturedContext: false)))
															{
																throw new InvalidOperationException("Wedding receipt completion failed");
															}
															await EconomyEffects.EnqueueInTransaction(connection, tx, receipt.Id, "wedding", request.ProjectionKey, request.Payload, request.Key).ConfigureAwait(continueOnCapturedContext: false);
															flag = sourceGuard != null;
															if (flag)
															{
																flag = !(await sourceGuard(ct).ConfigureAwait(continueOnCapturedContext: false));
															}
															if (flag)
															{
																tuple2 = (Committed: false, OutcomeKnown: true);
															}
															else
															{
																ct.ThrowIfCancellationRequested();
																commitStarted = true;
																await tx.CommitAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
																tuple2 = (Committed: true, OutcomeKnown: true);
															}
														}
													}
												}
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
								tuple = tuple2;
							}
						}
						result = tuple;
					}
				}
				catch (Exception ex2)
				{
					Log.Write($"Wedding transaction uuid={request.ActorUuid} peer={request.PeerUuid} operation={request.Id}: {ex2.GetType().Name}");
					(bool, bool) tuple3 = ((!commitStarted) ? (false, true) : (await ResolveAsync(request, CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false)));
					result = tuple3;
				}
			}
			return result;
		}
	}

	public async Task<(bool Committed, bool OutcomeKnown)> ResolveAsync(WeddingRequest request, CancellationToken ct)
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
					(bool Committed, bool OutcomeKnown) tuple;
					await using (MySqlTransaction tx = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, budget.Token).ConfigureAwait(continueOnCapturedContext: false))
					{
						await ReadAsync(connection, tx, request.ActorUuid, request.PeerUuid, lockRows: true, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
						bool committed = Committed(await EconomyOps.ReadByKeyForUpdateAsync(connection, tx, request.Key).ConfigureAwait(continueOnCapturedContext: false), request);
						await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
						tuple = (Committed: committed, OutcomeKnown: true);
					}
					result = tuple;
				}
				return result;
			}
			catch (Exception ex)
			{
				Log.Write($"Wedding confirmation pending uuid={request.ActorUuid} peer={request.PeerUuid} operation={request.Id}: {ex.GetType().Name}");
				return (Committed: false, OutcomeKnown: false);
			}
		}
	}

	public async Task<IReadOnlyList<WeddingCharacterState>> ReadCanonicalAsync(int actorUuid, int peerUuid, CancellationToken ct)
	{
		if (actorUuid <= 0 || peerUuid <= 0 || actorUuid == peerUuid)
		{
			throw new ArgumentException("Invalid wedding recipients");
		}
		EconomyWriteCoordinator.AssertHeld(EconomyWriteCoordinator.Character(actorUuid), EconomyWriteCoordinator.Character(peerUuid));
		using CancellationTokenSource budget = SqlExecutionScope.CreateBudget(ct);
		IReadOnlyList<WeddingCharacterState> result;
		await using (MySqlConnection connection = new MySqlConnection(connectionString()))
		{
			await connection.OpenAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
			result = await ReadAsync(connection, null, actorUuid, peerUuid, lockRows: false, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
		}
		return result;
	}

	private static async Task<IReadOnlyList<WeddingCharacterState>> ReadAsync(MySqlConnection connection, MySqlTransaction? tx, int actorUuid, int peerUuid, bool lockRows, CancellationToken ct)
	{
		IReadOnlyList<WeddingCharacterState> result2;
		await using (MySqlCommand read = new MySqlCommand("SELECT uuid,CONCAT(firstname,'_',lastname),COALESCE(money,0),COALESCE(WeddingUUID,0),WeddingName FROM characters WHERE uuid IN (@actor,@peer) ORDER BY uuid" + (lockRows ? " FOR UPDATE" : ""), connection, tx))
		{
			read.Parameters.AddWithValue("@actor", Math.Min(actorUuid, peerUuid));
			read.Parameters.AddWithValue("@peer", Math.Max(actorUuid, peerUuid));
			List<WeddingCharacterState> result = new List<WeddingCharacterState>(2);
			IReadOnlyList<WeddingCharacterState> readOnlyList;
			await using (MySqlDataReader rows = await read.ExecuteReaderAsync(ct).ConfigureAwait(continueOnCapturedContext: false))
			{
				while (await rows.ReadAsync(ct).ConfigureAwait(continueOnCapturedContext: false))
				{
					result.Add(new WeddingCharacterState
					{
						Uuid = rows.GetInt32(0),
						Name = (rows.IsDBNull(1) ? "" : rows.GetString(1)),
						Money = rows.GetInt64(2),
						WeddingUuid = rows.GetInt32(3),
						WeddingName = (rows.IsDBNull(4) ? "" : rows.GetString(4))
					});
				}
				readOnlyList = result;
			}
			result2 = readOnlyList;
		}
		return result2;
	}

	private static async Task WriteWeddingAsync(MySqlConnection connection, MySqlTransaction tx, int uuid, int partnerUuid, string? partnerName, CancellationToken ct)
	{
		await using MySqlCommand write = new MySqlCommand("UPDATE characters SET WeddingUUID=@partner,WeddingName=@name WHERE uuid=@u", connection, tx);
		write.Parameters.AddWithValue("@u", uuid);
		write.Parameters.AddWithValue("@partner", partnerUuid);
		write.Parameters.AddWithValue("@name", ((object)partnerName) ?? ((object)DBNull.Value));
		if (await write.ExecuteNonQueryAsync(ct).ConfigureAwait(continueOnCapturedContext: false) != 1)
		{
			throw new InvalidOperationException("Wedding recipient update failed");
		}
	}
}
