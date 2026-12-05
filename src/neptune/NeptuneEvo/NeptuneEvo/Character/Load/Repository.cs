using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;
using Database;
using GTANetworkAPI;
using LinqToDB;
using LinqToDB.Linq;
using NeptuneEvo.Accounts;
using NeptuneEvo.Accounts.LoadCharacter;
using NeptuneEvo.Accounts.Models;
using NeptuneEvo.ArmorSkins;
using NeptuneEvo.BattlePass;
using NeptuneEvo.BattlePass.Models;
using NeptuneEvo.Character.BindConfig;
using NeptuneEvo.Character.BindConfig.Models;
using NeptuneEvo.Character.Cases;
using NeptuneEvo.Character.Config;
using NeptuneEvo.Character.Friend;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Character.Spawn;
using NeptuneEvo.Chars;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using NeptuneEvo.MoneySystem;
using NeptuneEvo.Organizations;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.PedSystem.Pet;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Players.Phone;
using NeptuneEvo.Players.Phone.Messages;
using NeptuneEvo.Players.Phone.Models;
using NeptuneEvo.Players.Phone.Sim;
using NeptuneEvo.Quests;
using NeptuneEvo.Table.Tasks.Models;
using NeptuneEvo.Utils;
using NeptuneEvo.Utils.Sync;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Character.Load;

public class Repository
{
	private static readonly nLog Log = new nLog("Core.Character.Load");

