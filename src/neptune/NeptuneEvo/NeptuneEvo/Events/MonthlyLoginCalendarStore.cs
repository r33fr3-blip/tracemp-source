using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using MySqlConnector;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated.Payloads;
using Newtonsoft.Json;
using Redage.SDK;
using Redage.SDK.Models;

namespace NeptuneEvo.Events;

internal static class MonthlyLoginCalendarStore
{
	internal sealed class State
	{
		public string Month = "";

		public DateTime Today;

		public long Revision;

		public ulong Bought;

		public ulong Claimed;

		public ulong Unlocked;

		public Dictionary<int, Reward> Rewards = new Dictionary<int, Reward>();

		public Dictionary<int, string> Statuses = new Dictionary<int, string>();

		public HashSet<int> Pending = new HashSet<int>();

		public Dictionary<string, State> History = new Dictionary<string, State>();

		public List<ClientrewardslistMonthInitA0Requirement> Daily = new List<ClientrewardslistMonthInitA0Requirement>();

		public bool Opened(DateTime date)
		{
			if (History.TryGetValue(MonthOf(date), out State value))
			{
				return Has(value.Unlocked | value.Claimed, date.Day);
			}
			return false;
		}
	}

	internal sealed class Reward
	{
		public int Type;

		public int ItemId;

		public int Count;

		public string Data = "";

		public string Label = "";

		public string Image = "";

		public string Color = "";

		public int AccountId;

		public int BankId;
	}

	internal sealed class Claim
	{
		public int Uuid;

		public string Month = "";

		public int Day;

		public Reward Reward;

		public string Key => $"monthly:calendar:{Uuid}:{Month}:day{Day}";
	}

	internal const int BuyPrice = 3000;

	internal static string MonthOf(DateTime date)
	{
		return date.ToString("yyyy-MM", CultureInfo.InvariantCulture);
	}

	internal static ulong Bit(int day)
	{
		if (day < 1 || day > 31)
		{
			return 0uL;
		}
		return (ulong)(1L << day - 1);
	}

	internal static bool Has(ulong mask, int day)
	{
		return (mask & Bit(day)) != 0;
	}

	internal static bool ValidReward(Reward? reward)
	{
		if (reward != null && reward.Count > 0)
		{
			if ((reward.Type != 0 || reward.ItemId <= 0) && (reward.Type != 2 || reward.BankId <= 0) && (reward.Type != 3 || reward.AccountId <= 0))
			{
				if (reward.Type == 4 && reward.ItemId >= 0 && reward.ItemId <= 255)
				{
					return reward.Count <= 255;
				}
				return false;
			}
			return true;
		}
		return false;
	}

