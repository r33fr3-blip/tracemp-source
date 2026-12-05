using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Database;
using LinqToDB;
using LinqToDB.DataProvider;
using LinqToDB.DataProvider.MySql;
using MySqlConnector;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Change;
using NeptuneEvo.Character.Save;
using NeptuneEvo.Chars;
using NeptuneEvo.Utils;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Redage.SDK;

namespace NeptuneEvo.Core;

public sealed class StorefrontPurchaseStore
{
	internal sealed class UniqueLease : IAsyncDisposable
	{
		private readonly MySqlConnection connection;

		private readonly string key;

		private UniqueLease(MySqlConnection connection, string key)
		{
			this.connection = connection;
			this.key = key;
		}

		public static async Task<UniqueLease?> AcquireAsync(MySqlConnection c, StorefrontPurchase p, CancellationToken ct)
		{
			if (!p.UniqueItem && p.NewName.Length == 0)
			{
				return null;
			}
			if (p.NewName.Length > 0)
			{
				return await AcquireNameAsync(c, p.NewName, ct).ConfigureAwait(continueOnCapturedContext: false);
			}
			StorefrontItem storefrontItem = p.Items[0];
			return await AcquireKeyAsync(c, "storefront:unique:" + storefrontItem.Id + ":" + storefrontItem.Data, ct, null).ConfigureAwait(continueOnCapturedContext: false);
		}

		internal static Task<UniqueLease?> AcquireNameAsync(MySqlConnection c, string name, CancellationToken ct, MySqlTransaction? transaction = null)
		{
			using (SHA256 sHA = SHA256.Create())
			{
				string text = "sf:name:" + BitConverter.ToString(sHA.ComputeHash(Encoding.UTF8.GetBytes(name.ToUpperInvariant()))).Replace("-", "").Substring(0, 48);
				return AcquireKeyAsync(c, text, ct, transaction);
			}
		}

		private static async Task<UniqueLease?> AcquireKeyAsync(MySqlConnection c, string key, CancellationToken ct, MySqlTransaction? transaction)
		{
			UniqueLease result;
			await using (MySqlCommand cmd = new MySqlCommand("SELECT GET_LOCK(@key,2)", c, transaction))
			{
				cmd.Parameters.AddWithValue("@key", key);
				try
				{
					object obj = await cmd.ExecuteScalarAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
					ct.ThrowIfCancellationRequested();
					result = ((obj != null && obj != DBNull.Value && Convert.ToInt32(obj) == 1) ? new UniqueLease(c, key) : null);
				}
				catch
				{
					MySqlConnection.ClearPool(c);
					throw;
				}
			}
			return result;
		}

		public async ValueTask DisposeAsync()
		{
			_ = 1;
			try
			{
				await using (MySqlCommand cmd = new MySqlCommand("SELECT RELEASE_LOCK(@key)", connection)
				{
					CommandTimeout = 2
				})
				{
					cmd.Parameters.AddWithValue("@key", key);
					object obj = await cmd.ExecuteScalarAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
					if (obj == null || obj == DBNull.Value || Convert.ToInt32(obj) != 1)
					{
						MySqlConnection.ClearPool(connection);
					}
				}
			}
			catch
			{
				MySqlConnection.ClearPool(connection);
			}
		}
	}

	private static readonly nLog Log = new nLog("Core.StorefrontPurchaseStore");

	private readonly Func<string> connectionString;

	public StorefrontPurchaseStore(Func<string> connectionString)
	{
		this.connectionString = connectionString;
	}

