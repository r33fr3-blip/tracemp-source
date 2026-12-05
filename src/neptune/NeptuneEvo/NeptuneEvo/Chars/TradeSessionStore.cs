using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MySqlConnector;
using NeptuneEvo.Core;
using NeptuneEvo.Handles;
using NeptuneEvo.Utils;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Redage.SDK;
using Redage.SDK.Models;

namespace NeptuneEvo.Chars;

public static class TradeSessionStore
{
	internal sealed class TradeParticipantState
	{
		[JsonProperty("token_hash")]
		public string? TokenHash;

		[JsonProperty("token_expires_at")]
		public DateTime? TokenExpiresAt;

		[JsonProperty("token_consumed_at")]
		public DateTime? TokenConsumedAt;

		[JsonProperty("confirmed_offer_seq")]
		public int? ConfirmedOfferSeq;

		[JsonProperty("confirmed_at")]
		public DateTime? ConfirmedAt;

		[JsonProperty("active")]
		public bool Active = true;
	}

	internal sealed class TradeOfferEntry
	{
		[JsonProperty("seq")]
		public int Seq;

		[JsonProperty("owner")]
		public int Owner;

		[JsonProperty("action")]
		public string Action = "";

		[JsonProperty("slot")]
		public int Slot;

		[JsonProperty("sql_id")]
		public int? SqlId;

		[JsonProperty("item_id")]
		public short? ItemId;

		[JsonProperty("count")]
		public int Count;

		[JsonProperty("location")]
		public string? Location;

		[JsonProperty("source_slot")]
		public int SourceSlot;

		[JsonProperty("amount")]
		public long Amount;
	}

	internal sealed class TradePayload
	{
		[JsonProperty("first_uuid")]
		public int FirstUuid;

		[JsonProperty("second_uuid")]
		public int SecondUuid;

		[JsonProperty("participants")]
		public Dictionary<string, TradeParticipantState> Participants = new Dictionary<string, TradeParticipantState>();

		[JsonProperty("offers")]
		public List<TradeOfferEntry> Offers = new List<TradeOfferEntry>();
	}

	internal sealed class SessionHeader
	{
		public long Id;

		public string Status = "";

		public int OfferSeq;

		public int FirstUuid;

		public int SecondUuid;

		public DateTime ExpiresAt;

		public string? ResultJson;

		public TradePayload Payload = new TradePayload();
	}

	public const string StatusOpen = "open";

	public const string StatusCommitted = "committed";

	public const string StatusProjected = "projected";

	public const string StatusCompleted = "completed";

	public const string StatusCancelled = "cancelled";

	public const string StatusExpired = "expired";

	public const string EffectTypeMoney = "money";

	public const string EffectTypeItems = "items";

	public const string EffectTypeSideEffectsFirst = "side_effects_first";

	public const string EffectTypeSideEffectsSecond = "side_effects_second";

	public static readonly string AnyOpenTradeSideEffectSql = "(" + OpenSideEffectLegSql("side_effects_first") + " OR " + OpenSideEffectLegSql("side_effects_second") + ")";

	public static readonly string OpenTradeSideEffectsSql = "(`domain`='trade' AND `result_json` IS NOT NULL AND " + AnyOpenTradeSideEffectSql + ")";

	public const string OpDomain = "trade";

	public const string OpType = "session";

	private const string ActiveKey = "active";

	private const string EffectQueued = "claimed";

	public static readonly TimeSpan SessionTtl = TimeSpan.FromMinutes(10.0);

	public static readonly TimeSpan ConfirmTokenTtl = TimeSpan.FromMinutes(2.0);

	public static readonly TimeSpan SideEffectClaimLease = TimeSpan.FromSeconds(30.0);

	private const int SideEffectReclaimWarnEveryPages = 32;

	private const int SideEffectReclaimPagesPerCall = 32;

	private static readonly nLog Log = new nLog("Chars.TradeSessionStore");

	private static int _ticketSeq;

	private static int _expiryStarted;

	private static int _expiryRunning;

	public static string OpenSideEffectLegSql(string effectType)
	{
		return "(JSON_CONTAINS_PATH(`result_json`,'one','$.sideEffects." + effectType + "') AND COALESCE(JSON_UNQUOTE(JSON_EXTRACT(`result_json`,'$.sideEffects." + effectType + ".applied')),'false') NOT IN ('true','1') AND COALESCE(JSON_UNQUOTE(JSON_EXTRACT(`result_json`,'$.sideEffects." + effectType + ".status')),'') NOT IN ('applied','failed') AND NULLIF(TRIM(JSON_UNQUOTE(JSON_EXTRACT(`result_json`,'$.sideEffects." + effectType + ".payload'))),'') IS NOT NULL)";
	}

	private static TradePayload ParsePayload(string? json)
	{
		if (string.IsNullOrWhiteSpace(json))
		{
			return new TradePayload();
		}
		try
		{
			return JsonConvert.DeserializeObject<TradePayload>(json) ?? new TradePayload();
		}
		catch
		{
			return new TradePayload();
		}
	}

	private static TradeParticipantState? FindParticipant(TradePayload payload, int uuid)
	{
		if (!payload.Participants.TryGetValue(uuid.ToString(), out TradeParticipantState value))
		{
			return null;
		}
		return value;
	}

