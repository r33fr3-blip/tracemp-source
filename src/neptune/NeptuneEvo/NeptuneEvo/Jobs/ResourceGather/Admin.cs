using System;
using GTANetworkAPI;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Core;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Jobs.ChipRepair;
using NeptuneEvo.Jobs.Glassblower;
using NeptuneEvo.Jobs.Metalworking;
using NeptuneEvo.Jobs.Sawmill;
using Redage.SDK;

namespace NeptuneEvo.Jobs.ResourceGather;

internal class Admin : Script
{
	private static readonly nLog Log = new nLog("Jobs.ResourceGather.Admin");

	[Command("resstock")]
	public static void CMD_Resstock(ExtPlayer player)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "resstock"))
			{
				string[] array = Repository.FormatAllWarehousesReport().Split('\n');
				foreach (string message in array)
				{
					Trigger.SendChatMessage(player, message);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"CMD_Resstock Exception: {arg}");
		}
	}

	[Command("setresstock")]
	public static void CMD_Setresstock(ExtPlayer player, int id, string kind, int amount)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "setresstock"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			if (id < 1 || id > 3)
			{
				Trigger.SendChatMessage(player, "~r~/setresstock [1-3] [iron|sand|wood] [amount]");
				return;
			}
			ResourceKind kind2;
			switch ((kind ?? "").Trim().ToLowerInvariant())
			{
			case "iron":
				kind2 = ResourceKind.Iron;
				break;
			case "sand":
				kind2 = ResourceKind.Sand;
				break;
			case "wood":
				kind2 = ResourceKind.Wood;
				break;
			default:
				Trigger.SendChatMessage(player, "~r~kind: iron | sand | wood");
				return;
			}
			if (!Repository.SetWarehouseAmount(id - 1, kind2, amount))
			{
				Trigger.SendChatMessage(player, "~r~Не удалось изменить склад.");
				return;
			}
			(int, int, int) warehouseStock = Repository.GetWarehouseStock(id - 1);
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"{Config.WarehouseNames[id - 1]}: железо {warehouseStock.Item1}, песок {warehouseStock.Item2}, дерево {warehouseStock.Item3}", 3000);
			GameLog.Admin(player.GetCharacterData()?.UUID, $"setresstock({id},{kind},{amount})");
			NeptuneEvo.Core.Admin.AdminLog(characterData.AdminLVL, $"{player.Name} ({player.Value}) setresstock {id} {kind}={amount}");
		}
		catch (Exception arg)
		{
			Log.Write($"CMD_Setresstock Exception: {arg}");
		}
	}

	[Command("changeresstock")]
	public static void CMD_Changeresstock(ExtPlayer player, int id, string kind, int amount, bool add = false)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "changeresstock"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			if (id < 1 || id > 3)
			{
				Trigger.SendChatMessage(player, "~r~/changeresstock [1-3] [iron|sand|wood] [amount] [add=false]");
				return;
			}
			ResourceKind kind2;
			switch ((kind ?? "").Trim().ToLowerInvariant())
			{
			case "iron":
				kind2 = ResourceKind.Iron;
				break;
			case "sand":
				kind2 = ResourceKind.Sand;
				break;
			case "wood":
				kind2 = ResourceKind.Wood;
				break;
			default:
				Trigger.SendChatMessage(player, "~r~kind: iron | sand | wood");
				return;
			}
			if (add)
			{
				if (Repository.AddWarehouseAmount(id - 1, kind2, amount) <= 0 && amount > 0)
				{
					Trigger.SendChatMessage(player, "~r~Склад заполнен или не удалось добавить.");
					return;
				}
			}
			else if (!Repository.SetWarehouseAmount(id - 1, kind2, amount))
			{
				Trigger.SendChatMessage(player, "~r~Не удалось изменить склад.");
				return;
			}
			(int, int, int) warehouseStock = Repository.GetWarehouseStock(id - 1);
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"{Config.WarehouseNames[id - 1]}: железо {warehouseStock.Item1}, песок {warehouseStock.Item2}, дерево {warehouseStock.Item3}", 3000);
			GameLog.Admin(player.GetCharacterData()?.UUID, $"changeresstock({id},{kind},{amount},add={add})");
			NeptuneEvo.Core.Admin.AdminLog(characterData.AdminLVL, $"{player.Name} ({player.Value}) changeresstock {id} {kind}={amount} add={add}");
		}
		catch (Exception arg)
		{
			Log.Write($"CMD_Changeresstock Exception: {arg}");
		}
	}

	[Command("changeworkstock")]
	public static void CMD_Changeworkstock(ExtPlayer player, string site, string resource, int amount, bool add = false)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "changeworkstock"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			string text = (site ?? "").Trim().ToLowerInvariant();
			string text2 = (resource ?? "").Trim().ToLowerInvariant();
			string msg;
			switch (text)
			{
			case "glass":
			{
				if (text2 != "sand")
				{
					Trigger.SendChatMessage(player, "~r~glass: sand");
					return;
				}
				if (add)
				{
					NeptuneEvo.Jobs.Glassblower.Repository.AddSandStock(amount);
				}
				else
				{
					NeptuneEvo.Jobs.Glassblower.Repository.SetSandStock(amount);
				}
				int chipStock = NeptuneEvo.Jobs.Glassblower.Repository.GetSandStock();
				msg = $"Стеклодув песок: {chipStock}";
				break;
			}
			case "iron":
				if (text2 == "iron")
				{
					if (add)
					{
						NeptuneEvo.Jobs.Metalworking.Repository.AddIronStock(amount);
					}
					else
					{
						NeptuneEvo.Jobs.Metalworking.Repository.SetIronStock(amount);
					}
					int chipStock = NeptuneEvo.Jobs.Metalworking.Repository.GetIronStock();
					msg = $"Металлообработка железо: {chipStock}";
					break;
				}
				if (text2 == "chips")
				{
					if (add)
					{
						NeptuneEvo.Jobs.Metalworking.Repository.AddChipStock(amount);
					}
					else
					{
						NeptuneEvo.Jobs.Metalworking.Repository.SetChipStock(amount);
					}
					int chipStock = NeptuneEvo.Jobs.Metalworking.Repository.GetChipStock();
					msg = $"Металлообработка чипы: {chipStock}";
					break;
				}
				Trigger.SendChatMessage(player, "~r~iron: iron | chips");
				return;
			case "sawmill":
			{
				if (text2 != "wood")
				{
					Trigger.SendChatMessage(player, "~r~sawmill: wood");
					return;
				}
				if (add)
				{
					NeptuneEvo.Jobs.Sawmill.Repository.AddWoodStock(amount);
				}
				else
				{
					NeptuneEvo.Jobs.Sawmill.Repository.SetWoodStock(amount);
				}
				int chipStock = NeptuneEvo.Jobs.Sawmill.Repository.GetWoodStock();
				msg = $"Лесопилка дерево: {chipStock}";
				break;
			}
			case "chips":
			{
				if (text2 != "chips")
				{
					Trigger.SendChatMessage(player, "~r~chips: chips");
					return;
				}
				if (add)
				{
					NeptuneEvo.Jobs.ChipRepair.Repository.AddChipStock(amount);
				}
				else
				{
					NeptuneEvo.Jobs.ChipRepair.Repository.SetChipStock(amount);
				}
				int chipStock = NeptuneEvo.Jobs.ChipRepair.Repository.GetChipStock();
				msg = $"Chip_Sklad чипы: {chipStock}";
				break;
			}
			default:
				Trigger.SendChatMessage(player, "~r~/changeworkstock [glass|iron|sawmill|chips] [resource] [amount] [add=false]");
				return;
			}
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, msg, 3000);
			GameLog.Admin(player.GetCharacterData()?.UUID, $"changeworkstock({text},{text2},{amount},add={add})");
			NeptuneEvo.Core.Admin.AdminLog(characterData.AdminLVL, $"{player.Name} ({player.Value}) changeworkstock {text} {text2}={amount} add={add}");
		}
		catch (Exception arg)
		{
			Log.Write($"CMD_Changeworkstock Exception: {arg}");
		}
	}
}
