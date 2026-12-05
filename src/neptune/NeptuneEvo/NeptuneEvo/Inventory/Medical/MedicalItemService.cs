using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using MySqlConnector;
using NeptuneEvo.Anticheat;
using NeptuneEvo.BattlePass;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Fractions;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Utils.Sync;
using NeptuneEvo.World.War.Models;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Inventory.Medical;

public static class MedicalItemService
{
	private static readonly nLog Log = new nLog("MedicalItemService");

	public static bool IsMedical(ItemId itemId)
	{
		if (NeptuneEvo.Chars.Repository.ItemsInfo.TryGetValue(itemId, out ItemsInfo value))
		{
			return value.Type == "Медицина";
		}
		return false;
	}

	public static bool IsHealthKit(ItemId itemId)
	{
		if (itemId != ItemId.HealthKit && itemId != ItemId.ImprovedHealthKit && itemId != ItemId.LargeHealthKit)
		{
			return itemId == ItemId.AntiqueHealthKit;
		}
		return true;
	}

	public static bool IsEpinephrine(ItemId itemId)
	{
		if (itemId != ItemId.Epinephrine && itemId != ItemId.ExpiredEpinephrine)
		{
			return itemId == ItemId.ImprovedEpinephrine;
		}
		return true;
	}

	public static bool IsDefibrillator(ItemId itemId)
	{
		if (itemId != ItemId.defibrillator && itemId != ItemId.ExpiredDefibrillator)
		{
			return itemId == ItemId.DefibrillatorMk2;
		}
		return true;
	}

	public static bool IsSelfReanimation(ItemId itemId)
	{
		if (itemId != ItemId.self_reanimation)
		{
			return itemId == ItemId.ImprovedSelfReanimation;
		}
		return true;
	}

	public static bool CanHealTarget(ItemId itemId)
	{
		if (!IsHealthKit(itemId) && !IsEpinephrine(itemId) && !IsDefibrillator(itemId))
		{
			return itemId == ItemId.CodeineTablets;
		}
		return true;
	}

	public static bool CanReviveTarget(ItemId itemId)
	{
		if (!IsHealthKit(itemId) && !IsEpinephrine(itemId))
		{
			return IsDefibrillator(itemId);
		}
		return true;
	}

	public static bool CanUseSelf(ItemId itemId)
	{
		if (IsMedical(itemId) && NeptuneEvo.Chars.Repository.ItemsInfo[itemId].CanUse == true)
		{
			return itemId != ItemId.MedicalBag;
		}
		return false;
	}

	public static int GetHealingAmount(ItemId itemId)
	{
		return itemId switch
		{
			ItemId.HealthKit => 50, 
			ItemId.ImprovedHealthKit => 75, 
			ItemId.AntiqueHealthKit => 50, 
			ItemId.LargeHealthKit => 100, 
			ItemId.CodeineTablets => 100, 
			ItemId.Epinephrine => 100, 
			ItemId.ExpiredEpinephrine => 100, 
			ItemId.ImprovedEpinephrine => 100, 
			_ => 0, 
		};
	}

	public static int GetReviveDelayMs(ItemId itemId)
	{
		if (itemId != ItemId.ImprovedEpinephrine)
		{
			if (!IsHealthKit(itemId) && !IsEpinephrine(itemId))
			{
				return 3500;
			}
			return 10000;
		}
		return 5000;
	}

	public static int GetInitialDefibrillatorCharges(ItemId itemId)
	{
		return itemId switch
		{
			ItemId.defibrillator => 350, 
			ItemId.ExpiredDefibrillator => 200, 
			ItemId.DefibrillatorMk2 => 1500, 
			_ => 0, 
		};
	}

	public static int GetReviveHealth(ExtPlayer player, ItemId itemId)
	{
		SessionData sessionData = player.GetSessionData();
		int num = (IsHealthKit(itemId) ? GetHealingAmount(itemId) : 100);
		return Math.Min(100, (int)Math.Round((double)num * ((sessionData == null) ? 1.0 : GetHealingMultiplier(sessionData)), MidpointRounding.AwayFromZero));
	}

	public static int GetSelfReviveDelayMs(ItemId itemId)
	{
		if (itemId != ItemId.ImprovedSelfReanimation)
		{
			return 15000;
		}
		return 10000;
	}

	public static int GetSelfReviveHealth(ItemId itemId)
	{
		if (itemId != ItemId.ImprovedSelfReanimation)
		{
			return 15;
		}
		return 30;
	}

	public static bool IsCommitted(InventoryDomainService.ExecuteResult result)
	{
		if (result.Ok)
		{
			string? resultJson = result.ResultJson;
			if (resultJson == null || !resultJson.StartsWith("fail:", StringComparison.Ordinal))
			{
				if (result.Snaps.Count <= 0)
				{
					return result.ResultJson == "saved_epinephrine";
				}
				return true;
			}
		}
		return false;
	}

