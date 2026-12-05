using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MySqlConnector;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;

namespace NeptuneEvo.Events.Halloween;

internal static class HalloweenPhotoItems
{
	internal static string Data(int uuid, string token)
	{
		return $"hw-photo|{HalloweenConfig.Settings.Season}|{uuid}|{token}";
	}

	internal static async Task<bool> GrantAsync(int uuid, string token)
	{
		InventoryDomainService.ExecuteResult executeResult = await InventoryDomainService.GrantInventoryOrWarehouseAsync($"halloween:photo:grant:{uuid}:{token}", uuid, new InventoryDomainService.WarehouseGrantLine[1]
		{
			new InventoryDomainService.WarehouseGrantLine
			{
				ItemId = ItemId.HalloweenPhoto,
				Count = 1,
				Data = Data(uuid, token)
			}
		}).ConfigureAwait(continueOnCapturedContext: false);
		if (!executeResult.Ok)
		{
			return false;
		}
		await InventoryDomainService.ApplyLocalProjectionAsync(executeResult.Snaps).ConfigureAwait(continueOnCapturedContext: false);
		return true;
	}

	internal static async Task<bool> RemoveAsync(int uuid, string token)
	{
		string character = $"char_{uuid}";
		string warehouse = $"warehouse_{uuid}";
		InventoryDomainService.ExecuteResult executeResult = await InventoryDomainService.ExecuteAsync($"halloween:photo:remove:{uuid}:{token}", "halloween_photo_cleanup", uuid, InventoryWriteChannel.OrderedBagKeys(character, warehouse), async (MySqlConnection connection, MySqlTransaction transaction) =>
		{
			List<ItemLedger.MutationSnap> snaps = new List<ItemLedger.MutationSnap>();
			(string, string)[] array = new (string, string)[2]
			{
				(character, "inventory"),
				(warehouse, "warehouse")
			};
			for (int i = 0; i < array.Length; i++)
			{
				(string, string) bag = array[i];
				foreach (ItemLedger.SlotSnap item in (await ItemLedger.LoadSlotsForUpdateAsync(connection, transaction, bag.Item1, bag.Item2).ConfigureAwait(continueOnCapturedContext: false)).Where((ItemLedger.SlotSnap slot) => !slot.RamOnly && slot.ItemId == 698 && slot.Data == Data(uuid, token)))
				{
					ItemLedger.LedgerResult ledgerResult = await ItemLedger.ConsumeFromSlotAsync(connection, transaction, bag.Item1, bag.Item2, item.SlotId, item.Count).ConfigureAwait(continueOnCapturedContext: false);
					if (!ledgerResult.Ok)
					{
						return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:photo_cleanup");
					}
					snaps.AddRange(ledgerResult.Snaps);
				}
			}
			return ((List<ItemLedger.MutationSnap> Snaps, string? ResultJson))(Snaps: snaps, ResultJson: null);
		}, null, recordOperation: true, projectViaOutbox: true).ConfigureAwait(continueOnCapturedContext: false);
		if (!executeResult.Ok)
		{
			return false;
		}
		await InventoryDomainService.ApplyLocalProjectionAsync(executeResult.Snaps).ConfigureAwait(continueOnCapturedContext: false);
		return true;
	}
}
