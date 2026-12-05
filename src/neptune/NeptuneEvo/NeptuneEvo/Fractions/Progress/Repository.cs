using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GTANetworkAPI;
using MySqlConnector;
using NeptuneEvo.Accounts;
using NeptuneEvo.Accounts.Models;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Cases;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Database.Models;
using NeptuneEvo.Debugs;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Utils;
using NeptuneEvo.Utils.Sync;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Redage.SDK;

namespace NeptuneEvo.Fractions.Progress;

public sealed class Repository : Script
{
	private static readonly JObject Catalog = LoadCatalog();

	private static readonly ConcurrentDictionary<string, byte> Completed = new ConcurrentDictionary<string, byte>();

	private static JObject LoadCatalog()
	{
		using Stream stream = typeof(Repository).Assembly.GetManifestResourceStream("NeptuneEvo.FractionProgress.json") ?? throw new InvalidOperationException("Fraction progress catalog missing");
		using StreamReader streamReader = new StreamReader(stream);
		return JObject.Parse(streamReader.ReadToEnd());
	}

	public static string? Branch(int fractionId)
	{
		switch (fractionId)
		{
		case 7:
		case 9:
		case 18:
			return "police";
		case 14:
			return "army";
		default:
			return null;
		}
	}

	private static IEnumerable<JToken> Tasks(string branch)
	{
		return ((JArray)Catalog["branches"][branch]).Children();
	}

	private static IEnumerable<JToken> Rewards(string branch)
	{
		return ((JArray)Catalog["rewards"][branch]).Children();
	}

	private static int? RewardCaseId(JToken reward)
	{
		string text = reward.Value<string>("caseName");
		if (!(text == "vehicles"))
		{
			if (text == "default")
			{
				return RouletteCaseNames.ResolveRegularCaseId();
			}
			return null;
		}
		return RouletteCaseNames.ResolvePremiumCarCaseId();
	}

	private static string Bag(long accountId, string branch)
	{
		return $"fraction_progress_{accountId}:{branch}";
	}

	private static int Points(string branch, IReadOnlyDictionary<string, int> progress)
	{
		return (from task in Tasks(branch)
			where progress.TryGetValue(task.Value<string>("id"), out var value) && value >= task.Value<int>("target")
			select task).Sum((JToken task) => task.Value<int>("stars"));
	}