	public static async Task PrepareOwnedMedicalItemsAsync(ExtPlayer player)
	{
		await MedicalBagService.PrepareOwnedBagsAsync(player).ConfigureAwait(continueOnCapturedContext: false);
		int backpackId = await Main.RunOnMainAsync(() => NeptuneEvo.Chars.Repository.isBackpackItemsData(player), "PrepareOwnedMedicalItemsAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Medical\\MedicalItemService.cs", 86).ConfigureAwait(continueOnCapturedContext: false);
		if (backpackId > 0)
		{
			await LocationHydrationFlight.EnsureAsync($"backpack_{backpackId}", () => NeptuneEvo.Chars.Repository.TryEnsureLoaded($"backpack_{backpackId}")).ConfigureAwait(continueOnCapturedContext: false);
		}
	}

	public static bool TryResolveOwnedDefibrillator(ExtPlayer player, ItemId itemId, out ItemStruct item, out string dataId, out string location, int sqlId = 0)
	{
		if (itemId == ItemId.Debug && sqlId == 0 && TryResolveOwnedDefibrillator(player, ItemId.DefibrillatorMk2, out item, out dataId, out location))
		{
			return true;
		}
		item = new ItemStruct(null, -1, null);
		dataId = "";
		location = "";
		int num = player.GetCharacterData()?.UUID ?? 0;
		SessionData sessionData = player.GetSessionData();
		if (num <= 0 || sessionData == null || sessionData.LookingStats)
		{
			return false;
		}
		List<(string, string)> list = new List<(string, string)> { ($"char_{num}", "inventory") };
		InventoryItemData itemData = NeptuneEvo.Chars.Repository.GetItemData(player, "accessories", 8);
		if (itemData.ItemId == ItemId.Bag && itemData.SqlId > 0 && !itemData.Locked)
		{
			ItemsTrade? itemsTrade = sessionData.ItemsTrade;
			if (itemsTrade == null || !itemsTrade.IsSqlReserved(itemData.SqlId))
			{
				list.Add(($"backpack_{itemData.SqlId}", "backpack"));
			}
		}
		foreach (var item2 in list)
		{
			if (!NeptuneEvo.Chars.Repository.ItemsData.TryGetRaw(item2.Item1, out ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>> value) || value == null || !value.TryGetValue(item2.Item2, out var value2))
			{
				continue;
			}
			foreach (KeyValuePair<int, InventoryItemData> item3 in value2)
			{
				InventoryItemData value3 = item3.Value;
				if (value3 != null && IsDefibrillator(value3.ItemId) && (itemId == ItemId.Debug || value3.ItemId == itemId) && (sqlId <= 0 || value3.SqlId == sqlId) && value3.SqlId > 0 && value3.Count >= 1 && !value3.Locked)
				{
					ItemsTrade? itemsTrade2 = sessionData.ItemsTrade;
					if ((itemsTrade2 == null || !itemsTrade2.IsSqlReserved(value3.SqlId)) && HasUsableCharges(value3.Data))
					{
						item = new ItemStruct(item2.Item2, item3.Key, value3);
						(dataId, location) = item2;
						return true;
					}
				}
			}
		}
		return false;
	}

	public static bool CanAccessOwnedDefibrillator(ExtPlayer player, string dataId, string location, int slot, int sqlId)
	{
		if (TryResolveOwnedDefibrillator(player, ItemId.Debug, out ItemStruct item, out string dataId2, out string location2, sqlId) && dataId2 == dataId && location2 == location)
		{
			return item.Index == slot;
		}
		return false;
	}

	public static int GetPreservationDeviceSqlId(ExtPlayer player)
	{
		if (!TryResolveOwnedDefibrillator(player, ItemId.DefibrillatorMk2, out ItemStruct item, out string _, out string _))
		{
			return 0;
		}
		return item.Item.SqlId;
	}

	private static bool HasUsableCharges(string? data)
	{
		if (!string.IsNullOrWhiteSpace(data))
		{
			if (int.TryParse(data, out var result))
			{
				return result > 0;
			}
			return false;
		}
		return true;
	}

	private static async Task<bool> ValidateOwnedBackpackAsync(MySqlConnection connection, MySqlTransaction transaction, int uuid, string dataId)
	{
		if (dataId == $"char_{uuid}")
		{
			return true;
		}
		if (!dataId.StartsWith("backpack_", StringComparison.Ordinal) || !int.TryParse(dataId.Substring(9), out var backpackId))
		{
			return false;
		}
		return (await ItemLedger.LoadSlotsForUpdateAsync(connection, transaction, $"char_{uuid}", "accessories").ConfigureAwait(continueOnCapturedContext: false)).Exists((ItemLedger.SlotSnap row) => !row.RamOnly && row.AutoId == backpackId && row.SlotId == 8 && row.ItemId == -5 && row.Count == 1);
	}

