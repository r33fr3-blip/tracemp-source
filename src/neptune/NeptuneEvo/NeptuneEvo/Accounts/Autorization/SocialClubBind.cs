using System;
using System.Linq;
using System.Threading.Tasks;
using Database;
using LinqToDB;
using NeptuneEvo.Core;
using NeptuneEvo.Handles;
using NeptuneEvo.Utils;
using Redage.SDK;

namespace NeptuneEvo.Accounts.Autorization;

public static class SocialClubBind
{
	private static readonly nLog Log = new nLog("Accounts.Autorization.SocialClubBind");

	public static bool IsNumericId(string value)
	{
		if (string.IsNullOrEmpty(value))
		{
			return false;
		}
		for (int i = 0; i < value.Length; i++)
		{
			if (value[i] < '0' || value[i] > '9')
			{
				return false;
			}
		}
		return value.Length >= 5;
	}

	public static bool IsLiveIdValid(string? realSocialClubId)
	{
		if (string.IsNullOrEmpty(realSocialClubId))
		{
			return false;
		}
		if (string.Equals(realSocialClubId, "NONE", StringComparison.OrdinalIgnoreCase))
		{
			return false;
		}
		return IsNumericId(realSocialClubId);
	}

	public static (bool ok, bool needsUpgrade) Matches(string storedSocialclub, string realSocialClubId, string? liveName, string? storedName = null)
	{
		if (string.IsNullOrEmpty(storedSocialclub) || !IsNumericId(storedSocialclub))
		{
			return (ok: false, needsUpgrade: false);
		}
		if (string.Equals(storedSocialclub, realSocialClubId, StringComparison.Ordinal))
		{
			return (ok: true, needsUpgrade: false);
		}
		if (string.IsNullOrEmpty(realSocialClubId) || !IsNumericId(realSocialClubId))
		{
			return (ok: false, needsUpgrade: false);
		}
		string text = (liveName ?? "").Trim();
		string text2 = (storedName ?? "").Trim();
		if (text.Length == 0 || text2.Length == 0 || !string.Equals(text, text2, StringComparison.OrdinalIgnoreCase))
		{
			return (ok: false, needsUpgrade: false);
		}
		if (Math.Abs(storedSocialclub.Length - realSocialClubId.Length) != 1)
		{
			return (ok: false, needsUpgrade: false);
		}
		string value = ((storedSocialclub.Length < realSocialClubId.Length) ? storedSocialclub : realSocialClubId);
		if (!((storedSocialclub.Length < realSocialClubId.Length) ? realSocialClubId : storedSocialclub).StartsWith(value, StringComparison.Ordinal))
		{
			return (ok: false, needsUpgrade: false);
		}
		return (ok: true, needsUpgrade: realSocialClubId.Length > storedSocialclub.Length);
	}

	public static async Task<global::Database.Accounts?> FindBySessionAsync(ServerBD db, string? realSocialClubId, string? socialClubName)
	{
		if (db == null || !IsLiveIdValid(realSocialClubId))
		{
			return null;
		}
		global::Database.Accounts accounts = await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(db.Accounts.Where((global::Database.Accounts a) => a.Socialclub == realSocialClubId)).ConfigureAwait(continueOnCapturedContext: false);
		if (accounts != null)
		{
			return accounts;
		}
		string name = (socialClubName ?? "").Trim();
		if (name.Length == 0)
		{
			return null;
		}
		return await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(db.Accounts.Where((global::Database.Accounts a) => a.SocialclubName == name && (a.Socialclub == null || a.Socialclub == ""))).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static async Task SyncNameOnMainAsync(ServerBD db, long mainAccountId, string realSocialClubId, string? socialClubName)
	{
		try
		{
			if (db == null || mainAccountId <= 0 || !IsLiveIdValid(realSocialClubId))
			{
				return;
			}
			string name = (socialClubName ?? "").Trim();
			if (name.Length == 0)
			{
				return;
			}
			global::Database.Accounts accounts = await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(db.Accounts.Where((global::Database.Accounts a) => a.Id == mainAccountId)).ConfigureAwait(continueOnCapturedContext: false);
			if (accounts == null)
			{
				return;
			}
			string text = accounts.Socialclub ?? "";
			string text2 = accounts.SocialclubName ?? "";
			if (!string.IsNullOrEmpty(text) && !string.Equals(text, realSocialClubId, StringComparison.Ordinal) && !Matches(text, realSocialClubId, name, text2).ok)
			{
				return;
			}
			string text3 = SocialClubField.ForScNameOrNull(name);
			if (text3 != null && (!string.Equals(text, realSocialClubId, StringComparison.Ordinal) || !string.Equals(text2, text3, StringComparison.Ordinal)))
			{
				await db.Accounts.Where((global::Database.Accounts a) => a.Id == mainAccountId).Set((global::Database.Accounts a) => a.Socialclub, realSocialClubId).Set((global::Database.Accounts a) => a.SocialclubName, text3)
					.UpdateAsync()
					.ConfigureAwait(continueOnCapturedContext: false);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"SyncNameOnMainAsync Exception: {arg}");
		}
	}

	public static async Task SyncNameAsync(ServerBD db, long mainAccountId, string socialClubName)
	{
		try
		{
			if (db != null && mainAccountId > 0 && !string.IsNullOrEmpty(socialClubName))
			{
				global::Database.Accounts accounts = await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(db.Accounts.Where((global::Database.Accounts a) => a.Id == mainAccountId)).ConfigureAwait(continueOnCapturedContext: false);
				if (accounts != null && IsLiveIdValid(accounts.Socialclub ?? ""))
				{
					await SyncNameOnMainAsync(db, mainAccountId, accounts.Socialclub, socialClubName).ConfigureAwait(continueOnCapturedContext: false);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"SyncNameAsync Exception: {arg}");
		}
	}

	public static void LogUpgradeTrigger(ExtPlayer player, string login, string oldSc, string newSc)
	{
		try
		{
			DeviceTrigger.Report(player, "SC_ID_UPGRADE(" + Truncate(oldSc, 16) + "->" + Truncate(newSc, 16) + ")");
		}
		catch
		{
		}
	}

	private static string Truncate(string s, int max)
	{
		if (string.IsNullOrEmpty(s))
		{
			return "";
		}
		if (s.Length > max)
		{
			return s.Substring(0, max);
		}
		return s;
	}
}
