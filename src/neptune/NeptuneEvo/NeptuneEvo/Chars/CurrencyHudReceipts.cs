using System.Threading;
using System.Threading.Tasks;
using GTANetworkAPI;
using NeptuneEvo.Accounts;
using NeptuneEvo.Accounts.Models;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using Redage.SDK;

namespace NeptuneEvo.Chars;

public sealed class CurrencyHudReceipts : Script
{
	[CustomEvent("server.currencyHudAck")]
	public void Acknowledge(ExtPlayer player, string token)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData != null && sessionData.IsConnect)
		{
			ClientPublicationReceipt.Acknowledge(token, player.Value, sessionData.SessionGeneration);
		}
	}

	public static async Task<bool> PublishAsync(ExtPlayer player, bool rubles, CancellationToken ct, long? expectedGeneration = null, AccountData? expectedAccount = null, SessionData? expectedSession = null)
	{
		ClientPublicationReceipt receipt = null;
		AccountData sourceAccount = expectedAccount ?? player.GetAccountData();
		SessionData sourceSession = expectedSession ?? player.GetSessionData();
		long sourceAccountId = sourceAccount?.AccountId ?? 0;
		long sourceGeneration = expectedGeneration ?? sourceSession?.SessionGeneration ?? 0;
		try
		{
			if (!(await Trigger.RunOnMainThreadAsync(() =>
			{
				SessionData sessionData = player.GetSessionData();
				AccountData accountData = player.GetAccountData();
				if (sessionData == null || !sessionData.IsConnect || accountData == null || sessionData != sourceSession || accountData != sourceAccount || accountData.AccountId != sourceAccountId || sessionData.SessionGeneration != sourceGeneration)
				{
					return false;
				}
				receipt = ClientPublicationReceipt.TryCreate(player.Value, sessionData.SessionGeneration);
				if (receipt == null)
				{
					return false;
				}
				ClientEvents.client_accountStore_currencyReceipt(player, rubles ? 1 : 0, rubles ? accountData.RubleCoins : accountData.TraceCoins, receipt.Token);
				return true;
			}, ct, "PublishAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\CurrencyHudReceipts.cs", 31).ConfigureAwait(continueOnCapturedContext: false)) || receipt == null)
			{
				return false;
			}
			Task task = Task.Delay(3000, ct);
			if (await Task.WhenAny(new Task[2] { receipt.Completion, task }).ConfigureAwait(continueOnCapturedContext: false) != receipt.Completion)
			{
				ct.ThrowIfCancellationRequested();
				return false;
			}
			return await receipt.Completion.ConfigureAwait(continueOnCapturedContext: false);
		}
		finally
		{
			receipt?.Dispose();
		}
	}
}
