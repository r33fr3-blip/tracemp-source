using System;
using System.Collections.Generic;
using System.Linq;
using GTANetworkAPI;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.CustomEvents.Generated.Payloads;
using NeptuneEvo.Handles;
using NeptuneEvo.Players.Models;

namespace NeptuneEvo.Chars;

internal static class RoulettePresentation
{
	private static readonly object Sync = new object();

	private static readonly Queue<object> Drops = new Queue<object>();

	public static object[] Recent()
	{
		lock (Sync)
		{
			return Drops.Reverse().ToArray();
		}
	}

	public static void Record(ExtPlayer player, List<RouletteData> prizes, int caseId)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return;
		}
		List<object> list = new List<object>();
		lock (Sync)
		{
			foreach (RouletteData item2 in prizes.Where((RouletteData p) => p.Item.Color != RouletteColor.Gray))
			{
				var item = new
				{
					id = item2.OperationKey,
					title = item2.Item.Name,
					image = item2.Item.Image,
					color = (int)item2.Item.Color,
					player = player.Name,
					playerId = characterData.UUID,
					caseId = caseId
				};
				Drops.Enqueue(item);
				list.Add(item);
				while (Drops.Count > 40)
				{
					Drops.Dequeue();
				}
			}
		}
		if (list.Count == 0)
		{
			return;
		}
		string a = EventJson.Of(list);
		foreach (ExtPlayer item3 in from p in NAPI.Pools.GetAllPlayers().OfType<ExtPlayer>()
			where p.IsCharacterData()
			select p)
		{
			ClientEvents.client_roulette_drops(item3, a);
		}
	}

	public static DonateCaseRow Build(RouletteCaseData c, int index, bool male, bool includeItems)
	{
		DonateCaseRow donateCaseRow = new DonateCaseRow
		{
			Index = index,
			Price = c.UnitPrice(rubles: false),
			PriceRub = c.UnitPrice(rubles: true),
			Image = c.Image,
			Name = c.Name,
			Desc = c.Desc,
			CaseId = c.CaseId,
			Settings = new
			{
				start = (c.StartsAt.HasValue ? new long?(new DateTimeOffset(DateTime.SpecifyKind(c.StartsAt.Value, DateTimeKind.Utc)).ToUnixTimeMilliseconds()) : ((long?)null)),
				end = (c.EndsAt.HasValue ? new long?(new DateTimeOffset(DateTime.SpecifyKind(c.EndsAt.Value, DateTimeKind.Utc)).ToUnixTimeMilliseconds()) : ((long?)null)),
				status = c.Status,
				main = c.Main,
				isReadonly = c.IsReadonly,
				disabledBuy = c.DisabledBuy,
				discount = c.Discount,
				limit = c.Limit,
				sold = c.Sold,
				sortOrder = c.SortOrder,
				visible = c.Visible,
				canBuy = c.CanBuy,
				basePrice = c.Price,
				basePriceRub = c.PriceRub
			},
			Drops = ((index == 0) ? Recent() : null)
		};
		IEnumerable<RouletteItemData> source;
		if (!includeItems)
		{
			source = Enumerable.Empty<RouletteItemData>();
		}
		else
		{
			IEnumerable<RouletteItemData> enumerable = Repository.RouletteItemsForGender(c, male);
			source = enumerable;
		}
		donateCaseRow.Items = source.Select((RouletteItemData item) => Item(item)).ToList();
		return donateCaseRow;
	}

	public static DonateCaseItemRow Item(RouletteItemData item, int? amount = null)
	{
		DonateCaseItemRow donateCaseItemRow = new DonateCaseItemRow();
		DonateCaseItemRow donateCaseItemRow2 = donateCaseItemRow;
		RouletteRewardType rewardType = item.RewardType;
		bool flag = ((rewardType == RouletteRewardType.Animation || rewardType == RouletteRewardType.Music) ? true : false);
		donateCaseItemRow2.Title = (flag ? (item.Name + " | " + RouletteCatalog.AnimationKey(item.RewardType, item.RewardData)) : (item.Name + " | " + ((amount.HasValue && item.RewardType == RouletteRewardType.Item) ? $"{amount} шт." : RouletteCatalog.AmountLabel(item))));
		donateCaseItemRow.Image = item.Image;
		donateCaseItemRow.Color = (int)item.Color;
		donateCaseItemRow.Chance = item.Weight;
		donateCaseItemRow.RewardType = item.RewardType.ToString();
		donateCaseItemRow.Variant = item.Variant;
		donateCaseItemRow.Contents = ((item.RewardType == RouletteRewardType.Bundle) ? item.RewardData["rewards"] : null);
		return donateCaseItemRow;
	}
}
