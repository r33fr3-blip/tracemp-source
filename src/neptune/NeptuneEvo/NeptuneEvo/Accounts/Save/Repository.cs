using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Database;
using LinqToDB;
using MySqlConnector;
using NeptuneEvo.Accounts.Models;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Core;
using NeptuneEvo.Handles;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Players.Session;
using NeptuneEvo.Utils;
using Redage.SDK;

namespace NeptuneEvo.Accounts.Save;

public class Repository
{
	private static readonly nLog Log = new nLog("Accounts.Save.Repository");

	public static AccountSaveSnapshot? Capture(ExtPlayer player)
	{
		AccountData accountData = player.GetAccountData();
		if (accountData == null)
		{
			return null;
		}
		List<int> list = accountData.Chars ?? new List<int>();
		return new AccountSaveSnapshot
		{
			AccountId = accountData.AccountId,
			TraceCoins = Math.Max(0, accountData.TraceCoins),
			Ip = accountData.IP,
			Promocodes = AccountJsonCodec.SerializeStringList(accountData.PromoCodes),
			Bonuscodes = AccountJsonCodec.SerializeStringList(accountData.BonusCodes),
			Character1 = ((list.Count > 0) ? list[0] : 0),
			Character2 = ((list.Count > 1) ? list[1] : 0),
			Character3 = ((list.Count > 2) ? list[2] : 0),
			Present = Convert.ToSByte(accountData.PresentGet),
			Refpresent = Convert.ToSByte(accountData.RefPresentGet),
			CollectionGifts = AccountJsonCodec.SerializeIntList(accountData.CollectionGifts),
			LastSelectCharUuid = accountData.LastSelectCharUUID,
			StarterTcClaimed = accountData.StarterTcClaimed,
			ExitDate = DateTime.Now,
			Session = NeptuneEvo.Players.Session.Repository.CaptureSaveSnapshot(player, accountData.AccountId)
		};
	}

