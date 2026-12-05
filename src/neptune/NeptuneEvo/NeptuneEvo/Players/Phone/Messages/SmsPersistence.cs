using System;
using System.Threading;
using System.Threading.Tasks;
using NeptuneEvo.Utils;
using Redage.SDK;

namespace NeptuneEvo.Players.Phone.Messages;

public static class SmsPersistence
{
	private static readonly nLog Log = new nLog("Phone.SmsPersistence");

	private static int pendingCount;

	public static int PendingCount => Volatile.Read(in pendingCount);

	public static bool Enqueue(PhoneMessageSnapshot message, SmsSenderReceipt? sender = null, SmsBattlePassIntent? battlePass = null)
	{
		PendingSms pending = new PendingSms
		{
			Message = message.CopyForPersistence(),
			Sender = sender,
			BattlePass = battlePass
		};
		if (battlePass != null)
		{
			battlePass.OperationId = Guid.NewGuid().ToString("N");
		}
		Interlocked.Increment(ref pendingCount);
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 2;
			try
			{
				int messageId;
				try
				{
					messageId = await new PhoneMessageStore(MySQL.GetMainConnectionString).PersistAsync(pending.Message, ct, pending.BattlePass).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch (Exception arg)
				{
					Log.Write($"SMS save failed from={pending.Message.FromUuid} to={pending.Message.ToUuid}: {arg}", nLog.Type.Error);
					if (sender != null)
					{
						await Trigger.RunOnMainThreadAsync(() =>
						{
							Repository.FailPersistedMessage(sender, pending.Message);
						}, "Enqueue", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Phone\\Messages\\SmsPersistence.cs", 54).ConfigureAwait(continueOnCapturedContext: false);
					}
					return;
				}
				try
				{
					await Trigger.RunOnMainThreadAsync(() =>
					{
						Repository.DeliverPersistedMessage(pending, messageId);
					}, "Enqueue", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Phone\\Messages\\SmsPersistence.cs", 59).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch (Exception arg2)
				{
					Log.Write($"SMS saved, delivery failed id={messageId}: {arg2}", nLog.Type.Error);
				}
			}
			finally
			{
				Interlocked.Decrement(ref pendingCount);
			}
		}, -1, default, 15000, TaskQueueWorkPolicy.MustRun, "Enqueue", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Phone\\Messages\\SmsPersistence.cs", 40) == TaskQueueAdmitResult.Accepted)
		{
			return true;
		}
		Interlocked.Decrement(ref pendingCount);
		Log.Write("SMS queue admission rejected", nLog.Type.Warn);
		if (sender != null)
		{
			if (Trigger.IsOnMainThread)
			{
				Repository.FailPersistedMessage(sender, pending.Message);
			}
			else
			{
				Trigger.SetMainTask(() =>
				{
					Repository.FailPersistedMessage(sender, pending.Message);
				}, "Enqueue", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Phone\\Messages\\SmsPersistence.cs", 77);
			}
		}
		return false;
	}

	public static async Task FlushAsync(CancellationToken cancellationToken = default(CancellationToken))
	{
		while (PendingCount > 0)
		{
			await Task.Delay(50, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
		}
	}
}
