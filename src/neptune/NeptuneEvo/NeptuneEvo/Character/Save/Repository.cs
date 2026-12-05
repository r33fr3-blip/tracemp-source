using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;
using Database;
using GTANetworkAPI;
using LinqToDB;
using LinqToDB.Linq;
using MySqlConnector;
using NeptuneEvo.Accounts;
using NeptuneEvo.Accounts.Models;
using NeptuneEvo.BattlePass;
using NeptuneEvo.BattlePass.Models;
using NeptuneEvo.Character.BindConfig;
using NeptuneEvo.Character.Config;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Core;
using NeptuneEvo.Core.ClientEventHandlers;
using NeptuneEvo.Debugs;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Fractions.Progress;
using NeptuneEvo.Handles;
using NeptuneEvo.MoneySystem;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Players.Phone;
using NeptuneEvo.Players.Phone.Models;
using NeptuneEvo.Quests;
using NeptuneEvo.Utils;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Redage.SDK;
using Redage.SDK.Models;

namespace NeptuneEvo.Character.Save;

public class Repository
{
	private static readonly nLog Log = new nLog("Core.Character.Save");

	public static async Task<(bool Committed, bool OutcomeKnown, int TraceCoins, int RubleCoins)> SaveAppearanceSqlAsync(ServerBD db, long accountId, string operationId, CharacterSaveSnapshot snapshot, bool paid, CancellationToken ct, Func<MySqlConnection, MySqlTransaction, CancellationToken, Task<List<ItemLedger.MutationSnap>>>? inventory = null, string? inventoryPayloadJson = null)
	{
		string payload = AppearanceRequest(db, accountId, operationId, snapshot, paid, inventoryPayloadJson);
		if (db.Transaction != null)
		{
			throw new InvalidOperationException("Appearance save requires its own transaction");
		}
		if (inventory == null != (inventoryPayloadJson == null))
		{
			throw new ArgumentException("Appearance inventory callback and payload must both be supplied", "inventory");
		}
		string key = "appearance:save:" + operationId;
		int traceCoins = -1;
		int rubleCoins = -1;
		bool writesComplete = false;
		bool receiptConfirmed = false;
		bool rejected = false;
		try
		{
			await SqlSaveTransaction.RunAsync(db, async (CancellationToken token) =>
			{
				MySqlConnection connection = (db.TryGetDbConnection() as MySqlConnection) ?? throw new InvalidOperationException("Appearance save connection missing");
				MySqlTransaction transaction = (db.Transaction as MySqlTransaction) ?? throw new InvalidOperationException("Appearance save transaction missing");
				List<string> list = new List<string> { "accounts", "characters", "customization", "questschar", "bindcfg", "chatcfg", "economy_ops", "economy_ledger", "economy_effects" };
				if (snapshot.BattlePass != null)
				{
					list.Add("battlepass");
				}
				if (snapshot.PhoneSettings != null)
				{
					list.Add("phoneinfo");
				}
				if (inventory != null)
				{
					list.Add("items_data");
				}
				await SqlTransactionTables.RequireInnoDbAsync(connection, transaction, token, list.ToArray()).ConfigureAwait(continueOnCapturedContext: false);
				(bool OwnsCharacter, int TraceCoins, int RubleCoins) account = await ReadAppearanceAccountAsync(connection, transaction, accountId, snapshot.Uuid, token).ConfigureAwait(continueOnCapturedContext: false);
				traceCoins = account.TraceCoins;
				rubleCoins = account.RubleCoins;
				EconomyOpRow economyOpRow = await EconomyOps.ReadByKeyForUpdateAsync(connection, transaction, key).ConfigureAwait(continueOnCapturedContext: false);
				if (economyOpRow != null)
				{
					if (!AppearanceReceiptMatches(economyOpRow, payload, snapshot.Uuid) || !EconomyOps.IsTerminalSuccess(economyOpRow.Status))
					{
						rejected = true;
						throw new InvalidOperationException("Appearance receipt identity or status conflict");
					}
					receiptConfirmed = true;
				}
				else
				{
					if (!account.OwnsCharacter)
					{
						rejected = true;
						throw new InvalidOperationException("Appearance character does not belong to the original account");
					}
					await using (MySqlCommand character = new MySqlCommand("SELECT `bank` FROM `characters` WHERE `uuid`=@uuid FOR UPDATE", connection, transaction))
					{
						character.Parameters.AddWithValue("@uuid", snapshot.Uuid);
						object obj = await character.ExecuteScalarAsync(token).ConfigureAwait(continueOnCapturedContext: false);
						if (obj == null || (snapshot.Bank > 0 && (obj == DBNull.Value || Convert.ToInt32(obj) != snapshot.Bank)))
						{
							rejected = true;
							throw new InvalidOperationException("Appearance character save source changed");
						}
					}
					EconomyOpRow operation = await EconomyOps.EnsureInTransaction(connection, transaction, key, "appearance", "save", payload, snapshot.Uuid, 0, accountId).ConfigureAwait(continueOnCapturedContext: false);
					if (operation == null || !AppearanceReceiptMatches(operation, payload, snapshot.Uuid) || operation.Status != "pending")
					{
						throw new InvalidOperationException("Appearance receipt was not reserved");
					}
					bool flag = paid;
					if (flag)
					{
						flag = await EconomyOps.ReadByKeyForUpdateAsync(connection, transaction, key + ":debit").ConfigureAwait(continueOnCapturedContext: false) != null;
					}
					if (flag)
					{
						throw new InvalidOperationException("Appearance debit exists without the save receipt");
					}
					flag = paid;
					if (flag)
					{
						flag = !(await AccountCurrencyEngine.TryApplyInTxAsync(connection, transaction, key + ":debit", "appearance", "debit", checked((int)accountId), AccountCurrency.TraceCoins, -1000, payload).ConfigureAwait(continueOnCapturedContext: false));
					}
					if (flag)
					{
						rejected = true;
						throw new InvalidOperationException("Appearance currency debit rejected");
					}
					List<ItemLedger.MutationSnap> list2 = ((inventory != null) ? ((await inventory(connection, transaction, token).ConfigureAwait(continueOnCapturedContext: false)) ?? throw new InvalidOperationException("Appearance inventory result missing")) : new List<ItemLedger.MutationSnap>());
					List<ItemLedger.MutationSnap> snaps = list2;
					await SaveSql(db, snapshot, markBankDirty: false, applyAppearance: true).ConfigureAwait(continueOnCapturedContext: false);
					await EconomyEffects.EnqueueInTransaction(connection, transaction, operation.Id, "appearance", "appearance:projection:" + operationId, JsonConvert.SerializeObject(new
					{
						OperationId = operationId,
						AccountId = accountId,
						Uuid = snapshot.Uuid,
						Snaps = snaps
					}), key).ConfigureAwait(continueOnCapturedContext: false);
					if (!(await EconomyOps.MarkStatusInTransaction(connection, transaction, operation.Id, operation.Status, "completed").ConfigureAwait(continueOnCapturedContext: false)))
					{
						throw new InvalidOperationException("Appearance receipt completion failed");
					}
					(bool, int, int) tuple = await ReadAppearanceAccountAsync(connection, transaction, accountId, snapshot.Uuid, token).ConfigureAwait(continueOnCapturedContext: false);
					traceCoins = tuple.Item2;
					rubleCoins = tuple.Item3;
					writesComplete = true;
				}
			}, ct).ConfigureAwait(continueOnCapturedContext: false);
			return (Committed: true, OutcomeKnown: true, TraceCoins: traceCoins, RubleCoins: rubleCoins);
		}
		catch (Exception ex)
		{
			if (receiptConfirmed)
			{
				return (Committed: true, OutcomeKnown: true, TraceCoins: traceCoins, RubleCoins: rubleCoins);
			}
			if (writesComplete)
			{
				return await ResolveAppearanceSqlAsync(db, accountId, operationId, snapshot, paid, CancellationToken.None, inventoryPayloadJson).ConfigureAwait(continueOnCapturedContext: false);
			}
			if (!rejected)
			{
				Log.Write($"Appearance transaction failed account={accountId} uuid={snapshot.Uuid}: {ex.GetType().Name}");
			}
			return (Committed: false, OutcomeKnown: true, TraceCoins: traceCoins, RubleCoins: rubleCoins);
		}
	}

