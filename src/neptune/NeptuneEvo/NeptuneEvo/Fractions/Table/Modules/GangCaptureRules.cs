using System;
using System.Threading;
using NeptuneEvo.Anticheat;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.Events;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.World.War;
using NeptuneEvo.World.War.Models;
using Redage.SDK;

namespace NeptuneEvo.Fractions.Table.Modules;

public static class GangCaptureRules
{
	public readonly struct GangCaptureContext
	{
		public NeptuneEvo.World.War.Models.WarData War { get; }

		public CaptureMapGangActions.GangWarExtras Extras { get; }

		public GangCaptureContext(NeptuneEvo.World.War.Models.WarData war, CaptureMapGangActions.GangWarExtras extras)
		{
			War = war;
			Extras = extras;
		}
	}

	private static readonly nLog Log = new nLog("Fractions.Table.Modules.GangCaptureRules");

	public static bool TryGetGangCaptureContext(ExtPlayer player, out GangCaptureContext ctx)
	{
		ctx = default;
		SessionData sessionData = player?.GetSessionData();
		if (sessionData == null || !sessionData.WarData.IsWarZone)
		{
			return false;
		}
		if (!NeptuneEvo.World.War.Repository.Wars.TryGetValue(sessionData.WarData.WarId, out NeptuneEvo.World.War.Models.WarData value) || value.Type != WarType.Gangs)
		{
			return false;
		}
		if (!CaptureMapGangActions.TryGetExtras(value.Id, out CaptureMapGangActions.GangWarExtras extras) || extras == null)
		{
			extras = new CaptureMapGangActions.GangWarExtras();
		}
		ctx = new GangCaptureContext(value, extras);
		return true;
	}

	public static bool TryGetAllowedWeaponItemId(NeptuneEvo.World.War.Models.WarData war, out ItemId itemId)
	{
		itemId = ItemId.Debug;
		if (war == null || !GangCaptureWeapons.TryGetWeaponData(war.WeaponsCategory, out AirsoftWeaponData weaponData))
		{
			return false;
		}
		itemId = weaponData.weapon;
		return itemId != ItemId.Debug;
	}

	public static int GetAllowedWeaponHash(NeptuneEvo.World.War.Models.WarData war)
	{
		if (!TryGetAllowedWeaponItemId(war, out var itemId))
		{
			return 0;
		}
		return (int)WeaponRepository.GetHash(itemId.ToString());
	}

	public static bool PlayerHasAllowedWeapon(ExtPlayer player, ItemId weaponItemId)
	{
		if (weaponItemId == ItemId.Debug)
		{
			return false;
		}
		if (NeptuneEvo.Chars.Repository.isItem(player, "inventory", weaponItemId) == null)
		{
			return NeptuneEvo.Chars.Repository.isItem(player, "fastSlots", weaponItemId) != null;
		}
		return true;
	}

	public static bool ValidateZoneEntry(ExtPlayer player, NeptuneEvo.World.War.Models.WarData war, CaptureMapGangActions.GangWarExtras extras)
	{
		if (war == null || war.Type != WarType.Gangs)
		{
			return true;
		}
		if (!TryGetAllowedWeaponItemId(war, out var itemId))
		{
			return true;
		}
		if (PlayerHasAllowedWeapon(player, itemId))
		{
			return true;
		}
		string displayName = GangCaptureWeapons.GetDisplayName(war.WeaponsCategory);
		Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Нужно оружие: " + displayName + " — возьмите в инвентарь перед входом в зону", 4500);
		return false;
	}

	public static void EnforceOnZoneEntry(ExtPlayer player, NeptuneEvo.World.War.Models.WarData war, CaptureMapGangActions.GangWarExtras extras)
	{
		if (war != null && extras != null)
		{
			int uUID = player.GetUUID();
			if (!extras.Armor)
			{
				StripBodyArmor(player, extras, uUID);
			}
			else if (!extras.ArmorSnapshot.ContainsKey(uUID))
			{
				extras.ArmorSnapshot[uUID] = player.Armor;
			}
			if (!extras.Resist)
			{
				ClearDamageResist(player);
			}
			HolsterDisallowedWeapon(player, war);
		}
	}

	public static void EnforceOnRevive(ExtPlayer player)
	{
		if (TryGetGangCaptureContext(player, out var ctx))
		{
			EnforceOnZoneEntry(player, ctx.War, ctx.Extras);
		}
	}

	public static void RestoreOnZoneExit(ExtPlayer player, CaptureMapGangActions.GangWarExtras extras)
	{
		if (extras != null)
		{
			int uUID = player.GetUUID();
			if (extras.ArmorSnapshot.TryGetValue(uUID, out var value))
			{
				AnticheatTac.SetPlayerArmor(player, value);
				extras.ArmorSnapshot.Remove(uUID);
				NeptuneEvo.Chars.Repository.SyncEquippedBodyArmorItemData(player, value, persistSql: false, notifyClient: true);
			}
		}
	}

