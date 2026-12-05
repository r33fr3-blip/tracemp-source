using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Database;
using GTANetworkAPI;
using LinqToDB;
using Localization;
using NeptuneEvo.Accounts;
using NeptuneEvo.Accounts.Models;
using NeptuneEvo.ArmorSkins;
using NeptuneEvo.BattlePass;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Cases;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Animations;
using NeptuneEvo.Chars.Animations.Classes;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.CustomEvents.Generated.Payloads;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Utils;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Events;

internal class MonthlyLoginReward : Script
{
	public class MonthlyLoginAwardData
	{
		[JsonIgnore]
		public int AutoId { get; set; }

		public int Day { get; set; }

		public bool Active { get; set; }

		public string? Title { get; set; }

		public string? Desc { get; set; }

		public string? Img { get; set; }

		[JsonIgnore]
		public int Type { get; set; }

		public int ItemId { get; set; }

		[JsonIgnore]
		public int Count { get; set; }

		public string? Data { get; set; }

		public string? DataMale { get; set; }

		public string? DataFemale { get; set; }
	}

	private static class Settings
	{
		public static readonly int CycleDays = 31;

		public static readonly bool AutoGrantOnLogin = false;

		public static readonly int ResetHour = 7;

		public static readonly bool Enabled = true;
	}

	private sealed class CalendarOptions
	{
		public int DailyTaskCount { get; set; } = 3;
	}

	private sealed class Actor
	{
		public int PlayerId;

		public int Generation;

		public int Uuid;

		public int AccountId;

		public int BankId;

		public DateTime Today;

		public string Month = "";

		public string SelectedMonth = "";

		public List<MonthlyLoginAwardData> Awards = new List<MonthlyLoginAwardData>();
	}

	private static readonly nLog Log = new nLog("Events.MonthlyLoginReward");

	public const int TypeItem = 0;

	public const int TypeMoney = 2;

	public const int TypeTraceCoins = 3;

	public const int TypeCase = 4;

	public const int TypeAnimation = 5;

	public const int TypeCarCoupon = 6;

	public const int TypeVehicle = 7;

	public const int TypeArmorSkin = 8;

	public const int TypeGenderClothes = 9;

	private static int DailyTaskCount = 3;

	private static readonly ConcurrentDictionary<int, string> SelectedMonths = new ConcurrentDictionary<int, string>();

	private static readonly List<MonthlyLoginAwardData> AwardsData = new List<MonthlyLoginAwardData>();

	private static readonly string[] RegularCaseAlternateNames = new string[3] { "Стандартный кейс", "Стандартный", "Обычный" };

	private static readonly string[] CarCaseAlternateNames = new string[2] { "Премиум Автомобильный кейс", "Автомобильный премиум кейс" };

	private static readonly string[] ArmorCaseAlternateNames = new string[2] { "Бронежилетный кейс", "Бронежилетный" };

	private const string CdnCloud = "https://cdn.trace-rp.com/cloud/";

	private static readonly ConcurrentDictionary<int, MonthlyLoginCalendarStore.State> UiStates = new ConcurrentDictionary<int, MonthlyLoginCalendarStore.State>();

	[ServerEvent(Event.ResourceStart)]
	public void Event_ResourceStart()
	{
		if (ServerBootCoordinator.DeferResourceStart("NeptuneEvo.Events.MonthlyLoginReward.Event_ResourceStart", () =>
		{
			Event_ResourceStart();
		}))
		{
			return;
		}
		try
		{
			LoadConfig();
		}
		catch (Exception arg)
		{
			Log.Write($"Event_ResourceStart Exception: {arg}");
		}
	}

