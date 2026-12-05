using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Database;
using LinqToDB;
using NeptuneEvo.Core;
using NeptuneEvo.Handles;
using NeptuneEvo.Identity;
using NeptuneEvo.Players;
using NeptuneEvo.Utils;
using Redage.SDK;

namespace NeptuneEvo.Accounts.Autorization;

public static class AuthHealthReports
{
	private static readonly nLog Log = new nLog("Accounts.Autorization.AuthHealthReports");

	public static async Task RunEmailHealthReportAsync(ExtPlayer player)
	{
		_ = 3;
		try
		{
			await IdentityClient.EnsureHealthyCachedAsync();
			if (!IdentityClient.IsAvailable)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Identity недоступен.", 4000);
				return;
			}
			await using ServerBD db = ServerDb.OpenMain();
			List<long> rows = await LinqToDBAsyncCompatibility.ToListAsync(from a in db.Accounts
				where a.TraceId > 0
				select a.TraceId);
			int empty = 0;
			int invalid = 0;
			int ok = 0;
			Dictionary<string, int> domainCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
			for (int i = 0; i < rows.Count; i += 100)
			{
				foreach (IdentityAccountSnapshot item in await IdentityClient.LookupAccountsBatchAsync(rows.Skip(i).Take(100).ToList()))
				{
					if (EmailHealth.IsPolicyCompliant(item.Email))
					{
						ok++;
						continue;
					}
					if (string.IsNullOrWhiteSpace(item.Email))
					{
						empty++;
					}
					else
					{
						invalid++;
					}
					string key = EmailHealth.ExtractDomain(item.Email) ?? "(none)";
					domainCounts[key] = ((!domainCounts.TryGetValue(key, out var value)) ? 1 : (value + 1));
				}
			}
			IEnumerable<string> enumerable = from kv in domainCounts.OrderByDescending((KeyValuePair<string, int> kv) => kv.Value).Take(8)
				select $"{kv.Key}={kv.Value}";
			string text = (enumerable.Any() ? string.Join(", ", enumerable) : "-");
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, $"Email health: ok={ok} invalid={invalid} empty={empty} total={rows.Count}", 10000);
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Top bad domains: " + text, 10000);
		}
		catch (Exception arg)
		{
			Log.Write($"RunEmailHealthReportAsync Exception: {arg}");
		}
	}

	public static async Task RunDeviceHealthReportAsync(ExtPlayer player)
	{
		_ = 6;
		try
		{
			await using ServerBD db = ServerDb.OpenMain();
			int totalAccounts = await LinqToDBAsyncCompatibility.CountAsync(db.Accounts);
			int withDevices = await LinqToDBAsyncCompatibility.CountAsync(db.AccountDevices.Select((AccountDevices d) => d.AccountId).Distinct());
			int withoutDevices = totalAccounts - withDevices;
			int historyWithUid = await LinqToDBAsyncCompatibility.CountAsync((from h in db.AccountLoginHistory
				where h.DeviceUid != null && h.DeviceUid != ""
				select h.AccountId).Distinct());
			int historyWithFp = await LinqToDBAsyncCompatibility.CountAsync((from h in db.AccountLoginHistory
				where h.FpHash != null && h.FpHash != ""
				select h.AccountId).Distinct());
			List<string> source = await LinqToDBAsyncCompatibility.ToListAsync(db.AccountDevices.Select((AccountDevices d) => d.DeviceUid));
			int legacy = Enumerable.Count(source, (string uid) => !string.IsNullOrEmpty(uid) && DeviceIdentity.IsLegacyUid(uid));
			int signed = Enumerable.Count(source, (string uid) => !string.IsNullOrEmpty(uid) && DeviceIdentity.IsSignedUid(uid));
			int num = await LinqToDBAsyncCompatibility.CountAsync(db.Accounts.Where((global::Database.Accounts a) => a.DeviceLock));
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, $"Device health: accounts={totalAccounts} withDevices={withDevices} without={withoutDevices} locked={num}", 10000);
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, $"History: uid={historyWithUid} fp={historyWithFp} | devices legacy={legacy} signed={signed}", 10000);
		}
		catch (Exception arg)
		{
			Log.Write($"RunDeviceHealthReportAsync Exception: {arg}");
		}
	}

	public static async Task RunAuthTraceAsync(ExtPlayer player, string login)
	{
		_ = 5;
		try
		{
			login = (login ?? "").Trim().ToLower();
			if (string.IsNullOrEmpty(login))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Использование: /authtrace login", 4000);
				return;
			}
			await IdentityClient.EnsureHealthyCachedAsync();
			IdentityAccountSnapshot snap = await IdentityClient.LookupAccountAsync(login, forceFresh: true);
			if (snap == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Аккаунт не найден.", 4000);
				return;
			}
			await using ServerBD db = ServerDb.OpenMain();
			global::Database.Accounts account = await LocalAccountLink.FindByTraceIdAsync(db, snap.AccountId);
			if (account == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Локальный аккаунт не найден.", 4000);
				return;
			}
			bool emailOk = EmailHealth.IsPolicyCompliant(snap.Email);
			string emailIssue;
			if (emailOk)
			{
				emailIssue = "ok";
			}
			else
			{
				emailIssue = ((player.IsAccountData() && string.Equals(player.GetAccountData()?.Login, snap.Login, StringComparison.OrdinalIgnoreCase) && (player.GetSessionData()?.EmailFixDeferredThisLogin ?? false)) ? "deferred_this_login" : "pending");
			}
			bool scBound = !string.IsNullOrEmpty(account.Socialclub) && SocialClubBind.IsNumericId(account.Socialclub);
			int deviceCount = await LinqToDBAsyncCompatibility.CountAsync(db.AccountDevices, (AccountDevices d) => d.AccountId == account.Id);
			int num = await LinqToDBAsyncCompatibility.CountAsync(db.AccountDevices, (AccountDevices d) => d.AccountId == account.Id && d.Trusted && !d.Pending);
			string text = (account.DeviceLock ? ("LOCKED (" + (account.DeviceLockReason ?? "-") + ")") : "unlocked");
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, string.Format("{0}: email={1} sc={2} totp={3}", login, emailOk ? "ok" : emailIssue, scBound ? account.Socialclub : "unbound", snap.TotpEnabled), 10000);
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, $"devices={deviceCount} trusted={num} {text} traceId={snap.AccountId}", 10000);
		}
		catch (Exception arg)
		{
			Log.Write($"RunAuthTraceAsync Exception: {arg}");
		}
	}
}