	public static async Task<(bool Committed, bool OutcomeKnown, int TraceCoins, int RubleCoins)> ResolveAppearanceSqlAsync(ServerBD db, long accountId, string operationId, CharacterSaveSnapshot snapshot, bool paid, CancellationToken ct, string? inventoryPayloadJson = null)
	{
		string payload = AppearanceRequest(db, accountId, operationId, snapshot, paid, inventoryPayloadJson);
		string text = db.ConnectionString;
		if (string.IsNullOrWhiteSpace(text))
		{
			text = db.TryGetDbConnection()?.ConnectionString;
		}
		if (string.IsNullOrWhiteSpace(text))
		{
			return (Committed: false, OutcomeKnown: false, TraceCoins: -1, RubleCoins: -1);
		}
		using CancellationTokenSource budget = CancellationTokenSource.CreateLinkedTokenSource(new CancellationToken[1] { ct });
		budget.CancelAfter(TimeSpan.FromSeconds(5.0));
		using (SqlExecutionScope.Enter(budget.Token))
		{
			_ = 6;
			try
			{
				(bool Committed, bool OutcomeKnown, int TraceCoins, int RubleCoins) result;
				await using (MySqlConnection connection = new MySqlConnection(text))
				{
					await connection.OpenAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
					(bool Committed, bool OutcomeKnown, int TraceCoins, int RubleCoins) tuple;
					await using (MySqlTransaction transaction = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, budget.Token).ConfigureAwait(continueOnCapturedContext: false))
					{
						(bool OwnsCharacter, int TraceCoins, int RubleCoins) account = await ReadAppearanceAccountAsync(connection, transaction, accountId, snapshot.Uuid, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
						EconomyOpRow economyOpRow = await EconomyOps.ReadByKeyForUpdateAsync(connection, transaction, "appearance:save:" + operationId).ConfigureAwait(continueOnCapturedContext: false);
						bool committed = economyOpRow != null && AppearanceReceiptMatches(economyOpRow, payload, snapshot.Uuid) && EconomyOps.IsTerminalSuccess(economyOpRow.Status);
						await transaction.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
						tuple = (Committed: committed, OutcomeKnown: true, TraceCoins: account.TraceCoins, RubleCoins: account.RubleCoins);
					}
					result = tuple;
				}
				return result;
			}
			catch (Exception ex)
			{
				Log.Write($"Appearance confirmation pending account={accountId} uuid={snapshot.Uuid}: {ex.GetType().Name}");
				return (Committed: false, OutcomeKnown: false, TraceCoins: -1, RubleCoins: -1);
			}
		}
	}

	private static string AppearanceRequest(ServerBD db, long accountId, string operationId, CharacterSaveSnapshot snapshot, bool paid, string? inventoryPayloadJson)
	{
		if (db == null)
		{
			throw new ArgumentNullException("db");
		}
		if (snapshot == null)
		{
			throw new ArgumentNullException("snapshot");
		}
		if (accountId <= 0 || accountId > int.MaxValue)
		{
			throw new ArgumentOutOfRangeException("accountId");
		}
		if (!Guid.TryParseExact(operationId, "N", out var _) || snapshot.Uuid <= 0 || snapshot.SkipGender || snapshot.Customization == null || snapshot.Customization.Skip || snapshot.Customization.Uuid != snapshot.Uuid || snapshot.Customization.Gender < 0 || snapshot.Customization.Gender > 1 || snapshot.Gender != ((snapshot.Customization.Gender == 0) ? ((sbyte)1) : ((sbyte)0)))
		{
			throw new ArgumentException("Invalid detached appearance save request");
		}
		return EconomyOps.NormalizePayloadJson(JsonConvert.SerializeObject(new
		{
			AccountId = accountId,
			Uuid = snapshot.Uuid,
			Paid = paid,
			Snapshot = snapshot,
			Inventory = EconomyOps.NormalizePayloadJson(inventoryPayloadJson)
		}));
	}

	private static bool AppearanceReceiptMatches(EconomyOpRow receipt, string payload, int uuid)
	{
		if (receipt.ActorUuid == uuid && receipt.Domain == "appearance" && receipt.OpType == "save")
		{
			return string.Equals(receipt.PayloadHash, EconomyOps.HashPayload(payload), StringComparison.Ordinal);
		}
		return false;
	}

