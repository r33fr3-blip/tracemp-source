using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using Database;
using MySqlConnector;
using NeptuneEvo.Businesses.MarketPlace;
using NeptuneEvo.Businesses.MarketPlace.Methods;
using NeptuneEvo.Database.Models;
using NeptuneEvo.MoneySystem;
using Newtonsoft.Json;
using Redage.SDK;
using Redage.SDK.Models;

namespace NeptuneEvo.Core;

public static class PropertyOwnershipStore
{
	public const string Domain = "property";

	public const string StatusPending = "pending";

	public const string StatusCommitted = "committed";

	public const string StatusProjected = "projected";

	public const string StatusCompleted = "completed";

	private static readonly nLog Log = new nLog("Core.PropertyOwnershipStore");

	private static readonly ConcurrentDictionary<string, long> DenyLogTicks = new ConcurrentDictionary<string, long>();

	private const int DenyLogThrottleMs = 60000;

	public static string LegPayload(string typeName, int propertyId, int fromOwner, int toOwner, string? creditKey, string? debitKey, string? payloadJson)
	{
		return JsonConvert.SerializeObject(new
		{
			property_type = typeName,
			property_id = propertyId,
			from_owner = fromOwner,
			to_owner = toOwner,
			credit_key = creditKey,
			debit_key = debitKey,
			payload = payloadJson
		});
	}

	public static string CommitResult(int toOwner)
	{
		return $"{{\"to_owner\":{toOwner}}}";
	}

	public static Task<bool> PayPropertyTaxAsync(OwnershipAssetKind propertyType, int propertyId, int ownerUuid, int propertyBankId, int personalBankId, Func<Task<bool>> payment)
	{
		List<string> list = new List<string>
		{
			AssetGate(propertyType, propertyId),
			EconomyWriteCoordinator.Character(ownerUuid),
			EconomyWriteCoordinator.Bank(propertyBankId)
		};
		if (personalBankId > 0)
		{
			list.Add(EconomyWriteCoordinator.Bank(personalBankId));
		}
		return EconomyWriteCoordinator.RunAsync(list, async () =>
		{
			(bool, int) tuple = await MarketplaceOwnership.TryReadDbAsync(propertyType, propertyId).ConfigureAwait(continueOnCapturedContext: false);
			if (!tuple.Item1 || tuple.Item2 != ownerUuid)
			{
				return false;
			}
			return await EconomyLedger.DrainBankAsync(propertyBankId).ConfigureAwait(continueOnCapturedContext: false) && await payment().ConfigureAwait(continueOnCapturedContext: false);
		});
	}

