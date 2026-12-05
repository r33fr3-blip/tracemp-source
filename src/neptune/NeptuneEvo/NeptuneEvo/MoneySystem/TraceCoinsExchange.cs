using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;
using GTANetworkAPI;
using NeptuneEvo.Accounts;
using NeptuneEvo.Accounts.Models;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Players.Phone.Messages;
using NeptuneEvo.Utils;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.MoneySystem;

internal class TraceCoinsExchange : Script
{
	public static class Change_Point
	{
		public static readonly Vector3 Position = new Vector3(1115.5856f, 219.76988f, -49.435112f);

		public static readonly float Heading = -72.47301f;

		public const int TcToCashRate = 100000;

		public const int CashToTcRate = 300000;

		public const double TcToCashCommission = 0.03;

		public const double CashToTcCommission = 0.05;
	}

	private static int _moneyAttemptSeq;

	private static readonly nLog Log = new nLog("MoneySystem.TraceCoinsExchange");

	private const int ActionCooldownMs = 2500;

	private static readonly ConcurrentDictionary<int, DateTime> LastAction = new ConcurrentDictionary<int, DateTime>();

	private static readonly ConcurrentDictionary<int, object> CooldownLocks = new ConcurrentDictionary<int, object>();

	public static void OnResourceStart()
	{
		try
		{
			CustomColShape.CreateCylinderColShape(Change_Point.Position, 1.5f, 2f, 0u, ColShapeEnums.TraceCoinsExchange);
			NAPI.TextLabel.CreateTextLabel(Main.StringToU16("~w~Обмен TraceCoins~n~~g~'Взаимодействие'"), Change_Point.Position + new Vector3(0f, 0f, 1f), 5f, 0.3f, 0, new Color(255, 255, 255));
			NAPI.Marker.CreateMarker(29, Change_Point.Position - new Vector3(0f, 0f, 0.3f), new Vector3(), new Vector3(), 0.8f, new Color(77, 123, 255, 180));
		}
		catch (Exception arg)
		{
			Log.Write($"OnResourceStart Exception: {arg}", nLog.Type.Error);
		}
	}

	[Interaction(ColShapeEnums.TraceCoinsExchange, false, false)]
	public static void OnInteraction(ExtPlayer player)
	{
		try
		{
			if (player.IsCharacterData() && !Main.IHaveDemorgan(player, withsmg: true))
			{
				ClientEvents.client_traceCoinsExchange_open(player, BuildPayloadJson(player));
			}
		}
		catch (Exception arg)
		{
			Log.Write($"OnInteraction Exception: {arg}", nLog.Type.Error);
		}
	}

	[Interaction(ColShapeEnums.TraceCoinsExchange, false, true)]
	public static void OnExit(ExtPlayer player)
	{
		try
		{
			if (player.IsCharacterData())
			{
				ClientEvents.client_traceCoinsExchange_close(player);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"OnExit Exception: {arg}", nLog.Type.Error);
		}
	}