	private static async Task WritePayloadInTxAsync(MySqlConnection connection, MySqlTransaction tx, long sessionId, TradePayload payload, DateTime now)
	{
		string text = JsonConvert.SerializeObject(payload);
		await using MySqlCommand cmd = new MySqlCommand("UPDATE `economy_ops` SET `payload_json`=@p, `payload_hash`=@h, `updated_at`=@now WHERE `id`=@s", connection, tx);
		cmd.Parameters.AddWithValue("@p", text);
		cmd.Parameters.AddWithValue("@h", EconomyOps.HashPayload(text));
		cmd.Parameters.AddWithValue("@now", now);
		cmd.Parameters.AddWithValue("@s", sessionId);
		await cmd.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static void StartExpiryWorker()
	{
		if (Interlocked.Exchange(ref _expiryStarted, 1) != 0)
		{
			return;
		}
		Timers.Start("tradeSessionExpiry", 30000, () =>
		{
			if (!WorldBootGate.ShouldPauseBackgroundWorkers && Interlocked.CompareExchange(ref _expiryRunning, 1, 0) == 0 && Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				try
				{
					await ExpireStaleAsync(100, ct).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch (OperationCanceledException) when (ct.IsCancellationRequested)
				{
				}
				catch (Exception arg)
				{
					Log.Write($"ExpireStaleAsync Exception: {arg}");
				}
				finally
				{
					Interlocked.Exchange(ref _expiryRunning, 0);
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "StartExpiryWorker", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\TradeSessionStore.cs", 182) != TaskQueueAdmitResult.Accepted)
			{
				Interlocked.Exchange(ref _expiryRunning, 0);
				Log.Write("TradeSessionStore admit rejected");
			}
		});
	}

	public static async Task ResyncOnLoginAsync(int uuid)
	{
		if (uuid <= 0)
		{
			return;
		}
		List<(long Id, string Status)> pending = new List<(long, string)>();
		try
		{
			await using MySqlConnection connection = await OpenConnectionAsync().ConfigureAwait(continueOnCapturedContext: false);
			await using MySqlCommand cmd = new MySqlCommand("SELECT `id`,`status` FROM `economy_ops` WHERE `domain`='trade' AND (`actor_uuid`=@u OR `peer_uuid`=@u) AND `status` IN ('open','committed','projected') ORDER BY `id` DESC LIMIT 16", connection);
			cmd.Parameters.AddWithValue("@u", uuid);
			await using MySqlDataReader reader = await cmd.ExecuteReaderAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			while (await reader.ReadAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
			{
				pending.Add((Convert.ToInt64(reader.GetValue(0)), reader.GetString(1)));
			}
		}
		catch (Exception arg)
		{
			Log.Write($"ResyncOnLoginAsync read Exception: {arg}");
			return;
		}
		foreach (var (id, a) in pending)
		{
			try
			{
				if (!string.Equals(a, "open", StringComparison.Ordinal))
				{
					await MarkProjectedAsync(id).ConfigureAwait(continueOnCapturedContext: false);
				}
				else
				{
					await CancelAsync(id, "reconnect").ConfigureAwait(continueOnCapturedContext: false);
				}
			}
			catch (Exception arg2)
			{
				Log.Write($"ResyncOnLoginAsync session={id} Exception: {arg2}");
			}
		}
	}

	public static string SessionGate(long sessionId)
	{
		return $"trade:{sessionId}";
	}

	public static bool IsTerminal(string status)
	{
		if (!string.Equals(status, "committed", StringComparison.Ordinal) && !string.Equals(status, "projected", StringComparison.Ordinal) && !string.Equals(status, "completed", StringComparison.Ordinal) && !string.Equals(status, "cancelled", StringComparison.Ordinal))
		{
			return string.Equals(status, "expired", StringComparison.Ordinal);
		}
		return true;
	}

	public static bool IsCommitted(string status)
	{
		if (!string.Equals(status, "committed", StringComparison.Ordinal) && !string.Equals(status, "projected", StringComparison.Ordinal))
		{
			return string.Equals(status, "completed", StringComparison.Ordinal);
		}
		return true;
	}

	public static async Task<long> OpenSessionAsync(int firstUuid, int secondUuid)
	{
		if (firstUuid <= 0 || secondUuid <= 0 || firstUuid == secondUuid)
		{
			return 0L;
		}
		int low = Math.Min(firstUuid, secondUuid);
		int high = Math.Max(firstUuid, secondUuid);
		return await EconomyWriteCoordinator.RunAsync(new string[2]
		{
			EconomyWriteCoordinator.Character(low),
			EconomyWriteCoordinator.Character(high)
		}, async () =>
		{
			long result;
			await using (MySqlConnection connection = await OpenConnectionAsync().ConfigureAwait(continueOnCapturedContext: false))
			{
				long num2;
				await using (MySqlTransaction tx = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
				{
					try
					{
						DateTime now = ServerTime.NowMsk;
						await ReleaseNonSessionTradeLocksInTxAsync(connection, tx, low, high, now).ConfigureAwait(continueOnCapturedContext: false);
						await TerminateActiveForParticipantInTxAsync(connection, tx, low, "cancelled", "superseded").ConfigureAwait(continueOnCapturedContext: false);
						await TerminateActiveForParticipantInTxAsync(connection, tx, high, "cancelled", "superseded").ConfigureAwait(continueOnCapturedContext: false);
						int num = Interlocked.Increment(ref _ticketSeq);
						string value = EconomyOperationKeys.ForAttempt("trade", "session", low, high.ToString(), $"t{num}:{now.Ticks}");
						string text = JsonConvert.SerializeObject(new TradePayload
						{
							FirstUuid = low,
							SecondUuid = high,
							Participants = 
							{
								[low.ToString()] = new TradeParticipantState(),
								[high.ToString()] = new TradeParticipantState()
							}
						});
						long sessionId;
						await using (MySqlCommand insert = new MySqlCommand("INSERT INTO `economy_ops` (`op_key`,`domain`,`op_type`,`status`,`active_key`,`actor_uuid`,`peer_uuid`,`external_id`,`revision`,`payload_hash`,`payload_json`,`created_at`,`updated_at`,`expires_at`) VALUES (@k,@dm,@ot,'open',@ak,@a,@b,@a,0,@h,@p,@now,@now,@exp)", connection, tx))
						{
							insert.Parameters.AddWithValue("@k", value);
							insert.Parameters.AddWithValue("@dm", "trade");
							insert.Parameters.AddWithValue("@ot", "session");
							insert.Parameters.AddWithValue("@ak", "active");
							insert.Parameters.AddWithValue("@a", low);
							insert.Parameters.AddWithValue("@b", high);
							insert.Parameters.AddWithValue("@h", EconomyOps.HashPayload(text));
							insert.Parameters.AddWithValue("@p", text);
							insert.Parameters.AddWithValue("@now", now);
							insert.Parameters.AddWithValue("@exp", now.Add(SessionTtl));
							await insert.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
							sessionId = insert.LastInsertedId;
						}
						if (sessionId <= 0)
						{
							await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
							num2 = 0L;
						}
						else
						{
							await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
							num2 = sessionId;
						}
					}
					catch (MySqlException ex) when (ex.Number == 1062)
					{
						try
						{
							await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
						}
						catch
						{
						}
						num2 = 0L;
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
				result = num2;
			}
			return result;
		}).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static async Task<int> AppendItemOfferAsync(long sessionId, int ownerUuid, int offerSlot, int sqlId, short itemId, int count, string sourceLocation, int sourceSlot)
	{
		try
		{
			if (sqlId <= 0 || count <= 0 || offerSlot < 0)
			{
				return 0;
			}
			return await AppendOfferAsync(sessionId, ownerUuid, "add_item", offerSlot, sqlId, itemId, count, sourceLocation, sourceSlot, 0L).ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (Exception arg)
		{
			Log.Write($"AppendItemOfferAsync Exception: {arg}");
			return 0;
		}
	}

	public static async Task<int> AppendRemoveItemOfferAsync(long sessionId, int ownerUuid, int offerSlot, int sqlId)
	{
		try
		{
			if (sqlId <= 0)
			{
				return 0;
			}
			return await AppendOfferAsync(sessionId, ownerUuid, "remove_item", offerSlot, sqlId, null, 0, null, -1, 0L).ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (Exception arg)
		{
			Log.Write($"AppendRemoveItemOfferAsync Exception: {arg}");
			return 0;
		}
	}

	public static async Task<int> AppendMoneyOfferAsync(long sessionId, int ownerUuid, long amount)
	{
		try
		{
			if (amount < 0)
			{
				return 0;
			}
			return await AppendOfferAsync(sessionId, ownerUuid, "set_money", -1, null, null, 0, null, -1, amount).ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (Exception arg)
		{
			Log.Write($"AppendMoneyOfferAsync Exception: {arg}");
			return 0;
		}
	}

	private static async Task<int> AppendOfferAsync(long sessionId, int ownerUuid, string action, int offerSlot, int? sqlId, short? itemId, int count, string? sourceLocation, int sourceSlot, long amount)
	{
		if (sessionId <= 0 || ownerUuid <= 0)
		{
			return 0;
		}
		return await EconomyWriteCoordinator.RunAsync(new string[1] { SessionGate(sessionId) }, async () =>
		{
			int result;
			await using (MySqlConnection connection = await OpenConnectionAsync().ConfigureAwait(continueOnCapturedContext: false))
			{
				int num;
				await using (MySqlTransaction tx = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
				{
					try
					{
						SessionHeader sessionHeader = await ReadSessionForUpdateAsync(connection, tx, sessionId).ConfigureAwait(continueOnCapturedContext: false);
						int num2;
						if (sessionHeader == null || !string.Equals(sessionHeader.Status, "open", StringComparison.Ordinal) || (sessionHeader.FirstUuid != ownerUuid && sessionHeader.SecondUuid != ownerUuid))
						{
							await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
							num = 0;
						}
						else
						{
							DateTime nowMsk = ServerTime.NowMsk;
							if (sessionHeader.ExpiresAt < nowMsk)
							{
								await TerminateInTxAsync(connection, tx, sessionId, "expired", "expired").ConfigureAwait(continueOnCapturedContext: false);
								await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
								num = 0;
							}
							else
							{
								int nextSeq = sessionHeader.OfferSeq + 1;
								TradePayload payload = sessionHeader.Payload;
								payload.Offers.Add(new TradeOfferEntry
								{
									Seq = nextSeq,
									Owner = ownerUuid,
									Action = action,
									Slot = offerSlot,
									SqlId = sqlId,
									ItemId = itemId,
									Count = count,
									Location = sourceLocation,
									SourceSlot = sourceSlot,
									Amount = amount
								});
								RevokeConfirmations(payload, null);
								string text = JsonConvert.SerializeObject(payload);
								await using (MySqlCommand bump = new MySqlCommand("UPDATE `economy_ops` SET `revision`=@seq, `payload_json`=@p, `payload_hash`=@h, `updated_at`=@now, `expires_at`=@exp WHERE `id`=@s AND `status`='open' AND `revision`=@prev", connection, tx))
								{
									bump.Parameters.AddWithValue("@seq", nextSeq);
									bump.Parameters.AddWithValue("@p", text);
									bump.Parameters.AddWithValue("@h", EconomyOps.HashPayload(text));
									bump.Parameters.AddWithValue("@now", nowMsk);
									bump.Parameters.AddWithValue("@exp", nowMsk.Add(SessionTtl));
									bump.Parameters.AddWithValue("@s", sessionId);
									bump.Parameters.AddWithValue("@prev", sessionHeader.OfferSeq);
									if (await bump.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false) != 1)
									{
										await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
										num2 = 0;
										goto IL_07a4;
									}
								}
								await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
								num = nextSeq;
							}
						}
						goto end_IL_01d2;
						IL_07a4:
						num = num2;
						end_IL_01d2:;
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
		}).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static async Task<string?> IssueConfirmTokenAsync(long sessionId, int participantUuid)
	{
		if (sessionId <= 0 || participantUuid <= 0)
		{
			return null;
		}
		return await EconomyWriteCoordinator.RunAsync(new string[1] { SessionGate(sessionId) }, async () =>
		{
			string result;
			await using (MySqlConnection connection = await OpenConnectionAsync().ConfigureAwait(continueOnCapturedContext: false))
			{
				string text;
				await using (MySqlTransaction tx = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
				{
					try
					{
						SessionHeader sessionHeader = await ReadSessionForUpdateAsync(connection, tx, sessionId).ConfigureAwait(continueOnCapturedContext: false);
						if (sessionHeader == null || !string.Equals(sessionHeader.Status, "open", StringComparison.Ordinal) || (sessionHeader.FirstUuid != participantUuid && sessionHeader.SecondUuid != participantUuid))
						{
							await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
							text = null;
						}
						else
						{
							DateTime nowMsk = ServerTime.NowMsk;
							if (sessionHeader.ExpiresAt < nowMsk)
							{
								await TerminateInTxAsync(connection, tx, sessionId, "expired", "expired").ConfigureAwait(continueOnCapturedContext: false);
								await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
								text = null;
							}
							else
							{
								TradeParticipantState tradeParticipantState = FindParticipant(sessionHeader.Payload, participantUuid);
								if (tradeParticipantState == null || !tradeParticipantState.Active || tradeParticipantState.TokenConsumedAt.HasValue)
								{
									await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
									text = null;
								}
								else
								{
									string rawToken = Guid.NewGuid().ToString("N");
									tradeParticipantState.TokenHash = EconomyOps.HashPayload(rawToken);
									tradeParticipantState.TokenExpiresAt = nowMsk.Add(ConfirmTokenTtl);
									tradeParticipantState.TokenConsumedAt = null;
									tradeParticipantState.ConfirmedOfferSeq = sessionHeader.OfferSeq;
									tradeParticipantState.ConfirmedAt = nowMsk;
									await WritePayloadInTxAsync(connection, tx, sessionId, sessionHeader.Payload, nowMsk).ConfigureAwait(continueOnCapturedContext: false);
									await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
									text = rawToken;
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
				result = text;
			}
			return result;
		}).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static async Task<bool> RevokeConfirmationAsync(long sessionId, int participantUuid)
	{
		if (sessionId <= 0 || participantUuid <= 0)
		{
			return false;
		}
		return await EconomyWriteCoordinator.RunAsync(new string[1] { SessionGate(sessionId) }, async () =>
		{
			bool result;
			await using (MySqlConnection connection = await OpenConnectionAsync().ConfigureAwait(continueOnCapturedContext: false))
			{
				bool flag;
				await using (MySqlTransaction tx = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
				{
					try
					{
						SessionHeader sessionHeader = await ReadSessionForUpdateAsync(connection, tx, sessionId).ConfigureAwait(continueOnCapturedContext: false);
						if (sessionHeader == null || !string.Equals(sessionHeader.Status, "open", StringComparison.Ordinal))
						{
							await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
							flag = false;
						}
						else
						{
							RevokeConfirmations(sessionHeader.Payload, participantUuid);
							await WritePayloadInTxAsync(connection, tx, sessionId, sessionHeader.Payload, ServerTime.NowMsk).ConfigureAwait(continueOnCapturedContext: false);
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
		}).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static void RevokeConfirmations(TradePayload payload, int? participantUuid)
	{
		foreach (KeyValuePair<string, TradeParticipantState> participant in payload.Participants)
		{
			if (!participantUuid.HasValue || string.Equals(participant.Key, participantUuid.Value.ToString(), StringComparison.Ordinal))
			{
				TradeParticipantState value = participant.Value;
				if (value != null && !value.TokenConsumedAt.HasValue)
				{
					value.TokenHash = null;
					value.TokenExpiresAt = null;
					value.ConfirmedOfferSeq = null;
					value.ConfirmedAt = null;
				}
			}
		}
	}

	public static async Task<TradeCommitGate> BeginCommitInTxAsync(MySqlConnection connection, MySqlTransaction tx, long sessionId, int firstUuid, string firstToken, int secondUuid, string secondToken)
	{
		if (sessionId <= 0 || firstUuid <= 0 || secondUuid <= 0 || firstUuid == secondUuid)
		{
			return TradeCommitGate.Fail("bad_arguments");
		}
		if (string.IsNullOrWhiteSpace(firstToken) || string.IsNullOrWhiteSpace(secondToken))
		{
			return TradeCommitGate.Fail("missing_token");
		}
		SessionHeader header = await ReadSessionForUpdateAsync(connection, tx, sessionId).ConfigureAwait(continueOnCapturedContext: false);
		if (header == null)
		{
			return TradeCommitGate.Fail("missing_session");
		}
		if ((header.FirstUuid != firstUuid && header.SecondUuid != firstUuid) || (header.FirstUuid != secondUuid && header.SecondUuid != secondUuid))
		{
			return TradeCommitGate.Fail("participant_mismatch");
		}
		string text = EconomyOps.HashPayload(firstToken);
		string text2 = EconomyOps.HashPayload(secondToken);
		if (IsCommitted(header.Status))
		{
			TradeParticipantState tradeParticipantState = FindParticipant(header.Payload, firstUuid);
			TradeParticipantState tradeParticipantState2 = FindParticipant(header.Payload, secondUuid);
			if (tradeParticipantState == null || tradeParticipantState2 == null || !string.Equals(tradeParticipantState.TokenHash, text, StringComparison.Ordinal) || !string.Equals(tradeParticipantState2.TokenHash, text2, StringComparison.Ordinal))
			{
				return TradeCommitGate.Fail("token_mismatch");
			}
			return new TradeCommitGate
			{
				Ok = true,
				Replayed = true,
				ResultJson = header.ResultJson
			};
		}
		if (!string.Equals(header.Status, "open", StringComparison.Ordinal))
		{
			return TradeCommitGate.Fail(header.Status);
		}
		DateTime nowMsk = ServerTime.NowMsk;
		if (header.ExpiresAt < nowMsk)
		{
			await TerminateInTxAsync(connection, tx, sessionId, "expired", "expired").ConfigureAwait(continueOnCapturedContext: false);
			return TradeCommitGate.Fail("expired");
		}
		TradeParticipantState tradeParticipantState3 = FindParticipant(header.Payload, firstUuid);
		TradeParticipantState tradeParticipantState4 = FindParticipant(header.Payload, secondUuid);
		string firstError = ValidateConfirmation(tradeParticipantState3, text, header.OfferSeq, nowMsk);
		string secondError = ValidateConfirmation(tradeParticipantState4, text2, header.OfferSeq, nowMsk);
		if (firstError != null || secondError != null)
		{
			await CountConfirmAttemptInTxAsync(connection, tx, sessionId).ConfigureAwait(continueOnCapturedContext: false);
			return TradeCommitGate.Fail(firstError ?? secondError);
		}
		tradeParticipantState3.TokenConsumedAt = nowMsk;
		tradeParticipantState4.TokenConsumedAt = nowMsk;
		await WritePayloadInTxAsync(connection, tx, sessionId, header.Payload, nowMsk).ConfigureAwait(continueOnCapturedContext: false);
		TradeSessionSnapshot snapshot = BuildSnapshot(header);
		return new TradeCommitGate
		{
			Ok = true,
			Snapshot = snapshot
		};
	}

	public static async Task CompleteCommitInTxAsync(MySqlConnection connection, MySqlTransaction tx, long sessionId, string? moneyPayloadJson, string? itemsPayloadJson, string resultJson, string? sideEffectsFirstPayloadJson = null, string? sideEffectsSecondPayloadJson = null)
	{
		DateTime now = ServerTime.NowMsk;
		if (!string.IsNullOrEmpty(moneyPayloadJson))
		{
			await InsertEffectInTxAsync(connection, tx, sessionId, "money", moneyPayloadJson, now).ConfigureAwait(continueOnCapturedContext: false);
		}
		if (!string.IsNullOrEmpty(itemsPayloadJson))
		{
			await InsertEffectInTxAsync(connection, tx, sessionId, "items", itemsPayloadJson, now).ConfigureAwait(continueOnCapturedContext: false);
		}
		if (!string.IsNullOrEmpty(sideEffectsFirstPayloadJson))
		{
			await InsertEffectInTxAsync(connection, tx, sessionId, "side_effects_first", sideEffectsFirstPayloadJson, now).ConfigureAwait(continueOnCapturedContext: false);
		}
		if (!string.IsNullOrEmpty(sideEffectsSecondPayloadJson))
		{
			await InsertEffectInTxAsync(connection, tx, sessionId, "side_effects_second", sideEffectsSecondPayloadJson, now).ConfigureAwait(continueOnCapturedContext: false);
		}
		resultJson = SeedSideEffectsInResultJson(resultJson, sideEffectsFirstPayloadJson, sideEffectsSecondPayloadJson);
		await using MySqlCommand commit = new MySqlCommand("UPDATE `economy_ops` SET `status`='committed', `result_json`=@rj, `active_key`=NULL, `updated_at`=@now, `committed_at`=@now WHERE `id`=@s AND `status`='open'", connection, tx);
		commit.Parameters.AddWithValue("@rj", resultJson);
		commit.Parameters.AddWithValue("@now", now);
		commit.Parameters.AddWithValue("@s", sessionId);
		if (await commit.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false) != 1)
		{
			throw new InvalidOperationException("trade_session_commit_race");
		}
	}

	private static string SeedSideEffectsInResultJson(string resultJson, string? sideEffectsFirstPayloadJson, string? sideEffectsSecondPayloadJson)
	{
		JObject jObject;
		try
		{
			jObject = (string.IsNullOrWhiteSpace(resultJson) ? new JObject() : JObject.Parse(resultJson));
		}
		catch
		{
			jObject = new JObject();
		}
		JObject jObject2 = (jObject["sideEffects"] as JObject) ?? new JObject();
		if (!string.IsNullOrEmpty(sideEffectsFirstPayloadJson))
		{
			JObject jObject3 = (jObject2["side_effects_first"] as JObject) ?? new JObject();
			jObject3["status"] = "queued";
			jObject3["applied"] = false;
			jObject3["payload"] = sideEffectsFirstPayloadJson;
			jObject2["side_effects_first"] = jObject3;
		}
		if (!string.IsNullOrEmpty(sideEffectsSecondPayloadJson))
		{
			JObject jObject4 = (jObject2["side_effects_second"] as JObject) ?? new JObject();
			jObject4["status"] = "queued";
			jObject4["applied"] = false;
			jObject4["payload"] = sideEffectsSecondPayloadJson;
			jObject2["side_effects_second"] = jObject4;
		}
		jObject["sideEffects"] = jObject2;
		return jObject.ToString(Formatting.None);
	}

	public static async Task MarkProjectedAsync(long sessionId)
	{
		if (sessionId <= 0)
		{
			return;
		}
		DateTime now = ServerTime.NowMsk;
		await using MySqlConnection connection = await OpenConnectionAsync().ConfigureAwait(continueOnCapturedContext: false);
		int firstUuid = 0;
		int secondUuid = 0;
		string resultJson = null;
		await using (MySqlCommand read = new MySqlCommand("SELECT `actor_uuid`,`peer_uuid`,`result_json` FROM `economy_ops` WHERE `id`=@s AND `domain`='trade' LIMIT 1", connection))
		{
			read.Parameters.AddWithValue("@s", sessionId);
			await using MySqlDataReader reader = await read.ExecuteReaderAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			if (await reader.ReadAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
			{
				firstUuid = Convert.ToInt32(reader.GetValue(0));
				secondUuid = Convert.ToInt32(reader.GetValue(1));
				resultJson = (reader.IsDBNull(2) ? null : reader.GetString(2));
				goto IL_0433;
			}
		}
		return;
		IL_0433:
		await using MySqlCommand cmd = new MySqlCommand("UPDATE `economy_ops` SET `status`='projected', `updated_at`=@now WHERE `id`=@s AND `status`='committed';UPDATE `economy_effects` SET `status`='applied', `applied_at`=@now WHERE `op_id`=@s AND `status`='claimed' AND `effect_type` IN ('money','items');UPDATE `economy_ops` SET `status`='completed', `completed_at`=@now, `updated_at`=@now WHERE `id`=@s AND `status`='projected'", connection);
		cmd.Parameters.AddWithValue("@now", now);
		cmd.Parameters.AddWithValue("@s", sessionId);
		await cmd.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
		await HydrateProjectedSessionAsync(sessionId, firstUuid, secondUuid, resultJson).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static async Task HydrateProjectedSessionAsync(long sessionId, int firstUuid, int secondUuid, string? resultJson)
	{
		if (sessionId <= 0 || firstUuid <= 0 || secondUuid <= 0)
		{
			return;
		}
		long? firstMoney = null;
		long? secondMoney = null;
		if (!string.IsNullOrWhiteSpace(resultJson))
		{
			try
			{
				if (JObject.Parse(resultJson)["money"] is JObject { Count: >0 } jObject)
				{
					if (jObject.TryGetValue(firstUuid.ToString(), out JToken value) && value != null && value.Type != JTokenType.Null)
					{
						firstMoney = value.ToObject<long>();
					}
					if (jObject.TryGetValue(secondUuid.ToString(), out JToken value2) && value2 != null && value2.Type != JTokenType.Null)
					{
						secondMoney = value2.ToObject<long>();
					}
				}
			}
			catch (Exception ex)
			{
				Log.Write("HydrateProjectedSessionAsync parse Exception: " + ex.Message);
			}
		}
		if (firstMoney.HasValue || secondMoney.HasValue)
		{
			bool moneyAcked = false;
			await using (MySqlConnection connection = await OpenConnectionAsync().ConfigureAwait(continueOnCapturedContext: false))
			{
				await using MySqlCommand statusCmd = new MySqlCommand("SELECT `status` FROM `economy_ops` WHERE `id`=@s AND `domain`='trade' LIMIT 1", connection);
				statusCmd.Parameters.AddWithValue("@s", sessionId);
				object obj = await statusCmd.ExecuteScalarAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
				string a = ((obj == null || obj == DBNull.Value) ? null : Convert.ToString(obj));
				moneyAcked = string.Equals(a, "projected", StringComparison.Ordinal) || string.Equals(a, "completed", StringComparison.Ordinal) || string.Equals(a, "committed", StringComparison.Ordinal);
			}
			if (!moneyAcked)
			{
				firstMoney = null;
				secondMoney = null;
			}
		}
		Repository.ForceReloadLocation($"char_{firstUuid}");
		Repository.ForceReloadLocation($"char_{secondUuid}");
		int uuid = Math.Min(firstUuid, secondUuid);
		int uuid2 = Math.Max(firstUuid, secondUuid);
		await EconomyWriteCoordinator.RunAsync(new string[2]
		{
			EconomyWriteCoordinator.Character(uuid),
			EconomyWriteCoordinator.Character(uuid2)
		}, async () =>
		{
			await Trigger.RunOnMainThreadAsync(() =>
			{
				if (firstMoney.HasValue)
				{
					EconomyRamProjection.SyncMoneyFromSqlHeld(firstUuid, firstMoney.Value);
				}
				if (secondMoney.HasValue)
				{
					EconomyRamProjection.SyncMoneyFromSqlHeld(secondUuid, secondMoney.Value);
				}
				ExtPlayer playerByUUID = Main.GetPlayerByUUID(firstUuid);
				if (playerByUUID != null && Main.SafeEntityExists(playerByUUID))
				{
					Repository.LoadCharItemsData(playerByUUID);
				}
				ExtPlayer playerByUUID2 = Main.GetPlayerByUUID(secondUuid);
				if (playerByUUID2 != null && Main.SafeEntityExists(playerByUUID2))
				{
					Repository.LoadCharItemsData(playerByUUID2);
				}
			}, "HydrateProjectedSessionAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\TradeSessionStore.cs", 823).ConfigureAwait(continueOnCapturedContext: false);
			return true;
		}).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static bool LegsMatchOffers(TradeSessionSnapshot snapshot, IReadOnlyList<ItemLedger.TradeTransferLeg> legs, int firstUuid, int secondUuid)
	{
		if (snapshot == null || legs == null)
		{
			return false;
		}
		if (snapshot.Items.Count != legs.Count)
		{
			return false;
		}
		Dictionary<int, ItemLedger.TradeTransferLeg> dictionary = new Dictionary<int, ItemLedger.TradeTransferLeg>(legs.Count);
		foreach (ItemLedger.TradeTransferLeg leg in legs)
		{
			if (leg.ExpectedSqlId <= 0 || dictionary.ContainsKey(leg.ExpectedSqlId))
			{
				return false;
			}
			dictionary[leg.ExpectedSqlId] = leg;
		}
		foreach (TradeOfferState item in snapshot.Items)
		{
			if (!dictionary.TryGetValue(item.SqlId, out var value))
			{
				return false;
			}
			if (value.ExpectedCount != item.Count)
			{
				return false;
			}
			if (item.OwnerUuid != firstUuid && item.OwnerUuid != secondUuid)
			{
				return false;
			}
			int num = ((item.OwnerUuid == firstUuid) ? secondUuid : firstUuid);
			if (!string.Equals(value.TargetDataId, $"char_{num}", StringComparison.Ordinal))
			{
				return false;
			}
		}
		return true;
	}

	private static string? ValidateConfirmation(TradeParticipantState? row, string expectedHash, int offerSeq, DateTime now)
	{
		if (row == null)
		{
			return "missing_participant";
		}
		if (!row.Active)
		{
			return "participant_inactive";
		}
		if (row.TokenConsumedAt.HasValue)
		{
			return "token_consumed";
		}
		if (string.IsNullOrEmpty(row.TokenHash) || !string.Equals(row.TokenHash, expectedHash, StringComparison.Ordinal))
		{
			return "token_mismatch";
		}
		if (!row.TokenExpiresAt.HasValue || row.TokenExpiresAt.Value < now)
		{
			return "token_expired";
		}
		if (!row.ConfirmedOfferSeq.HasValue || row.ConfirmedOfferSeq.Value != offerSeq)
		{
			return "offer_drift";
		}
		return null;
	}

	private static async Task CountConfirmAttemptInTxAsync(MySqlConnection connection, MySqlTransaction tx, long sessionId)
	{
		await using MySqlCommand cmd = new MySqlCommand("UPDATE `economy_ops` SET `confirm_attempts`=`confirm_attempts`+1, `updated_at`=@now WHERE `id`=@s", connection, tx);
		cmd.Parameters.AddWithValue("@now", ServerTime.NowMsk);
		cmd.Parameters.AddWithValue("@s", sessionId);
		await cmd.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static string BuildSideEffectPayload(int uuid, int peerUuid, long moneyOut, IEnumerable<int>? bpItemIds)
	{
		string text = ((bpItemIds == null) ? "" : string.Join(",", bpItemIds));
		return $"{{\"uuid\":{uuid},\"peer_uuid\":{peerUuid},\"money_out\":{moneyOut},\"bp_item_ids\":[{text}]}}";
	}

	public static bool TryParseSideEffectPayload(string? json, out int uuid, out int peerUuid, out long moneyOut, out List<int> bpItemIds)
	{
		uuid = 0;
		peerUuid = 0;
		moneyOut = 0L;
		bpItemIds = new List<int>();
		if (string.IsNullOrWhiteSpace(json))
		{
			return false;
		}
		try
		{
			JObject jObject = JObject.Parse(json);
			uuid = jObject.Value<int?>("uuid").GetValueOrDefault();
			peerUuid = jObject.Value<int?>("peer_uuid").GetValueOrDefault();
			moneyOut = jObject.Value<long?>("money_out").GetValueOrDefault();
			bpItemIds = jObject["bp_item_ids"]?.Values<int>().ToList() ?? new List<int>();
			return uuid > 0;
		}
		catch
		{
			return false;
		}
	}

	private static async Task InsertEffectInTxAsync(MySqlConnection connection, MySqlTransaction tx, long sessionId, string effectType, string payloadJson, DateTime now)
	{
		await using MySqlCommand cmd = new MySqlCommand("INSERT IGNORE INTO `economy_effects` (`op_id`,`effect_type`,`effect_key`,`payload_hash`,`payload_json`,`status`,`created_at`) VALUES (@s,@t,@k,@h,@p,'claimed',@now)", connection, tx);
		cmd.Parameters.AddWithValue("@s", sessionId);
		cmd.Parameters.AddWithValue("@t", effectType);
		cmd.Parameters.AddWithValue("@k", $"trade:{sessionId}:{effectType}");
		cmd.Parameters.AddWithValue("@h", EconomyOps.HashPayload(payloadJson));
		cmd.Parameters.AddWithValue("@p", payloadJson);
		cmd.Parameters.AddWithValue("@now", now);
		await cmd.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static async Task<bool> CancelAsync(long sessionId, string reason)
	{
		if (sessionId <= 0)
		{
			return false;
		}
		return await EconomyWriteCoordinator.RunAsync(new string[1] { SessionGate(sessionId) }, async () =>
		{
			bool result;
			await using (MySqlConnection connection = await OpenConnectionAsync().ConfigureAwait(continueOnCapturedContext: false))
			{
				bool flag;
				await using (MySqlTransaction tx = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
				{
					try
					{
						SessionHeader sessionHeader = await ReadSessionForUpdateAsync(connection, tx, sessionId).ConfigureAwait(continueOnCapturedContext: false);
						if (sessionHeader == null || !string.Equals(sessionHeader.Status, "open", StringComparison.Ordinal))
						{
							await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
							flag = false;
						}
						else
						{
							await TerminateInTxAsync(connection, tx, sessionId, "cancelled", reason).ConfigureAwait(continueOnCapturedContext: false);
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
		}).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static async Task<int> ExpireStaleAsync(int limit = 100, CancellationToken cancellationToken = default(CancellationToken))
	{
		using CancellationTokenSource budget = SqlExecutionScope.CreateBudget(cancellationToken);
		using (SqlExecutionScope.Enter(budget.Token))
		{
			cancellationToken = budget.Token;
			if (limit <= 0)
			{
				limit = 100;
			}
			List<long> ids = new List<long>();
			await using (MySqlConnection connection = await OpenConnectionAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false))
			{
				await using MySqlCommand select = new MySqlCommand("SELECT `id` FROM `economy_ops` WHERE `domain`='trade' AND `status`='open' AND `expires_at`<@now ORDER BY `id` LIMIT @n", connection);
				select.Parameters.AddWithValue("@now", ServerTime.NowMsk);
				select.Parameters.AddWithValue("@n", limit);
				await using MySqlDataReader reader = await select.ExecuteReaderAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
				while (await reader.ReadAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false))
				{
					ids.Add(Convert.ToInt64(reader.GetValue(0)));
				}
			}
			int expired = 0;
			foreach (long item in ids)
			{
				cancellationToken.ThrowIfCancellationRequested();
				if (await ExpireAsync(item, cancellationToken).ConfigureAwait(continueOnCapturedContext: false))
				{
					expired++;
				}
			}
			return expired;
		}
	}

	private static async Task<bool> ExpireAsync(long sessionId, CancellationToken cancellationToken)
	{
		return await EconomyWriteCoordinator.RunAsync(new string[1] { SessionGate(sessionId) }, async () =>
		{
			cancellationToken.ThrowIfCancellationRequested();
			bool result;
			await using (MySqlConnection connection = await OpenConnectionAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false))
			{
				bool flag;
				await using (MySqlTransaction tx = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken).ConfigureAwait(continueOnCapturedContext: false))
				{
					try
					{
						SessionHeader sessionHeader = await ReadSessionForUpdateAsync(connection, tx, sessionId, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
						if (sessionHeader == null || !string.Equals(sessionHeader.Status, "open", StringComparison.Ordinal) || sessionHeader.ExpiresAt >= ServerTime.NowMsk)
						{
							await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
							flag = false;
						}
						else
						{
							await TerminateInTxAsync(connection, tx, sessionId, "expired", "expired", cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
							await tx.CommitAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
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
		}).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static async Task<string?> GetStatusAsync(long sessionId)
	{
		if (sessionId <= 0)
		{
			return null;
		}
		string result;
		await using (MySqlConnection connection = await OpenConnectionAsync().ConfigureAwait(continueOnCapturedContext: false))
		{
			string text;
			await using (MySqlCommand cmd = new MySqlCommand("SELECT `status` FROM `economy_ops` WHERE `id`=@s AND `domain`='trade' LIMIT 1", connection))
			{
				cmd.Parameters.AddWithValue("@s", sessionId);
				object obj = await cmd.ExecuteScalarAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
				text = ((obj == null || obj == DBNull.Value) ? null : Convert.ToString(obj));
			}
			result = text;
		}
		return result;
	}

	public static async Task<(bool Claimed, string? PayloadJson)> TryClaimSideEffectAsync(long sessionId, string effectType)
	{
		if (sessionId <= 0 || (!string.Equals(effectType, "side_effects_first", StringComparison.Ordinal) && !string.Equals(effectType, "side_effects_second", StringComparison.Ordinal)))
		{
			return (Claimed: false, PayloadJson: null);
		}
		return await EconomyWriteCoordinator.RunAsync(new string[1] { SessionGate(sessionId) }, async () =>
		{
			(bool, string) result2;
			await using (MySqlConnection connection = await OpenConnectionAsync().ConfigureAwait(continueOnCapturedContext: false))
			{
				(bool, string) tuple;
				await using (MySqlTransaction tx = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
				{
					try
					{
						string resultJson = null;
						await using (MySqlCommand select = new MySqlCommand("SELECT `result_json` FROM `economy_ops` WHERE `id`=@s AND `domain`='trade' LIMIT 1 FOR UPDATE", connection, tx))
						{
							select.Parameters.AddWithValue("@s", sessionId);
							object obj = await select.ExecuteScalarAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
							resultJson = ((obj == null || obj == DBNull.Value) ? null : Convert.ToString(obj));
						}
						DateTime now = ServerTime.NowMsk;
						DateTime cutoff = now - SideEffectClaimLease;
						(bool Claimed, string? PayloadJson) legacy;
						if (!TryGetSideEffectNode(resultJson, effectType, out JObject root, out JObject side, out JObject node))
						{
							legacy = await TryClaimLegacyEffectInTxAsync(connection, tx, sessionId, effectType, now, cutoff).ConfigureAwait(continueOnCapturedContext: false);
							if (!legacy.Claimed)
							{
								await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
								tuple = (false, null);
							}
							else
							{
								await WriteSideEffectNodeInTxAsync(connection, tx, sessionId, effectType, "claimed", applied: false, legacy.PayloadJson, now).ConfigureAwait(continueOnCapturedContext: false);
								await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
								tuple = (true, legacy.PayloadJson);
							}
						}
						else if (node.Value<bool?>("applied") == true || string.Equals(node.Value<string>("status"), "applied", StringComparison.Ordinal))
						{
							await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
							tuple = (false, null);
						}
						else
						{
							string payloadJson = node.Value<string>("payload");
							if (string.IsNullOrWhiteSpace(payloadJson))
							{
								await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
								tuple = (false, null);
							}
							else
							{
								DateTime? dateTime = null;
								string text = node.Value<string>("claimedAt");
								if (!string.IsNullOrWhiteSpace(text) && DateTime.TryParse(text, null, DateTimeStyles.RoundtripKind, out var result))
								{
									dateTime = result;
								}
								string a = node.Value<string>("status") ?? "queued";
								if ((!string.Equals(a, "queued", StringComparison.Ordinal) && !string.Equals(a, "claimed", StringComparison.Ordinal)) || (dateTime.HasValue && !(dateTime.Value <= cutoff)))
								{
									await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
									tuple = (false, null);
								}
								else
								{
									node["status"] = "claimed";
									node["claimedAt"] = now.ToString("o");
									node["applied"] = false;
									side[effectType] = node;
									root["sideEffects"] = side;
									await using (MySqlCommand select = new MySqlCommand("UPDATE `economy_ops` SET `result_json`=@rj, `updated_at`=@now WHERE `id`=@s AND `domain`='trade'", connection, tx))
									{
										select.Parameters.AddWithValue("@rj", root.ToString(Formatting.None));
										select.Parameters.AddWithValue("@now", now);
										select.Parameters.AddWithValue("@s", sessionId);
										if (await select.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false) != 1)
										{
											await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
											legacy = (Claimed: false, PayloadJson: null);
											goto IL_0b76;
										}
									}
									await using (MySqlCommand select = new MySqlCommand("UPDATE `economy_effects` SET `claimed_at`=@now WHERE `op_id`=@s AND `effect_type`=@t AND `status`='claimed' AND (`claimed_at` IS NULL OR `claimed_at`<=@cutoff)", connection, tx))
									{
										select.Parameters.AddWithValue("@now", now);
										select.Parameters.AddWithValue("@s", sessionId);
										select.Parameters.AddWithValue("@t", effectType);
										select.Parameters.AddWithValue("@cutoff", cutoff);
										await select.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
									}
									await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
									tuple = (true, payloadJson);
								}
							}
						}
						goto end_IL_0227;
						IL_0b76:
						tuple = legacy;
						end_IL_0227:;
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
				result2 = tuple;
			}
			return result2;
		}).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static bool TryGetSideEffectNode(string? resultJson, string effectType, out JObject root, out JObject side, out JObject node)
	{
		root = new JObject();
		side = new JObject();
		node = new JObject();
		if (string.IsNullOrWhiteSpace(resultJson))
		{
			return false;
		}
		try
		{
			root = JObject.Parse(resultJson);
			side = (root["sideEffects"] as JObject) ?? new JObject();
			node = (side[effectType] as JObject) ?? new JObject();
			return side[effectType] is JObject && !string.IsNullOrWhiteSpace(node.Value<string>("payload"));
		}
		catch
		{
			return false;
		}
	}

	private static async Task<(bool Claimed, string? PayloadJson)> TryClaimLegacyEffectInTxAsync(MySqlConnection connection, MySqlTransaction tx, long sessionId, string effectType, DateTime now, DateTime cutoff)
	{
		string status = null;
		string payloadJson = null;
		DateTime? claimedAt = null;
		await using (MySqlCommand select = new MySqlCommand("SELECT `status`,`payload_json`,`claimed_at` FROM `economy_effects` WHERE `op_id`=@s AND `effect_type`=@t LIMIT 1 FOR UPDATE", connection, tx))
		{
			select.Parameters.AddWithValue("@s", sessionId);
			select.Parameters.AddWithValue("@t", effectType);
			(bool, string?) result;
			await using (MySqlDataReader reader = await select.ExecuteReaderAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
			{
				if (!(await reader.ReadAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false)))
				{
					result = (false, null);
					goto IL_02e2;
				}
				status = reader.GetString(0);
				payloadJson = (reader.IsDBNull(1) ? null : reader.GetString(1));
				claimedAt = (reader.IsDBNull(2) ? ((DateTime?)null) : new DateTime?(reader.GetDateTime(2)));
			}
			goto end_IL_007c;
			IL_02e2:
			return result;
			end_IL_007c:;
		}
		(bool, string?) result2 = default;
		if (string.IsNullOrWhiteSpace(payloadJson))
		{
			return (Claimed: false, PayloadJson: null);
		}
		if (!string.Equals(status, "claimed", StringComparison.Ordinal) || (claimedAt.HasValue && !(claimedAt.Value <= cutoff)))
		{
			return (Claimed: false, PayloadJson: null);
		}
		await using (MySqlCommand update = new MySqlCommand("UPDATE `economy_effects` SET `claimed_at`=@now WHERE `op_id`=@s AND `effect_type`=@t AND `status`='claimed' AND (`claimed_at` IS NULL OR `claimed_at`<=@cutoff)", connection, tx))
		{
			update.Parameters.AddWithValue("@now", now);
			update.Parameters.AddWithValue("@s", sessionId);
			update.Parameters.AddWithValue("@t", effectType);
			update.Parameters.AddWithValue("@cutoff", cutoff);
			result2 = ((await update.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false) == 1) ? (true, payloadJson) : (false, null));
		}
		return result2;
	}

	private static async Task WriteSideEffectNodeInTxAsync(MySqlConnection connection, MySqlTransaction tx, long sessionId, string effectType, string status, bool applied, string? payload, DateTime? claimedAt)
	{
		string current = null;
		await using (MySqlCommand read = new MySqlCommand("SELECT `result_json` FROM `economy_ops` WHERE `id`=@s AND `domain`='trade' LIMIT 1 FOR UPDATE", connection, tx))
		{
			read.Parameters.AddWithValue("@s", sessionId);
			object obj = await read.ExecuteScalarAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			current = ((obj == null || obj == DBNull.Value) ? null : Convert.ToString(obj));
		}
		JObject jObject;
		try
		{
			jObject = (string.IsNullOrWhiteSpace(current) ? new JObject() : JObject.Parse(current));
		}
		catch
		{
			jObject = new JObject();
		}
		JObject jObject2 = (jObject["sideEffects"] as JObject) ?? new JObject();
		JObject jObject3 = (jObject2[effectType] as JObject) ?? new JObject();
		jObject3["status"] = status;
		jObject3["applied"] = applied;
		if (!string.IsNullOrEmpty(payload))
		{
			jObject3["payload"] = payload;
		}
		if (claimedAt.HasValue)
		{
			jObject3["claimedAt"] = claimedAt.Value.ToString("o");
		}
		else
		{
			jObject3.Remove("claimedAt");
		}
		jObject2[effectType] = jObject3;
		jObject["sideEffects"] = jObject2;
		await using MySqlCommand update = new MySqlCommand("UPDATE `economy_ops` SET `result_json`=@rj, `updated_at`=@now WHERE `id`=@s AND `domain`='trade'", connection, tx);
		update.Parameters.AddWithValue("@rj", jObject.ToString(Formatting.None));
		update.Parameters.AddWithValue("@now", ServerTime.NowMsk);
		update.Parameters.AddWithValue("@s", sessionId);
		await update.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static void ReadSideEffectReceipts(string? json, out bool bpDelivered, out bool uiDelivered)
	{
		bpDelivered = false;
		uiDelivered = false;
		if (string.IsNullOrWhiteSpace(json))
		{
			return;
		}
		try
		{
			JObject jObject = JObject.Parse(json);
			bpDelivered = jObject.Value<bool?>("bp_delivered") == true;
			uiDelivered = jObject.Value<bool?>("ui_delivered") == true;
		}
		catch
		{
		}
	}

	public static string MergeSideEffectReceipts(string? json, bool bpDelivered, bool uiDelivered)
	{
		JObject obj = (string.IsNullOrWhiteSpace(json) ? new JObject() : JObject.Parse(json));
		obj["bp_delivered"] = bpDelivered;
		obj["ui_delivered"] = uiDelivered;
		return obj.ToString(Formatting.None);
	}

	public static async Task<bool> WriteSideEffectReceiptsAsync(long sessionId, string effectType, bool bpDelivered, bool uiDelivered)
	{
		if (sessionId <= 0 || (!string.Equals(effectType, "side_effects_first", StringComparison.Ordinal) && !string.Equals(effectType, "side_effects_second", StringComparison.Ordinal)))
		{
			return false;
		}
		return await EconomyWriteCoordinator.RunAsync(new string[1] { SessionGate(sessionId) }, async () =>
		{
			bool result;
			await using (MySqlConnection connection = await OpenConnectionAsync().ConfigureAwait(continueOnCapturedContext: false))
			{
				bool flag;
				await using (MySqlTransaction tx = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
				{
					try
					{
						string resultJson = null;
						await using (MySqlCommand select = new MySqlCommand("SELECT `result_json` FROM `economy_ops` WHERE `id`=@s AND `domain`='trade' LIMIT 1 FOR UPDATE", connection, tx))
						{
							select.Parameters.AddWithValue("@s", sessionId);
							object obj = await select.ExecuteScalarAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
							resultJson = ((obj == null || obj == DBNull.Value) ? null : Convert.ToString(obj));
						}
						bool flag2;
						if (!TryGetSideEffectNode(resultJson, effectType, out JObject root, out JObject side, out JObject node))
						{
							await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
							flag = false;
						}
						else if (node.Value<bool?>("applied") == true || string.Equals(node.Value<string>("status"), "applied", StringComparison.Ordinal) || string.IsNullOrWhiteSpace(node.Value<string>("claimedAt")))
						{
							await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
							flag = false;
						}
						else
						{
							string merged = MergeSideEffectReceipts(node.Value<string>("payload"), bpDelivered, uiDelivered);
							node["payload"] = merged;
							side[effectType] = node;
							root["sideEffects"] = side;
							await using (MySqlCommand select = new MySqlCommand("UPDATE `economy_ops` SET `result_json`=@rj, `updated_at`=@now WHERE `id`=@s AND `domain`='trade'", connection, tx))
							{
								select.Parameters.AddWithValue("@rj", root.ToString(Formatting.None));
								select.Parameters.AddWithValue("@now", ServerTime.NowMsk);
								select.Parameters.AddWithValue("@s", sessionId);
								if (await select.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false) != 1)
								{
									await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
									flag2 = false;
									goto IL_076e;
								}
							}
							await using (MySqlCommand select = new MySqlCommand("UPDATE `economy_effects` SET `payload_json`=@p, `payload_hash`=@h WHERE `op_id`=@s AND `effect_type`=@t AND `status`='claimed' AND `claimed_at` IS NOT NULL", connection, tx))
							{
								select.Parameters.AddWithValue("@p", merged);
								select.Parameters.AddWithValue("@h", EconomyOps.HashPayload(merged));
								select.Parameters.AddWithValue("@s", sessionId);
								select.Parameters.AddWithValue("@t", effectType);
								await select.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
							}
							await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
							flag = true;
						}
						goto end_IL_01eb;
						IL_076e:
						flag = flag2;
						end_IL_01eb:;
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
		}).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static async Task<bool> MarkSideEffectAppliedAsync(long sessionId, string effectType, bool bpDelivered, bool uiDelivered)
	{
		if (sessionId <= 0 || (!string.Equals(effectType, "side_effects_first", StringComparison.Ordinal) && !string.Equals(effectType, "side_effects_second", StringComparison.Ordinal)))
		{
			return false;
		}
		return await EconomyWriteCoordinator.RunAsync(new string[1] { SessionGate(sessionId) }, async () =>
		{
			bool result;
			await using (MySqlConnection connection = await OpenConnectionAsync().ConfigureAwait(continueOnCapturedContext: false))
			{
				bool flag;
				await using (MySqlTransaction tx = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
				{
					try
					{
						string resultJson = null;
						await using (MySqlCommand select = new MySqlCommand("SELECT `result_json` FROM `economy_ops` WHERE `id`=@s AND `domain`='trade' LIMIT 1 FOR UPDATE", connection, tx))
						{
							select.Parameters.AddWithValue("@s", sessionId);
							object obj = await select.ExecuteScalarAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
							resultJson = ((obj == null || obj == DBNull.Value) ? null : Convert.ToString(obj));
						}
						bool flag2;
						if (!TryGetSideEffectNode(resultJson, effectType, out JObject root, out JObject side, out JObject node))
						{
							await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
							flag = false;
						}
						else if (node.Value<bool?>("applied") == true || string.Equals(node.Value<string>("status"), "applied", StringComparison.Ordinal))
						{
							await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
							flag = true;
						}
						else if (string.IsNullOrWhiteSpace(node.Value<string>("claimedAt")))
						{
							await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
							flag = false;
						}
						else
						{
							string merged = MergeSideEffectReceipts(node.Value<string>("payload"), bpDelivered, uiDelivered);
							DateTime now = ServerTime.NowMsk;
							node["payload"] = merged;
							node["status"] = "applied";
							node["applied"] = true;
							node.Remove("claimedAt");
							side[effectType] = node;
							root["sideEffects"] = side;
							await using (MySqlCommand select = new MySqlCommand("UPDATE `economy_ops` SET `result_json`=@rj, `updated_at`=@now WHERE `id`=@s AND `domain`='trade'", connection, tx))
							{
								select.Parameters.AddWithValue("@rj", root.ToString(Formatting.None));
								select.Parameters.AddWithValue("@now", now);
								select.Parameters.AddWithValue("@s", sessionId);
								if (await select.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false) != 1)
								{
									await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
									flag2 = false;
									goto IL_083a;
								}
							}
							await using (MySqlCommand select = new MySqlCommand("UPDATE `economy_effects` SET `status`='applied', `applied_at`=@now, `claimed_at`=NULL, `payload_json`=@p, `payload_hash`=@h WHERE `op_id`=@s AND `effect_type`=@t AND `status`='claimed' AND `claimed_at` IS NOT NULL", connection, tx))
							{
								select.Parameters.AddWithValue("@now", now);
								select.Parameters.AddWithValue("@p", merged);
								select.Parameters.AddWithValue("@h", EconomyOps.HashPayload(merged));
								select.Parameters.AddWithValue("@s", sessionId);
								select.Parameters.AddWithValue("@t", effectType);
								await select.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
							}
							await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
							flag = true;
						}
						goto end_IL_01f7;
						IL_083a:
						flag = flag2;
						end_IL_01f7:;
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
		}).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static async Task<bool> IsSideEffectAppliedAsync(long sessionId, string effectType)
	{
		if (sessionId <= 0)
		{
			return false;
		}
		bool result;
		await using (MySqlConnection connection = await OpenConnectionAsync().ConfigureAwait(continueOnCapturedContext: false))
		{
			bool flag;
			await using (MySqlCommand resultCmd = new MySqlCommand("SELECT `result_json` FROM `economy_ops` WHERE `id`=@s AND `domain`='trade' LIMIT 1", connection))
			{
				resultCmd.Parameters.AddWithValue("@s", sessionId);
				object obj = await resultCmd.ExecuteScalarAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
				if (TryReadSideEffectApplied((obj == null || obj == DBNull.Value) ? null : Convert.ToString(obj), effectType))
				{
					flag = true;
					goto IL_0277;
				}
			}
			await using (MySqlCommand cmd = new MySqlCommand("SELECT `status` FROM `economy_effects` WHERE `op_id`=@s AND `effect_type`=@t LIMIT 1", connection))
			{
				cmd.Parameters.AddWithValue("@s", sessionId);
				cmd.Parameters.AddWithValue("@t", effectType);
				object obj2 = await cmd.ExecuteScalarAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
				flag = obj2 != null && obj2 != DBNull.Value && string.Equals(Convert.ToString(obj2), "applied", StringComparison.Ordinal);
			}
			result = flag;
			goto end_IL_00d6;
			IL_0277:
			result = flag;
			end_IL_00d6:;
		}
		return result;
	}

	private static bool TryReadSideEffectApplied(string? resultJson, string effectType)
	{
		if (string.IsNullOrWhiteSpace(resultJson))
		{
			return false;
		}
		try
		{
			return ((JObject.Parse(resultJson)["sideEffects"] as JObject)?[effectType] as JObject)?.Value<bool?>("applied").GetValueOrDefault() ?? false;
		}
		catch
		{
			return false;
		}
	}

	private static async Task WriteSideEffectAckInTxAsync(MySqlConnection connection, MySqlTransaction tx, long sessionId, string effectType, bool applied, string? payloadJson)
	{
		string current = null;
		await using (MySqlCommand read = new MySqlCommand("SELECT `result_json` FROM `economy_ops` WHERE `id`=@s AND `domain`='trade' LIMIT 1 FOR UPDATE", connection, tx))
		{
			read.Parameters.AddWithValue("@s", sessionId);
			object obj = await read.ExecuteScalarAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			current = ((obj == null || obj == DBNull.Value) ? null : Convert.ToString(obj));
		}
		JObject jObject;
		try
		{
			jObject = (string.IsNullOrWhiteSpace(current) ? new JObject() : JObject.Parse(current));
		}
		catch
		{
			jObject = new JObject();
		}
		JObject jObject2 = (jObject["sideEffects"] as JObject) ?? new JObject();
		JObject jObject3 = (jObject2[effectType] as JObject) ?? new JObject();
		jObject3["applied"] = applied;
		if (!string.IsNullOrEmpty(payloadJson))
		{
			jObject3["payload"] = payloadJson;
		}
		jObject2[effectType] = jObject3;
		jObject["sideEffects"] = jObject2;
		await using MySqlCommand update = new MySqlCommand("UPDATE `economy_ops` SET `result_json`=@rj, `updated_at`=@now WHERE `id`=@s AND `domain`='trade'", connection, tx);
		update.Parameters.AddWithValue("@rj", jObject.ToString(Formatting.None));
		update.Parameters.AddWithValue("@now", ServerTime.NowMsk);
		update.Parameters.AddWithValue("@s", sessionId);
		await update.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static async Task<bool> ReleaseSideEffectClaimAsync(long sessionId, string effectType)
	{
		if (sessionId <= 0 || (!string.Equals(effectType, "side_effects_first", StringComparison.Ordinal) && !string.Equals(effectType, "side_effects_second", StringComparison.Ordinal)))
		{
			return false;
		}
		return await EconomyWriteCoordinator.RunAsync(new string[1] { SessionGate(sessionId) }, async () =>
		{
			bool result;
			await using (MySqlConnection connection = await OpenConnectionAsync().ConfigureAwait(continueOnCapturedContext: false))
			{
				bool flag;
				await using (MySqlTransaction tx = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
				{
					try
					{
						string resultJson = null;
						await using (MySqlCommand select = new MySqlCommand("SELECT `result_json` FROM `economy_ops` WHERE `id`=@s AND `domain`='trade' LIMIT 1 FOR UPDATE", connection, tx))
						{
							select.Parameters.AddWithValue("@s", sessionId);
							object obj = await select.ExecuteScalarAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
							resultJson = ((obj == null || obj == DBNull.Value) ? null : Convert.ToString(obj));
						}
						bool touched = false;
						if (TryGetSideEffectNode(resultJson, effectType, out JObject root, out JObject side, out JObject node) && !string.IsNullOrWhiteSpace(node.Value<string>("claimedAt")) && node.Value<bool?>("applied") != true)
						{
							node["status"] = "queued";
							node.Remove("claimedAt");
							side[effectType] = node;
							root["sideEffects"] = side;
							await using MySqlCommand select = new MySqlCommand("UPDATE `economy_ops` SET `result_json`=@rj, `updated_at`=@now WHERE `id`=@s AND `domain`='trade'", connection, tx);
							select.Parameters.AddWithValue("@rj", root.ToString(Formatting.None));
							select.Parameters.AddWithValue("@now", ServerTime.NowMsk);
							select.Parameters.AddWithValue("@s", sessionId);
							touched = await select.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false) == 1;
						}
						await using (MySqlCommand select = new MySqlCommand("UPDATE `economy_effects` SET `claimed_at`=NULL WHERE `op_id`=@s AND `effect_type`=@t AND `status`='claimed' AND `claimed_at` IS NOT NULL", connection, tx))
						{
							select.Parameters.AddWithValue("@s", sessionId);
							select.Parameters.AddWithValue("@t", effectType);
							if (await select.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false) == 1)
							{
								touched = true;
							}
						}
						if (!touched)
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
		}).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static async Task<bool> MarkSideEffectFailedAsync(long sessionId, string effectType)
	{
		if (sessionId <= 0 || (!string.Equals(effectType, "side_effects_first", StringComparison.Ordinal) && !string.Equals(effectType, "side_effects_second", StringComparison.Ordinal)))
		{
			return false;
		}
		return await EconomyWriteCoordinator.RunAsync(new string[1] { SessionGate(sessionId) }, async () =>
		{
			bool result;
			await using (MySqlConnection connection = await OpenConnectionAsync().ConfigureAwait(continueOnCapturedContext: false))
			{
				bool flag;
				await using (MySqlTransaction tx = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
				{
					try
					{
						string resultJson = null;
						await using (MySqlCommand select = new MySqlCommand("SELECT `result_json` FROM `economy_ops` WHERE `id`=@s AND `domain`='trade' LIMIT 1 FOR UPDATE", connection, tx))
						{
							select.Parameters.AddWithValue("@s", sessionId);
							object obj = await select.ExecuteScalarAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
							resultJson = ((obj == null || obj == DBNull.Value) ? null : Convert.ToString(obj));
						}
						bool touched = false;
						if (TryGetSideEffectNode(resultJson, effectType, out JObject root, out JObject side, out JObject node) && node.Value<bool?>("applied") != true)
						{
							node["status"] = "failed";
							node.Remove("claimedAt");
							side[effectType] = node;
							root["sideEffects"] = side;
							await using MySqlCommand select = new MySqlCommand("UPDATE `economy_ops` SET `result_json`=@rj, `updated_at`=@now WHERE `id`=@s AND `domain`='trade'", connection, tx);
							select.Parameters.AddWithValue("@rj", root.ToString(Formatting.None));
							select.Parameters.AddWithValue("@now", ServerTime.NowMsk);
							select.Parameters.AddWithValue("@s", sessionId);
							touched = await select.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false) == 1;
						}
						DateTime nowMsk = ServerTime.NowMsk;
						await using (MySqlCommand select = new MySqlCommand("UPDATE `economy_effects` SET `status`='failed', `applied_at`=@now, `claimed_at`=NULL, `next_attempt_at`=NULL WHERE `op_id`=@s AND `effect_type`=@t AND `status`='claimed'", connection, tx))
						{
							select.Parameters.AddWithValue("@now", nowMsk);
							select.Parameters.AddWithValue("@s", sessionId);
							select.Parameters.AddWithValue("@t", effectType);
							if (await select.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false) == 1)
							{
								touched = true;
							}
						}
						if (!touched)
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
		}).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static Task<int> ReclaimStaleClaimedSideEffectsAsync(int limit = 64)
	{
		return ReclaimStaleClaimedSideEffectsAsync(SideEffectClaimLease, limit);
	}

	public static async Task<int> ReclaimStaleClaimedSideEffectsAsync(TimeSpan staleAfter, int limit = 64)
	{
		int cap = Math.Max(1, Math.Min(limit, 256));
		DateTime cutoff = ServerTime.NowMsk - staleAfter;
		int total = 0;
		for (int page = 0; page < 32; page++)
		{
			int num = await EconomyWriteCoordinator.RunAsync(Array.Empty<string>(), async () =>
			{
				int result;
				await using (MySqlConnection connection = await OpenConnectionAsync().ConfigureAwait(continueOnCapturedContext: false))
				{
					int num2;
					await using (MySqlCommand cmd = new MySqlCommand("UPDATE `economy_effects` SET `claimed_at`=NULL WHERE `status`='claimed' AND `effect_type` IN (@f,@n) AND `claimed_at` IS NOT NULL AND `claimed_at`<=@cutoff " + $"ORDER BY `claimed_at` ASC LIMIT {cap}", connection))
					{
						cmd.Parameters.AddWithValue("@f", "side_effects_first");
						cmd.Parameters.AddWithValue("@n", "side_effects_second");
						cmd.Parameters.AddWithValue("@cutoff", cutoff);
						num2 = await cmd.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
					}
					result = num2;
				}
				return result;
			}).ConfigureAwait(continueOnCapturedContext: false);
			total += num;
			if (num < cap)
			{
				break;
			}
			if ((page + 1) % 32 == 0)
			{
				Log.Write($"ReclaimStaleClaimedSideEffectsAsync still draining page={page + 1} total={total}");
			}
		}
		return total;
	}

	public static Task<int> ReclaimStaleClaimedSideEffectsForUuidAsync(int uuid, int limit = 64)
	{
		return ReclaimStaleClaimedSideEffectsForUuidAsync(uuid, SideEffectClaimLease, limit);
	}

	public static async Task<int> ReclaimStaleClaimedSideEffectsForUuidAsync(int uuid, TimeSpan staleAfter, int limit = 64)
	{
		if (uuid <= 0)
		{
			return 0;
		}
		int cap = Math.Max(1, Math.Min(limit, 256));
		DateTime cutoff = ServerTime.NowMsk - staleAfter;
		int total = 0;
		int page = 0;
		while (true)
		{
			int num = await EconomyWriteCoordinator.RunAsync(Array.Empty<string>(), async () =>
			{
				int result;
				await using (MySqlConnection connection = await OpenConnectionAsync().ConfigureAwait(continueOnCapturedContext: false))
				{
					int num2;
					await using (MySqlCommand cmd = new MySqlCommand("UPDATE `economy_effects` SET `claimed_at`=NULL WHERE `status`='claimed' AND `effect_type` IN (@f,@n) AND `claimed_at` IS NOT NULL AND `claimed_at`<=@cutoff AND CAST(JSON_UNQUOTE(JSON_EXTRACT(`payload_json`,'$.uuid')) AS UNSIGNED)=@u " + $"ORDER BY `claimed_at` ASC LIMIT {cap}", connection))
					{
						cmd.Parameters.AddWithValue("@f", "side_effects_first");
						cmd.Parameters.AddWithValue("@n", "side_effects_second");
						cmd.Parameters.AddWithValue("@cutoff", cutoff);
						cmd.Parameters.AddWithValue("@u", uuid);
						num2 = await cmd.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
					}
					result = num2;
				}
				return result;
			}).ConfigureAwait(continueOnCapturedContext: false);
			total += num;
			if (num < cap)
			{
				break;
			}
			if ((page + 1) % 32 == 0)
			{
				Log.Write($"ReclaimStaleClaimedSideEffectsForUuidAsync uuid={uuid} still draining page={page + 1} total={total}");
			}
			page++;
		}
		return total;
	}

	public static async Task<List<(long SessionId, string EffectType)>> ListPendingSideEffectsForUuidAsync(int uuid, int limit = 16, long afterId = 0L)
	{
		List<(long, string)> list = await ListAllPendingSideEffectsForUuidAsync(uuid).ConfigureAwait(continueOnCapturedContext: false);
		if (uuid <= 0)
		{
			return list;
		}
		int count = Math.Max(1, Math.Min(limit, 64));
		return list.Where(((long SessionId, string EffectType) r) => r.SessionId > afterId).Take(count).ToList();
	}

	public static async Task<List<(long SessionId, string EffectType)>> ListAllPendingSideEffectsForUuidAsync(int uuid, int pageSize = 64)
	{
		List<(long SessionId, string EffectType)> all = new List<(long, string)>();
		HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
		if (uuid <= 0)
		{
			return all;
		}
		int cap = Math.Max(1, Math.Min(pageSize, 64));
		long afterSession = 0L;
		int pageCount;
		do
		{
			pageCount = 0;
			await using MySqlConnection connection = await OpenConnectionAsync().ConfigureAwait(continueOnCapturedContext: false);
			await using MySqlCommand opsCmd = new MySqlCommand("SELECT `id`,`result_json` FROM `economy_ops` WHERE `domain`='trade' AND `id`>@after AND `result_json` IS NOT NULL AND " + AnyOpenTradeSideEffectSql + " ORDER BY `id` ASC LIMIT @lim", connection);
			opsCmd.Parameters.AddWithValue("@after", afterSession);
			opsCmd.Parameters.AddWithValue("@lim", cap);
			await using MySqlDataReader reader = await opsCmd.ExecuteReaderAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			while (await reader.ReadAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
			{
				pageCount++;
				long num = Convert.ToInt64(reader.GetValue(0));
				afterSession = num;
				foreach (string item4 in EnumerateOpenSideEffectsForUuid(reader.IsDBNull(1) ? null : reader.GetString(1), uuid))
				{
					string item = num + ":" + item4;
					if (seen.Add(item))
					{
						all.Add((num, item4));
					}
				}
			}
		}
		while (pageCount >= cap);
		long afterEffect = 0L;
		do
		{
			pageCount = 0;
			await using MySqlConnection connection = await OpenConnectionAsync().ConfigureAwait(continueOnCapturedContext: false);
			await using MySqlCommand opsCmd = new MySqlCommand("SELECT e.`id`, e.`op_id`, e.`effect_type` FROM `economy_effects` e LEFT JOIN `economy_ops` o ON o.`id`=e.`op_id` AND o.`domain`='trade' WHERE e.`status`='claimed' AND e.`claimed_at` IS NULL AND e.`effect_type` IN (@f,@n) AND e.`id`>@after AND CAST(JSON_UNQUOTE(JSON_EXTRACT(e.`payload_json`,'$.uuid')) AS UNSIGNED)=@u AND (o.`id` IS NULL OR o.`result_json` IS NULL OR NOT JSON_CONTAINS_PATH(o.`result_json`,'one','$.sideEffects')) ORDER BY e.`id` ASC LIMIT @lim", connection);
			opsCmd.Parameters.AddWithValue("@f", "side_effects_first");
			opsCmd.Parameters.AddWithValue("@n", "side_effects_second");
			opsCmd.Parameters.AddWithValue("@after", afterEffect);
			opsCmd.Parameters.AddWithValue("@u", uuid);
			opsCmd.Parameters.AddWithValue("@lim", cap);
			await using MySqlDataReader reader = await opsCmd.ExecuteReaderAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			while (await reader.ReadAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
			{
				pageCount++;
				afterEffect = Convert.ToInt64(reader.GetValue(0));
				long item2 = Convert.ToInt64(reader.GetValue(1));
				string text = reader.GetString(2);
				string item3 = item2 + ":" + text;
				if (seen.Add(item3))
				{
					all.Add((item2, text));
				}
			}
		}
		while (pageCount >= cap);
		return all;
	}

	private static IEnumerable<string> EnumerateOpenSideEffectsForUuid(string? resultJson, int uuid)
	{
		if (string.IsNullOrWhiteSpace(resultJson) || uuid <= 0)
		{
			yield break;
		}
		JObject jObject;
		try
		{
			jObject = JObject.Parse(resultJson);
		}
		catch
		{
			yield break;
		}
		if (!(jObject["sideEffects"] is JObject side))
		{
			yield break;
		}
		string[] array = new string[2] { "side_effects_first", "side_effects_second" };
		foreach (string text in array)
		{
			if (side[text] is JObject jObject2 && IsOpenSideEffectNode(jObject2) && TryParseSideEffectPayload(jObject2.Value<string>("payload"), out int uuid2, out int _, out long _, out List<int> _) && uuid2 == uuid)
			{
				yield return text;
			}
		}
	}

	private static bool IsOpenSideEffectNode(JObject node)
	{
		if (node.Value<bool?>("applied") == true)
		{
			return false;
		}
		string a = node.Value<string>("status") ?? "queued";
		if (string.Equals(a, "applied", StringComparison.Ordinal) || string.Equals(a, "failed", StringComparison.Ordinal))
		{
			return false;
		}
		return !string.IsNullOrWhiteSpace(node.Value<string>("payload"));
	}

	public static async Task<List<int>> ListPendingSideEffectUuidsAsync(int limit = 32, int afterUuid = 0)
	{
		int cap = Math.Max(1, Math.Min(limit, 64));
		SortedSet<int> uuids = new SortedSet<int>();
		await CollectAllOpenSideEffectUuidsAsync(uuids, afterUuid).ConfigureAwait(continueOnCapturedContext: false);
		return uuids.Take(cap).ToList();
	}

	private static async Task CollectAllOpenSideEffectUuidsAsync(SortedSet<int> uuids, int afterUuid)
	{
		if (uuids == null)
		{
			return;
		}
		long afterSession = 0L;
		int pageCount;
		do
		{
			pageCount = 0;
			await using MySqlConnection connection = await OpenConnectionAsync().ConfigureAwait(continueOnCapturedContext: false);
			await using MySqlCommand opsCmd = new MySqlCommand("SELECT `id`,`result_json` FROM `economy_ops` WHERE `domain`='trade' AND `id`>@after AND `result_json` IS NOT NULL AND " + AnyOpenTradeSideEffectSql + " ORDER BY `id` ASC LIMIT @lim", connection);
			opsCmd.Parameters.AddWithValue("@after", afterSession);
			opsCmd.Parameters.AddWithValue("@lim", 256);
			await using MySqlDataReader reader = await opsCmd.ExecuteReaderAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			while (await reader.ReadAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
			{
				pageCount++;
				afterSession = Convert.ToInt64(reader.GetValue(0));
				CollectOpenSideEffectUuids(reader.IsDBNull(1) ? null : reader.GetString(1), uuids, afterUuid);
			}
		}
		while (pageCount >= 256);
		long afterEffect = 0L;
		do
		{
			pageCount = 0;
			await using MySqlConnection connection = await OpenConnectionAsync().ConfigureAwait(continueOnCapturedContext: false);
			await using MySqlCommand opsCmd = new MySqlCommand("SELECT e.`id`, e.`payload_json` FROM `economy_effects` e LEFT JOIN `economy_ops` o ON o.`id`=e.`op_id` AND o.`domain`='trade' WHERE e.`status`='claimed' AND e.`claimed_at` IS NULL AND e.`effect_type` IN (@f,@n) AND e.`id`>@after AND CAST(JSON_UNQUOTE(JSON_EXTRACT(e.`payload_json`,'$.uuid')) AS UNSIGNED)>@uuidAfter AND (o.`id` IS NULL OR o.`result_json` IS NULL OR NOT JSON_CONTAINS_PATH(o.`result_json`,'one','$.sideEffects')) ORDER BY e.`id` ASC LIMIT @lim", connection);
			opsCmd.Parameters.AddWithValue("@f", "side_effects_first");
			opsCmd.Parameters.AddWithValue("@n", "side_effects_second");
			opsCmd.Parameters.AddWithValue("@after", afterEffect);
			opsCmd.Parameters.AddWithValue("@uuidAfter", afterUuid);
			opsCmd.Parameters.AddWithValue("@lim", 256);
			await using MySqlDataReader reader = await opsCmd.ExecuteReaderAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			while (await reader.ReadAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
			{
				int peerUuid = pageCount++;
				afterEffect = Convert.ToInt64(reader.GetValue(0));
				if (TryParseSideEffectPayload(reader.IsDBNull(1) ? null : reader.GetString(1), out int uuid, out peerUuid, out long _, out List<int> _) && uuid > afterUuid)
				{
					uuids.Add(uuid);
				}
			}
		}
		while (pageCount >= 256);
	}

	private static void CollectOpenSideEffectUuids(string? resultJson, SortedSet<int> uuids, int afterUuid)
	{
		if (string.IsNullOrWhiteSpace(resultJson))
		{
			return;
		}
		JObject jObject;
		try
		{
			jObject = JObject.Parse(resultJson);
		}
		catch
		{
			return;
		}
		if (!(jObject["sideEffects"] is JObject jObject2))
		{
			return;
		}
		string[] array = new string[2] { "side_effects_first", "side_effects_second" };
		foreach (string propertyName in array)
		{
			if (jObject2[propertyName] is JObject jObject3 && IsOpenSideEffectNode(jObject3) && TryParseSideEffectPayload(jObject3.Value<string>("payload"), out int uuid, out int _, out long _, out List<int> _) && uuid > afterUuid)
			{
				uuids.Add(uuid);
			}
		}
	}

	public static async Task<List<int>> ListAllPendingSideEffectUuidsAsync(int pageSize = 64)
	{
		SortedSet<int> uuids = new SortedSet<int>();
		await CollectAllOpenSideEffectUuidsAsync(uuids, 0).ConfigureAwait(continueOnCapturedContext: false);
		return uuids.ToList();
	}

	public static async Task<bool> TryHydrateSideEffectsAsync(TradeCommitEntry entry)
	{
		if (entry == null || entry.SessionId <= 0)
		{
			return false;
		}
		try
		{
			bool result;
			await using (MySqlConnection connection = await OpenConnectionAsync().ConfigureAwait(continueOnCapturedContext: false))
			{
				string resultJson = null;
				await using (MySqlCommand opsCmd = new MySqlCommand("SELECT `result_json` FROM `economy_ops` WHERE `id`=@s AND `domain`='trade' LIMIT 1", connection))
				{
					opsCmd.Parameters.AddWithValue("@s", entry.SessionId);
					object obj = await opsCmd.ExecuteScalarAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
					resultJson = ((obj == null || obj == DBNull.Value) ? null : Convert.ToString(obj));
				}
				bool fromJson = TryHydrateSideEffectsFromResultJson(entry, resultJson, out var ownFirst, out var ownSecond);
				bool needFirst = !entry.SideEffectsFirstApplied && !ownFirst;
				bool needSecond = !entry.SideEffectsSecondApplied && !ownSecond;
				bool fromEffects = false;
				if (needFirst | needSecond)
				{
					await using MySqlCommand opsCmd = new MySqlCommand("SELECT `effect_type`,`status`,`payload_json` FROM `economy_effects` WHERE `op_id`=@s AND `effect_type` IN (@f,@n)", connection);
					opsCmd.Parameters.AddWithValue("@s", entry.SessionId);
					opsCmd.Parameters.AddWithValue("@f", "side_effects_first");
					opsCmd.Parameters.AddWithValue("@n", "side_effects_second");
					await using MySqlDataReader reader = await opsCmd.ExecuteReaderAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
					while (await reader.ReadAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
					{
						string a = reader.GetString(0);
						string a2 = reader.GetString(1);
						string text = (reader.IsDBNull(2) ? null : reader.GetString(2));
						bool flag = string.Equals(a, "side_effects_first", StringComparison.Ordinal);
						if (flag ? (!needFirst) : (!needSecond))
						{
							continue;
						}
						bool flag2 = string.Equals(a2, "applied", StringComparison.Ordinal);
						if (flag2)
						{
							if (flag)
							{
								entry.SideEffectsFirstApplied = true;
							}
							else
							{
								entry.SideEffectsSecondApplied = true;
							}
						}
						bool flag3 = TryParseSideEffectPayload(text, out int uuid, out int _, out long _, out List<int> _);
						if (flag3)
						{
							ApplyHydratedSideEffectPayload(entry, flag, text);
						}
						if (flag2 || (flag3 && uuid > 0))
						{
							fromEffects = true;
							if (!flag)
							{
							}
						}
					}
				}
				if (!fromJson && !fromEffects)
				{
					result = entry.PayloadReady;
				}
				else
				{
					entry.Ok = true;
					entry.PayloadReady = true;
					entry.SideEffectsApplied = entry.SideEffectsFirstApplied && entry.SideEffectsSecondApplied;
					result = true;
				}
			}
			return result;
		}
		catch (Exception arg)
		{
			Log.Write($"TryHydrateSideEffectsAsync Exception: {arg}");
			return false;
		}
	}

	private static bool TryHydrateSideEffectsFromResultJson(TradeCommitEntry entry, string? resultJson, out bool ownFirst, out bool ownSecond)
	{
		ownFirst = false;
		ownSecond = false;
		if (string.IsNullOrWhiteSpace(resultJson))
		{
			return false;
		}
		JObject jObject;
		try
		{
			jObject = JObject.Parse(resultJson);
		}
		catch
		{
			return false;
		}
		if (!(jObject["sideEffects"] is JObject jObject2))
		{
			return false;
		}
		int num = 0;
		string[] array = new string[2] { "side_effects_first", "side_effects_second" };
		foreach (string text in array)
		{
			if (!(jObject2[text] is JObject jObject3))
			{
				continue;
			}
			bool flag = string.Equals(text, "side_effects_first", StringComparison.Ordinal);
			int num2;
			if (jObject3.Value<bool?>("applied") != true)
			{
				num2 = (string.Equals(jObject3.Value<string>("status"), "applied", StringComparison.Ordinal) ? 1 : 0);
				if (num2 == 0)
				{
					goto IL_00ce;
				}
			}
			else
			{
				num2 = 1;
			}
			if (flag)
			{
				entry.SideEffectsFirstApplied = true;
			}
			else
			{
				entry.SideEffectsSecondApplied = true;
			}
			goto IL_00ce;
			IL_00ce:
			string text2 = jObject3.Value<string>("payload");
			bool flag2 = TryParseSideEffectPayload(text2, out int uuid, out int _, out long _, out List<int> _);
			if (flag2)
			{
				ApplyHydratedSideEffectPayload(entry, flag, text2);
			}
			if (num2 != 0 || (flag2 && uuid > 0))
			{
				num++;
				if (flag)
				{
					ownFirst = true;
				}
				else
				{
					ownSecond = true;
				}
			}
		}
		if (num == 0)
		{
			return false;
		}
		entry.Ok = true;
		entry.PayloadReady = true;
		entry.SideEffectsApplied = entry.SideEffectsFirstApplied && entry.SideEffectsSecondApplied;
		return true;
	}

	private static void ApplyHydratedSideEffectPayload(TradeCommitEntry entry, bool isFirst, string? payloadJson)
	{
		if (!TryParseSideEffectPayload(payloadJson, out int uuid, out int peerUuid, out long moneyOut, out List<int> bpItemIds))
		{
			return;
		}
		if (isFirst)
		{
			if (uuid > 0)
			{
				entry.FirstUuid = uuid;
			}
			if (peerUuid > 0 && entry.SecondUuid <= 0)
			{
				entry.SecondUuid = peerUuid;
			}
			entry.MoneyPlayer = moneyOut;
			entry.BpItemIdsFirst = bpItemIds;
		}
		else
		{
			if (uuid > 0)
			{
				entry.SecondUuid = uuid;
			}
			if (peerUuid > 0 && entry.FirstUuid <= 0)
			{
				entry.FirstUuid = peerUuid;
			}
			entry.MoneyTarget = moneyOut;
			entry.BpItemIdsSecond = bpItemIds;
		}
	}

	public static async Task<TradeSessionSnapshot?> LoadSnapshotAsync(long sessionId)
	{
		if (sessionId <= 0)
		{
			return null;
		}
		TradeSessionSnapshot result;
		await using (MySqlConnection connection = await OpenConnectionAsync().ConfigureAwait(continueOnCapturedContext: false))
		{
			result = await LoadSnapshotAsync(connection, null, sessionId).ConfigureAwait(continueOnCapturedContext: false);
		}
		return result;
	}

	public static async Task<TradeSessionSnapshot?> LoadSnapshotAsync(MySqlConnection connection, MySqlTransaction? tx, long sessionId)
	{
		TradeSessionSnapshot result;
		await using (MySqlCommand header = new MySqlCommand("SELECT `id`,`status`,`revision`,`actor_uuid`,`peer_uuid`,`expires_at`,`result_json`,`payload_json` FROM `economy_ops` WHERE `id`=@s AND `domain`='trade' LIMIT 1", connection, tx))
		{
			header.Parameters.AddWithValue("@s", sessionId);
			TradeSessionSnapshot tradeSessionSnapshot;
			await using (MySqlDataReader reader = await header.ExecuteReaderAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
			{
				tradeSessionSnapshot = ((await reader.ReadAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false)) ? BuildSnapshot(ReadHeader(reader)) : null);
			}
			result = tradeSessionSnapshot;
		}
		return result;
	}

	private static TradeSessionSnapshot BuildSnapshot(SessionHeader header)
	{
		TradeSessionSnapshot tradeSessionSnapshot = new TradeSessionSnapshot
		{
			SessionId = header.Id,
			Status = header.Status,
			OfferSeq = header.OfferSeq,
			FirstUuid = header.FirstUuid,
			SecondUuid = header.SecondUuid,
			ResultJson = header.ResultJson
		};
		Dictionary<int, TradeOfferState> dictionary = new Dictionary<int, TradeOfferState>();
		foreach (TradeOfferEntry offer in header.Payload.Offers)
		{
			switch (offer.Action)
			{
			case "set_money":
				tradeSessionSnapshot.Money[offer.Owner] = offer.Amount;
				break;
			case "remove_item":
				if (offer.SqlId.HasValue)
				{
					dictionary.Remove(offer.SqlId.Value);
				}
				break;
			case "add_item":
				if (offer.SqlId.HasValue)
				{
					dictionary[offer.SqlId.Value] = new TradeOfferState
					{
						OwnerUuid = offer.Owner,
						OfferSlot = offer.Slot,
						SqlId = offer.SqlId.Value,
						ItemId = offer.ItemId.GetValueOrDefault(),
						Count = offer.Count,
						SourceLocation = (offer.Location ?? "inventory"),
						SourceSlot = offer.SourceSlot
					};
				}
				break;
			}
		}
		tradeSessionSnapshot.Items.AddRange(dictionary.Values);
		return tradeSessionSnapshot;
	}

	public static async Task<long> FindActiveSessionIdAsync(int uuid)
	{
		if (uuid <= 0)
		{
			return 0L;
		}
		long result;
		await using (MySqlConnection connection = await OpenConnectionAsync().ConfigureAwait(continueOnCapturedContext: false))
		{
			long num;
			await using (MySqlCommand cmd = new MySqlCommand("SELECT `id` FROM `economy_ops` WHERE `domain`='trade' AND `active_key`=@ak AND (`actor_uuid`=@u OR `peer_uuid`=@u) LIMIT 1", connection))
			{
				cmd.Parameters.AddWithValue("@ak", "active");
				cmd.Parameters.AddWithValue("@u", uuid);
				object obj = await cmd.ExecuteScalarAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
				num = ((obj == null || obj == DBNull.Value) ? 0 : Convert.ToInt64(obj));
			}
			result = num;
		}
		return result;
	}

	private static SessionHeader ReadHeader(MySqlDataReader reader)
	{
		return new SessionHeader
		{
			Id = Convert.ToInt64(reader.GetValue(0)),
			Status = reader.GetString(1),
			OfferSeq = Convert.ToInt32(reader.GetValue(2)),
			FirstUuid = reader.GetInt32(3),
			SecondUuid = reader.GetInt32(4),
			ExpiresAt = (reader.IsDBNull(5) ? DateTime.MaxValue : reader.GetDateTime(5)),
			ResultJson = (reader.IsDBNull(6) ? null : reader.GetString(6)),
			Payload = ParsePayload(reader.IsDBNull(7) ? null : reader.GetString(7))
		};
	}

	internal static async Task<SessionHeader?> ReadSessionForUpdateAsync(MySqlConnection connection, MySqlTransaction tx, long sessionId, CancellationToken cancellationToken = default(CancellationToken))
	{
		if (!cancellationToken.CanBeCanceled)
		{
			cancellationToken = SqlExecutionScope.CurrentToken;
		}
		SessionHeader result;
		await using (MySqlCommand cmd = new MySqlCommand("SELECT `id`,`status`,`revision`,`actor_uuid`,`peer_uuid`,`expires_at`,`result_json`,`payload_json` FROM `economy_ops` WHERE `id`=@s AND `domain`='trade' LIMIT 1 FOR UPDATE", connection, tx))
		{
			cmd.Parameters.AddWithValue("@s", sessionId);
			SessionHeader sessionHeader;
			await using (MySqlDataReader reader = await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false))
			{
				sessionHeader = ((await reader.ReadAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false)) ? ReadHeader(reader) : null);
			}
			result = sessionHeader;
		}
		return result;
	}

	internal static async Task TerminateInTxAsync(MySqlConnection connection, MySqlTransaction tx, long sessionId, string status, string? reason, CancellationToken cancellationToken = default(CancellationToken))
	{
		if (!cancellationToken.CanBeCanceled)
		{
			cancellationToken = SqlExecutionScope.CurrentToken;
		}
		DateTime nowMsk = ServerTime.NowMsk;
		await using MySqlCommand session = new MySqlCommand("UPDATE `economy_ops` SET `status`=@st, `terminal_reason`=@r, `active_key`=NULL, `updated_at`=@now, `completed_at`=IFNULL(`completed_at`,@now), `cancelled_at`=IF(@st='cancelled', IFNULL(`cancelled_at`,@now), `cancelled_at`), `expired_at`=IF(@st='expired', IFNULL(`expired_at`,@now), `expired_at`) WHERE `id`=@s", connection, tx);
		session.Parameters.AddWithValue("@st", status);
		session.Parameters.AddWithValue("@r", ((object)reason) ?? ((object)DBNull.Value));
		session.Parameters.AddWithValue("@now", nowMsk);
		session.Parameters.AddWithValue("@s", sessionId);
		await session.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static async Task ReleaseNonSessionTradeLocksInTxAsync(MySqlConnection connection, MySqlTransaction tx, int low, int high, DateTime now)
	{
		await using MySqlCommand cmd = new MySqlCommand("UPDATE `economy_ops` SET `active_key`=NULL, `updated_at`=@now WHERE `domain`='trade' AND `op_type`<>@ot AND `active_key` IS NOT NULL AND (`actor_uuid` IN (@a,@b) OR `peer_uuid` IN (@a,@b))", connection, tx);
		cmd.Parameters.AddWithValue("@now", now);
		cmd.Parameters.AddWithValue("@ot", "session");
		cmd.Parameters.AddWithValue("@a", low);
		cmd.Parameters.AddWithValue("@b", high);
		await cmd.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static async Task TerminateActiveForParticipantInTxAsync(MySqlConnection connection, MySqlTransaction tx, int uuid, string status, string reason)
	{
		List<long> ids = new List<long>();
		await using (MySqlCommand select = new MySqlCommand("SELECT `id` FROM `economy_ops` WHERE `domain`='trade' AND `op_type`=@ot AND `active_key` IS NOT NULL AND (`actor_uuid`=@u OR `peer_uuid`=@u) FOR UPDATE", connection, tx))
		{
			select.Parameters.AddWithValue("@ot", "session");
			select.Parameters.AddWithValue("@u", uuid);
			await using MySqlDataReader reader = await select.ExecuteReaderAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			while (await reader.ReadAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
			{
				ids.Add(Convert.ToInt64(reader.GetValue(0)));
			}
		}
		foreach (long item in ids)
		{
			await TerminateInTxAsync(connection, tx, item, status, reason).ConfigureAwait(continueOnCapturedContext: false);
		}
	}

	private static async Task<MySqlConnection> OpenConnectionAsync(CancellationToken cancellationToken = default(CancellationToken))
	{
		using CancellationTokenSource budget = SqlExecutionScope.CreateBudget(cancellationToken);
		using (SqlExecutionScope.Enter(budget.Token))
		{
			cancellationToken = budget.Token;
			MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
			MySqlConnection connection = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase));
			try
			{
				await connection.OpenAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
				return connection;
			}
			catch
			{
				await connection.DisposeAsync().ConfigureAwait(continueOnCapturedContext: false);
				throw;
			}
		}
	}
}
