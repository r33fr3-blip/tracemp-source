using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Debugs;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Handles;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.ArmorSkins;

public static class ArmorSkinRemote
{
	private const string JsonSkinImageUrl = "https://cdn.trace-rp.com/cloud/inventoryItems/items/57.png";

	private static readonly ConcurrentDictionary<int, string> LastBrowseModeByCharUuid = new ConcurrentDictionary<int, string>();

	private static readonly ConcurrentDictionary<int, string> LastEquippedArmorDrawableKeyByCharUuid = new ConcurrentDictionary<int, string>();

	public static void StoreLastEquippedArmorDrawableKey(int charUuid, string drawableKey)
	{
		if (charUuid > 0 && !string.IsNullOrWhiteSpace(drawableKey))
		{
			LastEquippedArmorDrawableKeyByCharUuid[charUuid] = drawableKey;
		}
	}

	public static bool TryGetLastEquippedArmorDrawableKey(int charUuid, out string? drawableKey)
	{
		return LastEquippedArmorDrawableKeyByCharUuid.TryGetValue(charUuid, out drawableKey);
	}

	public static void ClearForChar(int charUuid)
	{
		if (charUuid > 0)
		{
			LastBrowseModeByCharUuid.TryRemove(charUuid, out string value);
			LastEquippedArmorDrawableKeyByCharUuid.TryRemove(charUuid, out value);
		}
	}

