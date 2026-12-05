using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Database;
using NeptuneEvo.Accounts;
using NeptuneEvo.Accounts.Models;
using NeptuneEvo.ArmorSkins;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Cases;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars.Animations;
using NeptuneEvo.Chars.Animations.Players;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.DeathScreens;
using NeptuneEvo.Events;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Premium;
using NeptuneEvo.Utils.Sync;
using Newtonsoft.Json.Linq;
using Redage.SDK;

namespace NeptuneEvo.Chars;

internal static class RouletteRewards
{
	private static readonly nLog Log = new nLog("Chars.RouletteRewards");

	public static List<RouletteData>? Create(ExtPlayer player, int caseIndex, RouletteCaseData c, int forcedIndex, int count)
	{
		CharacterData characterData = player.GetCharacterData();
		SessionData sessionData = player.GetSessionData();
		if (characterData == null || sessionData == null || count < 1 || count > 255)
		{
			return null;
		}
		if (sessionData.RouletteData.Any((RouletteData r) => !r.Done))
		{
			foreach (RouletteData item in sessionData.RouletteData.Where((RouletteData r) => !r.Done && r.Ready).ToList())
			{
				Confirm(player, item.ClaimAsSale == true, item.IndexList);
			}
			Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Сначала получите призы предыдущего открытия.", 3000);
			return null;
		}
		List<RouletteItemData> list = Repository.RouletteItemsForGender(c, characterData.Gender);
		decimal num = list.Sum((RouletteItemData r) => r.Weight);
		if (num <= 0m || num > 2147483647m || forcedIndex < -1 || forcedIndex >= list.Count)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Кейс временно недоступен.", 3000);
			return null;
		}
		List<RouletteData> list2 = new List<RouletteData>();
		for (int num2 = 0; num2 < count; num2++)
		{
			int num3 = forcedIndex;
			if (num3 == -1)
			{
				decimal num4 = (decimal)ThreadSafeRandom.Next(0, int.MaxValue) / 2147483647m * num;
				for (num3 = 0; num3 < list.Count; num3++)
				{
					num4 -= list[num3].Weight;
					if (num4 < 0m)
					{
						break;
					}
				}
			}
			forcedIndex = -1;
			RouletteItemData rouletteItemData = list[Math.Min(num3, list.Count - 1)];
			int num5 = RouletteCatalog.Amount(rouletteItemData);
			RouletteData rouletteData = new RouletteData(rouletteItemData, num3, ThreadSafeRandom.Next(10, 40), num5, rouletteItemData.ReturnTC, $"Вы получили {rouletteItemData.Name} ×{num5}.", BtnTake: true, TypeCurrency: false, DateTime.Now.AddSeconds(20.0), caseIndex)
			{
				IndexList = num2
			};
			if (rouletteItemData.RewardType == RouletteRewardType.Bundle)
			{
				rouletteData.BundlePrizes = ExpandBundle(rouletteData);
			}
			list2.Add(rouletteData);
		}
		sessionData.RouletteData = list2;
		return list2;
	}

	public static void Confirm(ExtPlayer player, bool sale, int index)
	{
		CharacterData character = player.GetCharacterData();
		AccountData account = player.GetAccountData();
		SessionData session = player.GetSessionData();
		if (character == null || account == null || session == null || index < 0 || index >= session.RouletteData.Count)
		{
			return;
		}
		RouletteData prize = session.RouletteData[index];
		if (prize.Done)
		{
			ClientEvents.client_roulette_claimResult(player, index, true);
			return;
		}
		if (prize.Item == null || prize.Processing || !prize.Ready)
		{
			ClientEvents.client_roulette_claimResult(player, index, false);
			return;
		}
		if ((sale && prize.Price <= 0) || (prize.ClaimAsSale.HasValue && prize.ClaimAsSale != sale))
		{
			ClientEvents.client_roulette_claimResult(player, index, false);
			return;
		}
		prize.ClaimAsSale = sale;
		prize.Processing = true;
		_ = character.UUID;
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			bool granted = false;
			string grantMessage = null;
			try
			{
				if (sale)
				{
					granted = await ReturnAsync(player, prize, account.AccountId).ConfigureAwait(continueOnCapturedContext: false);
				}
				else
				{
					granted = await GrantAsync(player, prize, character, account).ConfigureAwait(continueOnCapturedContext: false);
					grantMessage = prize.GrantMessage;
				}
			}
			catch (Exception arg)
			{
				Log.Write($"Claim autoId={prize.Item.RewardId} op={prize.OperationKey}: {arg}");
			}
			await Trigger.RunOnMainThreadAsync(() =>
			{
				prize.Processing = false;
				prize.Done = granted;
				if (player.GetSessionData() == session && player.GetCharacterData() == character)
				{
					ClientEvents.client_roulette_claimResult(player, index, granted);
					Notify.Send(player, (!granted) ? NotifyType.Error : ((grantMessage != null) ? NotifyType.Info : NotifyType.Success), NotifyPosition.BottomCenter, granted ? (grantMessage ?? (sale ? "Приз продан." : ((prize.GrantLines != null) ? "Приз получен. Предметы отправлены на личный склад." : "Приз получен."))) : "Не удалось выдать приз. Повторите получение; приз сохранён до выхода из игры.", 5000);
				}
			}, "Confirm", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\RouletteRewards.cs", 119).ConfigureAwait(continueOnCapturedContext: false);
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Confirm", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\RouletteRewards.cs", 101) != TaskQueueAdmitResult.Accepted)
		{
			prize.Processing = false;
			ClientEvents.client_roulette_claimResult(player, index, false);
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен. Повторите получение приза.", 3000);
		}
	}

	private static async Task<bool> GrantAsync(ExtPlayer player, RouletteData prize, CharacterData character, AccountData account)
	{
		if (prize.Item.RewardType == RouletteRewardType.Bundle)
		{
			RouletteData rouletteData = prize;
			if (rouletteData.BundlePrizes == null)
			{
				rouletteData.BundlePrizes = ExpandBundle(prize);
			}
			List<RouletteData> warehouse = prize.BundlePrizes.Where((RouletteData p) =>
			{
				bool flag = !p.Done;
				if (flag)
				{
					RouletteRewardType rewardType = p.Item.RewardType;
					bool flag2 = (((uint)rewardType <= 1u || rewardType == RouletteRewardType.Vehicle) ? true : false);
					flag = flag2;
				}
				return flag;
			}).ToList();
			if (warehouse.Count > 0)
			{
				rouletteData = prize;
				if (rouletteData.GrantLines == null)
				{
					rouletteData.GrantLines = warehouse.SelectMany(BuildGrant).ToList();
				}
				InventoryDomainService.ExecuteResult executeResult = await InventoryDomainService.GrantWarehouseAsync(prize.OperationKey + ":items", "roulette_bundle", character.UUID, prize.GrantLines).ConfigureAwait(continueOnCapturedContext: false);
				if (!executeResult.Ok)
				{
					return false;
				}
				foreach (RouletteData item in warehouse)
				{
					item.Done = true;
				}
				await InventoryDomainService.ApplyLocalProjectionAsync(executeResult.Snaps).ConfigureAwait(continueOnCapturedContext: false);
			}
			foreach (RouletteData child in prize.BundlePrizes.Where((RouletteData p) => !p.Done))
			{
				if (!(await GrantAsync(player, child, character, account).ConfigureAwait(continueOnCapturedContext: false)))
				{
					return false;
				}
				child.Done = true;
			}
			return true;
		}
		if (prize.Item.RewardType == RouletteRewardType.Case)
		{
			byte caseId = (byte)(int)prize.Item.RewardData["caseId"];
			if (!(await NeptuneEvo.Character.Cases.Repository.AddByUuidIdempotentAsync(prize.OperationKey, character.UUID, caseId, checked((byte)prize.Amount), "roulette", "case_reward").ConfigureAwait(continueOnCapturedContext: false)).Item1)
			{
				return false;
			}
			bool result;
			await using (ServerBD db = ServerDb.OpenMain())
			{
				CasesData cases = await NeptuneEvo.Character.Cases.Repository.Load(db, character.UUID).ConfigureAwait(continueOnCapturedContext: false);
				await Trigger.RunOnMainThreadAsync(() =>
				{
					if (player.GetCharacterData() == character)
					{
						character.CasesData = cases;
						NeptuneEvo.Character.Cases.Repository.Init(player, cases);
					}
				}, "GrantAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\RouletteRewards.cs", 171).ConfigureAwait(continueOnCapturedContext: false);
				result = true;
			}
			return result;
		}
		int uuid = character.UUID;
		JToken data = prize.Item.RewardData;
		bool granted = false;
		checked
		{
			switch (prize.Item.RewardType)
			{
			case RouletteRewardType.Item:
			case RouletteRewardType.Clothing:
			case RouletteRewardType.Vehicle:
			{
				RouletteData rouletteData = prize;
				if (rouletteData.GrantLines == null)
				{
					rouletteData.GrantLines = BuildGrant(prize);
				}
				InventoryDomainService.ExecuteResult executeResult2 = await InventoryDomainService.GrantWarehouseAsync(prize.OperationKey, "roulette_reward", uuid, prize.GrantLines).ConfigureAwait(continueOnCapturedContext: false);
				granted = executeResult2.Ok;
				if (granted)
				{
					try
					{
						await InventoryDomainService.ApplyLocalProjectionAsync(executeResult2.Snaps).ConfigureAwait(continueOnCapturedContext: false);
					}
					catch (Exception arg)
					{
						Log.Write($"Reward projection op={prize.OperationKey}: {arg}");
					}
				}
				break;
			}
			case RouletteRewardType.Cash:
				granted = await EconomyGrants.CreditCharacterAsync(prize.OperationKey, "roulette", "reward", uuid, prize.Amount, "caseWin").ConfigureAwait(continueOnCapturedContext: false);
				break;
			case RouletteRewardType.TraceCoins:
				granted = await EconomyTraceCoins.TryApplyByAccountIdAsync(prize.OperationKey, "roulette", "reward", (int)account.AccountId, prize.Amount, player).ConfigureAwait(continueOnCapturedContext: false);
				break;
			case RouletteRewardType.Rubles:
				granted = await AccountCurrencyEngine.TryApplyAsync(prize.OperationKey, "roulette", "reward", (int)account.AccountId, AccountCurrency.RubleCoins, prize.Amount).ConfigureAwait(continueOnCapturedContext: false);
				if (granted)
				{
					AccountCurrencyEngine.SyncOnlineFromDb(player, AccountCurrency.RubleCoins);
				}
				break;
			case RouletteRewardType.ArmorSkin:
			{
				int skinId = (int)data["skinId"];
				if (ArmorSkinCatalog.IsUnlocked(character, skinId))
				{
					granted = await ReturnAsync(player, prize, account.AccountId).ConfigureAwait(continueOnCapturedContext: false);
					break;
				}
				granted = await ArmorSkinPlayerStore.UnlockIfNewAsync(uuid, character, skinId).ConfigureAwait(continueOnCapturedContext: false);
				if (!granted && ArmorSkinCatalog.IsUnlocked(character, skinId))
				{
					granted = await ReturnAsync(player, prize, account.AccountId).ConfigureAwait(continueOnCapturedContext: false);
				}
				break;
			}
			case RouletteRewardType.Animation:
			case RouletteRewardType.Music:
			{
				bool duplicateAnimation = false;
				granted = await Trigger.RunOnMainThreadAsync(() =>
				{
					if (player.GetCharacterData() != character)
					{
						return false;
					}
					string animationKey = RouletteCatalog.AnimationKey(prize.Item.RewardType, data);
					if (Controller.HasAnimation(uuid, animationKey))
					{
						duplicateAnimation = true;
						return true;
					}
					Controller.AddAnimation(uuid, animationKey);
					AnimationsManager.UpdatePurchasedAnimations(player);
					return Controller.HasAnimation(uuid, animationKey);
				}, "GrantAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\RouletteRewards.cs", 225).ConfigureAwait(continueOnCapturedContext: false);
				if (duplicateAnimation)
				{
					granted = await ReturnAsync(player, prize, account.AccountId).ConfigureAwait(continueOnCapturedContext: false);
				}
				break;
			}
			case RouletteRewardType.DeathScreen:
			{
				(string, int) tuple = DeathScreenCatalog.Read(data);
				granted = await DeathScreenStore.UnlockAsync(uuid, tuple.Item1, tuple.Item2).ConfigureAwait(continueOnCapturedContext: false) || await ReturnAsync(player, prize, account.AccountId).ConfigureAwait(continueOnCapturedContext: false);
				break;
			}
			case RouletteRewardType.Premium:
				granted = await Trigger.RunOnMainThreadAsync(() =>
				{
					if (player.GetCharacterData() != character)
					{
						return false;
					}
					PremiumTier rewardTier = Enum.Parse<PremiumTier>((string?)data["tier"], ignoreCase: true);
					NeptuneEvo.Premium.Repository.PromoGrantResult promoGrantResult = NeptuneEvo.Premium.Repository.ApplyPromoGrant(player, rewardTier, (int)data["days"], "caseVIP", sendNotify: false);
					if (promoGrantResult == NeptuneEvo.Premium.Repository.PromoGrantResult.SkippedLower)
					{
						prize.GrantMessage = "У вас активен более высокий VIP. Текущий статус сохранён.";
					}
					return promoGrantResult != NeptuneEvo.Premium.Repository.PromoGrantResult.Invalid;
				}, "GrantAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\RouletteRewards.cs", 249).ConfigureAwait(continueOnCapturedContext: false);
				break;
			}
			return granted;
		}
	}

	private static List<RouletteData> ExpandBundle(RouletteData root)
	{
		List<RouletteData> result = new List<RouletteData>();
		Dictionary<int, RouletteCaseData> cases = Repository.RouletteCasesData.ToDictionary((RouletteCaseData c) => c.CaseId);
		Add(root.Item, root.OperationKey, 0);
		if (result.Count == 0)
		{
			throw new InvalidOperationException("Bundle has no rewards for this character");
		}
		return result;
		void Add(RouletteItemData parent, string key, int depth)
		{
			if (depth > 4)
			{
				throw new InvalidOperationException("Bundle nesting exceeded");
			}
			foreach (JToken item in (JArray)parent.RewardData["rewards"])
			{
				RouletteRewardType rouletteRewardType = RouletteCatalog.RewardType((string?)item["type"]);
				List<JToken> list = RouletteCatalog.Variants(rouletteRewardType, RouletteCatalog.GenderData(rouletteRewardType, item["data"], parent.GenderMale), parent.GenderMale).ToList();
				if (list.Count != 0)
				{
					RouletteItemData rouletteItemData = new RouletteItemData("", ((string?)item["image"]) ?? "", RouletteCatalog.Number(item, "returnTC", 0, int.MaxValue, 0), 1, parent.Color)
					{
						RewardId = parent.RewardId,
						RewardType = rouletteRewardType,
						GenderMale = parent.GenderMale,
						RewardData = list[ThreadSafeRandom.Next(0, list.Count)]
					};
					rouletteItemData.Name = RouletteCatalog.ResolveRewardName((string?)item["name"], rouletteRewardType, rouletteItemData.RewardData, rouletteItemData.GenderMale, cases);
					rouletteItemData.Image = RouletteCatalog.ResolveRewardImage((string?)item["image"], rouletteRewardType, rouletteItemData.RewardData, rouletteItemData.GenderMale, cases);
					if (rouletteRewardType == RouletteRewardType.Bundle)
					{
						Add(rouletteItemData, key, depth + 1);
					}
					else
					{
						if (result.Count >= 128)
						{
							throw new InvalidOperationException("Bundle reward budget exceeded");
						}
						result.Add(new RouletteData(rouletteItemData, 0, 0, RouletteCatalog.Amount(rouletteItemData), rouletteItemData.ReturnTC, rouletteItemData.Name, BtnTake: true, TypeCurrency: false, DateTime.Now, root.CaseID)
						{
							OperationKey = key + ":" + result.Count,
							Ready = true
						});
					}
				}
			}
		}
	}

	private static Task<bool> ReturnAsync(ExtPlayer player, RouletteData prize, long accountId)
	{
		if (prize.Price != 0)
		{
			return EconomyTraceCoins.TryApplyByAccountIdAsync(prize.OperationKey, "roulette", "reward", checked((int)accountId), prize.Price, player);
		}
		return Task.FromResult(result: true);
	}

	internal static List<InventoryDomainService.WarehouseGrantLine> BuildGrant(RouletteData prize)
	{
		RouletteItemData item = prize.Item;
		JToken rewardData = item.RewardData;
		List<InventoryDomainService.WarehouseGrantLine> list = new List<InventoryDomainService.WarehouseGrantLine>();
		if (item.RewardType == RouletteRewardType.Clothing)
		{
			foreach (JToken item2 in (JArray)rewardData)
			{
				list.Add(new InventoryDomainService.WarehouseGrantLine
				{
					ItemId = (ItemId)(int)item2["itemId"],
					Count = (((int?)item2["count"]) ?? 1),
					Data = string.Format("{0}_{1}_{2}", (int)item2["catalogId"], ((int?)item2["texture"]).GetValueOrDefault(), item.GenderMale)
				});
			}
		}
		else
		{
			ItemId itemId = ((item.RewardType == RouletteRewardType.Vehicle) ? ItemId.CarCoupon : ((ItemId)(int)rewardData["itemId"]));
			if (BodyArmorCatalog.IsBodyArmor(itemId) || (rewardData["quality"] != null && CustomDamage.WeaponsHP.ContainsKey(itemId)))
			{
				for (int i = 0; i < prize.Amount; i++)
				{
					list.Add(new InventoryDomainService.WarehouseGrantLine
					{
						ItemId = itemId,
						Count = 1,
						Data = RouletteCatalog.GrantItemData(item)
					});
				}
			}
			else
			{
				list.Add(new InventoryDomainService.WarehouseGrantLine
				{
					ItemId = itemId,
					Count = prize.Amount,
					Data = ((item.RewardType == RouletteRewardType.Vehicle) ? ((string?)rewardData["model"]) : RouletteCatalog.GrantItemData(item))
				});
			}
		}
		return list;
	}
}
