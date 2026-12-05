using System;
using System.Globalization;
using System.Threading.Tasks;
using GTANetworkAPI;
using MySqlConnector;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using NeptuneEvo.Players.Models;
using Redage.SDK;

namespace NeptuneEvo.Inventory.Consumables;

public static class FractionRewardItems
{
	public static ItemsInfo Letter { get; } = new ItemsInfo("Благодарственное письмо губернатора", "Повышает зарплату государственной фракции на 50% на 5 часов.", "inv-item-fraction", "Документы", NAPI.Util.GetHashKey("prop_cash_envelope_01"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
	{
		Weight = 0.1m,
		Width = 1,
		Height = 1,
		CanUse = true,
		CanQuickSlot = false,
		CanEquip = false,
		CanConfiscate = false,
		DropOnDeath = false,
		DropOnLogout = false,
		RemoveOnDemorgan = false
	};

	public static ItemsInfo Penny { get; } = new ItemsInfo("Счастливый пенни", "Расходуется автоматически за дополнительное вращение колеса удачи в казино. Один пенни — одно вращение.", "inv-item-fraction", "Особое", NAPI.Util.GetHashKey("ch_prop_arcade_fortune_coin_01a"), 1000, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
	{
		Weight = 0.007m,
		Width = 1,
		Height = 1,
		CanUse = false,
		CanQuickSlot = false,
		CanEquip = false,
		CanConfiscate = false,
		DropOnDeath = false,
		DropOnLogout = false,
		RemoveOnDemorgan = false
	};

	public static ItemsInfo Armor { get; } = new ItemsInfo("Сверхтяжёлый бронежилет", "Элемент индивидуальной защиты, прочность 150 единиц.", "inv-item-armor", "Броня", NAPI.Util.GetHashKey("prop_bodyarmour_02"), 1, new Vector3(0.0, 0.0, -0.88), new Vector3(90f, 90f, 0f), newItemType.Clothes)
	{
		Weight = 6m,
		Width = 4,
		Height = 3,
		CanUse = true,
		CanQuickSlot = false,
		CanEquip = false,
		CanConfiscate = true,
		DropOnDeath = false,
		DropOnLogout = false,
		RemoveOnDemorgan = false
	};

	public static async Task<bool> TryUseAsync(ExtPlayer player, string location, int index, InventoryItemData item)
	{
		if (item.ItemId == ItemId.LuckyPenny)
		{
			await Trigger.RunOnMainThreadAsync(() =>
			{
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Счастливый пенни расходуется автоматически при вращении колеса удачи в казино.", 4000);
			}, "TryUseAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Consumables\\FractionRewardItems.cs", 30).ConfigureAwait(continueOnCapturedContext: false);
			return true;
		}
		if (item.ItemId != ItemId.GovernorAppreciationLetter)
		{
			return false;
		}
		DateTime until = DateTime.UtcNow.AddMilliseconds(18000000.0);
		await FoodItemService.ConsumeAndApplyAsync(player, location, index, item, 1000, (ExtPlayer current, SessionData session) =>
		{
			CharacterData characterData = current.GetCharacterData();
			if (characterData != null)
			{
				characterData.Time.GovernorAppreciationUntilUtc = until;
				RestoreEffect(current);
			}
		}, (ExtPlayer current, SessionData session) => (current.GetCharacterData()?.Time.GovernorAppreciationUntilUtc ?? DateTime.MinValue) <= DateTime.UtcNow, async (MySqlConnection connection, MySqlTransaction transaction, int uuid) =>
		{
			await using MySqlCommand command = new MySqlCommand("UPDATE characters SET time=JSON_SET(IF(JSON_VALID(time) AND JSON_TYPE(time)='OBJECT',time,'{}'),'$.GovernorAppreciationUntilUtc',@until) WHERE uuid=@uuid", connection, transaction);
			command.Parameters.AddWithValue("@uuid", uuid);
			command.Parameters.AddWithValue("@until", until.ToString("O", CultureInfo.InvariantCulture));
			if (await command.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false) != 1)
			{
				throw new InventoryPlanFailedException("character_missing", "character_missing");
			}
		}).ConfigureAwait(continueOnCapturedContext: false);
		return true;
	}

	public static void RestoreEffect(ExtPlayer player)
	{
		int num = (int)Math.Ceiling(((player.GetCharacterData()?.Time.GovernorAppreciationUntilUtc ?? DateTime.MinValue) - DateTime.UtcNow).TotalSeconds);
		if (num > 0)
		{
			ClientEvents.client_addEffect_hud(player, "governorAppreciation", num);
		}
		else
		{
			ClientEvents.client_removeEffect_Hud(player, "governorAppreciation");
		}
	}
}