	private static string Fingerprint(StorefrontPurchase p)
	{
		return JsonConvert.SerializeObject(new
		{
			Uuid = p.Uuid,
			AccountId = p.AccountId,
			Price = p.Price,
			UseTraceCoins = p.UseTraceCoins,
			PayWithCash = p.PayWithCash,
			Inventory = p.Inventory,
			UniqueItem = p.UniqueItem,
			ClearCriminalRecords = p.ClearCriminalRecords,
			MilitaryLicense = p.MilitaryLicense,
			OldName = p.OldName,
			NewName = p.NewName,
			PremiumTier = p.PremiumTier,
			PremiumDays = p.PremiumDays,
			TraceCoins = p.TraceCoins,
			Cash = p.Cash,
			Levels = p.Levels,
			Punishment = p.Punishment,
			CaseCatalogId = p.CaseCatalogId,
			Cases = p.Cases.OrderBy((KeyValuePair<byte, byte> x) => x.Key),
			Items = p.Items
		});
	}

	public async Task<bool> PurchaseAsync(StorefrontPurchase p, Func<MySqlConnection, MySqlTransaction, CancellationToken, Task> items, Func<MySqlConnection, MySqlTransaction, CancellationToken, Task> cash, CancellationToken ct)
	{
		if (p.Punishment != 0)
		{
			throw new ArgumentException("Punishment purchase requires a frozen character snapshot");
		}
		if (!Guid.TryParseExact(p.Id, "N", out var _) || p.Uuid <= 0 || p.AccountId <= 0 || p.Price <= 0 || p.TraceCoins < 0 || p.Levels < 0 || p.Cash < 0 || p.Items.Count > 64 || p.PremiumTier > 4 || p.PremiumDays < 0 || p.PremiumDays > 366 || p.PremiumTier > 0 != p.PremiumDays > 0 || (p.Inventory && (p.InventorySlots < 1 || p.InventorySlots > 10000)))
		{
			throw new ArgumentException("Invalid storefront purchase");
		}
		int num = 0;
		foreach (StorefrontItem item in p.Items)
		{
			if (item.Id <= 0 || item.Count <= 0 || item.Count > 64 || item.Data == null || item.Data.Length > 4096)
			{
				throw new ArgumentException("Invalid storefront item");
			}
			num = checked(num + item.Count);
		}
		if (num > 64)
		{
			throw new ArgumentException("Storefront item projection budget exceeded");
		}
		if (p.UniqueItem && (p.Items.Count != 1 || p.Items[0].Count != 1 || !ValidUniqueItem(p.Items[0])))
		{
			throw new ArgumentException("Invalid unique storefront item");
		}
		if (p.NewName.Length > 0 && (p.UniqueItem || !Regex.IsMatch(p.NewName, "^[A-Za-z]{3,24}_[A-Za-z]{3,24}$") || string.Equals(p.NewName, p.OldName, StringComparison.OrdinalIgnoreCase)))
		{
			throw new ArgumentException("Invalid paid name change");
		}
		using (CancellationTokenSource budget = SqlExecutionScope.CreateBudget(ct))
		{
			ct = budget.Token;
			using (SqlExecutionScope.Enter(ct))
			{
				bool result2;
				await using (MySqlConnection c = new MySqlConnection(connectionString()))
				{
					await c.OpenAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
					bool flag;
					await using (UniqueLease unique = await UniqueLease.AcquireAsync(c, p, ct).ConfigureAwait(continueOnCapturedContext: false))
					{
						if ((p.UniqueItem || p.NewName.Length > 0) && unique == null)
						{
							flag = false;
						}
						else
						{
							bool flag3;
							await using (MySqlTransaction tx = await c.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct).ConfigureAwait(continueOnCapturedContext: false))
							{
								try
								{
									await SqlTransactionTables.RequireInnoDbAsync(c, tx, ct, "accounts", "characters", "cases", "items_data", "economy_ops", "economy_ledger", "economy_effects").ConfigureAwait(continueOnCapturedContext: false);
									bool flag2 = p.NewName.Length == 0;
									if (!flag2)
									{
										flag2 = await NeptuneEvo.Character.Change.Repository.LockNameRecipientsAsync(c, tx, p.Uuid, ct).ConfigureAwait(continueOnCapturedContext: false);
									}
									bool nameRecipientsLocked = flag2;
									int level;
									await using (MySqlCommand cmd = new MySqlCommand("SELECT lvl FROM characters WHERE uuid=@u FOR UPDATE", c, tx))
									{
										cmd.Parameters.AddWithValue("@u", p.Uuid);
										object obj = await cmd.ExecuteScalarAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
										if (obj == null)
										{
											throw new InvalidOperationException("Purchase character missing");
										}
										level = Math.Max(Convert.ToInt32(obj), p.BaseLevel);
									}
									p.BaseLevel = level;
									EconomyOpRow economyOpRow = await EconomyOps.ReadByKeyForUpdateAsync(c, tx, p.Key).ConfigureAwait(continueOnCapturedContext: false);
									if (economyOpRow == null)
									{
										goto IL_0c08;
									}
									StorefrontPurchase storefrontPurchase = JsonConvert.DeserializeObject<StorefrontPurchase>(economyOpRow.PayloadJson ?? "") ?? throw new InvalidOperationException("Purchase payload missing");
									if (economyOpRow.ActorUuid != p.Uuid || storefrontPurchase.AccountId != p.AccountId || Fingerprint(storefrontPurchase) != Fingerprint(p))
									{
										throw new InvalidOperationException("Purchase identity or payload mismatch");
									}
									if (!EconomyOps.IsTerminalSuccess(economyOpRow.Status))
									{
										goto IL_0c08;
									}
									await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
									flag3 = true;
									goto end_IL_076d;
									IL_125f:
									bool flag4;
									flag3 = flag4;
									goto end_IL_076d;
									IL_0e54:
									if (p.UniqueItem)
									{
										StorefrontItem storefrontItem = p.Items[0];
										string commandText = ((storefrontItem.Id == 271) ? "SELECT 1 FROM characters WHERE sim=@data LIMIT 1" : "SELECT 1 FROM vehicles WHERE number=@data LIMIT 1");
										await using (MySqlCommand cmd = new MySqlCommand("SELECT 1 FROM items_data WHERE item_id=@item AND item_count>0 AND UPPER(item_data)=@data LIMIT 1", c, tx))
										{
											cmd.Parameters.AddWithValue("@item", storefrontItem.Id);
											cmd.Parameters.AddWithValue("@data", storefrontItem.Data);
											bool flag5;
											await using (MySqlCommand owner = new MySqlCommand(commandText, c, tx))
											{
												owner.Parameters.AddWithValue("@data", storefrontItem.Data);
												flag2 = await cmd.ExecuteScalarAsync(ct).ConfigureAwait(continueOnCapturedContext: false) != null;
												if (!flag2)
												{
													flag2 = await owner.ExecuteScalarAsync(ct).ConfigureAwait(continueOnCapturedContext: false) != null;
												}
												if (flag2)
												{
													await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
													flag5 = false;
													goto IL_1193;
												}
											}
											goto end_IL_0ecd;
											IL_1193:
											flag4 = flag5;
											goto IL_125f;
											end_IL_0ecd:;
										}
									}
									if (p.ClearCriminalRecords)
									{
										await SqlTransactionTables.RequireInnoDbAsync(c, tx, ct, "c_record").ConfigureAwait(continueOnCapturedContext: false);
										await using (MySqlCommand owner = new MySqlCommand("DELETE FROM c_record WHERE uuid=@u AND expires_at>@now", c, tx))
										{
											owner.Parameters.AddWithValue("@u", p.Uuid);
											owner.Parameters.AddWithValue("@now", DateTime.Now);
											if (await owner.ExecuteNonQueryAsync(ct).ConfigureAwait(continueOnCapturedContext: false) == 0)
											{
												await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
												flag4 = false;
												goto IL_1547;
											}
										}
									}
									if (p.MilitaryLicense)
									{
										await using (MySqlCommand owner = new MySqlCommand("SELECT licenses FROM characters WHERE uuid=@u", c, tx))
										{
											owner.Parameters.AddWithValue("@u", p.Uuid);
											List<bool> list = CharacterJsonCodec.DeserializeBoolFlags(Convert.ToString(await owner.ExecuteScalarAsync(ct).ConfigureAwait(continueOnCapturedContext: false)), 10, 10);
											if (list[9])
											{
												await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
												flag4 = false;
												goto IL_1942;
											}
											list[9] = true;
											await using (MySqlCommand cmd = new MySqlCommand("UPDATE characters SET licenses=@licenses WHERE uuid=@u", c, tx))
											{
												cmd.Parameters.AddWithValue("@u", p.Uuid);
												cmd.Parameters.AddWithValue("@licenses", CharacterJsonCodec.SerializeBoolFlags(list));
												await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
											}
										}
									}
									DateTime? premiumUntil = null;
									bool resetPremiumHour = false;
									if (p.PremiumTier > 0)
									{
										await using (MySqlCommand cmd = new MySqlCommand("SELECT premium_tier,premium_until FROM characters WHERE uuid=@u", c, tx))
										{
											cmd.Parameters.AddWithValue("@u", p.Uuid);
											byte tier;
											DateTime? until;
											await using (MySqlDataReader rows = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(continueOnCapturedContext: false))
											{
												await rows.ReadAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
												tier = rows.GetByte(0);
												until = (rows.IsDBNull(1) ? ((DateTime?)null) : new DateTime?(rows.GetDateTime(1)));
											}
											DateTime nowMsk = ServerTime.NowMsk;
											bool flag6 = tier > 0 && until.HasValue && until > nowMsk;
											if (flag6 && tier > p.PremiumTier)
											{
												await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
												flag4 = false;
												goto IL_1e12;
											}
											resetPremiumHour = !flag6 || tier != p.PremiumTier;
											premiumUntil = (p.GrantedPremiumUntil = ((flag6 && tier == p.PremiumTier) ? until.Value.AddDays(p.PremiumDays) : nowMsk.AddDays(p.PremiumDays)));
										}
									}
									EconomyOpRow op = (await EconomyOps.EnsureInTransaction(c, tx, p.Key, "storefront", "purchase", JsonConvert.SerializeObject(p), p.Uuid, 0, p.AccountId).ConfigureAwait(continueOnCapturedContext: false)) ?? throw new InvalidOperationException("Purchase receipt conflict");
									Dictionary<byte, byte> cases = new Dictionary<byte, byte>();
									if (p.Cases.Count > 0)
									{
										await using (MySqlCommand cmd = new MySqlCommand("SELECT `cases` FROM `cases` WHERE uuid=@u FOR UPDATE", c, tx))
										{
											cmd.Parameters.AddWithValue("@u", p.Uuid);
											object obj2 = await cmd.ExecuteScalarAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
											if (obj2 != null && obj2 != DBNull.Value)
											{
												cases = JsonConvert.DeserializeObject<Dictionary<byte, byte>>(Convert.ToString(obj2)) ?? new Dictionary<byte, byte>();
											}
											foreach (KeyValuePair<byte, byte> @case in p.Cases)
											{
												if (@case.Value == 0)
												{
													throw new ArgumentException("Empty case reward");
												}
												cases.TryGetValue(@case.Key, out var value);
												int num2 = checked(value + @case.Value);
												if (num2 <= 255)
												{
													cases[@case.Key] = (byte)num2;
													continue;
												}
												await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
												flag4 = false;
												goto IL_2209;
											}
										}
									}
									if ((!p.PayWithCash) ? (!(await AccountCurrencyEngine.TryApplyInTxAsync(c, tx, p.Key + ":debit", "storefront", "debit", p.AccountId, (!p.UseTraceCoins) ? AccountCurrency.RubleCoins : AccountCurrency.TraceCoins, -p.Price).ConfigureAwait(continueOnCapturedContext: false))) : (!(await EconomyMoneyDebit.TryDebitInTx(c, tx, "character", p.Uuid, p.Price).ConfigureAwait(continueOnCapturedContext: false)).Ok))
									{
										await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
										flag3 = false;
									}
									else
									{
										flag2 = p.TraceCoins > 0;
										if (flag2)
										{
											flag2 = !(await AccountCurrencyEngine.TryApplyInTxAsync(c, tx, p.Key + ":tc", "storefront", "reward", p.AccountId, AccountCurrency.TraceCoins, p.TraceCoins).ConfigureAwait(continueOnCapturedContext: false));
										}
										if (flag2)
										{
											throw new InvalidOperationException("Purchase TC credit failed");
										}
										await items(c, tx, ct).ConfigureAwait(continueOnCapturedContext: false);
										if (p.Cases.Count > 0)
										{
											await using (MySqlCommand cmd = new MySqlCommand("INSERT INTO `cases`(uuid,`cases`) VALUES(@u,@c) ON DUPLICATE KEY UPDATE `cases`=VALUES(`cases`)", c, tx))
											{
												cmd.Parameters.AddWithValue("@u", p.Uuid);
												cmd.Parameters.AddWithValue("@c", JsonConvert.SerializeObject(cases));
												await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
											}
										}
										if (p.Levels > 0)
										{
											await using (MySqlCommand cmd = new MySqlCommand("UPDATE characters SET lvl=@l WHERE uuid=@u", c, tx))
											{
												cmd.Parameters.AddWithValue("@u", p.Uuid);
												cmd.Parameters.AddWithValue("@l", checked(level + p.Levels));
												await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
											}
										}
										if (p.PremiumTier > 0)
										{
											await using (MySqlCommand cmd = new MySqlCommand("UPDATE characters SET premium_tier=@t,premium_until=@until,premium_last_tc_hour=IF(@reset,NULL,premium_last_tc_hour) WHERE uuid=@u", c, tx))
											{
												cmd.Parameters.AddWithValue("@u", p.Uuid);
												cmd.Parameters.AddWithValue("@t", p.PremiumTier);
												cmd.Parameters.AddWithValue("@until", premiumUntil);
												cmd.Parameters.AddWithValue("@reset", resetPremiumHour);
												await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
											}
										}
										await cash(c, tx, ct).ConfigureAwait(continueOnCapturedContext: false);
										await EconomyEffects.EnqueueInTransaction(c, tx, op.Id, "storefront", p.ProjectionKey, JsonConvert.SerializeObject(p), p.Key).ConfigureAwait(continueOnCapturedContext: false);
										if (!(await EconomyOps.MarkStatusInTransaction(c, tx, op.Id, op.Status, "completed").ConfigureAwait(continueOnCapturedContext: false)))
										{
											throw new InvalidOperationException("Purchase receipt completion failed");
										}
										await tx.CommitAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
										flag3 = true;
									}
									goto end_IL_076d;
									IL_1e12:
									flag3 = flag4;
									goto end_IL_076d;
									IL_0c08:
									if (!(await RouletteCaseStore.PurchaseAsync(c, tx, p, ct).ConfigureAwait(continueOnCapturedContext: false)))
									{
										await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
										flag3 = false;
									}
									else
									{
										if (p.NewName.Length <= 0)
										{
											goto IL_0e54;
										}
										flag2 = !nameRecipientsLocked;
										if (!flag2)
										{
											flag2 = !(await NeptuneEvo.Character.Change.Repository.RenameInTransactionAsync(c, tx, p.Uuid, p.OldName, p.NewName, ct).ConfigureAwait(continueOnCapturedContext: false));
										}
										if (!flag2)
										{
											goto IL_0e54;
										}
										await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
										flag3 = false;
									}
									goto end_IL_076d;
									IL_1547:
									flag3 = flag4;
									goto end_IL_076d;
									IL_1942:
									flag3 = flag4;
									goto end_IL_076d;
									IL_2209:
									flag3 = flag4;
									end_IL_076d:;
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
							flag = flag3;
						}
					}
					result2 = flag;
				}
				return result2;
			}
		}
	}

	public async Task<(bool Committed, bool OutcomeKnown)> PurchasePunishmentAsync(StorefrontPurchase request, CharacterSaveSnapshot snapshot, CancellationToken ct)
	{
		string payload = PunishmentPayload(request, snapshot);
		using (CancellationTokenSource budget = SqlExecutionScope.CreateBudget(ct))
		{
			ct = budget.Token;
			using (SqlExecutionScope.Enter(ct))
			{
				(bool Committed, bool OutcomeKnown) result;
				await using (MySqlConnection connection = new MySqlConnection(connectionString()))
				{
					bool commitStarted = false;
					try
					{
						await connection.OpenAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
						(bool Committed, bool OutcomeKnown) tuple;
						await using (MySqlTransaction transaction = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct).ConfigureAwait(continueOnCapturedContext: false))
						{
							try
							{
								List<string> list = new List<string> { "accounts", "characters", "customization", "questschar", "bindcfg", "chatcfg", "economy_ops", "economy_ledger", "economy_effects" };
								if (snapshot.BattlePass != null)
								{
									list.Add("battlepass");
								}
								if (snapshot.PhoneSettings != null)
								{
									list.Add("phoneinfo");
								}
								await SqlTransactionTables.RequireInnoDbAsync(connection, transaction, ct, list.ToArray()).ConfigureAwait(continueOnCapturedContext: false);
								bool ownsCharacter = await LockPunishmentRecipientAsync(connection, transaction, request, snapshot, ct).ConfigureAwait(continueOnCapturedContext: false);
								EconomyOpRow economyOpRow = await EconomyOps.ReadByKeyForUpdateAsync(connection, transaction, request.Key).ConfigureAwait(continueOnCapturedContext: false);
								if (economyOpRow != null)
								{
									if (!PunishmentReceiptMatches(economyOpRow, request, payload) || !EconomyOps.IsTerminalSuccess(economyOpRow.Status))
									{
										throw new InvalidOperationException("Punishment purchase receipt conflict");
									}
									await transaction.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
									tuple = (Committed: true, OutcomeKnown: true);
								}
								else if (!ownsCharacter)
								{
									await transaction.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
									tuple = (Committed: false, OutcomeKnown: true);
								}
								else
								{
									if (await EconomyOps.ReadByKeyForUpdateAsync(connection, transaction, request.Key + ":debit").ConfigureAwait(continueOnCapturedContext: false) != null)
									{
										throw new InvalidOperationException("Punishment debit exists without purchase receipt");
									}
									IDataProvider dataProvider = MySqlTools.GetDataProvider(MySqlVersion.MySql80, MySqlProvider.MySqlConnector);
									await using (ServerBD db = new ServerBD(new DataOptions().UseTransaction(dataProvider, transaction)))
									{
										await NeptuneEvo.Character.Save.Repository.SaveSql(db, snapshot, markBankDirty: false).ConfigureAwait(continueOnCapturedContext: false);
									}
									EconomyOpRow operation = (await EconomyOps.EnsureInTransaction(connection, transaction, request.Key, "storefront", "punishment", payload, request.Uuid, 0, request.AccountId).ConfigureAwait(continueOnCapturedContext: false)) ?? throw new InvalidOperationException("Punishment purchase receipt missing");
									if (!PunishmentReceiptMatches(operation, request, payload) || operation.Status != "pending")
									{
										throw new InvalidOperationException("Punishment purchase receipt conflict");
									}
									if (!(await AccountCurrencyEngine.TryApplyInTxAsync(connection, transaction, request.Key + ":debit", "storefront", "debit", request.AccountId, AccountCurrency.RubleCoins, -request.Price, payload).ConfigureAwait(continueOnCapturedContext: false)))
									{
										await transaction.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
										tuple = (Committed: false, OutcomeKnown: true);
									}
									else
									{
										await EconomyEffects.EnqueueInTransaction(connection, transaction, operation.Id, "storefront", request.ProjectionKey, JsonConvert.SerializeObject(request), request.Key).ConfigureAwait(continueOnCapturedContext: false);
										if (!(await EconomyOps.MarkStatusInTransaction(connection, transaction, operation.Id, operation.Status, "completed").ConfigureAwait(continueOnCapturedContext: false)))
										{
											throw new InvalidOperationException("Punishment purchase receipt completion failed");
										}
										ct.ThrowIfCancellationRequested();
										commitStarted = true;
										await transaction.CommitAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
										tuple = (Committed: true, OutcomeKnown: true);
									}
								}
							}
							catch
							{
								try
								{
									await transaction.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
								}
								catch
								{
								}
								throw;
							}
						}
						result = tuple;
					}
					catch (Exception ex)
					{
						if (commitStarted)
						{
							result = await ResolvePunishmentAsync(request, snapshot, CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
						}
						else
						{
							Log.Write($"Punishment purchase rejected uuid={request.Uuid} operation={request.Id}: {ex.GetType().Name}");
							result = (Committed: false, OutcomeKnown: true);
						}
					}
				}
				return result;
			}
		}
	}

	public async Task<(bool Committed, bool OutcomeKnown)> ResolvePunishmentAsync(StorefrontPurchase request, CharacterSaveSnapshot snapshot, CancellationToken ct)
	{
		string payload = PunishmentPayload(request, snapshot);
		using (CancellationTokenSource budget = CancellationTokenSource.CreateLinkedTokenSource(ct))
		{
			budget.CancelAfter(TimeSpan.FromSeconds(5.0));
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
						await using (MySqlTransaction transaction = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, budget.Token).ConfigureAwait(continueOnCapturedContext: false))
						{
							await LockPunishmentRecipientAsync(connection, transaction, request, snapshot, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
							EconomyOpRow economyOpRow = await EconomyOps.ReadByKeyForUpdateAsync(connection, transaction, request.Key).ConfigureAwait(continueOnCapturedContext: false);
							bool committed = economyOpRow != null && PunishmentReceiptMatches(economyOpRow, request, payload) && EconomyOps.IsTerminalSuccess(economyOpRow.Status);
							await transaction.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
							tuple = (Committed: committed, OutcomeKnown: true);
						}
						result = tuple;
					}
					return result;
				}
				catch (Exception ex)
				{
					Log.Write($"Punishment purchase confirmation pending uuid={request.Uuid} operation={request.Id}: {ex.GetType().Name}");
					return (Committed: false, OutcomeKnown: false);
				}
			}
		}
	}

	private static string PunishmentPayload(StorefrontPurchase request, CharacterSaveSnapshot snapshot)
	{
		if (request == null || snapshot == null)
		{
			throw new ArgumentNullException((request == null) ? "request" : "snapshot");
		}
		int num = request.Punishment switch
		{
			4 => 350, 
			5 => 250, 
			6 => 750, 
			7 => 150, 
			_ => 0, 
		};
		if (num == 0 || request.Price != num || !Guid.TryParseExact(request.Id, "N", out var _) || request.Uuid <= 0 || request.AccountId <= 0 || snapshot.Uuid != request.Uuid || snapshot.PendingPunishmentOperationId != request.Id || snapshot.PendingPunishmentOverride || snapshot.SkipGender || snapshot.Customization == null || snapshot.Customization.Skip || snapshot.Customization.Uuid != snapshot.Uuid || snapshot.Customization.Gender < 0 || snapshot.Customization.Gender > 1 || snapshot.Gender != ((snapshot.Customization.Gender == 0) ? ((sbyte)1) : ((sbyte)0)) || request.UseTraceCoins || request.PayWithCash || request.Inventory || request.UniqueItem || request.ClearCriminalRecords || request.MilitaryLicense || request.Items.Count != 0 || request.Snaps.Count != 0 || request.Cases.Count != 0 || request.Cash != 0L || request.TraceCoins != 0 || request.Levels != 0 || request.PremiumTier != 0 || request.PremiumDays != 0 || request.GrantedPremiumUntil.HasValue || request.BaseLevel != 0 || request.InventorySlots != 0 || request.NewName.Length != 0 || request.OldName.Length != 0 || (request.Punishment == 4 && (snapshot.Warns < 0 || snapshot.Warns > 2)) || (request.Punishment == 5 && snapshot.Unmute != 0) || (request.Punishment == 6 && (snapshot.Demorgan != 0 || snapshot.Arrest != 0 || !string.IsNullOrEmpty(snapshot.Demorganinfo) || !string.IsNullOrEmpty(snapshot.Arrestinfo))) || (request.Punishment == 7 && snapshot.Ungunban != 0))
		{
			throw new ArgumentException("Invalid punishment purchase snapshot");
		}
		return EconomyOps.NormalizePayloadJson(JsonConvert.SerializeObject(new
		{
			Purchase = request,
			Snapshot = snapshot
		}));
	}

	private static bool PunishmentReceiptMatches(EconomyOpRow receipt, StorefrontPurchase request, string payload)
	{
		if (receipt.ActorUuid == request.Uuid && receipt.Domain == "storefront" && receipt.OpType == "punishment")
		{
			return string.Equals(receipt.PayloadHash, EconomyOps.HashPayload(payload), StringComparison.Ordinal);
		}
		return false;
	}

	internal static byte CompletedPunishment(EconomyOpRow? receipt, int uuid, string operationId)
	{
		if (receipt == null || receipt.ActorUuid != uuid || receipt.OpKey != "storefront:purchase:" + operationId || receipt.Domain != "storefront" || receipt.OpType != "punishment" || !EconomyOps.IsTerminalSuccess(receipt.Status) || receipt.PayloadJson == null || receipt.PayloadHash != EconomyOps.HashPayload(EconomyOps.NormalizePayloadJson(receipt.PayloadJson)))
		{
			return 0;
		}
		StorefrontPurchase storefrontPurchase = JObject.Parse(receipt.PayloadJson)["Purchase"]?.ToObject<StorefrontPurchase>();
		if (storefrontPurchase == null || storefrontPurchase.Uuid != uuid || !(storefrontPurchase.Id == operationId) || storefrontPurchase.Punishment < 4 || storefrontPurchase.Punishment > 7)
		{
			return 0;
		}
		return storefrontPurchase.Punishment;
	}

	private static async Task<bool> LockPunishmentRecipientAsync(MySqlConnection connection, MySqlTransaction transaction, StorefrontPurchase request, CharacterSaveSnapshot snapshot, CancellationToken ct)
	{
		bool validCharacter = false;
		await using (MySqlCommand character = new MySqlCommand("SELECT bank FROM characters WHERE uuid=@uuid FOR UPDATE", connection, transaction))
		{
			character.Parameters.AddWithValue("@uuid", request.Uuid);
			object obj = await character.ExecuteScalarAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
			validCharacter = obj != null && (snapshot.Bank <= 0 || (obj != DBNull.Value && Convert.ToInt32(obj) == snapshot.Bank));
		}
		bool result;
		await using (MySqlCommand account = new MySqlCommand("SELECT character1,character2,character3 FROM accounts WHERE id=@account FOR UPDATE", connection, transaction))
		{
			account.Parameters.AddWithValue("@account", request.AccountId);
			bool flag;
			await using (MySqlDataReader rows = await account.ExecuteReaderAsync(ct).ConfigureAwait(continueOnCapturedContext: false))
			{
				flag = await rows.ReadAsync(ct).ConfigureAwait(continueOnCapturedContext: false) && validCharacter && ((!rows.IsDBNull(0) && rows.GetInt32(0) == request.Uuid) || (!rows.IsDBNull(1) && rows.GetInt32(1) == request.Uuid) || (!rows.IsDBNull(2) && rows.GetInt32(2) == request.Uuid));
			}
			result = flag;
		}
		return result;
	}

	private static bool ValidUniqueItem(StorefrontItem item)
	{
		if (item.Id == 271)
		{
			if (int.TryParse(item.Data, out var result) && result > 0 && result <= 999999999)
			{
				return result.ToString(CultureInfo.InvariantCulture) == item.Data;
			}
			return false;
		}
		if (item.Id == 272)
		{
			return Regex.IsMatch(item.Data, "^[A-Z0-9]{1,8}$");
		}
		return false;
	}
}
