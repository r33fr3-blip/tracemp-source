using System;
using System.Threading;
using System.Threading.Tasks;
using NeptuneEvo.Character.Save;
using Redage.SDK;

namespace NeptuneEvo.Core;

public static class EconomyGrants
{
	private static readonly nLog Log = new nLog("Core.EconomyGrants");

	public static Task<bool> CreditCharacterAsync(string operationKey, string domain, string operationType, int characterUuid, long amount, string reason, string? payloadJson = null, bool requireFunds = false, EconomyOutboxAction? onApplied = null)
	{
		if (string.IsNullOrWhiteSpace(operationKey))
		{
			throw new ArgumentException("operationKey required", "operationKey");
		}
		if (string.IsNullOrWhiteSpace(domain))
		{
			throw new ArgumentException("domain required", "domain");
		}
		if (string.IsNullOrWhiteSpace(operationType))
		{
			throw new ArgumentException("operationType required", "operationType");
		}
		return Repository.CreditTargetAsync(operationKey, domain, operationType, "character", characterUuid, amount, reason, payloadJson, requireFunds, onApplied);
	}

	public static void EnqueueCharacterCredit(string operationKey, string domain, string operationType, int characterUuid, long amount, string reason, string? payloadJson = null)
	{
		if (characterUuid <= 0 || amount <= 0)
		{
			return;
		}
		ScheduleCharacterCredit("economy-grant:" + operationKey, async (CancellationToken ct) =>
		{
			try
			{
				bool flag = await CreditCharacterAsync(operationKey, domain, operationType, characterUuid, amount, reason, payloadJson).ConfigureAwait(continueOnCapturedContext: false);
				if (!flag)
				{
					Log.Write("EnqueueCharacterCredit rejected key=" + operationKey, nLog.Type.Warn);
				}
				return flag;
			}
			catch (Exception arg)
			{
				Log.Write($"EnqueueCharacterCredit key={operationKey}: {arg}");
				return false;
			}
		});
	}

	internal static void ScheduleCharacterCredit(string key, Func<CancellationToken, Task<bool>> work, DurableWorkOptions options = default(DurableWorkOptions))
	{
		if (!string.IsNullOrWhiteSpace(key) && work != null && Trigger.SetDurabilityTask(RunOnce, key, -1, default, 0, TaskQueueWorkPolicy.MustRun, "ScheduleCharacterCredit", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\EconomyGrants.cs", 94) != TaskQueueAdmitResult.Accepted && Trigger.SetDefaultTask(RunOnce, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "ScheduleCharacterCredit", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\EconomyGrants.cs", 98) != TaskQueueAdmitResult.Accepted)
		{
			DurableWorkRegistry.Enqueue(key, work, options);
		}
		async Task RunOnce(CancellationToken ct)
		{
			bool ok = false;
			try
			{
				ok = await work(ct).ConfigureAwait(continueOnCapturedContext: false);
			}
			catch (Exception arg)
			{
				Log.Write($"ScheduleCharacterCredit key={key}: {arg}");
			}
			if (!ok)
			{
				DurableWorkRegistry.Enqueue(key, work, options);
			}
		}
	}

	public static Task<bool> CreditBankAsync(string operationKey, string domain, string operationType, int bankId, long amount, string reason, string? payloadJson = null, bool requireFunds = false)
	{
		if (string.IsNullOrWhiteSpace(operationKey))
		{
			throw new ArgumentException("operationKey required", "operationKey");
		}
		if (string.IsNullOrWhiteSpace(domain))
		{
			throw new ArgumentException("domain required", "domain");
		}
		if (string.IsNullOrWhiteSpace(operationType))
		{
			throw new ArgumentException("operationType required", "operationType");
		}
		return Repository.CreditTargetAsync(operationKey, domain, operationType, "bank", bankId, amount, reason, payloadJson, requireFunds);
	}
}