	private static async Task<(bool OwnsCharacter, int TraceCoins, int RubleCoins)> ReadAppearanceAccountAsync(MySqlConnection connection, MySqlTransaction transaction, long accountId, int uuid, CancellationToken ct)
	{
		(bool OwnsCharacter, int TraceCoins, int RubleCoins) result;
		await using (MySqlCommand account = new MySqlCommand("SELECT `character1`,`character2`,`character3`,`TraceCoins`,`RubleCoins` FROM `accounts` WHERE `id`=@account FOR UPDATE", connection, transaction))
		{
			account.Parameters.AddWithValue("@account", accountId);
			(bool OwnsCharacter, int TraceCoins, int RubleCoins) tuple;
			await using (MySqlDataReader rows = await account.ExecuteReaderAsync(ct).ConfigureAwait(continueOnCapturedContext: false))
			{
				tuple = ((await rows.ReadAsync(ct).ConfigureAwait(continueOnCapturedContext: false)) ? (OwnsCharacter: (!rows.IsDBNull(0) && rows.GetInt32(0) == uuid) || (!rows.IsDBNull(1) && rows.GetInt32(1) == uuid) || (!rows.IsDBNull(2) && rows.GetInt32(2) == uuid), TraceCoins: (!rows.IsDBNull(3)) ? rows.GetInt32(3) : 0, RubleCoins: (!rows.IsDBNull(4)) ? rows.GetInt32(4) : 0) : (OwnsCharacter: false, TraceCoins: -1, RubleCoins: -1));
			}
			result = tuple;
		}
		return result;
	}

	private static Dictionary<TKey, TValue> SnapshotDict<TKey, TValue>(Dictionary<TKey, TValue>? source) where TKey : notnull
	{
		if (source == null)
		{
			return new Dictionary<TKey, TValue>();
		}
		return new Dictionary<TKey, TValue>(source);
	}

	private static List<T> SnapshotList<T>(List<T>? source)
	{
		if (source == null)
		{
			return new List<T>();
		}
		return new List<T>(source);
	}

	public static async Task SaveSql(ServerBD db, ExtPlayer player)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData() ?? throw new InvalidOperationException("Character save source is missing");
			int uuid = characterData.UUID;
			SessionData sessionData = player.GetSessionData();
			int sessionGeneration = sessionData?.SessionGeneration ?? 0;
			AccountData accountData = player.AccountData;
			long accountId = accountData?.AccountId ?? 0;
			using CancellationTokenSource budget = SqlExecutionScope.CreateBudget();
			using (SqlExecutionScope.Enter(budget.Token))
			{
				await SaveSql(db, await Trigger.RunOnMainThreadAsync(() =>
				{
					if (player.CharacterData != characterData || characterData.UUID != uuid || player.SessionData != sessionData || (sessionData?.SessionGeneration ?? 0) != sessionGeneration || player.AccountData != accountData || (accountData?.AccountId ?? 0) != accountId)
					{
						throw new InvalidOperationException("Character save source changed");
					}
					NeptuneEvo.Chars.Repository.SyncEquippedBodyArmorItemData(player, characterData.Armor);
					return Capture(player) ?? throw new InvalidOperationException("Character save source is missing");
				}, budget.Token, "SaveSql", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Character\\Save\\Repository.cs", 60).ConfigureAwait(continueOnCapturedContext: false)).ConfigureAwait(continueOnCapturedContext: false);
			}
		}
		catch (Exception ex)
		{
			Log.Write("SaveSql Exception: " + ex.ToString());
			throw;
		}
	}