	[CustomEvent("traceCoinsExchange.action")]
	public static void OnAction(ExtPlayer player, string direction, int amount, string paySource = "cash")
	{
		if (!InboundArgs.traceCoinsExchange_actionArgs.TryParse(new object[3] { direction, amount, paySource }, out var dto, out var _))
		{
			return;
		}
		direction = dto.A0;
		amount = dto.A1;
		paySource = dto.A2;
		try
		{
			if (!player.IsCharacterData() || Main.IHaveDemorgan(player, withsmg: true))
			{
				return;
			}
			if (!IsInExchangeZone(player))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы должны находиться у точки обмена TraceCoins.", 3000);
			}
			else
			{
				if (!TryCheckCooldown(player))
				{
					return;
				}
				if (amount <= 0)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Укажите сумму больше нуля.", 3000);
					return;
				}
				direction = (direction ?? string.Empty).Trim().ToLowerInvariant();
				paySource = (paySource ?? "cash").Trim().ToLowerInvariant();
				if (!(direction == "tctocash"))
				{
					if (direction == "cashtotc")
					{
						int tcWanted = amount;
						string source = paySource;
						if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
						{
							await ProcessCashToTc(live, tcWanted, source).ConfigureAwait(continueOnCapturedContext: false);
						}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "OnAction", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\MoneySystem\\TraceCoinsExchange.cs", 146) != TaskQueueAdmitResult.Accepted)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
						}
					}
					else
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Неизвестное направление обмена.", 3000);
					}
				}
				else
				{
					int tcAmount = amount;
					if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
					{
						await ProcessTcToCash(live, tcAmount).ConfigureAwait(continueOnCapturedContext: false);
					}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "OnAction", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\MoneySystem\\TraceCoinsExchange.cs", 136) != TaskQueueAdmitResult.Accepted)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
					}
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"OnAction Exception: {arg}", nLog.Type.Error);
		}
	}

	private static async Task ProcessTcToCash(ExtPlayer player, int tcAmount)
	{
		AccountData accountData = player.GetAccountData();
		CharacterData characterData = player.GetCharacterData();
		if (accountData == null || characterData == null)
		{
			return;
		}
		await UpdateData.SyncTraceCoinsFromDbAsync(player).ConfigureAwait(continueOnCapturedContext: false);
		long num = (long)tcAmount * 100000L;
		long commission = CeilPercent(num, 0.03);
		long cashOut = num - commission;
		if (accountData.TraceCoins < tcAmount || cashOut <= 0 || characterData.Money + cashOut > 100000000000000L)
		{
			await Trigger.RunOnMainThreadAsync(() =>
			{
				if (player.IsCharacterData())
				{
					if (accountData.TraceCoins < tcAmount)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно Trace Coins.", 3000);
					}
					else if (cashOut <= 0)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сумма после комиссии слишком мала.", 3000);
					}
					else
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Превышен лимит наличных.", 3000);
					}
				}
			}, "ProcessTcToCash", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\MoneySystem\\TraceCoinsExchange.cs", 179).ConfigureAwait(continueOnCapturedContext: false);
			return;
		}
		int uuid = characterData.UUID;
		if (!(await UpdateData.TraceCoinsTryApplyAsync(player, -tcAmount, $"Обмен TC→$ (казино): {tcAmount} TC → {cashOut}$", immediateSave: true).ConfigureAwait(continueOnCapturedContext: false)).Item1)
		{
			await UpdateData.SyncTraceCoinsFromDbAsync(player).ConfigureAwait(continueOnCapturedContext: false);
			await Trigger.RunOnMainThreadAsync(() =>
			{
				if (player.IsCharacterData())
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно Trace Coins или ошибка сохранения.", 4000);
				}
			}, "ProcessTcToCash", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\MoneySystem\\TraceCoinsExchange.cs", 201).ConfigureAwait(continueOnCapturedContext: false);
			return;
		}
		string operationKey = EconomyOperationKeys.ForAttempt("tracecoins", "tc_to_cash", uuid, $"tc:{tcAmount}:out:{cashOut}", Guid.NewGuid().ToString("N"));
		bool flag;
		try
		{
			flag = await EconomyGrants.CreditCharacterAsync(operationKey, "tracecoins", "tc_to_cash", uuid, cashOut, "traceCoinsExchangeTcToCash").ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (Exception arg)
		{
			Log.Write($"ProcessTcToCash credit uuid={uuid} tc={tcAmount}: {arg}", nLog.Type.Error);
			flag = false;
		}
		if (!flag)
		{
			if (!(await UpdateData.TraceCoinsTryApplyAsync(player, tcAmount, $"Откат обмена TC→$ (казино): {tcAmount} TC", immediateSave: true).ConfigureAwait(continueOnCapturedContext: false)).Item1)
			{
				Log.Write($"ProcessTcToCash TC rollback failed uuid={uuid} tc={tcAmount}", nLog.Type.Error);
			}
			else
			{
				GameLog.Money("server", $"player({uuid})", tcAmount, "traceCoinsExchangeTcToCashRollback");
			}
			await UpdateData.SyncTraceCoinsFromDbAsync(player).ConfigureAwait(continueOnCapturedContext: false);
			await Trigger.RunOnMainThreadAsync(() =>
			{
				if (player.IsCharacterData())
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось зачислить наличные. Trace Coins возвращены.", 4000);
					SendRefresh(player);
				}
			}, "ProcessTcToCash", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\MoneySystem\\TraceCoinsExchange.cs", 238).ConfigureAwait(continueOnCapturedContext: false);
			return;
		}
		await Trigger.RunOnMainThreadAsync(() =>
		{
			if (player.IsCharacterData())
			{
				GameLog.Money($"player({uuid})", "server", commission, "traceCoinsExchangeTcToCashCommission");
				GameLog.Money($"player({uuid})", $"player({uuid})", cashOut, "traceCoinsExchangeTcToCash");
				NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(player, 101, $"Обмен TC→$: {tcAmount} TC → {Wallet.Format(cashOut)}$ (комиссия {Wallet.Format(commission)}$)", ServerTime.NowMsk);
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Вы обменяли {tcAmount} TC на {Wallet.Format(cashOut)}$ (комиссия {Wallet.Format(commission)}$).", 5000);
				SendRefresh(player);
			}
		}, "ProcessTcToCash", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\MoneySystem\\TraceCoinsExchange.cs", 252).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static async Task ProcessCashToTc(ExtPlayer player, int tcWanted, string paySource)
	{
		AccountData accountData = player.GetAccountData();
		CharacterData characterData = player.GetCharacterData();
		if (accountData == null || characterData == null)
		{
			return;
		}
		int num = (int)Math.Ceiling((double)tcWanted / 0.95);
		if (num <= 0)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Слишком малая сумма для обмена.", 3000);
			return;
		}
		long cost = (long)num * 300000L;
		if (cost <= 0)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Слишком малая сумма для обмена.", 3000);
			return;
		}
		long commissionCash = cost - (long)tcWanted * 300000L;
		int balanceBefore = accountData.TraceCoins;
		bool flag = paySource == "bank";
		int bankId = characterData.Bank;
		if (flag)
		{
			if (bankId <= 0 || !Bank.AccountExists(bankId))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У вас нет банковского счёта.", 3000);
			}
			else if (Bank.GetBalance(bankId) < cost)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно средств на банковском счёте.", 3000);
			}
			else if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				if (!(await BankTransferStore.TryDebitAsync(bankId, cost, player).ConfigureAwait(continueOnCapturedContext: false)))
				{
					await Trigger.RunOnMainThreadAsync(() =>
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось списать средства со счёта.", 3000);
					}, "ProcessCashToTc", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\MoneySystem\\TraceCoinsExchange.cs", 320).ConfigureAwait(continueOnCapturedContext: false);
				}
				else
				{
					await Trigger.RunOnMainThreadAsync(() =>
					{
						GameLog.Money($"bank({bankId})", "server", cost, "traceCoinsExchangeCashToTcBank");
					}, "ProcessCashToTc", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\MoneySystem\\TraceCoinsExchange.cs", 326).ConfigureAwait(continueOnCapturedContext: false);
					await FinishCashToTcAfterPayment(player, tcWanted, cost, commissionCash, balanceBefore, paidFromBank: true, bankId, null).ConfigureAwait(continueOnCapturedContext: false);
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "ProcessCashToTc", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\MoneySystem\\TraceCoinsExchange.cs", 315) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
			return;
		}
		if (characterData.Money < cost)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно наличных.", 3000);
			return;
		}
		string cashOp = EconomyOperationKeys.ForAttempt("tracecoins", "cash_to_tc", characterData.UUID, $"cost:{cost}", Interlocked.Increment(ref _moneyAttemptSeq).ToString());
		if (!(await EconomyMoneyDebit.TryDebitCharacterAsync(player, cashOp, "tracecoins", "cash_to_tc", cost, "traceCoinsExchangeCashToTcCash").ConfigureAwait(continueOnCapturedContext: false)))
		{
			await Trigger.RunOnMainThreadAsync(() =>
			{
				if (player.IsCharacterData())
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось списать наличные.", 3000);
				}
			}, "ProcessCashToTc", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\MoneySystem\\TraceCoinsExchange.cs", 349).ConfigureAwait(continueOnCapturedContext: false);
		}
		else
		{
			string cashDebitOp = cashOp;
			await Trigger.RunOnMainThreadAsync(() =>
			{
				GameLog.Money($"player({characterData.UUID})", "server", cost, "traceCoinsExchangeCashToTcCash");
			}, "ProcessCashToTc", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\MoneySystem\\TraceCoinsExchange.cs", 358).ConfigureAwait(continueOnCapturedContext: false);
			await FinishCashToTcAfterPayment(player, tcWanted, cost, commissionCash, balanceBefore, paidFromBank: false, bankId, cashDebitOp).ConfigureAwait(continueOnCapturedContext: false);
		}
	}

	private static async Task FinishCashToTcAfterPayment(ExtPlayer player, int tcWanted, long cost, long commissionCash, int balanceBefore, bool paidFromBank, int bankId, string? cashDebitOp)
	{
		AccountData accountData = player.GetAccountData();
		CharacterData characterData = player.GetCharacterData();
		if (accountData == null || characterData == null)
		{
			return;
		}
		if (!(await UpdateData.TraceCoinsTryApplyAsync(player, tcWanted, $"Обмен $→TC (казино): {cost}$ → {tcWanted} TC", immediateSave: true).ConfigureAwait(continueOnCapturedContext: false)).Item1 || accountData.TraceCoins - balanceBefore < tcWanted)
		{
			if (paidFromBank)
			{
				bool ok = await BankTransferStore.TryCreditAsync(bankId, cost, player).ConfigureAwait(continueOnCapturedContext: false);
				await UpdateData.SyncTraceCoinsFromDbAsync(player).ConfigureAwait(continueOnCapturedContext: false);
				await Trigger.RunOnMainThreadAsync(() =>
				{
					if (ok)
					{
						GameLog.Money("server", $"bank({bankId})", cost, "traceCoinsExchangeCashToTcRollback");
					}
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось зачислить Trace Coins. Средства возвращены.", 4000);
					SendRefresh(player);
				}, "FinishCashToTcAfterPayment", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\MoneySystem\\TraceCoinsExchange.cs", 383).ConfigureAwait(continueOnCapturedContext: false);
			}
			else
			{
				if (!string.IsNullOrEmpty(cashDebitOp))
				{
					EconomyMoneyDebit.EnqueueRefund(cashDebitOp, "tracecoins", characterData.UUID, cost, "traceCoinsExchangeCashToTcRollback");
					GameLog.Money("server", $"player({characterData.UUID})", cost, "traceCoinsExchangeCashToTcRollback");
				}
				await UpdateData.SyncTraceCoinsFromDbAsync(player).ConfigureAwait(continueOnCapturedContext: false);
				await Trigger.RunOnMainThreadAsync(() =>
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось зачислить Trace Coins. Средства возвращены.", 4000);
					SendRefresh(player);
				}, "FinishCashToTcAfterPayment", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\MoneySystem\\TraceCoinsExchange.cs", 400).ConfigureAwait(continueOnCapturedContext: false);
			}
		}
		else
		{
			await Trigger.RunOnMainThreadAsync(() =>
			{
				NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(player, 101, $"Обмен $→TC: {Wallet.Format(cost)}$ → {tcWanted} TC (комиссия {Wallet.Format(commissionCash)}$)", ServerTime.NowMsk);
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Вы купили {tcWanted} TC за {Wallet.Format(cost)}$ (комиссия {Wallet.Format(commissionCash)}$).", 5000);
				SendRefresh(player);
			}, "FinishCashToTcAfterPayment", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\MoneySystem\\TraceCoinsExchange.cs", 408).ConfigureAwait(continueOnCapturedContext: false);
		}
	}

	private static long CeilPercent(long value, double percent)
	{
		if (value <= 0 || percent <= 0.0)
		{
			return 0L;
		}
		return (long)Math.Ceiling((double)value * percent);
	}

	private static bool IsInExchangeZone(ExtPlayer player)
	{
		return CustomColShape.GetData(player, ColShapeEnums.TraceCoinsExchange) != null;
	}

	private static bool TryCheckCooldown(ExtPlayer player)
	{
		int id = player.Id;
		lock (CooldownLocks.GetOrAdd(id, (int _) => new object()))
		{
			if (LastAction.TryGetValue(id, out var value) && (DateTime.Now - value).TotalMilliseconds < 2500.0)
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Подождите перед следующим обменом.", 2500);
				return false;
			}
			LastAction[id] = DateTime.Now;
			return true;
		}
	}

	public static void ClearCooldown(ExtPlayer player)
	{
		if (!(player == null))
		{
			ushort id = player.Id;
			LastAction.TryRemove(id, out var _);
			CooldownLocks.TryRemove(id, out object _);
		}
	}

	private static void SendRefresh(ExtPlayer player)
	{
		ClientEvents.client_traceCoinsExchange_refresh(player, BuildPayloadJson(player));
	}

	private static string BuildPayloadJson(ExtPlayer player)
	{
		AccountData accountData = player.GetAccountData();
		CharacterData characterData = player.GetCharacterData();
		long bank = 0L;
		if (characterData != null && characterData.Bank > 0 && Bank.AccountExists(characterData.Bank))
		{
			bank = Bank.GetBalance(characterData.Bank);
		}
		return JsonConvert.SerializeObject(new
		{
			tcRateOut = 100000,
			tcRateIn = 300000,
			commissionTcToCash = 3,
			commissionCashToTc = 5,
			traceCoins = (accountData?.TraceCoins ?? 0),
			cash = (characterData?.Money ?? 0),
			bank = bank
		});
	}
}
