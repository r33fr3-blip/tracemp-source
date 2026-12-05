using System;
using System.Threading;
using System.Threading.Tasks;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using Redage.SDK;

namespace NeptuneEvo.Core;

public static class EconomyRewardTicks
{
	private static readonly nLog Log = new nLog("Core.EconomyRewardTicks");

	private static int _sessionSeq;

	public const string ReceiptReserved = "reserved";

	public const string ReceiptApplied = "completed";

	public const string ReceiptCancelled = "cancelled";

	public static int NextSessionId()
	{
		return Interlocked.Increment(ref _sessionSeq);
	}

	public static void BeginWorkSession(WorkData work)
	{
		if (work != null)
		{
			work.EconomySession = NextSessionId();
			work.EconomyTick = 0;
		}
	}

	public static string JobTickKey(string jobName, int uuid, int session, int tick)
	{
		return RuntimeOperationKeys.Qualify($"job:{jobName}:{uuid}:s{session}:tick{tick}");
	}

	public static string BuildReceiptKey(string domain, string actionType, int actorUuid, int targetUuid, string businessId)
	{
		if (string.IsNullOrWhiteSpace(domain))
		{
			throw new ArgumentException("domain required", "domain");
		}
		if (string.IsNullOrWhiteSpace(actionType))
		{
			throw new ArgumentException("actionType required", "actionType");
		}
		if (string.IsNullOrWhiteSpace(businessId))
		{
			throw new ArgumentException("businessId required", "businessId");
		}
		return $"{domain}:{actionType}:{actorUuid}:{targetUuid}:{businessId}";
	}

	public static void CreditJobCash(ExtPlayer player, string jobName, long amount, string reason)
	{
		if (player == null || amount <= 0 || string.IsNullOrWhiteSpace(jobName))
		{
			return;
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return;
		}
		SessionData sessionData = player.GetSessionData();
		if (sessionData?.WorkData == null)
		{
			return;
		}
		WorkData workData = sessionData.WorkData;
		if (workData.EconomySession <= 0)
		{
			BeginWorkSession(workData);
		}
		int tick = ++workData.EconomyTick;
		int economySession = workData.EconomySession;
		int uuid = characterData.UUID;
		string tickKey = JobTickKey(jobName, uuid, economySession, tick);
		EconomyGrants.ScheduleCharacterCredit("job-reward:" + tickKey, async (CancellationToken ct) =>
		{
			try
			{
				bool flag = await TryGrantCharacterAsync(tickKey, "job", uuid, amount, reason, tickKey).ConfigureAwait(continueOnCapturedContext: false);
				if (!flag)
				{
					Log.Write("CreditJobCash rejected key=" + tickKey, nLog.Type.Warn);
				}
				return flag;
			}
			catch (Exception arg)
			{
				Log.Write($"CreditJobCash: {arg}");
				return false;
			}
		});
	}

	public static async Task<bool> TryGrantCharacterAsync(string tickKey, string domain, int characterUuid, long amount, string reason, string? operationKey = null, string? payloadJson = null)
	{
		if (string.IsNullOrWhiteSpace(tickKey))
		{
			throw new ArgumentException("tickKey required", "tickKey");
		}
		if (string.IsNullOrWhiteSpace(domain))
		{
			throw new ArgumentException("domain required", "domain");
		}
		if (characterUuid <= 0 || amount <= 0)
		{
			return false;
		}
		return await EconomyLedger.EnqueueAndDrainAsync(string.IsNullOrWhiteSpace(operationKey) ? tickKey : operationKey, "character", characterUuid, amount, reason ?? domain).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static Task ClaimAsync(string receiptKey)
	{
		return EconomyOps.MarkStatusByKeyAsync(receiptKey, "reserved", "completed");
	}

	public static Task CancelAsync(string receiptKey)
	{
		return EconomyOps.MarkStatusByKeyAsync(receiptKey, "reserved", "cancelled", "receipt_cancelled");
	}
}