	public static bool CanEquipWeapon(ExtPlayer player, ItemId itemId)
	{
		if (!TryGetGangCaptureContext(player, out var ctx))
		{
			return true;
		}
		if (!NeptuneEvo.Chars.Repository.ItemsInfo.TryGetValue(itemId, out ItemsInfo value))
		{
			return true;
		}
		if (value.functionType != newItemType.Weapons && value.functionType != newItemType.MeleeWeapons)
		{
			return true;
		}
		if (!TryGetAllowedWeaponItemId(ctx.War, out var itemId2))
		{
			return true;
		}
		return itemId == itemId2;
	}

	public static bool CanEquipArmor(ExtPlayer player)
	{
		if (!TryGetGangCaptureContext(player, out var ctx))
		{
			return true;
		}
		return ctx.Extras.Armor;
	}

	public static bool CanUseResistItem(ExtPlayer player)
	{
		if (!TryGetGangCaptureContext(player, out var ctx))
		{
			return true;
		}
		return ctx.Extras.Resist;
	}

	public static bool IsWeaponHashAllowed(ExtPlayer player, int weaponHash)
	{
		if (weaponHash == 0 || weaponHash == -1569615261)
		{
			return true;
		}
		if (!TryGetGangCaptureContext(player, out var ctx))
		{
			return true;
		}
		int allowedWeaponHash = GetAllowedWeaponHash(ctx.War);
		if (allowedWeaponHash != 0)
		{
			return weaponHash == allowedWeaponHash;
		}
		return true;
	}

	public static void NotifyWeaponBlocked(ExtPlayer player)
	{
		if (TryGetGangCaptureContext(player, out var ctx))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Разрешено только: " + GangCaptureWeapons.GetDisplayName(ctx.War.WeaponsCategory), 3000);
		}
	}

	public static void NotifyArmorBlocked(ExtPlayer player)
	{
		Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Бронежилеты запрещены условиями капта", 3000);
	}

	public static void NotifyResistBlocked(ExtPlayer player)
	{
		Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Предметы с резистом запрещены условиями капта", 3000);
	}

	private static void HolsterDisallowedWeapon(ExtPlayer player, NeptuneEvo.World.War.Models.WarData war)
	{
		if (TryGetAllowedWeaponItemId(war, out var itemId))
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData?.ActiveWeap.Item != null && sessionData.ActiveWeap.Index != -1 && sessionData.ActiveWeap.Item.ItemId != itemId)
			{
				WeaponRepository.RemoveHands(player);
			}
		}
	}

	private static void ClearDamageResist(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData != null)
		{
			if (sessionData.TimersData.DamageResistTimer != null)
			{
				Timers.Stop(sessionData.TimersData.DamageResistTimer);
				sessionData.TimersData.DamageResistTimer = null;
			}
			sessionData.DamageResistBuff.Percent = 0;
			sessionData.DamageResistBuff.TimeLeft = 0;
			DamageResistHelper.ClearClient(player);
		}
	}

	private static void StripBodyArmor(ExtPlayer player, CaptureMapGangActions.GangWarExtras extras, int uuid)
	{
		SessionData sessionData = player.GetSessionData();
		CharacterData characterData = player.GetCharacterData();
		if (sessionData == null || characterData == null)
		{
			return;
		}
		if (!extras.ArmorSnapshot.ContainsKey(uuid))
		{
			extras.ArmorSnapshot[uuid] = player.Armor;
		}
		InventoryItemData itemData = NeptuneEvo.Chars.Repository.GetItemData(player, "accessories", 7);
		if (BodyArmorCatalog.IsBodyArmor(itemData.ItemId))
		{
			int maxArmor = BodyArmorCatalog.GetMaxArmor(itemData.ItemId);
			int armorHp = Math.Clamp(NeptuneEvo.Chars.Repository.ResolveEquippedBodyArmorHp(player, player.Armor), 0, maxArmor);
			itemData.Data = BodyArmorSerial.DataWithArmorHpLeavingBodyArmorSlot(itemData.Data ?? "", armorHp, maxArmor);
			string locationName = $"char_{characterData.UUID}";
			int maxSlots = NeptuneEvo.Chars.Repository.InventoryMaxSlots["inventory"];
			InventoryItemData vestItem = itemData;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				try
				{
					if (await NeptuneEvo.Chars.Repository.AddItemAsync(player, locationName, "inventory", vestItem, maxSlots).ConfigureAwait(continueOnCapturedContext: false) >= 0)
					{
						NeptuneEvo.Chars.Repository.ClearSlotAfterSqlMove(player, "accessories", 7);
					}
				}
				catch (Exception arg)
				{
					Log.Write($"StripBodyArmor Exception: {arg}");
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "StripBodyArmor", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Table\\Modules\\GangCaptureRules.cs", 250) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
		AnticheatTac.SetPlayerArmor(player, 0);
		sessionData.ArmorHealth = 0;
		NeptuneEvo.Chars.Repository.SyncEquippedBodyArmorItemData(player, 0, persistSql: false, notifyClient: true);
	}
}