	[Command("refreshmonthlylogin")]
	public void CMD_RefreshMonthlyLogin(ExtPlayer player)
	{
		try
		{
			if (player.IsCharacterData() && CommandsAccess.CanUseCmd(player, "refreshmonthlylogin"))
			{
				LoadConfig();
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Список наград календаря обновлён.", 3000);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"CMD_RefreshMonthlyLogin Exception: {arg}");
		}
	}

	public static void LoadConfig()
	{
		try
		{
			DailyTaskCount = Math.Clamp(Redage.SDK.Settings.ReadAsync("monthlyCalendar", new CalendarOptions()).DailyTaskCount, 1, 8);
			using ConfigBD configBD = ServerDb.OpenConfig();
			List<Monthlyloginawards> list = (from a in configBD.Monthlyloginaward
				where a.Active
				orderby a.Day
				select a).ToList();
			AwardsData.Clear();
			foreach (Monthlyloginawards item in list)
			{
				MonthlyLoginAwardData monthlyLoginAwardData = new MonthlyLoginAwardData
				{
					AutoId = item.AutoId,
					Day = item.Day,
					Active = item.Active,
					Title = item.Desc,
					Desc = item.Desc,
					Img = item.PngUrl,
					Type = item.Type,
					ItemId = item.ItemId,
					Count = item.Count,
					Data = (item.Data ?? string.Empty),
					DataMale = (item.DataMale ?? string.Empty),
					DataFemale = (item.DataFemale ?? string.Empty)
				};
				monthlyLoginAwardData.Img = ResolveAwardImage(monthlyLoginAwardData);
				AwardsData.Add(monthlyLoginAwardData);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"LoadConfig Exception: {arg}");
		}
	}

	public static bool IsFeatureEnabled()
	{
		if (!Settings.Enabled)
		{
			return false;
		}
		return FunctionsAccess.IsWorking("monthlyloginreward");
	}

	public static DateTime GetStreakToday()
	{
		DateTime nowMsk = ServerTime.NowMsk;
		if (Settings.ResetHour <= 0)
		{
			return nowMsk.Date;
		}
		return nowMsk.AddHours(-Settings.ResetHour).Date;
	}

	public static int GetSecondsUntilNextDay()
	{
		DateTime nowMsk = ServerTime.NowMsk;
		DateTime dateTime = ((Settings.ResetHour <= 0) ? nowMsk.Date.AddDays(1.0) : nowMsk.Date.AddHours(Settings.ResetHour));
		if (Settings.ResetHour > 0 && nowMsk >= dateTime)
		{
			dateTime = dateTime.AddDays(1.0);
		}
		int val = (int)(dateTime - nowMsk).TotalSeconds;
		return Math.Max(0, val);
	}

	public static void ProcessLogin(ExtPlayer player)
	{
		StartRequest(player, "recover", 0, null, showUi: false);
	}

	[CustomEvent("server.rl.month.load")]
	public static void OnRewardsList(ExtPlayer player)
	{
		StartRequest(player, "load");
	}

	[CustomEvent("server.rl.month.claim")]
	public static void OnClaim(ExtPlayer player)
	{
		StartRequest(player, "take", GetStreakToday().Day, MonthlyLoginCalendarStore.MonthOf(GetStreakToday()));
	}

	[CustomEvent("server.rl.month.select")]
	public static void OnSelect(ExtPlayer player, string month)
	{
		StartRequest(player, "select", 0, month);
	}

	[CustomEvent("server.rl.month.dailyTake")]
	public static void OnDailyTake(ExtPlayer player, int id, string date)
	{
		StartRequest(player, "daily", id, null, showUi: true, date);
	}

	[CustomEvent("server.rl.month.buy")]
	public static void OnBuy(ExtPlayer player, int day, string month)
	{
		StartRequest(player, "buy", day, month);
	}

	[CustomEvent("server.rl.month.take")]
	public static void OnTake(ExtPlayer player, int day, string month)
	{
		StartRequest(player, "take", day, month);
	}

	private static Actor? Capture(ExtPlayer player)
	{
		if (player == null || !player.Exists)
		{
			return null;
		}
		CharacterData characterData = player.GetCharacterData();
		AccountData accountData = player.GetAccountData();
		SessionData sessionData = player.GetSessionData();
		if (characterData == null || characterData.UUID <= 0 || accountData == null || accountData.AccountId <= 0 || accountData.AccountId > int.MaxValue || sessionData == null || !sessionData.LoggedIn)
		{
			return null;
		}
		DateTime streakToday = GetStreakToday();
		string value;
		return new Actor
		{
			PlayerId = player.Value,
			Generation = sessionData.SessionGeneration,
			Uuid = characterData.UUID,
			AccountId = (int)accountData.AccountId,
			BankId = characterData.Bank,
			Today = streakToday,
			Month = MonthlyLoginCalendarStore.MonthOf(streakToday),
			SelectedMonth = ((SelectedMonths.TryGetValue(characterData.UUID, out value) && MonthlyLoginCalendarRules.CanView(value, streakToday)) ? value : MonthlyLoginCalendarStore.MonthOf(streakToday)),
			Awards = AwardsData.ToList()
		};
	}

	private static bool TryLive(Actor actor, out ExtPlayer player)
	{
		if (Trigger.TryGetPlayerGeneration(actor.PlayerId, actor.Generation, out player) && player.GetUUID() == actor.Uuid)
		{
			return player.GetAccountData()?.AccountId == actor.AccountId;
		}
		return false;
	}

	private static MonthlyLoginCalendarStore.Reward? PrepareReward(Actor actor, int day, bool prepareData = true)
	{
		MonthlyLoginAwardData monthlyLoginAwardData = actor.Awards.FirstOrDefault((MonthlyLoginAwardData a) => a.Day == day && a.Active);
		if (monthlyLoginAwardData == null || monthlyLoginAwardData.Count <= 0)
		{
			return null;
		}
		MonthlyLoginCalendarStore.Reward reward = new MonthlyLoginCalendarStore.Reward
		{
			Type = monthlyLoginAwardData.Type,
			ItemId = monthlyLoginAwardData.ItemId,
			Count = monthlyLoginAwardData.Count,
			Data = (monthlyLoginAwardData.Data ?? ""),
			Label = (monthlyLoginAwardData.Desc ?? $"День {day}"),
			Image = (monthlyLoginAwardData.Img ?? ""),
			AccountId = actor.AccountId,
			BankId = actor.BankId
		};
		if (reward.Type == 0)
		{
			ItemId itemId = (ItemId)reward.ItemId;
			if (!NeptuneEvo.Chars.Repository.ItemsInfo.ContainsKey(itemId) || !NeptuneEvo.Chars.Repository.CanAddItemId(itemId))
			{
				return null;
			}
			if (prepareData && CustomDamage.WeaponsHP.TryGetValue(itemId, out var value))
			{
				reward.Data = $"{DeterministicSerial($"monthly:calendar:{actor.Uuid}:{actor.Month}:day{day}")}_{value}";
			}
			else if (prepareData && BodyArmorCatalog.IsBodyArmor(itemId))
			{
				int num = (int.TryParse(reward.Data, out var result) ? result : 100);
				(ItemId Id, int MaxHp) tuple = BodyArmorCatalog.ResolveWarehouseArmor(itemId, num);
				ItemId item = tuple.Id;
				int item2 = tuple.MaxHp;
				reward.ItemId = (int)item;
				reward.Data = BodyArmorSerial.DonatePack(Math.Clamp(num, 1, item2), item2);
			}
		}
		else if (reward.Type == 4)
		{
			int? caseId = ((monthlyLoginAwardData.ItemId > 0) ? new int?(monthlyLoginAwardData.ItemId) : ResolveCaseId(monthlyLoginAwardData.Data));
			if (caseId.HasValue)
			{
				List<RouletteCaseData> rouletteCasesData = NeptuneEvo.Chars.Repository.RouletteCasesData;
				if (rouletteCasesData != null && rouletteCasesData.Any((RouletteCaseData c) => c != null && c.CaseId == caseId.Value))
				{
					reward.ItemId = caseId.Value;
					goto IL_0228;
				}
			}
			return null;
		}
		goto IL_0228;
		IL_0228:
		if (!MonthlyLoginCalendarStore.ValidReward(reward))
		{
			return null;
		}
		return reward;
	}

	public static void RecordActivity(ExtPlayer player, int id)
	{
		if (player == null || !IsFeatureEnabled() || (!MonthlyLoginCalendarRules.IsActivity(id) && id != 151))
		{
			return;
		}
		SessionData sessionData = player.GetSessionData();
		CharacterData characterData = player.GetCharacterData();
		AccountData accountData = player.GetAccountData();
		if (sessionData == null || !sessionData.LoggedIn || characterData == null || characterData.UUID <= 0 || accountData == null || accountData.AccountId <= 0 || accountData.AccountId > int.MaxValue)
		{
			return;
		}
		DateTime date = GetStreakToday();
		Actor actor = new Actor
		{
			PlayerId = sessionData.Value,
			Generation = sessionData.SessionGeneration,
			Uuid = characterData.UUID,
			AccountId = (int)accountData.AccountId,
			BankId = characterData.Bank,
			Today = date,
			Month = MonthlyLoginCalendarStore.MonthOf(date)
		};
		if (UiStates.TryGetValue(actor.Uuid, out MonthlyLoginCalendarStore.State value) && value.Today == date)
		{
			ClientrewardslistMonthInitA0Requirement clientrewardslistMonthInitA0Requirement = value.Daily.FirstOrDefault((ClientrewardslistMonthInitA0Requirement t) => t.id == id);
			if (clientrewardslistMonthInitA0Requirement == null || clientrewardslistMonthInitA0Requirement.completed || clientrewardslistMonthInitA0Requirement.current >= clientrewardslistMonthInitA0Requirement.target)
			{
				return;
			}
		}
		string operationKey = $"monthly:activity:{actor.Uuid}:{Guid.NewGuid():N}";
		DurableWorkOptions options = new DurableWorkOptions
		{
			OwnerUuid = actor.Uuid,
			MaxAttempts = int.MaxValue
		};
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			try
			{
				await Record(ct).ConfigureAwait(continueOnCapturedContext: false);
			}
			catch (Exception arg)
			{
				Log.Write($"Calendar activity uuid={actor.Uuid} task={id}: {arg}", nLog.Type.Warn);
				EconomyGrants.ScheduleCharacterCredit(operationKey, Record, options);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "RecordActivity", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\MonthlyLoginReward.cs", 313) != TaskQueueAdmitResult.Accepted)
		{
			EconomyGrants.ScheduleCharacterCredit(operationKey, Record, options);
		}
		async Task<bool> Record(CancellationToken ct)
		{
			using (SqlExecutionScope.Enter(ct))
			{
				if (await MonthlyLoginCalendarStore.RecordActivityAsync(actor.Uuid, date, id, operationKey, DailyTaskCount).ConfigureAwait(continueOnCapturedContext: false))
				{
					await RefreshUiAsync(actor, showUi: true).ConfigureAwait(continueOnCapturedContext: false);
				}
				return true;
			}
		}
	}

	private static void StartRequest(ExtPlayer player, string action, int day = 0, string? month = null, bool showUi = true, string? date = null)
	{
		Actor actor = Capture(player);
		if (actor == null)
		{
			if (showUi && player != null && player.Exists)
			{
				ClientEvents.client_rewardslist_month_init(player, EventJson.Of(BuildUiPayload(new Actor(), null)));
			}
			return;
		}
		if (action == "load")
		{
			actor.SelectedMonth = actor.Month;
		}
		else if (month != null && MonthlyLoginCalendarRules.CanView(month, actor.Today))
		{
			actor.SelectedMonth = month;
		}
		else if (action == "select")
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Этот месяц недоступен в истории календаря.", 3000);
			SendCachedUi(actor);
			return;
		}
		SelectedMonths[actor.Uuid] = actor.SelectedMonth;
		if (action != "recover" && !IsFeatureEnabled())
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.FunctionOffByAdmins), 3000);
			SendCachedUi(actor);
			return;
		}
		string selectedMonth = month ?? actor.Month;
		MonthlyLoginCalendarStore.Reward todayReward = PrepareReward(actor, actor.Today.Day);
		MonthlyLoginCalendarStore.Reward reward = PrepareReward(actor, day);
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			using CancellationTokenSource budget = SqlExecutionScope.CreateBudget(ct);
			using (SqlExecutionScope.Enter(budget.Token))
			{
				try
				{
					try
					{
						if (!(await Trigger.RunOnMainThreadAsync(() => TryLive(actor, out ExtPlayer _), "StartRequest", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\MonthlyLoginReward.cs", 359).ConfigureAwait(continueOnCapturedContext: false)))
						{
							goto end_IL_00a9;
						}
						foreach (MonthlyLoginCalendarStore.Claim item in await MonthlyLoginCalendarStore.PendingAsync(actor.Uuid).ConfigureAwait(continueOnCapturedContext: false))
						{
							await GrantOrRetryAsync(actor, item, showUi).ConfigureAwait(continueOnCapturedContext: false);
						}
						if (action == "buy")
						{
							string text = await MonthlyLoginCalendarStore.BuyAsync(actor.Uuid, actor.AccountId, selectedMonth, day, reward, todayReward, DailyTaskCount, actor.Today).ConfigureAwait(continueOnCapturedContext: false);
							if (text == null)
							{
								await Trigger.RunOnMainThreadAsync(() =>
								{
									if (TryLive(actor, out ExtPlayer player2))
									{
										Notify.Send(player2, NotifyType.Success, NotifyPosition.BottomCenter, "День разблокирован. Награду можно забрать после выполнения условий её открытия.", 5000);
									}
								}, "StartRequest", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\MonthlyLoginReward.cs", 366).ConfigureAwait(continueOnCapturedContext: false);
							}
							else
							{
								await SendErrorAsync(actor, text).ConfigureAwait(continueOnCapturedContext: false);
							}
						}
						else if (action == "take")
						{
							(MonthlyLoginCalendarStore.Claim? Claim, string? Error) result = await MonthlyLoginCalendarStore.PrepareClaimAsync(actor.Uuid, selectedMonth, day, todayReward, DailyTaskCount, actor.Today).ConfigureAwait(continueOnCapturedContext: false);
							if (result.Error != null)
							{
								await SendErrorAsync(actor, result.Error).ConfigureAwait(continueOnCapturedContext: false);
							}
							if (result.Claim != null)
							{
								await GrantOrRetryAsync(actor, result.Claim, showUi).ConfigureAwait(continueOnCapturedContext: false);
							}
						}
						else if (action == "daily")
						{
							string text2 = await MonthlyLoginCalendarStore.CompleteDailyAsync(actor.Uuid, date ?? "", day, todayReward, DailyTaskCount, actor.Today).ConfigureAwait(continueOnCapturedContext: false);
							if (text2 != null)
							{
								await SendErrorAsync(actor, text2).ConfigureAwait(continueOnCapturedContext: false);
							}
						}
						goto end_IL_006f;
						end_IL_00a9:;
					}
					catch (Exception arg)
					{
						Log.Write($"Calendar {action} uuid={actor.Uuid}: {arg}");
						await SendErrorAsync(actor, "Календарь временно недоступен. Повторите попытку.").ConfigureAwait(continueOnCapturedContext: false);
						goto end_IL_006f;
					}
					return;
					end_IL_006f:;
				}
				finally
				{
					await RefreshUiAsync(actor, showUi).ConfigureAwait(continueOnCapturedContext: false);
				}
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "StartRequest", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\MonthlyLoginReward.cs", 353) != TaskQueueAdmitResult.Accepted)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен. Повторите попытку.", 3000);
			SendCachedUi(actor);
		}
	}

	private static async Task GrantOrRetryAsync(Actor actor, MonthlyLoginCalendarStore.Claim claim, bool showUi)
	{
		if (await ApplyClaimAsync(actor, claim).ConfigureAwait(continueOnCapturedContext: false))
		{
			return;
		}
		DurableWorkOptions options = new DurableWorkOptions
		{
			OwnerUuid = actor.Uuid,
			MaxAttempts = int.MaxValue
		};
		EconomyGrants.ScheduleCharacterCredit(claim.Key, async (CancellationToken ct) =>
		{
			using (SqlExecutionScope.Enter(ct))
			{
				using CancellationTokenSource budget = SqlExecutionScope.CreateBudget(ct);
				using (SqlExecutionScope.Enter(budget.Token))
				{
					bool ok = await ApplyClaimAsync(actor, claim).ConfigureAwait(continueOnCapturedContext: false);
					await RefreshUiAsync(actor, showUi).ConfigureAwait(continueOnCapturedContext: false);
					return ok;
				}
			}
		}, options);
		await SendErrorAsync(actor, "Награда обрабатывается. Она сохранена и будет выдана автоматически.").ConfigureAwait(continueOnCapturedContext: false);
	}

	private static async Task<bool> ApplyClaimAsync(Actor actor, MonthlyLoginCalendarStore.Claim claim)
	{
		try
		{
			MonthlyLoginCalendarStore.Reward reward = claim.Reward;
			if (!MonthlyLoginCalendarStore.ValidReward(reward))
			{
				return false;
			}
			switch (reward.Type)
			{
			case 0:
				if (!(await InventoryDomainService.GrantWarehouseAsync(claim.Key + ":item", "monthly_calendar", claim.Uuid, new InventoryDomainService.WarehouseGrantLine[1]
				{
					new InventoryDomainService.WarehouseGrantLine
					{
						ItemId = (ItemId)reward.ItemId,
						Count = reward.Count,
						Data = reward.Data
					}
				}).ConfigureAwait(continueOnCapturedContext: false)).Ok)
				{
					return false;
				}
				break;
			case 2:
				if (!(await EconomyGrants.CreditBankAsync(claim.Key + ":bank", "monthly", "calendar_bank", reward.BankId, reward.Count, "monthly_calendar").ConfigureAwait(continueOnCapturedContext: false)))
				{
					return false;
				}
				break;
			case 3:
				if (!(await EconomyTraceCoins.TryApplyByAccountIdAsync(claim.Key + ":tc", "monthly", "calendar_tc", reward.AccountId, reward.Count).ConfigureAwait(continueOnCapturedContext: false)))
				{
					return false;
				}
				break;
			case 4:
				if (!(await NeptuneEvo.Character.Cases.Repository.AddByUuidIdempotentAsync(claim.Key + ":case", claim.Uuid, (byte)reward.ItemId, (byte)reward.Count, "monthly", "calendar_case").ConfigureAwait(continueOnCapturedContext: false)).Item1)
				{
					return false;
				}
				await NeptuneEvo.Character.Cases.Repository.RunExclusiveAsync(claim.Uuid, async () =>
				{
					Actor current = await Trigger.RunOnMainThreadAsync(() =>
					{
						ExtPlayer playerByUUID = Main.GetPlayerByUUID(claim.Uuid);
						return (!(playerByUUID == null)) ? Capture(playerByUUID) : null;
					}, "ApplyClaimAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\MonthlyLoginReward.cs", 444).ConfigureAwait(continueOnCapturedContext: false);
					if (current == null || current.AccountId != reward.AccountId)
					{
						return true;
					}
					bool result;
					await using (ServerBD db = ServerDb.OpenMain())
					{
						Dictionary<byte, byte> collection = JsonConvert.DeserializeObject<Dictionary<byte, byte>>((await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(from c in db.Cases
							where c.Uuid == claim.Uuid
							select c.CasesColumn, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false)) ?? "") ?? throw new InvalidOperationException("Monthly calendar cases missing");
						await Trigger.RunOnMainThreadAsync(() =>
						{
							if (TryLive(current, out ExtPlayer player))
							{
								player.GetCharacterData().CasesData.Cases = collection;
								NeptuneEvo.Character.Cases.Repository.Init(player, player.GetCharacterData().CasesData);
							}
						}, "ApplyClaimAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\MonthlyLoginReward.cs", 455).ConfigureAwait(continueOnCapturedContext: false);
						result = true;
					}
					return result;
				}, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
				break;
			}
			if (await MonthlyLoginCalendarStore.CompleteAsync(claim).ConfigureAwait(continueOnCapturedContext: false))
			{
				await Trigger.RunOnMainThreadAsync(() =>
				{
					if (TryLive(actor, out ExtPlayer player))
					{
						NeptuneEvo.BattlePass.Repository.UpdateReward(player, 211);
						Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MonthlyLoginDayReward, claim.Day, reward.Label), 5000);
					}
				}, "ApplyClaimAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\MonthlyLoginReward.cs", 466).ConfigureAwait(continueOnCapturedContext: false);
			}
			return true;
		}
		catch (Exception arg)
		{
			Log.Write($"Calendar claim key={claim.Key}: {arg}");
			return false;
		}
	}

	private static Task SendErrorAsync(Actor actor, string message)
	{
		return Trigger.RunOnMainThreadAsync(() =>
		{
			if (TryLive(actor, out ExtPlayer player))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, message, 5000);
			}
		}, "SendErrorAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\MonthlyLoginReward.cs", 482);
	}

	private static async Task RefreshUiAsync(Actor actor, bool showUi)
	{
		Actor fresh = await Trigger.RunOnMainThreadAsync(() => (!TryLive(actor, out ExtPlayer player)) ? null : Capture(player), "RefreshUiAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\MonthlyLoginReward.cs", 490).ConfigureAwait(continueOnCapturedContext: false);
		if (fresh == null)
		{
			return;
		}
		MonthlyLoginCalendarStore.State state = null;
		try
		{
			state = await MonthlyLoginCalendarStore.ReadAsync(fresh.Uuid, fresh.Today, fresh.SelectedMonth, IsFeatureEnabled() ? PrepareReward(fresh, fresh.Today.Day) : null, DailyTaskCount).ConfigureAwait(continueOnCapturedContext: false);
			if (SelectedMonths.TryGetValue(fresh.Uuid, out string value) && value != fresh.SelectedMonth)
			{
				return;
			}
			state = UiStates.AddOrUpdate(fresh.Uuid, state, (int _, MonthlyLoginCalendarStore.State current) => (current.Revision <= state.Revision) ? state : current);
		}
		catch (Exception arg)
		{
			Log.Write($"Calendar refresh uuid={actor.Uuid}: {arg}");
			UiStates.TryGetValue(actor.Uuid, out state);
		}
		await Trigger.RunOnMainThreadAsync(() =>
		{
			if (TryLive(actor, out ExtPlayer player) && (!SelectedMonths.TryGetValue(fresh.Uuid, out string value2) || !(value2 != fresh.SelectedMonth)))
			{
				AccountCurrencyEngine.SyncOnlineFromDb(player, AccountCurrency.TraceCoins);
				if (showUi)
				{
					ClientEvents.client_rewardslist_month_init(player, EventJson.Of(BuildUiPayload(fresh, state)));
				}
			}
		}, "RefreshUiAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\MonthlyLoginReward.cs", 505).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static void SendCachedUi(Actor actor)
	{
		if (TryLive(actor, out ExtPlayer player))
		{
			UiStates.TryGetValue(actor.Uuid, out MonthlyLoginCalendarStore.State value);
			ClientEvents.client_rewardslist_month_init(player, EventJson.Of(BuildUiPayload(actor, value)));
		}
	}

	private static object BuildUiPayload(Actor actor, MonthlyLoginCalendarStore.State? state)
	{
		DateTime streakToday = GetStreakToday();
		string text = MonthlyLoginCalendarStore.MonthOf(streakToday);
		string text2 = (MonthlyLoginCalendarRules.CanView(actor.SelectedMonth, streakToday) ? actor.SelectedMonth : text);
		if (state?.Month != text2 || state.Today != streakToday)
		{
			state = null;
		}
		MonthlyLoginCalendarRules.TryMonth(text2, out var date);
		int num = Math.Min(Settings.CycleDays, DateTime.DaysInMonth(date.Year, date.Month));
		ClientrewardslistMonthInitA0Requirement[] array = state?.Daily.ToArray() ?? Array.Empty<ClientrewardslistMonthInitA0Requirement>();
		List<ClientrewardslistMonthInitA0AwardItem> list = new List<ClientrewardslistMonthInitA0AwardItem>();
		int day;
		for (day = 1; day <= num; day++)
		{
			DateTime dateTime = date.AddDays(day - 1);
			MonthlyLoginAwardData monthlyLoginAwardData = actor.Awards.FirstOrDefault((MonthlyLoginAwardData a) => a.Day == day && a.Active);
			MonthlyLoginCalendarStore.Reward value = null;
			state?.Rewards.TryGetValue(day, out value);
			bool flag = state != null && MonthlyLoginCalendarStore.Has(state.Claimed, day);
			bool flag2 = state != null && MonthlyLoginCalendarStore.Has(state.Bought, day);
			bool flag3 = state != null && MonthlyLoginCalendarStore.Has(state.Unlocked, day);
			bool flag4 = state?.Pending.Contains(day) ?? false;
			bool num2 = state != null && IsFeatureEnabled();
			bool flag5 = ((value != null) ? MonthlyLoginCalendarStore.ValidReward(value) : (monthlyLoginAwardData != null && PrepareReward(actor, day, prepareData: false) != null));
			bool flag6 = (((num2 & flag5) && !flag && !flag4) & flag3) && dateTime <= streakToday;
			bool flag7 = (num2 & flag5) && text2 == text && dateTime < streakToday && value == null && !flag && !flag2 && !flag4;
			MonthlyLoginCalendarRules.Gate gate = MonthlyLoginCalendarRules.Evaluate(dateTime, (DateTime date3) => state?.Opened(date3) ?? false);
			bool flag8 = dateTime == streakToday;
			double num3 = ((array.Length == 0) ? 0.0 : ((double)array.Count((ClientrewardslistMonthInitA0Requirement t) => t.completed) * 100.0 / (double)array.Length));
			string text3 = ((!string.IsNullOrEmpty(value?.Color)) ? value.Color : MonthlyLoginCalendarRules.Color(dateTime));
			int num4 = (flag ? 1 : (flag4 ? 4 : (flag6 ? 2 : (flag7 ? 3 : ((text3 != "gray") ? 6 : ((!(dateTime > streakToday)) ? (flag8 ? 5 : 3) : 0))))));
			list.Add(new ClientrewardslistMonthInitA0AwardItem
			{
				day = day,
				desc = (value?.Label ?? monthlyLoginAwardData?.Desc ?? ""),
				type = (value?.Type ?? monthlyLoginAwardData?.Type ?? 0),
				itemId = (value?.ItemId ?? monthlyLoginAwardData?.ItemId ?? 0),
				data = (value?.Data ?? monthlyLoginAwardData?.Data ?? ""),
				image = (value?.Image ?? monthlyLoginAwardData?.Img ?? ""),
				status = num4,
				dataMale = (monthlyLoginAwardData?.DataMale ?? ""),
				dataFemale = (monthlyLoginAwardData?.DataFemale ?? ""),
				hasBuy = flag7,
				canClaim = flag6,
				count = (value?.Count ?? monthlyLoginAwardData?.Count ?? 0),
				color = text3,
				condition = (flag ? "Награда получена" : (flag3 ? "Награда доступна" : ((!gate.Met) ? gate.Condition : (flag8 ? "Выполните и завершите ежедневные задания" : ((dateTime > streakToday) ? "Награда откроется в этот день" : "Пропущенный день"))))),
				progressPercent = ((flag | flag3) ? 100.0 : ((!gate.Met) ? gate.ProgressPercent : (flag8 ? num3 : 0.0))),
				requirements = ((flag8 && text3 == "gray" && !flag) ? array : Array.Empty<ClientrewardslistMonthInitA0Requirement>())
			});
		}
		List<ClientrewardslistMonthInitA0Month> list2 = new List<ClientrewardslistMonthInitA0Month>();
		DateTime dateTime2 = new DateTime(streakToday.Year, streakToday.Month, 1);
		for (int num5 = 11; num5 >= 0; num5--)
		{
			DateTime date2 = dateTime2.AddMonths(-num5);
			string text4 = MonthlyLoginCalendarStore.MonthOf(date2);
			MonthlyLoginCalendarStore.State historical = null;
			state?.History.TryGetValue(text4, out historical);
			int num6 = DateTime.DaysInMonth(date2.Year, date2.Month);
			int received = Enumerable.Range(1, num6).Count((int d) => historical != null && MonthlyLoginCalendarStore.Has(historical.Claimed, d));
			int num7 = Enumerable.Range(1, num6).Count((int d) => historical != null && MonthlyLoginCalendarStore.Has(historical.Unlocked | historical.Claimed, d));
			list2.Add(new ClientrewardslistMonthInitA0Month
			{
				month = text4,
				received = received,
				unlocked = num7,
				total = num6,
				progressPercent = (double)num7 * 100.0 / (double)num6
			});
		}
		MonthlyLoginCalendarStore.State value2;
		return new ClientrewardslistMonthInitA0Payload
		{
			currentDay = streakToday.Day,
			cycleDays = num,
			receivedToday = (state != null && state.History.TryGetValue(text, out value2) && MonthlyLoginCalendarStore.Has(value2.Claimed, streakToday.Day)),
			secondsToReset = GetSecondsUntilNextDay(),
			autoGrant = false,
			month = text2,
			currentMonth = text,
			serverToday = MonthlyLoginCalendarRules.DateOf(streakToday),
			ready = (state != null),
			revision = (state?.Revision ?? 0),
			buyPrice = 3000,
			months = list2.ToArray(),
			requirements = array,
			awards = list.ToArray()
		};
	}

	private static int DeterministicSerial(string seed)
	{
		int num = 23;
		foreach (char c in seed)
		{
			num = num * 31 + c;
		}
		return Math.Abs(num % 900000) + 100000;
	}

	private static int? ResolveCaseId(string? name)
	{
		if (string.IsNullOrWhiteSpace(name) || NeptuneEvo.Chars.Repository.RouletteCasesData == null)
		{
			return null;
		}
		List<string> list = new List<string> { name };
		if (string.Equals(name, "Обычный кейс", StringComparison.OrdinalIgnoreCase))
		{
			list.AddRange(RegularCaseAlternateNames);
		}
		else if (string.Equals(name, "Автомобильный кейс", StringComparison.OrdinalIgnoreCase))
		{
			list.AddRange(CarCaseAlternateNames);
		}
		else if (name.Contains("Бронежилет", StringComparison.OrdinalIgnoreCase))
		{
			list.AddRange(ArmorCaseAlternateNames);
		}
		foreach (string n in list)
		{
			RouletteCaseData rouletteCaseData = NeptuneEvo.Chars.Repository.RouletteCasesData.FirstOrDefault((RouletteCaseData c) => c != null && string.Equals(c.Name, n, StringComparison.OrdinalIgnoreCase));
			if (rouletteCaseData != null)
			{
				return rouletteCaseData.CaseId;
			}
		}
		return null;
	}

	private static string ResolveAwardImage(MonthlyLoginAwardData award)
	{
		if (!string.IsNullOrWhiteSpace(award.Img) && (award.Img.StartsWith("http", StringComparison.OrdinalIgnoreCase) || award.Img.Contains(".png") || award.Img.Contains(".webp")))
		{
			if (award.Type != 4)
			{
				return award.Img;
			}
			return RouletteCatalog.ResolveImage(award.Img, RouletteRewardType.Case);
		}
		switch (award.Type)
		{
		case 0:
			if (award.ItemId > 0)
			{
				return "https://cdn.trace-rp.com/cloud/inventoryItems/items/" + award.ItemId + ".png";
			}
			break;
		case 2:
			return "https://cdn.trace-rp.com/cloud/img/roulette/items_0.png";
		case 3:
			return "https://cdn.trace-rp.com/cloud/img/roulette/items_5.png";
		case 4:
			return ResolveCaseImage(award);
		case 5:
			return ResolveAnimationImage(award.Data);
		case 8:
			return ArmorSkinCase.PreviewUrl(Math.Max(0, award.ItemId - 1));
		case 9:
			return ResolveGenderClothesImage(award);
		case 6:
		case 7:
			if (!string.IsNullOrWhiteSpace(award.Data))
			{
				return "https://cdn.trace-rp.com/cloud/inventoryItems/vehicle/" + award.Data.Trim().ToLowerInvariant() + ".png";
			}
			break;
		}
		return award.Img ?? string.Empty;
	}

	private static string ResolveCaseImage(MonthlyLoginAwardData award)
	{
		int? caseId = ((award.ItemId > 0) ? new int?(award.ItemId) : ResolveCaseId(award.Data));
		if (caseId.HasValue && NeptuneEvo.Chars.Repository.RouletteCasesData != null)
		{
			RouletteCaseData rouletteCaseData = NeptuneEvo.Chars.Repository.RouletteCasesData.FirstOrDefault((RouletteCaseData x) => x != null && x.CaseId == caseId.Value);
			if (rouletteCaseData != null && !string.IsNullOrEmpty(rouletteCaseData.Image))
			{
				return RouletteCatalog.ResolveImage(rouletteCaseData.Image, RouletteRewardType.Case);
			}
		}
		return RouletteCatalog.ResolveImage("0", RouletteRewardType.Case);
	}

	private static string ResolveAnimationImage(string? animationKey)
	{
		if (string.IsNullOrWhiteSpace(animationKey))
		{
			return string.Empty;
		}
		if (AnimationsManager.GetAnimationData(animationKey, out AnimationData animationData) && animationData != null)
		{
			string text = AnimationsManager.ResolveAnimationPictureUrl(animationKey, animationData);
			if (!string.IsNullOrEmpty(text))
			{
				return text;
			}
		}
		return string.Empty;
	}

	private static string ResolveGenderClothesImage(MonthlyLoginAwardData award)
	{
		string text = ((!string.IsNullOrWhiteSpace(award.DataMale)) ? award.DataMale : award.DataFemale);
		if (string.IsNullOrWhiteSpace(text))
		{
			return string.Empty;
		}
		string text2 = ((award.ItemId == -5) ? "bags" : "accessories");
		return "https://cdn.trace-rp.com/cloud/inventoryItems/clothes/male/" + text2 + "/" + text + ".png";
	}

	private static ExtPlayer? ResolveAdminTarget(ExtPlayer admin, int id = -1)
	{
		if (id < 0)
		{
			return admin;
		}
		return Main.GetPlayerByID(id);
	}

	[Command("mlr_status")]
	public void CMD_MlrStatus(ExtPlayer player, int id = -1)
	{
		if (!player.IsCharacterData() || !CommandsAccess.CanUseCmd(player, "mlr_status"))
		{
			return;
		}
		ExtPlayer extPlayer = ResolveAdminTarget(player, id);
		Actor actor = ((extPlayer == null) ? null : Capture(extPlayer));
		if (actor == null)
		{
			return;
		}
		int adminId = player.Value;
		int adminGeneration = player.GetSessionData()?.SessionGeneration ?? 0;
		Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 1;
			try
			{
				MonthlyLoginCalendarStore.State state = await MonthlyLoginCalendarStore.ReadAsync(actor.Uuid, GetStreakToday()).ConfigureAwait(continueOnCapturedContext: false);
				await Trigger.RunOnMainThreadAsync(() =>
				{
					if (Trigger.TryGetPlayerGeneration(adminId, adminGeneration, out ExtPlayer player2))
					{
						Notify.Send(player2, NotifyType.Info, NotifyPosition.BottomCenter, $"MLR uuid={actor.Uuid} month={state.Month} bought={state.Bought} claimed={state.Claimed}", 8000);
					}
				}, "CMD_MlrStatus", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\MonthlyLoginReward.cs", 724).ConfigureAwait(continueOnCapturedContext: false);
			}
			catch (Exception arg)
			{
				Log.Write($"CMD_MlrStatus: {arg}");
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "CMD_MlrStatus", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\MonthlyLoginReward.cs", 719);
	}

	[Command("mlr_reset")]
	public void CMD_MlrReset(ExtPlayer player, int id = -1)
	{
		if (player.IsCharacterData() && CommandsAccess.CanUseCmd(player, "mlr_reset"))
		{
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Календарь хранит выдачи по месяцам. Сброс полученных наград отключён.", 5000);
		}
	}

	[Command("mlr_setlast")]
	public void CMD_MlrSetlast(ExtPlayer player, int daysAgo, int id = -1)
	{
		if (player.IsCharacterData() && CommandsAccess.CanUseCmd(player, "mlr_setlast"))
		{
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Календарь использует текущую дату МСК. Изменение старой серии входов отключено.", 5000);
		}
	}

	[Command("mlr_grant")]
	public void CMD_MlrGrant(ExtPlayer player, int id = -1)
	{
		if (!player.IsCharacterData() || !CommandsAccess.CanUseCmd(player, "mlr_grant"))
		{
			return;
		}
		if (Main.ServerNumber != 0)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Только на dev-сервере (ServerNumber=0).", 3000);
			return;
		}
		ExtPlayer extPlayer = ResolveAdminTarget(player, id);
		if (extPlayer != null && extPlayer.IsCharacterData())
		{
			OnClaim(extPlayer);
		}
	}
}
