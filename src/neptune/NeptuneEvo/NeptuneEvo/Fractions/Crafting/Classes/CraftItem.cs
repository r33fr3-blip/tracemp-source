using System;
using System.Threading;
using System.Threading.Tasks;
using Localization;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.Fractions.Crafting.Data;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Handles;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Organizations.Player;
using Redage.SDK;

namespace NeptuneEvo.Fractions.Crafting.Classes;

public class CraftItem
{
	private static readonly nLog Log = new nLog("CraftItem");

	public ItemId ItemId { get; set; }

	public string? Name { get; set; }

	public int Cost { get; set; }

	public int Count { get; set; }

	public string? Data { get; set; }

	public string MaterialType { get; set; }

	public CraftItem(ItemId itemId, int cost, int count = 1, string data = "", string materialType = "weapon")
	{
		ItemId = itemId;
		Name = (NeptuneEvo.Chars.Repository.ItemsInfo.TryGetValue(itemId, out ItemsInfo value) ? value.Name : itemId.ToString());
		Cost = cost;
		Count = count;
		Data = data;
		MaterialType = materialType;
	}

	public void Craft(ExtPlayer player, int organizationId = -1, int qty = 1)
	{
		if (organizationId > 0)
		{
			OrganizationData organizationData = player.GetOrganizationData();
			if (organizationData != null && organizationData.Id == organizationId)
			{
				CraftingManager.StartMajesticCraft(player, organizationData, ItemId, qty);
			}
			return;
		}
		FractionData fractionData = player.GetFractionData();
		if (organizationId == -1 && fractionData != null && MajesticCrafts.Applies(fractionData.Id))
		{
			CraftingManager.StartMajesticCraft(player, fractionData, ItemId, qty);
		}
		else if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
		{
			await CraftAsync(live, organizationId, qty).ConfigureAwait(continueOnCapturedContext: false);
		}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Craft", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Crafting\\Classes\\CraftItem.cs", 53) != TaskQueueAdmitResult.Accepted)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
		}
	}

	public async Task CraftAsync(ExtPlayer player, int organizationId = -1, int qty = 1)
	{
		if (organizationId > 0)
		{
			OrganizationData organizationData = player.GetOrganizationData();
			if (organizationData != null && organizationData.Id == organizationId)
			{
				CraftingManager.StartMajesticCraft(player, organizationData, ItemId, qty);
			}
			return;
		}
		FractionData fractionData = player.GetFractionData();
		if (organizationId == -1 && fractionData != null && MajesticCrafts.Applies(fractionData.Id))
		{
			CraftingManager.StartMajesticCraft(player, fractionData, ItemId, qty);
			return;
		}
		try
		{
			qty = Math.Clamp(qty, 1, 100);
			(bool, string) tuple = await Main.TryGetNameOnMainAsync(player).ConfigureAwait(continueOnCapturedContext: false);
			string playerName = (tuple.Item1 ? tuple.Item2 : "");
			FractionData fractionData2 = null;
			OrganizationData organizationData2 = null;
			int num = Cost * qty;
			if (organizationId == -1)
			{
				fractionData2 = player.GetFractionData();
				if (fractionData2 == null)
				{
					return;
				}
				if (fractionData2.Materials < num)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно материалов на складе фракции!", 3000);
					return;
				}
			}
			else
			{
				organizationData2 = player.GetOrganizationData();
				if (organizationData2 == null)
				{
					return;
				}
				if (organizationData2.Materials < num)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно материалов на складе организации!", 3000);
					return;
				}
			}
			string locationName = $"char_{player.GetUUID()}";
			NeptuneEvo.Chars.Repository.EnsureLoaded(locationName);
			if (NeptuneEvo.Chars.Repository.isFreeSlots(player, ItemId, Count) != 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoSpaceInventory), 3000);
				return;
			}
			ItemsInfo itemInfo = NeptuneEvo.Chars.Repository.ItemsInfo[ItemId];
			int crafted = 0;
			for (int i = 0; i < qty; i++)
			{
				string data = Data;
				if (itemInfo.functionType == newItemType.Weapons)
				{
					if (organizationId == -1)
					{
						if (fractionData2 == null)
						{
							return;
						}
						data = WeaponRepository.GetSerial(isFraction: true, fractionData2.Id);
					}
					else
					{
						if (organizationData2 == null)
						{
							return;
						}
						data = WeaponRepository.GetSerial(isFraction: true, organizationData2.Id);
					}
				}
				else if (BodyArmorCatalog.IsBodyArmor(ItemId))
				{
					int maxArmor = BodyArmorCatalog.GetMaxArmor(ItemId);
					int value = maxArmor;
					if (!string.IsNullOrEmpty(Data) && int.TryParse(Data, out var result))
					{
						value = result;
					}
					value = Math.Clamp(value, 1, maxArmor);
					if (organizationId != -1)
					{
						data = BodyArmorSerial.WarehouseCraft(value, maxArmor);
					}
					else
					{
						data = ((fractionData2 == null || !Manager.GovTags.ContainsKey(fractionData2.Id)) ? BodyArmorSerial.BlackMarket(value, maxArmor) : BodyArmorSerial.ForFractionWarehouse(fractionData2.Id, value, maxArmor));
					}
				}
				if ((await NeptuneEvo.Chars.Repository.AddNewItemAsync(player, locationName, "inventory", ItemId, Count, data ?? string.Empty).ConfigureAwait(continueOnCapturedContext: false)).Item1 == -1)
				{
					if (crafted != 0)
					{
						break;
					}
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoSpaceInventory), 3000);
					return;
				}
				crafted++;
				if (organizationId == -1)
				{
					if (fractionData2 == null)
					{
						return;
					}
					fractionData2.Materials -= Cost;
					GameLog.Stock(fractionData2.Id, player.GetUUID(), playerName, $"{ItemId}({data})", Count, "out");
				}
				else
				{
					if (organizationData2 == null)
					{
						return;
					}
					organizationData2.Materials -= Cost;
				}
			}
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Вы скрафтили {itemInfo.Name} x{crafted}", 3000);
		}
		catch (Exception ex)
		{
			Log.Write("Craft: " + ex.ToString());
		}
	}
}
