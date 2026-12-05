using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using GTANetworkAPI;
using NeptuneEvo.Businesses.GunShop.Configs;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.CustomEvents.Generated.Payloads;
using NeptuneEvo.Events;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using Redage.SDK;

namespace NeptuneEvo.Businesses.GunShop;

public class Controller : Script
{
	public static GunShopConfig Config = new GunShopConfig();

	private static int GetOwnedCount(ExtPlayer player, ItemId itemId)
	{
		if (player?.CharacterData == null)
		{
			return 0;
		}
		string key = $"char_{player.GetUUID()}";
		if (!NeptuneEvo.Chars.Repository.ItemsData.TryGetValue(key, out ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>> value) || value == null)
		{
			return 0;
		}
		int num = 0;
		foreach (KeyValuePair<string, ConcurrentDictionary<int, InventoryItemData>> item in value)
		{
			if (item.Key == "trade")
			{
				continue;
			}
			ConcurrentDictionary<int, InventoryItemData> value2 = item.Value;
			if (value2 == null)
			{
				continue;
			}
			foreach (InventoryItemData value3 in value2.Values)
			{
				if (value3 != null && value3.ItemId == itemId)
				{
					num += ((value3.Count < 1) ? 1 : value3.Count);
				}
			}
		}
		return num;
	}

	public static void Open(ExtPlayer player, Business business)
	{
		CharacterData characterData = player.GetCharacterData();
		SessionData sessionData = player.GetSessionData();
		if (characterData == null || sessionData == null)
		{
			return;
		}
		characterData.ExteriorPos = player.Position;
		sessionData.TempBizID = business.ID;
		_ = Config.Products;
		Product product = business.Products.Find((Product x) => x.Name == "Модификации");
		List<EDevGunShopOpenA0Item> list = new List<EDevGunShopOpenA0Item>();
		foreach (Product businessProduct in business.Products)
		{
			ProductDataConfig productDataConfig = Config.Products.FirstOrDefault((ProductDataConfig prod) => prod.IsValid(businessProduct.Name));
			if (productDataConfig != null)
			{
				list.Add(new EDevGunShopOpenA0Item
				{
					ItemId = productDataConfig.ItemId,
					Count = productDataConfig.Count,
					Name = businessProduct.Name,
					Price = BusinessManager.GetFinalPrice(businessProduct),
					Lefts = businessProduct.Lefts,
					Owned = GetOwnedCount(player, productDataConfig.ItemId),
					MaxDurability = (CustomDamage.WeaponsHP.TryGetValue(productDataConfig.ItemId, out var value) ? value : 0)
				});
			}
		}
		TeleportDetectMonitor.RelocatePlayerWithDimensionAndVoiceReset(player, new Vector3(770.3999f, 1304.4467f, 0f), Dimensions.RequestPrivateDimension(player.Value), instancedFullVoiceAndRadioReset: true);
		ClientEvents.e_dev_gun_shop_open(player, EventJson.Of(list), product?.Price);
	}

	[CustomEvent("e-dev.gun-shop.exit")]
	public static void Exit(ExtPlayer player)
	{
		CharacterData characterData = player.GetCharacterData();
		SessionData sessionData = player.GetSessionData();
		if (characterData == null || sessionData == null)
		{
			return;
		}
		ClientEvents.e_dev_gun_shop_close(player);
		Vector3 exteriorPos = characterData.ExteriorPos;
		characterData.ExteriorPos = new Vector3();
		sessionData.TempBizID = -1;
		if (exteriorPos != null)
		{
			TeleportDetectMonitor.RelocatePlayerWithDimensionAndVoiceReset(player, exteriorPos, 0u, instancedFullVoiceAndRadioReset: true);
		}
		else
		{
			TeleportDetectMonitor.ChangeDimensionArmed(player);
		}
		int voicePlayerId = player.Value;
		int voiceGen = sessionData.SessionGeneration;
		Timers.StartOnce(250, () =>
		{
			Trigger.SetMainTask(() =>
			{
				try
				{
					if (Trigger.TryResolvePlayer(voicePlayerId, voiceGen, requireGeneration: true, out ExtPlayer player2) && player2.IsCharacterData())
					{
						ClientEvents.voice_fullReset(player2);
					}
				}
				catch
				{
				}
			}, "Exit", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\GunShop\\Controller.cs", 107);
		}, isnapitask: true, "Exit", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\GunShop\\Controller.cs", 107);
	}
}