	public static async Task SaveSql(ServerBD db, ExtPlayer player)
	{
		try
		{
			AccountData accountData = player.GetAccountData() ?? throw new InvalidOperationException("Account save source is missing");
			long accountId = accountData.AccountId;
			CharacterData characterData = player.CharacterData;
			int uuid = characterData?.UUID ?? 0;
			SessionData sessionData = player.SessionData;
			int sessionGeneration = sessionData?.SessionGeneration ?? 0;
			using CancellationTokenSource budget = SqlExecutionScope.CreateBudget();
			using (SqlExecutionScope.Enter(budget.Token))
			{
				await SaveSql(db, await Trigger.RunOnMainThreadAsync(() =>
				{
					if (player.AccountData != accountData || accountData.AccountId != accountId || player.CharacterData != characterData || (characterData?.UUID ?? 0) != uuid || player.SessionData != sessionData || (sessionData?.SessionGeneration ?? 0) != sessionGeneration)
					{
						throw new InvalidOperationException("Account save source changed");
					}
					return Capture(player) ?? throw new InvalidOperationException("Account save source is missing");
				}, budget.Token, "SaveSql", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Accounts\\Save\\Repository.cs", 59).ConfigureAwait(continueOnCapturedContext: false)).ConfigureAwait(continueOnCapturedContext: false);
			}
		}
		catch (Exception ex)
		{
			Log.Write("SaveSql Exception: " + ex.ToString());
			throw;
		}
	}

	public static Task<bool> SaveCharacterSlots(ServerBD db, ExtPlayer player)
	{
		return SaveCharacterSlots(db, player.GetAccountData());
	}

	public static async Task<bool> SaveCharacterSlots(ServerBD db, AccountData? accountData)
	{
		try
		{
			if (accountData?.Chars == null || accountData.Chars.Count < 3)
			{
				return false;
			}
			long accountId = accountData.AccountId;
			int[] slots = accountData.Chars.ToArray();
			return await SaveCharacterSlotsSql(db, accountId, slots).ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (Exception arg)
		{
			Log.Write(string.Format("SaveCharacterSlots Exception login={0} chars=[{1}]: {2}", accountData?.Login, string.Join(",", accountData?.Chars ?? new List<int>()), arg));
			return false;
		}
	}

	public static async Task<bool> ClaimStarterTraceCoinsInTxAsync(MySqlConnection connection, MySqlTransaction transaction, long accountId, int amount, CancellationToken cancellationToken = default(CancellationToken))
	{
		if (accountId <= 0 || accountId > int.MaxValue)
		{
			throw new ArgumentOutOfRangeException("accountId");
		}
		if (amount <= 0)
		{
			throw new ArgumentOutOfRangeException("amount");
		}
		using CancellationTokenSource budget = SqlExecutionScope.CreateBudget(cancellationToken);
		using (SqlExecutionScope.Enter(budget.Token))
		{
			bool result;
			await using (MySqlCommand claim = new MySqlCommand("SELECT `starter_tc_claimed` FROM `accounts` WHERE `id`=@id FOR UPDATE", connection, transaction))
			{
				claim.Parameters.AddWithValue("@id", accountId);
				object obj = await claim.ExecuteScalarAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
				if (obj == null || obj == DBNull.Value)
				{
					result = false;
					goto IL_0231;
				}
				if (Convert.ToBoolean(obj))
				{
					result = true;
					goto IL_0231;
				}
			}
			string operationKey = $"quest:zdobich:starter_tc:{accountId}";
			if (!(await EconomyTraceCoins.TryApplyByAccountIdInTxAsync(connection, transaction, operationKey, "quest", "zdobich_starter_tc", (int)accountId, amount).ConfigureAwait(continueOnCapturedContext: false)))
			{
				throw new InvalidOperationException("Starter TraceCoins reward was not applied");
			}
			await using (MySqlCommand update = new MySqlCommand("UPDATE `accounts` SET `starter_tc_claimed`=1 WHERE `id`=@id", connection, transaction))
			{
				update.Parameters.AddWithValue("@id", accountId);
				if (await update.ExecuteNonQueryAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false) != 1)
				{
					throw new InvalidOperationException("Starter TraceCoins claim was not saved");
				}
				result = true;
			}
			return result;
			IL_0231:
			return result;
		}
	}

	public static async Task<bool> SaveCharacterSlotsSql(ServerBD db, long accountId, int[] slots)
	{
		using CancellationTokenSource budget = SqlExecutionScope.CreateBudget();
		using (SqlExecutionScope.Enter(budget.Token))
		{
			if (db.Transaction == null)
			{
				bool saved = false;
				await SqlSaveTransaction.RunAsync(db, async (CancellationToken token) =>
				{
					saved = await SaveCharacterSlotsSql(db, accountId, slots).ConfigureAwait(continueOnCapturedContext: false);
				}, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
				return saved;
			}
			int[] array = await DonateSlotSaveFence.PreserveAsync(db, accountId, slots, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
			return await LinqToDBAsyncCompatibility.UpdateScopedAsync(db.Accounts.Where((global::Database.Accounts v) => v.Id == accountId).Set((global::Database.Accounts v) => v.Character1, array[0]).Set((global::Database.Accounts v) => v.Character2, array[1])
				.Set((global::Database.Accounts v) => v.Character3, array[2])).ConfigureAwait(continueOnCapturedContext: false) > 0;
		}
	}

	public static async Task SaveSql(ServerBD db, AccountSaveSnapshot snapshot)
	{
		using CancellationTokenSource budget = SqlExecutionScope.CreateBudget();
		using (SqlExecutionScope.Enter(budget.Token))
		{
			if (db.Transaction == null)
			{
				await SqlSaveTransaction.RunAsync(db, (CancellationToken token) => SaveSql(db, snapshot), budget.Token).ConfigureAwait(continueOnCapturedContext: false);
				return;
			}
			try
			{
				int[] slots = await DonateSlotSaveFence.PreserveAsync(db, snapshot.AccountId, new int[3] { snapshot.Character1, snapshot.Character2, snapshot.Character3 }, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
				if (snapshot.Session != null)
				{
					await NeptuneEvo.Players.Session.Repository.SaveSession(db, snapshot.Session);
				}
				await LinqToDBAsyncCompatibility.UpdateScopedAsync(db.Accounts.Where((global::Database.Accounts v) => v.Id == snapshot.AccountId).Set((global::Database.Accounts v) => v.Ip, snapshot.Ip).Set((global::Database.Accounts v) => v.Promocodes, snapshot.Promocodes)
					.Set((global::Database.Accounts v) => v.Bonuscodes, snapshot.Bonuscodes)
					.Set((global::Database.Accounts v) => v.Character1, slots[0])
					.Set((global::Database.Accounts v) => v.Character2, slots[1])
					.Set((global::Database.Accounts v) => v.Character3, slots[2])
					.Set((global::Database.Accounts v) => v.Present, snapshot.Present)
					.Set((global::Database.Accounts v) => v.Refpresent, snapshot.Refpresent)
					.Set((global::Database.Accounts v) => v.CollectionGifts, snapshot.CollectionGifts)
					.Set((global::Database.Accounts v) => v.LastSelectCharUUID, snapshot.LastSelectCharUuid)
					.Set((global::Database.Accounts v) => v.StarterTcClaimed, (global::Database.Accounts v) => v.StarterTcClaimed || snapshot.StarterTcClaimed)
					.Set((global::Database.Accounts v) => v.ExitDate, snapshot.ExitDate));
			}
			catch (Exception ex)
			{
				Log.Write("SaveSql Exception: " + ex.ToString());
				throw;
			}
		}
	}
}
