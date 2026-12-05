using System.Collections.Concurrent;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Database;
using LinqToDB;

namespace NeptuneEvo.Table.Modules;

public static class BonusesMassState
{
	private static readonly ConcurrentDictionary<int, MassPending> FractionPending = new ConcurrentDictionary<int, MassPending>();

	private static readonly ConcurrentDictionary<int, MassPending> OrgPending = new ConcurrentDictionary<int, MassPending>();

	public static MassPending? GetFractionPending(int id)
	{
		if (!FractionPending.TryGetValue(id, out MassPending value))
		{
			return null;
		}
		return value;
	}

	public static MassPending? GetOrgPending(int id)
	{
		if (!OrgPending.TryGetValue(id, out MassPending value))
		{
			return null;
		}
		return value;
	}

	public static void SetFractionPending(int id, long sum, int recipients)
	{
		FractionPending[id] = new MassPending
		{
			Sum = sum,
			Recipients = recipients
		};
	}

	public static void SetOrgPending(int id, long sum, int recipients)
	{
		OrgPending[id] = new MassPending
		{
			Sum = sum,
			Recipients = recipients
		};
	}

	public static void ClearFraction(int id)
	{
		FractionPending.TryRemove(id, out MassPending _);
	}

	public static void ClearOrg(int id)
	{
		OrgPending.TryRemove(id, out MassPending _);
	}

	public static async Task<MassPending?> ResolveFractionPendingAsync(int fractionId)
	{
		if (FractionPending.TryGetValue(fractionId, out MassPending value))
		{
			return value;
		}
		return await LoadPendingFromFractionLogsAsync(fractionId);
	}

	public static async Task<MassPending?> ResolveOrgPendingAsync(int organizationId)
	{
		if (OrgPending.TryGetValue(organizationId, out MassPending value))
		{
			return value;
		}
		return await LoadPendingFromOrgLogsAsync(organizationId);
	}

	private static async Task<MassPending?> LoadPendingFromFractionLogsAsync(int fractionId)
	{
		try
		{
			MassPending result;
			await using (ServerBD db = ServerDb.OpenMain())
			{
				result = ParseMassPendingLog((await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(from v in db.Fractionlogs
					where v.Fraction == (sbyte)fractionId && v.Type == 19 && v.BalKind == "BONUS_MASS"
					orderby v.AutoId descending
					select v))?.Text);
			}
			return result;
		}
		catch
		{
			return null;
		}
	}

	private static async Task<MassPending?> LoadPendingFromOrgLogsAsync(int organizationId)
	{
		try
		{
			MassPending result;
			await using (ServerBD db = ServerDb.OpenMain())
			{
				result = ParseMassPendingLog((await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(from v in db.Orglogs
					where v.Organization == (short)organizationId && v.Type == 10 && v.BalKind == "BONUS_MASS"
					orderby v.AutoId descending
					select v))?.Text);
			}
			return result;
		}
		catch
		{
			return null;
		}
	}

	private static MassPending? ParseMassPendingLog(string? text)
	{
		if (string.IsNullOrWhiteSpace(text))
		{
			return null;
		}
		Match match = Regex.Match(text, "\\$?([\\d\\s,\\.]+)\\s+x(\\d+)", RegexOptions.IgnoreCase);
		if (!match.Success)
		{
			match = Regex.Match(text, "x(\\d+)\\s+\\(\\$?([\\d\\s,\\.]+)\\)", RegexOptions.IgnoreCase);
			if (!match.Success)
			{
				return null;
			}
			if (!int.TryParse(match.Groups[1].Value, out var result) || result < 1)
			{
				return null;
			}
			if (!long.TryParse(match.Groups[2].Value.Replace(" ", "").Replace(",", "").Replace(".", ""), out var result2) || result2 < 1)
			{
				return null;
			}
			return new MassPending
			{
				Sum = result2,
				Recipients = result
			};
		}
		if (!long.TryParse(match.Groups[1].Value.Replace(" ", "").Replace(",", "").Replace(".", ""), out var result3) || result3 < 1)
		{
			return null;
		}
		if (!int.TryParse(match.Groups[2].Value, out var result4) || result4 < 1)
		{
			return null;
		}
		return new MassPending
		{
			Sum = result3,
			Recipients = result4
		};
	}
}
