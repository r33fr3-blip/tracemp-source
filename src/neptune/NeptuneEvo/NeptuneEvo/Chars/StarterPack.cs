using System;
using System.Collections.Generic;
using System.Data;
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
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Events;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Premium;
using NeptuneEvo.Quests;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Chars;

public class StarterPack : Script
{
	private struct CaseRequirement
	{
		public string Label;

		public int? CaseId;

		public int Count;
	}

	private sealed class PurchaseProjection
	{
		public int Uuid;

		public int AccountId;

		public List<ItemLedger.MutationSnap> Coupon = new List<ItemLedger.MutationSnap>();
	}

	private static readonly nLog Log = new nLog("Chars.StarterPack");

	public const int PackBasic = 0;

	public const int PackSilver = 1;

	public const int PackPremium = 2;

	private const string ArmorCaseName = "Кейс «Бронежилетный»";

	private static readonly string[] BasicVehicles = new string[2] { "m5comp", "e63s" };

	private static readonly int[] Prices = new int[3] { 499, 999, 1499 };

	private static readonly string[] PackNames = new string[3] { "Базовый", "Silver", "Premium" };

	private static readonly StarterPurchaseStore PurchaseStore = new StarterPurchaseStore(MySQL.GetMainConnectionString);

	public static void ClearPlayerCaches(int playerId)
	{
	}

	public static bool IsValidPackId(int packId)
	{
		if (packId >= 0)
		{
			return packId <= 2;
		}
		return false;
	}

	public static int GetPrice(int packId)
	{
		if (!IsValidPackId(packId))
		{
			return 0;
		}
		return Prices[packId];
	}

	public static bool HasPurchased(CharacterData character, int packId)
	{
		if (character?.StarterPacksBought != null)
		{
			return character.StarterPacksBought.Contains(packId);
		}
		return false;
	}

	public static void MarkPurchased(CharacterData character, int packId)
	{
		if (character != null && IsValidPackId(packId))
		{
			if (character.StarterPacksBought == null)
			{
				List<int> list = (character.StarterPacksBought = new List<int>());
			}
			if (!character.StarterPacksBought.Contains(packId))
			{
				character.StarterPacksBought.Add(packId);
			}
		}
	}

	public static void UnmarkPurchased(CharacterData character, int packId)
	{
		if (character?.StarterPacksBought != null && IsValidPackId(packId))
		{
			character.StarterPacksBought.Remove(packId);
		}
	}

