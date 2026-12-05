using System;
using System.Threading;
using System.Threading.Tasks;
using Localization;
using NeptuneEvo.Businesses.GasStation.Configs;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using NeptuneEvo.MoneySystem;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using Redage.SDK;

namespace NeptuneEvo.Businesses.GasStation.Methods;

public class BuyProduct
{
	private static void UnlockBuy(ExtPlayer player)
	{
		try
		{
			if (!(player == null))
			{
				ClientEvents.client_gas_station_buyUnlock(player);
			}
		}
		catch (Exception)
		{
		}
	}

	public static async Task On(ExtPlayer player, string productName, string paymentType)
	{
		if (Thread.CurrentThread.Name == "Main")
		{
			if (Trigger.SetPlayerDefaultTask(player, (ExtPlayer live, CancellationToken ct) => On(live, productName, paymentType), default, 0, TaskQueueWorkPolicy.ExecuteAll, "On", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\GasStation\\Methods\\BuyProduct.cs", 30) != TaskQueueAdmitResult.Accepted)
			{
				UnlockBuy(player);
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
			return;
		}
		try
		{
			CharacterData characterData = player.GetCharacterData();
			SessionData sessionData = player.GetSessionData();
			if (characterData == null || sessionData == null)
			{
				UnlockBuy(player);
				return;
			}
			Business business = await BusinessManager.GetSessionBusinessAsync(player, 25f).ConfigureAwait(continueOnCapturedContext: false);
			if (business == null)
			{
				UnlockBuy(player);
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы должны находится на заправочной станции", 3000);
				return;
			}
			ProductData productData = Controller.Config.Products.Find((ProductData x) => x.Name == productName);
			if (productData == null)
			{
				UnlockBuy(player);
				return;
			}
			Product product = business.Products.Find((Product x) => x.Name == productName);
			if (product == null)
			{
				UnlockBuy(player);
				return;
			}
			long totalCost = BusinessManager.GetFinalPrice(product);
			if (paymentType != "Wallet" && paymentType != "Bank")
			{
				UnlockBuy(player);
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Неверный способ оплаты!", 3000);
				return;
			}
			if ((paymentType == "Wallet" && characterData.Money < totalCost) || (paymentType == "Bank" && Bank.GetBalance(characterData.Bank) < totalCost))
			{
				UnlockBuy(player);
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно средств!", 3000);
				return;
			}
			if (NeptuneEvo.Chars.Repository.isFreeSlots(player, productData.ItemId) != 0)
			{
				UnlockBuy(player);
				return;
			}
			int totalCostInt = (int)((totalCost > int.MaxValue) ? int.MaxValue : totalCost);
			string pay = ((paymentType == "Wallet") ? "Wallet" : "Bank");
			if (!(await BusinessManager.TryBuyFromBizAsync(player, business.ID, productName, 1, totalCostInt, pay, cloth: false, () => NeptuneEvo.Chars.Repository.AddNewItem(player, $"char_{characterData.UUID}", "inventory", productData.ItemId) != -1)))
			{
				UnlockBuy(player);
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "На запровочной станции нет " + productData.Name, 3000);
				return;
			}
			business.BuyItemBusiness(characterData.UUID, productName, totalCostInt);
			GameLog.Money($"player({characterData.UUID})", $"biz({business.ID})", totalCost, $"buyProduct({productData.ItemId})");
			EventSys.SendCoolMsg(player, "Покупка", "Покупка предмета", LangFunc.GetText(LangType.Ru, DataName.YouBuy, productData.Name, totalCost) ?? "", "", 6000);
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouBuy, productData.Name, totalCost) ?? "", 1000);
			UnlockBuy(player);
			Controller.Close(player);
		}
		catch (Exception arg)
		{
			UnlockBuy(player);
			Console.WriteLine(string.Format("{0}: {1} [{2}]", "On", arg, "Controller"));
		}
	}
}
