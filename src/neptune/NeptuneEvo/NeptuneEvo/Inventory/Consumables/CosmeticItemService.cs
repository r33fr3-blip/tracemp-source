using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using MySqlConnector;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using NeptuneEvo.Inventory.Medical;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Inventory.Consumables;

public static class CosmeticItemService
{
	private static readonly nLog Log = new nLog("Inventory.CosmeticItemService");

	public static bool IsCosmetic(ItemId itemId)
	{
		if (itemId != ItemId.HairStyling)
		{
			return itemId == ItemId.IdentityCream;
		}
		return true;
	}

	public static async Task<bool> TryUseAsync(ExtPlayer player, string location, int index, InventoryItemData item)
	{
		if (!IsCosmetic(item.ItemId))
		{
			return false;
		}
		bool styling = item.ItemId == ItemId.HairStyling;
		DateTime until = DateTime.UtcNow.AddMilliseconds(styling ? 43200000 : 1800000);
		await FoodItemService.ConsumeAndApplyAsync(player, location, index, item, styling ? 4000 : 2400, (ExtPlayer current, SessionData session) =>
		{
			CharacterData characterData = current.GetCharacterData();
			if (characterData != null)
			{
				if (styling)
				{
					characterData.Time.StylingUntilUtc = until;
				}
				else
				{
					characterData.Time.IdentityCreamUntilUtc = until;
				}
				StartEffect(current, session, styling, until);
			}
		}, (ExtPlayer current, SessionData session) => (styling ? session.StylingUntil : session.IdentityCreamUntil) <= DateTime.UtcNow, (MySqlConnection connection, MySqlTransaction transaction, int uuid) => PersistExpiryAsync(connection, transaction, uuid, styling, until)).ConfigureAwait(continueOnCapturedContext: false);
		return true;
	}

