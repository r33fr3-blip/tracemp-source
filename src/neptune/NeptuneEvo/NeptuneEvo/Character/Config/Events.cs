using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using Database;
using GTANetworkAPI;
using NeptuneEvo.Character.Config.Models;
using NeptuneEvo.Character.Models;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Character.Config;

internal class Events : Script
{
	private static readonly nLog Log = new nLog("Core.Character.Config");

	private static readonly Regex ShopFavoriteKey = new Regex("^(clothes|barber|tattoo):[A-Za-z]+:\\d{1,6}$", RegexOptions.Compiled);

	private const int ShopFavoritesMax = 80;

	[CustomEvent("chatConfigSave")]
	public void Save(ExtPlayer player, string chatData)
	{
		if (!InboundArgs.chatConfigSaveArgs.TryParse(new object[1] { chatData }, out var dto, out var _))
		{
			return;
		}
		chatData = dto.A0;
		try
		{
			Repository.Update(player, chatData);
		}
		catch (Exception ex)
		{
			Log.Write("bindConfigSave Exception: " + ex.ToString());
		}
	}

	[CustomEvent("server.shop.favoritesGet")]
	public static void ShopFavoritesGet(ExtPlayer player)
	{
		if (InboundArgs.server_shop_favoritesGetArgs.TryParse(new object[0], out var _, out var _))
		{
			List<string> list = ShopFavoritesOf(player);
			if (list != null)
			{
				PushShopFavorites(player, list);
			}
		}
	}

	[CustomEvent("server.shop.favoritesToggle")]
	public static void ShopFavoritesToggle(ExtPlayer player, string key)
	{
		if (!InboundArgs.server_shop_favoritesToggleArgs.TryParse(new object[1] { key }, out var dto, out var _))
		{
			return;
		}
		key = dto.A0 ?? "";
		try
		{
			if (player == null || !ShopFavoriteKey.IsMatch(key))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			List<string> list = ShopFavoritesOf(player);
			if (characterData == null || list == null)
			{
				return;
			}
			int num = list.IndexOf(key);
			if (num >= 0)
			{
				list.RemoveAt(num);
			}
			else
			{
				if (!player.IsTimeouted("shop.favorite", 1))
				{
					return;
				}
				if (list.Count >= 80)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Список избранного заполнен", 3000);
					return;
				}
				list.Add(key);
			}
			characterData.ChatData.ShopFavorites = list;
			PushShopFavorites(player, list);
			int uuid = characterData.UUID;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				_ = 1;
				try
				{
					await using ServerBD db = ServerDb.OpenMain();
					await Repository.Save(db, player, uuid);
				}
				catch (Exception arg2)
				{
					Log.Write($"ShopFavoritesToggle DB Exception: {arg2}");
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "ShopFavoritesToggle", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Character\\Config\\Events.cs", 88) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"ShopFavoritesToggle Exception: {arg}");
		}
	}

	private static List<string> ShopFavoritesOf(ExtPlayer player)
	{
		CharacterData characterData = player?.GetCharacterData();
		if (characterData == null)
		{
			return new List<string>();
		}
		CharacterData characterData2 = characterData;
		if (characterData2.ChatData == null)
		{
			ChatData chatData = (characterData2.ChatData = new ChatData());
		}
		characterData.ChatData.NormalizeVoiceVolumes();
		List<string> list = characterData.ChatData.ShopFavorites.Where((string item) => item != null && ShopFavoriteKey.IsMatch(item)).Distinct().Take(80)
			.ToList();
		characterData.ChatData.ShopFavorites = list;
		return list;
	}

	private static void PushShopFavorites(ExtPlayer player, List<string> list)
	{
		string a = JsonConvert.SerializeObject(list);
		ClientEvents.client_shop_favorites(player, a);
	}
}
