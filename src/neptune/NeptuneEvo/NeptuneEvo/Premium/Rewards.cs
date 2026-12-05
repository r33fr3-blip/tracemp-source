using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Localization;
using NeptuneEvo.Accounts;
using NeptuneEvo.BattlePass;
using NeptuneEvo.BattlePass.Models;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Cases;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Players.Phone.Messages;
using NeptuneEvo.Utils;
using Redage.SDK;

namespace NeptuneEvo.Premium;

public static class Rewards
{
	private static readonly nLog Log = new nLog("Premium.Rewards");

	public static void ProcessHourlyTc(ExtPlayer player)
	{
		if (!Main.PremiumSettings.Enabled)
		{
			return;
		}
		CharacterData characterData = player.GetCharacterData();
		SessionData sessionData = player.GetSessionData();
		if (characterData == null || sessionData == null)
		{
			return;
		}
		PremiumBenefits benefits = PremiumConfig.GetBenefits(characterData);
		if (benefits.Tier == PremiumTier.None || benefits.HourlyTc <= 0 || sessionData.AfkData.IsAfk || characterData.LastHourMin < 15)
		{
			return;
		}
		DateTime nowMsk = ServerTime.NowMsk;
		if (characterData.PremiumLastTcHour.HasValue && (nowMsk - characterData.PremiumLastTcHour.Value).TotalMinutes < (double)Main.PremiumSettings.HourlyTcTickMinutes)
		{
			return;
		}
		string hourKey = $"premium:hourly:{characterData.UUID}:{nowMsk:yyyyMMddHH}";
		if (DurableWorkRegistry.IsTerminal(hourKey) || DurableWorkRegistry.IsInFlight(hourKey))
		{
			return;
		}
		DateTime? previousStamp = characterData.PremiumLastTcHour;
		characterData.PremiumLastTcHour = nowMsk;
		string login = player.GetAccountData()?.Login;
		if (string.IsNullOrEmpty(login))
		{
			characterData.PremiumLastTcHour = previousStamp;
			return;
		}
		int amount = benefits.HourlyTc;
		int uuid = characterData.UUID;
		int playerId = player.Value;
		int generation = sessionData.SessionGeneration;
		if (!DurableWorkRegistry.Enqueue(hourKey, async (CancellationToken ct) =>
		{
			ExtPlayer onlineForApply = null;
			await Trigger.RunOnMainThreadAsync(() =>
			{
				if (Trigger.TryGetPlayerGeneration(playerId, generation, out ExtPlayer player2) && player2.GetUUID() == uuid)
				{
					onlineForApply = player2;
				}
			}, "ProcessHourlyTc", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Premium\\Rewards.cs", 68).ConfigureAwait(continueOnCapturedContext: false);
			bool ok = await EconomyTraceCoins.TryApplyByLoginAsync(hourKey, "premium", "hourly_tc", login, amount, onlineForApply).ConfigureAwait(continueOnCapturedContext: false);
			await Trigger.RunOnMainThreadAsync(() =>
			{
				if (Trigger.TryGetPlayerGeneration(playerId, generation, out ExtPlayer player2))
				{
					CharacterData characterData2 = player2.GetCharacterData();
					if (characterData2 != null && characterData2.UUID == uuid)
					{
						if (!ok)
						{
							characterData2.PremiumLastTcHour = previousStamp;
						}
						else
						{
							AccountCurrencyEngine.SyncOnlineFromDb(player2, AccountCurrency.TraceCoins);
							Repository.SavePremium(player2);
						}
					}
				}
			}, "ProcessHourlyTc", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Premium\\Rewards.cs", 77).ConfigureAwait(continueOnCapturedContext: false);
			return ok;
		}))
		{
			characterData.PremiumLastTcHour = previousStamp;
		}
	}

	public static void ProcessFiveHourTcBonus(ExtPlayer player)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData?.Time == null)
		{
			return;
		}
		int fiveHourProgressMinutes = Main.PremiumSettings.FiveHourProgressMinutes;
		if (characterData.Time.TodayTime < fiveHourProgressMinutes)
		{
			return;
		}
		int amount = Main.PremiumSettings.FiveHourTcBase;
		int bpExp = Main.PremiumSettings.FiveHourBpExpBase;
		string login = player.GetAccountData()?.Login;
		if (string.IsNullOrEmpty(login))
		{
			return;
		}
		string arg = $"{characterData.Time.Year:D4}{characterData.Time.Month:D2}{characterData.Time.Day:D2}";
		string opKey = $"premium:fivehour:{characterData.UUID}:{arg}";
		int uuid = characterData.UUID;
		int playerId = player.Value;
		int generation = player.GetSessionData()?.SessionGeneration ?? 0;
		DurableWorkRegistry.Enqueue(opKey, async (CancellationToken ct) =>
		{
			_ = 1;
			try
			{
				if (!(await EconomyTraceCoins.TryApplyByLoginAsync(opKey, "premium", "fivehour_tc", login, amount).ConfigureAwait(continueOnCapturedContext: false)))
				{
					return false;
				}
				await Trigger.RunOnMainThreadAsync(() =>
				{
					if (Trigger.TryGetPlayerGeneration(playerId, generation, out ExtPlayer player2) && player2.GetUUID() == uuid)
					{
						AccountCurrencyEngine.SyncOnlineFromDb(player2, AccountCurrency.TraceCoins);
						CharacterData characterData2 = player2.GetCharacterData();
						if (characterData2?.Achievements != null && characterData2.Achievements.Count > 3 && characterData2.Achievements[3])
						{
							SyncFiveHourTcHud(player2);
						}
						else
						{
							ApplyFiveHourUi(player2, amount, bpExp);
						}
					}
				}, "ProcessFiveHourTcBonus", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Premium\\Rewards.cs", 129).ConfigureAwait(continueOnCapturedContext: false);
				return true;
			}
			catch (Exception arg2)
			{
				Log.Write($"ProcessFiveHourTcBonus Exception: {arg2}", nLog.Type.Error);
				return false;
			}
		});
	}

	private static void ApplyFiveHourUi(ExtPlayer player, int amount, int bpExp)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return;
		}
		NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(player, 101, LangFunc.GetText(LangType.Ru, DataName.BonusEverdayOnline, 5, amount), ServerTime.NowMsk);
		EventSys.SendCoolMsg(player, "Система", "Награда за онлайн", LangFunc.GetText(LangType.Ru, DataName.BonusEverdayOnline, 5, amount) ?? "", "", 10000);
		while (characterData.Achievements.Count <= 3)
		{
			characterData.Achievements.Add(item: false);
		}
		if (!characterData.Achievements[3])
		{
			characterData.Achievements[3] = true;
			Notify.Send(player, NotifyType.Alert, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.TCBonus1), 30000);
			Notify.SendToKey(player, NotifyType.Alert, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.TCBonus2), 30000, 21);
		}
		if (bpExp > 0)
		{
			NeptuneEvo.BattlePass.Repository.AddExp(player, bpExp);
			BattlePassData battlePassData = player.BattlePassData;
			if (battlePassData != null)
			{
				ClientEvents.client_battlepass_updateLvlAndExp(player, battlePassData.Lvl, battlePassData.Exp, NeptuneEvo.BattlePass.Repository.IsMaxLvl(battlePassData.Lvl));
			}
		}
		SyncFiveHourTcHud(player);
	}

	public static int GetFiveHourTcRemainingMinutes(CharacterData characterData)
	{
		if (characterData?.Time == null)
		{
			return 0;
		}
		return Math.Max(0, Main.PremiumSettings.FiveHourProgressMinutes - characterData.Time.TodayTime);
	}

	public static void SyncFiveHourTcHud(ExtPlayer player)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData != null)
		{
			ClientEvents.client_Hud_CoinsTime(player, new
			{
				remainingMinutes = GetFiveHourTcRemainingMinutes(characterData),
				totalMinutes = Main.PremiumSettings.FiveHourProgressMinutes,
				coins = Main.PremiumSettings.FiveHourTcBase,
				bpExp = Main.PremiumSettings.FiveHourBpExpBase,
				received = (characterData.Achievements.Count > 3 && characterData.Achievements[3])
			});
		}
	}

	public static void ProcessDailyCases(ExtPlayer player)
	{
		if (!Main.PremiumSettings.Enabled)
		{
			return;
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null || characterData.Time == null)
		{
			return;
		}
		PremiumBenefits benefits = PremiumConfig.GetBenefits(characterData);
		if (benefits.Tier != PremiumTier.None && characterData.Time.TodayActiveMinutes >= Main.PremiumSettings.DailyActiveMinutesForCase && characterData.PremiumDailyCaseDay != characterData.Time.Day && (benefits.DailyRegularCase || benefits.DailyCarCase))
		{
			int day = characterData.Time.Day;
			bool grantRegular = benefits.DailyRegularCase;
			bool grantCar = benefits.DailyCarCase;
			int? regularCaseId = (grantRegular ? ResolveRegularCaseId() : ((int?)null));
			int? carCaseId = (grantCar ? ResolveCarCaseId() : ((int?)null));
			int premiumDailyCaseDay = characterData.PremiumDailyCaseDay;
			characterData.PremiumDailyCaseDay = day;
			Repository.SavePremium(player);
			int uuid = characterData.UUID;
			int playerId = player.Value;
			int generation = player.GetSessionData()?.SessionGeneration ?? 0;
			if (!DurableWorkRegistry.Enqueue($"premium:dailycases:{uuid}:{day}", async (CancellationToken ct) =>
			{
				_ = 1;
				try
				{
					bool flag = true;
					if (grantRegular)
					{
						string opKey = $"premium:dailycase:{uuid}:{day}:regular";
						bool flag2 = flag;
						flag = flag2 & await GrantCaseIdempotentAsync(uuid, playerId, generation, regularCaseId, "Обычный кейс", opKey).ConfigureAwait(continueOnCapturedContext: false);
					}
					if (grantCar)
					{
						string opKey2 = $"premium:dailycase:{uuid}:{day}:car";
						bool flag2 = flag;
						flag = flag2 & await GrantCaseIdempotentAsync(uuid, playerId, generation, carCaseId, "Автомобильный кейс", opKey2).ConfigureAwait(continueOnCapturedContext: false);
					}
					return flag;
				}
				catch (Exception arg)
				{
					Log.Write($"ProcessDailyCases Exception: {arg}", nLog.Type.Error);
					return false;
				}
			}))
			{
				characterData.PremiumDailyCaseDay = premiumDailyCaseDay;
				Repository.SavePremium(player);
			}
		}
	}

	private static async Task<bool> GrantCaseIdempotentAsync(int uuid, int playerId, long generation, int? caseId, string label, string opKey)
	{
		if (!caseId.HasValue)
		{
			Log.Write("Daily case not configured: " + label, nLog.Type.Error);
			return false;
		}
		byte caseByte = (byte)caseId.Value;
		(bool Ok, bool Added) result = await NeptuneEvo.Character.Cases.Repository.AddByUuidIdempotentAsync(opKey, uuid, caseByte, 1, "premium", "daily_case").ConfigureAwait(continueOnCapturedContext: false);
		if (!result.Ok)
		{
			return false;
		}
		await Trigger.RunOnMainThreadAsync(() =>
		{
			if (Trigger.TryGetPlayerGeneration(playerId, generation, out ExtPlayer player))
			{
				CharacterData characterData = player.GetCharacterData();
				if (characterData != null && characterData.UUID == uuid)
				{
					if (result.Added)
					{
						characterData.CasesData.Cases.TryGetValue(caseByte, out var value);
						if (value < byte.MaxValue)
						{
							characterData.CasesData.Cases[caseByte] = (byte)(value + 1);
						}
						NeptuneEvo.Character.Cases.Repository.Init(player, characterData.CasesData);
					}
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Ежедневный кейс: " + label, 5000);
				}
			}
		}, "GrantCaseIdempotentAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Premium\\Rewards.cs", 304).ConfigureAwait(continueOnCapturedContext: false);
		return true;
	}

	private static async Task GrantCaseAsync(ExtPlayer player, int? caseId, string label)
	{
		SessionData sessionData = player.GetSessionData();
		await GrantCaseIdempotentAsync(player.GetUUID(), player.Value, sessionData?.SessionGeneration ?? 0, caseId, label, $"premium:dailycase:legacy:{player.GetUUID()}:{caseId}:{label}").ConfigureAwait(continueOnCapturedContext: false);
	}

	private static int? ResolveRegularCaseId()
	{
		return NeptuneEvo.Chars.Repository.RouletteCasesData?.FirstOrDefault((RouletteCaseData c) => c != null && (string.Equals(c.Name, "Обычный кейс", StringComparison.OrdinalIgnoreCase) || string.Equals(c.Name, "Стандартный кейс", StringComparison.OrdinalIgnoreCase)))?.CaseId;
	}

	private static int? ResolveCarCaseId()
	{
		return NeptuneEvo.Chars.Repository.RouletteCasesData?.FirstOrDefault((RouletteCaseData c) => c != null && (string.Equals(c.Name, "Премиум Автомобильный кейс", StringComparison.OrdinalIgnoreCase) || string.Equals(c.Name, "Автомобильный кейс", StringComparison.OrdinalIgnoreCase) || string.Equals(c.Name, "Премиум Кейс", StringComparison.OrdinalIgnoreCase)))?.CaseId;
	}
}
