using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Database;
using LinqToDB;
using Localization;
using MySqlConnector;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Character.Save;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using NeptuneEvo.NewCasino;
using NeptuneEvo.Utils;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Premium;

public static class Repository
{
	public enum PromoGrantResult
	{
		Applied,
		Extended,
		SkippedLower,
		Invalid
	}

	private static readonly nLog Log = new nLog("Premium.Repository");

	private static readonly ConcurrentDictionary<int, (int maxHouse, int maxBiz)> MaxSlotsCache = new ConcurrentDictionary<int, (int, int)>();

	public static PremiumTier GetTier(ExtPlayer player)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null || !PremiumConfig.IsActive(characterData))
		{
			return PremiumTier.None;
		}
		return (PremiumTier)characterData.PremiumTier;
	}

	public static PremiumBenefits GetBenefits(ExtPlayer player)
	{
		return PremiumConfig.GetBenefits(player.GetCharacterData());
	}

	public static int GetLegacyTierIndex(ExtPlayer player)
	{
		return (int)GetTier(player);
	}

	public static int GetMaxCarsWithoutHouse(ExtPlayer player)
	{
		return GetBenefits(player).MaxCarsWithoutHouse;
	}

	public static int GetMaxHouseSlots(ExtPlayer player)
	{
		PremiumBenefits benefits = GetBenefits(player);
		return PremiumConfig.Settings.BaseHouseSlots + benefits.ExtraHouseSlots;
	}

	public static int GetMaxBusinessSlots(ExtPlayer player)
	{
		PremiumBenefits benefits = GetBenefits(player);
		return PremiumConfig.Settings.BaseBusinessSlots + benefits.ExtraBusinessSlots;
	}

	public static MaxSlotsSnapshot GetMaxSlotsSnapshot(ExtPlayer player)
	{
		if (player == null || !player.IsCharacterData())
		{
			return MaxSlotsSnapshot.UnknownBase();
		}
		return MaxSlotsSnapshot.Known(GetMaxHouseSlots(player), GetMaxBusinessSlots(player));
	}

	public static (int maxHouse, int maxBiz) ComputeMaxSlots(byte premiumTier, DateTime? premiumUntil)
	{
		PremiumTier tier = PremiumTier.None;
		if (premiumUntil.HasValue && premiumUntil > ServerTime.NowMsk)
		{
			tier = (PremiumTier)premiumTier;
		}
		PremiumBenefits benefits = PremiumConfig.GetBenefits(tier);
		return (maxHouse: PremiumConfig.Settings.BaseHouseSlots + benefits.ExtraHouseSlots, maxBiz: PremiumConfig.Settings.BaseBusinessSlots + benefits.ExtraBusinessSlots);
	}

	public static void WarmMaxSlotsCache(int uuid, (int maxHouse, int maxBiz) slots)
	{
		if (uuid > 0)
		{
			MaxSlotsCache[uuid] = slots;
		}
	}

	public static void WarmMaxSlotsCache(IEnumerable<(int uuid, byte premiumTier, DateTime? premiumUntil)> rows)
	{
		if (rows == null)
		{
			return;
		}
		foreach (var row in rows)
		{
			WarmMaxSlotsCache(row.uuid, ComputeMaxSlots(row.premiumTier, row.premiumUntil));
		}
	}

	public static void ClearMaxSlotsCache(int uuid)
	{
		if (uuid > 0)
		{
			MaxSlotsCache.TryRemove(uuid, out (int, int) _);
		}
	}

	public static MaxSlotsSnapshot GetMaxSlotsSnapshot(int uuid)
	{
		ExtPlayer playerByUUID = Main.GetPlayerByUUID(uuid);
		if (playerByUUID != null && playerByUUID.IsCharacterData())
		{
			return MaxSlotsSnapshot.Known(GetMaxHouseSlots(playerByUUID), GetMaxBusinessSlots(playerByUUID));
		}
		if (MaxSlotsCache.TryGetValue(uuid, out (int, int) value))
		{
			return MaxSlotsSnapshot.Known(value.Item1, value.Item2);
		}
		return MaxSlotsSnapshot.UnknownBase();
	}

	public static (int maxHouse, int maxBiz) GetMaxSlotsForUuid(int uuid)
	{
		return GetMaxSlotsSnapshot(uuid).AsTuple();
	}

	public static async Task<MaxSlotsSnapshot> GetMaxSlotsSnapshotAsync(int uuid)
	{
		MaxSlotsSnapshot maxSlotsSnapshot = GetMaxSlotsSnapshot(uuid);
		if (maxSlotsSnapshot.IsKnown)
		{
			return maxSlotsSnapshot;
		}
		(int, int) tuple = await GetMaxSlotsFromDb(uuid).ConfigureAwait(continueOnCapturedContext: false);
		return MaxSlotsSnapshot.Known(tuple.Item1, tuple.Item2);
	}

	public static async Task<(int maxHouse, int maxBiz)> GetMaxSlotsFromDb(int uuid)
	{
		(int maxHouse, int maxBiz) result;
		await using (ServerBD db = ServerDb.OpenMain())
		{
			var anon = await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(from c in db.Characters
				where c.Uuid == uuid
				select new { c.PremiumTier, c.PremiumUntil });
			if (anon == null)
			{
				(int, int) tuple = (PremiumConfig.Settings.BaseHouseSlots, PremiumConfig.Settings.BaseBusinessSlots);
				WarmMaxSlotsCache(uuid, tuple);
				result = tuple;
			}
			else
			{
				(int, int) tuple2 = ComputeMaxSlots((byte)anon.PremiumTier, anon.PremiumUntil);
				WarmMaxSlotsCache(uuid, tuple2);
				result = tuple2;
			}
		}
		return result;
	}

	public static async Task WarmMaxSlotsCacheFromDb(IEnumerable<int> uuids)
	{
		List<int> idList = ((uuids != null) ? uuids.Where((int u) => u > 0).Distinct().ToList() : null);
		if (idList == null || idList.Count == 0)
		{
			return;
		}
		await using ServerBD db = ServerDb.OpenMain();
		foreach (var item in await LinqToDBAsyncCompatibility.ToListAsync(from c in db.Characters
			where idList.Contains(c.Uuid)
			select new { c.Uuid, c.PremiumTier, c.PremiumUntil }))
		{
			WarmMaxSlotsCache(item.Uuid, ComputeMaxSlots((byte)item.PremiumTier, item.PremiumUntil));
		}
	}

	public static int GetTaxPrepayDays(ExtPlayer player)
	{
		return GetBenefits(player).TaxPrepayDays;
	}

	public static void Grant(ExtPlayer player, PremiumTier tier, int days)
	{
		if (tier != PremiumTier.None && days > 0)
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				characterData.PremiumTier = (byte)tier;
				characterData.PremiumUntil = ServerTime.NowMsk.AddDays(days);
				characterData.PremiumLastTcHour = null;
				ClearMaxSlotsCache(characterData.UUID);
				SyncClient(player);
				SavePremium(player);
				PropertyOverflowService.OnPremiumRenewed(player);
				string arg = BuildBenefitsSummary(PremiumConfig.GetBenefits(tier));
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PremiumGranted, GetTierName(tier), days), 5000);
				EventSys.SendCoolMsg(player, "Премиум статус", GetTierName(tier), $"Активен {days} дн. Бонусы: {arg}", "", 8000);
			}
		}
	}

	private static string BuildBenefitsSummary(PremiumBenefits benefits)
	{
		List<string> list = new List<string>();
		if (benefits.ChooseDeathSpawn)
		{
			list.Add("выбор места возрождения");
		}
		if (benefits.HourlyTc > 0)
		{
			list.Add($"TC/ч {benefits.HourlyTc}");
		}
		if (benefits.PayDayMultiplier > 1f)
		{
			list.Add($"PayDay x{benefits.PayDayMultiplier:0.##}");
		}
		if (benefits.FiveHourTcBonus > 0)
		{
			list.Add($"5ч TC {benefits.FiveHourTcBonus}");
		}
		if (benefits.MaxCarsWithoutHouse > 1)
		{
			list.Add($"авто {benefits.MaxCarsWithoutHouse}");
		}
		if (benefits.TaxPrepayDays > PremiumConfig.Settings.BaseTaxPrepayDays)
		{
			list.Add($"налог {benefits.TaxPrepayDays}д");
		}
		if (list.Count <= 0)
		{
			return "стандартные бонусы tier";
		}
		return string.Join(", ", list);
	}

	public static void Grant(CharacterData characterData, PremiumTier tier, int days)
	{
		if (characterData != null && tier != PremiumTier.None && days > 0)
		{
			characterData.PremiumTier = (byte)tier;
			characterData.PremiumUntil = ServerTime.NowMsk.AddDays(days);
			characterData.PremiumLastTcHour = null;
			ClearMaxSlotsCache(characterData.UUID);
			ExtPlayer playerByUUID = Main.GetPlayerByUUID(characterData.UUID);
			if (playerByUUID != null)
			{
				SyncClient(playerByUUID);
			}
		}
	}

	public static (byte Tier, DateTime? Until, PromoGrantResult Result) ComputePromoGrant(byte currentTier, DateTime? currentUntil, PremiumTier rewardTier, int days)
	{
		if (rewardTier == PremiumTier.None || days <= 0)
		{
			return (Tier: currentTier, Until: currentUntil, Result: PromoGrantResult.Invalid);
		}
		DateTime nowMsk = ServerTime.NowMsk;
		PremiumTier premiumTier = (PremiumTier)((currentTier > 0 && currentUntil.HasValue && currentUntil.Value > nowMsk) ? currentTier : 0);
		if (premiumTier == PremiumTier.None)
		{
			return (Tier: (byte)rewardTier, Until: nowMsk.AddDays(days), Result: PromoGrantResult.Applied);
		}
		if ((int)rewardTier > (int)premiumTier)
		{
			return (Tier: (byte)rewardTier, Until: nowMsk.AddDays(days), Result: PromoGrantResult.Applied);
		}
		if (rewardTier == premiumTier && currentUntil.HasValue)
		{
			return (Tier: currentTier, Until: ((currentUntil.Value > nowMsk) ? currentUntil.Value : nowMsk).AddDays(days), Result: PromoGrantResult.Extended);
		}
		return (Tier: currentTier, Until: currentUntil, Result: PromoGrantResult.SkippedLower);
	}

	public static PromoGrantResult ApplyPromoGrant(ExtPlayer player, PremiumTier rewardTier, int days, string logPrefix = "bonusVIP", bool sendNotify = true)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null || rewardTier == PremiumTier.None || days <= 0)
		{
			return PromoGrantResult.Invalid;
		}
		var (premiumTier, premiumUntil, promoGrantResult) = ComputePromoGrant(characterData.PremiumTier, characterData.PremiumUntil, rewardTier, days);
		switch (promoGrantResult)
		{
		case PromoGrantResult.Applied:
			characterData.PremiumTier = premiumTier;
			characterData.PremiumUntil = premiumUntil;
			characterData.PremiumLastTcHour = null;
			ClearMaxSlotsCache(characterData.UUID);
			SyncClient(player);
			SavePremium(player);
			PropertyOverflowService.OnPremiumRenewed(player);
			if (sendNotify)
			{
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PremiumGranted, GetTierName(rewardTier), days), 5000);
			}
			GameLog.Money("system", $"player({characterData.UUID})", 0L, $"{logPrefix}({(int)rewardTier}lvl, {days}d)");
			break;
		case PromoGrantResult.Extended:
			characterData.PremiumUntil = premiumUntil;
			ClearMaxSlotsCache(characterData.UUID);
			SyncClient(player);
			SavePremium(player);
			PropertyOverflowService.OnPremiumRenewed(player);
			if (sendNotify)
			{
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PremiumExtended, GetTierName(rewardTier), days), 5000);
			}
			GameLog.Money("system", $"player({characterData.UUID})", 0L, $"{logPrefix}({(int)rewardTier}lvl, +{days}d)");
			break;
		case PromoGrantResult.SkippedLower:
			if (sendNotify)
			{
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PremiumAlreadyHigher), 5000);
			}
			break;
		}
		return promoGrantResult;
	}

	public static int GetEmsHealAmount(ExtPlayer player)
	{
		int emsSpawnHp = GetBenefits(player).EmsSpawnHp;
		if (emsSpawnHp >= 100)
		{
			return 3;
		}
		if (emsSpawnHp >= 60)
		{
			return 2;
		}
		return 1;
	}

	public static void CheckExpiry(ExtPlayer player)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData != null && characterData.PremiumTier != 0 && characterData.PremiumUntil.HasValue && characterData.PremiumUntil.Value <= ServerTime.NowMsk)
		{
			characterData.PremiumTier = 0;
			characterData.PremiumUntil = null;
			characterData.PremiumLastTcHour = null;
			ClearMaxSlotsCache(characterData.UUID);
			SyncClient(player);
			SavePremium(player);
			Notify.Send(player, NotifyType.Alert, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VipIsOver), 3000);
			PropertyOverflowService.OnPremiumExpired(player);
		}
	}

	public static void SavePremiumPropertyGrace(ExtPlayer player)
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
					await db.Characters.Where((Characters v) => v.Uuid == characterData.UUID).Set((Characters v) => v.PremiumPropertyGraceUntil, characterData.PremiumPropertyGraceUntil).UpdateAsync();
				}
			}
			catch (Exception arg)
			{
				Log.Write($"SavePremiumPropertyGrace Exception: {arg}");
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "SavePremiumPropertyGrace", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Premium\\Repository.cs", 370) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("Repository admit rejected");
		}
	}

	public static void SyncClient(ExtPlayer player)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData != null)
		{
			string a = (characterData.PremiumUntil.HasValue ? ServerTime.FormatRoundTripMsk(characterData.PremiumUntil.Value) : string.Empty);
			ClientEvents.client_charStore_Premium(player, characterData.PremiumTier, a, characterData.Time?.TodayActiveMinutes ?? 0);
			EventPrivilegedAccess.SyncClient(player);
		}
	}

	public static void SavePremium(ExtPlayer player)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData != null)
		{
			string packFence = CharacterJsonCodec.SerializeStarterPacks(characterData.StarterPacksBought);
			int uuid = characterData.UUID;
			sbyte tier = (sbyte)characterData.PremiumTier;
			DateTime? until = characterData.PremiumUntil;
			DateTime? lastTc = characterData.PremiumLastTcHour;
			int dailyCase = characterData.PremiumDailyCaseDay;
			DateTime? luckyWheel = characterData.LuckyWheelLastSpin;
			string timeJson = JsonConvert.SerializeObject(characterData.Time);
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				_ = 1;
				try
				{
					ServerBD db = ServerDb.OpenMain();
					try
					{
						await SqlSaveTransaction.RunAsync(db, async (CancellationToken token) =>
						{
							using MySqlCommand currentTime = new MySqlCommand("SELECT IF(JSON_VALID(`time`),`time`,'{}') FROM `characters` WHERE `uuid`=@uuid FOR UPDATE", (MySqlConnection)db.TryGetDbConnection(), (MySqlTransaction)db.Transaction);
							currentTime.Parameters.AddWithValue("@uuid", uuid);
							object obj = await currentTime.ExecuteScalarAsync(token).ConfigureAwait(continueOnCapturedContext: false);
							if (obj != null)
							{
								string text = Convert.ToString(obj);
								long num = JsonConvert.DeserializeObject<TimeInfo>(timeJson)?.SmsBattlePassWipeVersion ?? 0;
								string value = (((JsonConvert.DeserializeObject<TimeInfo>(text)?.SmsBattlePassWipeVersion ?? 0) > num) ? text : NeptuneEvo.Character.Save.Repository.MergeEffectExpiries(timeJson, text));
								await db.Characters.Where((Characters v) => v.Uuid == uuid && v.StarterPacks == packFence).Set((Characters v) => v.PremiumTier, tier).Set((Characters v) => v.PremiumUntil, until)
									.Set((Characters v) => v.PremiumLastTcHour, lastTc)
									.Set((Characters v) => v.PremiumDailyCaseDay, dailyCase)
									.Set((Characters v) => v.LuckyWheelLastSpin, luckyWheel)
									.Set((Characters v) => v.Time, value)
									.UpdateAsync(token)
									.ConfigureAwait(continueOnCapturedContext: false);
							}
						}, ct).ConfigureAwait(continueOnCapturedContext: false);
					}
					finally
					{
						if (db != null)
						{
							await db.DisposeAsync();
						}
					}
				}
				catch (Exception arg)
				{
					Log.Write($"SavePremium Exception: {arg}");
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "SavePremium", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Premium\\Repository.cs", 421) != TaskQueueAdmitResult.Accepted)
			{
				Log.Write("Repository admit rejected");
			}
		}
	}

	public static string GetTierName(PremiumTier tier)
	{
		return tier switch
		{
			PremiumTier.Bronze => "Bronze", 
			PremiumTier.Silver => "Silver", 
			PremiumTier.Gold => "Gold", 
			PremiumTier.Platinum => "Platinum", 
			_ => "Игрок", 
		};
	}

	public static float GetJobPayMultiplier(ExtPlayer player)
	{
		return GetBenefits(player).JobPayMultiplier;
	}

	public static int ApplyPunishmentReduction(ExtPlayer player, int seconds)
	{
		float punishmentReduction = GetBenefits(player).PunishmentReduction;
		if (punishmentReduction <= 0f)
		{
			return seconds;
		}
		int val = (int)Math.Round((float)seconds * (1f - punishmentReduction));
		return Math.Max(1, val);
	}

	public static double GetHouseAuctionBuyMultiplier(ExtPlayer player)
	{
		return GetTier(player) switch
		{
			PremiumTier.Bronze => 0.65, 
			PremiumTier.Silver => 0.7, 
			PremiumTier.Gold => 0.75, 
			PremiumTier.Platinum => 0.8, 
			_ => 0.6, 
		};
	}

	public static float GetGovSellMultiplier(ExtPlayer player)
	{
		return GetTier(player) switch
		{
			PremiumTier.Gold => 0.5f, 
			PremiumTier.Platinum => 0.6f, 
			_ => 0.4f, 
		};
	}

	[Obsolete("Use VehicleGovSellPricing.GovSellFlatMultiplier (50% flat) for vehicle scrap/sell.")]
	public static float GetSvalkaSellMultiplier(ExtPlayer player)
	{
		return 0.5f;
	}

	public static bool CanSpinLuckyWheel(ExtPlayer player, out TimeSpan remaining)
	{
		return WheelSpinService.CanSpin(player, out remaining);
	}
}
