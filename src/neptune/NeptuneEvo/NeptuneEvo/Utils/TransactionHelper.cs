using System;
using System.Collections.Generic;
using NeptuneEvo.Character;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using Redage.SDK;

namespace NeptuneEvo.Utils;

public static class TransactionHelper
{
	private static readonly nLog Log = new nLog("Utils.TransactionHelper");

	public static bool TryStartOperation(ExtPlayer player, string operationName, int cooldownMs)
	{
		try
		{
			if (player == null || !player.IsCharacterData())
			{
				return false;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return false;
			}
			if (sessionData.OperationLocks == null)
			{
				sessionData.OperationLocks = new Dictionary<string, DateTime>();
			}
			lock (sessionData.OperationLocks)
			{
				if (sessionData.OperationLocks.ContainsKey(operationName))
				{
					DateTime dateTime = sessionData.OperationLocks[operationName];
					TimeSpan timeSpan = DateTime.Now - dateTime;
					if (timeSpan.TotalMilliseconds < (double)cooldownMs)
					{
						double num = (double)cooldownMs - timeSpan.TotalMilliseconds;
						Log.Write($"TryStartOperation: Игрок {player.Name} попытался выполнить '{operationName}' слишком быстро. Осталось {num:F0}мс", nLog.Type.Warn);
						return false;
					}
				}
				sessionData.OperationLocks[operationName] = DateTime.Now;
				return true;
			}
		}
		catch (Exception arg)
		{
			Log.Write($"TryStartOperation Exception: {arg}", nLog.Type.Error);
			return false;
		}
	}

	public static void EndOperation(ExtPlayer player, string operationName)
	{
		try
		{
			if (player == null || !player.IsCharacterData())
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || sessionData.OperationLocks == null)
			{
				return;
			}
			lock (sessionData.OperationLocks)
			{
				sessionData.OperationLocks.Remove(operationName);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"EndOperation Exception: {arg}", nLog.Type.Error);
		}
	}

	public static bool IsOperationLocked(ExtPlayer player, string operationName)
	{
		try
		{
			if (player == null || !player.IsCharacterData())
			{
				return true;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || sessionData.OperationLocks == null)
			{
				return false;
			}
			lock (sessionData.OperationLocks)
			{
				return sessionData.OperationLocks.ContainsKey(operationName);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"IsOperationLocked Exception: {arg}", nLog.Type.Error);
			return true;
		}
	}

	public static void ClearAllOperations(ExtPlayer player)
	{
		try
		{
			if (player == null || !player.IsCharacterData())
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || sessionData.OperationLocks == null)
			{
				return;
			}
			lock (sessionData.OperationLocks)
			{
				sessionData.OperationLocks.Clear();
			}
		}
		catch (Exception arg)
		{
			Log.Write($"ClearAllOperations Exception: {arg}", nLog.Type.Error);
		}
	}
}
