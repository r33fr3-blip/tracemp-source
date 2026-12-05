using System.Threading.Tasks;
using MySqlConnector;
using NeptuneEvo.Accounts;
using NeptuneEvo.Handles;

namespace NeptuneEvo.Core;

public static class EconomyTraceCoins
{
	public static async Task<bool> TryApplyByAccountIdAsync(string operationKey, string domain, string operationType, int accountId, int delta, ExtPlayer? onlinePlayer = null, string? payloadJson = null)
	{
		if (delta == 0)
		{
			return true;
		}
		if (accountId <= 0 || string.IsNullOrWhiteSpace(operationKey))
		{
			return false;
		}
		if (!(await AccountCurrencyEngine.TryApplyAsync(operationKey, domain, operationType, accountId, AccountCurrency.TraceCoins, delta, payloadJson).ConfigureAwait(continueOnCapturedContext: false)))
		{
			return false;
		}
		if (onlinePlayer != null)
		{
			AccountCurrencyEngine.SyncOnlineFromDb(onlinePlayer, AccountCurrency.TraceCoins);
		}
		return true;
	}

	public static async Task<bool> TryApplyByLoginAsync(string operationKey, string domain, string operationType, string login, int delta, ExtPlayer? onlinePlayer = null, string? payloadJson = null)
	{
		if (delta == 0)
		{
			return true;
		}
		if (string.IsNullOrEmpty(login) || string.IsNullOrWhiteSpace(operationKey))
		{
			return false;
		}
		int? num = await ResolveAccountIdByLoginAsync(login).ConfigureAwait(continueOnCapturedContext: false);
		if (!num.HasValue || num.Value <= 0)
		{
			return false;
		}
		return await TryApplyByAccountIdAsync(operationKey, domain, operationType, num.Value, delta, onlinePlayer, payloadJson).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static async Task<bool> TryApplyByAccountIdInTxAsync(MySqlConnection connection, MySqlTransaction tx, string operationKey, string domain, string operationType, int accountId, int delta)
	{
		return await AccountCurrencyEngine.TryApplyInTxAsync(connection, tx, operationKey, domain, operationType, accountId, AccountCurrency.TraceCoins, delta).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static async Task<int?> ResolveAccountIdByLoginAsync(string login)
	{
		if (string.IsNullOrEmpty(login))
		{
			return null;
		}
		long num = await AccountIds.ResolveByLoginAsync(login).ConfigureAwait(continueOnCapturedContext: false);
		if (num <= 0 || num > int.MaxValue)
		{
			return null;
		}
		return (int)num;
	}

	public static async Task<int?> ResolveAccountIdByUuidAsync(int uuid)
	{
		if (uuid <= 0)
		{
			return null;
		}
		long num = await AccountIds.ResolveByUuidAsync(uuid).ConfigureAwait(continueOnCapturedContext: false);
		if (num <= 0 || num > int.MaxValue)
		{
			return null;
		}
		return (int)num;
	}
}