	public static void SyncClient(ExtPlayer player)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData != null)
		{
			ClientEvents.client_starterPacks_sync(player, EventJson.Of(characterData.StarterPacksBought));
		}
	}

	private static int? ResolveRegularCaseId()
	{
		return RouletteCaseNames.ResolveRegularCaseId();
	}

	private static int? ResolveArmorCaseId()
	{
		return RouletteCaseNames.ResolveArmorCaseId();
	}

	private static int? ResolvePremiumCarCaseId()
	{
		return RouletteCaseNames.ResolvePremiumCarCaseId();
	}

	private static List<CaseRequirement> GetCaseRequirements(int packId)
	{
		List<CaseRequirement> list = new List<CaseRequirement>();
		switch (packId)
		{
		case 0:
			list.Add(new CaseRequirement
			{
				Label = "Кейс анимаций",
				CaseId = RouletteCaseNames.ResolveAnimationsCaseId(),
				Count = 3
			});
			list.Add(new CaseRequirement
			{
				Label = "Кейс «Бронежилетный»",
				CaseId = ResolveArmorCaseId(),
				Count = 1
			});
			list.Add(new CaseRequirement
			{
				Label = "Обычный кейс",
				CaseId = ResolveRegularCaseId(),
				Count = 3
			});
			break;
		case 1:
			list.Add(new CaseRequirement
			{
				Label = "Кейс анимаций",
				CaseId = RouletteCaseNames.ResolveAnimationsCaseId(),
				Count = 5
			});
			list.Add(new CaseRequirement
			{
				Label = "Кейс «Бронежилетный»",
				CaseId = ResolveArmorCaseId(),
				Count = 3
			});
			list.Add(new CaseRequirement
			{
				Label = "Премиум Автомобильный кейс",
				CaseId = ResolvePremiumCarCaseId(),
				Count = 3
			});
			break;
		case 2:
			list.Add(new CaseRequirement
			{
				Label = "Кейс анимаций",
				CaseId = RouletteCaseNames.ResolveAnimationsCaseId(),
				Count = 10
			});
			list.Add(new CaseRequirement
			{
				Label = "Кейс «Бронежилетный»",
				CaseId = ResolveArmorCaseId(),
				Count = 5
			});
			list.Add(new CaseRequirement
			{
				Label = "Премиум Автомобильный кейс",
				CaseId = ResolvePremiumCarCaseId(),
				Count = 10
			});
			break;
		}
		return list;
	}

	private static bool ValidateCaseRewards(int packId, ExtPlayer player, out string? missingCase)
	{
		missingCase = null;
		foreach (CaseRequirement caseRequirement in GetCaseRequirements(packId))
		{
			if (!caseRequirement.CaseId.HasValue)
			{
				missingCase = caseRequirement.Label;
				AccountData accountData = player.GetAccountData();
				if (accountData != null)
				{
					Log.Write($"StarterPack case not configured: pack={packId}, case={caseRequirement.Label}, login={accountData.Login}", nLog.Type.Error);
					GameLog.AccountLog((accountData.AccountId > 0) ? new long?(accountData.AccountId) : ((long?)null), accountData.HWID ?? "", accountData.IP ?? "", accountData.SocialClub ?? "", "StarterPack: кейс не настроен (" + caseRequirement.Label + ")");
				}
				return false;
			}
		}
		return true;
	}

	[ServerEvent(Event.ResourceStart)]
	public void RegisterPurchaseHandler()
	{
		EconomyEffects.Register("starterpack:projection:", ProjectPurchaseAsync);
	}

	[CustomEvent("server.donate.buy.starterPack")]
	public void BuyStarterPack(ExtPlayer player, int packId, string? vehicleModel = null)
	{
		if (!IsValidPackId(packId))
		{
			return;
		}
		CharacterData original = player.GetCharacterData();
		AccountData account = player.GetAccountData();
		SessionData session = player.GetSessionData();
		if (original != null && account != null && session != null && account.AccountId > 0 && account.AccountId <= int.MaxValue)
		{
			int uuid = original.UUID;
			int generation = session.SessionGeneration;
			int accountId = (int)account.AccountId;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				_ = 3;
				try
				{
					bool ok = await InventoryWriteChannel.RunAsync(InventoryWriteChannel.OrderedBagKeys("warehouse_" + uuid), (CancellationToken token) => EconomyWriteCoordinator.RunAsync(new string[2]
					{
						EconomyWriteCoordinator.Character(uuid),
						"account:" + accountId
					}, () => NeptuneEvo.Character.Cases.Repository.RunExclusiveAsync(uuid, async () =>
					{
						StarterPurchase purchase = null;
						await Trigger.RunOnMainThreadAsync(() =>
						{
							if (player.GetCharacterData() != original || player.GetAccountData() != account || player.GetSessionData() != session || session.SessionGeneration != generation || !session.IsConnect || HasPurchased(original, packId) || (packId == 0 && !BasicVehicles.Contains(vehicleModel ?? "")) || !ValidateCaseRewards(packId, player, out string _))
							{
								return;
							}
							int levelReward = (new int[3] { 3, 10, 20 })[packId];
							int traceCoins = (new int[3] { 15000, 25000, 40000 })[packId];
							PremiumTier rewardTier = (new PremiumTier[3]
							{
								PremiumTier.Bronze,
								PremiumTier.Silver,
								PremiumTier.Gold
							})[packId];
							(byte, DateTime?, NeptuneEvo.Premium.Repository.PromoGrantResult) tuple = NeptuneEvo.Premium.Repository.ComputePromoGrant(original.PremiumTier, original.PremiumUntil, rewardTier, (packId == 2) ? 31 : 14);
							List<bool> list = original.Licenses.ToList();
							while (list.Count < 10)
							{
								list.Add(item: false);
							}
							int[] array = ((packId != 2) ? ((packId != 1) ? new int[5] { 0, 1, 2, 6, 7 } : new int[6] { 0, 1, 2, 6, 7, 9 }) : new int[9] { 0, 1, 2, 3, 4, 5, 6, 7, 9 });
							foreach (int index in array)
							{
								list[index] = true;
							}
							purchase = new StarterPurchase
							{
								Uuid = uuid,
								AccountId = accountId,
								PackId = packId,
								Price = Prices[packId],
								Vehicle = ((packId == 0) ? vehicleModel : ((packId == 1) ? "pts21" : "chiron19")),
								BaseLevel = original.LVL,
								LevelReward = levelReward,
								TraceCoins = traceCoins,
								Cash = (new long[3] { 500000000L, 1000000000L, 2000000000L })[packId],
								PremiumTier = tuple.Item1,
								PremiumUntil = tuple.Item2,
								PremiumLastTcHour = ((tuple.Item3 == NeptuneEvo.Premium.Repository.PromoGrantResult.Applied) ? ((DateTime?)null) : original.PremiumLastTcHour),
								LicensesJson = (CharacterJsonCodec.SerializeBoolFlags(list) ?? "[]")
							};
							foreach (CaseRequirement caseRequirement in GetCaseRequirements(packId))
							{
								if (!caseRequirement.CaseId.HasValue || caseRequirement.CaseId.Value < 0 || caseRequirement.CaseId.Value > 255)
								{
									purchase = null;
									break;
								}
								byte key = (byte)caseRequirement.CaseId.Value;
								purchase.Cases.TryGetValue(key, out var value);
								purchase.Cases[key] = checked((byte)(value + caseRequirement.Count));
							}
						}, token, "BuyStarterPack", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\StarterPack.Purchase.cs", 44).ConfigureAwait(continueOnCapturedContext: false);
						if (purchase == null)
						{
							return false;
						}
						bool purchased = await PurchaseStore.PurchaseAsync(purchase, async (MySqlConnection c, MySqlTransaction tx, CancellationToken t) =>
						{
							ItemLedger.CommitPlanResult commitPlanResult = await ItemLedger.TryCommitPlanAsync(c, tx, "warehouse_" + uuid, "warehouse", ItemId.CarCoupon, 1, purchase.Vehicle, 10000, stack: true, 0).ConfigureAwait(continueOnCapturedContext: false);
							if (!commitPlanResult.Ok)
							{
								throw new InvalidOperationException("Starter vehicle coupon rejected");
							}
							purchase.CouponSnaps = commitPlanResult.Snaps;
						}, async (MySqlConnection c, MySqlTransaction tx, CancellationToken t) =>
						{
							if (!(await EconomyLedger.EnqueueInTransaction(c, tx, purchase.Key + ":cash", "character", uuid, purchase.Cash, "starterpack_cash", requireFunds: false, null, null, "cash", t).ConfigureAwait(continueOnCapturedContext: false)))
							{
								throw new InvalidOperationException("Starter cash instruction rejected");
							}
						}, token).ConfigureAwait(continueOnCapturedContext: false);
						if (purchased)
						{
							await ApplyProjectionHeldAsync(new PurchaseProjection
							{
								Uuid = uuid,
								AccountId = accountId,
								Coupon = purchase.CouponSnaps
							}, token, original, account).ConfigureAwait(continueOnCapturedContext: false);
						}
						return purchased;
					}, token), 5000, token), ct, "starterpack:" + uuid + ":" + packId).ConfigureAwait(continueOnCapturedContext: false);
					if (ok)
					{
						await EconomyLedger.DrainCharacterAsync(uuid).ConfigureAwait(continueOnCapturedContext: false);
						await EconomyEffects.DispatchCommittedByEffectKeyAsync("starterpack:projection:" + uuid + ":" + packId).ConfigureAwait(continueOnCapturedContext: false);
					}
					await Trigger.RunOnMainThreadAsync(() =>
					{
						if (player.GetCharacterData() == original && player.GetSessionData() == session && session.SessionGeneration == generation)
						{
							Notify.Send(player, (!ok) ? NotifyType.Error : NotifyType.Success, NotifyPosition.BottomCenter, ok ? "Набор оплачен. Награды сохранены; выдача завершится автоматически." : "Набор не куплен: проверьте баланс, выбор машины и доступность набора.", 5000);
						}
					}, ct, "BuyStarterPack", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\StarterPack.Purchase.cs", 81).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch (Exception ex)
				{
					Log.Write($"Starter purchase uuid={uuid} pack={packId}: {ex.GetType().Name}", nLog.Type.Error);
				}
			}, player.Value, default, 60000, TaskQueueWorkPolicy.ExecuteAll, "BuyStarterPack", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\StarterPack.Purchase.cs", 35) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
	}

	private static async Task ProjectPurchaseAsync(string? json)
	{
		PurchaseProjection request = JsonConvert.DeserializeObject<PurchaseProjection>(json ?? "") ?? throw new ArgumentException("Missing starter projection");
		using CancellationTokenSource budget = SqlExecutionScope.CreateBudget(Admin.LifetimeToken);
		using (SqlExecutionScope.Enter(budget.Token))
		{
			(ExtPlayer? Player, long Generation) publication = default;
			await InventoryWriteChannel.RunAsync(InventoryWriteChannel.OrderedBagKeys("warehouse_" + request.Uuid), (CancellationToken ct) => EconomyWriteCoordinator.RunAsync(new string[2]
			{
				EconomyWriteCoordinator.Character(request.Uuid),
				"account:" + request.AccountId
			}, () => NeptuneEvo.Character.Cases.Repository.RunExclusiveAsync(request.Uuid, async () =>
			{
				(ExtPlayer, long) tuple = await ApplyProjectionHeldAsync(request, ct).ConfigureAwait(continueOnCapturedContext: false);
				publication = tuple;
				return true;
			}, ct), 5000, ct), budget.Token, "starter-projection:" + request.Uuid).ConfigureAwait(continueOnCapturedContext: false);
			bool flag = publication.Player != null;
			if (flag)
			{
				bool flag2 = !(await CurrencyHudReceipts.PublishAsync(publication.Player, rubles: false, budget.Token, publication.Generation).ConfigureAwait(continueOnCapturedContext: false));
				if (!flag2)
				{
					flag2 = !(await CurrencyHudReceipts.PublishAsync(publication.Player, rubles: true, budget.Token, publication.Generation).ConfigureAwait(continueOnCapturedContext: false));
				}
				flag = flag2;
			}
			if (flag)
			{
				throw new EconomyEffectDeferredException("Starter currency HUD not acknowledged");
			}
		}
	}

	private static async Task<(ExtPlayer? Player, long Generation)> ApplyProjectionHeldAsync(PurchaseProjection request, CancellationToken ct, CharacterData? fallbackCharacter = null, AccountData? fallbackAccount = null)
	{
		using MySqlCommand cmd = new MySqlCommand("SELECT c.lvl,c.licenses,c.starter_packs,c.premium_tier,c.premium_until,c.premium_last_tc_hour,k.`cases`,a.TraceCoins,a.RubleCoins FROM characters c JOIN accounts a ON a.id=@a LEFT JOIN `cases` k ON k.uuid=c.uuid WHERE c.uuid=@u");
		cmd.Parameters.AddWithValue("@u", request.Uuid);
		cmd.Parameters.AddWithValue("@a", request.AccountId);
		using DataTable rows = await MySQL.ReadAsync(cmd, ct).ConfigureAwait(continueOnCapturedContext: false);
		if (rows.Rows.Count != 1)
		{
			throw new InvalidOperationException("Starter projection owner missing");
		}
		DataRow row = rows.Rows[0];
		List<ItemLedger.MutationSnap> snaps = await PurchaseStore.ReadCurrentCouponsAsync(request.Uuid, request.Coupon, ct).ConfigureAwait(continueOnCapturedContext: false);
		await ItemRamHydrator.HydrateCommittedAsync("warehouse_" + request.Uuid, "warehouse", snaps).ConfigureAwait(continueOnCapturedContext: false);
		bool applied = false;
		ExtPlayer hudRecipient = null;
		long hudGeneration = 0L;
		await Trigger.RunOnMainThreadAsync(() =>
		{
			ExtPlayer playerByUUID = Main.GetPlayerByUUID(request.Uuid);
			CharacterData characterData = (((object)playerByUUID != null) ? playerByUUID.GetCharacterData() : null);
			AccountData accountData = (((object)playerByUUID != null) ? playerByUUID.GetAccountData() : null);
			bool flag = playerByUUID != null && characterData != null && accountData?.AccountId == request.AccountId;
			if (!flag)
			{
				characterData = fallbackCharacter;
				accountData = fallbackAccount;
			}
			if (characterData != null && accountData?.AccountId == request.AccountId)
			{
				characterData.LVL = Math.Max(characterData.LVL, Convert.ToInt32(row["lvl"]));
				List<bool> list = CharacterJsonCodec.DeserializeBoolFlags(row["licenses"]?.ToString(), 10, 10);
				while (characterData.Licenses.Count < list.Count)
				{
					characterData.Licenses.Add(item: false);
				}
				for (int i = 0; i < list.Count; i++)
				{
					characterData.Licenses[i] |= list[i];
				}
				characterData.StarterPacksBought = CharacterJsonCodec.DeserializeStarterPacks(row["starter_packs"]?.ToString());
				byte b = Convert.ToByte(row["premium_tier"]);
				DateTime? dateTime = ((row["premium_until"] == DBNull.Value) ? ((DateTime?)null) : new DateTime?(Convert.ToDateTime(row["premium_until"])));
				if (!StarterRewardMerge.KeepExistingPremium(characterData.PremiumTier, characterData.PremiumUntil, b, dateTime))
				{
					characterData.PremiumTier = b;
					characterData.PremiumUntil = dateTime;
					characterData.PremiumLastTcHour = ((row["premium_last_tc_hour"] == DBNull.Value) ? ((DateTime?)null) : new DateTime?(Convert.ToDateTime(row["premium_last_tc_hour"])));
				}
				characterData.CasesData.Cases = JsonConvert.DeserializeObject<Dictionary<byte, byte>>(row["cases"]?.ToString() ?? "{}") ?? new Dictionary<byte, byte>();
				accountData.TraceCoins = Convert.ToInt32(row["TraceCoins"]);
				accountData.RubleCoins = Convert.ToInt32(row["RubleCoins"]);
				applied = true;
				if (flag && !(playerByUUID == null))
				{
					hudRecipient = playerByUUID;
					hudGeneration = playerByUUID.GetSessionData()?.SessionGeneration ?? 0;
					NeptuneEvo.Premium.Repository.ClearMaxSlotsCache(request.Uuid);
					NeptuneEvo.Premium.Repository.SyncClient(playerByUUID);
					NeptuneEvo.Character.Cases.Repository.Init(playerByUUID, characterData.CasesData);
					ClientEvents.client_accountStore_TraceCoins(playerByUUID, accountData.TraceCoins);
					ClientEvents.client_accountStore_RubleCoins(playerByUUID, accountData.RubleCoins);
					ClientEvents.client_charStore_LVL(playerByUUID, characterData.LVL);
					SyncClient(playerByUUID);
					Zdobich.TryComplete(playerByUUID, zdobich_quests.GunLicense);
					Zdobich.TryComplete(playerByUUID, zdobich_quests.MedCard);
					Airsoft.RefreshCombatLevelProtection(playerByUUID);
					if (characterData.LVL >= 6)
					{
						Trigger.SetSharedData(playerByUUID, "NewUser", false);
					}
					applied = true;
				}
			}
		}, ct, "ApplyProjectionHeldAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\StarterPack.Purchase.cs", 128).ConfigureAwait(continueOnCapturedContext: false);
		if (!applied)
		{
			throw new EconomyEffectDeferredException("Starter recipient offline");
		}
		return (Player: hudRecipient, Generation: hudGeneration);
	}
}
