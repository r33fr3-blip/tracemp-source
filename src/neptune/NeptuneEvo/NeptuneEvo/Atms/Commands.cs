using System;
using System.Globalization;
using System.Linq;
using System.Threading;
using GTANetworkAPI;
using NeptuneEvo.Atms.Models;
using NeptuneEvo.Businesses.MarketPlace.Methods;
using NeptuneEvo.Character;
using NeptuneEvo.Core;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.MoneySystem;
using Redage.SDK;

namespace NeptuneEvo.Atms;

public class Commands : Script
{
	[Command("takeoffatm")]
	public static void CMD_takeOffAtm(ExtPlayer admin, int id)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(admin, "takeoffatm"))
			{
				return;
			}
			AtmData byId = Repository.GetById(id);
			if (byId == null)
			{
				Notify.Send(admin, NotifyType.Error, NotifyPosition.BottomCenter, "Банкомат не найден", 3000);
				return;
			}
			if (!byId.IsOwner())
			{
				Notify.Send(admin, NotifyType.Error, NotifyPosition.BottomCenter, "У банкомата нет владельца", 3000);
				return;
			}
			int ownerUuid = byId.OwnerUuid;
			string owner = byId.Owner;
			uint atmId = byId.Id;
			long compensation = Convert.ToInt64((double)byId.GetDisplaySellPrice() * 0.8);
			int? adminUuid = admin.GetCharacterData()?.UUID;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				bool ok = false;
				try
				{
					ok = await PropertyOwnershipStore.TryCommitAsync($"atm:admin-take:{atmId}:{ownerUuid}", OwnershipAssetKind.atm, (int)atmId, ownerUuid, 0, "admin_takeoff", null, (compensation > 0) ? new PropertyEconomyCreditSpec?(new PropertyEconomyCreditSpec($"atm:admin-take:{atmId}:{ownerUuid}", "character", ownerUuid, compensation, "atm_admin_take")) : ((PropertyEconomyCreditSpec?)null)).ConfigureAwait(continueOnCapturedContext: false);
					if (ok && compensation > 0)
					{
						await EconomyLedger.DrainCharacterAsync(ownerUuid).ConfigureAwait(continueOnCapturedContext: false);
					}
				}
				catch (Exception arg2)
				{
					AtmManager.Log.Write($"CMD_takeOffAtm Exception: {arg2}");
				}
				if (!ok)
				{
					EconomyIntegrityDiagnostics.AlertOperational("atm_takeoff_failed", $"atm={atmId} uuid={ownerUuid} amount={compensation}");
					Trigger.SetMainTask(() =>
					{
						Notify.Send(admin, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось отобрать банкомат", 5000);
					}, "CMD_takeOffAtm", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Atms\\Commands.cs", 79);
				}
				else
				{
					Trigger.SetMainTask(() =>
					{
						try
						{
							AtmData byId2 = Repository.GetById(atmId);
							if (byId2 == null)
							{
								Notify.Send(admin, NotifyType.Error, NotifyPosition.BottomCenter, "Банкомат уже изменён", 3000);
							}
							else
							{
								ExtPlayer playerByUUID = Main.GetPlayerByUUID(ownerUuid);
								if (playerByUUID != null && playerByUUID.IsCharacterData())
								{
									Notify.Send(playerByUUID, NotifyType.Warning, NotifyPosition.BottomCenter, "Администратор отобрал у Вас банкомат", 3000);
								}
								if (Bank.Get(byId2.BankId) != null)
								{
									Bank.SetBalance(byId2.BankId, 0L);
								}
								MarketplaceOwnership.ProjectClear(OwnershipAssetKind.atm, (int)atmId, ownerUuid);
								GameLog.Money("server", $"player({ownerUuid})", compensation, $"takeoffAtm({atmId})");
								Notify.Send(admin, NotifyType.Info, NotifyPosition.BottomCenter, "Вы отобрали банкомат у " + owner, 3000);
								GameLog.Admin(adminUuid, $"takeoffAtm({atmId})");
							}
						}
						catch (Exception arg3)
						{
							AtmManager.Log.Write($"CMD_takeOffAtm apply Exception: {arg3}");
						}
					}, "CMD_takeOffAtm", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Atms\\Commands.cs", 87);
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "CMD_takeOffAtm", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Atms\\Commands.cs", 44) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(admin, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
		catch (Exception arg)
		{
			AtmManager.Log.Write($"CMD_takeOffAtm Exception: {arg}");
		}
	}

	[Command("atm", GreedyArg = true)]
	public static void AtmCommand(ExtPlayer player, string args)
	{
		if (player == null || !player.IsCharacterData())
		{
			return;
		}
		string[] array = (args ?? string.Empty).Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
		if (array.Length == 0)
		{
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Используйте: /atm info <index> | /atm setcommission <index> <inLow> <inHigh> <outLow> <outHigh> <transferLow> <transferHigh> [threshold]", 8000);
			return;
		}
		string text = array[0].ToLower();
		int result2;
		if (!(text == "info"))
		{
			if (text == "setcommission")
			{
				int result;
				if (player.CharacterData == null || player.CharacterData.AdminLVL < 1)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно прав", 3000);
				}
				else if (array.Length < 9 || !int.TryParse(array[1], out result))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Используйте: /atm setcommission <index> <inLow> <inHigh> <outLow> <outHigh> <transferLow> <transferHigh> [threshold]", 8000);
				}
				else
				{
					SetCommission(player, result, array.Skip(2).ToArray());
				}
			}
			else
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Неизвестная подкоманда /atm", 3000);
			}
		}
		else if (array.Length < 2 || !int.TryParse(array[1], out result2))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Используйте: /atm info <index>", 3000);
		}
		else
		{
			ShowInfo(player, result2);
		}
	}

	private static void ShowInfo(ExtPlayer player, int atmIndex)
	{
		AtmData byIndex = Repository.GetByIndex(atmIndex);
		if (byIndex == null)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "ATM не найден", 3000);
			return;
		}
		long balance = Bank.GetBalance(byIndex.BankId);
		Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, $"ATM #{atmIndex} id={byIndex.Id} owner={byIndex.Owner} ({byIndex.OwnerUuid}) premium={byIndex.IsPremium} auction={byIndex.IsAuction} " + $"checks={byIndex.ChecksLeft}/{byIndex.ChecksMax} markup={byIndex.OwnerMarkup}% bank={balance} " + $"in={byIndex.CommissionInLow}/{byIndex.CommissionInHigh} out={byIndex.CommissionOutLow}/{byIndex.CommissionOutHigh} " + $"transfer={byIndex.CommissionTransferLow}/{byIndex.CommissionTransferHigh} threshold={byIndex.CommissionThreshold}", 15000);
	}

	private static void SetCommission(ExtPlayer player, int atmIndex, string[] values)
	{
		AtmData byIndex = Repository.GetByIndex(atmIndex);
		if (byIndex == null)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "ATM не найден", 3000);
			return;
		}
		if (values.Length < 7 || !TryParseRate(values[0], out var rate) || !TryParseRate(values[1], out var rate2) || !TryParseRate(values[2], out var rate3) || !TryParseRate(values[3], out var rate4) || !TryParseRate(values[4], out var rate5) || !TryParseRate(values[5], out var rate6))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Некорректные значения комиссий", 3000);
			return;
		}
		byIndex.CommissionInLow = rate;
		byIndex.CommissionInHigh = rate2;
		byIndex.CommissionOutLow = rate3;
		byIndex.CommissionOutHigh = rate4;
		byIndex.CommissionTransferLow = rate5;
		byIndex.CommissionTransferHigh = rate6;
		if (values.Length >= 8 && long.TryParse(values[7], out var result))
		{
			byIndex.CommissionThreshold = result;
		}
		byIndex.IsSave = true;
		Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Комиссии ATM #{atmIndex} обновлены", 5000);
	}

	private static bool TryParseRate(string value, out double rate)
	{
		rate = 0.0;
		if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out rate))
		{
			return false;
		}
		if (rate >= 0.0)
		{
			return rate <= 1.0;
		}
		return false;
	}
}
