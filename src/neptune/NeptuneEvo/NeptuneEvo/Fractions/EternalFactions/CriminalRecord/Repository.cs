using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Database;
using LinqToDB;
using NeptuneEvo.Core;
using NeptuneEvo.Debugs;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Fractions.Table.Logs;
using NeptuneEvo.Handles;
using Redage.SDK;

namespace NeptuneEvo.Fractions.EternalFactions.CriminalRecord;

public static class Repository
{
	private static readonly nLog Log = new nLog("Repository");

	private static readonly int[] GovFractionIds = new int[5] { 6, 7, 9, 14, 18 };

	public const int RecordDurationHours = 72;

	public static bool IsGovFraction(int fractionId)
	{
		return GovFractionIds.Contains(fractionId);
	}

	public static async Task<int> GetActiveCountAsync(int uuid)
	{
		if (uuid <= 0)
		{
			return 0;
		}
		DateTime now = DateTime.Now;
		int result;
		await using (ServerBD db = ServerDb.OpenMain())
		{
			result = await LinqToDBAsyncCompatibility.CountAsync(db.CRecord.Where((CRecords r) => r.Uuid == uuid && r.ExpiresAt > now));
		}
		return result;
	}

	public static async Task<bool> HasActiveAsync(int uuid)
	{
		return await GetActiveCountAsync(uuid) > 0;
	}

	public static bool HasActive(int uuid)
	{
		try
		{
			if (Trigger.IsOnMainThread)
			{
				return false;
			}
			return GetActiveCountAsync(uuid).GetAwaiter().GetResult() > 0;
		}
		catch
		{
			return false;
		}
	}

	public static async Task UpsertActiveAsync(int uuid, int officerUuid, string officerName, string reason)
	{
		if (uuid <= 0)
		{
			return;
		}
		DateTime now = DateTime.Now;
		DateTime expiresAt = now.AddHours(72.0);
		string safeReason = (string.IsNullOrWhiteSpace(reason) ? "не указана" : reason);
		string safeOfficerName = officerName ?? string.Empty;
		if (safeOfficerName.Length > 64)
		{
			safeOfficerName = safeOfficerName.Substring(0, 64);
		}
		if (safeReason.Length > 256)
		{
			safeReason = safeReason.Substring(0, 256);
		}
		await using ServerBD db = ServerDb.OpenMain();
		CRecords existing = await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(from r in db.CRecord
			where r.Uuid == uuid && r.ExpiresAt > now
			orderby r.ExpiresAt descending
			select r);
		if (existing != null)
		{
			await db.CRecord.Where((CRecords r) => r.Id == existing.Id).Set((CRecords r) => r.OfficerUuid, officerUuid).Set((CRecords r) => r.OfficerName, safeOfficerName)
				.Set((CRecords r) => r.Reason, safeReason)
				.Set((CRecords r) => r.CreatedAt, now)
				.Set((CRecords r) => r.ExpiresAt, expiresAt)
				.UpdateAsync();
		}
		else
		{
			await db.InsertAsync(new CRecords
			{
				Uuid = uuid,
				OfficerUuid = officerUuid,
				OfficerName = safeOfficerName,
				Reason = safeReason,
				CreatedAt = now,
				ExpiresAt = expiresAt
			});
		}
	}

	public static async Task CleanupExpiredAsync()
	{
		DateTime now = DateTime.Now;
		await using ServerBD db = ServerDb.OpenMain();
		await db.CRecord.Where((CRecords r) => r.ExpiresAt <= now).DeleteAsync();
	}

	public static async Task<int> ClearByUuidAsync(int uuid)
	{
		if (uuid <= 0)
		{
			return 0;
		}
		int result;
		await using (ServerBD db = ServerDb.OpenMain())
		{
			result = await db.CRecord.Where((CRecords r) => r.Uuid == uuid).DeleteAsync();
		}
		return result;
	}

	public static int ClearByUuid(int uuid)
	{
		try
		{
			if (Trigger.IsOnMainThread)
			{
				Log.Write($"ClearByUuid refused on Main uuid={uuid}");
				return 0;
			}
			return ClearByUuidAsync(uuid).GetAwaiter().GetResult();
		}
		catch
		{
			return 0;
		}
	}

	public static void RunCleanup()
	{
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			try
			{
				await CleanupExpiredAsync();
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "RunCleanup", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\EternalFactions\\CriminalRecord\\Repository.cs", 149) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("Repository admit rejected");
		}
	}

	public static bool TryKickFromGovFraction(ExtPlayer target, ExtPlayer officer, string reason)
	{
		if (target == null)
		{
			return false;
		}
		int uUID = target.GetUUID();
		FractionMemberData fractionMemberData = Manager.GetFractionMemberData(uUID) ?? target.GetFractionMemberData();
		int num = fractionMemberData?.Id ?? Main.GetSharedData(target, "fraction", 0);
		if (num <= 0 || !IsGovFraction(num))
		{
			return false;
		}
		string text = target.GetName()?.Replace('_', ' ') ?? fractionMemberData?.Name ?? uUID.ToString();
		string text2 = (Manager.FractionNames.TryGetValue(num, out string value) ? value : "гос. структуры");
		if (!NeptuneEvo.Fractions.Player.Repository.RemoveFractionMemberData(num, uUID, isBdDell: true, target))
		{
			return false;
		}
		target.ClearAccessories();
		Customization.ApplyCharacter(target);
		Notify.Send(target, NotifyType.Error, NotifyPosition.BottomCenter, "Вы уволены из гос. структуры из-за судимости", 6000);
		if (officer != null)
		{
			Notify.Send(officer, NotifyType.Info, NotifyPosition.BottomCenter, "Игрок " + text + " уволен из " + text2 + " из-за судимости", 5000);
			NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(officer, FractionLogsType.UnInvite, $"Судимость: уволен {text} ({uUID}) из {text2}. Причина: {reason}");
		}
		return true;
	}
}