	internal static async Task<State> ReadAsync(int uuid, DateTime today, string? month = null, Reward? todayReward = null, int dailyCount = 3)
	{
		string selected = month ?? MonthOf(today);
		if (!MonthlyLoginCalendarRules.CanView(selected, today))
		{
			throw new ArgumentException("Calendar month is outside available history");
		}
		State result;
		await using (MySqlConnection connection = await OpenAsync().ConfigureAwait(continueOnCapturedContext: false))
		{
			State state2;
			await using (MySqlTransaction tx = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
			{
				await LockAsync(connection, tx, uuid, today).ConfigureAwait(continueOnCapturedContext: false);
				State state = await SnapshotAsync(connection, tx, uuid, today, selected, await DailyAsync(connection, tx, uuid, today, dailyCount).ConfigureAwait(continueOnCapturedContext: false), todayReward).ConfigureAwait(continueOnCapturedContext: false);
				await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
				state2 = state;
			}
			result = state2;
		}
		return result;
	}

	internal static async Task<string?> BuyAsync(int uuid, int accountId, string month, int day, Reward? reward, Reward? todayReward = null, int dailyCount = 3, DateTime? expectedToday = null)
	{
		DateTime today = MonthlyLoginCalendarRules.Today;
		if (expectedToday.HasValue && expectedToday.Value != today)
		{
			return "Дата календаря изменилась. Обновите календарь.";
		}
		if (month != MonthOf(today) || day < 1 || day >= today.Day)
		{
			return "Покупка доступна только для пропущенных дней текущего месяца.";
		}
		if (!ValidReward(reward) || accountId <= 0)
		{
			return "Награда этого дня недоступна. Trace Coins не списаны.";
		}
		string result;
		await using (MySqlConnection connection = await OpenAsync().ConfigureAwait(continueOnCapturedContext: false))
		{
			string text;
			await using (MySqlTransaction tx = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
			{
				await LockAsync(connection, tx, uuid, today).ConfigureAwait(continueOnCapturedContext: false);
				List<ClientrewardslistMonthInitA0Requirement> daily = await DailyAsync(connection, tx, uuid, today, dailyCount).ConfigureAwait(continueOnCapturedContext: false);
				State state = await SnapshotAsync(connection, tx, uuid, today, month, daily, todayReward).ConfigureAwait(continueOnCapturedContext: false);
				if (Has(state.Claimed | state.Unlocked | state.Bought, day))
				{
					text = "Этот день уже открыт или награда уже получена.";
				}
				else if (state.Rewards.ContainsKey(day))
				{
					text = "Этот день уже заработан. Выполните условия открытия награды.";
				}
				else if (MonthlyLoginCalendarRules.Today != today)
				{
					text = "Дата календаря изменилась. Обновите календарь.";
				}
				else if (!(await EconomyTraceCoins.TryApplyByAccountIdInTxAsync(connection, tx, $"monthly:calendar:{uuid}:{month}:day{day}:buy", "monthly", "calendar_buy", accountId, -3000).ConfigureAwait(continueOnCapturedContext: false)))
				{
					text = "Недостаточно Trace Coins для покупки дня.";
				}
				else
				{
					reward.Color = MonthlyLoginCalendarRules.Color(today.AddDays(day - today.Day));
					await ExecuteAsync(connection, tx, "INSERT INTO `monthly_login_calendar_claims` (`uuid`,`month`,`day`,`reward_json`,`status`) VALUES (@u,@m,@d,@r,'locked') ON DUPLICATE KEY UPDATE `reward_json`=`reward_json`", ("@u", uuid), ("@m", month), ("@d", day), ("@r", JsonConvert.SerializeObject(reward))).ConfigureAwait(continueOnCapturedContext: false);
					await ExecuteAsync(connection, tx, "UPDATE `monthly_login_calendar` SET `bought_mask`=`bought_mask`|@b WHERE `uuid`=@u AND `month`=@m", ("@b", Bit(day)), ("@u", uuid), ("@m", month)).ConfigureAwait(continueOnCapturedContext: false);
					await SnapshotAsync(connection, tx, uuid, today, month, daily, todayReward).ConfigureAwait(continueOnCapturedContext: false);
					if (MonthlyLoginCalendarRules.Today != today)
					{
						text = "Дата календаря изменилась. Обновите календарь.";
					}
					else
					{
						await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
						text = null;
					}
				}
			}
			result = text;
		}
		return result;
	}

	internal static async Task<(Claim? Claim, string? Error)> PrepareClaimAsync(int uuid, string month, int day, Reward? todayReward = null, int dailyCount = 3, DateTime? expectedToday = null)
	{
		DateTime today = MonthlyLoginCalendarRules.Today;
		if (expectedToday.HasValue && expectedToday.Value != today)
		{
			return (Claim: null, Error: "Дата календаря изменилась. Обновите календарь.");
		}
		if (!MonthlyLoginCalendarRules.TryMonth(month, out var date) || day < 1 || day > DateTime.DaysInMonth(date.Year, date.Month) || date.AddDays(day - 1) > today)
		{
			return (Claim: null, Error: "Получить можно только ранее открытую награду.");
		}
		(Claim?, string?) result;
		await using (MySqlConnection connection = await OpenAsync().ConfigureAwait(continueOnCapturedContext: false))
		{
			(Claim?, string?) tuple;
			await using (MySqlTransaction tx = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
			{
				await LockAsync(connection, tx, uuid, today).ConfigureAwait(continueOnCapturedContext: false);
				State state = await SnapshotAsync(connection, tx, uuid, today, month, await DailyAsync(connection, tx, uuid, today, dailyCount).ConfigureAwait(continueOnCapturedContext: false), todayReward).ConfigureAwait(continueOnCapturedContext: false);
				Reward reward;
				if (Has(state.Claimed, day))
				{
					tuple = (null, null);
				}
				else if (!Has(state.Unlocked, day) || !state.Rewards.TryGetValue(day, out reward) || !ValidReward(reward))
				{
					tuple = (null, state.Rewards.ContainsKey(day) ? "Сначала выполните условия открытия награды." : "Этот день ещё не открыт. Выполните ежедневные задания или купите пропущенный день.");
				}
				else if (MonthlyLoginCalendarRules.Today != today)
				{
					tuple = (null, "Дата календаря изменилась. Обновите календарь.");
				}
				else
				{
					await ExecuteAsync(connection, tx, "UPDATE `monthly_login_calendar_claims` SET `status`='pending' WHERE `uuid`=@u AND `month`=@m AND `day`=@d AND `status`='unlocked'", ("@u", uuid), ("@m", month), ("@d", day)).ConfigureAwait(continueOnCapturedContext: false);
					await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
					tuple = (new Claim
					{
						Uuid = uuid,
						Month = month,
						Day = day,
						Reward = reward
					}, null);
				}
			}
			result = tuple;
		}
		return result;
	}

	internal static async Task<bool> RecordActivityAsync(int uuid, DateTime date, int taskId, string operationKey, int dailyCount)
	{
		bool result;
		await using (MySqlConnection connection = await OpenAsync().ConfigureAwait(continueOnCapturedContext: false))
		{
			bool flag;
			await using (MySqlTransaction tx = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
			{
				await LockAsync(connection, tx, uuid, date).ConfigureAwait(continueOnCapturedContext: false);
				List<ClientrewardslistMonthInitA0Requirement> daily = await DailyAsync(connection, tx, uuid, date, dailyCount).ConfigureAwait(continueOnCapturedContext: false);
				ClientrewardslistMonthInitA0Requirement task = daily.FirstOrDefault((ClientrewardslistMonthInitA0Requirement t) => t.id == taskId);
				if (task == null || task.completed || task.current >= task.target)
				{
					flag = false;
				}
				else
				{
					EconomyOpRow receipt = await EconomyOps.EnsureInTransaction(connection, tx, operationKey, "monthly", "calendar_activity", JsonConvert.SerializeObject(new
					{
						uuid = uuid,
						date = MonthlyLoginCalendarRules.DateOf(date),
						taskId = taskId
					}), uuid).ConfigureAwait(continueOnCapturedContext: false);
					if (receipt == null || receipt.ActorUuid != uuid)
					{
						throw new InvalidOperationException("Calendar activity receipt mismatch");
					}
					if (EconomyOps.IsTerminalSuccess(receipt.Status))
					{
						flag = false;
					}
					else
					{
						task.current = Math.Min(task.target, task.current + 1);
						await SaveDailyAsync(connection, tx, uuid, date, daily).ConfigureAwait(continueOnCapturedContext: false);
						if (!(await EconomyOps.MarkCommittedResultInTx(connection, tx, receipt.Id, "true").ConfigureAwait(continueOnCapturedContext: false)))
						{
							throw new InvalidOperationException("Calendar activity receipt commit failed");
						}
						await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
						flag = true;
					}
				}
			}
			result = flag;
		}
		return result;
	}

	internal static async Task<string?> CompleteDailyAsync(int uuid, string date, int taskId, Reward? todayReward, int dailyCount, DateTime? expectedToday = null)
	{
		DateTime today = MonthlyLoginCalendarRules.Today;
		if (expectedToday.HasValue && expectedToday.Value != today)
		{
			return "Дата календаря изменилась. Обновите календарь.";
		}
		if (date != MonthlyLoginCalendarRules.DateOf(today))
		{
			return "Срок ежедневного задания истёк. Обновите календарь.";
		}
		string result;
		await using (MySqlConnection connection = await OpenAsync().ConfigureAwait(continueOnCapturedContext: false))
		{
			string text;
			await using (MySqlTransaction tx = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
			{
				await LockAsync(connection, tx, uuid, today).ConfigureAwait(continueOnCapturedContext: false);
				List<ClientrewardslistMonthInitA0Requirement> daily = await DailyAsync(connection, tx, uuid, today, dailyCount).ConfigureAwait(continueOnCapturedContext: false);
				ClientrewardslistMonthInitA0Requirement clientrewardslistMonthInitA0Requirement = daily.FirstOrDefault((ClientrewardslistMonthInitA0Requirement t) => t.id == taskId);
				if (clientrewardslistMonthInitA0Requirement == null || clientrewardslistMonthInitA0Requirement.current < clientrewardslistMonthInitA0Requirement.target)
				{
					text = "Ежедневное задание ещё не выполнено.";
				}
				else
				{
					clientrewardslistMonthInitA0Requirement.completed = true;
					await SaveDailyAsync(connection, tx, uuid, today, daily).ConfigureAwait(continueOnCapturedContext: false);
					await SnapshotAsync(connection, tx, uuid, today, MonthOf(today), daily, todayReward).ConfigureAwait(continueOnCapturedContext: false);
					if (MonthlyLoginCalendarRules.Today != today)
					{
						text = "Дата календаря изменилась. Обновите календарь.";
					}
					else
					{
						await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
						text = null;
					}
				}
			}
			result = text;
		}
		return result;
	}

	private static async Task<List<ClientrewardslistMonthInitA0Requirement>> DailyAsync(MySqlConnection connection, MySqlTransaction tx, int uuid, DateTime date, int dailyCount)
	{
		List<ClientrewardslistMonthInitA0Requirement> value = MonthlyLoginCalendarRules.CreateDaily(uuid, date, dailyCount);
		await ExecuteAsync(connection, tx, "INSERT IGNORE INTO `monthly_login_calendar_daily` (`uuid`,`date`,`tasks_json`) VALUES (@u,@d,@j)", ("@u", uuid), ("@d", date), ("@j", JsonConvert.SerializeObject(value))).ConfigureAwait(continueOnCapturedContext: false);
		List<ClientrewardslistMonthInitA0Requirement> result;
		await using (MySqlCommand read = Command(connection, tx, "SELECT `tasks_json` FROM `monthly_login_calendar_daily` WHERE `uuid`=@u AND `date`=@d FOR UPDATE", ("@u", uuid), ("@d", date)))
		{
			List<ClientrewardslistMonthInitA0Requirement> list = JsonConvert.DeserializeObject<List<ClientrewardslistMonthInitA0Requirement>>(Convert.ToString(await read.ExecuteScalarAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false)) ?? "");
			if (list == null || list.Count == 0 || list.Any((ClientrewardslistMonthInitA0Requirement t) => t == null || t.target <= 0 || t.current < 0 || t.current > t.target) || list.Select((ClientrewardslistMonthInitA0Requirement t) => t.id).Distinct().Count() != list.Count)
			{
				throw new InvalidOperationException("Calendar daily task data is invalid");
			}
			result = list;
		}
		return result;
	}

	private static Task<int> SaveDailyAsync(MySqlConnection connection, MySqlTransaction tx, int uuid, DateTime date, List<ClientrewardslistMonthInitA0Requirement> daily)
	{
		return ExecuteAsync(connection, tx, "UPDATE `monthly_login_calendar_daily` SET `tasks_json`=@j WHERE `uuid`=@u AND `date`=@d", ("@j", JsonConvert.SerializeObject(daily)), ("@u", uuid), ("@d", date));
	}

	private static async Task<State> SnapshotAsync(MySqlConnection connection, MySqlTransaction tx, int uuid, DateTime today, string selected, List<ClientrewardslistMonthInitA0Requirement> daily, Reward? todayReward)
	{
		Dictionary<string, State> history = new Dictionary<string, State>();
		await using (MySqlCommand read = Command(connection, tx, "SELECT `month`,`bought_mask`,`claimed_mask` FROM `monthly_login_calendar` WHERE `uuid`=@u ORDER BY `month`", ("@u", uuid)))
		{
			await using MySqlDataReader rows = await read.ExecuteReaderAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			while (await rows.ReadAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
			{
				string text = rows.GetString(0);
				history[text] = new State
				{
					Month = text,
					Bought = rows.GetUInt64(1),
					Claimed = rows.GetUInt64(2),
					Unlocked = rows.GetUInt64(2)
				};
			}
		}
		await using (MySqlCommand read = Command(connection, tx, "SELECT `month`,`day`,`reward_json`,`status` FROM `monthly_login_calendar_claims` WHERE `uuid`=@u ORDER BY `month`,`day`", ("@u", uuid)))
		{
			await using MySqlDataReader rows = await read.ExecuteReaderAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			while (await rows.ReadAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
			{
				string key = rows.GetString(0);
				int @int = rows.GetInt32(1);
				Reward reward = JsonConvert.DeserializeObject<Reward>(rows.GetString(2));
				if (history.TryGetValue(key, out State value) && reward != null)
				{
					value.Rewards[@int] = reward;
					string text2 = rows.GetString(3);
					value.Statuses[@int] = text2;
					switch (text2)
					{
					case "unlocked":
					case "pending":
					case "completed":
						value.Unlocked |= Bit(@int);
						break;
					}
					if (text2 == "pending")
					{
						value.Pending.Add(@int);
					}
				}
			}
		}
		State state = (history.TryGetValue(selected, out State value2) ? value2 : new State
		{
			Month = selected
		});
		state.Today = today;
		state.History = history;
		state.Daily = daily;
		foreach (KeyValuePair<string, State> entry in history.OrderBy((KeyValuePair<string, State> h) => h.Key, StringComparer.Ordinal))
		{
			if (!MonthlyLoginCalendarRules.TryMonth(entry.Key, out var first))
			{
				continue;
			}
			int[] array = (from s in entry.Value.Statuses
				where s.Value == "locked"
				select s.Key into d
				orderby d
				select d).ToArray();
			foreach (int num2 in array)
			{
				DateTime dateTime = first.AddDays(num2 - 1);
				if (!(dateTime > today) && MonthlyLoginCalendarRules.Evaluate(dateTime, state.Opened).Met)
				{
					await ExecuteAsync(connection, tx, "UPDATE `monthly_login_calendar_claims` SET `status`='unlocked' WHERE `uuid`=@u AND `month`=@m AND `day`=@d AND `status`='locked'", ("@u", uuid), ("@m", entry.Key), ("@d", num2)).ConfigureAwait(continueOnCapturedContext: false);
					entry.Value.Statuses[num2] = "unlocked";
					entry.Value.Unlocked |= Bit(num2);
				}
			}
		}
		State current = history[MonthOf(today)];
		string text3 = MonthlyLoginCalendarRules.Color(today);
		bool flag = ((!(text3 == "gray")) ? MonthlyLoginCalendarRules.Evaluate(today, state.Opened).Met : (daily.Count > 0 && daily.All((ClientrewardslistMonthInitA0Requirement t) => t.completed)));
		if ((!current.Rewards.ContainsKey(today.Day) && ValidReward(todayReward)) & flag)
		{
			todayReward.Color = text3;
			await ExecuteAsync(connection, tx, "INSERT INTO `monthly_login_calendar_claims` (`uuid`,`month`,`day`,`reward_json`,`status`) VALUES (@u,@m,@d,@r,'unlocked')", ("@u", uuid), ("@m", MonthOf(today)), ("@d", today.Day), ("@r", JsonConvert.SerializeObject(todayReward))).ConfigureAwait(continueOnCapturedContext: false);
			current.Rewards[today.Day] = todayReward;
			current.Statuses[today.Day] = "unlocked";
			current.Unlocked |= Bit(today.Day);
		}
		await ExecuteAsync(connection, tx, "UPDATE `monthly_login_calendar` SET `revision`=`revision`+1 WHERE `uuid`=@u AND `month`=@m", ("@u", uuid), ("@m", MonthOf(today))).ConfigureAwait(continueOnCapturedContext: false);
		State result;
		await using (MySqlCommand revision = Command(connection, tx, "SELECT `revision` FROM `monthly_login_calendar` WHERE `uuid`=@u AND `month`=@m", ("@u", uuid), ("@m", MonthOf(today))))
		{
			State state2 = state;
			long num3 = today.Ticks / 864000000000L * 1000000000;
			state2.Revision = num3 + Convert.ToInt64(await revision.ExecuteScalarAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false));
			result = state;
		}
		return result;
	}

	internal static async Task<List<Claim>> PendingAsync(int uuid)
	{
		List<Claim> claims = new List<Claim>();
		List<Claim> result;
		await using (MySqlConnection connection = await OpenAsync().ConfigureAwait(continueOnCapturedContext: false))
		{
			List<Claim> list2;
			await using (MySqlCommand read = Command(connection, null, "SELECT `month`,`day`,`reward_json` FROM `monthly_login_calendar_claims` WHERE `uuid`=@u AND `status`='pending' ORDER BY `month`,`day`", ("@u", uuid)))
			{
				List<Claim> list;
				await using (MySqlDataReader rows = await read.ExecuteReaderAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
				{
					while (await rows.ReadAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
					{
						Reward reward = JsonConvert.DeserializeObject<Reward>(rows.GetString(2));
						if (ValidReward(reward))
						{
							claims.Add(new Claim
							{
								Uuid = uuid,
								Month = rows.GetString(0),
								Day = rows.GetInt32(1),
								Reward = reward
							});
						}
					}
					list = claims;
				}
				list2 = list;
			}
			result = list2;
		}
		return result;
	}

	internal static async Task<bool> CompleteAsync(Claim claim)
	{
		bool result;
		await using (MySqlConnection connection = await OpenAsync().ConfigureAwait(continueOnCapturedContext: false))
		{
			bool flag2;
			await using (MySqlTransaction tx = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
			{
				await using (MySqlCommand character = Command(connection, tx, "SELECT `uuid` FROM `characters` WHERE `uuid`=@u FOR UPDATE", ("@u", claim.Uuid)))
				{
					if (await character.ExecuteScalarAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false) == null)
					{
						throw new InvalidOperationException("Monthly calendar character missing");
					}
				}
				bool flag;
				await using (MySqlCommand character = Command(connection, tx, "SELECT `claimed_mask` FROM `monthly_login_calendar` WHERE `uuid`=@u AND `month`=@m FOR UPDATE", ("@u", claim.Uuid), ("@m", claim.Month)))
				{
					object obj = await character.ExecuteScalarAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
					if (obj == null || obj == DBNull.Value)
					{
						throw new InvalidOperationException("Monthly calendar state missing");
					}
					if (Has(Convert.ToUInt64(obj), claim.Day))
					{
						flag = false;
						goto IL_04f1;
					}
				}
				if (await ExecuteAsync(connection, tx, "UPDATE `monthly_login_calendar_claims` SET `status`='completed',`completed_at`=UTC_TIMESTAMP(6) WHERE `uuid`=@u AND `month`=@m AND `day`=@d AND `status`='pending'", ("@u", claim.Uuid), ("@m", claim.Month), ("@d", claim.Day)).ConfigureAwait(continueOnCapturedContext: false) != 1)
				{
					throw new InvalidOperationException("Monthly calendar claim missing");
				}
				await ExecuteAsync(connection, tx, "UPDATE `monthly_login_calendar` SET `claimed_mask`=`claimed_mask`|@b WHERE `uuid`=@u AND `month`=@m", ("@b", Bit(claim.Day)), ("@u", claim.Uuid), ("@m", claim.Month)).ConfigureAwait(continueOnCapturedContext: false);
				await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
				flag2 = true;
				goto end_IL_0198;
				IL_04f1:
				flag2 = flag;
				end_IL_0198:;
			}
			result = flag2;
		}
		return result;
	}

	private static async Task<State> LockAsync(MySqlConnection connection, MySqlTransaction tx, int uuid, DateTime today)
	{
		string month = MonthOf(today);
		int seed = 0;
		await using (MySqlCommand read = Command(connection, tx, "SELECT `login_streak_day`,`login_streak_last_date` FROM `characters` WHERE `uuid`=@u FOR UPDATE", ("@u", uuid)))
		{
			await using MySqlDataReader rows = await read.ExecuteReaderAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			if (!(await rows.ReadAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false)))
			{
				throw new InvalidOperationException("Monthly calendar character missing");
			}
			if (!rows.IsDBNull(1) && MonthOf(rows.GetDateTime(1)) == month)
			{
				seed = Math.Clamp(rows.GetInt32(0), 0, DateTime.DaysInMonth(today.Year, today.Month));
			}
		}
		await using (MySqlCommand read = Command(connection, tx, "SELECT 1 FROM `monthly_login_calendar` WHERE `uuid`=@u LIMIT 1", ("@u", uuid)))
		{
			if (await read.ExecuteScalarAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false) != null)
			{
				seed = 0;
			}
		}
		await ExecuteAsync(connection, tx, "INSERT IGNORE INTO `monthly_login_calendar` (`uuid`,`month`,`bought_mask`,`claimed_mask`) VALUES (@u,@m,0,@c)", ("@u", uuid), ("@m", month), ("@c", (ulong)((seed == 0) ? 0 : ((1L << seed) - 1)))).ConfigureAwait(continueOnCapturedContext: false);
		State result;
		await using (MySqlCommand stateRead = Command(connection, tx, "SELECT `bought_mask`,`claimed_mask` FROM `monthly_login_calendar` WHERE `uuid`=@u AND `month`=@m FOR UPDATE", ("@u", uuid), ("@m", month)))
		{
			State state;
			await using (MySqlDataReader stateRows = await stateRead.ExecuteReaderAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
			{
				if (!(await stateRows.ReadAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false)))
				{
					throw new InvalidOperationException("Monthly calendar state missing");
				}
				state = new State
				{
					Month = month,
					Bought = stateRows.GetUInt64(0),
					Claimed = stateRows.GetUInt64(1)
				};
			}
			result = state;
		}
		return result;
	}

	private static async Task<MySqlConnection> OpenAsync()
	{
		MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
		MySqlConnection connection = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase));
		try
		{
			await connection.OpenAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			return connection;
		}
		catch
		{
			await connection.DisposeAsync().ConfigureAwait(continueOnCapturedContext: false);
			throw;
		}
	}

	private static MySqlCommand Command(MySqlConnection connection, MySqlTransaction? tx, string sql, params (string Key, object? Value)[] parameters)
	{
		MySqlCommand mySqlCommand = new MySqlCommand(sql, connection, tx);
		for (int i = 0; i < parameters.Length; i++)
		{
			(string, object) tuple = parameters[i];
			mySqlCommand.Parameters.AddWithValue(tuple.Item1, tuple.Item2 ?? DBNull.Value);
		}
		return mySqlCommand;
	}

	private static async Task<int> ExecuteAsync(MySqlConnection connection, MySqlTransaction tx, string sql, params (string Key, object? Value)[] parameters)
	{
		int result;
		await using (MySqlCommand command = Command(connection, tx, sql, parameters))
		{
			result = await command.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
		}
		return result;
	}
}
