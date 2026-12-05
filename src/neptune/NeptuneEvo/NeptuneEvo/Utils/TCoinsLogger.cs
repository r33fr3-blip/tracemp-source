using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using NeptuneEvo.Accounts;
using NeptuneEvo.Accounts.Models;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Database.Models;
using NeptuneEvo.Handles;
using Redage.SDK;

namespace NeptuneEvo.Utils;

public static class TCoinsLogger
{
	private class TransactionRecord
	{
		public DateTime Time { get; set; }

		public string? Operation { get; set; }

		public int Amount { get; set; }

		public int BalanceBefore { get; set; }

		public int BalanceAfter { get; set; }
	}

	private class SuspiciousActivityTracker
	{
		public List<DateTime> OperationTimes { get; set; } = new List<DateTime>();

		public int SuspiciousCount { get; set; }
	}

	private static readonly nLog Log = new nLog("Utils.TCoinsLogger");

	private static readonly ConcurrentDictionary<int, List<TransactionRecord>> PlayerTransactionHistory = new ConcurrentDictionary<int, List<TransactionRecord>>();

	private static readonly ConcurrentDictionary<int, SuspiciousActivityTracker> SuspiciousTrackers = new ConcurrentDictionary<int, SuspiciousActivityTracker>();

	public static void LogTransaction(ExtPlayer player, string operation, int amount, int balanceBefore, int balanceAfter, string context)
	{
		try
		{
			if (player == null)
			{
				return;
			}
			AccountData? accountData = player.GetAccountData();
			CharacterData characterData = player.GetCharacterData();
			if (accountData == null || characterData == null)
			{
				return;
			}
			int playerId = player.Value;
			int gen = player.SessionData?.SessionGeneration ?? 0;
			bool requireGen = player.SessionData != null;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				if (!Trigger.TryResolvePlayer(playerId, gen, requireGen, out ExtPlayer player2))
				{
					return;
				}
				try
				{
					await CurrencyProtectionLogger.LogTransactionAsync(player2, operation, "TC", amount, balanceBefore, balanceAfter, context);
				}
				catch
				{
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "LogTransaction", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Utils\\TCoinsLogger.cs", 52) != TaskQueueAdmitResult.Accepted)
			{
				int pid = player.Value;
				int g = player.SessionData?.SessionGeneration ?? 0;
				bool req = player.SessionData != null;
				Trigger.SetMainTask(() =>
				{
					if (Trigger.TryResolvePlayer(pid, g, req, out ExtPlayer player2))
					{
						Notify.Send(player2, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
					}
				}, "LogTransaction", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Utils\\TCoinsLogger.cs", 68);
			}
			if (characterData.UUID > 0)
			{
				List<TransactionRecord> orAdd = PlayerTransactionHistory.GetOrAdd(characterData.UUID, (int _) => new List<TransactionRecord>());
				lock (orAdd)
				{
					orAdd.Add(new TransactionRecord
					{
						Time = DateTime.Now,
						Operation = operation,
						Amount = amount,
						BalanceBefore = balanceBefore,
						BalanceAfter = balanceAfter
					});
					if (orAdd.Count > 100)
					{
						orAdd.RemoveAt(0);
					}
				}
			}
			CheckForAnomalies(player, operation, amount, balanceBefore, balanceAfter);
		}
		catch (Exception arg)
		{
			Log.Write($"LogTransaction Exception: {arg}", nLog.Type.Error);
		}
	}

	public static void LogSuspiciousActivity(ExtPlayer player, string operation, string reason)
	{
		try
		{
			if (player == null)
			{
				return;
			}
			AccountData? accountData = player.GetAccountData();
			CharacterData characterData = player.GetCharacterData();
			if (accountData == null || characterData == null)
			{
				return;
			}
			int playerId = player.Value;
			int gen = player.SessionData?.SessionGeneration ?? 0;
			bool requireGen = player.SessionData != null;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				if (!Trigger.TryResolvePlayer(playerId, gen, requireGen, out ExtPlayer player2))
				{
					return;
				}
				try
				{
					await CurrencyProtectionLogger.LogSuspiciousActivityAsync(player2, operation, "TC", reason);
				}
				catch
				{
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "LogSuspiciousActivity", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Utils\\TCoinsLogger.cs", 115) != TaskQueueAdmitResult.Accepted)
			{
				int pid = player.Value;
				int g = player.SessionData?.SessionGeneration ?? 0;
				bool req = player.SessionData != null;
				Trigger.SetMainTask(() =>
				{
					if (Trigger.TryResolvePlayer(pid, g, req, out ExtPlayer player2))
					{
						Notify.Send(player2, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
					}
				}, "LogSuspiciousActivity", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Utils\\TCoinsLogger.cs", 131);
			}
			if (characterData.UUID <= 0)
			{
				return;
			}
			SuspiciousActivityTracker orAdd = SuspiciousTrackers.GetOrAdd(characterData.UUID, (int _) => new SuspiciousActivityTracker());
			lock (orAdd)
			{
				orAdd.SuspiciousCount++;
				if (orAdd.SuspiciousCount >= 5)
				{
					LogDuplicationAttempt(player, operation, $"Множественные подозрительные действия: {orAdd.SuspiciousCount}");
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"LogSuspiciousActivity Exception: {arg}", nLog.Type.Error);
		}
	}

	public static void LogError(ExtPlayer player, string operation, Exception exception)
	{
		try
		{
			if (player == null)
			{
				return;
			}
			player.GetAccountData();
			player.GetCharacterData();
			int playerId = player.Value;
			int gen = player.SessionData?.SessionGeneration ?? 0;
			bool requireGen = player.SessionData != null;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				if (!Trigger.TryResolvePlayer(playerId, gen, requireGen, out ExtPlayer player2))
				{
					return;
				}
				try
				{
					await CurrencyProtectionLogger.LogErrorAsync(player2, operation, "TC", exception);
				}
				catch
				{
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "LogError", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Utils\\TCoinsLogger.cs", 169) == TaskQueueAdmitResult.Accepted)
			{
				return;
			}
			Trigger.SetMainTask(() =>
			{
				if (Trigger.TryResolvePlayer(playerId, gen, requireGen, out ExtPlayer player2))
				{
					Notify.Send(player2, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
				}
			}, "LogError", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Utils\\TCoinsLogger.cs", 182);
		}
		catch (Exception arg)
		{
			Log.Write($"LogError Exception: {arg}", nLog.Type.Error);
		}
	}

	public static void LogDuplicationAttempt(ExtPlayer player, string operation, string details = "")
	{
		try
		{
			if (player == null)
			{
				return;
			}
			AccountData? accountData = player.GetAccountData();
			CharacterData characterData = player.GetCharacterData();
			if (accountData == null || characterData == null)
			{
				return;
			}
			int playerId = player.Value;
			int gen = player.SessionData?.SessionGeneration ?? 0;
			bool requireGen = player.SessionData != null;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				if (!Trigger.TryResolvePlayer(playerId, gen, requireGen, out ExtPlayer player2))
				{
					return;
				}
				try
				{
					await CurrencyProtectionLogger.LogDuplicationAttemptAsync(player2, operation, "TC", details);
				}
				catch
				{
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "LogDuplicationAttempt", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Utils\\TCoinsLogger.cs", 209) != TaskQueueAdmitResult.Accepted)
			{
				Trigger.SetMainTask(() =>
				{
					if (Trigger.TryResolvePlayer(playerId, gen, requireGen, out ExtPlayer player2))
					{
						Notify.Send(player2, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
					}
				}, "LogDuplicationAttempt", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Utils\\TCoinsLogger.cs", 222);
			}
			Trigger.SetMainTask(() =>
			{
				if (Trigger.TryResolvePlayer(playerId, gen, requireGen, out ExtPlayer player2))
				{
					Notify.Send(player2, NotifyType.Warning, NotifyPosition.BottomCenter, "Обнаружена подозрительная активность. Ваши действия записаны.", 5000);
				}
			}, "LogDuplicationAttempt", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Utils\\TCoinsLogger.cs", 228);
		}
		catch (Exception arg)
		{
			Log.Write($"LogDuplicationAttempt Exception: {arg}", nLog.Type.Error);
		}
	}

	public static void LogEventCoinOperation(ExtPlayer player, string operation, int amount, string itemType, string details)
	{
		try
		{
			if (player == null)
			{
				return;
			}
			AccountData? accountData = player.GetAccountData();
			CharacterData characterData = player.GetCharacterData();
			if (accountData == null || characterData == null)
			{
				return;
			}
			int playerId = player.Value;
			int gen = player.SessionData?.SessionGeneration ?? 0;
			bool requireGen = player.SessionData != null;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				if (!Trigger.TryResolvePlayer(playerId, gen, requireGen, out ExtPlayer player2))
				{
					return;
				}
				try
				{
					await CurrencyProtectionLogger.LogTransactionAsync(player2, operation, "EVENTCOINS", amount, 0, 0, itemType + ": " + details);
				}
				catch
				{
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "LogEventCoinOperation", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Utils\\TCoinsLogger.cs", 255) == TaskQueueAdmitResult.Accepted)
			{
				return;
			}
			Trigger.SetMainTask(() =>
			{
				if (Trigger.TryResolvePlayer(playerId, gen, requireGen, out ExtPlayer player2))
				{
					Notify.Send(player2, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
				}
			}, "LogEventCoinOperation", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Utils\\TCoinsLogger.cs", 268);
		}
		catch (Exception arg)
		{
			Log.Write($"LogEventCoinOperation Exception: {arg}", nLog.Type.Error);
		}
	}

	private static void CheckForAnomalies(ExtPlayer player, string operation, int amount, int balanceBefore, int balanceAfter)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null && characterData.UUID > 0 && balanceAfter < 0)
			{
				LogDuplicationAttempt(player, operation, $"Баланс ушёл в минус: {balanceAfter}");
			}
		}
		catch (Exception arg)
		{
			Log.Write($"CheckForAnomalies Exception: {arg}", nLog.Type.Error);
		}
	}

	public static void ClearPlayerHistory(int uuid)
	{
		try
		{
			PlayerTransactionHistory.TryRemove(uuid, out List<TransactionRecord> _);
			SuspiciousTrackers.TryRemove(uuid, out SuspiciousActivityTracker _);
		}
		catch (Exception arg)
		{
			Log.Write($"ClearPlayerHistory Exception: {arg}", nLog.Type.Error);
		}
	}

	public static int GetSuspiciousCount(int uuid)
	{
		try
		{
			if (SuspiciousTrackers.TryGetValue(uuid, out SuspiciousActivityTracker value))
			{
				lock (value)
				{
					return value.SuspiciousCount;
				}
			}
			return 0;
		}
		catch (Exception arg)
		{
			Log.Write($"GetSuspiciousCount Exception: {arg}", nLog.Type.Error);
			return 0;
		}
	}
}
