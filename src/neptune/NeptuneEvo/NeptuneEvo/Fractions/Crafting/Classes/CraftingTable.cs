using System;
using System.Collections.Generic;
using System.Linq;
using GTANetworkAPI;
using Localization;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.CustomEvents.Generated.Payloads;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Organizations.Player;
using NeptuneEvo.Table.Models;
using NeptuneEvo.Table.Stock;
using Redage.SDK;

namespace NeptuneEvo.Fractions.Crafting.Classes;

public class CraftingTable
{
	private static readonly nLog Log = new nLog("CraftingTable");

	public Vector3 Position { get; set; }

	public NeptuneEvo.Fractions.Models.Fractions FractionId { get; set; }

	public List<CraftItem>? Items { get; set; }

	private ExtColShape? _colShape { get; set; }

	private Marker? _marker { get; set; }

	private TextLabel? _table { get; set; }

	private static ClientfractionsCraftingOpenA1Item ToCraftItem(CraftItem c)
	{
		return new ClientfractionsCraftingOpenA1Item
		{
			ItemId = c.ItemId,
			Name = c.Name,
			Cost = c.Cost,
			Count = c.Count,
			Data = c.Data
		};
	}

	public CraftingTable(Vector3 position, NeptuneEvo.Fractions.Models.Fractions fractionId, List<CraftItem> items)
	{
		Position = position;
		FractionId = fractionId;
		Items = items;
	}

	public void GTAElements()
	{
		_colShape = CustomColShape.CreateCylinderColShape(Position, 1f, 1f, 0u, ColShapeEnums.FractionCrafting, (int)FractionId);
		_marker = NAPI.Marker.CreateMarker(1, Position - new Vector3(0.0, 0.0, 1.12), new Vector3(), new Vector3(), 0.9f, new Color(255, 255, 255, 150), bobUpAndDown: false, 0u);
		_table = NAPI.TextLabel.CreateTextLabel(Main.StringToU16("Крафт"), Position + new Vector3(0.0, 0.0, 0.2), 5f, 0.5f, 0, new Color(255, 255, 255));
	}

	private static bool ValidateCraftWarehouse(ExtPlayer player, TableData data, bool requireWarehouseOpen)
	{
		if (data == null)
		{
			return false;
		}
		if (!data.IsCraftEnabled)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.StoreCraftDisabled), 3000);
			return false;
		}
		if (requireWarehouseOpen && !data.IsOpenStock)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.WarehouseClosed), 3000);
			return false;
		}
		return true;
	}

	private List<CraftItem> BuildFractionCraftList(ExtPlayer player, FractionData fractionData)
	{
		FractionMemberData memberData = player.GetFractionMemberData();
		if (memberData == null || !player.IsFractionAccess(RankToAccess.TakeStock))
		{
			return new List<CraftItem>();
		}
		return Items.Where((CraftItem i) => CraftAccessService.CanCraftItem(player, fractionData, memberData.Rank, i.ItemId.ToString())).ToList();
	}

	public static void Interaction(ExtPlayer player, int organizationId)
	{
		CraftingManager.OpenMajesticCraft(player, -organizationId);
	}

	public void Interaction(ExtPlayer player)
	{
		try
		{
			FractionData fractionData = player.GetFractionData();
			if (fractionData != null && fractionData.Id == (int)FractionId && ValidateCraftWarehouse(player, fractionData, requireWarehouseOpen: true))
			{
				List<CraftItem> source = BuildFractionCraftList(player, fractionData);
				ClientEvents.client_fractions_crafting_open(player, fractionData.Name, EventJson.Of(source.Select(ToCraftItem).ToList()));
			}
		}
		catch (Exception ex)
		{
			Log.Write("Interaction: " + ex.ToString());
		}
	}

	public static void Craft(ExtPlayer player, int index, int organizationId, int qty = 1)
	{
		OrganizationData organizationData = player.GetOrganizationData();
		if (organizationData != null && organizationData.Id == organizationId)
		{
			CraftingManager.StartMajesticCraft(player, organizationData, (ItemId)index, qty);
		}
	}

	public void Craft(ExtPlayer player, int index, int qty = 1)
	{
		try
		{
			FractionData fractionData = player.GetFractionData();
			if (fractionData == null || fractionData.Id != (int)FractionId || !ValidateCraftWarehouse(player, fractionData, requireWarehouseOpen: true))
			{
				return;
			}
			List<CraftItem> list = BuildFractionCraftList(player, fractionData);
			if (index < 0 || index >= list.Count)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CraftError), 3000);
				return;
			}
			CraftItem recipe = list[index];
			ItemId itemId = recipe.ItemId;
			checked
			{
				if ((itemId == ItemId.ExpiredEpinephrine || itemId == ItemId.ExpiredDefibrillator) ? true : false)
				{
					if (Main.SafeEntityExists(player) && player.Dimension == 0 && !(player.Position.DistanceTo(Position) >= 3f))
					{
						qty = Math.Clamp(qty, 1, 100);
						int count = recipe.Count * qty;
						int kits = recipe.Cost * qty;
						int uuid = player.GetUUID();
						string name = player.GetName();
						WarehouseItemGrant.Start(player, fractionData, recipe.ItemId, recipe.Data ?? "", 0, kits, () =>
						{
							GameLog.Stock(fractionData.Id, uuid, name, $"{recipe.ItemId}({recipe.Data})", count, "out");
							Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Вы скрафтили {recipe.Name} x{count}", 3000);
						}, count);
					}
				}
				else
				{
					recipe.Craft(player, -1, qty);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("Craft: " + ex.ToString());
		}
	}
}
