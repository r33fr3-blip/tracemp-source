using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Runtime.ExceptionServices;
using System.Threading;
using System.Threading.Tasks;
using MySqlConnector;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Database.Models;
using NeptuneEvo.Handles;
using NeptuneEvo.MoneySystem;
using NeptuneEvo.Utils.Sync;
using Redage.SDK;
using Redage.SDK.Models;

namespace NeptuneEvo.Core;

public static class EconomyWipeBarrier
{
	private static readonly nLog Log = new nLog("Core.EconomyWipeBarrier");

	private static readonly ConcurrentDictionary<int, byte> WalletBlocked = new ConcurrentDictionary<int, byte>();

	public static bool IsWalletBlocked(int uuid)
	{
		if (uuid <= 0)
		{
			return false;
		}
		if (!CharacterWipeJobs.IsWalletPhaseBlockedSync(uuid))
		{
			WalletBlocked.TryRemove(uuid, out var _);
			return false;
		}
		WalletBlocked[uuid] = 1;
		return true;
	}

	public static async Task WipeCharacterMoneyAsync(int uuid, int personalBankId, IReadOnlyList<int> propertyBankIds, long cashAfter, string reason)
	{
		if (uuid <= 0)
		{
			throw new ArgumentException("uuid must be positive", "uuid");
		}
		HashSet<int> bankIds = new HashSet<int>();
		if (personalBankId > 0)
		{
			bankIds.Add(personalBankId);
		}
		foreach (int item in propertyBankIds ?? Array.Empty<int>())
		{
			if (item > 0)
			{
				bankIds.Add(item);
			}
		}
		List<string> list = new List<string> { EconomyWriteCoordinator.Character(uuid) };
		foreach (int item2 in bankIds.OrderBy((int x) => x))
		{
			list.Add(EconomyWriteCoordinator.Bank(item2));
		}
		List<(string Type, int Id)> targets = new List<(string, int)> { ("character", uuid) };
		foreach (int item3 in bankIds.OrderBy((int x) => x))
		{
			targets.Add(("bank", item3));
		}
		await EconomyWriteCoordinator.RunAsync(list, async () =>
		{
			WalletBlocked[uuid] = 1;
			Money.DiscardMoneyFlush(uuid);
			long sessionId = EconomyRamProjection.CaptureSession(uuid);
			MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
			await using MySqlConnection connection = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase));
			await connection.OpenAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			await using MySqlTransaction tx = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			try
			{
				await EconomyLedger.CancelPendingForWipeInTx(connection, tx, targets).ConfigureAwait(continueOnCapturedContext: false);
				await using (MySqlCommand cash = new MySqlCommand("UPDATE `characters` SET `money`=@m WHERE `uuid`=@u", connection, tx))
				{
					cash.Parameters.AddWithValue("@m", cashAfter);
					cash.Parameters.AddWithValue("@u", uuid);
					await cash.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
				}
				foreach (int item4 in bankIds)
				{
					await using MySqlCommand cash = new MySqlCommand("UPDATE `money` SET `balance`=0 WHERE `id`=@id", connection, tx);
					cash.Parameters.AddWithValue("@id", item4);
					await cash.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
				}
				await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			}
			catch (Exception ex)
			{
				Exception e = ex;
				try
				{
					await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch
				{
				}
				WalletBlocked.TryRemove(uuid, out var _);
				Log.Write($"WipeCharacterMoneyAsync uuid={uuid} reason={reason}: {e}");
				ExceptionDispatchInfo.Capture((ex as Exception) ?? throw ex).Throw();
			}
			ExtPlayer playerByUUID = Main.GetPlayerByUUID(uuid);
			foreach (int item5 in bankIds)
			{
				NeptuneEvo.MoneySystem.Bank.SyncBalanceFromSqlHeld(item5, 0L, playerByUUID);
			}
			ExtPlayer extPlayer = null;
			using (PlayerSyncLocks.AcquireCharacterLock(uuid))
			{
				if (sessionId <= 0 || EconomyRamProjection.CaptureSession(uuid) == sessionId)
				{
					ExtPlayer playerByUUID2 = Main.GetPlayerByUUID(uuid);
					CharacterData characterData = (((object)playerByUUID2 != null) ? playerByUUID2.GetCharacterData() : null);
					if (characterData != null)
					{
						characterData.Money = cashAfter;
						extPlayer = playerByUUID2;
					}
					goto IL_0813;
				}
			}
			goto end_IL_01bf;
			IL_0813:
			if (extPlayer != null)
			{
				ExtPlayer syncPlayer = extPlayer;
				long syncMoney = cashAfter;
				Trigger.SetMainTask(() =>
				{
					if (Main.SafeEntityExists(syncPlayer))
					{
						ClientEvents.client_charStore_Money(syncPlayer, syncMoney);
					}
				}, "WipeCharacterMoneyAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\EconomyWipeBarrier.cs", 131);
			}
			end_IL_01bf:;
		}).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static void ClearWalletBlock(int uuid)
	{
		if (uuid > 0)
		{
			WalletBlocked.TryRemove(uuid, out var _);
		}
	}
}
