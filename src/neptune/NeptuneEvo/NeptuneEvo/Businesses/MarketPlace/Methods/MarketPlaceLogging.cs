using System;
using System.Threading;
using NeptuneEvo.Businesses.MarketPlace.DTOs.Params;
using NeptuneEvo.Businesses.MarketPlace.Enums;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Database.Models;
using NeptuneEvo.Handles;
using Redage.SDK;

namespace NeptuneEvo.Businesses.MarketPlace.Methods;

public static class MarketPlaceLogging
{
	public static void LogCreate(ExtPlayer player, int lotId, string lotType, long price, long commission, int count, string paymentType, string data)
	{
		if (player == null || !Main.SafeEntityExists(player) || !player.IsCharacterData())
		{
			return;
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData != null)
		{
			int playerUuid = characterData.UUID;
			string playerName = player.Name;
			Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				await MarketPlaceLog.LogAsync(playerUuid, playerName, "CREATE", lotId, lotType, price, commission, count, paymentType, data);
			}, -1, default, 30000, TaskQueueWorkPolicy.ExecuteAll, "LogCreate", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Methods\\Logging.cs", 26);
		}
	}

	public static void LogCompletedPurchase(MarketplacePurchaseStore.PurchaseRow purchase)
	{
		if (purchase == null || purchase.LotId <= 0 || purchase.BuyerUuid <= 0)
		{
			return;
		}
		LotType lotType = (LotType)purchase.LotType;
		string lotType2 = lotType.ToString();
		Main.TryGetPlayerName(purchase.BuyerUuid, out string name);
		Main.TryGetPlayerName(purchase.SellerUuid, out string name2);
		int? itemId = null;
		string itemData = null;
		if ((purchase.LotType == 4 || purchase.LotType == 6) && !string.IsNullOrEmpty(purchase.LotData))
		{
			string[] array = purchase.LotData.Split("@@");
			if (array.Length != 0 && int.TryParse(array[0], out var result))
			{
				itemId = result;
			}
			if (array.Length >= 3)
			{
				itemData = array[2];
			}
		}
		LogBuy(purchase.BuyerUuid, name ?? "", purchase.LotId, lotType2, purchase.Amount, (purchase.Count < 1) ? 1 : purchase.Count, "Wallet", purchase.SellerUuid, name2 ?? "", itemId, itemData, purchase.LotData);
	}

	public static void LogBuy(ExtPlayer player, int lotId, string lotType, long price, int count, string paymentType, int sellerUuid, string sellerName, int? itemId = null, string? itemData = null, string? data = null)
	{
		if (!(player == null) && Main.SafeEntityExists(player) && player.IsCharacterData())
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				LogBuy(characterData.UUID, player.Name, lotId, lotType, price, count, paymentType, sellerUuid, sellerName, itemId, itemData, data);
			}
		}
	}

	public static void LogBuy(int playerUuid, string playerName, int lotId, string lotType, long price, int count, string paymentType, int sellerUuid, string sellerName, int? itemId = null, string? itemData = null, string? data = null)
	{
		if (playerUuid <= 0 || lotId <= 0)
		{
			return;
		}
		string formattedData = data;
		int result2;
		int result3;
		if (lotType == "Vehicle" && !string.IsNullOrEmpty(data) && int.TryParse(data, out var result))
		{
			try
			{
				VehicleParams vehicleParams = new VehicleParams(data);
				if (vehicleParams != null && !string.IsNullOrEmpty(vehicleParams.Model))
				{
					string text = vehicleParams.ModelName ?? vehicleParams.Model;
					string text2 = vehicleParams.MotorShow ?? "";
					formattedData = $"{vehicleParams.Model}@@{result}@@{text}@@{text2}";
				}
			}
			catch (Exception arg)
			{
				Console.WriteLine($"[MarketPlaceLogging.LogBuy] Error getting vehicle data: {arg}");
			}
		}
		else if (lotType == "Business" && !string.IsNullOrEmpty(data) && int.TryParse(data, out result2))
		{
			try
			{
				BusinessParams businessParams = new BusinessParams(data);
				if (businessParams != null)
				{
					string arg2 = businessParams.Name ?? "";
					string arg3 = businessParams.Area ?? "";
					formattedData = $"{result2}@@{arg2}@@{arg3}";
				}
			}
			catch (Exception arg4)
			{
				Console.WriteLine($"[MarketPlaceLogging.LogBuy] Error getting business data: {arg4}");
			}
		}
		else if (lotType == "House" && !string.IsNullOrEmpty(data) && int.TryParse(data, out result3))
		{
			try
			{
				HouseParams houseParams = new HouseParams(data);
				if (houseParams != null)
				{
					string arg5 = houseParams.Area ?? "";
					formattedData = $"{result3}@@{arg5}";
				}
			}
			catch (Exception arg6)
			{
				Console.WriteLine($"[MarketPlaceLogging.LogBuy] Error getting house data: {arg6}");
			}
		}
		Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			await MarketPlaceLog.LogAsync(playerUuid, playerName, "BUY", lotId, lotType, price, 0L, count, paymentType, additionalInfo: $"Seller: {sellerName} (UUID: {sellerUuid})", itemId: itemId, itemData: itemData, data: formattedData, sellerUuid: sellerUuid);
		}, -1, default, 30000, TaskQueueWorkPolicy.ExecuteAll, "LogBuy", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Methods\\Logging.cs", 145);
	}

	public static void LogDelete(ExtPlayer player, int lotId, string lotType, long removePrice = 0L)
	{
		if (player == null || !Main.SafeEntityExists(player) || !player.IsCharacterData())
		{
			return;
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData != null)
		{
			int playerUuid = characterData.UUID;
			string playerName = player.Name;
			Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				await MarketPlaceLog.LogAsync(playerUuid, playerName, "DELETE", lotId, lotType, 0L, removePrice, 0, "Wallet");
			}, -1, default, 30000, TaskQueueWorkPolicy.ExecuteAll, "LogDelete", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Methods\\Logging.cs", 176);
		}
	}

	public static void LogEdit(ExtPlayer player, int lotId, string lotType, long oldPrice, long newPrice, string changes)
	{
		if (player == null || !Main.SafeEntityExists(player) || !player.IsCharacterData())
		{
			return;
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData != null)
		{
			int playerUuid = characterData.UUID;
			string playerName = player.Name;
			Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				await MarketPlaceLog.LogAsync(playerUuid, playerName, "EDIT", lotId, lotType, newPrice, 0L, 0, null, null, $"OldPrice: {oldPrice}, Changes: {changes}");
			}, -1, default, 30000, TaskQueueWorkPolicy.ExecuteAll, "LogEdit", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Methods\\Logging.cs", 202);
		}
	}

	public static void LogBet(ExtPlayer player, int lotId, string lotType, long betAmount, int multiplier)
	{
		if (player == null || !Main.SafeEntityExists(player) || !player.IsCharacterData())
		{
			return;
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData != null)
		{
			int playerUuid = characterData.UUID;
			string playerName = player.Name;
			Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				await MarketPlaceLog.LogAsync(playerUuid, playerName, "BET", lotId, lotType, betAmount, 0L, 0, null, null, $"Multiplier: {multiplier}");
			}, -1, default, 30000, TaskQueueWorkPolicy.ExecuteAll, "LogBet", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Methods\\Logging.cs", 228);
		}
	}

	public static void LogProlong(ExtPlayer player, int lotId, string lotType, long price, int hours)
	{
		if (player == null || !Main.SafeEntityExists(player) || !player.IsCharacterData())
		{
			return;
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData != null)
		{
			int playerUuid = characterData.UUID;
			string playerName = player.Name;
			Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				await MarketPlaceLog.LogAsync(playerUuid, playerName, "PROLONG", lotId, lotType, price, 0L, 0, null, null, $"Hours: {hours}");
			}, -1, default, 30000, TaskQueueWorkPolicy.ExecuteAll, "LogProlong", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Methods\\Logging.cs", 254);
		}
	}
}