	public static CharacterSaveSnapshot? Capture(ExtPlayer player, CustomizationSaveSnapshot? selectedCustomization = null, Vector3? selectedPosition = null)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return null;
		}
		if (selectedCustomization != null && (selectedCustomization.Uuid != characterData.UUID || selectedCustomization.Skip || selectedCustomization.Gender < 0 || selectedCustomization.Gender > 1))
		{
			throw new ArgumentException("Invalid selected customization snapshot", "selectedCustomization");
		}
		if (selectedPosition != null && (!double.IsFinite(selectedPosition.X) || !double.IsFinite(selectedPosition.Y) || !double.IsFinite(selectedPosition.Z)))
		{
			throw new ArgumentException("Invalid selected character position", "selectedPosition");
		}
		bool flag = selectedCustomization == null && (player.GetSessionData()?.CreatorData.Completing ?? false);
		bool flag2 = ((selectedCustomization == null) ? characterData.Gender : (selectedCustomization.Gender == 0));
		BattlePassData battlePassData = player.BattlePassData;
		PhoneData phoneData = player.getPhoneData();
		string pendingPunishmentOperation = PlayerSaveCoordinator.GetPendingPunishmentOperation(characterData.UUID);
		string custodyOverrideWriteId = PlayerSaveCoordinator.GetCustodyOverrideWriteId(characterData.UUID);
		return new CharacterSaveSnapshot
		{
			Uuid = characterData.UUID,
			PendingPunishmentOperationId = pendingPunishmentOperation,
			PendingPunishmentOverride = ((pendingPunishmentOperation != null && PlayerSaveCoordinator.IsPunishmentOverride(characterData.UUID, pendingPunishmentOperation)) || custodyOverrideWriteId != null),
			PendingCustodyWriteId = custodyOverrideWriteId,
			Firstname = characterData.FirstName,
			Lastname = characterData.LastName,
			Pos = JsonConvert.SerializeObject(selectedPosition ?? characterData.CurPosition),
			Gender = Convert.ToSByte(flag2),
			SkipGender = flag,
			Health = characterData.Health,
			Armor = ((selectedCustomization == null || flag2 == characterData.Gender) ? characterData.Armor : 0),
			Lvl = characterData.LVL,
			Exp = characterData.EXP,
			Work = characterData.WorkID,
			Arrest = characterData.ArrestTime,
			Arrestinfo = CharacterJsonCodec.SerializeArrest(characterData.ArrestInfo),
			Wanted = CharacterJsonCodec.SerializeWanted(characterData.WantedLVL),
			AbonimentTime = characterData.AbonimentTime,
			Licenses = CharacterJsonCodec.SerializeBoolFlags(SnapshotList(characterData.Licenses)),
			Unwarn = characterData.Unwarn,
			Unmute = characterData.Unmute,
			Ungunban = characterData.Ungunban,
			Warns = characterData.Warns,
			Onduty = CharacterJsonCodec.NullIfEmpty(characterData.OnDutyName),
			Lasthour = characterData.LastHourMin,
			Demorgan = characterData.DemorganTime,
			Achiev = CharacterJsonCodec.SerializeBoolFlags(SnapshotList(characterData.Achievements)),
			Sim = characterData.Sim,
			Demorganinfo = CharacterJsonCodec.SerializeDemorgan(characterData.DemorganInfo),
			Warninfo = CharacterJsonCodec.SerializeWarn(characterData.WarnInfo, characterData.Warns),
			Time = JsonConvert.SerializeObject(characterData.Time),
			Deaths = characterData.Deaths,
			Kills = characterData.Kills,
			Earnedmoney = characterData.EarnedMoney,
			Eattimes = characterData.EatTimes,
			Hunger = (byte)Math.Clamp(characterData.Hunger, 0, 100),
			Thirst = (byte)Math.Clamp(characterData.Thirst, 0, 100),
			Revived = characterData.Revived,
			Handshaked = characterData.Handshaked,
			Jobskills = CharacterJsonCodec.SerializeJobSkills(SnapshotDict(characterData.JobSkills)),
			Refcode = CharacterJsonCodec.NullIfEmptyRefcode(characterData.RefCode),
			WeddingUuid = characterData.WeddingUUID,
			WeddingName = CharacterJsonCodec.NullIfEmptyWedding(characterData.WeddingName),
			IsBannedMp = characterData.IsBannedMP,
			BanMpReason = CharacterJsonCodec.BanReasonForDb(characterData.IsBannedMP, characterData.BanMPReason),
			IsBannedCrime = characterData.IsBannedCrime,
			BanCrimeReason = CharacterJsonCodec.BanReasonForDb(characterData.IsBannedCrime, characterData.BanCrimeReason),
			MissionTask = CharacterJsonCodec.SerializeMission(player.GetMissionData()),
			SelectedQuest = characterData.SelectedQuest,
			IsForbesShow = characterData.IsForbesShow,
			IsLucky = characterData.IsLucky,
			FreeLuckyWheelSpins = characterData.FreeLuckyWheelSpins,
			LuckyWheelLastSpin = characterData.LuckyWheelLastSpin,
			PremiumTier = (sbyte)characterData.PremiumTier,
			PremiumUntil = characterData.PremiumUntil,
			PremiumPropertyGraceUntil = characterData.PremiumPropertyGraceUntil,
			PremiumLastTcHour = characterData.PremiumLastTcHour,
			PremiumDailyCaseDay = characterData.PremiumDailyCaseDay,
			FractionTasksData = CharacterJsonCodec.SerializeFractionTasks(player.FractionTasksData),
			Hair = CharacterJsonCodec.SerializeHair(characterData.LastHairChangeTime),
			Cardtype = characterData.CardType,
			StarterPacks = CharacterJsonCodec.SerializeStarterPacks(SnapshotList(characterData.StarterPacksBought)),
			CamAccess = (characterData.CamAccess ? ((sbyte)1) : ((sbyte)0)),
			LoginStreakDay = characterData.LoginStreakDay,
			LoginStreakLastDate = characterData.LoginStreakLastDate,
			DrugAddictionUses = characterData.DrugAddictionUses,
			DrugAddictionActive = (characterData.DrugAddictionActive ? ((sbyte)1) : ((sbyte)0)),
			HitmanOrderCdUntil = characterData.HitmanOrderCdUntil,
			HitmanVictimProtectedUntil = characterData.HitmanVictimProtectedUntil,
			Bank = characterData.Bank,
			Customization = (selectedCustomization ?? (flag ? new CustomizationSaveSnapshot
			{
				Uuid = characterData.UUID,
				Skip = true
			} : Customization.Capture(player, characterData.UUID))),
			QuestsJson = qMain.Capture(characterData.QuestsData),
			BindConfig = NeptuneEvo.Character.BindConfig.Repository.CaptureSaveSnapshot(characterData.ConfigData),
			ChatConfig = NeptuneEvo.Character.Config.Repository.CaptureSaveSnapshot(characterData.ChatData),
			BattlePass = ((battlePassData == null) ? null : NeptuneEvo.BattlePass.Repository.CaptureSaveSnapshot(battlePassData)),
			PhoneSettings = ((phoneData == null) ? null : NeptuneEvo.Players.Phone.Repository.CaptureSaveSnapshot(phoneData))
		};
	}

	public static string MergeEffectExpiries(string capturedTime, string storedTime)
	{
		JObject jObject = JObject.Parse(capturedTime);
		JObject jObject2 = (JToken.Parse(storedTime) as JObject) ?? new JObject();
		string[] array = new string[5] { "StylingUntilUtc", "IdentityCreamUntilUtc", "GovernorAppreciationUntilUtc", "SignoraPicUntilUtc", "AirHornNextUseUtc" };
		foreach (string propertyName in array)
		{
			DateTime dateTime = jObject[propertyName]?.ToObject<DateTime?>() ?? DateTime.MinValue;
			DateTime dateTime2 = jObject2[propertyName]?.ToObject<DateTime?>() ?? DateTime.MinValue;
			if (dateTime.Kind == DateTimeKind.Local)
			{
				dateTime = dateTime.ToUniversalTime();
			}
			if (dateTime2.Kind == DateTimeKind.Local)
			{
				dateTime2 = dateTime2.ToUniversalTime();
			}
			if (dateTime2 > dateTime)
			{
				jObject[propertyName] = jObject2[propertyName].DeepClone();
			}
		}
		jObject["SelfReviveCount"] = Math.Max(jObject["SelfReviveCount"]?.ToObject<int>() ?? 0, jObject2["SelfReviveCount"]?.ToObject<int>() ?? 0);
		jObject["LuckyPennySpinsGranted"] = Math.Max(jObject["LuckyPennySpinsGranted"]?.ToObject<long>() ?? 0, jObject2["LuckyPennySpinsGranted"]?.ToObject<long>() ?? 0);
		JToken? jToken = jObject["SignoraPicAwarded"];
		jObject["SignoraPicAwarded"] = (jToken != null && jToken.ToObject<bool>()) || (jObject2["SignoraPicAwarded"]?.ToObject<bool>() ?? false);
		return jObject.ToString(Formatting.None);
	}

	public static async Task<bool> IsSnapshotCurrentAsync(ServerBD db, CharacterSaveSnapshot snapshot, CancellationToken ct, Action<string>? onTimeMerged = null)
	{
		MySqlConnection connection = (MySqlConnection)(db.TryGetDbConnection() ?? throw new InvalidOperationException("Character save connection is missing"));
		MySqlTransaction transaction = (MySqlTransaction)(db.Transaction ?? throw new InvalidOperationException("Character save transaction is missing"));
		using MySqlCommand revision = new MySqlCommand("SELECT COALESCE(CAST(JSON_UNQUOTE(JSON_EXTRACT(IF(JSON_VALID(`time`),`time`,'{}'),'$.SmsBattlePassWipeVersion')) AS SIGNED),0), IF(JSON_VALID(`time`),`time`,'{}') FROM `characters` WHERE `uuid`=@uuid FOR UPDATE", connection, transaction);
		revision.Parameters.AddWithValue("@uuid", snapshot.Uuid);
		bool result;
		await using (MySqlDataReader stored = await revision.ExecuteReaderAsync(ct).ConfigureAwait(continueOnCapturedContext: false))
		{
			if (!(await stored.ReadAsync(ct).ConfigureAwait(continueOnCapturedContext: false)))
			{
				result = false;
			}
			else
			{
				long @int = stored.GetInt64(0);
				long num = JsonConvert.DeserializeObject<TimeInfo>(snapshot.Time ?? "{}")?.SmsBattlePassWipeVersion ?? 0;
				if (num < @int)
				{
					result = false;
				}
				else
				{
					if (num != @int)
					{
						throw new InvalidOperationException("Character save wipe revision mismatch");
					}
					onTimeMerged?.Invoke(MergeEffectExpiries(snapshot.Time ?? "{}", stored.GetString(1)));
					result = true;
				}
			}
		}
		return result;
	}

	public static async Task SaveSql(ServerBD db, CharacterSaveSnapshot snapshot, bool markBankDirty = true, bool applyAppearance = false)
	{
		using CancellationTokenSource budget = SqlExecutionScope.CreateBudget();
		using (SqlExecutionScope.Enter(budget.Token))
		{
			if (db.Transaction == null)
			{
				await SqlSaveTransaction.RunAsync(db, (CancellationToken token) => SaveSql(db, snapshot, markBankDirty, applyAppearance), budget.Token).ConfigureAwait(continueOnCapturedContext: false);
				return;
			}
			try
			{
				string timeJson = snapshot.Time;
				if (!(await IsSnapshotCurrentAsync(db, snapshot, budget.Token, (string merged) =>
				{
					timeJson = merged;
				}).ConfigureAwait(continueOnCapturedContext: false)))
				{
					Log.Write($"Character save superseded uuid={snapshot.Uuid}", nLog.Type.Warn);
					return;
				}
				if (markBankDirty)
				{
					Bank.SetSave(snapshot.Bank);
				}
				bool skipAppearance = !applyAppearance && PlayerSaveCoordinator.IsAppearancePending(snapshot.Uuid);
				if (!skipAppearance)
				{
					await Customization.SaveCharacter(db, snapshot.Customization);
				}
				await qMain.Save(db, snapshot.Uuid, snapshot.QuestsJson);
				await NeptuneEvo.Character.BindConfig.Repository.SaveSnapshot(db, snapshot.Uuid, snapshot.BindConfig);
				await NeptuneEvo.Character.Config.Repository.Save(db, snapshot.Uuid, snapshot.ChatConfig);
				if (snapshot.BattlePass != null)
				{
					await NeptuneEvo.BattlePass.Repository.Save(db, snapshot.Uuid, snapshot.BattlePass);
				}
				if (snapshot.PhoneSettings != null)
				{
					await NeptuneEvo.Players.Phone.Repository.SaveSettings(db, snapshot.Uuid, snapshot.PhoneSettings);
				}
				snapshot = await StarterSaveFence.PreservePurchasedAsync(db, snapshot, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
				snapshot = await StorefrontSaveFence.PreservePurchasedAsync(db, snapshot, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
				IUpdatable<Characters> source = db.Characters.Where((Characters v) => v.Uuid == snapshot.Uuid).Set((Characters v) => v.Pos, snapshot.Pos).Set((Characters v) => v.Health, snapshot.Health)
					.Set((Characters v) => v.Armor, snapshot.Armor)
					.Set((Characters v) => v.Lvl, snapshot.Lvl)
					.Set((Characters v) => v.Exp, snapshot.Exp)
					.Set((Characters v) => v.Work, snapshot.Work)
					.Set((Characters v) => v.Arrest, snapshot.Arrest)
					.Set((Characters v) => v.Arrestinfo, snapshot.Arrestinfo)
					.Set((Characters v) => v.Wanted, snapshot.Wanted)
					.Set((Characters v) => v.AbonimentTime, snapshot.AbonimentTime)
					.Set((Characters v) => v.Licenses, snapshot.Licenses)
					.Set((Characters v) => v.Unwarn, snapshot.Unwarn)
					.Set((Characters v) => v.Unmute, snapshot.Unmute)
					.Set((Characters v) => v.Ungunban, snapshot.Ungunban)
					.Set((Characters v) => v.Warns, snapshot.Warns)
					.Set((Characters v) => v.Onduty, snapshot.Onduty)
					.Set((Characters v) => v.Lasthour, snapshot.Lasthour)
					.Set((Characters v) => v.Demorgan, snapshot.Demorgan)
					.Set((Characters v) => v.Achiev, snapshot.Achiev)
					.Set((Characters v) => v.Demorganinfo, snapshot.Demorganinfo)
					.Set((Characters v) => v.Warninfo, snapshot.Warninfo)
					.Set((Characters v) => v.Time, timeJson)
					.Set((Characters v) => v.Deaths, snapshot.Deaths)
					.Set((Characters v) => v.Kills, snapshot.Kills)
					.Set((Characters v) => v.Earnedmoney, snapshot.Earnedmoney)
					.Set((Characters v) => v.Eattimes, snapshot.Eattimes)
					.Set((Characters v) => v.Hunger, snapshot.Hunger)
					.Set((Characters v) => v.Thirst, snapshot.Thirst)
					.Set((Characters v) => v.Revived, snapshot.Revived)
					.Set((Characters v) => v.Handshaked, snapshot.Handshaked)
					.Set((Characters v) => v.Jobskills, snapshot.Jobskills)
					.Set((Characters v) => v.Refcode, snapshot.Refcode)
					.Set((Characters v) => v.IsBannedMP, snapshot.IsBannedMp)
					.Set((Characters v) => v.BanMPReason, snapshot.BanMpReason)
					.Set((Characters v) => v.IsBannedCrime, snapshot.IsBannedCrime)
					.Set((Characters v) => v.BanCrimeReason, snapshot.BanCrimeReason)
					.Set((Characters v) => v.MissionTask, snapshot.MissionTask)
					.Set((Characters v) => v.SelectedQuest, snapshot.SelectedQuest)
					.Set((Characters v) => v.IsForbesShow, snapshot.IsForbesShow)
					.Set((Characters v) => v.IsLucky, snapshot.IsLucky)
					.Set((Characters v) => v.LuckyWheelLastSpin, snapshot.LuckyWheelLastSpin)
					.Set((Characters v) => v.PremiumTier, snapshot.PremiumTier)
					.Set((Characters v) => v.PremiumUntil, snapshot.PremiumUntil)
					.Set((Characters v) => v.PremiumPropertyGraceUntil, snapshot.PremiumPropertyGraceUntil)
					.Set((Characters v) => v.PremiumLastTcHour, snapshot.PremiumLastTcHour)
					.Set((Characters v) => v.PremiumDailyCaseDay, snapshot.PremiumDailyCaseDay)
					.Set((Characters v) => v.FractionTasksData, snapshot.FractionTasksData)
					.Set((Characters v) => v.Hair, snapshot.Hair)
					.Set((Characters v) => v.Cardtype, snapshot.Cardtype)
					.Set((Characters v) => v.StarterPacks, snapshot.StarterPacks)
					.Set((Characters v) => v.CamAccess, snapshot.CamAccess)
					.Set((Characters v) => v.LoginStreakDay, snapshot.LoginStreakDay)
					.Set((Characters v) => v.LoginStreakLastDate, snapshot.LoginStreakLastDate)
					.Set((Characters v) => v.DrugAddictionUses, snapshot.DrugAddictionUses)
					.Set((Characters v) => v.DrugAddictionActive, snapshot.DrugAddictionActive)
					.Set((Characters v) => v.HitmanOrderCdUntil, snapshot.HitmanOrderCdUntil)
					.Set((Characters v) => v.HitmanVictimProtectedUntil, snapshot.HitmanVictimProtectedUntil);
				if (!snapshot.SkipGender && !skipAppearance)
				{
					source = source.Set((Characters v) => v.Gender, snapshot.Gender);
				}
				await LinqToDBAsyncCompatibility.UpdateScopedAsync(source);
				if (snapshot.Bank > 0)
				{
					await LinqToDBAsyncCompatibility.UpdateScopedAsync(db.Characters.Where((Characters v) => v.Uuid == snapshot.Uuid).Set((Characters v) => v.Bank, snapshot.Bank));
				}
			}
			catch (Exception ex)
			{
				Log.Write("SaveSql Exception: " + ex.ToString());
				throw;
			}
		}
	}

	public static void SaveLoginStreak(ExtPlayer player)
	{
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 1;
			try
			{
				CharacterData characterData = player.GetCharacterData();
				if (characterData != null)
				{
					await using ServerBD db = ServerDb.OpenMain();
					await LinqToDBAsyncCompatibility.UpdateScopedAsync(db.Characters.Where((Characters v) => v.Uuid == characterData.UUID).Set((Characters v) => v.LoginStreakDay, characterData.LoginStreakDay).Set((Characters v) => v.LoginStreakLastDate, characterData.LoginStreakLastDate));
				}
			}
			catch (Exception arg)
			{
				Log.Write($"SaveLoginStreak Exception: {arg}");
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "SaveLoginStreak", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Character\\Save\\Repository.cs", 341) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("Repository admit rejected");
		}
	}

	public static void SavePos(ExtPlayer player)
	{
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 1;
			try
			{
				CharacterData characterData = player.GetCharacterData();
				if (characterData != null && !(characterData.CurPosition == null) && !(characterData.CurPosition == null))
				{
					await using ServerBD db = ServerDb.OpenMain();
					await LinqToDBAsyncCompatibility.UpdateScopedAsync(db.Characters.Where((Characters v) => v.Uuid == characterData.UUID).Set((Characters v) => v.Pos, JsonConvert.SerializeObject(characterData.CurPosition)));
				}
			}
			catch (Exception arg)
			{
				Log.Write($"SavePos Exception: {arg}");
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "SavePos", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Character\\Save\\Repository.cs", 368) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("Repository admit rejected");
		}
	}

	public static void SaveCardType(ExtPlayer player)
	{
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 1;
			try
			{
				CharacterData characterData = player.GetCharacterData();
				if (characterData != null)
				{
					await using ServerBD db = ServerDb.OpenMain();
					await LinqToDBAsyncCompatibility.UpdateScopedAsync(db.Characters.Where((Characters v) => v.Uuid == characterData.UUID).Set((Characters v) => v.Cardtype, characterData.CardType));
				}
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "SaveCardType", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Character\\Save\\Repository.cs", 395) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("Repository admit rejected");
		}
	}

	public static void SaveBank(ExtPlayer player)
	{
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 1;
			try
			{
				CharacterData characterData = player.GetCharacterData();
				if (characterData != null && characterData.Bank > 0)
				{
					await using ServerBD db = ServerDb.OpenMain();
					await LinqToDBAsyncCompatibility.UpdateScopedAsync(db.Characters.Where((Characters v) => v.Uuid == characterData.UUID).Set((Characters v) => v.Bank, characterData.Bank));
				}
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "SaveBank", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Character\\Save\\Repository.cs", 421) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("Repository admit rejected");
		}
	}

	public static void SaveAdminLvl(int uuid, int lvl)
	{
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 1;
			try
			{
				await using ServerBD db = ServerDb.OpenMain();
				await LinqToDBAsyncCompatibility.UpdateScopedAsync(db.Characters.Where((Characters v) => v.Uuid == uuid).Set((Characters v) => v.Adminlvl, lvl));
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "SaveAdminLvl", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Character\\Save\\Repository.cs", 449) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("Repository admit rejected");
		}
	}

	public static void SaveAlogin(int uuid, string passwordHash, string adminNick)
	{
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 1;
			try
			{
				await using ServerBD db = ServerDb.OpenMain();
				await LinqToDBAsyncCompatibility.UpdateScopedAsync(db.Characters.Where((Characters v) => v.Uuid == uuid).Set((Characters v) => v.AloginPassword, passwordHash).Set((Characters v) => v.AdminNick, adminNick));
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "SaveAlogin", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Character\\Save\\Repository.cs", 471) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("Repository admit rejected");
		}
	}

	public static void SaveAdminNick(int uuid, string adminNick)
	{
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 1;
			try
			{
				await using ServerBD db = ServerDb.OpenMain();
				await LinqToDBAsyncCompatibility.UpdateScopedAsync(db.Characters.Where((Characters v) => v.Uuid == uuid).Set((Characters v) => v.AdminNick, adminNick));
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "SaveAdminNick", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Character\\Save\\Repository.cs", 494) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("Repository admit rejected");
		}
	}

	public static void SaveAloginPersist(int uuid, bool persist)
	{
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 1;
			try
			{
				await using ServerBD db = ServerDb.OpenMain();
				await LinqToDBAsyncCompatibility.UpdateScopedAsync(db.Characters.Where((Characters v) => v.Uuid == uuid).Set((Characters v) => v.AloginPersist, persist));
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "SaveAloginPersist", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Character\\Save\\Repository.cs", 516) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("Repository admit rejected");
		}
	}

	public static void ClearAlogin(int uuid)
	{
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 1;
			try
			{
				await using ServerBD db = ServerDb.OpenMain();
				await LinqToDBAsyncCompatibility.UpdateScopedAsync(db.Characters.Where((Characters v) => v.Uuid == uuid).Set((Expression<Func<Characters, string>>)((Characters v) => v.AloginPassword), (string)null).Set((Expression<Func<Characters, string>>)((Characters v) => v.AdminNick), (string)null)
					.Set((Characters v) => v.AloginPersist, value: false));
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "ClearAlogin", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Character\\Save\\Repository.cs", 538) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("Repository admit rejected");
		}
	}

	public static TaskQueueAdmitResult SaveUnGunban(int uuid, int minute, Action? committed = null)
	{
		return SavePunishmentPartial(uuid, 7, async (CancellationToken ct) =>
		{
			await using ServerBD db = ServerDb.OpenMain();
			if (await LinqToDBAsyncCompatibility.UpdateScopedAsync(db.Characters.Where((Characters v) => v.Uuid == uuid).Set((Characters v) => v.Ungunban, minute)) != 1)
			{
				throw new InvalidOperationException("Gunban target unavailable");
			}
			await PlayerSaveCoordinator.PublishPartialProjectionAsync((CancellationToken token) => Trigger.RunOnMainThreadAsync(() =>
			{
				ExtPlayer playerByUUID = Main.GetPlayerByUUID(uuid);
				CharacterData characterData = (((object)playerByUUID != null) ? playerByUUID.GetCharacterData() : null);
				if (characterData != null && characterData.UUID == uuid)
				{
					SessionData? sessionData = playerByUUID.GetSessionData();
					if (sessionData != null && sessionData.IsConnect)
					{
						characterData.Ungunban = minute;
						committed?.Invoke();
					}
				}
			}, token, "SaveUnGunban", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Character\\Save\\Repository.cs", 567), ct).ConfigureAwait(continueOnCapturedContext: false);
		});
	}

	public static TaskQueueAdmitResult SaveUnMute(int uuid, int minute, Action? committed = null)
	{
		return SavePunishmentPartial(uuid, 5, async (CancellationToken ct) =>
		{
			await using ServerBD db = ServerDb.OpenMain();
			if (await LinqToDBAsyncCompatibility.UpdateScopedAsync(db.Characters.Where((Characters v) => v.Uuid == uuid).Set((Characters v) => v.Unmute, minute)) != 1)
			{
				throw new InvalidOperationException("Mute target unavailable");
			}
			await PlayerSaveCoordinator.PublishPartialProjectionAsync((CancellationToken token) => Trigger.RunOnMainThreadAsync(() =>
			{
				ExtPlayer playerByUUID = Main.GetPlayerByUUID(uuid);
				CharacterData characterData = (((object)playerByUUID != null) ? playerByUUID.GetCharacterData() : null);
				if (characterData != null && characterData.UUID == uuid)
				{
					SessionData? sessionData = playerByUUID.GetSessionData();
					if (sessionData != null && sessionData.IsConnect)
					{
						characterData.Unmute = minute;
						characterData.VoiceMuted = minute > 0;
						committed?.Invoke();
					}
				}
			}, token, "SaveUnMute", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Character\\Save\\Repository.cs", 584), ct).ConfigureAwait(continueOnCapturedContext: false);
		});
	}

	public static TaskQueueAdmitResult SaveCustody(ExtPlayer player)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return TaskQueueAdmitResult.Rejected;
		}
		int uuid = characterData.UUID;
		int arrest = characterData.ArrestTime;
		string arrestInfo = CharacterJsonCodec.SerializeArrest(characterData.ArrestInfo);
		int demorgan = characterData.DemorganTime;
		string demorganInfo = CharacterJsonCodec.SerializeDemorgan(characterData.DemorganInfo);
		SessionData sessionData = player.GetSessionData();
		int sourceGeneration = sessionData?.SessionGeneration ?? 0;
		return SavePunishmentPartial(uuid, 6, async (CancellationToken ct) =>
		{
			await using ServerBD db = ServerDb.OpenMain();
			if (await LinqToDBAsyncCompatibility.UpdateScopedAsync(db.Characters.Where((Characters v) => v.Uuid == uuid).Set((Characters v) => v.Arrest, arrest).Set((Characters v) => v.Arrestinfo, arrestInfo)
				.Set((Characters v) => v.Demorgan, demorgan)
				.Set((Characters v) => v.Demorganinfo, demorganInfo)) != 1)
			{
				throw new InvalidOperationException("Custody target unavailable");
			}
			await PlayerSaveCoordinator.PublishPartialProjectionAsync((CancellationToken token) => Trigger.RunOnMainThreadAsync(() =>
			{
				ExtPlayer playerByUUID = Main.GetPlayerByUUID(uuid);
				CharacterData characterData2 = (((object)playerByUUID != null) ? playerByUUID.GetCharacterData() : null);
				if (characterData2 != null && characterData2.UUID == uuid)
				{
					SessionData? sessionData2 = playerByUUID.GetSessionData();
					if (sessionData2 != null && sessionData2.IsConnect && (characterData2 != characterData || playerByUUID.GetSessionData() != sessionData || (sessionData?.SessionGeneration ?? 0) != sourceGeneration))
					{
						characterData2.ArrestTime = arrest;
						characterData2.ArrestInfo = CharacterJsonCodec.DeserializeArrest(arrestInfo);
						characterData2.DemorganTime = demorgan;
						characterData2.DemorganInfo = CharacterJsonCodec.DeserializeDemorgan(demorganInfo);
						NeptuneEvo.Core.ClientEventHandlers.Spawn.ApplyCustodyToOnline(uuid);
					}
				}
			}, token, "SaveCustody", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Character\\Save\\Repository.cs", 617), ct).ConfigureAwait(continueOnCapturedContext: false);
		});
	}

	private static TaskQueueAdmitResult SavePunishmentPartial(int uuid, byte punishment, Func<CancellationToken, Task> save)
	{
		IDisposable reservation = PlayerSaveCoordinator.TryReservePunishmentWrite(uuid);
		if (reservation == null)
		{
			return TaskQueueAdmitResult.Rejected;
		}
		long generation = PlayerSaveCoordinator.Begin(uuid);
		TaskQueueAdmitResult taskQueueAdmitResult = Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			try
			{
				PlayerSaveResult playerSaveResult = await EconomyWriteCoordinator.RunAsync(new string[1] { EconomyWriteCoordinator.Character(uuid) }, () => PlayerSaveCoordinator.RunPartialAsync(uuid, punishment, generation, save, ct), 5000, ct).ConfigureAwait(continueOnCapturedContext: false);
				if (playerSaveResult != PlayerSaveResult.Saved)
				{
					Log.Write($"Punishment partial save failed uuid={uuid} kind={punishment}: {playerSaveResult}");
				}
			}
			catch (Exception ex)
			{
				Log.Write($"Punishment partial save failed uuid={uuid} kind={punishment}: {ex.GetType().Name}");
			}
			finally
			{
				reservation.Dispose();
			}
		}, -1, default, 0, TaskQueueWorkPolicy.MustRun, "SavePunishmentPartial", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Character\\Save\\Repository.cs", 638);
		if (taskQueueAdmitResult != TaskQueueAdmitResult.Accepted)
		{
			reservation.Dispose();
		}
		return taskQueueAdmitResult;
	}

	public static async Task<bool> CreditTargetAsync(string operationKey, string domain, string operationType, string targetType, int targetId, long amount, string reason, string? payloadJson = null, bool requireFunds = false, EconomyOutboxAction? onApplied = null)
	{
		using CancellationTokenSource sqlBudget = SqlExecutionScope.CreateBudget();
		using (SqlExecutionScope.Enter(sqlBudget.Token))
		{
			if (amount == 0L)
			{
				return true;
			}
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
			if (targetType != "character" && targetType != "bank")
			{
				throw new ArgumentException("unknown target type " + targetType, "targetType");
			}
			if (targetId <= 0)
			{
				throw new ArgumentException($"invalid target id {targetId}", "targetId");
			}
			try
			{
				string currency = ((targetType == "bank") ? "bank" : "cash");
				string text = ((targetType == "bank") ? EconomyWriteCoordinator.Bank(targetId) : EconomyWriteCoordinator.Character(targetId));
				ulong operationId = 0uL;
				string operationStatus = "pending";
				bool alreadyApplied = false;
				string intentTerminal = null;
				bool flag = await EconomyWriteCoordinator.RunAsync(new string[1] { text }, async () =>
				{
					MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
					bool result;
					await using (MySqlConnection connection = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase)))
					{
						await connection.OpenAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
						bool flag2;
						await using (MySqlTransaction tx = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
						{
							try
							{
								EconomyPayoutIntentRow economyPayoutIntentRow = await EconomyPayoutIntents.EnsureInTransaction(connection, tx, operationKey, domain, operationType, targetType, targetId, amount, currency, payloadJson, reason, requireFunds, onApplied).ConfigureAwait(continueOnCapturedContext: false);
								if (economyPayoutIntentRow == null)
								{
									await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
									flag2 = false;
								}
								else if (economyPayoutIntentRow.Status == "applied")
								{
									alreadyApplied = true;
									await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
									flag2 = true;
								}
								else if (economyPayoutIntentRow.Status != "pending")
								{
									intentTerminal = economyPayoutIntentRow.Status;
									await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
									flag2 = false;
								}
								else
								{
									EconomyOpRow economyOpRow = await EconomyOps.EnsureInTransaction(connection, tx, operationKey, domain, operationType, payloadJson).ConfigureAwait(continueOnCapturedContext: false);
									if (economyOpRow == null)
									{
										await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
										flag2 = false;
									}
									else
									{
										operationId = economyOpRow.Id;
										operationStatus = economyOpRow.Status;
										await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
										flag2 = true;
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
						result = flag2;
					}
					return result;
				}).ConfigureAwait(continueOnCapturedContext: false);
				if (alreadyApplied)
				{
					await EconomyOps.TryCompleteAsync(operationKey, operationId, operationStatus).ConfigureAwait(continueOnCapturedContext: false);
					return true;
				}
				if (!flag)
				{
					if (intentTerminal != null)
					{
						await EconomyOps.TryFailPendingAsync(operationKey, "ledger_" + intentTerminal).ConfigureAwait(continueOnCapturedContext: false);
					}
					return false;
				}
				if (!(targetType == "bank"))
				{
					await EconomyLedger.DrainCharacterAsync(targetId).ConfigureAwait(continueOnCapturedContext: false);
				}
				else
				{
					await EconomyLedger.DrainBankAsync(targetId).ConfigureAwait(continueOnCapturedContext: false);
				}
				string text2 = await EconomyLedger.ReadStatusByCreditKeyAsync(operationKey).ConfigureAwait(continueOnCapturedContext: false);
				if (text2 == "applied")
				{
					return await EconomyOps.TryCompleteAsync(operationKey, operationId, operationStatus).ConfigureAwait(continueOnCapturedContext: false);
				}
				if (EconomyOps.IsLedgerTerminalFailure(text2))
				{
					await EconomyOps.TryFailPendingAsync(operationKey, "ledger_" + text2).ConfigureAwait(continueOnCapturedContext: false);
					return false;
				}
				return false;
			}
			catch (Exception arg)
			{
				Log.Write($"CreditTargetAsync key={operationKey}: {arg}");
				return false;
			}
		}
	}

	public static void SaveLicenses(ExtPlayer player)
	{
		CharacterData character = player.GetCharacterData();
		if (character != null)
		{
			int uuid = character.UUID;
			string licenses = CharacterJsonCodec.SerializeBoolFlags(SnapshotList(character.Licenses));
			List<bool> licenses2 = character.Licenses;
			bool hasMilitaryTicket = licenses2 != null && licenses2.Count > 9 && character.Licenses[9];
			AccountData account = player.GetAccountData();
			SessionData session = player.GetSessionData();
			int playerId = player.Value;
			int generation = session?.SessionGeneration ?? 0;
			string packFence = CharacterJsonCodec.SerializeStarterPacks(SnapshotList(character.StarterPacksBought));
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				_ = 2;
				try
				{
					await using ServerBD db = ServerDb.OpenMain();
					if ((await LinqToDBAsyncCompatibility.UpdateScopedAsync(db.Characters.Where((Characters v) => v.Uuid == uuid && v.StarterPacks == packFence).Set((Characters v) => v.Licenses, licenses)) == 1) & hasMilitaryTicket)
					{
						await Trigger.RunOnMainThreadAsync(() =>
						{
							if (Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player2) && player2.GetUUID() == uuid && player2.GetCharacterData() == character && player2.GetAccountData() == account && player2.GetSessionData() == session && player2.GetFractionId() == 14)
							{
								NeptuneEvo.Fractions.Progress.Repository.Record(player2, "army_certificate", 1, $"military_ticket:{uuid}");
							}
						}, "SaveLicenses", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Character\\Save\\Repository.cs", 812).ConfigureAwait(continueOnCapturedContext: false);
					}
				}
				catch (Exception e)
				{
					NeptuneEvo.Debugs.Repository.Exception(e);
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "SaveLicenses", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Character\\Save\\Repository.cs", 804) != TaskQueueAdmitResult.Accepted)
			{
				Log.Write("License save admission rejected");
			}
		}
	}
}
