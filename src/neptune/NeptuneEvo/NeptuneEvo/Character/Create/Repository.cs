using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Database;
using LinqToDB;
using Localization;
using MySqlConnector;
using NeptuneEvo.Accounts.Models;
using NeptuneEvo.BattlePass;
using NeptuneEvo.BattlePass.Models;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Animations;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using NeptuneEvo.MoneySystem;
using NeptuneEvo.Organizations.CrewSystem;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Players.Phone;
using NeptuneEvo.Players.Phone.Models;
using NeptuneEvo.Quests;
using NeptuneEvo.Utils;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Character.Create;

public class Repository
{
	private static readonly nLog Log = new nLog("Core.Character.Create");

	private static readonly SemaphoreSlim CreateUuidInsertLock = new SemaphoreSlim(1, 1);

	private const int UuidInsertMaxAttempts = 3;

	private const string UuidRecoveryLogFile = "logs/CreateUuidRecovery.txt";

	private static void LogUuidRecovery(ExtPlayer player, string name, int attempts, bool syncOk, string final)
	{
		try
		{
			string text = ((player != null) ? $"{name} ID:{player.Value}" : name);
			using StreamWriter streamWriter = new StreamWriter("logs/CreateUuidRecovery.txt", append: true, Encoding.UTF8);
			streamWriter.WriteLine($"{DateTime.Now} Create uuid recovery: {text} attempts={attempts} syncOk={syncOk} final={final}");
		}
		catch
		{
		}
	}

