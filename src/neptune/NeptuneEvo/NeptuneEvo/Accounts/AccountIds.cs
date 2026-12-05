using System;
using System.Linq;
using System.Threading.Tasks;
using Database;
using LinqToDB;
using NeptuneEvo.Identity;
using Redage.SDK;

namespace NeptuneEvo.Accounts;

public static class AccountIds
{
	private static readonly nLog Log = new nLog("Accounts.AccountIds");

	public static async Task<long> ResolveByIdentityAsync(long identityId)
	{
		if (identityId <= 0)
		{
			return 0L;
		}
		try
		{
			long result;
			await using (ServerBD db = ServerDb.OpenMain())
			{
				result = await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(from a in db.Accounts
					where a.TraceId == identityId
					select a.Id).ConfigureAwait(continueOnCapturedContext: false);
			}
			return result;
		}
		catch (Exception ex)
		{
			Log.Write("ResolveByIdentityAsync: " + ex.Message, nLog.Type.Warn);
			return 0L;
		}
	}

	public static async Task<long> ResolveByLoginAsync(string? login)
	{
		if (string.IsNullOrWhiteSpace(login))
		{
			return 0L;
		}
		long num = await IdentityClient.ResolveAccountIdAsync(login).ConfigureAwait(continueOnCapturedContext: false);
		if (num <= 0)
		{
			return 0L;
		}
		return await ResolveByIdentityAsync(num).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static async Task<long> ResolveByUuidAsync(int uuid)
	{
		if (uuid <= 0)
		{
			return 0L;
		}
		try
		{
			long result;
			await using (ServerBD db = ServerDb.OpenMain())
			{
				result = await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(from a in db.Accounts
					where a.Character1 == uuid || a.Character2 == uuid || a.Character3 == uuid
					select a.Id).ConfigureAwait(continueOnCapturedContext: false);
			}
			return result;
		}
		catch (Exception ex)
		{
			Log.Write("ResolveByUuidAsync: " + ex.Message, nLog.Type.Warn);
			return 0L;
		}
	}

	public static async Task<string?> ResolveLoginAsync(long accountId)
	{
		if (accountId <= 0)
		{
			return null;
		}
		try
		{
			string result;
			await using (ServerBD db = ServerDb.OpenMain())
			{
				long num = await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(from a in db.Accounts
					where a.Id == accountId
					select a.TraceId).ConfigureAwait(continueOnCapturedContext: false);
				result = ((num > 0) ? (await IdentityClient.ResolveLoginAsync(num).ConfigureAwait(continueOnCapturedContext: false)) : null);
			}
			return result;
		}
		catch (Exception ex)
		{
			Log.Write("ResolveLoginAsync: " + ex.Message, nLog.Type.Warn);
			return null;
		}
	}

	public static async Task<long> ResolveIdentityByAccountAsync(long accountId)
	{
		if (accountId <= 0)
		{
			return 0L;
		}
		try
		{
			long result;
			await using (ServerBD db = ServerDb.OpenMain())
			{
				result = await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(from a in db.Accounts
					where a.Id == accountId
					select a.TraceId).ConfigureAwait(continueOnCapturedContext: false);
			}
			return result;
		}
		catch (Exception ex)
		{
			Log.Write("ResolveIdentityByAccountAsync: " + ex.Message, nLog.Type.Warn);
			return 0L;
		}
	}
}
