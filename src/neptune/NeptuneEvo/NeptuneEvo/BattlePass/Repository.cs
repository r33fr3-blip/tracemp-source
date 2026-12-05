using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Database;
using GTANetworkAPI;
using LinqToDB;
using LinqToDB.Data;
using Localization;
using NeptuneEvo.Accounts;
using NeptuneEvo.Accounts.Models;
using NeptuneEvo.BattlePass.Models;
using NeptuneEvo.BattlePass.Season1Models;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Cases;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Animations;
using NeptuneEvo.Chars.Animations.Classes;
using NeptuneEvo.Chars.Animations.Players;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.CustomEvents.Generated.Payloads;
using NeptuneEvo.Events;
using NeptuneEvo.Handles;
using NeptuneEvo.MoneySystem;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Phone.Messages;
using NeptuneEvo.Premium;
using NeptuneEvo.Utils;
using NeptuneEvo.Utils.Sync;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.BattlePass;

public class Repository : Script
{
	private static readonly nLog Log = new nLog("BattlePass.Repository");

	public static int MaxCountTasksDay = 9;

	private static SeasonId SeasonId = SeasonId.One;

	private static List<BattlePassTask> BattlePassTask = NeptuneEvo.BattlePass.Season1Models.Repository.BattlePassTask;

	private static List<BattlePassReward> BattlePassAwards = NeptuneEvo.BattlePass.Season1Models.Repository.BattlePassAwards;

	private static List<BattlePassReward> BattlePassAwardsPremium = NeptuneEvo.BattlePass.Season1Models.Repository.BattlePassAwardsPremium;

	public static readonly int PricePremiumRub = 190000;

	private static readonly DateTime SeasonEndDateUtc = new DateTime(2026, 5, 31, 21, 0, 0, DateTimeKind.Utc);

	private static readonly ConcurrentDictionary<int, byte> RubPurchaseInFlight = new ConcurrentDictionary<int, byte>();

	private static readonly int[] PremiumTierCaps = new int[3] { 40, 75, 100 };

	private static readonly int[] PremiumTierPricesRub = new int[3] { 750, 1800, 2400 };

	private const int KingStartPriceRub = 10000;

	private const int KingStartExp = 300000;

	private const string KingStartVehicleModel = "turbor";

	private static readonly int[] ExpPackPriceRub = new int[4] { 150, 500, 1750, 5500 };

	private static readonly int[] ExpPackExp = new int[4] { 1100, 5570, 25000, 90000 };

	private static int MaxLvl = (from bp in BattlePassAwards
		group bp by bp.Id).ToList().Count;

	public static sbyte CurrentSeason => (sbyte)SeasonId;

	public static int MaximumLevel => MaxLvl;

	public static sbyte GetCurrentSeasonId()
	{
		return (sbyte)SeasonId;
	}

	public static async Task<BattlePassData> Load(ServerBD db, int uuid)
	{
		BattlePassData battlePassData = new BattlePassData();
		try
		{
			Battlepasses battlepasses = await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(db.Battlepass.Where((Battlepasses bt) => bt.UserId == uuid && bt.SeasonId == (sbyte)SeasonId));
			if (battlepasses == null)
			{
				await db.ExecuteAsync("INSERT IGNORE INTO `battlepass` (`userId`,`seasonId`,`tasksDay`,`tasksWeek`,`lvl`,`exp`,`isPremium`,`tookReward`,`tookRewardPremium`,`kingStartBought`,`premiumUnlockedUpToLevel`,`tasksCompleted`,`lastDayTaskReplaceUnix`) VALUES (@userId, @seasonId, @tasksDay, @tasksWeek, 0, 0, 0, @tookReward, @tookRewardPremium, 0, 0, 0, 0)", new
				{
					userId = uuid,
					seasonId = (sbyte)SeasonId,
					tasksDay = JsonConvert.SerializeObject(new List<BattlePassTasks>()),
					tasksWeek = JsonConvert.SerializeObject(new List<BattlePassTasks>()),
					tookReward = JsonConvert.SerializeObject(new List<int>()),
					tookRewardPremium = JsonConvert.SerializeObject(new List<int>())
				});
				battlepasses = await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(db.Battlepass.Where((Battlepasses bt) => bt.UserId == uuid && bt.SeasonId == (sbyte)SeasonId));
			}
			if (battlepasses != null)
			{
				battlePassData.TasksDay = JsonConvert.DeserializeObject<List<BattlePassTasks>>(battlepasses.TasksDay) ?? new List<BattlePassTasks>();
				battlePassData.TasksWeek = JsonConvert.DeserializeObject<List<BattlePassTasks>>(battlepasses.TasksWeek) ?? new List<BattlePassTasks>();
				battlePassData.Lvl = battlepasses.Lvl;
				if (battlePassData.Lvl != MaxLvl && IsMaxLvl(battlePassData.Lvl))
				{
					battlePassData.Lvl = MaxLvl;
				}
				battlePassData.Exp = battlepasses.Exp;
				battlePassData.IsPremium = battlepasses.IsPremium;
				battlePassData.PremiumUnlockedUpToLevel = battlepasses.PremiumUnlockedUpToLevel;
				if (battlePassData.IsPremium && battlePassData.PremiumUnlockedUpToLevel <= 0)
				{
					battlePassData.PremiumUnlockedUpToLevel = MaxLvl;
				}
				battlePassData.TookReward = JsonConvert.DeserializeObject<List<int>>(battlepasses.TookReward) ?? new List<int>();
				battlePassData.TookRewardPremium = JsonConvert.DeserializeObject<List<int>>(battlepasses.TookRewardPremium) ?? new List<int>();
				battlePassData.KingStartBought = battlepasses.KingStartBought;
				battlePassData.TasksCompleted = battlepasses.TasksCompleted;
				battlePassData.LastDayTaskReplaceUnix = battlepasses.LastDayTaskReplaceUnix;
			}
		}
		catch (Exception ex)
		{
			Log.Write("Load Exception: " + ex.ToString());
		}
		return battlePassData;
	}