	public static async Task<bool> TryCommitOwnershipAsync(string operationKey, OwnershipAssetKind propertyType, int propertyId, int fromOwner, int toOwner, string operationType, string? payloadJson, string? creditKey = null)
	{
		return await TryCommitAsync(operationKey, propertyType, propertyId, fromOwner, toOwner, operationType, payloadJson, (creditKey == null) ? ((PropertyEconomyCreditSpec?)null) : new PropertyEconomyCreditSpec?(new PropertyEconomyCreditSpec(creditKey, "character", fromOwner, 0L, operationType))).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static async Task<bool> TryCommitMultiAsync(string operationType, OwnershipLegSpec[] legs, string? payloadJson = null, PropertyEconomyCreditSpec[]? credits = null, PropertyEconomyDebitSpec[]? debits = null)
	{
		if (credits == null)
		{
			credits = Array.Empty<PropertyEconomyCreditSpec>();
		}
		if (debits == null)
		{
			debits = Array.Empty<PropertyEconomyDebitSpec>();
		}
		if (legs == null)
		{
			legs = Array.Empty<OwnershipLegSpec>();
		}
		if (string.IsNullOrWhiteSpace(operationType))
		{
			return false;
		}
		if (legs.Length == 0 && credits.Length == 0 && debits.Length == 0)
		{
			return false;
		}
		for (int i = 0; i < legs.Length; i++)
		{
			OwnershipLegSpec ownershipLegSpec = legs[i];
			if (string.IsNullOrWhiteSpace(ownershipLegSpec.OperationKey) || ownershipLegSpec.PropertyId <= 0)
			{
				return false;
			}
		}
		PropertyEconomyCreditSpec[] array = credits;
		for (int j = 0; j < array.Length; j++)
		{
			PropertyEconomyCreditSpec propertyEconomyCreditSpec = array[j];
			if (string.IsNullOrWhiteSpace(propertyEconomyCreditSpec.CreditKey) || propertyEconomyCreditSpec.TargetId <= 0 || propertyEconomyCreditSpec.Amount < 0)
			{
				return false;
			}
			if (propertyEconomyCreditSpec.TargetType != "character" && propertyEconomyCreditSpec.TargetType != "bank")
			{
				return false;
			}
		}
		PropertyEconomyDebitSpec[] array2 = debits;
		for (int j = 0; j < array2.Length; j++)
		{
			PropertyEconomyDebitSpec propertyEconomyDebitSpec = array2[j];
			if (string.IsNullOrWhiteSpace(propertyEconomyDebitSpec.DebitKey) || propertyEconomyDebitSpec.TargetId <= 0 || propertyEconomyDebitSpec.Amount < 0)
			{
				return false;
			}
			if (propertyEconomyDebitSpec.TargetType != "character" && propertyEconomyDebitSpec.TargetType != "bank")
			{
				return false;
			}
		}
		List<string> list = new List<string>();
		foreach (OwnershipLegSpec item in legs.OrderBy((OwnershipLegSpec l) => AssetGate(l.PropertyType, l.PropertyId), StringComparer.Ordinal))
		{
			list.Add(AssetGate(item.PropertyType, item.PropertyId));
		}
		array = credits;
		for (int j = 0; j < array.Length; j++)
		{
			PropertyEconomyCreditSpec propertyEconomyCreditSpec2 = array[j];
			list.Add((propertyEconomyCreditSpec2.TargetType == "bank") ? EconomyWriteCoordinator.Bank(propertyEconomyCreditSpec2.TargetId) : EconomyWriteCoordinator.Character(propertyEconomyCreditSpec2.TargetId));
		}
		array2 = debits;
		for (int j = 0; j < array2.Length; j++)
		{
			PropertyEconomyDebitSpec propertyEconomyDebitSpec2 = array2[j];
			list.Add((propertyEconomyDebitSpec2.TargetType == "bank") ? EconomyWriteCoordinator.Bank(propertyEconomyDebitSpec2.TargetId) : EconomyWriteCoordinator.Character(propertyEconomyDebitSpec2.TargetId));
		}
		bool ok = await EconomyWriteCoordinator.RunAsync(list, async () =>
		{
			MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
			bool result;
			await using (MySqlConnection connection = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase)))
			{
				await connection.OpenAsync().ConfigureAwait(continueOnCapturedContext: false);
				bool flag;
				await using (MySqlTransaction tx = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted).ConfigureAwait(continueOnCapturedContext: false))
				{
					try
					{
						if (legs.Length == 0)
						{
							PropertyEconomyDebitSpec[] array4 = debits;
							int num2 = 0;
							while (true)
							{
								if (num2 >= array4.Length)
								{
									PropertyEconomyCreditSpec[] array5 = credits;
									num2 = 0;
									while (true)
									{
										if (num2 >= array5.Length)
										{
											await tx.CommitAsync().ConfigureAwait(continueOnCapturedContext: false);
											flag = true;
											break;
										}
										PropertyEconomyCreditSpec propertyEconomyCreditSpec3 = array5[num2];
										if (propertyEconomyCreditSpec3.Amount > 0 && !(await EconomyLedger.EnqueueInTransaction(connection, tx, propertyEconomyCreditSpec3.CreditKey, propertyEconomyCreditSpec3.TargetType, propertyEconomyCreditSpec3.TargetId, propertyEconomyCreditSpec3.Amount, propertyEconomyCreditSpec3.Reason, propertyEconomyCreditSpec3.RequireFunds).ConfigureAwait(continueOnCapturedContext: false)))
										{
											await tx.RollbackAsync().ConfigureAwait(continueOnCapturedContext: false);
											flag = false;
											break;
										}
										num2++;
									}
									break;
								}
								PropertyEconomyDebitSpec propertyEconomyDebitSpec3 = array4[num2];
								if (propertyEconomyDebitSpec3.Amount > 0 && !(await EconomyMoneyDebit.TryDebitInTx(connection, tx, propertyEconomyDebitSpec3.TargetType, propertyEconomyDebitSpec3.TargetId, propertyEconomyDebitSpec3.Amount, propertyEconomyDebitSpec3.RequireFunds).ConfigureAwait(continueOnCapturedContext: false)).Ok)
								{
									await tx.RollbackAsync().ConfigureAwait(continueOnCapturedContext: false);
									flag = false;
									break;
								}
								num2++;
							}
						}
						else
						{
							ulong[] opIds = new ulong[legs.Length];
							bool[] pending = new bool[legs.Length];
							bool anyPending = false;
							int num2 = 0;
							while (true)
							{
								if (num2 >= legs.Length)
								{
									if (!anyPending)
									{
										await tx.CommitAsync().ConfigureAwait(continueOnCapturedContext: false);
										flag = true;
									}
									else
									{
										bool flag3;
										foreach (int item2 in (from idx in Enumerable.Range(0, legs.Length)
											where pending[idx]
											select idx).OrderBy((int idx) => AssetGate(legs[idx].PropertyType, legs[idx].PropertyId), StringComparer.Ordinal))
										{
											OwnershipLegSpec leg = legs[item2];
											string text = TableName(leg.PropertyType);
											string text2 = IdColumn(leg.PropertyType);
											await using (MySqlCommand lockCmd = new MySqlCommand("SELECT `owner_uuid` FROM `" + text + "` WHERE `" + text2 + "`=@id FOR UPDATE", connection, tx))
											{
												lockCmd.Parameters.AddWithValue("@id", leg.PropertyId);
												bool flag2;
												await using (MySqlDataReader reader = await lockCmd.ExecuteReaderAsync().ConfigureAwait(continueOnCapturedContext: false))
												{
													if (!(await reader.ReadAsync().ConfigureAwait(continueOnCapturedContext: false)))
													{
														await reader.CloseAsync().ConfigureAwait(continueOnCapturedContext: false);
														await tx.RollbackAsync().ConfigureAwait(continueOnCapturedContext: false);
														flag2 = false;
														goto IL_0e62;
													}
													num2 = Convert.ToInt32(reader.GetValue(0));
													await reader.CloseAsync().ConfigureAwait(continueOnCapturedContext: false);
													if (num2 != leg.FromOwner)
													{
														await tx.RollbackAsync().ConfigureAwait(continueOnCapturedContext: false);
														flag2 = false;
														goto IL_0e62;
													}
												}
												goto end_IL_0a56;
												IL_0e62:
												flag3 = flag2;
												goto IL_0f2e;
												end_IL_0a56:;
											}
											continue;
											IL_0f2e:
											flag = flag3;
											goto end_IL_0867;
										}
										PropertyEconomyDebitSpec[] array4 = debits;
										num2 = 0;
										while (true)
										{
											if (num2 >= array4.Length)
											{
												PropertyEconomyCreditSpec[] array5 = credits;
												num2 = 0;
												while (true)
												{
													if (num2 >= array5.Length)
													{
														num2 = 0;
														while (true)
														{
															if (num2 >= legs.Length)
															{
																await tx.CommitAsync().ConfigureAwait(continueOnCapturedContext: false);
																flag = true;
																break;
															}
															if (pending[num2])
															{
																OwnershipLegSpec leg = legs[num2];
																string text3 = TableName(leg.PropertyType);
																string typeName = leg.PropertyType.ToString();
																string outboxActionKey = "property:project:" + leg.OperationKey;
																string text4 = IdColumn(leg.PropertyType);
																await using (MySqlCommand lockCmd = new MySqlCommand("UPDATE `" + text3 + "` SET `owner_uuid`=@to WHERE `" + text4 + "`=@id AND `owner_uuid`=@from", connection, tx))
																{
																	lockCmd.Parameters.AddWithValue("@to", leg.ToOwner);
																	lockCmd.Parameters.AddWithValue("@id", leg.PropertyId);
																	lockCmd.Parameters.AddWithValue("@from", leg.FromOwner);
																	if (await lockCmd.ExecuteNonQueryAsync().ConfigureAwait(continueOnCapturedContext: false) < 1)
																	{
																		await tx.RollbackAsync().ConfigureAwait(continueOnCapturedContext: false);
																		flag3 = false;
																		goto IL_15c3;
																	}
																}
																if (!(await EconomyOps.MarkCommittedResultInTx(connection, tx, opIds[num2], CommitResult(leg.ToOwner)).ConfigureAwait(continueOnCapturedContext: false)))
																{
																	await tx.RollbackAsync().ConfigureAwait(continueOnCapturedContext: false);
																	flag = false;
																	break;
																}
																string payloadJson2 = "{\"operation_key\":\"" + EscapeJson(leg.OperationKey) + "\",\"property_type\":\"" + typeName + "\"," + $"\"property_id\":{leg.PropertyId}," + $"\"from_owner\":{leg.FromOwner}," + $"\"to_owner\":{leg.ToOwner}}}";
																await EconomyEffects.EnqueueInTransaction(connection, tx, opIds[num2], "property", outboxActionKey, payloadJson2, leg.OperationKey).ConfigureAwait(continueOnCapturedContext: false);
															}
															num2++;
															continue;
															IL_15c3:
															flag = flag3;
															break;
														}
														break;
													}
													PropertyEconomyCreditSpec propertyEconomyCreditSpec4 = array5[num2];
													if (propertyEconomyCreditSpec4.Amount > 0 && !(await EconomyLedger.EnqueueInTransaction(connection, tx, propertyEconomyCreditSpec4.CreditKey, propertyEconomyCreditSpec4.TargetType, propertyEconomyCreditSpec4.TargetId, propertyEconomyCreditSpec4.Amount, propertyEconomyCreditSpec4.Reason, propertyEconomyCreditSpec4.RequireFunds).ConfigureAwait(continueOnCapturedContext: false)))
													{
														await tx.RollbackAsync().ConfigureAwait(continueOnCapturedContext: false);
														flag = false;
														break;
													}
													num2++;
												}
												break;
											}
											PropertyEconomyDebitSpec propertyEconomyDebitSpec4 = array4[num2];
											if (propertyEconomyDebitSpec4.Amount > 0 && !(await EconomyMoneyDebit.TryDebitInTx(connection, tx, propertyEconomyDebitSpec4.TargetType, propertyEconomyDebitSpec4.TargetId, propertyEconomyDebitSpec4.Amount, propertyEconomyDebitSpec4.RequireFunds).ConfigureAwait(continueOnCapturedContext: false)).Ok)
											{
												await tx.RollbackAsync().ConfigureAwait(continueOnCapturedContext: false);
												flag = false;
												break;
											}
											num2++;
										}
									}
									break;
								}
								OwnershipLegSpec ownershipLegSpec2 = legs[num2];
								string payloadJson3 = LegPayload(ownershipLegSpec2.PropertyType.ToString(), ownershipLegSpec2.PropertyId, ownershipLegSpec2.FromOwner, ownershipLegSpec2.ToOwner, ownershipLegSpec2.CreditKey, ownershipLegSpec2.DebitKey, payloadJson);
								EconomyOpRow economyOpRow = await EconomyOps.EnsureInTransaction(connection, tx, ownershipLegSpec2.OperationKey, "property", operationType, payloadJson3, ownershipLegSpec2.FromOwner, ownershipLegSpec2.ToOwner, ownershipLegSpec2.PropertyId).ConfigureAwait(continueOnCapturedContext: false);
								if (economyOpRow == null)
								{
									await tx.RollbackAsync().ConfigureAwait(continueOnCapturedContext: false);
									flag = false;
									break;
								}
								opIds[num2] = economyOpRow.Id;
								if (economyOpRow.Status == "committed" || economyOpRow.Status == "projected" || economyOpRow.Status == "completed")
								{
									pending[num2] = false;
								}
								else
								{
									pending[num2] = true;
									anyPending = true;
								}
								num2++;
								continue;
								end_IL_0867:
								break;
							}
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
				result = flag;
			}
			return result;
		}).ConfigureAwait(continueOnCapturedContext: false);
		if (ok)
		{
			OwnershipLegSpec[] array3 = legs;
			for (int num = 0; num < array3.Length; num++)
			{
				await EconomyEffects.DispatchCommittedSafeAsync(array3[num].OperationKey).ConfigureAwait(continueOnCapturedContext: false);
			}
		}
		return ok;
	}

	public static async Task<bool> TryCommitAsync(string operationKey, OwnershipAssetKind propertyType, int propertyId, int fromOwner, int toOwner, string operationType, string? payloadJson = null, PropertyEconomyCreditSpec? sellerCredit = null, PropertyEconomyDebitSpec? buyerDebit = null)
	{
		return (await TryCommitDetailedAsync(operationKey, propertyType, propertyId, fromOwner, toOwner, operationType, payloadJson, sellerCredit, buyerDebit).ConfigureAwait(continueOnCapturedContext: false)).Ok;
	}

	internal static async Task<OwnershipCommitResult> TryCommitDetailedAsync(string operationKey, OwnershipAssetKind propertyType, int propertyId, int fromOwner, int toOwner, string operationType, string? payloadJson = null, PropertyEconomyCreditSpec? sellerCredit = null, PropertyEconomyDebitSpec? buyerDebit = null, int requiredEmptyBankId = 0)
	{
		if (string.IsNullOrWhiteSpace(operationKey) || propertyId <= 0 || string.IsNullOrWhiteSpace(operationType))
		{
			return OwnershipCommitResult.Deny(OwnershipCommitReason.NotFound, fromOwner);
		}
		if (sellerCredit.HasValue)
		{
			PropertyEconomyCreditSpec value = sellerCredit.Value;
			if (string.IsNullOrWhiteSpace(value.CreditKey) || value.TargetId <= 0 || value.Amount < 0)
			{
				return OwnershipCommitResult.Deny(OwnershipCommitReason.LedgerFailed, fromOwner);
			}
			if (value.TargetType != "character" && value.TargetType != "bank")
			{
				return OwnershipCommitResult.Deny(OwnershipCommitReason.LedgerFailed, fromOwner);
			}
		}
		if (buyerDebit.HasValue)
		{
			PropertyEconomyDebitSpec value2 = buyerDebit.Value;
			if (string.IsNullOrWhiteSpace(value2.DebitKey) || value2.TargetId <= 0 || value2.Amount < 0)
			{
				return OwnershipCommitResult.Deny(OwnershipCommitReason.DebitFailed, fromOwner);
			}
			if (value2.TargetType != "character" && value2.TargetType != "bank")
			{
				return OwnershipCommitResult.Deny(OwnershipCommitReason.DebitFailed, fromOwner);
			}
		}
		List<string> list = new List<string> { AssetGate(propertyType, propertyId) };
		if (requiredEmptyBankId > 0)
		{
			list.Add(EconomyWriteCoordinator.Bank(requiredEmptyBankId));
		}
		if (sellerCredit.HasValue)
		{
			list.Add((sellerCredit.Value.TargetType == "bank") ? EconomyWriteCoordinator.Bank(sellerCredit.Value.TargetId) : EconomyWriteCoordinator.Character(sellerCredit.Value.TargetId));
		}
		if (buyerDebit.HasValue)
		{
			list.Add((buyerDebit.Value.TargetType == "bank") ? EconomyWriteCoordinator.Bank(buyerDebit.Value.TargetId) : EconomyWriteCoordinator.Character(buyerDebit.Value.TargetId));
		}
		OwnershipCommitResult result = await EconomyWriteCoordinator.RunAsync(list, async () =>
		{
			MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
			OwnershipCommitResult result2;
			await using (MySqlConnection connection = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase)))
			{
				await connection.OpenAsync().ConfigureAwait(continueOnCapturedContext: false);
				string typeName = propertyType.ToString();
				string creditKey = sellerCredit?.CreditKey;
				string debitKey = buyerDebit?.DebitKey;
				string legPayload = LegPayload(typeName, propertyId, fromOwner, toOwner, creditKey, debitKey, payloadJson);
				OwnershipCommitResult ownershipCommitResult;
				await using (MySqlTransaction peekTx = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted).ConfigureAwait(continueOnCapturedContext: false))
				{
					try
					{
						EconomyOpRow economyOpRow = await EconomyOps.EnsureInTransaction(connection, peekTx, operationKey, "property", operationType, legPayload, fromOwner, toOwner, propertyId).ConfigureAwait(continueOnCapturedContext: false);
						if (economyOpRow == null)
						{
							await peekTx.RollbackAsync().ConfigureAwait(continueOnCapturedContext: false);
							ownershipCommitResult = OwnershipCommitResult.Deny(OwnershipCommitReason.UpdateMissed, fromOwner);
							goto IL_06c4;
						}
						if (economyOpRow.Status == "committed" || economyOpRow.Status == "projected" || economyOpRow.Status == "completed")
						{
							await peekTx.CommitAsync().ConfigureAwait(continueOnCapturedContext: false);
							await SyncBuyerWalletFromSqlAsync(buyerDebit).ConfigureAwait(continueOnCapturedContext: false);
							ownershipCommitResult = OwnershipCommitResult.Success(alreadyApplied: true);
							goto IL_06c4;
						}
						await peekTx.RollbackAsync().ConfigureAwait(continueOnCapturedContext: false);
					}
					catch
					{
						try
						{
							await peekTx.RollbackAsync().ConfigureAwait(continueOnCapturedContext: false);
						}
						catch
						{
						}
						throw;
					}
				}
				long buyerSessionId = 0L;
				long bankGeneration = 0L;
				if (buyerDebit.HasValue && buyerDebit.Value.Amount > 0)
				{
					PropertyEconomyDebitSpec debit = buyerDebit.Value;
					if (debit.TargetType == "character")
					{
						await Money.FlushMoneyHeldAsync(debit.TargetId).ConfigureAwait(continueOnCapturedContext: false);
						buyerSessionId = EconomyRamProjection.CaptureSession(debit.TargetId);
					}
					else if (debit.TargetType == "bank")
					{
						await using ServerBD db = ServerDb.OpenMain();
						await NeptuneEvo.MoneySystem.Bank.SaveHeldAsync(db, debit.TargetId).ConfigureAwait(continueOnCapturedContext: false);
						bankGeneration = NeptuneEvo.MoneySystem.Bank.CaptureGenerationHeld(debit.TargetId);
					}
				}
				await using (MySqlTransaction tx = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted).ConfigureAwait(continueOnCapturedContext: false))
				{
					try
					{
						OwnershipCommitResult applied = await TryApplyDetailedInTxAsync(connection, tx, operationKey, propertyType, propertyId, fromOwner, toOwner, operationType, payloadJson, sellerCredit, buyerDebit, requiredEmptyBankId).ConfigureAwait(continueOnCapturedContext: false);
						if (!applied.Ok)
						{
							await tx.RollbackAsync().ConfigureAwait(continueOnCapturedContext: false);
							ownershipCommitResult = applied;
						}
						else if (applied.AlreadyApplied)
						{
							await tx.CommitAsync().ConfigureAwait(continueOnCapturedContext: false);
							await SyncBuyerWalletFromSqlAsync(buyerDebit).ConfigureAwait(continueOnCapturedContext: false);
							ownershipCommitResult = applied;
						}
						else
						{
							await tx.CommitAsync().ConfigureAwait(continueOnCapturedContext: false);
							if (requiredEmptyBankId > 0)
							{
								NeptuneEvo.MoneySystem.Bank.SyncBalanceFromSqlHeld(requiredEmptyBankId, 0L);
							}
							await ProjectFreshBuyerDebitAsync(buyerDebit, buyerSessionId, bankGeneration).ConfigureAwait(continueOnCapturedContext: false);
							ownershipCommitResult = OwnershipCommitResult.Success();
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
				result2 = ownershipCommitResult;
				goto end_IL_00ab;
				IL_06c4:
				result2 = ownershipCommitResult;
				end_IL_00ab:;
			}
			return result2;
		}).ConfigureAwait(continueOnCapturedContext: false);
		if (result.Ok)
		{
			await EconomyEffects.DispatchCommittedSafeAsync(operationKey).ConfigureAwait(continueOnCapturedContext: false);
		}
		else
		{
			LogDeny(result.Reason, operationKey, propertyType, propertyId, result.ExpectedOwner, result.LiveOwner);
		}
		return result;
	}