	public static void Record(ExtPlayer player, string taskId, int amount = 1, string? receipt = null)
	{
		long accountId = player.GetAccountData()?.AccountId ?? 0;
		int uuid = player.GetUUID();
		string branch = Branch(player.GetFractionId());
		if (accountId <= 0 || uuid <= 0 || branch == null || amount <= 0)
		{
			return;
		}
		JToken jToken = Tasks(branch).FirstOrDefault((JToken task) => task.Value<string>("id") == taskId);
		if (jToken == null)
		{
			return;
		}
		int target = jToken.Value<int>("target");
		string completedKey = $"{accountId}:{branch}:{taskId}";
		if (Completed.ContainsKey(completedKey))
		{
			return;
		}
		int delta = Math.Min(amount, target);
		string eventReceipt = receipt ?? Guid.NewGuid().ToString("N");
		string operationKey = "fraction_progress:" + EconomyOps.HashPayload(JsonConvert.SerializeObject(new
		{
			accountId = accountId,
			branch = branch,
			taskId = taskId,
			receipt = eventReceipt
		}));
		bool completed = false;
		EconomyGrants.ScheduleCharacterCredit(operationKey, async (CancellationToken ct) =>
		{
			using (SqlExecutionScope.Enter(ct))
			{
				InventoryDomainService.ExecuteResult executeResult = await InventoryDomainService.ExecuteAsync(operationKey, "fraction_progress", uuid, InventoryWriteChannel.OrderedBagKeys(Bag(accountId, branch)), async (MySqlConnection connection, MySqlTransaction transaction) =>
				{
					await RecordInTransactionAsync(connection, transaction, accountId, branch, taskId, delta, eventReceipt, ct).ConfigureAwait(continueOnCapturedContext: false);
					Dictionary<string, int> dictionary = await ReadProgressAsync(connection, transaction, accountId, branch).ConfigureAwait(continueOnCapturedContext: false);
					completed = dictionary.TryGetValue(taskId, out var value) && value >= target;
					return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "[]");
				}, JsonConvert.SerializeObject(new { accountId, branch, taskId, delta }), recordOperation: true, projectViaOutbox: true).ConfigureAwait(continueOnCapturedContext: false);
				if (executeResult.Ok & completed)
				{
					if (Completed.Count >= 50000)
					{
						Completed.Clear();
					}
					Completed.TryAdd(completedKey, 0);
				}
				return executeResult.Ok || executeResult.Error == "operation_mismatch";
			}
		}, new DurableWorkOptions
		{
			OwnerUuid = uuid,
			MaxAttempts = int.MaxValue
		});
	}

	public static async Task<bool> RecordInTransactionAsync(MySqlConnection connection, MySqlTransaction transaction, long accountId, string branch, string taskId, int amount, string receipt, CancellationToken cancellationToken = default(CancellationToken))
	{
		bool flag = accountId <= 0;
		if (!flag)
		{
			bool flag2 = ((branch == "police" || branch == "army") ? true : false);
			flag = !flag2;
		}
		if (flag || amount <= 0 || string.IsNullOrWhiteSpace(receipt))
		{
			return false;
		}
		JToken jToken = Tasks(branch).FirstOrDefault((JToken task) => task.Value<string>("id") == taskId);
		if (jToken == null)
		{
			return false;
		}
		int target = jToken.Value<int>("target");
		await SqlTransactionTables.RequireInnoDbAsync(connection, transaction, cancellationToken, "account_fraction_progress", "account_fraction_progress_events").ConfigureAwait(continueOnCapturedContext: false);
		using MySqlCommand ensure = new MySqlCommand("INSERT IGNORE INTO account_fraction_progress(account_id,branch,task_id,progress,updated_at) VALUES(@account,@branch,@task,0,@now)", connection, transaction);
		ensure.Parameters.AddWithValue("@account", accountId);
		ensure.Parameters.AddWithValue("@branch", branch);
		ensure.Parameters.AddWithValue("@task", taskId);
		ensure.Parameters.AddWithValue("@now", ServerTime.NowMsk);
		await ensure.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
		using MySqlCommand query = new MySqlCommand("SELECT progress FROM account_fraction_progress WHERE account_id=@account AND branch=@branch AND task_id=@task FOR UPDATE", connection, transaction);
		query.Parameters.AddWithValue("@account", accountId);
		query.Parameters.AddWithValue("@branch", branch);
		query.Parameters.AddWithValue("@task", taskId);
		if (Convert.ToInt32(await query.ExecuteScalarAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false)) >= target)
		{
			return false;
		}
		using MySqlCommand recordEvent = new MySqlCommand("INSERT IGNORE INTO account_fraction_progress_events(account_id,branch,task_id,event_hash,created_at) VALUES(@account,@branch,@task,@event,@now)", connection, transaction);
		recordEvent.Parameters.AddWithValue("@account", accountId);
		recordEvent.Parameters.AddWithValue("@branch", branch);
		recordEvent.Parameters.AddWithValue("@task", taskId);
		recordEvent.Parameters.AddWithValue("@event", EconomyOps.HashPayload(receipt));
		recordEvent.Parameters.AddWithValue("@now", ServerTime.NowMsk);
		if (await recordEvent.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false) != 1)
		{
			return false;
		}
		using MySqlCommand update = new MySqlCommand("UPDATE account_fraction_progress SET progress=LEAST(@target,progress+@delta),updated_at=@now WHERE account_id=@account AND branch=@branch AND task_id=@task", connection, transaction);
		update.Parameters.AddWithValue("@account", accountId);
		update.Parameters.AddWithValue("@branch", branch);
		update.Parameters.AddWithValue("@task", taskId);
		update.Parameters.AddWithValue("@delta", Math.Min(amount, target));
		update.Parameters.AddWithValue("@target", target);
		update.Parameters.AddWithValue("@now", ServerTime.NowMsk);
		return await update.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false) == 1;
	}

	public static void RecordWarehouseTake(ExtPlayer player, IReadOnlyList<ItemLedger.MutationSnap> snaps, string? sourceDataId = null, string? targetDataId = null, bool swap = false)
	{
		int uuid = player.GetUUID();
		int fractionId = player.GetFractionId();
		int backpackId = NeptuneEvo.Chars.Repository.isBackpackItemsData(player);
		if (swap && OwnBag(sourceDataId) && targetDataId == $"Fraction_{fractionId}")
		{
			string text = targetDataId;
			string text2 = sourceDataId;
			targetDataId = text2;
			sourceDataId = text;
		}
		if (sourceDataId == $"Fraction_{fractionId}" && OwnBag(targetDataId) && Branch(fractionId) != null && snaps.Any((ItemLedger.MutationSnap snap) => snap.DataId == sourceDataId) && snaps.Any((ItemLedger.MutationSnap snap) => snap.DataId == targetDataId && !snap.Deleted && snap.Count > 0))
		{
			Record(player, "take_item", 1, "move:" + EconomyOps.HashPayload(JsonConvert.SerializeObject(from snap in snaps
				orderby snap.AutoId, snap.DataId, snap.Location
				select snap)));
		}
		bool OwnBag(string? dataId)
		{
			if (!(dataId == $"char_{uuid}"))
			{
				if (backpackId > 0)
				{
					return dataId == $"backpack_{backpackId}";
				}
				return false;
			}
			return true;
		}
	}

	private static async Task<Dictionary<string, int>> ReadProgressAsync(MySqlConnection connection, MySqlTransaction transaction, long accountId, string branch)
	{
		using MySqlCommand query = new MySqlCommand("SELECT task_id,progress FROM account_fraction_progress WHERE account_id=@account AND branch=@branch FOR UPDATE", connection, transaction);
		query.Parameters.AddWithValue("@account", accountId);
		query.Parameters.AddWithValue("@branch", branch);
		Dictionary<string, int> result = new Dictionary<string, int>();
		Dictionary<string, int> result2;
		await using (MySqlDataReader reader = await query.ExecuteReaderAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
		{
			while (await reader.ReadAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
			{
				result[reader.GetString(0)] = reader.GetInt32(1);
			}
			result2 = result;
		}
		return result2;
	}

	[CustomEvent("server.fraction.progress.load")]
	public static void Load(ExtPlayer player, string branch = "")
	{
		Queue(player, branch, claim: false);
	}

	[CustomEvent("server.fraction.progress.claim")]
	public static void Claim(ExtPlayer player, string branch, int rewardId)
	{
		Queue(player, branch, claim: true, rewardId);
	}

	private static void Queue(ExtPlayer player, string branch, bool claim, int rewardId = 0)
	{
		AccountData account = player.GetAccountData();
		CharacterData character = player.GetCharacterData();
		SessionData session = player.GetSessionData();
		if (account == null || account.AccountId <= 0 || character == null || session == null || !session.IsConnect)
		{
			return;
		}
		if (branch == "")
		{
			branch = Branch(player.GetFractionId()) ?? "police";
		}
		if ((!(branch == "police") && !(branch == "army")) || 1 == 0)
		{
			ClientEvents.client_fraction_progress_data(player, JsonConvert.SerializeObject(new
			{
				branch = branch,
				claiming = false,
				error = "Неизвестная ветка прогресса."
			}));
			return;
		}
		string selected = branch;
		int uuid = player.GetUUID();
		if (uuid > 0)
		{
			long accountId = account.AccountId;
			int playerId = player.Value;
			int generation = session.SessionGeneration;
			if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
			{
				using (SqlExecutionScope.Enter(ct))
				{
					string message = "";
					try
					{
						if (!(await Trigger.RunOnMainThreadAsync(() => IsCurrent(live), ct, "Queue", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Progress\\Repository.cs", 193).ConfigureAwait(continueOnCapturedContext: false)))
						{
							return;
						}
						if (claim)
						{
							message = await ClaimAsync(accountId, uuid, selected, rewardId, character, () => Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player2) && IsCurrent(player2)).ConfigureAwait(continueOnCapturedContext: false);
						}
						string payload = await ReadViewAsync(accountId, selected, message).ConfigureAwait(continueOnCapturedContext: false);
						await Trigger.RunOnMainThreadAsync(() =>
						{
							if (Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player2) && IsCurrent(player2))
							{
								ClientEvents.client_fraction_progress_data(player2, payload);
								if (claim)
								{
									NeptuneEvo.Chars.Repository.ResyncOpenInventoryUi(player2);
								}
							}
						}, ct, "Queue", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Progress\\Repository.cs", 197).ConfigureAwait(continueOnCapturedContext: false);
					}
					catch (Exception e)
					{
						NeptuneEvo.Debugs.Repository.Exception(e);
						await Trigger.RunOnMainThreadAsync(() =>
						{
							if (Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player2) && IsCurrent(player2))
							{
								ClientEvents.client_fraction_progress_data(player2, JsonConvert.SerializeObject(new
								{
									branch = selected,
									claiming = false,
									error = "Прогресс временно недоступен. Попробуйте ещё раз."
								}));
							}
						}, "Queue", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Progress\\Repository.cs", 209).ConfigureAwait(continueOnCapturedContext: false);
					}
				}
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Queue", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Progress\\Repository.cs", 187) != TaskQueueAdmitResult.Accepted)
			{
				ClientEvents.client_fraction_progress_data(player, JsonConvert.SerializeObject(new
				{
					branch = selected,
					claiming = false,
					error = "Сервис перегружен. Попробуйте ещё раз."
				}));
			}
		}
		bool IsCurrent(ExtPlayer current)
		{
			if (current.GetUUID() == uuid && current.GetAccountData() == account && current.GetCharacterData() == character)
			{
				return current.GetSessionData() == session;
			}
			return false;
		}
	}

	private static async Task<string> ClaimAsync(long accountId, int uuid, string branch, int rewardId, CharacterData character, Func<bool> validateActor)
	{
		JToken reward = Rewards(branch).FirstOrDefault((JToken entry) => entry.Value<int>("id") == rewardId);
		if (rewardId <= 0 || reward == null)
		{
			return "Неизвестная награда.";
		}
		StorefrontPurchase projection = new StorefrontPurchase
		{
			AccountId = checked((int)accountId),
			Uuid = uuid
		};
		string operationKey = $"fraction_progress_claim:{accountId}:{branch}:{rewardId}:{projection.Id}";
		IReadOnlyList<string> bagKeys = InventoryWriteChannel.OrderedBagKeys(Bag(accountId, branch), $"warehouse_{uuid}");
		InventoryDomainService.ExecuteResult executeResult = await InventoryWriteChannel.RunAsync(bagKeys, (CancellationToken ct) => EconomyWriteCoordinator.RunAsync(new string[2]
		{
			EconomyWriteCoordinator.Character(uuid),
			"account:" + accountId
		}, () => NeptuneEvo.Character.Cases.Repository.RunExclusiveAsync(uuid, async () =>
		{
			if (!(await Trigger.RunOnMainThreadAsync(validateActor, ct, "ClaimAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Progress\\Repository.cs", 232).ConfigureAwait(continueOnCapturedContext: false)))
			{
				return new InventoryDomainService.ExecuteResult
				{
					Error = "player_changed"
				};
			}
			if (reward.Value<string>("type") == "money")
			{
				if (!(await EconomyLedger.DrainCharacterAsync(uuid).ConfigureAwait(continueOnCapturedContext: false)))
				{
					return new InventoryDomainService.ExecuteResult
					{
						Error = "money_unavailable"
					};
				}
				if ((uint)(await Money.FlushMoneyHeldAsync(uuid).ConfigureAwait(continueOnCapturedContext: false) - 3) <= 1u)
				{
					return new InventoryDomainService.ExecuteResult
					{
						Error = "money_unavailable"
					};
				}
			}
			long? money = null;
			Dictionary<byte, byte> cases = null;
			InventoryDomainService.ExecuteResult granted = await InventoryDomainService.ExecuteAsync(operationKey, "fraction_progress_claim", uuid, bagKeys, async (MySqlConnection connection, MySqlTransaction transaction) =>
			{
				CancellationToken token = SqlExecutionScope.CurrentToken;
				await SqlTransactionTables.RequireInnoDbAsync(connection, transaction, token, "accounts", "characters", "account_fraction_progress", "account_fraction_progress_claims", "items_data", "economy_ops", "economy_effects").ConfigureAwait(continueOnCapturedContext: false);
				if (!(await Trigger.RunOnMainThreadAsync(validateActor, token, "ClaimAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Progress\\Repository.cs", 250).ConfigureAwait(continueOnCapturedContext: false)))
				{
					return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:player_changed");
				}
				using MySqlCommand target = new MySqlCommand("SELECT 1 FROM characters WHERE uuid=@uuid FOR UPDATE", connection, transaction);
				target.Parameters.AddWithValue("@uuid", uuid);
				if (await target.ExecuteScalarAsync(token).ConfigureAwait(continueOnCapturedContext: false) == null)
				{
					return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:player_changed");
				}
				using MySqlCommand recipient = new MySqlCommand("SELECT 1 FROM accounts WHERE id=@account AND (character1=@uuid OR character2=@uuid OR character3=@uuid) LIMIT 1 FOR UPDATE", connection, transaction);
				recipient.Parameters.AddWithValue("@account", accountId);
				recipient.Parameters.AddWithValue("@uuid", uuid);
				if (await recipient.ExecuteScalarAsync(token).ConfigureAwait(continueOnCapturedContext: false) == null)
				{
					return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:player_changed");
				}
				Dictionary<string, int> progress = await ReadProgressAsync(connection, transaction, accountId, branch).ConfigureAwait(continueOnCapturedContext: false);
				if (Points(branch, progress) < reward.Value<int>("required"))
				{
					return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:not_enough_stars");
				}
				using MySqlCommand claim = new MySqlCommand("INSERT IGNORE INTO account_fraction_progress_claims(account_id,branch,reward_id,recipient_uuid,claimed_at) VALUES(@account,@branch,@reward,@uuid,@now)", connection, transaction);
				claim.Parameters.AddWithValue("@account", accountId);
				claim.Parameters.AddWithValue("@branch", branch);
				claim.Parameters.AddWithValue("@reward", rewardId);
				claim.Parameters.AddWithValue("@uuid", uuid);
				claim.Parameters.AddWithValue("@now", ServerTime.NowMsk);
				if (await claim.ExecuteNonQueryAsync(token).ConfigureAwait(continueOnCapturedContext: false) != 1)
				{
					return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:already_claimed");
				}
				List<ItemLedger.MutationSnap> snaps = new List<ItemLedger.MutationSnap>();
				switch (reward.Value<string>("type"))
				{
				case "item":
				{
					ItemLedger.CommitPlanResult commitPlanResult = await ItemLedger.TryCommitPlanAsync(connection, transaction, $"warehouse_{uuid}", "warehouse", (ItemId)reward.Value<int>("itemId"), reward.Value<int>("count"), reward.Value<string>("data") ?? "", 10000, stack: true, 0, initializeFoodData: true).ConfigureAwait(continueOnCapturedContext: false);
					if (!commitPlanResult.Ok)
					{
						return (Snaps: snaps, ResultJson: "fail:no_space");
					}
					snaps.AddRange(commitPlanResult.Snaps);
					break;
				}
				case "money":
				{
					projection.Cash = reward.Value<long>("amount");
					if (projection.Cash <= 0)
					{
						return (Snaps: snaps, ResultJson: "fail:invalid_reward");
					}
					await SqlTransactionTables.RequireInnoDbAsync(connection, transaction, token, "economy_ledger").ConfigureAwait(continueOnCapturedContext: false);
					string creditKey = operationKey + ":cash";
					bool flag = !(await EconomyLedger.EnqueueInTransaction(connection, transaction, creditKey, "character", uuid, projection.Cash, "fraction_progress_reward", requireFunds: false, null, null, "cash", token).ConfigureAwait(continueOnCapturedContext: false));
					if (!flag)
					{
						flag = !(await EconomyLedger.TryApplyCharacterCreditByKeyInTx(connection, transaction, creditKey).ConfigureAwait(continueOnCapturedContext: false));
					}
					if (flag)
					{
						return (Snaps: snaps, ResultJson: "fail:money_unavailable");
					}
					using (MySqlCommand balance = new MySqlCommand("SELECT money FROM characters WHERE uuid=@uuid", connection, transaction))
					{
						balance.Parameters.AddWithValue("@uuid", uuid);
						money = Convert.ToInt64(await balance.ExecuteScalarAsync(token).ConfigureAwait(continueOnCapturedContext: false));
					}
					break;
				}
				case "case":
				{
					int? caseId = RewardCaseId(reward);
					int count = reward.Value<int>("count");
					if (!caseId.HasValue || caseId.Value < 0 || caseId.Value > 255 || count <= 0 || count > 255)
					{
						return (Snaps: snaps, ResultJson: "fail:case_unavailable");
					}
					await SqlTransactionTables.RequireInnoDbAsync(connection, transaction, token, "cases").ConfigureAwait(continueOnCapturedContext: false);
					using (MySqlCommand balance = new MySqlCommand("SELECT `cases` FROM `cases` WHERE uuid=@uuid FOR UPDATE", connection, transaction))
					{
						balance.Parameters.AddWithValue("@uuid", uuid);
						object obj = await balance.ExecuteScalarAsync(token).ConfigureAwait(continueOnCapturedContext: false);
						cases = ((obj == null || obj == DBNull.Value) ? new Dictionary<byte, byte>() : (JsonConvert.DeserializeObject<Dictionary<byte, byte>>(Convert.ToString(obj) ?? "") ?? throw new InvalidOperationException("Fraction reward cases unavailable")));
					}
					cases.TryGetValue((byte)caseId.Value, out var value);
					if (value + count > 255)
					{
						return (Snaps: snaps, ResultJson: "fail:case_limit");
					}
					cases[(byte)caseId.Value] = (byte)(value + count);
					using (MySqlCommand balance = new MySqlCommand("INSERT INTO `cases`(uuid,`cases`) VALUES(@uuid,@cases) ON DUPLICATE KEY UPDATE `cases`=VALUES(`cases`)", connection, transaction))
					{
						balance.Parameters.AddWithValue("@uuid", uuid);
						balance.Parameters.AddWithValue("@cases", JsonConvert.SerializeObject(cases));
						await balance.ExecuteNonQueryAsync(token).ConfigureAwait(continueOnCapturedContext: false);
					}
					projection.Cases[(byte)caseId.Value] = (byte)count;
					break;
				}
				default:
					return (Snaps: snaps, ResultJson: "fail:invalid_reward");
				}
				if (projection.Cases.Count > 0)
				{
					await EconomyEffects.EnqueueInTransaction(connection, transaction, "fraction_progress", operationKey, projection.ProjectionKey, JsonConvert.SerializeObject(projection)).ConfigureAwait(continueOnCapturedContext: false);
				}
				return (Snaps: snaps, ResultJson: (snaps.Count == 0) ? "[]" : null);
			}, JsonConvert.SerializeObject(new { accountId, branch, rewardId, uuid }), recordOperation: true, projectViaOutbox: true).ConfigureAwait(continueOnCapturedContext: false);
			if (granted.Ok)
			{
				if (money.HasValue || cases != null)
				{
					await Trigger.RunOnMainThreadAsync(() =>
					{
						if (money.HasValue)
						{
							using (PlayerSyncLocks.AcquireCharacterLock(uuid))
							{
								character.Money = money.Value;
							}
							EconomyRamProjection.SyncMoneyFromSqlHeld(uuid, money.Value);
						}
						if (cases != null)
						{
							character.CasesData.Cases = cases;
							ExtPlayer playerByUUID = Main.GetPlayerByUUID(uuid);
							CharacterData characterData = (((object)playerByUUID != null) ? playerByUUID.GetCharacterData() : null);
							if (characterData != null && characterData.UUID == uuid)
							{
								characterData.CasesData.Cases = cases;
								NeptuneEvo.Character.Cases.Repository.Init(playerByUUID, characterData.CasesData);
							}
						}
					}, CancellationToken.None, "ClaimAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Progress\\Repository.cs", 333).ConfigureAwait(continueOnCapturedContext: false);
				}
				await InventoryDomainService.ApplyLocalProjectionAsync(granted.Snaps).ConfigureAwait(continueOnCapturedContext: false);
			}
			return granted;
		}, ct), 5000, ct), SqlExecutionScope.CurrentToken, operationKey).ConfigureAwait(continueOnCapturedContext: false);
		if (executeResult.Ok)
		{
			if (projection.Cases.Count > 0)
			{
				await EconomyEffects.DispatchCommittedSafeAsync(projection.ProjectionKey).ConfigureAwait(continueOnCapturedContext: false);
			}
			return (reward.Value<string>("type") == "item") ? "Награда получена. Заберите её в личном складе." : "Награда получена.";
		}
		string result;
		if (executeResult.Error == "already_claimed")
		{
			result = "Эта награда уже получена аккаунтом.";
		}
		else if (executeResult.Error == "not_enough_stars")
		{
			result = "Недостаточно звёзд.";
		}
		else if (executeResult.Error == "case_unavailable")
		{
			result = "Кейс временно недоступен. Попробуйте ещё раз.";
		}
		else
		{
			result = ((executeResult.Error == "case_limit") ? "Достигнут лимит кейсов этого типа." : "Не удалось выдать награду. Попробуйте ещё раз.");
		}
		return result;
	}

	private static async Task<string> ReadViewAsync(long accountId, string branch, string message)
	{
		using MySqlCommand query = new MySqlCommand("SELECT task_id,progress FROM account_fraction_progress WHERE account_id=@account AND branch=@branch");
		query.Parameters.AddWithValue("@account", accountId);
		query.Parameters.AddWithValue("@branch", branch);
		using DataTable rows = await MySQL.QueryReadAsync(query, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
		if (rows == null)
		{
			throw new InvalidOperationException("Fraction progress unavailable");
		}
		Dictionary<string, int> progress = new Dictionary<string, int>();
		foreach (DataRow row in rows.Rows)
		{
			if (row != null)
			{
				progress[Convert.ToString(row["task_id"]) ?? string.Empty] = Convert.ToInt32(row["progress"]);
			}
		}
		using MySqlCommand claims = new MySqlCommand("SELECT reward_id FROM account_fraction_progress_claims WHERE account_id=@account AND branch=@branch");
		claims.Parameters.AddWithValue("@account", accountId);
		claims.Parameters.AddWithValue("@branch", branch);
		using DataTable dataTable = await MySQL.QueryReadAsync(claims, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
		if (dataTable == null)
		{
			throw new InvalidOperationException("Fraction reward state unavailable");
		}
		HashSet<int> claimedIds = new HashSet<int>();
		foreach (DataRow row2 in dataTable.Rows)
		{
			if (row2 != null)
			{
				claimedIds.Add(Convert.ToInt32(row2["reward_id"]));
			}
		}
		return JsonConvert.SerializeObject(new
		{
			branch = branch,
			points = Points(branch, progress),
			maxPoints = Rewards(branch).Max((JToken reward) => reward.Value<int>("required")),
			availablePoints = Tasks(branch).Sum((JToken task) => task.Value<int>("stars")),
			claiming = false,
			message = message,
			rewards = from reward in Rewards(branch)
				select new
				{
					id = reward.Value<int>("id"),
					title = reward.Value<string>("title"),
					itemId = reward.Value<int>("itemId"),
					count = reward.Value<int>("count"),
					required = reward.Value<int>("required"),
					color = reward.Value<string>("color"),
					type = reward.Value<string>("type"),
					amount = reward.Value<int>("amount"),
					image = (reward.Value<string>("image") ?? ((!(reward.Value<string>("type") == "case")) ? null : NeptuneEvo.Chars.Repository.RouletteCasesData?.FirstOrDefault((RouletteCaseData entry) => entry != null && entry.CaseId == RewardCaseId(reward))?.Image)),
					claimed = claimedIds.Contains(reward.Value<int>("id"))
				},
			tasks = from task in Tasks(branch)
				select new
				{
					id = task.Value<string>("id"),
					title = task.Value<string>("title"),
					description = task.Value<string>("description"),
					stars = task.Value<int>("stars"),
					target = task.Value<int>("target"),
					progress = (progress.TryGetValue(task.Value<string>("id"), out var value) ? Math.Min(value, task.Value<int>("target")) : 0)
				}
		});
	}
}
