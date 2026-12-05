using System;
using System.Linq;
using System.Threading.Tasks;
using Database;
using LinqToDB;
using NeptuneEvo.Core;
using NeptuneEvo.Identity;
using NeptuneEvo.Players;
using NeptuneEvo.Utils;
using Redage.SDK;

namespace NeptuneEvo.Accounts.Autorization;

public static class LocalAccountLink
{
	private static readonly nLog Log = new nLog("Accounts.LocalAccountLink");

	public static long TraceIdOrZero(global::Database.Accounts? row)
	{
		if (row == null || row.TraceId <= 0)
		{
			return 0L;
		}
		return row.TraceId;
	}

	public static async Task<global::Database.Accounts?> FindByTraceIdAsync(ServerBD db, long identityAccountId)
	{
		if (db == null || identityAccountId <= 0)
		{
			return null;
		}
		global::Database.Accounts accounts = await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(db.Accounts.Where((global::Database.Accounts a) => a.TraceId == identityAccountId)).ConfigureAwait(continueOnCapturedContext: false);
		if (accounts == null)
		{
			return null;
		}
		await DurableDisconnectSave.EnsureSavedBeforeAccountLoadAsync(accounts.Id, Admin.LifetimeToken).ConfigureAwait(continueOnCapturedContext: false);
		return await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(db.Accounts.Where((global::Database.Accounts a) => a.TraceId == identityAccountId)).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static async Task<global::Database.Accounts?> FindByIdAsync(ServerBD db, long accountId)
	{
		if (db == null || accountId <= 0)
		{
			return null;
		}
		global::Database.Accounts accounts = await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(db.Accounts.Where((global::Database.Accounts a) => a.Id == accountId)).ConfigureAwait(continueOnCapturedContext: false);
		if (accounts == null)
		{
			return null;
		}
		await DurableDisconnectSave.EnsureSavedBeforeAccountLoadAsync(accounts.Id, Admin.LifetimeToken).ConfigureAwait(continueOnCapturedContext: false);
		return await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(db.Accounts.Where((global::Database.Accounts a) => a.Id == accountId)).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static async Task<global::Database.Accounts?> EnsureAsync(ServerBD db, IdentityAccountSnapshot identity, string hwid, string ip, string socialClub, string socialClubName)
	{
		if (identity.AccountId <= 0)
		{
			return null;
		}
		long id = identity.AccountId;
		global::Database.Accounts row = await FindByTraceIdAsync(db, id).ConfigureAwait(continueOnCapturedContext: false);
		if (row != null)
		{
			if (row.TraceId != id)
			{
				await db.Accounts.Where((global::Database.Accounts a) => a.Id == row.Id).Set((global::Database.Accounts a) => a.TraceId, id).UpdateAsync()
					.ConfigureAwait(continueOnCapturedContext: false);
				row.TraceId = id;
			}
			return row;
		}
		DateTime now = DateTime.Now;
		try
		{
			object obj = await db.InsertWithIdentityAsync(new global::Database.Accounts
			{
				TraceId = id,
				Hwid = (hwid ?? ""),
				Ip = (ip ?? ""),
				Socialclub = null,
				SocialclubName = SocialClubField.ForScNameOrNull(socialClubName),
				TraceCoins = 0,
				RubleCoins = 0,
				Character1 = -1,
				Character2 = -1,
				Character3 = -2,
				Present = 0,
				Refpresent = 0,
				RefferalId = 0,
				CollectionGifts = AccountJsonCodec.SerializeIntList(null),
				LastSelectCharUUID = 0,
				ExitDate = now,
				StarterTcClaimed = false,
				DeviceLock = false
			}).ConfigureAwait(continueOnCapturedContext: false);
			if (obj != null)
			{
				long num = Convert.ToInt64(obj);
				Log.Write($"Ensure created localId={num} traceId={id} scDeferred=1");
				global::Database.Accounts accounts = await FindByIdAsync(db, num).ConfigureAwait(continueOnCapturedContext: false);
				if (accounts != null)
				{
					return accounts;
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("Ensure insert race: " + ex.Message, nLog.Type.Warn);
		}
		return await FindByTraceIdAsync(db, id).ConfigureAwait(continueOnCapturedContext: false);
	}
}