	public static async Task<bool> TryApplyInTxAsync(MySqlConnection connection, MySqlTransaction tx, string operationKey, OwnershipAssetKind propertyType, int propertyId, int fromOwner, int toOwner, string operationType, string? payloadJson = null, PropertyEconomyCreditSpec? sellerCredit = null, PropertyEconomyDebitSpec? buyerDebit = null)
	{
		return (await TryApplyDetailedInTxAsync(connection, tx, operationKey, propertyType, propertyId, fromOwner, toOwner, operationType, payloadJson, sellerCredit, buyerDebit).ConfigureAwait(continueOnCapturedContext: false)).Ok;
	}

	internal static async Task<OwnershipCommitResult> TryApplyDetailedInTxAsync(MySqlConnection connection, MySqlTransaction tx, string operationKey, OwnershipAssetKind propertyType, int propertyId, int fromOwner, int toOwner, string operationType, string? payloadJson = null, PropertyEconomyCreditSpec? sellerCredit = null, PropertyEconomyDebitSpec? buyerDebit = null, int requiredEmptyBankId = 0)
	{
		if (connection == null)
		{
			throw new ArgumentNullException("connection");
		}
		if (tx == null)
		{
			throw new ArgumentNullException("tx");
		}
		if (string.IsNullOrWhiteSpace(operationKey) || propertyId <= 0 || string.IsNullOrWhiteSpace(operationType))
		{
			return OwnershipCommitResult.Deny(OwnershipCommitReason.NotFound, fromOwner);
		}
		string table = TableName(propertyType);
		string typeName = propertyType.ToString();
		string outboxActionKey = "property:project:" + operationKey;
		string creditKey = sellerCredit?.CreditKey;
		string debitKey = buyerDebit?.DebitKey;
		string payloadJson2 = LegPayload(typeName, propertyId, fromOwner, toOwner, creditKey, debitKey, payloadJson);
		EconomyOpRow op = await EconomyOps.EnsureInTransaction(connection, tx, operationKey, "property", operationType, payloadJson2, fromOwner, toOwner, propertyId).ConfigureAwait(continueOnCapturedContext: false);
		if (op == null)
		{
			return OwnershipCommitResult.Deny(OwnershipCommitReason.UpdateMissed, fromOwner);
		}
		if (op.Status == "committed" || op.Status == "projected" || op.Status == "completed")
		{
			return OwnershipCommitResult.Success(alreadyApplied: true);
		}
		string idCol = IdColumn(propertyType);
		int liveOwner;
		await using (MySqlCommand lockCmd = new MySqlCommand("SELECT `owner_uuid` FROM `" + table + "` WHERE `" + idCol + "`=@id FOR UPDATE", connection, tx))
		{
			lockCmd.Parameters.AddWithValue("@id", propertyId);
			OwnershipCommitResult result;
			await using (MySqlDataReader reader = await lockCmd.ExecuteReaderAsync().ConfigureAwait(continueOnCapturedContext: false))
			{
				if (!(await reader.ReadAsync().ConfigureAwait(continueOnCapturedContext: false)))
				{
					await reader.CloseAsync().ConfigureAwait(continueOnCapturedContext: false);
					result = OwnershipCommitResult.Deny(OwnershipCommitReason.NotFound, fromOwner);
					goto IL_05e4;
				}
				liveOwner = Convert.ToInt32(reader.GetValue(0));
				await reader.CloseAsync().ConfigureAwait(continueOnCapturedContext: false);
			}
			goto end_IL_02ee;
			IL_05e4:
			return result;
			end_IL_02ee:;
		}
		if (liveOwner != fromOwner)
		{
			return OwnershipCommitResult.Deny(OwnershipCommitReason.OwnerMismatch, fromOwner, liveOwner);
		}
		if (requiredEmptyBankId > 0)
		{
			EconomyWriteCoordinator.AssertHeld(EconomyWriteCoordinator.Bank(requiredEmptyBankId));
			await using MySqlCommand lockCmd = new MySqlCommand("SELECT `balance` FROM `money` WHERE `id`=@id FOR UPDATE", connection, tx);
			lockCmd.Parameters.AddWithValue("@id", requiredEmptyBankId);
			object obj = await lockCmd.ExecuteScalarAsync().ConfigureAwait(continueOnCapturedContext: false);
			if (obj == null || obj == DBNull.Value || Convert.ToInt64(obj) > 0)
			{
				return OwnershipCommitResult.Deny(OwnershipCommitReason.FundedAccount, fromOwner, liveOwner);
			}
			await using MySqlCommand clear = new MySqlCommand("UPDATE `money` SET `balance`=0 WHERE `id`=@id", connection, tx);
			clear.Parameters.AddWithValue("@id", requiredEmptyBankId);
			await clear.ExecuteNonQueryAsync().ConfigureAwait(continueOnCapturedContext: false);
		}
		if (buyerDebit.HasValue && buyerDebit.Value.Amount > 0)
		{
			PropertyEconomyDebitSpec value = buyerDebit.Value;
			if (!(await EconomyMoneyDebit.TryDebitInTx(connection, tx, value.TargetType, value.TargetId, value.Amount, value.RequireFunds).ConfigureAwait(continueOnCapturedContext: false)).Ok)
			{
				return OwnershipCommitResult.Deny(OwnershipCommitReason.DebitFailed, fromOwner, liveOwner);
			}
		}
		if (sellerCredit.HasValue && sellerCredit.Value.Amount > 0)
		{
			PropertyEconomyCreditSpec value2 = sellerCredit.Value;
			if (!(await EconomyLedger.EnqueueInTransaction(connection, tx, value2.CreditKey, value2.TargetType, value2.TargetId, value2.Amount, value2.Reason, value2.RequireFunds).ConfigureAwait(continueOnCapturedContext: false)))
			{
				return OwnershipCommitResult.Deny(OwnershipCommitReason.LedgerFailed, fromOwner, liveOwner);
			}
		}
		await using (MySqlCommand clear = new MySqlCommand("UPDATE `" + table + "` SET `owner_uuid`=@to WHERE `" + idCol + "`=@id AND `owner_uuid`=@from", connection, tx))
		{
			clear.Parameters.AddWithValue("@to", toOwner);
			clear.Parameters.AddWithValue("@id", propertyId);
			clear.Parameters.AddWithValue("@from", fromOwner);
			if (await clear.ExecuteNonQueryAsync().ConfigureAwait(continueOnCapturedContext: false) < 1)
			{
				return OwnershipCommitResult.Deny(OwnershipCommitReason.UpdateMissed, fromOwner, liveOwner);
			}
		}
		if (!(await EconomyOps.MarkCommittedResultInTx(connection, tx, op.Id, CommitResult(toOwner)).ConfigureAwait(continueOnCapturedContext: false)))
		{
			return OwnershipCommitResult.Deny(OwnershipCommitReason.UpdateMissed, fromOwner, liveOwner);
		}
		string payloadJson3 = "{\"operation_key\":\"" + EscapeJson(operationKey) + "\",\"property_type\":\"" + typeName + "\"," + $"\"property_id\":{propertyId}," + $"\"from_owner\":{fromOwner}," + $"\"to_owner\":{toOwner}}}";
		await EconomyEffects.EnqueueInTransaction(connection, tx, op.Id, "property", outboxActionKey, payloadJson3, operationKey).ConfigureAwait(continueOnCapturedContext: false);
		return OwnershipCommitResult.Success();
	}