	public static async Task<int> Create(ExtPlayer player, string firstName, string lastName, int slot, PlayerCustomization customization, SessionData sessionData, AccountData accountData, CharacterData? sourceCharacter, CancellationToken cancellationToken)
	{
		int sourceGeneration = sessionData.SessionGeneration;
		long sourceAccountId = accountData.AccountId;
		long sourceReservation = sessionData.DisconnectSaveSessionId;
		int sourcePlayerId = player.Value;
		CreatorData sourceCreator = sessionData.CreatorData;
		int committedUuid = 0;
		CharacterData committedCharacter = null;
		try
		{
			CharacterData characterData;
			using (CancellationTokenSource budget = SqlExecutionScope.CreateBudget(cancellationToken, 120000))
			{
				using (SqlExecutionScope.Enter(budget.Token))
				{
					int expectedSlot = await Trigger.RunOnMainThreadAsync(() =>
					{
						if (!Trigger.TryResolvePlayer(sourcePlayerId, sourceGeneration, requireGeneration: true, out ExtPlayer player2) || !IsCurrent(player2) || slot < 0 || slot >= accountData.Chars.Count || accountData.Chars[slot] > 0 || accountData.Chars[slot] == -2 || !DurableDisconnectSave.TryReserveSession(0, 0L, sourceReservation))
						{
							throw new InvalidOperationException("Character creation source or slot changed");
						}
						return accountData.Chars[slot];
					}, budget.Token, "Create", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Character\\Create\\Repository.cs", 77).ConfigureAwait(continueOnCapturedContext: false);
					if (firstName.Length < 1 || lastName.Length < 1)
					{
						Fail(LangFunc.GetText(LangType.Ru, DataName.ErrorLenghtName));
						return -1;
					}
					string fullname = firstName + "_" + lastName;
					int result;
					await using (ServerBD db = ServerDb.OpenMain())
					{
						string firstLower = firstName.ToLower();
						string lastLower = lastName.ToLower();
						if (await LinqToDBAsyncCompatibility.AnyAsync(db.Characters, (Characters c) => c.Firstname.ToLower() == firstLower && c.Lastname.ToLower() == lastLower, budget.Token).ConfigureAwait(continueOnCapturedContext: false))
						{
							Fail(LangFunc.GetText(LangType.Ru, DataName.NameUsed));
							result = -1;
						}
						else
						{
							characterData = new CharacterData
							{
								FirstName = firstName,
								LastName = lastName,
								Gender = (customization.Gender == 0),
								Licenses = new List<bool> { false, false, false, false, false, false, false, false, false, false },
								Achievements = new List<bool>(),
								SpawnPos = Customization.GetSpawnPos()
							};
							for (uint num = 0u; num != 10; num++)
							{
								characterData.Achievements.Add(item: false);
							}
							characterData.Money = Main.MoneySettings.CreateCharMoney;
							CustomizationSaveSnapshot customizationSnapshot = Customization.Capture(customization, 0, updateCreate: true);
							bool inserted = false;
							int recoveryAttempts = 0;
							bool syncOk = true;
							int attempt = 1;
							BattlePassData battlePassData;
							List<QuestData> questsData;
							PhoneData phoneData;
							int playerId;
							int gen;
							while (true)
							{
								if (attempt <= 3)
								{
									try
									{
										if (!(await Trigger.RunOnMainThreadAsync(() => Trigger.TryResolvePlayer(sourcePlayerId, sourceGeneration, requireGeneration: true, out ExtPlayer player2) && IsCurrent(player2) && accountData.Chars[slot] == expectedSlot && DurableDisconnectSave.TryReserveSession(0, 0L, sourceReservation), budget.Token, "Create", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Character\\Create\\Repository.cs", 181).ConfigureAwait(continueOnCapturedContext: false)))
										{
											throw new InvalidOperationException("Character creation source changed before commit");
										}
										(int, int) tuple = await CreateSqlAsync(db, sourceAccountId, slot, expectedSlot, BuildCharacterRow(), customizationSnapshot, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
										characterData.UUID = tuple.Item1;
										characterData.Bank = tuple.Item2;
										(committedUuid, _) = tuple;
										committedCharacter = characterData;
										inserted = true;
										if (recoveryAttempts > 0)
										{
											LogUuidRecovery(player, fullname, recoveryAttempts, syncOk, "ok");
										}
									}
									catch (Exception ex) when (MySqlDuplicateKey.Is(ex))
									{
										string text = ex.Message ?? string.Empty;
										bool flag = text.IndexOf("for key 'bank'", StringComparison.OrdinalIgnoreCase) >= 0 || text.IndexOf("for key `bank`", StringComparison.OrdinalIgnoreCase) >= 0;
										object obj = ex.Data["CharacterCreationUuidDuplicate"];
										bool flag2 = obj is bool && (bool)obj;
										if (flag)
										{
											Log.Write("Create duplicate bank: " + text);
											Fail(LangFunc.GetText(LangType.Ru, DataName.SomethingWrong));
											result = -1;
											break;
										}
										if (!flag2)
										{
											Log.Write("Create duplicate key: " + text);
											Fail(LangFunc.GetText(LangType.Ru, DataName.NameUsed));
											result = -1;
											break;
										}
										recoveryAttempts++;
										budget.Token.ThrowIfCancellationRequested();
										await CreateUuidInsertLock.WaitAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
										try
										{
											syncOk = Main.SyncCharactersAutoIncrement();
										}
										finally
										{
											CreateUuidInsertLock.Release();
										}
										if (!syncOk)
										{
											LogUuidRecovery(player, fullname, recoveryAttempts, syncOk: false, "fail");
											Fail(LangFunc.GetText(LangType.Ru, DataName.SomethingWrong));
											result = -1;
											break;
										}
										if (attempt >= 3)
										{
											LogUuidRecovery(player, fullname, recoveryAttempts, syncOk, "fail");
											Fail(LangFunc.GetText(LangType.Ru, DataName.SomethingWrong));
											result = -1;
											break;
										}
										goto IL_0a7c;
									}
								}
								if (!inserted)
								{
									LogUuidRecovery(player, fullname, recoveryAttempts, syncOk, "fail");
									Fail(LangFunc.GetText(LangType.Ru, DataName.SomethingWrong));
									result = -1;
									break;
								}
								battlePassData = await NeptuneEvo.BattlePass.Repository.Load(db, characterData.UUID).ConfigureAwait(continueOnCapturedContext: false);
								questsData = await qMain.Load(db, characterData.UUID).ConfigureAwait(continueOnCapturedContext: false);
								phoneData = await NeptuneEvo.Players.Phone.Repository.Load(db, characterData.UUID, characterData.Sim).ConfigureAwait(continueOnCapturedContext: false);
								if (!(await Trigger.RunOnMainThreadAsync(() =>
								{
									if (!Trigger.TryResolvePlayer(sourcePlayerId, sourceGeneration, requireGeneration: true, out ExtPlayer player2) || !IsCurrent(player2) || accountData.Chars[slot] != expectedSlot || !DurableDisconnectSave.TryReserveSession(characterData.UUID, 0L, sourceReservation))
									{
										return false;
									}
									Bank.Accounts.TryAdd(characterData.Bank, new Bank.Data
									{
										ID = characterData.Bank,
										Type = 1,
										Balance = 0L
									});
									Main.RegisterPersonalBank(characterData.UUID, characterData.Bank);
									Main.TryAddUuid(characterData.UUID);
									Main.PlayerUUIDs.TryAdd(fullname, characterData.UUID);
									Main.PlayerNames.TryAdd(characterData.UUID, fullname);
									accountData.Chars[slot] = characterData.UUID;
									if (accountData.Login != null)
									{
										Main.Usernames[accountData.Login.ToLowerInvariant()] = accountData.Chars;
									}
									player2.SetCharacterData(characterData);
									player2.SetUUID(characterData.UUID);
									player2.SetCustomization(customization);
									return true;
								}, budget.Token, "Create", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Character\\Create\\Repository.cs", 256).ConfigureAwait(continueOnCapturedContext: false)))
								{
									throw new InvalidOperationException("Character creation source or persistence reservation changed");
								}
								playerId = player.Value;
								gen = sourceGeneration;
								await Trigger.RunOnMainThreadAsync(() =>
								{
									try
									{
										if (!Trigger.TryResolvePlayer(playerId, gen, requireGeneration: true, out ExtPlayer player2) || (object)player2 != player || player2.SessionData != sessionData || player2.AccountData != accountData || player2.CharacterData != characterData || accountData.AccountId != sourceAccountId || sessionData.CreatorData != sourceCreator || sessionData.DisconnectSaveSessionId != sourceReservation)
										{
											throw new InvalidOperationException("Character creation hydration source changed");
										}
										if (!sessionData.IsConnect)
										{
											throw new InvalidOperationException("Character creation session disconnected");
										}
										GameLog.Connected(fullname, characterData.UUID, sessionData.RealSocialClub, sessionData.RealHWID, sessionData.Value, NeptuneEvo.Character.Repository.LoginsBlck.Contains(accountData.Login ?? "") ? "-" : (sessionData.Address ?? ""), (sourceAccountId > 0) ? new long?(sourceAccountId) : ((long?)null));
										player2.SetBattlePassData(battlePassData);
										player2.SetMissionTask(new MissionData());
										lock (Main.CharactersLock)
										{
											if (!Main.Characters.Contains(player2))
											{
												Main.Characters.Add(player2);
											}
										}
										player2.Name = fullname;
										player2.SetName(fullname);
										GameLog.AccountLog((accountData.AccountId > 0) ? new long?(accountData.AccountId) : ((long?)null), accountData.HWID ?? "", accountData.IP ?? "", accountData.SocialClub ?? "", "Создан персонаж " + characterData.FirstName + " " + characterData.LastName);
										player2.SetSharedData("NewUser", true);
										qMain.InitQuests(player2, questsData, isSpawn: true);
										NeptuneEvo.Players.Phone.Repository.Init(player2, phoneData);
										NeptuneEvo.Chars.Repository.LoadCharItemsData(player2);
										AnimationsManager.LoadPlayer(player2);
										Manager.LoadPlayer(player2);
									}
									catch (Exception ex3)
									{
										Log.Write("Create Task Exception: " + ex3.ToString());
										throw;
									}
								}, budget.Token, "Create", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Character\\Create\\Repository.cs", 279).ConfigureAwait(continueOnCapturedContext: false);
								result = characterData.UUID;
								break;
								IL_0a7c:
								attempt++;
							}
						}
					}
					return result;
				}
			}
			Characters BuildCharacterRow()
			{
				return new Characters
				{
					Firstname = characterData.FirstName,
					Lastname = characterData.LastName,
					Gender = (sbyte)Convert.ToInt32(characterData.Gender),
					Health = characterData.Health,
					Armor = characterData.Armor,
					Lvl = characterData.LVL,
					Exp = characterData.EXP,
					Money = characterData.Money,
					Bank = characterData.Bank,
					Work = characterData.WorkID,
					Arrest = characterData.ArrestTime,
					Demorgan = characterData.DemorganTime,
					Wanted = CharacterJsonCodec.SerializeWanted(characterData.WantedLVL),
					Adminlvl = characterData.AdminLVL,
					AbonimentTime = characterData.AbonimentTime,
					Licenses = CharacterJsonCodec.SerializeBoolFlags(characterData.Licenses),
					Unwarn = characterData.Unwarn,
					Unmute = characterData.Unmute,
					Ungunban = characterData.Ungunban,
					Warns = characterData.Warns,
					Onduty = CharacterJsonCodec.NullIfEmpty(characterData.OnDutyName),
					Lasthour = characterData.LastHourMin,
					Achiev = CharacterJsonCodec.SerializeBoolFlags(characterData.Achievements),
					Sim = characterData.Sim,
					Pos = JsonConvert.SerializeObject(characterData.SpawnPos),
					Createdate = characterData.CreateDate,
					Demorganinfo = CharacterJsonCodec.SerializeDemorgan(null),
					Warninfo = CharacterJsonCodec.SerializeWarn(null, 0),
					Time = JsonConvert.SerializeObject(new TimeInfo()),
					Deaths = 0uL,
					Kills = 0uL,
					Earnedmoney = 0uL,
					Eattimes = 0uL,
					Hunger = 100,
					Thirst = 100,
					Revived = 0uL,
					Handshaked = 0uL,
					Jobskills = CharacterJsonCodec.SerializeJobSkills(characterData.JobSkills),
					Refcode = CharacterJsonCodec.NullIfEmptyRefcode(characterData.RefCode),
					WeddingName = CharacterJsonCodec.NullIfEmptyWedding(null),
					IsBannedMP = false,
					BanMPReason = CharacterJsonCodec.BanReasonForDb(banned: false, null),
					IsBannedCrime = false,
					BanCrimeReason = CharacterJsonCodec.BanReasonForDb(banned: false, null),
					MissionTask = CharacterJsonCodec.SerializeMission(null),
					SelectedQuest = Zdobich.QuestName,
					FractionTasksData = CharacterJsonCodec.SerializeFractionTasks(null),
					StarterPacks = CharacterJsonCodec.SerializeStarterPacks(characterData.StarterPacksBought)
				};
			}
		}
		catch (Exception ex2)
		{
			Log.Write($"Create Exception committedUuid={committedUuid}: {ex2.ToString()}");
			Fail((committedUuid > 0) ? "Персонаж создан и сохранён. Войдите снова, чтобы его загрузить." : LangFunc.GetText(LangType.Ru, DataName.SomethingWrong));
			return -1;
		}
		void Fail(string message)
		{
			Trigger.SetMainTask(() =>
			{
				if (Trigger.TryResolvePlayer(sourcePlayerId, sourceGeneration, requireGeneration: true, out ExtPlayer player2) && IsCurrent(player2, allowCommitted: true))
				{
					ClientEvents.client_characters_create_error(player2, message, 3000);
				}
			}, "Create", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Character\\Create\\Repository.cs", 68);
		}
		bool IsCurrent(ExtPlayer live, bool allowCommitted = false)
		{
			if ((object)live == player && live.SessionData == sessionData && live.AccountData == accountData && accountData.AccountId == sourceAccountId && (live.CharacterData == sourceCharacter || (allowCommitted && committedCharacter != null && live.CharacterData == committedCharacter)) && sessionData.IsConnect && sessionData.CreatorData == sourceCreator && !sourceCreator.Changed && sessionData.SessionGeneration == sourceGeneration && sessionData.DisconnectSaveAccountId == sourceAccountId && sourceReservation > 0)
			{
				return sessionData.DisconnectSaveSessionId == sourceReservation;
			}
			return false;
		}
	}

	public static async Task<(int Uuid, int Bank)> CreateSqlAsync(ServerBD db, long accountId, int slot, int expectedSlot, Characters character, CustomizationSaveSnapshot customization, CancellationToken ct)
	{
		if (db == null)
		{
			throw new ArgumentNullException("db");
		}
		if (character == null)
		{
			throw new ArgumentNullException("character");
		}
		if (customization == null)
		{
			throw new ArgumentNullException("customization");
		}
		if (accountId <= 0)
		{
			throw new ArgumentOutOfRangeException("accountId");
		}
		if (slot < 0 || slot > 2)
		{
			throw new ArgumentOutOfRangeException("slot");
		}
		if (expectedSlot != -1 && expectedSlot != 0)
		{
			throw new ArgumentOutOfRangeException("expectedSlot");
		}
		if (db.Transaction != null)
		{
			throw new InvalidOperationException("Character creation requires its own transaction");
		}
		if (character.Uuid != 0 || character.Bank.GetValueOrDefault() != 0 || string.IsNullOrWhiteSpace(character.Firstname) || string.IsNullOrWhiteSpace(character.Lastname) || customization.Uuid != 0 || customization.Skip || customization.Gender < 0 || customization.Gender > 1 || character.Gender != ((customization.Gender == 0) ? ((sbyte)1) : ((sbyte)0)))
		{
			throw new ArgumentException("Invalid detached character creation data");
		}
		int? originalBank = character.Bank;
		int uuid = 0;
		int bank = 0;
		bool writesComplete = false;
		string connectionString = db.ConnectionString;
		string slotColumn = "character" + (slot + 1);
		StorefrontPurchaseStore.UniqueLease nameLease = null;
		(int Uuid, int Bank) result;
		try
		{
			await SqlSaveTransaction.RunAsync(db, async (CancellationToken token) =>
			{
				MySqlConnection connection = (db.TryGetDbConnection() as MySqlConnection) ?? throw new InvalidOperationException("Character creation connection missing");
				MySqlTransaction transaction = (db.Transaction as MySqlTransaction) ?? throw new InvalidOperationException("Character creation transaction missing");
				if (string.IsNullOrWhiteSpace(connectionString))
				{
					connectionString = connection.ConnectionString;
				}
				nameLease = await StorefrontPurchaseStore.UniqueLease.AcquireNameAsync(connection, character.Firstname + "_" + character.Lastname, token, transaction).ConfigureAwait(continueOnCapturedContext: false);
				if (nameLease == null)
				{
					throw new InvalidOperationException("Character creation name is unavailable");
				}
				await using (MySqlCommand name = new MySqlCommand("SELECT 1 FROM `characters` WHERE LOWER(`firstname`)=@first AND LOWER(`lastname`)=@last LIMIT 1", connection, transaction))
				{
					name.Parameters.AddWithValue("@first", character.Firstname.ToLowerInvariant());
					name.Parameters.AddWithValue("@last", character.Lastname.ToLowerInvariant());
					if (await name.ExecuteScalarAsync(token).ConfigureAwait(continueOnCapturedContext: false) != null)
					{
						throw new InvalidOperationException("Character creation name is unavailable");
					}
				}
				await SqlTransactionTables.RequireInnoDbAsync(connection, transaction, token, "accounts", "characters", "money", "customization").ConfigureAwait(continueOnCapturedContext: false);
				int observedSlot;
				await using (MySqlCommand name = new MySqlCommand("SELECT `" + slotColumn + "` FROM `accounts` WHERE `id`=@account FOR UPDATE", connection, transaction))
				{
					name.Parameters.AddWithValue("@account", accountId);
					object obj2 = await name.ExecuteScalarAsync(token).ConfigureAwait(continueOnCapturedContext: false);
					if (obj2 == null || obj2 == DBNull.Value)
					{
						throw new InvalidOperationException("Character creation account slot changed or is unavailable");
					}
					observedSlot = Convert.ToInt32(obj2);
					bool flag = observedSlot != -1 && observedSlot != 0;
					if (flag)
					{
						bool flag2 = observedSlot <= 0;
						if (!flag2)
						{
							flag2 = await LinqToDBAsyncCompatibility.AnyAsync(db.Characters, (Characters row) => row.Uuid == observedSlot, token).ConfigureAwait(continueOnCapturedContext: false);
						}
						flag = flag2;
					}
					if (flag)
					{
						throw new InvalidOperationException("Character creation account slot changed or is unavailable");
					}
				}
				bank = await db.InsertWithInt32IdentityAsync(new Moneys
				{
					Type = 1,
					Balance = 0L
				}, null, null, null, null, TableOptions.NotSet, token).ConfigureAwait(continueOnCapturedContext: false);
				if (bank <= 0)
				{
					throw new InvalidOperationException("Character creation bank identity missing");
				}
				character.Bank = bank;
				try
				{
					uuid = await db.InsertWithInt32IdentityAsync(character, null, null, null, null, TableOptions.NotSet, token).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch (Exception ex2) when (MySqlDuplicateKey.Is(ex2))
				{
					while (ex2 != null)
					{
						string text = ex2.Message ?? string.Empty;
						if (text.IndexOf("for key 'PRIMARY'", StringComparison.OrdinalIgnoreCase) >= 0 || text.IndexOf("for key `PRIMARY`", StringComparison.OrdinalIgnoreCase) >= 0 || text.IndexOf("for key 'uuid'", StringComparison.OrdinalIgnoreCase) >= 0 || text.IndexOf("for key `uuid`", StringComparison.OrdinalIgnoreCase) >= 0 || text.IndexOf("for key 'characters.PRIMARY'", StringComparison.OrdinalIgnoreCase) >= 0 || text.IndexOf("for key 'characters.uuid'", StringComparison.OrdinalIgnoreCase) >= 0)
						{
							ex2.Data["CharacterCreationUuidDuplicate"] = true;
							break;
						}
						_ = ex2.InnerException;
					}
					throw;
				}
				if (uuid <= 0)
				{
					throw new InvalidOperationException("Character creation identity missing");
				}
				await db.InsertOrReplaceAsync(new Customizations
				{
					Uuid = uuid,
					Gender = customization.Gender,
					Parents = customization.Parents,
					Features = customization.Features,
					Appearance = customization.Appearance,
					Hair = customization.Hair,
					Tattoos = customization.Tattoos,
					Eyec = customization.EyeColor,
					Iscreated = 1
				}, null, null, null, null, TableOptions.NotSet, token).ConfigureAwait(continueOnCapturedContext: false);
				await using MySqlCommand attach = new MySqlCommand("UPDATE `accounts` SET `" + slotColumn + "`=@uuid WHERE `id`=@account AND `" + slotColumn + "`=@expected", connection, transaction);
				attach.Parameters.AddWithValue("@uuid", uuid);
				attach.Parameters.AddWithValue("@account", accountId);
				attach.Parameters.AddWithValue("@expected", observedSlot);
				if (await attach.ExecuteNonQueryAsync(token).ConfigureAwait(continueOnCapturedContext: false) != 1)
				{
					throw new InvalidOperationException("Character creation account slot was not attached");
				}
				writesComplete = true;
			}, ct).ConfigureAwait(continueOnCapturedContext: false);
			result = (Uuid: uuid, Bank: bank);
		}
		catch
		{
			if (writesComplete && uuid > 0 && bank > 0 && !string.IsNullOrWhiteSpace(connectionString))
			{
				try
				{
					if (!(await ConfirmCreatedCharacterAsync(connectionString, accountId, slotColumn, uuid, bank, character, customization).ConfigureAwait(continueOnCapturedContext: false)))
					{
						goto end_IL_03f2;
					}
					result = (Uuid: uuid, Bank: bank);
					goto end_IL_03a3;
					end_IL_03f2:;
				}
				catch (Exception ex)
				{
					Log.Write($"Character creation confirmation failed account={accountId} uuid={uuid} bank={bank}: {ex.GetType().Name}");
				}
			}
			throw;
			end_IL_03a3:;
		}
		finally
		{
			if (nameLease != null)
			{
				await nameLease.DisposeAsync().ConfigureAwait(continueOnCapturedContext: false);
			}
			character.Bank = originalBank;
		}
		return result;
	}

	private static async Task<bool> ConfirmCreatedCharacterAsync(string connectionString, long accountId, string slotColumn, int uuid, int bank, Characters character, CustomizationSaveSnapshot customization)
	{
		using CancellationTokenSource budget = new CancellationTokenSource(TimeSpan.FromSeconds(5.0));
		bool result;
		await using (MySqlConnection connection = new MySqlConnection(connectionString))
		{
			await connection.OpenAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
			bool flag2;
			await using (MySqlCommand read = new MySqlCommand("SELECT c.`firstname`,c.`lastname`,c.`gender`,c.`money`,m.`type`,m.`balance`,s.`gender`,s.`parents`,s.`features`,s.`appearance`,s.`hair`,s.`tattoos`,s.`eyec`,s.`iscreated` FROM `accounts` a JOIN `characters` c ON c.`uuid`=a.`" + slotColumn + "` JOIN `money` m ON m.`id`=c.`bank` JOIN `customization` s ON s.`uuid`=c.`uuid` WHERE a.`id`=@account AND c.`uuid`=@uuid AND c.`bank`=@bank", connection))
			{
				read.Parameters.AddWithValue("@account", accountId);
				read.Parameters.AddWithValue("@uuid", uuid);
				read.Parameters.AddWithValue("@bank", bank);
				bool flag;
				await using (MySqlDataReader rows = await read.ExecuteReaderAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false))
				{
					flag = await rows.ReadAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false) && !rows.IsDBNull(0) && rows.GetString(0) == character.Firstname && !rows.IsDBNull(1) && rows.GetString(1) == character.Lastname && !rows.IsDBNull(2) && rows.GetSByte(2) == character.Gender && (rows.IsDBNull(3) ? ((long?)null) : new long?(rows.GetInt64(3))) == character.Money && rows.GetSByte(4) == 1 && rows.GetInt64(5) == 0L && !rows.IsDBNull(6) && rows.GetSByte(6) == customization.Gender && !rows.IsDBNull(7) && rows.GetString(7) == customization.Parents && !rows.IsDBNull(8) && rows.GetString(8) == customization.Features && !rows.IsDBNull(9) && rows.GetString(9) == customization.Appearance && !rows.IsDBNull(10) && rows.GetString(10) == customization.Hair && !rows.IsDBNull(11) && rows.GetString(11) == customization.Tattoos && !rows.IsDBNull(12) && rows.GetInt32(12) == customization.EyeColor && rows.GetSByte(13) == 1;
				}
				flag2 = flag;
			}
			result = flag2;
		}
		return result;
	}
}