	public static async Task Save(ServerBD db, ExtPlayer player, int uuid)
	{
		try
		{
			if (player.IsCharacterData())
			{
				BattlePassData battlePassData = player.BattlePassData;
				if (battlePassData != null)
				{
					await Save(db, uuid, CaptureSaveSnapshot(battlePassData));
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("Save Exception: " + ex.ToString());
		}
	}

	public static BattlePassSaveSnapshot CaptureSaveSnapshot(BattlePassData battlePassData)
	{
		return new BattlePassSaveSnapshot
		{
			SeasonId = (sbyte)SeasonId,
			TasksDay = JsonConvert.SerializeObject(battlePassData.TasksDay),
			TasksWeek = JsonConvert.SerializeObject(battlePassData.TasksWeek),
			Lvl = battlePassData.Lvl,
			Exp = battlePassData.Exp,
			IsPremium = battlePassData.IsPremium,
			PremiumUnlockedUpToLevel = battlePassData.PremiumUnlockedUpToLevel,
			TookReward = JsonConvert.SerializeObject(battlePassData.TookReward),
			TookRewardPremium = JsonConvert.SerializeObject(battlePassData.TookRewardPremium),
			KingStartBought = battlePassData.KingStartBought,
			TasksCompleted = battlePassData.TasksCompleted,
			LastDayTaskReplaceUnix = battlePassData.LastDayTaskReplaceUnix
		};
	}

	public static async Task Save(ServerBD db, int uuid, BattlePassSaveSnapshot snapshot)
	{
		try
		{
			if (snapshot == null || await LinqToDBAsyncCompatibility.UpdateScopedAsync(db.Battlepass.Where((Battlepasses bt) => bt.UserId == uuid && bt.SeasonId == snapshot.SeasonId).Set((Battlepasses bt) => bt.TasksDay, snapshot.TasksDay).Set((Battlepasses bt) => bt.TasksWeek, snapshot.TasksWeek)
				.Set((Battlepasses bt) => bt.Lvl, snapshot.Lvl)
				.Set((Battlepasses bt) => bt.Exp, snapshot.Exp)
				.Set((Battlepasses bt) => bt.IsPremium, snapshot.IsPremium)
				.Set((Battlepasses bt) => bt.PremiumUnlockedUpToLevel, snapshot.PremiumUnlockedUpToLevel)
				.Set((Battlepasses bt) => bt.TookReward, snapshot.TookReward)
				.Set((Battlepasses bt) => bt.TookRewardPremium, snapshot.TookRewardPremium)
				.Set((Battlepasses bt) => bt.KingStartBought, snapshot.KingStartBought)
				.Set((Battlepasses bt) => bt.TasksCompleted, snapshot.TasksCompleted)
				.Set((Battlepasses bt) => bt.LastDayTaskReplaceUnix, snapshot.LastDayTaskReplaceUnix)) > 0 || await LinqToDBAsyncCompatibility.AnyAsync(db.Battlepass, (Battlepasses bt) => bt.UserId == uuid && bt.SeasonId == snapshot.SeasonId))
			{
				return;
			}
			int num = 0;
			try
			{
				await db.InsertAsync(new Battlepasses
				{
					UserId = uuid,
					SeasonId = snapshot.SeasonId,
					TasksDay = snapshot.TasksDay,
					TasksWeek = snapshot.TasksWeek,
					Lvl = snapshot.Lvl,
					Exp = snapshot.Exp,
					IsPremium = snapshot.IsPremium,
					PremiumUnlockedUpToLevel = snapshot.PremiumUnlockedUpToLevel,
					TookReward = snapshot.TookReward,
					TookRewardPremium = snapshot.TookRewardPremium,
					KingStartBought = snapshot.KingStartBought,
					TasksCompleted = snapshot.TasksCompleted,
					LastDayTaskReplaceUnix = snapshot.LastDayTaskReplaceUnix
				}, null, null, null, null, TableOptions.NotSet, SqlExecutionScope.CurrentToken);
			}
			catch (Exception ex) when (MySqlDuplicateKey.Is(ex))
			{
				num = 1;
			}
			if (num == 1)
			{
				await LinqToDBAsyncCompatibility.UpdateScopedAsync(db.Battlepass.Where((Battlepasses bt) => bt.UserId == uuid && bt.SeasonId == snapshot.SeasonId).Set((Battlepasses bt) => bt.TasksDay, snapshot.TasksDay).Set((Battlepasses bt) => bt.TasksWeek, snapshot.TasksWeek)
					.Set((Battlepasses bt) => bt.Lvl, snapshot.Lvl)
					.Set((Battlepasses bt) => bt.Exp, snapshot.Exp)
					.Set((Battlepasses bt) => bt.IsPremium, snapshot.IsPremium)
					.Set((Battlepasses bt) => bt.PremiumUnlockedUpToLevel, snapshot.PremiumUnlockedUpToLevel)
					.Set((Battlepasses bt) => bt.TookReward, snapshot.TookReward)
					.Set((Battlepasses bt) => bt.TookRewardPremium, snapshot.TookRewardPremium)
					.Set((Battlepasses bt) => bt.KingStartBought, snapshot.KingStartBought)
					.Set((Battlepasses bt) => bt.TasksCompleted, snapshot.TasksCompleted)
					.Set((Battlepasses bt) => bt.LastDayTaskReplaceUnix, snapshot.LastDayTaskReplaceUnix));
			}
		}
		catch (Exception ex2)
		{
			Log.Write("Save Exception: " + ex2.ToString());
			throw;
		}
	}

	[Command("bt")]
	public static void CMD_t1(ExtPlayer player)
	{
		try
		{
			if (Main.ServerNumber == 0)
			{
				Open(player, isInit: false);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_t1 Exception: " + ex.ToString());
		}
	}

	[Command("bttest")]
	public static void CMD_bttest(ExtPlayer player)
	{
		try
		{
			if (Main.ServerNumber != 0)
			{
				return;
			}
			BattlePassData battlePassData = player.BattlePassData;
			if (battlePassData == null)
			{
				return;
			}
			List<BattlePassTasks> list = new List<BattlePassTasks>();
			foreach (BattlePassTask item2 in BattlePassTask)
			{
				BattlePassTasks item = new BattlePassTasks
				{
					Index = item2.Id,
					Count = 0
				};
				list.Add(item);
			}
			battlePassData.TasksDay = list;
		}
		catch (Exception ex)
		{
			Log.Write("CMD_t1 Exception: " + ex.ToString());
		}
	}

	private static string GetSeasonEndDateIso()
	{
		return SeasonEndDateUtc.ToString("o");
	}

	private static int GetPremiumTierForShow(BattlePassData battlePassData)
	{
		if (battlePassData == null)
		{
			return 0;
		}
		if (battlePassData.PremiumUnlockedUpToLevel != 100)
		{
			if (battlePassData.PremiumUnlockedUpToLevel != 75)
			{
				return (battlePassData.PremiumUnlockedUpToLevel == 40) ? 1 : 0;
			}
			return 2;
		}
		return 3;
	}

	[CustomEvent("server.battlepass.open")]
	public static void Open(ExtPlayer player, bool isInit)
	{
		if (!InboundArgs.server_battlepass_openArgs.TryParse(new object[1] { isInit }, out var dto, out var _))
		{
			ClientEvents.client_battlepass_fail(player);
			return;
		}
		isInit = dto.A0;
		if (player.GetSessionData() == null)
		{
			ClientEvents.client_battlepass_fail(player);
			return;
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			ClientEvents.client_battlepass_fail(player);
			return;
		}
		bool flag = SeasonId == SeasonId.Close;
		BattlePassData battlePassData = player.BattlePassData;
		if (battlePassData == null)
		{
			return;
		}
		if (battlePassData == null)
		{
			ClientEvents.client_battlepass_show(player, 0, 0, false, 0, "[]", "[]", "[]", "[]", "[]", "[]", false, 0, GetSeasonEndDateIso(), true);
			return;
		}
		if (!flag && !IsMaxLvl(battlePassData.Lvl) && (battlePassData.TasksDay == null || battlePassData.TasksDay.Count < MaxCountTasksDay))
		{
			UpdateDay(player);
		}
		List<ClientbattlepassUpdateTasksA0Item> item = GetTasksDayWeekForClient(player).tasksDay;
		List<BattlePassReward> value = (from bp in BattlePassAwards
			where bp.Gender == BattlePassRewardGender.None || (bp.Gender == BattlePassRewardGender.Man && characterData.Gender) || (bp.Gender == BattlePassRewardGender.Woman && !characterData.Gender)
			select EnrichRouletteCaseReward(bp)).ToList();
		List<BattlePassReward> value2 = (from bp in BattlePassAwardsPremium
			where bp.Gender == BattlePassRewardGender.None || (bp.Gender == BattlePassRewardGender.Man && characterData.Gender) || (bp.Gender == BattlePassRewardGender.Woman && !characterData.Gender)
			select EnrichRouletteCaseReward(bp)).ToList();
		string a = JsonConvert.SerializeObject(value);
		string a2 = JsonConvert.SerializeObject(value2);
		ClientEvents.client_battlepass_show(player, battlePassData.Lvl, battlePassData.Exp, battlePassData.IsPremium, battlePassData.PremiumUnlockedUpToLevel, JsonConvert.SerializeObject(item), "[]", JsonConvert.SerializeObject(battlePassData.TookReward), JsonConvert.SerializeObject(battlePassData.TookRewardPremium), a, a2, battlePassData.KingStartBought, GetPremiumTierForShow(battlePassData), GetSeasonEndDateIso(), flag);
	}

	private static BattlePassReward EnrichRouletteCaseReward(BattlePassReward bp)
	{
		if (bp.Type == BattlePassRewardType.LuckyPenny)
		{
			return new BattlePassReward(bp.Id, "", "", BattlePassRewardType.Item, 696, Math.Max(1, bp.Count), "", bp.Gender);
		}
		if (bp.Type == BattlePassRewardType.Animation)
		{
			string png = "img/roulette/items_0.png";
			if (!string.IsNullOrEmpty(bp.Data) && AnimationsManager.GetAnimationData(bp.Data, out AnimationData animationData) && animationData != null)
			{
				string text = AnimationsManager.ResolveAnimationPictureUrl(bp.Data, animationData);
				if (!string.IsNullOrEmpty(text))
				{
					png = text;
				}
			}
			return new BattlePassReward(bp.Id, bp.Name ?? "", png, bp.Type, bp.ItemId, bp.Count, bp.Data, bp.Gender);
		}
		if (bp.Type != BattlePassRewardType.RouletteCase)
		{
			return bp;
		}
		RouletteCaseData rouletteCaseData = NeptuneEvo.Chars.Repository.RouletteCasesData?.FirstOrDefault((RouletteCaseData c) => c.CaseId == bp.ItemId);
		if (rouletteCaseData == null)
		{
			return bp;
		}
		return new BattlePassReward(bp.Id, rouletteCaseData.Name ?? "", rouletteCaseData.Image ?? "", bp.Type, bp.ItemId, bp.Count, bp.Data, bp.Gender);
	}

	private static int GetPremiumTierFromUnlock(int premiumUnlockedUpToLevel)
	{
		return premiumUnlockedUpToLevel switch
		{
			100 => 3, 
			75 => 2, 
			40 => 1, 
			_ => 0, 
		};
	}

	private static int GetReplaceCooldownHoursForTier(int premiumTier)
	{
		return premiumTier switch
		{
			1 => 8, 
			2 => 6, 
			3 => 4, 
			_ => 24, 
		};
	}

	private static List<ClientbattlepassUpdateTasksA0Item> BuildTaskListForClient(IEnumerable<BattlePassTasks> taskDataList, long globalLastReplaceUnix)
	{
		if (taskDataList == null)
		{
			return new List<ClientbattlepassUpdateTasksA0Item>();
		}
		IList<BattlePassTasks> list = (taskDataList as IList<BattlePassTasks>) ?? taskDataList.ToList();
		List<ClientbattlepassUpdateTasksA0Item> list2 = new List<ClientbattlepassUpdateTasksA0Item>();
		for (int i = 0; i < list.Count; i++)
		{
			BattlePassTasks item = list[i];
			BattlePassTask battlePassTask = BattlePassTask.FirstOrDefault((BattlePassTask b) => b.Id == item.Index);
			if (battlePassTask == null)
			{
				list2.Add(new ClientbattlepassUpdateTasksA0Item
				{
					slot = i,
					id = item.Index,
					name = "",
					count = item.Count,
					maxCount = 1,
					exp = 0,
					isDone = item.IsDone,
					lastReplaceUnix = globalLastReplaceUnix,
					missionName = "",
					missionTitle = ""
				});
			}
			else
			{
				list2.Add(new ClientbattlepassUpdateTasksA0Item
				{
					slot = i,
					id = item.Index,
					name = battlePassTask.Text,
					count = item.Count,
					maxCount = battlePassTask.Count,
					exp = battlePassTask.Exp,
					isDone = item.IsDone,
					lastReplaceUnix = globalLastReplaceUnix,
					missionName = (battlePassTask.MissionName ?? ""),
					missionTitle = (battlePassTask.MissionTitle ?? "")
				});
			}
		}
		return list2;
	}

	private static (List<ClientbattlepassUpdateTasksA0Item> tasksDay, List<ClientbattlepassUpdateTasksA0Item> tasksWeek) GetTasksDayWeekForClient(ExtPlayer player)
	{
		BattlePassData battlePassData = player.BattlePassData;
		if (battlePassData == null)
		{
			return (tasksDay: new List<ClientbattlepassUpdateTasksA0Item>(), tasksWeek: new List<ClientbattlepassUpdateTasksA0Item>());
		}
		List<ClientbattlepassUpdateTasksA0Item> item = BuildTaskListForClient(battlePassData.TasksDay, battlePassData.LastDayTaskReplaceUnix);
		List<ClientbattlepassUpdateTasksA0Item> item2 = BuildTaskListForClient(battlePassData.TasksWeek, 0L);
		return (tasksDay: item, tasksWeek: item2);
	}

	public static List<int> RandomTasks(List<BattlePassTasks> deleteTask, int maxCount, Dictionary<int, BattlePassRewardDiff>? missionSlotIdToDiff = null)
	{
		List<BattlePassTasks> obj = deleteTask ?? new List<BattlePassTasks>();
		List<BattlePassTask> list = BattlePassTask.ToList();
		foreach (BattlePassTasks battlePass in obj)
		{
			BattlePassTask item = list.FirstOrDefault((BattlePassTask bt) => bt.Id == battlePass.Index);
			if (list.Contains(item))
			{
				list.Remove(item);
			}
		}
		if (list.Count == 0)
		{
			return new List<int>();
		}
		List<int> list2 = new List<int>();
		int i;
		for (i = 0; i < maxCount; i++)
		{
			List<BattlePassTask> list3 = list;
			if (missionSlotIdToDiff != null)
			{
				list3 = list3.Where((BattlePassTask bt) => bt.Diff == missionSlotIdToDiff[i]).ToList();
			}
			int index = ThreadSafeRandom.Next(0, list3.Count);
			BattlePassTask battlePassTask = list3[index];
			list.Remove(battlePassTask);
			list2.Add(battlePassTask.Id);
		}
		return list2;
	}

	public static void UpdateDay(ExtPlayer player)
	{
		BattlePassData battlePassData = player.BattlePassData;
		if (battlePassData == null || battlePassData == null || IsMaxLvl(battlePassData.Lvl))
		{
			return;
		}
		List<BattlePassTasks> list = new List<BattlePassTasks>();
		foreach (int item2 in RandomTasks(battlePassData.TasksDay?.ToList() ?? new List<BattlePassTasks>(), MaxCountTasksDay))
		{
			BattlePassTasks item = new BattlePassTasks
			{
				Index = item2,
				Count = 0
			};
			list.Add(item);
		}
		battlePassData.TasksDay = list;
		SyncTasksToClient(player);
	}

	public static void SyncTasksToClient(ExtPlayer player)
	{
		if (!(player == null) && player.IsCharacterData())
		{
			BattlePassData battlePassData = player.BattlePassData;
			if (battlePassData != null && battlePassData != null)
			{
				List<ClientbattlepassUpdateTasksA0Item> item = GetTasksDayWeekForClient(player).tasksDay;
				ClientEvents.client_battlepass_updateTasks(player, EventJson.Of(item), "[]");
			}
		}
	}

	private static bool TryProgressTaskInList(ExtPlayer player, BattlePassTask battlePassTask, List<BattlePassTasks> taskList, int id)
	{
		BattlePassTasks battlePassTasks = taskList.FirstOrDefault((BattlePassTasks t) => t.Index == id && !t.IsDone);
		if (battlePassTasks == null)
		{
			return false;
		}
		battlePassTasks.Count++;
		if (battlePassTasks.Count >= battlePassTask.Count)
		{
			battlePassTasks.IsDone = true;
			BattlePassData battlePassData = player.BattlePassData;
			if (battlePassData != null)
			{
				battlePassData.TasksCompleted++;
			}
			AddExp(player, battlePassTask.Exp);
			ClientEvents.client_battlepass_missionComplite(player, battlePassTask.Text, LangFunc.GetText(LangType.Ru, DataName.BPEverydayComplete));
		}
		return true;
	}

	private static void SendTasksDelta(ExtPlayer player, int id)
	{
		BattlePassData battlePassData = player.BattlePassData;
		if (battlePassData == null || battlePassData?.TasksDay == null)
		{
			return;
		}
		List<ClientbattlepassUpdateTasksA0Item> list = new List<ClientbattlepassUpdateTasksA0Item>();
		for (int i = 0; i < battlePassData.TasksDay.Count; i++)
		{
			BattlePassTasks battlePassTasks = battlePassData.TasksDay[i];
			if (battlePassTasks != null && battlePassTasks.Index == id)
			{
				list.Add(new ClientbattlepassUpdateTasksA0Item
				{
					slot = i,
					count = battlePassTasks.Count,
					isDone = battlePassTasks.IsDone
				});
			}
		}
		if (list.Count != 0)
		{
			ClientEvents.client_battlepass_updateTasks(player, EventJson.Of(list), "[]");
		}
	}

	public static void UpdateReward(ExtPlayer player, int id, bool isEnd = false)
	{
		if (MonthlyLoginCalendarRules.IsActivity(id))
		{
			MonthlyLoginReward.RecordActivity(player, id);
		}
		if (!player.IsCharacterData())
		{
			return;
		}
		BattlePassTask battlePassTask = BattlePassTask.FirstOrDefault((BattlePassTask b) => b.Id == id);
		if (battlePassTask != null)
		{
			BattlePassData battlePassData = player.BattlePassData;
			if (battlePassData != null && TryProgressTaskInList(player, battlePassTask, battlePassData.TasksDay, id))
			{
				SendTasksDelta(player, id);
			}
		}
	}

	[CustomEvent("server.battlepass.replaceDayTask")]
	public void ReplaceDayTask(ExtPlayer player, int slot)
	{
		if (!InboundArgs.server_battlepass_replaceDayTaskArgs.TryParse(new object[1] { slot }, out var dto, out var _))
		{
			return;
		}
		slot = dto.A0;
		if (!player.IsCharacterData() || SeasonId == SeasonId.Close)
		{
			return;
		}
		BattlePassData battlePassData = player.BattlePassData;
		if (battlePassData == null || battlePassData == null)
		{
			return;
		}
		if (IsMaxLvl(battlePassData.Lvl))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "На максимальном уровне пропуска задания недоступны.", 4000);
			return;
		}
		List<BattlePassTasks> tasksDay = battlePassData.TasksDay;
		if (tasksDay == null || slot < 0 || slot >= tasksDay.Count)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoActiveAwards), 4000);
			return;
		}
		BattlePassTasks slotTask = tasksDay[slot];
		if (slotTask == null)
		{
			return;
		}
		if (BattlePassTask.All((BattlePassTask b) => b.Id != slotTask.Index))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoActiveAwards), 4000);
			return;
		}
		if (slotTask.IsDone)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Выполненное задание нельзя заменить.", 4000);
			return;
		}
		long num = (long)GetReplaceCooldownHoursForTier(GetPremiumTierFromUnlock(battlePassData.PremiumUnlockedUpToLevel)) * 3600L;
		long num2 = ServerTime.NowMskOffset.ToUnixTimeSeconds();
		if (battlePassData.LastDayTaskReplaceUnix > 0 && num2 - battlePassData.LastDayTaskReplaceUnix < num)
		{
			long num3 = num - (num2 - battlePassData.LastDayTaskReplaceUnix);
			long num4 = num3 / 3600;
			long num5 = num3 % 3600 / 60;
			string msg = ((num4 > 0) ? $"Следующая замена любого задания через {num4} ч. {num5} мин." : $"Следующая замена любого задания через {num5} мин.");
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, msg, 5000);
			return;
		}
		HashSet<int> usedIds = new HashSet<int>();
		for (int num6 = 0; num6 < tasksDay.Count; num6++)
		{
			if (num6 != slot)
			{
				usedIds.Add(tasksDay[num6].Index);
			}
		}
		List<BattlePassTask> list = BattlePassTask.Where((BattlePassTask t) => !usedIds.Contains(t.Id) && t.Id != slotTask.Index).ToList();
		if (list.Count == 0)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Нет других заданий для замены.", 5000);
			return;
		}
		BattlePassTask battlePassTask = list[ThreadSafeRandom.Next(0, list.Count)];
		slotTask.Index = battlePassTask.Id;
		slotTask.Count = 0;
		slotTask.IsDone = false;
		slotTask.LastReplaceUnix = num2;
		battlePassData.LastDayTaskReplaceUnix = num2;
		List<ClientbattlepassUpdateTasksA0Item> item = GetTasksDayWeekForClient(player).tasksDay;
		ClientEvents.client_battlepass_updateTasks(player, EventJson.Of(item), "[]");
	}

	public static string GetSerial()
	{
		try
		{
			int num = ThreadSafeRandom.Next(100000, 999999);
			return $"BT{(int)SeasonId}{num}";
		}
		catch (Exception ex)
		{
			Log.Write("GetSerial Exception: " + ex.ToString());
			return $"BT{(int)SeasonId}000000";
		}
	}

	public static void GiveBonus(ExtPlayer player, BattlePassReward award, bool isMessage = true, bool isPremium = false)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			switch (award.Type)
			{
			case BattlePassRewardType.Item:
			case BattlePassRewardType.LuckyPenny:
			{
				int num = Math.Max(1, award.Count);
				ItemId itemId = ((award.Type == BattlePassRewardType.LuckyPenny) ? ItemId.LuckyPenny : ((ItemId)award.ItemId));
				if (itemId == ItemId.LuckyPenny)
				{
					int uuid = characterData.UUID;
					string key = string.Format("bp:penny:s{0}:{1}:{2}:a{3}", (int)SeasonId, uuid, isPremium ? "premium" : "usual", award.Id);
					InventoryDomainService.WarehouseGrantLine[] lines = new InventoryDomainService.WarehouseGrantLine[1]
					{
						new InventoryDomainService.WarehouseGrantLine
						{
							ItemId = ItemId.LuckyPenny,
							Count = num
						}
					};
					EconomyGrants.ScheduleCharacterCredit(key, async (CancellationToken ct) => (await InventoryDomainService.GrantWarehouseAsync(key, "battlepass_penny", uuid, lines).ConfigureAwait(continueOnCapturedContext: false)).Ok);
				}
				else if (CustomDamage.WeaponsHP.ContainsKey((ItemId)award.ItemId))
				{
					NeptuneEvo.Chars.Repository.AddNewItemWarehouse(player, (ItemId)award.ItemId, num, $"{GetSerial()}_{CustomDamage.WeaponsHP[(ItemId)award.ItemId]}");
				}
				else if (BodyArmorCatalog.IsBodyArmor((ItemId)award.ItemId))
				{
					int num2 = 100;
					if (!string.IsNullOrEmpty(award.Data) && int.TryParse(award.Data, out var result))
					{
						num2 = result;
					}
					(ItemId Id, int MaxHp) tuple = BodyArmorCatalog.ResolveWarehouseArmor((ItemId)award.ItemId, num2);
					ItemId item = tuple.Id;
					int item2 = tuple.MaxHp;
					num2 = Math.Clamp(num2, 1, item2);
					for (int num3 = 0; num3 < num; num3++)
					{
						NeptuneEvo.Chars.Repository.AddNewItemWarehouse(player, item, 1, BodyArmorSerial.DonatePack(num2, item2));
					}
					itemId = item;
				}
				else
				{
					NeptuneEvo.Chars.Repository.AddNewItemWarehouse(player, (ItemId)award.ItemId, num, award.Data);
				}
				GameLog.Money("system", $"player({characterData.UUID})", 1L, $"BPGiveBonus({award.ItemId},{award.Data})");
				if (isMessage)
				{
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouGetItemSklad, NeptuneEvo.Chars.Repository.ItemsInfo[itemId].Name), 6000);
				}
				break;
			}
			case BattlePassRewardType.Vip:
			{
				NeptuneEvo.Premium.Repository.PromoGrantResult promoGrantResult = NeptuneEvo.Chars.Repository.UpdateVipStatus(player, award.ItemId, award.Count, logWrite: true, "BonusVIP");
				if (promoGrantResult == NeptuneEvo.Premium.Repository.PromoGrantResult.Applied || promoGrantResult == NeptuneEvo.Premium.Repository.PromoGrantResult.Extended)
				{
					GameLog.Money("system", $"player({characterData.UUID})", 1L, $"BPGiveBonus(VIP,{award.ItemId},{award.Data})");
					if (isMessage)
					{
						PremiumTier tier = NeptuneEvo.Chars.Repository.MapPromoVipToTier(award.ItemId);
						Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouGetVipDays, NeptuneEvo.Premium.Repository.GetTierName(tier), award.Count), 6000);
					}
				}
				break;
			}
			case BattlePassRewardType.Money:
			{
				long num4 = award.Count;
				if (num4 > 0)
				{
					int uUID = characterData.UUID;
					EconomyGrants.EnqueueCharacterCredit($"bp:money:s{(int)SeasonId}:{uUID}:a{award.Id}", "battlepass", "money", uUID, num4, "BPGiveBonus");
				}
				GameLog.Money("system", $"player({characterData.UUID})", award.Count, "BPGiveBonus");
				if (isMessage)
				{
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouWonMoneyAmount, Wallet.Format(award.Count)), 6000);
				}
				break;
			}
			case BattlePassRewardType.Donate:
				UpdateData.TraceCoins(player, award.Count, "BPGiveBonus");
				if (isMessage)
				{
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouWinRb, award.Count), 5000);
				}
				break;
			case BattlePassRewardType.RouletteCase:
				NeptuneEvo.Character.Cases.Repository.Add(player, (byte)award.ItemId, (byte)Math.Max(1, award.Count));
				GameLog.Money("system", $"player({characterData.UUID})", 1L, $"BPGiveBonus(RouletteCase,{award.ItemId},{award.Count})");
				if (isMessage)
				{
					string text = NeptuneEvo.Chars.Repository.RouletteCasesData?.FirstOrDefault((RouletteCaseData c) => c.CaseId == award.ItemId)?.Name ?? "Кейс";
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouGetItemSklad, text), 6000);
				}
				break;
			case BattlePassRewardType.Animation:
				if (!string.IsNullOrEmpty(award.Data))
				{
					if (!Controller.HasAnimation(characterData.UUID, award.Data))
					{
						Controller.AddAnimation(characterData.UUID, award.Data);
						AnimationsManager.UpdatePurchasedAnimations(player);
					}
					GameLog.Money("system", $"player({characterData.UUID})", 1L, "BPGiveBonus(Animation," + award.Data + ")");
					if (isMessage)
					{
						Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, string.IsNullOrEmpty(award.Name) ? "Вы получили анимацию" : ("Вы получили анимацию: " + award.Name), 6000);
					}
				}
				break;
			}
		}
		catch (Exception ex)
		{
			Log.Write("GiveBonus Exception: " + ex.ToString());
		}
	}

	[CustomEvent("server.battlepass.take")]
	public void Take(ExtPlayer player, int index, bool isPrem)
	{
		if (!InboundArgs.server_battlepass_takeArgs.TryParse(new object[2] { index, isPrem }, out var dto, out var _))
		{
			return;
		}
		index = dto.A0;
		isPrem = dto.A1;
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return;
		}
		BattlePassData battlePassData = player.BattlePassData;
		if (battlePassData == null)
		{
			return;
		}
		BattlePassReward battlePassReward = ((!isPrem) ? BattlePassAwards : BattlePassAwardsPremium).FirstOrDefault((BattlePassReward bp) => bp.Id == index && (bp.Gender == BattlePassRewardGender.None || (bp.Gender == BattlePassRewardGender.Man && characterData.Gender) || (bp.Gender == BattlePassRewardGender.Woman && !characterData.Gender)));
		if (battlePassReward != null && (!isPrem || battlePassReward.Id <= battlePassData.PremiumUnlockedUpToLevel))
		{
			if (battlePassReward.Id >= battlePassData.Lvl)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.BpNoLevel), 6000);
				return;
			}
			if (battlePassReward.Type == BattlePassRewardType.None)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantTakeThisItem), 3000);
				return;
			}
			if ((!isPrem && battlePassData.TookReward.Contains(battlePassReward.Id)) || (isPrem && battlePassData.TookRewardPremium.Contains(battlePassReward.Id)))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AlreadyTakeAward), 3000);
				ClientEvents.client_battlepass_takeSuccess(player, JsonConvert.SerializeObject(battlePassData.TookReward), JsonConvert.SerializeObject(battlePassData.TookRewardPremium));
				return;
			}
			using (PlayerSyncLocks.AcquireCharacterLock(characterData.UUID))
			{
				if ((!isPrem && battlePassData.TookReward.Contains(battlePassReward.Id)) || (isPrem && battlePassData.TookRewardPremium.Contains(battlePassReward.Id)))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AlreadyTakeAward), 3000);
					ClientEvents.client_battlepass_takeSuccess(player, JsonConvert.SerializeObject(battlePassData.TookReward), JsonConvert.SerializeObject(battlePassData.TookRewardPremium));
					return;
				}
				if (!isPrem)
				{
					battlePassData.TookReward.Add(battlePassReward.Id);
				}
				else
				{
					battlePassData.TookRewardPremium.Add(battlePassReward.Id);
				}
			}
			GiveBonus(player, battlePassReward, isMessage: true, isPrem);
			ClientEvents.client_battlepass_takeSuccess(player, JsonConvert.SerializeObject(battlePassData.TookReward), JsonConvert.SerializeObject(battlePassData.TookRewardPremium));
		}
		else
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoActiveAwards), 6000);
		}
	}

	private static bool TryTakeAwardsBatch(ExtPlayer player, IEnumerable<BattlePassReward> awards, ICollection<int> tookIds, bool isPremium = false)
	{
		bool result = false;
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return false;
		}
		foreach (BattlePassReward award in awards)
		{
			using (PlayerSyncLocks.AcquireCharacterLock(characterData.UUID))
			{
				if (tookIds.Contains(award.Id))
				{
					continue;
				}
				tookIds.Add(award.Id);
				goto IL_0055;
			}
			IL_0055:
			GiveBonus(player, award, isMessage: false, isPremium);
			result = true;
		}
		return result;
	}

	[CustomEvent("server.battlepass.takeAll")]
	public void TakeAll(ExtPlayer player)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return;
		}
		BattlePassData battlePassData = player.BattlePassData;
		if (battlePassData == null)
		{
			return;
		}
		IEnumerable<BattlePassReward> awards = BattlePassAwards.Where((BattlePassReward pa) => pa.Id < battlePassData.Lvl && !battlePassData.TookReward.Contains(pa.Id) && pa.Type != BattlePassRewardType.None && (pa.Gender == BattlePassRewardGender.None || (pa.Gender == BattlePassRewardGender.Man && characterData.Gender) || (pa.Gender == BattlePassRewardGender.Woman && !characterData.Gender)));
		bool flag = TryTakeAwardsBatch(player, awards, battlePassData.TookReward);
		if (battlePassData.PremiumUnlockedUpToLevel > 0)
		{
			IEnumerable<BattlePassReward> awards2 = BattlePassAwardsPremium.Where((BattlePassReward pa) => pa.Id <= battlePassData.PremiumUnlockedUpToLevel && pa.Id < battlePassData.Lvl && !battlePassData.TookRewardPremium.Contains(pa.Id) && pa.Type != BattlePassRewardType.None && (pa.Gender == BattlePassRewardGender.None || (pa.Gender == BattlePassRewardGender.Man && characterData.Gender) || (pa.Gender == BattlePassRewardGender.Woman && !characterData.Gender)));
			flag = TryTakeAwardsBatch(player, awards2, battlePassData.TookRewardPremium, isPremium: true) | flag;
		}
		if (flag)
		{
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouTakeAllAwards), 3000);
			ClientEvents.client_battlepass_takeSuccess(player, JsonConvert.SerializeObject(battlePassData.TookReward), JsonConvert.SerializeObject(battlePassData.TookRewardPremium));
		}
		else
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoActiveAwards), 7000);
		}
	}

	private static async Task RunRubPurchaseAsync(ExtPlayer player, int priceRub, string msg, Func<bool> applyOnMain)
	{
		bool guarded = priceRub > 0;
		if (guarded && !RubPurchaseInFlight.TryAdd(player.Id, 0))
		{
			return;
		}
		try
		{
			bool flag = priceRub > 0;
			if (flag)
			{
				flag = !(await UpdateData.RubleCoinsTryApplyAsync(player, -priceRub, msg).ConfigureAwait(continueOnCapturedContext: false));
			}
			if (flag)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NetRB), 3000);
			}
			else if (!(await Trigger.RunOnMainThreadAsync(() => Main.SafeEntityExists(player) && applyOnMain(), "RunRubPurchaseAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\BattlePass\\Repository.cs", 913).ConfigureAwait(continueOnCapturedContext: false)) && priceRub > 0)
			{
				await UpdateData.RubleCoinsTryApplyAsync(player, priceRub, "refund_" + msg).ConfigureAwait(continueOnCapturedContext: false);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"BattlePass {msg} Exception: {arg}");
		}
		finally
		{
			if (guarded)
			{
				RubPurchaseInFlight.TryRemove(player.Id, out var _);
			}
		}
	}

	[CustomEvent("server.battlepass.buyPremium")]
	public static void BuyPremiumEvent(ExtPlayer player, bool isBuyDonate = false)
	{
		if (InboundArgs.server_battlepass_buyPremiumArgs.TryParse(new object[1] { isBuyDonate }, out var _, out var _))
		{
			BuyPremium(player, isBuyDonate: false);
		}
	}

	public static void BuyPremium(ExtPlayer player, bool isBuyDonate)
	{
		AccountData accountData = player.GetAccountData();
		if (accountData == null)
		{
			return;
		}
		BattlePassData battlePassData = player.BattlePassData;
		if (battlePassData == null)
		{
			return;
		}
		if (battlePassData.IsPremium)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AlreadyHaveBp), 3000);
			return;
		}
		if (DonatePack.IsDonate(player))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PaymetnLoad), 5000);
			return;
		}
		if (!isBuyDonate && accountData.RubleCoins < PricePremiumRub)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NetRB), 3000);
			return;
		}
		RunRubPurchaseAsync(player, (!isBuyDonate) ? PricePremiumRub : 0, "BPBuyPremium", () =>
		{
			BattlePassData battlePassData2 = player.BattlePassData;
			if (battlePassData2 == null || battlePassData2.IsPremium)
			{
				return false;
			}
			battlePassData2.IsPremium = true;
			NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(player, 101, LangFunc.GetText(LangType.Ru, DataName.YouBuyBp), ServerTime.NowMsk);
			ClientEvents.client_battlepass_buyPremiumSuccess(player);
			return true;
		});
	}

	private static int GetPriceForTier(int currentPremiumUnlockedUpToLevel, int tierIndex)
	{
		switch (tierIndex)
		{
		case 0:
			return PremiumTierPricesRub[0];
		case 1:
			if (currentPremiumUnlockedUpToLevel >= 40)
			{
				return PremiumTierPricesRub[1] - PremiumTierPricesRub[0];
			}
			return PremiumTierPricesRub[1];
		case 2:
			if (currentPremiumUnlockedUpToLevel < 40)
			{
				return PremiumTierPricesRub[2];
			}
			if (currentPremiumUnlockedUpToLevel < 75)
			{
				return PremiumTierPricesRub[2] - PremiumTierPricesRub[0];
			}
			return PremiumTierPricesRub[2] - PremiumTierPricesRub[1];
		default:
			return PremiumTierPricesRub[tierIndex];
		}
	}

	[CustomEvent("server.battlepass.buyPremiumTier")]
	public void BuyPremiumTier(ExtPlayer player, int tierIndex, int paymentType)
	{
		if (!InboundArgs.server_battlepass_buyPremiumTierArgs.TryParse(new object[2] { tierIndex, paymentType }, out var dto, out var _))
		{
			return;
		}
		tierIndex = dto.A0;
		paymentType = dto.A1;
		AccountData accountData = player.GetAccountData();
		if (accountData == null)
		{
			return;
		}
		if (tierIndex < 0 || tierIndex >= PremiumTierCaps.Length)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoActiveAwards), 3000);
			return;
		}
		BattlePassData battlePassData = player.BattlePassData;
		if (battlePassData == null)
		{
			return;
		}
		int cap = PremiumTierCaps[tierIndex];
		if (battlePassData.PremiumUnlockedUpToLevel >= cap)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AlreadyTakeAward), 3000);
			return;
		}
		if (paymentType == 1)
		{
			DonatePack.IsDonate(player);
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PaymetnLoad), 5000);
			return;
		}
		int priceForTier = GetPriceForTier(battlePassData.PremiumUnlockedUpToLevel, tierIndex);
		if (accountData.RubleCoins < priceForTier)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NetRB), 3000);
			return;
		}
		int unlockedBefore = battlePassData.PremiumUnlockedUpToLevel;
		RunRubPurchaseAsync(player, priceForTier, $"BPBuyPremiumTier({cap})", () =>
		{
			BattlePassData battlePassData2 = player.BattlePassData;
			if (battlePassData2 == null || battlePassData2.PremiumUnlockedUpToLevel != unlockedBefore)
			{
				return false;
			}
			battlePassData2.PremiumUnlockedUpToLevel = Math.Max(battlePassData2.PremiumUnlockedUpToLevel, cap);
			if (!battlePassData2.IsPremium)
			{
				battlePassData2.IsPremium = true;
			}
			NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(player, 101, LangFunc.GetText(LangType.Ru, DataName.YouBuyBp), ServerTime.NowMsk);
			ClientEvents.client_battlepass_buyPremiumTierSuccess(player, battlePassData2.PremiumUnlockedUpToLevel);
			return true;
		});
	}

	public static bool GiveKingStart(ExtPlayer player)
	{
		if (player == null || !player.IsCharacterData())
		{
			return false;
		}
		CharacterData? characterData = player.GetCharacterData();
		AccountData accountData = player.GetAccountData();
		if (characterData == null || accountData == null)
		{
			return false;
		}
		BattlePassData battlePassData = player.BattlePassData;
		if (battlePassData == null || battlePassData.KingStartBought)
		{
			return false;
		}
		battlePassData.KingStartBought = true;
		AddExp(player, 300000);
		NeptuneEvo.Chars.Repository.AddNewItemWarehouse(player, ItemId.CarCoupon, 1, "turbor");
		GameLog.AccountLog((accountData.AccountId > 0) ? new long?(accountData.AccountId) : ((long?)null), accountData.HWID ?? string.Empty, accountData.IP ?? string.Empty, accountData.SocialClub ?? string.Empty, $"BPKingStart({300000})");
		Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouGetItemSklad, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.CarCoupon].Name ?? string.Empty), 6000);
		BattlePassData battlePassData2 = player.BattlePassData;
		if (battlePassData2 == null)
		{
			return true;
		}
		ClientEvents.client_battlepass_buyKingStartSuccess(player);
		ClientEvents.client_battlepass_updateLvlAndExp(player, battlePassData2.Lvl, battlePassData2.Exp, IsMaxLvl(battlePassData2.Lvl));
		return true;
	}

	public static void GiveExpPack(ExtPlayer player, int packIndex)
	{
		if (player == null || !player.IsCharacterData() || packIndex < 0 || packIndex >= ExpPackExp.Length)
		{
			return;
		}
		CharacterData? characterData = player.GetCharacterData();
		AccountData accountData = player.GetAccountData();
		if (characterData != null && accountData != null)
		{
			int num = ExpPackExp[packIndex];
			AddExp(player, num);
			GameLog.AccountLog((accountData.AccountId > 0) ? new long?(accountData.AccountId) : ((long?)null), accountData.HWID ?? string.Empty, accountData.IP ?? string.Empty, accountData.SocialClub ?? string.Empty, $"BPExpPack({packIndex},{num})");
			BattlePassData battlePassData = player.BattlePassData;
			if (battlePassData != null)
			{
				ClientEvents.client_battlepass_updateLvlAndExp(player, battlePassData.Lvl, battlePassData.Exp, IsMaxLvl(battlePassData.Lvl));
			}
		}
	}

	[CustomEvent("server.battlepass.buyKingStart")]
	public void BuyKingStart(ExtPlayer player)
	{
		if (player == null || !player.IsCharacterData() || SeasonId == SeasonId.Close)
		{
			return;
		}
		AccountData accountData = player.GetAccountData();
		if (accountData == null)
		{
			return;
		}
		BattlePassData battlePassData = player.BattlePassData;
		if (battlePassData == null)
		{
			return;
		}
		if (battlePassData == null || battlePassData.KingStartBought)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AlreadyTakeAward), 3000);
			return;
		}
		if (accountData.RubleCoins < 10000)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно рублёвого баланса", 3000);
			return;
		}
		RunRubPurchaseAsync(player, 10000, "BPKingStart", () => GiveKingStart(player));
	}

	[CustomEvent("server.battlepass.buyExpPack")]
	public void BuyExpPack(ExtPlayer player, int packIndex)
	{
		if (!InboundArgs.server_battlepass_buyExpPackArgs.TryParse(new object[1] { packIndex }, out var dto, out var _))
		{
			return;
		}
		packIndex = dto.A0;
		if (player == null || !player.IsCharacterData() || SeasonId == SeasonId.Close)
		{
			return;
		}
		if (packIndex < 0 || packIndex >= ExpPackPriceRub.Length)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoActiveAwards), 3000);
			return;
		}
		AccountData accountData = player.GetAccountData();
		if (accountData == null)
		{
			return;
		}
		int num = ExpPackPriceRub[packIndex];
		if (accountData.RubleCoins < num)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно рублёвого баланса", 3000);
			return;
		}
		RunRubPurchaseAsync(player, num, "BPExpPack", () =>
		{
			GiveExpPack(player, packIndex);
			ClientEvents.client_battlepass_buyExpPackSuccess(player);
			return true;
		});
	}

	private static int GetExpRequiredForLevel(int level)
	{
		if (level < 1)
		{
			return 300;
		}
		return 300 + (level - 1) * 220;
	}

	public static void AddExp(ExtPlayer player, int exp)
	{
		if (player == null)
		{
			return;
		}
		BattlePassData battlePassData = player.BattlePassData;
		if (battlePassData == null)
		{
			return;
		}
		battlePassData.Exp += exp;
		int lvl = battlePassData.Lvl;
		while (!IsMaxLvl(battlePassData.Lvl) && battlePassData.Exp >= GetExpRequiredForLevel(battlePassData.Lvl + 1))
		{
			int expRequiredForLevel = GetExpRequiredForLevel(battlePassData.Lvl + 1);
			battlePassData.Exp -= expRequiredForLevel;
			AddLvl(player, 1, logEvent: false);
		}
		if (battlePassData.Lvl > lvl)
		{
			AccountData accountData = player.GetAccountData();
			if (accountData != null)
			{
				GameLog.AccountLog((accountData.AccountId > 0) ? new long?(accountData.AccountId) : ((long?)null), accountData.HWID ?? string.Empty, accountData.IP ?? string.Empty, accountData.SocialClub ?? string.Empty, $"BattlePassLvlUp({lvl}->{battlePassData.Lvl})");
			}
		}
	}

	public static IReadOnlyList<BattlePassTask> CapturePayDayTasks()
	{
		return BattlePassTask.Where((BattlePassTask task) => task.Id == 60 || task.Id == 158).ToArray();
	}

	public static BattlePassTask? CaptureSmsTask()
	{
		return BattlePassTask.FirstOrDefault((BattlePassTask task) => task.Id == 77);
	}

	public static bool IsMaxLvl(int lvl)
	{
		return lvl >= MaxLvl;
	}

	public static void AddLvl(ExtPlayer player, int lvl = 1, bool logEvent = true)
	{
		AccountData accountData = player.GetAccountData();
		if (accountData == null)
		{
			return;
		}
		BattlePassData battlePassData = player.BattlePassData;
		if (battlePassData != null)
		{
			battlePassData.Lvl += lvl;
			if (logEvent)
			{
				GameLog.AccountLog((accountData.AccountId > 0) ? new long?(accountData.AccountId) : ((long?)null), accountData.HWID ?? string.Empty, accountData.IP ?? string.Empty, accountData.SocialClub ?? string.Empty, $"BattlePassLvlUp({battlePassData.Lvl})");
			}
			if (IsMaxLvl(battlePassData.Lvl))
			{
				battlePassData.Lvl = MaxLvl;
				battlePassData.Exp = 0;
				battlePassData.TasksDay.Clear();
				battlePassData.TasksWeek.Clear();
			}
		}
	}
}