	private static async Task SyncBuyerWalletFromSqlAsync(PropertyEconomyDebitSpec? buyerDebit)
	{
		if (!buyerDebit.HasValue || buyerDebit.Value.Amount <= 0 || buyerDebit.Value.TargetId <= 0)
		{
			return;
		}
		PropertyEconomyDebitSpec debit = buyerDebit.Value;
		if (debit.TargetType == "character")
		{
			using (MySqlCommand read = new MySqlCommand("SELECT `money` FROM `characters` WHERE `uuid`=@u LIMIT 1"))
			{
				read.Parameters.AddWithValue("@u", debit.TargetId);
				using DataTable dataTable = await MySQL.QueryReadAsync(read).ConfigureAwait(continueOnCapturedContext: false);
				if (dataTable != null && dataTable.Rows.Count > 0)
				{
					EconomyRamProjection.SyncMoneyFromSqlHeld(debit.TargetId, Convert.ToInt64(dataTable.Rows[0]["money"]));
				}
				return;
			}
		}
		if (debit.TargetType != "bank")
		{
			return;
		}
		using MySqlCommand bankRead = new MySqlCommand("SELECT `balance` FROM `money` WHERE `id`=@id LIMIT 1");
		bankRead.Parameters.AddWithValue("@id", debit.TargetId);
		using DataTable dataTable2 = await MySQL.QueryReadAsync(bankRead).ConfigureAwait(continueOnCapturedContext: false);
		if (dataTable2 != null && dataTable2.Rows.Count != 0)
		{
			NeptuneEvo.MoneySystem.Bank.SyncBalanceFromSqlHeld(debit.TargetId, Convert.ToInt64(dataTable2.Rows[0]["balance"]), NeptuneEvo.MoneySystem.Bank.GetOnlinePlayerByBankId(debit.TargetId));
		}
	}

