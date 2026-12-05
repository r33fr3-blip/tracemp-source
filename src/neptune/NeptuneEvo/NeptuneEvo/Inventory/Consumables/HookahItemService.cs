using System;
using System.Collections.Generic;
using System.Threading;
using GTANetworkAPI;
using MySqlConnector;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.Handles;
using NeptuneEvo.Inventory.Drop;
using NeptuneEvo.Inventory.Drop.Models;
using NeptuneEvo.Inventory.Medical;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Inventory.Consumables;

public static class HookahItemService
{
	public const int DefaultCharges = 1000;

	private static bool CanUse(ExtPlayer player, SessionData session, GTANetworkAPI.Object obj)
	{
		if (session.IsConnect && !session.CuffedData.Cuffed && !session.DeathData.InDeath && !session.DeathData.IsDying && !session.DeathData.HospitalTransitionStarted && !session.AntiAnimDown)
		{
			CharacterData? characterData = player.GetCharacterData();
			if (characterData != null && characterData.IsAlive)
			{
				CharacterData? characterData2 = player.GetCharacterData();
				if (characterData2 != null && characterData2.DemorganTime == 0 && obj.Exists && player.Dimension == obj.Dimension && !player.IsInVehicle && player.Position.DistanceTo(obj.Position) < 5f)
				{
					return !WorkToolHandLogic.ShouldBlockConsumableUse(player);
				}
			}
		}
		return false;
	}

	public static void Use(ExtPlayer player, GTANetworkAPI.Object obj, DropData drop, Action refresh)
	{
		SessionData session = player.GetSessionData();
		int uuid = player.GetCharacterData()?.UUID ?? 0;
		if (session == null || uuid <= 0 || !CanUse(player, session, obj) || session.ConsumableUsePending || session.MedicalUsePending)
		{
			return;
		}
		InventoryItemData? item = drop.Item;
		int generation;
		int epoch;
		int revision;
		int playerId;
		int sqlId;
		if (item != null && item.ItemId == ItemId.Hookah && drop.DropId != 0L)
		{
			generation = session.SessionGeneration;
			epoch = session.DeathData.DeathEpoch;
			revision = ++session.ConsumableUseRevision;
			playerId = player.Value;
			sqlId = drop.Item.SqlId;
			string key = $"hookah_use:{uuid}:{drop.DropId}:{Guid.NewGuid():N}";
			string payload = JsonConvert.SerializeObject(new
			{
				DropId = drop.DropId,
				SqlId = sqlId
			});
			bool finalized = false;
			session.ConsumableUsePending = true;
			if (!DurableWorkRegistry.Enqueue(key, async (CancellationToken ct) =>
			{
				using (SqlExecutionScope.Enter(ct))
				{
					InventoryDomainService.ExecuteResult result = await InventoryDomainService.ExecuteAsync(key, "hookah_use", uuid, InventoryWriteChannel.OrderedBagKeys($"char_{uuid}", ItemDropStore.GroundDataId(drop.DropId)), async (MySqlConnection connection, MySqlTransaction transaction) => ((List<ItemLedger.MutationSnap> Snaps, string? ResultJson))((!(await Trigger.RunOnMainThreadAsync((Func<bool>)CanConsume, "Use", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Consumables\\HookahItemService.cs", 56).ConfigureAwait(continueOnCapturedContext: false))) ? (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:stale_hookah") : (await ItemDropStore.ConsumeHookahChargeAsync(connection, transaction, drop.DropId, sqlId, CanConsume).ConfigureAwait(continueOnCapturedContext: false))), payload, recordOperation: true, projectViaOutbox: true).ConfigureAwait(continueOnCapturedContext: false);
					if (!MedicalItemService.IsCommitted(result) && result.Error != "stale_hookah" && result.Error != "empty_hookah")
					{
						return false;
					}
					if (MedicalItemService.IsCommitted(result))
					{
						await InventoryDomainService.ApplyLocalProjectionAsync(result.Snaps).ConfigureAwait(continueOnCapturedContext: false);
					}
					await Trigger.RunOnMainThreadAsync(() =>
					{
						if (!finalized)
						{
							finalized = true;
							if (obj.Exists)
							{
								InventoryItemData? item2 = drop.Item;
								if (item2 != null && item2.SqlId == sqlId && result.Ok)
								{
									drop.Item.Data = result.Snaps[0].Data ?? "0";
									if (ulong.TryParse(result.ResultJson, out var result2))
									{
										drop.RowVersion = result2;
									}
									refresh();
								}
							}
							session.ConsumableUsePending = false;
							if (IsCurrent(out var current) && session.DeathData.DeathEpoch == epoch && CanUse(current, session, obj))
							{
								if (result.Ok)
								{
									NeptuneEvo.Chars.Repository.UseSmoke(current, ItemId.Hookah);
								}
								else
								{
									Notify.Send(current, NotifyType.Error, NotifyPosition.BottomCenter, (result.Error == "empty_hookah") ? "Кальян закончился." : "Кальян нельзя использовать.", 3000);
								}
							}
						}
					}, "Use", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Consumables\\HookahItemService.cs", 64).ConfigureAwait(continueOnCapturedContext: false);
					return true;
				}
			}, new DurableWorkOptions
			{
				OwnerUuid = uuid,
				MaxAttempts = int.MaxValue
			}))
			{
				session.ConsumableUsePending = false;
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось использовать кальян. Попробуйте ещё раз.", 3000);
			}
		}
		bool CanConsume()
		{
			if (IsCurrent(out var current) && session.ConsumableUsePending && session.DeathData.DeathEpoch == epoch && CanUse(current, session, obj))
			{
				InventoryItemData? item2 = drop.Item;
				if (item2 == null)
				{
					return false;
				}
				return item2.SqlId == sqlId;
			}
			return false;
		}
		bool IsCurrent(out ExtPlayer current)
		{
			if (Trigger.TryGetPlayerGeneration(playerId, generation, out current))
			{
				CharacterData? characterData = current.GetCharacterData();
				if (characterData != null && characterData.UUID == uuid && current.GetSessionData() == session)
				{
					return session.ConsumableUseRevision == revision;
				}
			}
			return false;
		}
	}
}