	[CustomEvent("server.armorskins.catalog")]
	public static void Catalog(ExtPlayer player, string mode)
	{
		if (!InboundArgs.server_armorskins_catalogArgs.TryParse(new object[1] { mode }, out var dto, out var _))
		{
			return;
		}
		mode = dto.A0;
		if (player.IsCharacterData())
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				string text = ArmorSkinBrowseModes.Normalize(mode);
				LastBrowseModeByCharUuid[characterData.UUID] = text;
				SendCatalog(player, characterData, text);
			}
		}
	}

	public static void RefreshOpenCatalog(ExtPlayer player, CharacterData ch)
	{
		if (!(player == null) && player.Exists && ch != null)
		{
			string browseMode = (LastBrowseModeByCharUuid.TryGetValue(ch.UUID, out string value) ? value : "player_light");
			SendCatalog(player, ch, browseMode);
		}
	}

	private static void SendCatalog(ExtPlayer player, CharacterData ch, string browseMode)
	{
		string fractionSlug = null;
		List<object> skins;
		switch (browseMode)
		{
		case "fraction_light":
		case "fraction_heavy":
			fractionSlug = ArmorSkinFractionSlug.TryGetSlug(player.GetFractionId());
			skins = BuildFractionJsonSkins(player, ch, browseMode, fractionSlug);
			break;
		case "player_heavy":
			skins = BuildPlayerHeavyJsonSkins(player, ch, browseMode);
			break;
		default:
			skins = (from r in ArmorSkinCatalog.GetAllRows(ch.Gender).Where(ArmorSkinCatalog.IsPlayerFaction)
				orderby r.Id
				select MakeSkinPayload(ch, r, null)).Cast<object>().ToList();
			break;
		}
		string name = browseMode switch
		{
			"fraction_light" => "Легкий служебный бронежилет", 
			"fraction_heavy" => "Тяжелый служебный бронежилет", 
			"player_heavy" => "Тяжелый бронежилет", 
			_ => "Легкий бронежилет", 
		};
		string a = JsonConvert.SerializeObject(new
		{
			categories = new[]
			{
				new { name, skins }
			},
			mode = browseMode,
			fractionSlug = fractionSlug,
			unlocked = ch.ArmorSkinUnlockIds.ToList(),
			equipped = ch.ArmorSkinEquippedByDrawableKey.ToDictionary((KeyValuePair<string, int> kv) => kv.Key, (KeyValuePair<string, int> kv) => kv.Value)
		});
		ClientEvents.client_armorskins_catalog(player, a);
	}

	private static List<object> BuildPlayerHeavyJsonSkins(ExtPlayer player, CharacterData ch, string browseMode)
	{
		List<object> list = new List<object>();
		string text = (ch.Gender ? "m" : "f");
		if (ArmorSkinVestSyntheticRegistry.TryGetId("ph|" + text + "|def", out var id) && ArmorSkinVestSyntheticRegistry.TryGet(id, out var info))
		{
			list.Add(MakeJsonSkinPayload(player, ch, browseMode, id, "Тяжёлый — по умолчанию", info.Drawable, info.Texture, isServiceDefault: true));
		}
		string[] array = new string[2] { "Тяжёлый — песчаный", "Тяжёлый — зелёный" };
		for (int i = 0; i < 2; i++)
		{
			if (ArmorSkinVestSyntheticRegistry.TryGetId("ph|" + text + "|" + i, out var id2) && ArmorSkinVestSyntheticRegistry.TryGet(id2, out var info2))
			{
				list.Add(MakeJsonSkinPayload(player, ch, browseMode, id2, array[i], info2.Drawable, info2.Texture, isServiceDefault: false));
			}
		}
		return list;
	}

	private static List<object> BuildFractionJsonSkins(ExtPlayer player, CharacterData ch, string browseMode, string? fractionSlug)
	{
		List<object> list = new List<object>();
		if (string.IsNullOrWhiteSpace(fractionSlug))
		{
			return list;
		}
		bool flag = browseMode == "fraction_heavy";
		string text = (flag ? "H" : "L");
		string text2 = (ch.Gender ? "m" : "f");
		if (ArmorSkinVestSyntheticRegistry.TryGetId("svc|" + text2 + "|" + fractionSlug + "|" + text, out var id) && ArmorSkinVestSyntheticRegistry.TryGet(id, out var info))
		{
			list.Add(MakeJsonSkinPayload(player, ch, browseMode, id, "Служебный стандарт", info.Drawable, info.Texture, isServiceDefault: true));
		}
		bool flag2 = ArmorSkinVestReference.TryGetServiceDefaultForGender(ch.Gender, fractionSlug, flag, out var dt);
		int fractionId = player.GetFractionId();
		IReadOnlyList<ArmorVestCard> readOnlyList = (ch.Gender ? ArmorSkinVestReference.GetMaleVestCards() : ArmorSkinVestReference.GetFemaleVestCards());
		for (int i = 0; i < readOnlyList.Count; i++)
		{
			ArmorVestCard armorVestCard = readOnlyList[i];
			if (armorVestCard.Heavy == flag && ArmorSkinVestReference.CardMatchesFraction(armorVestCard, fractionId) && (!flag2 || !armorVestCard.Dt.Equals(dt)) && ArmorSkinVestSyntheticRegistry.TryGetId("card|" + text2 + "|" + i + "|" + armorVestCard.Dt.Drawable + "|" + armorVestCard.Dt.Texture + "|" + (armorVestCard.Heavy ? 1 : 0) + "|" + (armorVestCard.FactionTag ?? string.Empty), out var id2) && ArmorSkinVestSyntheticRegistry.TryGet(id2, out var info2))
			{
				string title = (armorVestCard.FactionTag ?? string.Empty).Trim() + " · " + armorVestCard.Dt.Drawable + "/" + armorVestCard.Dt.Texture;
				list.Add(MakeJsonSkinPayload(player, ch, browseMode, id2, title, info2.Drawable, info2.Texture, isServiceDefault: false));
			}
		}
		return list;
	}

	private static object MakeJsonSkinPayload(ExtPlayer player, CharacterData ch, string browseMode, int id, string title, int drawable, int texture, bool isServiceDefault)
	{
		if (!ArmorSkinVestSyntheticRegistry.TryGet(id, out var info))
		{
			string drawableKey = ArmorSkinPlayerStore.DrawableKey(ch.Gender, drawable);
			return new
			{
				id = id,
				title = title,
				category = "",
				variation = drawable,
				texture = texture,
				drawableKey = drawableKey,
				imageUrl = "https://cdn.trace-rp.com/cloud/inventoryItems/items/57.png",
				unlocked = false,
				equipped = false,
				isDefault = false,
				rarity = "gray"
			};
		}
		string text = ArmorSkinFractionSlug.TryGetSlug(player.GetFractionId());
		bool unlocked = ArmorSkinVestSyntheticRegistry.IsSyntheticUnlocked(ch, player.GetFractionId(), text ?? string.Empty, browseMode, info);
		string text2 = ArmorSkinPlayerStore.DrawableKey(ch.Gender, drawable);
		bool flag = ch.ArmorSkinEquippedByDrawableKey.TryGetValue(text2, out var value);
		int num = ch.ArmorSkinEquippedByDrawableKey?.Count ?? 0;
		bool equipped = ((!isServiceDefault) ? (flag && value == id) : (num == 0 || (flag && value == id)));
		return new
		{
			id = id,
			title = title,
			category = "",
			variation = drawable,
			texture = texture,
			drawableKey = text2,
			imageUrl = "https://cdn.trace-rp.com/cloud/inventoryItems/items/57.png",
			unlocked = unlocked,
			equipped = equipped,
			isDefault = isServiceDefault,
			rarity = "gray"
		};
	}

	private static object MakeSkinPayload(CharacterData ch, ArmorSkinRow r, string? titleOverride)
	{
		string text = ArmorSkinPlayerStore.DrawableKey(ch.Gender, r.Variation.GetValueOrDefault());
		bool flag = ch.ArmorSkinEquippedByDrawableKey.TryGetValue(text, out var value);
		bool flag2 = ArmorSkinCatalog.IsPlayerLightDefaultArmorSkin(r);
		int num = ch.ArmorSkinEquippedByDrawableKey?.Count ?? 0;
		bool equipped = ((!flag2) ? (flag && value == r.Id) : (num == 0 || (flag && value == r.Id)));
		bool flag3 = ArmorSkinCatalog.IsFreeStandardSkin(r);
		return new
		{
			id = r.Id,
			title = (titleOverride ?? r.Title),
			category = "",
			variation = r.Variation,
			texture = r.Texture,
			drawableKey = text,
			imageUrl = ArmorSkinCase.PreviewUrl(r.Id),
			unlocked = (flag3 || ch.ArmorSkinUnlockIds.Contains(r.Id)),
			equipped = equipped,
			isDefault = flag2,
			rarity = ArmorSkinRarity.Normalize(r.Rarity)
		};
	}

	[CustomEvent("server.armorskins.equip")]
	public static void Equip(ExtPlayer player, string drawableKey, int skinId)
	{
		if (!InboundArgs.server_armorskins_equipArgs.TryParse(new object[2] { drawableKey, skinId }, out var dto, out var _))
		{
			return;
		}
		drawableKey = dto.A0;
		skinId = dto.A1;
		if (!player.IsCharacterData())
		{
			return;
		}
		CharacterData ch0 = player.GetCharacterData();
		if (ch0 != null)
		{
			string mode = (LastBrowseModeByCharUuid.TryGetValue(ch0.UUID, out string value) ? value : "player_light");
			int playerId = player.Value;
			int gen = player.SessionData?.SessionGeneration ?? 0;
			bool requireGen = player.SessionData != null;
			if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
			{
				try
				{
					bool ok = await ArmorSkinPlayerStore.SetEquippedAsync(ch0.UUID, ch0, live, drawableKey, skinId, mode, ct).ConfigureAwait(continueOnCapturedContext: false);
					await Trigger.RunOnMainThreadAsync(() =>
					{
						try
						{
							if (Trigger.TryResolvePlayer(playerId, gen, requireGen, out ExtPlayer player2) && player2.IsCharacterData())
							{
								CharacterData characterData = player2.GetCharacterData();
								if (characterData != null && characterData == ch0)
								{
									if (!ok)
									{
										Notify.Send(player2, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось применить скин.", 3000);
									}
									else
									{
										StoreLastEquippedArmorDrawableKey(characterData.UUID, drawableKey);
										Notify.Send(player2, NotifyType.Success, NotifyPosition.BottomCenter, "Скин брони обновлён.", 2500);
										characterData.UsedClothes?.Remove(9);
										characterData.Clothes?.Remove(9);
										NeptuneEvo.Chars.Repository.AccessoriesUse(player2, 7, toggled: true, characterData.Gender);
										ClothesComponents.UpdateClothes(player2);
										NeptuneEvo.Chars.Repository.SyncAccessorySlot7BodyArmorSkinDisplayData(player2, persistSql: true, notifyClient: true);
										string text = (LastBrowseModeByCharUuid.TryGetValue(characterData.UUID, out string value2) ? value2 : "player_light");
										if (text == "player_light")
										{
											NeptuneEvo.Chars.Repository.SyncAllLightCivilianBodyArmorSkinDisplayData(player2, notifyClient: true);
										}
										SendCatalog(player2, characterData, text);
									}
								}
							}
						}
						catch (Exception e2)
						{
							NeptuneEvo.Debugs.Repository.Exception(e2);
						}
					}, "Equip", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\ArmorSkins\\ArmorSkinRemote.cs", 262).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch (OperationCanceledException)
				{
				}
				catch (Exception e)
				{
					NeptuneEvo.Debugs.Repository.Exception(e);
					await Trigger.RunOnMainThreadAsync(() =>
					{
						if (Trigger.TryResolvePlayer(playerId, gen, requireGen, out ExtPlayer player2))
						{
							Notify.Send(player2, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось сохранить скин, повторите попытку", 3000);
						}
					}, "Equip", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\ArmorSkins\\ArmorSkinRemote.cs", 298).ConfigureAwait(continueOnCapturedContext: false);
				}
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Equip", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\ArmorSkins\\ArmorSkinRemote.cs", 257) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, повторите попытку", 3000);
			}
		}
	}
}