	public static async Task<(List<ItemLedger.MutationSnap> Snaps, string? ResultJson)> ConsumeRevivalAsync(MySqlConnection connection, MySqlTransaction transaction, int uuid, ItemStruct dose, string doseDataId, string doseLocation, ItemStruct? device, string deviceDataId, string deviceLocation, Func<bool> validate)
	{
		InventoryItemData doseItem = dose.Item;
		bool flag = !(await ItemLedger.LoadSlotsForUpdateAsync(connection, transaction, doseDataId, doseLocation).ConfigureAwait(continueOnCapturedContext: false)).Exists((ItemLedger.SlotSnap row) => !row.RamOnly && row.AutoId == doseItem.SqlId && row.SlotId == dose.Index && row.ItemId == (short)doseItem.ItemId && row.Count > 0) || !IsEpinephrine(doseItem.ItemId);
		if (!flag)
		{
			flag = !(await MedicalBagService.ValidateOwnedContainerAsync(connection, transaction, uuid, doseDataId).ConfigureAwait(continueOnCapturedContext: false));
		}
		if (flag)
		{
			return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:stale_slot");
		}
		if (device?.Item != null)
		{
			InventoryItemData deviceItem = device.Item;
			flag = !(await ItemLedger.LoadSlotsForUpdateAsync(connection, transaction, deviceDataId, deviceLocation).ConfigureAwait(continueOnCapturedContext: false)).Exists((ItemLedger.SlotSnap row) => !row.RamOnly && row.AutoId == deviceItem.SqlId && row.SlotId == device.Index && row.ItemId == (short)deviceItem.ItemId && row.Count > 0 && HasUsableCharges(row.Data));
			if (!flag)
			{
				flag = !(await ValidateOwnedBackpackAsync(connection, transaction, uuid, deviceDataId).ConfigureAwait(continueOnCapturedContext: false));
			}
			if (flag)
			{
				return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:stale_device");
			}
		}
		if (!(await Main.RunOnMainAsync(validate, "ConsumeRevivalAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Medical\\MedicalItemService.cs", 168).ConfigureAwait(continueOnCapturedContext: false)))
		{
			return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:cancelled");
		}
		List<ItemLedger.MutationSnap> mutations = new List<ItemLedger.MutationSnap>();
		ItemStruct? itemStruct = device;
		if (itemStruct == null || itemStruct.Item?.ItemId != ItemId.DefibrillatorMk2 || ThreadSafeRandom.Next(0, 100) >= 20)
		{
			(List<ItemLedger.MutationSnap>, string) tuple = await ConsumeDoseAsync(connection, transaction, doseDataId, doseLocation, (short)dose.Index, doseItem.SqlId, doseItem.ItemId, 0, 0, null, validate).ConfigureAwait(continueOnCapturedContext: false);
			if (tuple.Item2?.StartsWith("fail:", StringComparison.Ordinal) ?? false)
			{
				throw new InventoryPlanFailedException("stale_slot", tuple.Item2);
			}
			mutations.AddRange(tuple.Item1);
		}
		if (device?.Item != null)
		{
			(List<ItemLedger.MutationSnap>, string) tuple2 = await ConsumeDoseAsync(connection, transaction, deviceDataId, deviceLocation, (short)device.Index, device.Item.SqlId, device.Item.ItemId, 0, 0, null, validate).ConfigureAwait(continueOnCapturedContext: false);
			if (tuple2.Item2?.StartsWith("fail:", StringComparison.Ordinal) ?? false)
			{
				throw new InventoryPlanFailedException("stale_device", tuple2.Item2);
			}
			mutations.AddRange(tuple2.Item1);
		}
		return (Snaps: mutations, ResultJson: null);
	}

	private static bool IsInCapture(SessionData session)
	{
		if (session.WarData.IsWarZone)
		{
			if (session.WarData.Type != WarType.Gangs)
			{
				return session.WarData.Type == WarType.OrgWarZone;
			}
			return true;
		}
		return false;
	}

	private static bool CanAct(ExtPlayer player, SessionData session)
	{
		if (session.IsConnect && !session.CuffedData.Cuffed && !session.DeathData.IsDying && !session.DeathData.InDeath && !session.DeathData.HospitalTransitionStarted && !session.AntiAnimDown)
		{
			return player.Health > 0;
		}
		return false;
	}

	private static double GetHealingMultiplier(SessionData session)
	{
		if (!(session.HealingStimulatorUntil > DateTime.UtcNow) || IsInCapture(session))
		{
			return 1.0;
		}
		return 1.3;
	}