	public static void AbortSelect(ExtPlayer player, string message)
	{
		if (player == null)
		{
			return;
		}
		Trigger.SetMainTask(() =>
		{
			if (player.Exists)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, message, 5000);
				ClientEvents.client_spawn_abort(player, "selectchar");
			}
		}, "AbortSelect", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Character\\Load\\Repository.cs", 38);
	}

	private static ConfigData NormalizeConfigData(ConfigData configData)
	{
		if (configData == null)
		{
			configData = new ConfigData();
		}
		ConfigData configData2 = configData;
		if (configData2.BindConfig == null)
		{
			Dictionary<object, int> dictionary = (configData2.BindConfig = new Dictionary<object, int>());
		}
		configData2 = configData;
		if (configData2.AdminOption == null)
		{
			AdminOption adminOption = (configData2.AdminOption = new AdminOption());
		}
		if (string.IsNullOrEmpty(configData.AnimBind))
		{
			configData.AnimBind = "[0,0,0,0,0,0,0,0]";
		}
		if (string.IsNullOrEmpty(configData.MacroData))
		{
			configData.MacroData = "";
		}
		return configData;
	}

	private static PlayerCustomization NormalizeCustomization(PlayerCustomization customization)
	{
		if (customization == null)
		{
			customization = new PlayerCustomization();
		}
		PlayerCustomization playerCustomization = customization;
		if (playerCustomization.Parents == null)
		{
			ParentData parentData = (playerCustomization.Parents = new ParentData(0, 0, 1f, 1f));
		}
		playerCustomization = customization;
		if (playerCustomization.Features == null)
		{
			float[] array = (playerCustomization.Features = new float[20]);
		}
		playerCustomization = customization;
		if (playerCustomization.Appearance == null)
		{
			AppearanceItem[] array3 = (playerCustomization.Appearance = Array.Empty<AppearanceItem>());
		}
		playerCustomization = customization;
		if (playerCustomization.Hair == null)
		{
			HairData hairData = (playerCustomization.Hair = new HairData(0, 0, 0));
		}
		playerCustomization = customization;
		if (playerCustomization.Tattoos == null)
		{
			Dictionary<int, List<Tattoo>> dictionary = (playerCustomization.Tattoos = new Dictionary<int, List<Tattoo>>());
		}
		if (customization.Appearance.Length == 0)
		{
			customization.Appearance = new PlayerCustomization().Appearance;
		}
		for (int i = 0; i < customization.Appearance.Length; i++)
		{
			AppearanceItem[] array3 = customization.Appearance;
			int num = i;
			if (array3[num] == null)
			{
				array3[num] = new AppearanceItem(255, 1f, 0);
			}
		}
		return customization;
	}

	private static void OnLoadFailed(ExtPlayer player, int uuid, SessionData session, int generation, string phase, Exception e, string? detail = null)
	{
		Log.Write(string.IsNullOrEmpty(detail) ? $"Load({uuid}) Exception phase={phase}: {e}" : $"Load({uuid}) Exception phase={phase} {detail}: {e}");
		try
		{
			Trigger.SetMainTask(() =>
			{
				if (Trigger.TryResolvePlayer(player.Value, generation, requireGeneration: true, out ExtPlayer player2) && (object)player2 == player && player2.SessionData == session && player2.CharacterData == null && !session.LifecycleToken.IsCancellationRequested)
				{
					Notify.Send(player2, NotifyType.Error, NotifyPosition.BottomCenter, "Ошибка загрузки персонажа. Попробуйте ещё раз.", 5000);
					ClientEvents.client_spawn_abort(player2, "loadFailed");
					NeptuneEvo.Accounts.LoadCharacter.Repository.Schedule(player2, DateTime.Now);
				}
			}, "OnLoadFailed", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Character\\Load\\Repository.cs", 86);
		}
		catch (Exception arg)
		{
			Log.Write($"Load({uuid}) failure notification could not be scheduled phase={phase}: {arg}", nLog.Type.Warn);
		}
	}

	public static async Task Load(ExtPlayer player, int uuid, string spawnid)
	{
		string phase = "init";
		string loadDetail = null;
		ExtPlayer loadPlayer = player;
		int loadPlayerId = player.Value;
		SessionData loadSession = player.GetSessionData();
		AccountData loadAccount = player.GetAccountData();
		int spawnGeneration = loadSession?.SessionGeneration ?? 0;
		CharacterData boundCharacter = null;
		long boundSessionId = 0L;
		bool loadCompleted = false;
		Exception loadError = null;
		CancellationToken loadToken;
		using (CancellationTokenSource budget = SqlExecutionScope.CreateBudget(loadSession?.LifecycleToken ?? CancellationToken.None, 120000))
		{
			using (SqlExecutionScope.Enter(budget.Token))
			{
				loadToken = budget.Token;
				try
				{
					_ = 23;
					try
					{
						SessionData sessionData = loadSession;
						if (sessionData == null)
						{
							AbortSelect(player, "Сессия не найдена. Выберите персонажа ещё раз.");
							goto end_IL_0211;
						}
						AccountData accountData = loadAccount;
						if (accountData == null)
						{
							AbortSelect(player, "Аккаунт не найден. Войдите ещё раз.");
							goto end_IL_0211;
						}
						if (player.IsCharacterData())
						{
							goto end_IL_0211;
						}
						if (GameLog.OnlineQueue.ContainsKey(uuid))
						{
							GameLog.Disconnected(uuid, player.Value, "Удаление старого подключения (Баг)");
						}
						phase = "pending_save";
						await DurableDisconnectSave.EnsureSavedBeforeCharacterLoadAsync(uuid, loadToken).ConfigureAwait(continueOnCapturedContext: false);
						loadToken.ThrowIfCancellationRequested();
						ServerBD db = ServerDb.OpenMain();
						try
						{
							phase = "ban";
							if (await LinqToDBAsyncCompatibility.AnyAsync(db.Banned, (Banneds v) => v.Uuid == uuid && v.Until > ServerTime.NowMsk, loadToken))
							{
								AbortSelect(player, "Ты не пройдёшь!");
								return;
							}
							if (await CharacterWipeJobs.IsLoginBlockedAsync(uuid).ConfigureAwait(continueOnCapturedContext: false))
							{
								AbortSelect(player, "Персонаж очищается администратором. Попробуйте позже.");
								return;
							}
							phase = "fetch";
							Characters character = await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(db.Characters.Where((Characters v) => v.Uuid == uuid), loadToken);
							if (character != null)
							{
								if (character.IsDelete)
								{
									AbortSelect(player, "Ты не пройдёшь!");
									return;
								}
								string fullname = character.Firstname + "_" + character.Lastname;
								loadDetail = "Bank=" + (character.Bank.HasValue ? character.Bank.Value.ToString() : "null") + " Unwarn=" + (character.Unwarn.HasValue ? character.Unwarn.Value.ToString("O") : "null") + " Createdate=" + (character.Createdate.HasValue ? character.Createdate.Value.ToString("O") : "null");
								if (!character.Unwarn.HasValue || !character.Createdate.HasValue || !character.Bank.HasValue || character.Bank == 0)
								{
									Log.Write($"Load({uuid}) nullable gap {loadDetail}");
								}
								phase = "map";
								CharacterData characterData = new CharacterData
								{
									UUID = character.Uuid,
									FirstName = character.Firstname,
									LastName = character.Lastname,
									Gender = NeptuneEvo.Utils.Repository.SafeConvertToBoolean(character.Gender.GetValueOrDefault()),
									Health = (character.Health ?? 100),
									Armor = character.Armor.GetValueOrDefault(),
									LVL = character.Lvl.GetValueOrDefault(),
									EXP = character.Exp.GetValueOrDefault(),
									Money = character.Money.GetValueOrDefault(),
									Bank = character.Bank.GetValueOrDefault(),
									CardType = character.Cardtype.GetValueOrDefault(),
									WorkID = character.Work.GetValueOrDefault(),
									AbonimentTime = character.AbonimentTime,
									ArrestTime = character.Arrest.GetValueOrDefault(),
									DemorganTime = character.Demorgan.GetValueOrDefault(),
									AdminLVL = 0,
									AdminLVLStored = character.Adminlvl.GetValueOrDefault(),
									AloginPassword = (character.AloginPassword ?? string.Empty),
									AdminNick = (character.AdminNick ?? string.Empty),
									AloginPersist = character.AloginPersist,
									Unwarn = (character.Unwarn ?? DateTime.MinValue),
									Unmute = character.Unmute.GetValueOrDefault(),
									Ungunban = character.Ungunban.GetValueOrDefault(),
									Warns = character.Warns.GetValueOrDefault(),
									OnDutyName = CharacterJsonCodec.CoalesceEmpty(character.Onduty),
									LastHourMin = character.Lasthour.GetValueOrDefault(),
									Sim = (character.Sim ?? (-1)),
									CreateDate = (character.Createdate ?? DateTime.Now),
									Deaths = character.Deaths.GetValueOrDefault(),
									Kills = character.Kills.GetValueOrDefault(),
									EarnedMoney = character.Earnedmoney.GetValueOrDefault(),
									EatTimes = character.Eattimes.GetValueOrDefault(),
									Hunger = ((character.Hunger > 100) ? 100 : character.Hunger),
									Thirst = ((character.Thirst > 100) ? 100 : character.Thirst),
									Revived = character.Revived.GetValueOrDefault(),
									Handshaked = character.Handshaked.GetValueOrDefault(),
									RefCode = CharacterJsonCodec.NullIfEmptyRefcode(character.Refcode),
									WeddingUUID = character.WeddingUUID,
									WeddingName = CharacterJsonCodec.CoalesceEmpty(CharacterJsonCodec.NullIfEmptyWedding(character.WeddingName)),
									IsBannedMP = NeptuneEvo.Utils.Repository.SafeConvertToBoolean(character.IsBannedMP),
									BanMPReason = CharacterJsonCodec.CoalesceEmpty(character.BanMPReason),
									IsBannedCrime = NeptuneEvo.Utils.Repository.SafeConvertToBoolean(character.IsBannedCrime),
									BanCrimeReason = CharacterJsonCodec.CoalesceEmpty(character.BanCrimeReason),
									SelectedQuest = character.SelectedQuest,
									IsForbesShow = character.IsForbesShow,
									IsLucky = character.IsLucky,
									FreeLuckyWheelSpins = character.FreeLuckyWheelSpins.GetValueOrDefault(),
									LuckyWheelLastSpin = character.LuckyWheelLastSpin,
									PremiumTier = (byte)character.PremiumTier,
									PremiumUntil = character.PremiumUntil,
									PremiumPropertyGraceUntil = character.PremiumPropertyGraceUntil,
									PremiumLastTcHour = character.PremiumLastTcHour,
									PremiumDailyCaseDay = character.PremiumDailyCaseDay,
									LastHairChangeTime = CharacterJsonCodec.DeserializeHair(character.Hair),
									CamAccess = (character.CamAccess != 0),
									LoginStreakDay = character.LoginStreakDay,
									LoginStreakLastDate = character.LoginStreakLastDate?.Date,
									DrugAddictionUses = character.DrugAddictionUses,
									DrugAddictionActive = (character.DrugAddictionActive != 0),
									HitmanOrderCdUntil = character.HitmanOrderCdUntil,
									HitmanVictimProtectedUntil = character.HitmanVictimProtectedUntil
								};
								characterData.DemorganInfo = CharacterJsonCodec.DeserializeDemorgan(character.Demorganinfo);
								characterData.ArrestInfo = CharacterJsonCodec.DeserializeArrest(character.Arrestinfo);
								characterData.WarnInfo = CharacterJsonCodec.DeserializeWarn(character.Warninfo);
								try
								{
									characterData.Time = JsonConvert.DeserializeObject<TimeInfo>(character.Time ?? "{}") ?? new TimeInfo();
								}
								catch
								{
									characterData.Time = new TimeInfo();
								}
								characterData.WantedLVL = CharacterJsonCodec.DeserializeWanted(character.Wanted);
								characterData.Licenses = CharacterJsonCodec.DeserializeLicenses(character.Licenses);
								characterData.Achievements = CharacterJsonCodec.DeserializeAchievements(character.Achiev);
								characterData.JobSkills = CharacterJsonCodec.DeserializeJobSkills(character.Jobskills);
								characterData.StarterPacksBought = CharacterJsonCodec.DeserializeStarterPacks(character.StarterPacks);
								phase = "org";
								OrganizationMemberData organizationMemberData = Manager.GetOrganizationMemberData(characterData.UUID);
								if (organizationMemberData != null)
								{
									OrganizationData organizationData = Manager.GetOrganizationData(organizationMemberData.Id);
									if (organizationMemberData.Rank == 2 && organizationData != null && organizationData.OwnerUUID == -1)
									{
										organizationData.OwnerUUID = character.Uuid;
										await db.Organizations.Where((global::Database.Organizations v) => v.Organization == organizationData.Id).Set((global::Database.Organizations v) => v.OwnerUUID, character.Uuid).UpdateAsync(loadToken);
									}
								}
								characterData.BankMoney = Bank.GetBalance(characterData.Bank);
								if (character.Pos == null || character.Pos.Contains("NaN") || character.Pos.Contains("null"))
								{
									if (characterData.LVL <= 0)
									{
										int num = ThreadSafeRandom.Next(0, Customization.SpawnPoints.Length);
										characterData.SpawnPos = Customization.SpawnPoints[num].PlayerPosition;
									}
									else
									{
										characterData.SpawnPos = new Vector3(-1039.1376, -2739.8928, 20.16927);
									}
								}
								else
								{
									characterData.SpawnPos = JsonConvert.DeserializeObject<Vector3>(character.Pos ?? "{}") ?? new Vector3(-1039.1376, -2739.8928, 20.16927);
								}
								characterData.SpawnPos = SpawnPlacementResolver.NormalizeOwnedPropertyZ(characterData.UUID, characterData.SpawnPos);
								characterData.CurPosition = null;
								phase = "friends";
								CharacterData characterData2 = characterData;
								characterData2.Friends = await NeptuneEvo.Character.Friend.Repository.Load(db, fullname);
								characterData2 = characterData;
								characterData2.QuestsData = await qMain.Load(db, characterData.UUID);
								characterData2 = characterData;
								characterData2.ConfigData = await NeptuneEvo.Character.BindConfig.Repository.Load(db, characterData.UUID);
								characterData2 = characterData;
								characterData2.CasesData = await NeptuneEvo.Character.Cases.Repository.Load(db, characterData.UUID);
								await ArmorSkinPlayerStore.LoadAsync(db, characterData.UUID, characterData);
								characterData2 = characterData;
								characterData2.ChatData = await NeptuneEvo.Character.Config.Repository.Load(db, characterData.UUID);
								List<Pets> pets = await NeptuneEvo.PedSystem.Pet.Repository.LoadPlayerPet(db, characterData.UUID);
								phase = "customization";
								PlayerCustomization customPlayerData = await LoadCustomization(db, characterData.UUID, loadToken);
								BattlePassData battlePassData = await NeptuneEvo.BattlePass.Repository.Load(db, characterData.UUID);
								PhoneData phoneData = await NeptuneEvo.Players.Phone.Repository.Load(db, characterData.UUID, characterData.Sim);
								TableTaskPlayerData[] fractionTasksData = CharacterJsonCodec.DeserializeFractionTasks(character.FractionTasksData);
								characterData.ConfigData = NormalizeConfigData(characterData.ConfigData);
								characterData.WarnInfo = CharacterJsonCodec.NormalizeWarnInfo(characterData.WarnInfo);
								customPlayerData = ((customPlayerData == null) ? null : NormalizeCustomization(customPlayerData));
								phase = "bind";
								if (!(await EconomyWriteCoordinator.RunAsync(new string[1] { EconomyWriteCoordinator.Character(characterData.UUID) }, async () =>
								{
									loadToken.ThrowIfCancellationRequested();
									await EconomyLedger.DrainCharacterAsync(characterData.UUID).ConfigureAwait(continueOnCapturedContext: false);
									BankSystem.ProcessDepositCloseLoginRetries(characterData.UUID);
									int loadedSim = characterData.Sim;
									var currentCharacter = (await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(from v in db.Characters
										where v.Uuid == characterData.UUID
										select new
										{
											v.Firstname, v.Lastname, v.WeddingUUID, v.WeddingName, v.Sim, v.Money, v.Warns, v.Warninfo, v.Unwarn, v.Unmute,
											v.Ungunban, v.Arrest, v.Arrestinfo, v.Demorgan, v.Demorganinfo
										}, loadToken).ConfigureAwait(continueOnCapturedContext: false)) ?? throw new InvalidOperationException("Character disappeared during load");
									characterData.Money = currentCharacter.Money ?? characterData.Money;
									characterData.FirstName = currentCharacter.Firstname;
									characterData.LastName = currentCharacter.Lastname;
									characterData.WeddingUUID = currentCharacter.WeddingUUID;
									characterData.WeddingName = CharacterJsonCodec.CoalesceEmpty(CharacterJsonCodec.NullIfEmptyWedding(currentCharacter.WeddingName));
									int num2 = currentCharacter.Sim ?? (-1);
									if (characterData.Sim != num2)
									{
										characterData.Sim = num2;
										PhoneData phoneData2 = phoneData;
										phoneData2.MessagesList = await NeptuneEvo.Players.Phone.Messages.Repository.Load(db, characterData.UUID, num2, loadToken).ConfigureAwait(continueOnCapturedContext: false);
									}
									string loadedName = fullname;
									fullname = characterData.FirstName + "_" + characterData.LastName;
									if (!string.Equals(loadedName, fullname, StringComparison.Ordinal))
									{
										CharacterData characterData3 = characterData;
										characterData3.Friends = await NeptuneEvo.Character.Friend.Repository.Load(db, fullname).ConfigureAwait(continueOnCapturedContext: false);
									}
									characterData.Warns = currentCharacter.Warns.GetValueOrDefault();
									characterData.WarnInfo = CharacterJsonCodec.DeserializeWarn(currentCharacter.Warninfo);
									characterData.Unwarn = currentCharacter.Unwarn ?? DateTime.MinValue;
									characterData.Unmute = currentCharacter.Unmute.GetValueOrDefault();
									characterData.Ungunban = currentCharacter.Ungunban.GetValueOrDefault();
									characterData.ArrestTime = currentCharacter.Arrest.GetValueOrDefault();
									characterData.ArrestInfo = CharacterJsonCodec.DeserializeArrest(currentCharacter.Arrestinfo);
									characterData.DemorganTime = currentCharacter.Demorgan.GetValueOrDefault();
									characterData.DemorganInfo = CharacterJsonCodec.DeserializeDemorgan(currentCharacter.Demorganinfo);
									HashSet<string> heldKeys = EconomyWriteCoordinator.CaptureHeld();
									return await Trigger.RunOnMainThreadAsync(() =>
									{
										HashSet<string> previous = EconomyWriteCoordinator.InstallHeldOverlay(heldKeys);
										try
										{
											if (!TryResolveLoadPlayer(out var live))
											{
												return false;
											}
											if (sessionData.DisconnectSaveSessionId <= 0 || sessionData.DisconnectSaveAccountId != accountData.AccountId)
											{
												throw new InvalidOperationException("Character load persistence reservation is missing");
											}
											boundSessionId = EconomyRamProjection.BeginSession(characterData.UUID, sessionData.DisconnectSaveSessionId);
											boundCharacter = characterData;
											sessionData.EconomySessionId = boundSessionId;
											live.SetCharacterData(characterData);
											live.SetUUID(characterData.UUID);
											if (!string.Equals(loadedName, fullname, StringComparison.Ordinal))
											{
												((ICollection<KeyValuePair<string, int>>)Main.PlayerUUIDs).Remove(new KeyValuePair<string, int>(loadedName, characterData.UUID));
											}
											Main.PlayerNames[characterData.UUID] = fullname;
											Main.PlayerUUIDs[fullname] = characterData.UUID;
											if (loadedSim != characterData.Sim)
											{
												((ICollection<KeyValuePair<int, int>>)Main.SimCards).Remove(new KeyValuePair<int, int>(loadedSim, characterData.UUID));
											}
											if (characterData.Sim > 0)
											{
												Main.SimCards[characterData.Sim] = characterData.UUID;
												NeptuneEvo.Players.Phone.Sim.Repository.Add(characterData.Sim);
											}
											Main.TryAddUuid(characterData.UUID);
											Main.RegisterPersonalBank(characterData.UUID, characterData.Bank);
											sessionData.LastHairChangeTime = characterData.LastHairChangeTime;
											if (characterData.CardType > 0 && characterData.CardType <= 4)
											{
												BankSystem.PlayerCardTypes[characterData.UUID] = (CardType)characterData.CardType;
											}
											long? accountId = ((accountData.AccountId > 0) ? new long?(accountData.AccountId) : ((long?)null));
											GameLog.Connected(fullname, characterData.UUID, sessionData.RealSocialClub, sessionData.RealHWID, sessionData.Value, NeptuneEvo.Character.Repository.LoginsBlck.Contains(accountData.Login ?? "") ? "-" : (sessionData.Address ?? ""), accountId);
											lock (Main.CharactersLock)
											{
												if (!Main.Characters.Contains(live))
												{
													Main.Characters.Add(live);
												}
											}
											if (characterData.AdminLVLStored <= 1)
											{
												AdminConsole.PlayerLog(live);
											}
											return true;
										}
										finally
										{
											EconomyWriteCoordinator.RestoreHeld(previous);
										}
									}, loadToken, "Load", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Character\\Load\\Repository.cs", 406).ConfigureAwait(continueOnCapturedContext: false);
								}, 5000, loadToken).ConfigureAwait(continueOnCapturedContext: false)))
								{
									return;
								}
								await TradeSessionStore.ResyncOnLoginAsync(characterData.UUID).ConfigureAwait(continueOnCapturedContext: false);
								MissionData missionTask = CharacterJsonCodec.DeserializeMission(character.MissionTask);
								phase = "inventory_hydrate";
								TaskCompletionSource<bool> snapTcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
								using (loadToken.Register(() =>
								{
									snapTcs.TrySetCanceled(loadToken);
								}))
								{
									if (Trigger.SetBulkTask(async (CancellationToken ct) =>
									{
										try
										{
											snapTcs.TrySetResult(NeptuneEvo.Chars.Repository.EnsureSpawnInventorySnapshotsReady(characterData.UUID));
										}
										catch (Exception exception)
										{
											snapTcs.TrySetException(exception);
										}
									}, null, loadToken, 120000, TaskQueueWorkPolicy.SingleFlightJoin, "Load", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Character\\Load\\Repository.cs", 467) != TaskQueueAdmitResult.Accepted)
									{
										snapTcs.TrySetException(new InvalidOperationException("spawn inventory snap admit rejected"));
									}
									if (!(await snapTcs.Task.ConfigureAwait(continueOnCapturedContext: false)))
									{
										AbortSelect(player, "Не удалось загрузить инвентарь. Попробуйте ещё раз.");
										return;
									}
									phase = "task";
									string taskPhase = "init";
									bool spawnOk = false;
									try
									{
										await Trigger.RunOnMainThreadAsync(() =>
										{
											taskPhase = "init";
											if (TryResolveLoadPlayer(out player))
											{
												sessionData = player.GetSessionData();
												if (sessionData == null || !sessionData.IsConnect)
												{
													AbortSelect(player, "Сессия не найдена. Выберите персонажа ещё раз.");
												}
												else
												{
													if (customPlayerData != null)
													{
														player.SetCustomization(customPlayerData);
													}
													Main.HelloText(player);
													player.FractionTasksData = fractionTasksData;
													player.Name = fullname;
													player.SetName(fullname);
													Main.PlayerUUIDToPlayerId[characterData.UUID] = player.Value;
												}
											}
										}, loadToken, "Load", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Character\\Load\\Repository.cs", 491).ConfigureAwait(continueOnCapturedContext: false);
										await Trigger.RunOnMainThreadAsync(() =>
										{
											taskPhase = "bind";
											if (TryResolveLoadPlayer(out player))
											{
												sessionData = player.GetSessionData();
												if (sessionData != null && sessionData.IsConnect)
												{
													NeptuneEvo.Character.Friend.Repository.Init(player, characterData.Friends);
													NeptuneEvo.Character.Config.Repository.Init(player, characterData.ChatData);
													if (string.IsNullOrEmpty(characterData.ConfigData.AnimBind))
													{
														characterData.ConfigData.AnimBind = "[0,0,0,0,0,0,0,0]";
													}
													if (string.IsNullOrEmpty(characterData.ConfigData.MacroData))
													{
														characterData.ConfigData.MacroData = "";
													}
													NeptuneEvo.Character.BindConfig.Repository.Init(player, characterData.ConfigData);
													NeptuneEvo.Character.Cases.Repository.Init(player, characterData.CasesData);
													qMain.InitQuests(player, characterData.QuestsData, isSpawn: true);
												}
											}
										}, loadToken, "Load", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Character\\Load\\Repository.cs", 517).ConfigureAwait(continueOnCapturedContext: false);
										await Trigger.RunOnMainThreadAsync(() =>
										{
											taskPhase = "phone";
											if (TryResolveLoadPlayer(out player))
											{
												sessionData = player.GetSessionData();
												if (sessionData != null && sessionData.IsConnect)
												{
													NeptuneEvo.PedSystem.Pet.Repository.InitPlayerPet(player, pets);
													player.SetBattlePassData(battlePassData);
													int deliverUuid = characterData.UUID;
													if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
													{
														try
														{
															await NeptuneEvo.Chars.Repository.DeliverPendingSideEffectsForUuidAsync(deliverUuid).ConfigureAwait(continueOnCapturedContext: false);
														}
														catch (Exception arg2)
														{
															Log.Write($"Load({deliverUuid}) trade side_effects deliver Exception: {arg2}");
														}
													}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Load", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Character\\Load\\Repository.cs", 558) != TaskQueueAdmitResult.Accepted)
													{
														Log.Write("Repository admit rejected");
													}
													if (missionTask == null)
													{
														player.SetMissionTask(new MissionData());
													}
													else
													{
														player.SetMissionTask(missionTask);
													}
													NeptuneEvo.Players.Phone.Repository.Init(player, phoneData);
													ReportSys.SendPlayerThread(player);
													ReportSys.SendReportSettings(player);
												}
											}
										}, loadToken, "Load", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Character\\Load\\Repository.cs", 543).ConfigureAwait(continueOnCapturedContext: false);
										await Trigger.RunOnMainThreadAsync(() =>
										{
											taskPhase = "spawn";
											if (TryResolveLoadPlayer(out player))
											{
												sessionData = player.GetSessionData();
												if (sessionData != null && sessionData.IsConnect)
												{
													if (!NeptuneEvo.Character.Spawn.Repository.Spawn(player))
													{
														ClientEvents.client_spawn_abort(player, "spawn");
														Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось появиться. Попробуйте ещё раз.", 5000);
													}
													else
													{
														StarterPack.SyncClient(player);
														spawnOk = true;
													}
												}
											}
										}, loadToken, "Load", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Character\\Load\\Repository.cs", 585).ConfigureAwait(continueOnCapturedContext: false);
										if (!spawnOk)
										{
											goto end_IL_1d3a;
										}
										await Trigger.RunOnMainThreadAsync(() =>
										{
											if (TryResolveLoadPlayer(out player))
											{
												sessionData = player.GetSessionData();
												if (sessionData != null && sessionData.IsConnect)
												{
													if (customPlayerData != null)
													{
														taskPhase = "ClientEvent_Spawn";
														Main.ClientEvent_Spawn(player, spawnid);
													}
													else
													{
														taskPhase = "Creator";
														Log.Write($"Load({uuid}) no customization, forcing creator");
														Customization.SendToCreator(player);
													}
													loadCompleted = true;
												}
											}
										}, loadToken, "Load", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Character\\Load\\Repository.cs", 610).ConfigureAwait(continueOnCapturedContext: false);
										goto end_IL_0467;
										end_IL_1d3a:;
									}
									catch (Exception ex)
									{
										phase = taskPhase;
										loadError = ex;
										goto end_IL_0467;
									}
								}
								return;
							}
							AbortSelect(player, "Персонаж не найден. Выберите другого.");
							end_IL_0467:;
						}
						finally
						{
							if (db != null)
							{
								await db.DisposeAsync();
							}
						}
						goto end_IL_01a5;
						end_IL_0211:;
					}
					catch (Exception ex2)
					{
						loadError = ex2;
						goto end_IL_01a5;
					}
					return;
					end_IL_01a5:;
				}
				finally
				{
					if (!loadCompleted && boundSessionId > 0)
					{
						EconomyRamProjection.EndSession(uuid, boundSessionId, releasePersistenceReservation: false);
						try
						{
							using CancellationTokenSource compensationBudget = new CancellationTokenSource(TimeSpan.FromSeconds(5.0));
							await Trigger.RunOnMainThreadAsync(() =>
							{
								EconomyRamProjection.EndSession(uuid, boundSessionId);
								if (loadPlayer.SessionData == loadSession)
								{
									SessionData sessionData2 = loadSession;
									if (sessionData2 != null && sessionData2.SessionGeneration == spawnGeneration)
									{
										if (loadSession.EconomySessionId == boundSessionId)
										{
											loadSession.EconomySessionId = 0L;
										}
										if (loadPlayer.CharacterData == boundCharacter)
										{
											lock (Main.CharactersLock)
											{
												Main.Characters.Remove(loadPlayer);
											}
											if (Main.PlayerIdToEntity.TryGetValue(loadPlayerId, out ExtPlayer value) && (object)value == loadPlayer)
											{
												((ICollection<KeyValuePair<int, int>>)Main.PlayerUUIDToPlayerId).Remove(new KeyValuePair<int, int>(uuid, loadPlayerId));
											}
											loadPlayer.CharacterData = null;
											loadPlayer.SetUUID(0);
											if (loadPlayer.AccountData == null)
											{
												DurableDisconnectSave.ReleaseAccountSession(loadSession.DisconnectSaveSessionId);
												loadSession.DisconnectSaveSessionId = 0L;
												loadSession.DisconnectSaveAccountId = 0L;
											}
										}
									}
								}
							}, compensationBudget.Token, "Load", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Character\\Load\\Repository.cs", 656).ConfigureAwait(continueOnCapturedContext: false);
						}
						catch (Exception arg)
						{
							Log.Write($"Load({uuid}) Main compensation incomplete session={boundSessionId}; disconnect reservation retained: {arg}", nLog.Type.Error);
						}
					}
				}
				if (loadError != null && loadSession != null && !loadSession.LifecycleToken.IsCancellationRequested)
				{
					OnLoadFailed(loadPlayer, uuid, loadSession, spawnGeneration, phase, loadError, loadDetail);
				}
			}
		}
		bool TryResolveLoadPlayer(out ExtPlayer live)
		{
			live = null;
			if (!loadToken.IsCancellationRequested && Trigger.TryResolvePlayer(loadPlayerId, spawnGeneration, requireGeneration: true, out live) && (object)live == loadPlayer && live.SessionData == loadSession && live.AccountData == loadAccount)
			{
				return live.CharacterData == boundCharacter;
			}
			return false;
		}
	}

	private static async Task<PlayerCustomization?> LoadCustomization(ServerBD db, int uuid, CancellationToken cancellationToken)
	{
		try
		{
			Customizations customizations = await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(db.Customization.Where((Customizations c) => c.Uuid == uuid), cancellationToken);
			if (customizations == null)
			{
				return null;
			}
			PlayerCustomization loaded;
			try
			{
				loaded = new PlayerCustomization
				{
					Gender = Convert.ToInt32(customizations.Gender),
					Parents = (JsonConvert.DeserializeObject<ParentData>(customizations.Parents ?? "{}") ?? new ParentData(0, 0, 1f, 1f)),
					Features = (JsonConvert.DeserializeObject<float[]>(customizations.Features ?? "[]") ?? new float[20]),
					Appearance = (JsonConvert.DeserializeObject<AppearanceItem[]>(customizations.Appearance ?? "[]") ?? Array.Empty<AppearanceItem>()),
					Hair = (string.IsNullOrEmpty(customizations.Hair) ? new HairData(0, 0, 0) : (JsonConvert.DeserializeObject<HairData>(customizations.Hair) ?? new HairData(0, 0, 0))),
					EyeColor = Convert.ToInt32(customizations.Eyec),
					Tattoos = (JsonConvert.DeserializeObject<Dictionary<int, List<Tattoo>>>(customizations.Tattoos ?? "{}") ?? new Dictionary<int, List<Tattoo>>())
				};
			}
			catch (Exception arg)
			{
				Log.Write($"Load({uuid}) Custom deserialize Exception: {arg}");
				return null;
			}
			if (customizations.Iscreated == 0)
			{
				Log.Write($"Load({uuid}) Custom iscreated=0, repairing to 1");
				await db.Customization.Where((Customizations c) => c.Uuid == uuid).Set((Expression<Func<Customizations, sbyte>>)((Customizations c) => c.Iscreated), (sbyte)1).UpdateAsync(cancellationToken);
			}
			bool flag = Customization.StripUnknownTattoos(loaded.Tattoos);
			bool flag2 = Customization.StripUnknownBarber(loaded);
			if (flag | flag2)
			{
				IUpdatable<Customizations> source = db.Customization.Where((Customizations c) => c.Uuid == uuid).AsUpdatable();
				if (flag)
				{
					source = source.Set((Customizations c) => c.Tattoos, JsonConvert.SerializeObject(loaded.Tattoos));
				}
				if (flag2)
				{
					source = source.Set((Customizations c) => c.Hair, JsonConvert.SerializeObject(loaded.Hair)).Set((Customizations c) => c.Appearance, JsonConvert.SerializeObject(loaded.Appearance)).Set((Customizations c) => c.Eyec, loaded.EyeColor);
				}
				await source.UpdateAsync(cancellationToken);
			}
			return loaded;
		}
		catch (Exception ex)
		{
			Log.Write($"Load({uuid}) Custom Exception: {ex.ToString()}");
		}
		return null;
	}
}
