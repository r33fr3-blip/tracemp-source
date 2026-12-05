using System;
using System.Threading;
using GTANetworkAPI;
using Localization;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Fractions;
using NeptuneEvo.Fractions.SupplyRequests;
using NeptuneEvo.Handles;
using NeptuneEvo.Organizations;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using Redage.SDK;

namespace NeptuneEvo.Core.ClientEventHandlers;

public class Stock : Script
{
	private static readonly nLog Log = new nLog("ClientEventHandlers.Stock");

	[CustomEvent("setStock")]
	public void ClientEvent_setStock(ExtPlayer player, string stock)
	{
		if (!InboundArgs.setStockArgs.TryParse(new object[1] { stock }, out var dto, out var _))
		{
			return;
		}
		stock = dto.A0;
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null)
			{
				sessionData.SelectData.SelectedStock = stock;
			}
		}
		catch (Exception ex)
		{
			Log.Write("ClientEvent_setStock Exception: " + ex.ToString());
		}
	}

	[CustomEvent("stockOperate")]
	public void ClientEvent_stockOperate(ExtPlayer player, string mode, string key, int amount)
	{
		if (!InboundArgs.stockOperateArgs.TryParse(new object[3] { mode, key, amount }, out var dto, out var _))
		{
			return;
		}
		mode = dto.A0;
		key = dto.A1;
		amount = dto.A2;
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			if (Spawn.IHaveDemorgan(player, withsmg: true))
			{
				Stocks.SendStockCounters(player);
				return;
			}
			if (Admin.IsServerStoping)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.ServerCantAccept), 3000);
				Stocks.SendStockCounters(player);
				return;
			}
			string text = (key ?? string.Empty).Trim().ToLowerInvariant();
			if (text != "money" && text != "medkits" && text != "drugs" && text != "mats" && text != "technical")
			{
				Stocks.SendStockCounters(player);
				return;
			}
			string text2 = (mode ?? string.Empty).Trim().ToLowerInvariant();
			string text3;
			if (text2 == "take")
			{
				text3 = "take_stock";
			}
			else
			{
				text3 = ((!(text2 == "put")) ? null : "put_stock");
			}
			string action = text3;
			if (action == null || amount < 1)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VvedireCorrect), 3000);
				Stocks.SendStockCounters(player);
				return;
			}
			sessionData.SelectData.SelectedStock = text;
			if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
			{
				await Stocks.inputStocks(live, 0, action, amount).ConfigureAwait(continueOnCapturedContext: false);
				if ((live.GetSessionData()?.IsOrgStockActive ?? false) && live.GetSessionData()?.InventoryOtherLocationName == null)
				{
					NeptuneEvo.Organizations.Manager.SendOrgStockCounters(live);
				}
				else
				{
					Stocks.SendStockCounters(live);
				}
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "ClientEvent_stockOperate", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\ClientEvents\\Stock.cs", 115) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("ClientEvent_stockOperate Exception: " + ex.ToString());
		}
	}

	[CustomEvent("server.supplyUnload")]
	public void ClientEvent_supplyUnload(ExtPlayer player)
	{
		MaterialCargoStore.Unload(player);
	}
}