	private static async Task ProjectFreshBuyerDebitAsync(PropertyEconomyDebitSpec? buyerDebit, long buyerSessionId, long bankGeneration)
	{
		if (!buyerDebit.HasValue || buyerDebit.Value.Amount <= 0 || buyerDebit.Value.TargetId <= 0)
		{
			return;
		}
		PropertyEconomyDebitSpec value = buyerDebit.Value;
		long actualGeneration;
		if (value.TargetType == "character")
		{
			if (buyerSessionId <= 0 || !EconomyRamProjection.ApplyCommittedMoneyDelta(value.TargetId, buyerSessionId, -value.Amount))
			{
				await SyncBuyerWalletFromSqlAsync(buyerDebit).ConfigureAwait(continueOnCapturedContext: false);
			}
		}
		else if (!(value.TargetType != "bank") && NeptuneEvo.MoneySystem.Bank.ApplyCommittedBalanceDeltaHeld(value.TargetId, bankGeneration, -value.Amount, out actualGeneration) != NeptuneEvo.MoneySystem.Bank.BankApplyCommittedOutcome.Applied)
		{
			await SyncBuyerWalletFromSqlAsync(buyerDebit).ConfigureAwait(continueOnCapturedContext: false);
		}
	}

	private static void LogDeny(OwnershipCommitReason reason, string operationKey, OwnershipAssetKind propertyType, int propertyId, int expectedOwner, int liveOwner)
	{
		string key = $"{operationKey}:{reason}:{propertyType}:{propertyId}";
		long tickCount = Environment.TickCount64;
		if (DenyLogTicks.TryGetValue(key, out var value) && tickCount - value < 60000)
		{
			return;
		}
		DenyLogTicks[key] = tickCount;
		int num = -1;
		bool flag = false;
		if (MarketplaceOwnership.TryReadLive(propertyType, propertyId, out var ownerUuid))
		{
			num = ownerUuid;
		}
		if (MarketplaceOwnership.TryToLotType(propertyType, out var lotType))
		{
			flag = Manager.HasLiveMarketPropertyInMemory(lotType, propertyId.ToString());
		}
		if (reason == OwnershipCommitReason.OwnerMismatch && num == expectedOwner)
		{
			Trigger.SetMainTask(() =>
			{
				MarketplaceOwnership.ProjectSet(propertyType, propertyId, liveOwner, expectedOwner);
			}, "LogDeny", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\PropertyOwnershipStore.cs", 866);
		}
		Log.Write($"ownership commit deny reason={reason} op={operationKey} asset={propertyType}/{propertyId} expected={expectedOwner} live={liveOwner} ram_owner={num} market_listed={flag}", nLog.Type.Warn);
	}

	public static string TableName(OwnershipAssetKind propertyType)
	{
		return propertyType switch
		{
			OwnershipAssetKind.house => "houses", 
			OwnershipAssetKind.business => "businesses", 
			OwnershipAssetKind.atm => "atms", 
			OwnershipAssetKind.vehicle => "vehicles", 
			_ => throw new ArgumentOutOfRangeException("propertyType", propertyType, null), 
		};
	}

	public static string IdColumn(OwnershipAssetKind propertyType)
	{
		if (propertyType != OwnershipAssetKind.vehicle)
		{
			return "id";
		}
		return "auto_id";
	}

	public static string AssetGate(OwnershipAssetKind propertyType, int propertyId)
	{
		return propertyType switch
		{
			OwnershipAssetKind.house => EconomyWriteCoordinator.House(propertyId), 
			OwnershipAssetKind.business => EconomyWriteCoordinator.Business(propertyId), 
			OwnershipAssetKind.atm => EconomyWriteCoordinator.Atm(propertyId), 
			OwnershipAssetKind.vehicle => EconomyWriteCoordinator.Vehicle(propertyId), 
			_ => throw new ArgumentOutOfRangeException("propertyType", propertyType, null), 
		};
	}

	private static string EscapeJson(string value)
	{
		return value.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("\"", "\\\"", StringComparison.Ordinal);
	}
}