	public static void ApplyHealing(ExtPlayer player, int amount)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData != null && !sessionData.DeathData.InDeath && !sessionData.DeathData.IsDying && player.Health > 0 && amount > 0)
		{
			AnticheatTac.AddPlayerHealth(player, (int)Math.Round((double)amount * GetHealingMultiplier(sessionData), MidpointRounding.AwayFromZero));
		}
	}

	public static async Task<(List<ItemLedger.MutationSnap> Snaps, string? ResultJson)> ConsumeDoseAsync(MySqlConnection connection, MySqlTransaction transaction, string dataId, string location, short slot, int sqlId, ItemId itemId, int preservationDeviceSqlId = 0, int actorUuid = 0, Func<bool>? validatePreservation = null, Func<bool>? validateConsumption = null, Func<ItemLedger.SlotSnap, bool>? validateRow = null)
	{
		List<ItemLedger.SlotSnap> list = await ItemLedger.LoadSlotsForUpdateAsync(connection, transaction, dataId, location).ConfigureAwait(continueOnCapturedContext: false);
		ItemLedger.SlotSnap row = list.Find((ItemLedger.SlotSnap value) => !value.RamOnly && value.SlotId == slot && value.AutoId == sqlId && value.ItemId == (short)itemId && value.Count >= 1);
		if (row == null || (validateRow != null && !validateRow(row)))
		{
			return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:stale_slot");
		}
		bool savedEpinephrine = false;
		bool flag;
		if (IsEpinephrine(itemId) && preservationDeviceSqlId > 0 && actorUuid > 0)
		{
			List<ItemLedger.SlotSnap> list2 = ((!(dataId == $"char_{actorUuid}") || !(location == "inventory")) ? (await ItemLedger.LoadSlotsForUpdateAsync(connection, transaction, $"char_{actorUuid}", "inventory").ConfigureAwait(continueOnCapturedContext: false)) : list);
			List<ItemLedger.SlotSnap> inventory = list2;
			if (!inventory.Exists((ItemLedger.SlotSnap value) => value.AutoId == preservationDeviceSqlId))
			{
				ItemLedger.SlotSnap slotSnap = (await ItemLedger.LoadSlotsForUpdateAsync(connection, transaction, $"char_{actorUuid}", "accessories").ConfigureAwait(continueOnCapturedContext: false)).Find((ItemLedger.SlotSnap value) => !value.RamOnly && value.SlotId == 8 && value.ItemId == -5 && value.Count == 1);
				if (slotSnap != null)
				{
					inventory = await ItemLedger.LoadSlotsForUpdateAsync(connection, transaction, $"backpack_{slotSnap.AutoId}", "backpack").ConfigureAwait(continueOnCapturedContext: false);
				}
			}
			flag = inventory.Exists((ItemLedger.SlotSnap value) => !value.RamOnly && value.AutoId == preservationDeviceSqlId && value.ItemId == 627 && value.Count > 0 && HasUsableCharges(value.Data)) && validatePreservation != null;
			if (flag)
			{
				flag = await Main.RunOnMainAsync(validatePreservation, "ConsumeDoseAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Medical\\MedicalItemService.cs", 238).ConfigureAwait(continueOnCapturedContext: false);
			}
			if (flag && ThreadSafeRandom.Next(0, 100) < 20)
			{
				savedEpinephrine = true;
			}
		}
		flag = validateConsumption != null;
		if (flag)
		{
			flag = !(await Main.RunOnMainAsync(validateConsumption, "ConsumeDoseAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Medical\\MedicalItemService.cs", 241).ConfigureAwait(continueOnCapturedContext: false));
		}
		if (flag)
		{
			return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:cancelled");
		}
		if (savedEpinephrine)
		{
			return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "saved_epinephrine");
		}
		if (IsDefibrillator(itemId))
		{
			bool flag2 = int.TryParse(row.Data, out var result);
			if ((!flag2 && !string.IsNullOrWhiteSpace(row.Data)) || (flag2 && result <= 0))
			{
				return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:invalid_charges");
			}
			if (!flag2 || result > 1)
			{
				string itemData = (flag2 ? (result - 1).ToString() : "99");
				return (Snaps: await ItemLedger.UpdateDataInSlotAsync(connection, transaction, dataId, location, slot, itemData).ConfigureAwait(continueOnCapturedContext: false), ResultJson: null);
			}
		}
		ItemLedger.LedgerResult ledgerResult = await ItemLedger.ConsumeFromSlotAsync(connection, transaction, dataId, location, slot, 1).ConfigureAwait(continueOnCapturedContext: false);
		return (Snaps: ledgerResult.Snaps, ResultJson: ledgerResult.Ok ? null : "fail:stale_slot");
	}

	public static async Task<bool> TryUseAsync(ExtPlayer player, string location, int index, InventoryItemData expected)
	{
		ItemId itemId = expected.ItemId;
		int sqlId = expected.SqlId;
		string itemData = expected.Data;
		if (!IsMedical(itemId) || itemId == ItemId.MedicalBag)
		{
			return false;
		}
		if (IsSelfReanimation(itemId))
		{
			await Trigger.RunOnMainThreadAsync(() =>
			{
				Ems.Player_Self_Reanimation(player, itemId);
				NeptuneEvo.Chars.Repository.ResyncOpenInventoryUi(player);
			}, "TryUseAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Medical\\MedicalItemService.cs", 271).ConfigureAwait(continueOnCapturedContext: false);
			return true;
		}
		SessionData session = null;
		int uuid = 0;
		int playerId = 0;
		int generation = 0;
		int epoch = 0;
		int revision = 0;
		string dataId = "";
		string sqlLocation = location;
		if (!(await Main.RunOnMainAsync(() =>
		{
			session = player.GetSessionData();
			CharacterData characterData = player.GetCharacterData();
			if (session == null || characterData == null || !CanAct(player, session) || session.MedicalUsePending || session.ConsumableUsePending)
			{
				return false;
			}
			if (!CanUseSelf(itemId))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Этот предмет применяется к другому человеку через меню G", 3000);
				return false;
			}
			if (location == "fastSlots" && NeptuneEvo.Chars.Repository.ItemsInfo[itemId].CanQuickSlot == false)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Этот предмет нельзя применять из быстрого слота", 3000);
				return false;
			}
			if (location == "other")
			{
				dataId = session.InventoryOtherLocationName ?? "";
				sqlLocation = "container";
				if (!MedicalBagService.IsContainer(dataId) || NeptuneEvo.Chars.Repository.ItemsInfo[itemId].CanMedicalBag != true || !MedicalBagService.CanAccessOwnedMedicalLocation(player, dataId, sqlLocation, sqlId))
				{
					return false;
				}
			}
			else
			{
				if (!(location == "inventory") && !(location == "fastSlots"))
				{
					return false;
				}
				dataId = $"char_{characterData.UUID}";
			}
			InventoryItemData itemData2 = NeptuneEvo.Chars.Repository.GetItemData(player, location, index);
			if (itemData2.SqlId == sqlId && itemData2.ItemId == itemId && itemData2.Count >= 1 && itemData2.SqlId > 0 && !itemData2.Locked)
			{
				ItemsTrade? itemsTrade = session.ItemsTrade;
				if (itemsTrade == null || !itemsTrade.IsSqlReserved(itemData2.SqlId))
				{
					if (WorkToolHandLogic.ShouldBlockConsumableUse(player))
					{
						WorkToolHandLogic.NotifyHandsBusy(player);
						return false;
					}
					bool flag = itemId == ItemId.RecoveryCapsules || itemId == ItemId.HealingStimulator;
					if (flag && IsInCapture(session))
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Этот предмет нельзя использовать на капте", 3000);
						return false;
					}
					if ((itemId == ItemId.HealingStimulator && session.HealingStimulatorUntil > DateTime.UtcNow) || (itemId == ItemId.RecoveryCapsules && session.RecoveryCapsulesUntil > DateTime.UtcNow))
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Эффект этого предмета уже действует", 3000);
						return false;
					}
					if (!flag && (player.Health >= 100 || session.TimingsData.NextMedKit > DateTime.Now))
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, (player.Health >= 100) ? "У вас полное здоровье" : "Подождите перед следующим лечением", 3000);
						return false;
					}
					uuid = characterData.UUID;
					playerId = player.Value;
					generation = session.SessionGeneration;
					epoch = session.DeathData.DeathEpoch;
					revision = ++session.MedicalUseRevision;
					session.MedicalUsePending = true;
					return true;
				}
			}
			return false;
		}, "TryUseAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Medical\\MedicalItemService.cs", 286).ConfigureAwait(continueOnCapturedContext: false)) || session == null)
		{
			await Trigger.RunOnMainThreadAsync(() =>
			{
				AcknowledgeUse(player, location, index);
			}, "TryUseAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Medical\\MedicalItemService.cs", 350).ConfigureAwait(continueOnCapturedContext: false);
			return true;
		}
		SessionData capturedSession = session;
		try
		{
			int num = 0;
			_ = num - 3;
			_ = 2;
			try
			{
				InventoryDomainService.ExecuteResult result = await InventoryDomainService.ExecuteAsync($"medical:use:{uuid}:{Guid.NewGuid():N}", "medical_use", uuid, InventoryWriteChannel.OrderedBagKeys($"char_{uuid}", dataId), async (MySqlConnection connection, MySqlTransaction transaction) =>
				{
					int preservationDeviceSqlId = 0;
					bool flag = !(await Main.RunOnMainAsync(() =>
					{
						if (!IsCurrent(out var current))
						{
							return false;
						}
						if ((itemId == ItemId.RecoveryCapsules || itemId == ItemId.HealingStimulator) && IsInCapture(capturedSession))
						{
							return false;
						}
						preservationDeviceSqlId = GetPreservationDeviceSqlId(current);
						return MedicalBagService.CanAccessOwnedMedicalLocation(current, dataId, sqlLocation, sqlId) && !(capturedSession.ItemsTrade?.IsSqlReserved(sqlId) ?? false);
					}, "TryUseAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Medical\\MedicalItemService.cs", 364).ConfigureAwait(continueOnCapturedContext: false));
					if (!flag)
					{
						flag = !(await MedicalBagService.ValidateOwnedContainerAsync(connection, transaction, uuid, dataId).ConfigureAwait(continueOnCapturedContext: false));
					}
					return ((List<ItemLedger.MutationSnap> Snaps, string? ResultJson))(flag ? (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:cancelled") : (await ConsumeDoseAsync(connection, transaction, dataId, sqlLocation, (short)index, sqlId, itemId, preservationDeviceSqlId, uuid, () => IsCurrent(out var current) && GetPreservationDeviceSqlId(current) == preservationDeviceSqlId, () => IsCurrent(out var current) && MedicalBagService.CanAccessOwnedMedicalLocation(current, dataId, sqlLocation, sqlId) && ((itemId != ItemId.RecoveryCapsules && itemId != ItemId.HealingStimulator) || !IsInCapture(capturedSession))).ConfigureAwait(continueOnCapturedContext: false)));
				}, null, recordOperation: true, projectViaOutbox: true).ConfigureAwait(continueOnCapturedContext: false);
				if (IsCommitted(result))
				{
					await InventoryDomainService.ApplyLocalProjectionAsync(result.Snaps).ConfigureAwait(continueOnCapturedContext: false);
				}
				await Trigger.RunOnMainThreadAsync(() =>
				{
					if (IsCurrent(out var current))
					{
						NeptuneEvo.Chars.Repository.ResyncOpenInventoryUi(current);
						if (!IsCommitted(result))
						{
							Notify.Send(current, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось использовать медицинский предмет", 3000);
						}
						else
						{
							if (itemId == ItemId.HealingStimulator)
							{
								StartStimulator(current, capturedSession);
							}
							else if (itemId == ItemId.RecoveryCapsules)
							{
								StartRecovery(current, capturedSession);
							}
							else
							{
								ApplyHealing(current, GetHealingAmount(itemId));
								capturedSession.TimingsData.NextMedKit = DateTime.Now.AddSeconds(15.0);
							}
							BeginUseAnimation(current, itemId);
							NeptuneEvo.BattlePass.Repository.UpdateReward(current, 94);
							Notify.Send(current, NotifyType.Info, NotifyPosition.BottomCenter, "Вы использовали " + NeptuneEvo.Chars.Repository.ItemsInfo[itemId].Name, 3000);
							GameLog.Items($"usedItem({sqlId})", dataId, (int)itemId, 1, itemData ?? "");
						}
					}
				}, "TryUseAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Medical\\MedicalItemService.cs", 385).ConfigureAwait(continueOnCapturedContext: false);
			}
			catch (Exception arg)
			{
				Log.Write($"Medical use Exception: {arg}");
			}
		}
		finally
		{
			await Trigger.RunOnMainThreadAsync(() =>
			{
				if (Trigger.TryGetPlayerGeneration(playerId, generation, out ExtPlayer player2) && player2.GetSessionData() == capturedSession && capturedSession.MedicalUseRevision == revision)
				{
					capturedSession.MedicalUsePending = false;
					AcknowledgeUse(player2, location, index);
				}
			}, "TryUseAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Medical\\MedicalItemService.cs", 415).ConfigureAwait(continueOnCapturedContext: false);
		}
		return true;
		bool IsCurrent(out ExtPlayer current)
		{
			if (Trigger.TryGetPlayerGeneration(playerId, generation, out current) && current.GetUUID() == uuid && current.GetSessionData() == capturedSession && capturedSession.DeathData.DeathEpoch == epoch && capturedSession.MedicalUseRevision == revision && capturedSession.MedicalUsePending)
			{
				return CanAct(current, capturedSession);
			}
			return false;
		}
	}

	private static void AcknowledgeUse(ExtPlayer player, string location, int index)
	{
		if (player.IsCharacterData() && index >= 0 && index <= 32767)
		{
			ClientEvents.client_inventory_UpdateSlot(player, location, index, JsonConvert.SerializeObject(NeptuneEvo.Chars.Repository.GetItemData(player, location, index)), false);
		}
	}

	public static void BeginUseAnimation(ExtPlayer player, ItemId itemId)
	{
		SessionData session = player.GetSessionData();
		CharacterData character = player.GetCharacterData();
		ClientEvents.blockMove(player, true);
		Sounds.PlaySelfAndNearby(player, "inventory/medkit");
		Trigger.PlayTimedUseAnimation(player, "amb@code_human_wander_texting_fat@female@enter", "enter", 49, 3000, FinishUse, IsHealthKit(itemId) ? "HealthKit" : null, skipPlayIfInVehicle: true, FinishUse);
		void FinishUse()
		{
			if (player.GetSessionData() == session && player.GetCharacterData() == character)
			{
				if (IsHealthKit(itemId))
				{
					Attachments.RemoveAttachment(player, Attachments.AttachmentsName.HealthKit);
				}
				ClientEvents.blockMove(player, false);
			}
		}
	}

	public static void HealTarget(ExtPlayer player, ExtPlayer target, ItemStruct item, string dataId, string location)
	{
		SessionData session = player.GetSessionData();
		SessionData targetSession = target.GetSessionData();
		InventoryItemData item2 = item.Item;
		int uuid;
		int targetUuid;
		int playerId;
		int targetId;
		int generation;
		int targetGeneration;
		int epoch;
		int targetEpoch;
		int revision;
		if (session != null && targetSession != null && item2 != null && CanAct(player, session) && !session.MedicalUsePending && !session.ConsumableUsePending && CanHealTarget(item2.ItemId) && !IsDefibrillator(item2.ItemId) && target.Health < 100 && target.Health > 0 && !targetSession.DeathData.InDeath && !targetSession.DeathData.IsDying)
		{
			uuid = player.GetUUID();
			targetUuid = target.GetUUID();
			playerId = player.Value;
			targetId = target.Value;
			generation = session.SessionGeneration;
			targetGeneration = targetSession.SessionGeneration;
			epoch = session.DeathData.DeathEpoch;
			targetEpoch = targetSession.DeathData.DeathEpoch;
			revision = ++session.MedicalUseRevision;
			short slot = (short)item.Index;
			ItemId itemId = item2.ItemId;
			int sqlId = item2.SqlId;
			session.MedicalUsePending = true;
			if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
			{
				try
				{
					_ = 2;
					try
					{
						using (SqlExecutionScope.Enter(ct))
						{
							InventoryDomainService.ExecuteResult result = await InventoryDomainService.ExecuteAsync($"medical:target:{uuid}:{Guid.NewGuid():N}", "medical_target", uuid, InventoryWriteChannel.OrderedBagKeys($"char_{uuid}", dataId), async (MySqlConnection connection, MySqlTransaction transaction) =>
							{
								int preservationDeviceSqlId = 0;
								bool flag = !(await Main.RunOnMainAsync(() =>
								{
									if (!IsCurrent(out var healer, out var _) || !MedicalBagService.CanAccessOwnedMedicalLocation(healer, dataId, location, sqlId))
									{
										return false;
									}
									preservationDeviceSqlId = GetPreservationDeviceSqlId(healer);
									return !(session.ItemsTrade?.IsSqlReserved(sqlId) ?? false);
								}, "HealTarget", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Medical\\MedicalItemService.cs", 498).ConfigureAwait(continueOnCapturedContext: false));
								if (!flag)
								{
									flag = !(await MedicalBagService.ValidateOwnedContainerAsync(connection, transaction, uuid, dataId).ConfigureAwait(continueOnCapturedContext: false));
								}
								return ((List<ItemLedger.MutationSnap> Snaps, string? ResultJson))(flag ? (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:cancelled") : (await ConsumeDoseAsync(connection, transaction, dataId, location, slot, sqlId, itemId, preservationDeviceSqlId, uuid, () => IsCurrent(out var healer, out var _) && GetPreservationDeviceSqlId(healer) == preservationDeviceSqlId, () => IsCurrent(out var healer, out var _) && MedicalBagService.CanAccessOwnedMedicalLocation(healer, dataId, location, sqlId)).ConfigureAwait(continueOnCapturedContext: false)));
							}, null, recordOperation: true, projectViaOutbox: true).ConfigureAwait(continueOnCapturedContext: false);
							if (IsCommitted(result))
							{
								await InventoryDomainService.ApplyLocalProjectionAsync(result.Snaps).ConfigureAwait(continueOnCapturedContext: false);
							}
							await Trigger.RunOnMainThreadAsync(() =>
							{
								if (IsCurrent(out var healer, out var recipient))
								{
									NeptuneEvo.Chars.Repository.ResyncOpenInventoryUi(healer);
									if (!IsCommitted(result))
									{
										Notify.Send(healer, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось начать лечение", 3000);
									}
									else
									{
										ApplyHealing(recipient, GetHealingAmount(itemId));
										BeginUseAnimation(healer, itemId);
										Notify.Send(recipient, NotifyType.Info, NotifyPosition.BottomCenter, $"Игрок {healer.Value} вылечил вас", 3000);
										Notify.Send(healer, NotifyType.Success, NotifyPosition.BottomCenter, $"Вы вылечили игрока {recipient.Value}", 3000);
									}
								}
							}, "HealTarget", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Medical\\MedicalItemService.cs", 516).ConfigureAwait(continueOnCapturedContext: false);
						}
					}
					catch (Exception arg)
					{
						Log.Write($"Medical target Exception: {arg}");
					}
				}
				finally
				{
					await Trigger.RunOnMainThreadAsync(() =>
					{
						if (Trigger.TryGetPlayerGeneration(playerId, generation, out ExtPlayer player2) && player2.GetSessionData() == session && session.MedicalUseRevision == revision)
						{
							session.MedicalUsePending = false;
						}
					}, "HealTarget", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Medical\\MedicalItemService.cs", 537).ConfigureAwait(continueOnCapturedContext: false);
				}
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "HealTarget", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Medical\\MedicalItemService.cs", 489) != TaskQueueAdmitResult.Accepted)
			{
				session.MedicalUsePending = false;
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
		bool IsCurrent(out ExtPlayer healer, out ExtPlayer recipient)
		{
			healer = null;
			recipient = null;
			if (Trigger.TryGetPlayerGeneration(playerId, generation, out healer) && Trigger.TryGetPlayerGeneration(targetId, targetGeneration, out recipient) && healer.GetUUID() == uuid && recipient.GetUUID() == targetUuid && healer.GetSessionData() == session && recipient.GetSessionData() == targetSession && session.DeathData.DeathEpoch == epoch && targetSession.DeathData.DeathEpoch == targetEpoch && session.MedicalUseRevision == revision && session.MedicalUsePending && CanAct(healer, session) && !targetSession.DeathData.IsDying && !targetSession.DeathData.InDeath && !targetSession.DeathData.HospitalTransitionStarted && recipient.Health > 0 && healer.Dimension == recipient.Dimension && healer.Position.DistanceTo(recipient.Position) <= 2f && !healer.IsInVehicle)
			{
				return !recipient.IsInVehicle;
			}
			return false;
		}
	}

	public static void ClearEffects(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData != null)
		{
			if (sessionData.TimersData.HealingStimulatorTimer != null)
			{
				Timers.Stop(sessionData.TimersData.HealingStimulatorTimer);
			}
			if (sessionData.TimersData.RecoveryCapsulesTimer != null)
			{
				Timers.Stop(sessionData.TimersData.RecoveryCapsulesTimer);
			}
			sessionData.TimersData.HealingStimulatorTimer = null;
			sessionData.TimersData.RecoveryCapsulesTimer = null;
			sessionData.HealingStimulatorUntil = DateTime.MinValue;
			sessionData.RecoveryCapsulesUntil = DateTime.MinValue;
			sessionData.MedicalUsePending = false;
			sessionData.MedicalUseRevision++;
			ClientEvents.client_removeEffect_Hud(player, "healingStimulator");
			ClientEvents.client_removeEffect_Hud(player, "recoveryCapsules");
		}
	}

	private static void StartStimulator(ExtPlayer player, SessionData session)
	{
		DateTime effectUntil = DateTime.UtcNow.AddMinutes(30.0);
		session.HealingStimulatorUntil = effectUntil;
		ClientEvents.client_addEffect_hud(player, "healingStimulator", 1800);
		int playerId = player.Value;
		int generation = session.SessionGeneration;
		session.TimersData.HealingStimulatorTimer = Timers.Start(1000, () =>
		{
			if (!(session.HealingStimulatorUntil != effectUntil))
			{
				if (!Trigger.TryGetPlayerGeneration(playerId, generation, out ExtPlayer player2) || player2.GetSessionData() != session || IsInCapture(session))
				{
					if (session.TimersData.HealingStimulatorTimer != null)
					{
						Timers.Stop(session.TimersData.HealingStimulatorTimer);
					}
					session.TimersData.HealingStimulatorTimer = null;
					session.HealingStimulatorUntil = DateTime.MinValue;
					if (player2 != null)
					{
						ClientEvents.client_removeEffect_Hud(player2, "healingStimulator");
					}
				}
				else if (session.HealingStimulatorUntil <= DateTime.UtcNow)
				{
					if (session.TimersData.HealingStimulatorTimer != null)
					{
						Timers.Stop(session.TimersData.HealingStimulatorTimer);
					}
					session.TimersData.HealingStimulatorTimer = null;
					session.HealingStimulatorUntil = DateTime.MinValue;
					ClientEvents.client_removeEffect_Hud(player2, "healingStimulator");
				}
			}
		}, isnapitask: true, "StartStimulator", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Medical\\MedicalItemService.cs", 575);
	}

	private static void StartRecovery(ExtPlayer player, SessionData session)
	{
		DateTime effectUntil = DateTime.UtcNow.AddMinutes(5.0);
		session.RecoveryCapsulesUntil = effectUntil;
		ClientEvents.client_addEffect_hud(player, "recoveryCapsules", 300);
		int playerId = player.Value;
		int generation = session.SessionGeneration;
		DateTime lastTick = DateTime.UtcNow;
		double remainingHealth = 0.0;
		session.TimersData.RecoveryCapsulesTimer = Timers.Start(1000, () =>
		{
			if (!(session.RecoveryCapsulesUntil != effectUntil))
			{
				if (!Trigger.TryGetPlayerGeneration(playerId, generation, out ExtPlayer player2) || player2.GetSessionData() != session || IsInCapture(session))
				{
					if (session.TimersData.RecoveryCapsulesTimer != null)
					{
						Timers.Stop(session.TimersData.RecoveryCapsulesTimer);
					}
					session.TimersData.RecoveryCapsulesTimer = null;
					session.RecoveryCapsulesUntil = DateTime.MinValue;
					if (player2 != null)
					{
						ClientEvents.client_removeEffect_Hud(player2, "recoveryCapsules");
					}
				}
				else
				{
					DateTime utcNow = DateTime.UtcNow;
					DateTime dateTime = ((utcNow < session.RecoveryCapsulesUntil) ? utcNow : session.RecoveryCapsulesUntil);
					remainingHealth += Math.Max(0.0, (dateTime - lastTick).TotalSeconds) * 2.5;
					lastTick = dateTime;
					int num = (int)Math.Floor(remainingHealth);
					remainingHealth -= num;
					if (!session.DeathData.IsDying && !session.DeathData.InDeath && player2.Health > 0 && num > 0)
					{
						AnticheatTac.AddPlayerHealth(player2, num);
					}
					if (utcNow >= session.RecoveryCapsulesUntil)
					{
						if (session.TimersData.RecoveryCapsulesTimer != null)
						{
							Timers.Stop(session.TimersData.RecoveryCapsulesTimer);
						}
						session.TimersData.RecoveryCapsulesTimer = null;
						session.RecoveryCapsulesUntil = DateTime.MinValue;
						ClientEvents.client_removeEffect_Hud(player2, "recoveryCapsules");
					}
				}
			}
		}, isnapitask: true, "StartRecovery", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Medical\\MedicalItemService.cs", 606);
	}
}