	private static async Task PersistExpiryAsync(MySqlConnection connection, MySqlTransaction transaction, int uuid, bool styling, DateTime until)
	{
		await using MySqlCommand command = new MySqlCommand("UPDATE `characters` SET `time`=JSON_SET(IF(JSON_VALID(`time`) AND JSON_TYPE(`time`)='OBJECT',`time`,'{}'),@path,@until) WHERE `uuid`=@uuid", connection, transaction);
		command.Parameters.AddWithValue("@path", styling ? "$.StylingUntilUtc" : "$.IdentityCreamUntilUtc");
		command.Parameters.AddWithValue("@until", until.ToString("O", CultureInfo.InvariantCulture));
		command.Parameters.AddWithValue("@uuid", uuid);
		if (await command.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false) != 1)
		{
			throw new InventoryPlanFailedException("character_missing", "character_missing");
		}
	}

	public static void RestoreEffects(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		CharacterData characterData = player.GetCharacterData();
		if (sessionData != null && characterData != null)
		{
			StartEffect(player, sessionData, styling: true, characterData.Time.StylingUntilUtc);
			StartEffect(player, sessionData, styling: false, characterData.Time.IdentityCreamUntilUtc);
		}
	}

	private static void StartEffect(ExtPlayer player, SessionData session, bool styling, DateTime until)
	{
		string key = (styling ? "hairStyling" : "identityCream");
		string text = (styling ? session.TimersData.StylingTimer : session.TimersData.IdentityCreamTimer);
		if (text != null)
		{
			Timers.Stop(text);
		}
		if (styling)
		{
			session.StylingUntil = until;
		}
		else
		{
			session.IdentityCreamUntil = until;
			Trigger.SetSharedData(player, "IDENTITY_CREAM", until > DateTime.UtcNow);
		}
		if (until <= DateTime.UtcNow)
		{
			ClientEvents.client_removeEffect_Hud(player, key);
			return;
		}
		int num = Math.Max(1, (int)Math.Ceiling((until - DateTime.UtcNow).TotalSeconds));
		ClientEvents.client_addEffect_hud(player, key, num);
		int playerId = player.Value;
		int generation = session.SessionGeneration;
		int uuid = player.GetCharacterData()?.UUID ?? 0;
		string text2 = Timers.StartOnce(Math.Max(1, num * 1000), () =>
		{
			if (Trigger.TryGetPlayerGeneration(playerId, generation, out ExtPlayer player2))
			{
				CharacterData? characterData = player2.GetCharacterData();
				if (characterData != null && characterData.UUID == uuid && player2.GetSessionData() == session && !((styling ? session.StylingUntil : session.IdentityCreamUntil) != until))
				{
					if (styling)
					{
						session.StylingUntil = DateTime.MinValue;
					}
					else
					{
						session.IdentityCreamUntil = DateTime.MinValue;
						Trigger.SetSharedData(player2, "IDENTITY_CREAM", false);
					}
					ClientEvents.client_removeEffect_Hud(player2, key);
				}
			}
		}, isnapitask: true, "StartEffect", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Consumables\\CosmeticItemService.cs", 91);
		if (styling)
		{
			session.TimersData.StylingTimer = text2;
		}
		else
		{
			session.TimersData.IdentityCreamTimer = text2;
		}
	}

	public static bool HasStyling(ExtPlayer player)
	{
		return (player.GetCharacterData()?.Time.StylingUntilUtc ?? DateTime.MinValue) > DateTime.UtcNow;
	}

	public static async Task<bool> TryBlockShavingAsync(ExtPlayer player, ExtPlayer target, string location, int index, InventoryItemData item)
	{
		if (!(await Trigger.RunOnMainThreadAsync(() => HasStyling(target), "TryBlockShavingAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Consumables\\CosmeticItemService.cs", 118).ConfigureAwait(continueOnCapturedContext: false)))
		{
			return false;
		}
		(int Uuid, int Generation, int TargetUuid) identity = await Trigger.RunOnMainThreadAsync(() => (Uuid: player.GetCharacterData()?.UUID ?? 0, Generation: player.GetSessionData()?.SessionGeneration ?? 0, TargetUuid: target.GetCharacterData()?.UUID ?? 0), "TryBlockShavingAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Consumables\\CosmeticItemService.cs", 119).ConfigureAwait(continueOnCapturedContext: false);
		if (identity.Uuid <= 0 || identity.TargetUuid <= 0 || item.ItemId != ItemId.shaver || item.SqlId <= 0)
		{
			return true;
		}
		SessionData captured = await Trigger.RunOnMainThreadAsync(() =>
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null && !sessionData.ConsumableUsePending && !sessionData.MedicalUsePending && sessionData.SessionGeneration == identity.Generation && !sessionData.CuffedData.Cuffed && !sessionData.DeathData.InDeath && !sessionData.DeathData.IsDying && !player.IsInVehicle)
			{
				CharacterData? characterData = player.GetCharacterData();
				if (characterData != null && characterData.IsAlive && (!(location != "inventory") || !(location != "fastSlots")) && index >= 0 && index <= 32767)
				{
					sessionData.ConsumableUsePending = true;
					return sessionData;
				}
			}
			return (SessionData)null;
		}, "TryBlockShavingAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Consumables\\CosmeticItemService.cs", 124).ConfigureAwait(continueOnCapturedContext: false);
		if (captured == null)
		{
			return true;
		}
		SessionData targetSession = await Trigger.RunOnMainThreadAsync(() => target.GetSessionData(), "TryBlockShavingAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Consumables\\CosmeticItemService.cs", 136).ConfigureAwait(continueOnCapturedContext: false);
		bool result;
		try
		{
			string dataId = $"char_{identity.Uuid}";
			InventoryDomainService.ExecuteResult executeResult = await InventoryDomainService.ExecuteAsync($"styling_break:{identity.Uuid}:{item.SqlId}:{Guid.NewGuid():N}", "styling_break", identity.Uuid, InventoryWriteChannel.OrderedBagKeys(dataId), async (MySqlConnection connection, MySqlTransaction transaction) => ((List<ItemLedger.MutationSnap> Snaps, string? ResultJson))((!(await Trigger.RunOnMainThreadAsync((Func<bool>)CanBreak, "TryBlockShavingAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Consumables\\CosmeticItemService.cs", 157).ConfigureAwait(continueOnCapturedContext: false))) ? (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:stale_shaving") : (await MedicalItemService.ConsumeDoseAsync(connection, transaction, dataId, location, (short)index, item.SqlId, ItemId.shaver, 0, 0, null, CanBreak).ConfigureAwait(continueOnCapturedContext: false))), null, recordOperation: true, projectViaOutbox: true).ConfigureAwait(continueOnCapturedContext: false);
			if (MedicalItemService.IsCommitted(executeResult))
			{
				await InventoryDomainService.ApplyLocalProjectionAsync(executeResult.Snaps).ConfigureAwait(continueOnCapturedContext: false);
				await Trigger.RunOnMainThreadAsync(() =>
				{
					if (player.GetCharacterData()?.UUID == identity.Uuid && player.GetSessionData()?.SessionGeneration == identity.Generation)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Средство для укладки защищает волосы. Машинка для бритья сломалась.", 5000);
						NeptuneEvo.Chars.Repository.ResyncOpenInventoryUi(player);
					}
				}, "TryBlockShavingAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Consumables\\CosmeticItemService.cs", 165).ConfigureAwait(continueOnCapturedContext: false);
			}
			result = true;
		}
		finally
		{
			await Trigger.RunOnMainThreadAsync(() =>
			{
				if (player.GetCharacterData()?.UUID == identity.Uuid && player.GetSessionData()?.SessionGeneration == identity.Generation && player.GetSessionData() == captured)
				{
					captured.ConsumableUsePending = false;
					ClientEvents.client_inventory_UpdateSlot(player, location, index, JsonConvert.SerializeObject(NeptuneEvo.Chars.Repository.GetItemData(player, location, index)), false);
				}
			}, "TryBlockShavingAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Consumables\\CosmeticItemService.cs", 178).ConfigureAwait(continueOnCapturedContext: false);
		}
		return result;
		bool CanBreak()
		{
			SessionData sessionData = player.GetSessionData();
			InventoryItemData itemData = NeptuneEvo.Chars.Repository.GetItemData(player, location, index);
			if (player.GetCharacterData()?.UUID == identity.Uuid && sessionData != null && sessionData == captured && target.GetSessionData() == targetSession && !sessionData.CuffedData.Cuffed && !sessionData.DeathData.InDeath && !sessionData.DeathData.IsDying && !player.IsInVehicle)
			{
				CharacterData? characterData = player.GetCharacterData();
				if (characterData != null && characterData.IsAlive && sessionData.SessionGeneration == identity.Generation && target.GetCharacterData()?.UUID == identity.TargetUuid && HasStyling(target) && player.Dimension == target.Dimension && player.Position.DistanceTo(target.Position) <= 3f && itemData.SqlId == item.SqlId && itemData.ItemId == ItemId.shaver && !itemData.Locked)
				{
					ItemsTrade? itemsTrade = sessionData.ItemsTrade;
					if (itemsTrade == null)
					{
						return true;
					}
					return !itemsTrade.IsSqlReserved(itemData.SqlId);
				}
			}
			return false;
		}
	}

	public static async Task UseShaverAsync(ExtPlayer player, ExtPlayer target, string location, int index, InventoryItemData item, Action onConsumed)
	{
		var (session, character, targetSession, targetCharacter) = await Trigger.RunOnMainThreadAsync(() => (Session: player.GetSessionData(), Character: player.GetCharacterData(), TargetSession: target.GetSessionData(), TargetCharacter: target.GetCharacterData()), "UseShaverAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Consumables\\CosmeticItemService.cs", 193).ConfigureAwait(continueOnCapturedContext: false);
		if (session == null || character == null || targetSession == null || targetCharacter == null || item.ItemId != ItemId.shaver || item.SqlId <= 0 || index < 0 || index > 32767 || (location != "inventory" && location != "fastSlots") || !(await Trigger.RunOnMainThreadAsync(() =>
		{
			if (session.ConsumableUsePending || session.MedicalUsePending || !CanConsume())
			{
				return false;
			}
			session.ConsumableUsePending = true;
			return true;
		}, "UseShaverAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Consumables\\CosmeticItemService.cs", 220).ConfigureAwait(continueOnCapturedContext: false)))
		{
			return;
		}
		try
		{
			int num = 0;
			_ = num - 2;
			_ = 2;
			try
			{
				string dataId = $"char_{character.UUID}";
				InventoryDomainService.ExecuteResult executeResult = await InventoryDomainService.ExecuteAsync($"shaver_use:{character.UUID}:{item.SqlId}:{Guid.NewGuid():N}", "shaver_use", character.UUID, InventoryWriteChannel.OrderedBagKeys(dataId), async (MySqlConnection connection, MySqlTransaction transaction) =>
				{
					ItemLedger.SlotSnap slotSnap = (await ItemLedger.LoadSlotsForUpdateAsync(connection, transaction, dataId, location).ConfigureAwait(continueOnCapturedContext: false)).Find((ItemLedger.SlotSnap value) => !value.RamOnly && value.SlotId == index && value.AutoId == item.SqlId && value.ItemId == 395 && value.Count == 1);
					int remaining = default;
					bool flag = slotSnap == null || !TryGetNextShaverCharge(slotSnap.Data, out remaining);
					if (!flag)
					{
						flag = !(await Trigger.RunOnMainThreadAsync((Func<bool>)CanConsume, "UseShaverAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Consumables\\CosmeticItemService.cs", 238).ConfigureAwait(continueOnCapturedContext: false));
					}
					if (flag)
					{
						return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:stale_shaver");
					}
					if (remaining == 0)
					{
						ItemLedger.LedgerResult ledgerResult = await ItemLedger.ConsumeFromSlotAsync(connection, transaction, dataId, location, (short)index, 1).ConfigureAwait(continueOnCapturedContext: false);
						return (Snaps: ledgerResult.Snaps, ResultJson: ledgerResult.Ok ? null : "fail:stale_shaver");
					}
					return ((List<ItemLedger.MutationSnap> Snaps, string? ResultJson))(Snaps: await ItemLedger.UpdateDataInSlotAsync(connection, transaction, dataId, location, (short)index, remaining.ToString(CultureInfo.InvariantCulture)).ConfigureAwait(continueOnCapturedContext: false), ResultJson: null);
				}, null, recordOperation: true, projectViaOutbox: true).ConfigureAwait(continueOnCapturedContext: false);
				if (!MedicalItemService.IsCommitted(executeResult))
				{
					goto end_IL_02eb;
				}
				await InventoryDomainService.ApplyLocalProjectionAsync(executeResult.Snaps).ConfigureAwait(continueOnCapturedContext: false);
				await Trigger.RunOnMainThreadAsync(() =>
				{
					if (player.GetSessionData() == session && player.GetCharacterData() == character && target.GetSessionData() == targetSession && target.GetCharacterData() == targetCharacter)
					{
						onConsumed();
					}
				}, "UseShaverAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Consumables\\CosmeticItemService.cs", 252).ConfigureAwait(continueOnCapturedContext: false);
				goto end_IL_02d0;
				end_IL_02eb:;
			}
			catch (Exception arg)
			{
				Log.Write($"UseShaverAsync Exception: {arg}");
				goto end_IL_02d0;
			}
			end_IL_02d0:;
		}
		finally
		{
			await Trigger.RunOnMainThreadAsync(() =>
			{
				if (player.GetSessionData() == session && player.GetCharacterData() == character)
				{
					session.ConsumableUsePending = false;
					ClientEvents.client_inventory_UpdateSlot(player, location, index, JsonConvert.SerializeObject(NeptuneEvo.Chars.Repository.GetItemData(player, location, index)), false);
				}
			}, "UseShaverAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Consumables\\CosmeticItemService.cs", 265).ConfigureAwait(continueOnCapturedContext: false);
		}
		bool CanConsume()
		{
			InventoryItemData itemData = NeptuneEvo.Chars.Repository.GetItemData(player, location, index);
			HairData hairData = target.GetCustomization()?.Hair;
			if (player.GetSessionData() == session && player.GetCharacterData() == character && target.GetSessionData() == targetSession && target.GetCharacterData() == targetCharacter && !session.CuffedData.Cuffed && !session.DeathData.InDeath && !session.DeathData.IsDying && !player.IsInVehicle && character.IsAlive && player.Dimension == target.Dimension && player.Position.DistanceTo(target.Position) <= 2f && targetSession.CuffedData.Cuffed && (targetSession.CuffedData.CuffedByMafia || targetSession.CuffedData.CuffedByCop) && hairData != null && hairData.Hair != (targetCharacter.Gender ? 84 : 0) && (DateTime.Now - targetSession.LastHairChangeTime).TotalSeconds >= 10800.0 && !HasStyling(target) && itemData.SqlId == item.SqlId && itemData.ItemId == ItemId.shaver && !itemData.Locked)
			{
				ItemsTrade? itemsTrade = session.ItemsTrade;
				if (itemsTrade == null)
				{
					return true;
				}
				return !itemsTrade.IsSqlReserved(itemData.SqlId);
			}
			return false;
		}
	}

	private static bool TryGetNextShaverCharge(string? data, out int remaining)
	{
		remaining = 0;
		int result = 75;
		if (!string.IsNullOrWhiteSpace(data) && !int.TryParse(data, NumberStyles.Integer, CultureInfo.InvariantCulture, out result))
		{
			return false;
		}
		if (result <= 0 || result > 100)
		{
			return false;
		}
		remaining = result - 1;
		return true;
	}

	public static void OnDisconnect(ExtPlayer player)
	{
		TimersData timersData = player.GetSessionData()?.TimersData;
		if (timersData != null)
		{
			if (timersData.StylingTimer != null)
			{
				Timers.Stop(timersData.StylingTimer);
			}
			if (timersData.IdentityCreamTimer != null)
			{
				Timers.Stop(timersData.IdentityCreamTimer);
			}
		}
	}
}
