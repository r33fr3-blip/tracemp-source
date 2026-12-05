using System;
using System.Threading;
using GTANetworkAPI;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Fractions.SupplyRequests;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Table.Stock;
using Redage.SDK;

namespace NeptuneEvo.Inventory.Crafting;

public sealed class WarehouseCrateController : Script
{
	[CustomEvent("server.warehouse.summaryRequest")]
	public void Summary(ExtPlayer player)
	{
		WarehouseInventoryView.Refresh(player, player.GetSessionData()?.InventoryOtherLocationName);
	}

	[CustomEvent("server.warehouse.extract")]
	public void Extract(ExtPlayer player, int index, int sqlId, int amount)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			return;
		}
		int uuid = player.GetUUID();
		int handle = player.Value;
		ushort playerId = player.Id;
		int generation = sessionData.SessionGeneration;
		string inventoryOtherLocationName = sessionData.InventoryOtherLocationName;
		if (inventoryOtherLocationName == null)
		{
			Reply();
			return;
		}
		if (sqlId == 0 && index >= -3 && index <= -1 && amount == 1 && sessionData.InventoryOtherLocationName == $"Fraction_{player.GetFractionId()}")
		{
			string type;
			if (index == -1)
			{
				type = "weapon";
			}
			else
			{
				type = ((index == -2) ? "medical" : "technical");
			}
			if (GunStockAccessService.TryValidateTake(player, sessionData.InventoryOtherLocationName, MaterialSupplyRules.Resource(type)))
			{
				MaterialCarryService.WithdrawStock(player, player.GetFractionId(), type, fromInventory: true, -1);
			}
			Reply();
			return;
		}
		if (index >= 0 && index < sessionData.InventoryOtherMaxSlots && sqlId > 0 && amount == 1)
		{
			InventoryItemData itemData = NeptuneEvo.Chars.Repository.GetItemData(player, "other", index);
			if (itemData.SqlId == sqlId && MaterialSupplyRules.IsCargo(itemData.ItemId))
			{
				MaterialCarryService.WithdrawInventory(player, inventoryOtherLocationName, itemData);
				Reply();
				return;
			}
		}
		if (index < 0 || index >= NeptuneEvo.Chars.Repository.InventoryMaxSlots["Organization"] || amount <= 0 || amount > 500 || sqlId <= 0)
		{
			Reply();
			return;
		}
		InventoryItemData item = NeptuneEvo.Chars.Repository.GetItemData(player, "other", index);
		if (item.SqlId != sqlId || item.ItemId != ItemId.CraftProductCrate || !InventoryBusy.TryEnter(playerId))
		{
			Reply();
		}
		else if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
		{
			try
			{
				await CraftProductCrates.TryUseAsync(live, "other", index, item, amount).ConfigureAwait(continueOnCapturedContext: false);
			}
			catch (Exception arg)
			{
				new nLog("WarehouseCrate").Write($"Extraction failed: {arg}");
			}
			finally
			{
				InventoryBusy.Exit(playerId);
				await Trigger.RunOnMainThreadAsync(() =>
				{
					if (Trigger.TryResolvePlayer(handle, generation, requireGeneration: true, out ExtPlayer player2) && player2.GetUUID() == uuid)
					{
						NeptuneEvo.Chars.Repository.ResyncOpenInventoryUi(player2);
						Trigger.ClientEvent(player2, "client.warehouse.extractResult");
					}
				}, "Extract", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Crafting\\WarehouseCrateController.cs", 65).ConfigureAwait(continueOnCapturedContext: false);
			}
		}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Extract", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Crafting\\WarehouseCrateController.cs", 55) != TaskQueueAdmitResult.Accepted)
		{
			InventoryBusy.Exit(playerId);
			Reply();
		}
		void Reply()
		{
			Trigger.ClientEvent(player, "client.warehouse.extractResult");
		}
	}
}
