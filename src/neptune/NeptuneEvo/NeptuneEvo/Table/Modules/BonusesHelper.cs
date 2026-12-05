using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Database;
using LinqToDB;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Debugs;
using NeptuneEvo.Fractions;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Table.Modules;
using NeptuneEvo.Handles;
using NeptuneEvo.Organizations;
using NeptuneEvo.Organizations.Models;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Table.Modules;

public static class BonusesHelper
{
	private const int MaxHistory = 50;

	private static readonly ConcurrentDictionary<int, List<object>> FractionCache = new ConcurrentDictionary<int, List<object>>();

	private static readonly ConcurrentDictionary<int, List<object>> OrgCache = new ConcurrentDictionary<int, List<object>>();

	public static List<object> GetFractionRows(FractionData? fractionData)
	{
		if (fractionData == null)
		{
			return new List<object>();
		}
		if (FractionCache.TryGetValue(fractionData.Id, out List<object> value))
		{
			return value;
		}
		return new List<object>();
	}

	public static List<object> GetOrgRows(OrganizationData organizationData)
	{
		if (OrgCache.TryGetValue(organizationData.Id, out List<object> value))
		{
			return value;
		}
		return new List<object>();
	}

	public static void LoadFractionAsync(ExtPlayer player, FractionData fractionData, string? query = null)
	{
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			try
			{
				string normalizedQuery = (query ?? "").Trim();
				List<object> list = await BuildFractionRowsAsync(fractionData, normalizedQuery);
				FractionCache[fractionData.Id] = list;
				ClientEvents.client_frac_main_bonusesInit(player, JsonConvert.SerializeObject(new
				{
					query = normalizedQuery,
					balance = fractionData.Money,
					rows = list
				}));
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "LoadFractionAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Table\\Modules\\ModuleHelpers.cs", 232) != TaskQueueAdmitResult.Accepted)
		{
			Main.Log.Write("ModuleHelpers admit rejected");
		}
	}

	public static void LoadOrgAsync(ExtPlayer player, OrganizationData organizationData, string? query = null)
	{
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			try
			{
				string normalizedQuery = (query ?? "").Trim();
				List<object> list = await BuildOrgRowsAsync(organizationData, normalizedQuery);
				OrgCache[organizationData.Id] = list;
				ClientEvents.client_org_main_bonusesInit(player, JsonConvert.SerializeObject(new
				{
					query = normalizedQuery,
					balance = organizationData.Money,
					rows = list
				}));
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "LoadOrgAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Table\\Modules\\ModuleHelpers.cs", 258) != TaskQueueAdmitResult.Accepted)
		{
			Main.Log.Write("ModuleHelpers admit rejected");
		}
	}

	public static void RefreshFraction(ExtPlayer player, FractionData fractionData)
	{
		LoadFractionAsync(player, fractionData);
	}

	public static void RefreshOrg(ExtPlayer player, OrganizationData organizationData)
	{
		LoadOrgAsync(player, organizationData);
	}

	private static async Task<List<object>> BuildFractionRowsAsync(FractionData fractionData, string? query = null)
	{
		List<object> rows = new List<object>();
		string q = (query ?? "").Trim().ToLowerInvariant();
		int count = (string.IsNullOrEmpty(q) ? 200 : 1200);
		int limit = (string.IsNullOrEmpty(q) ? 50 : 100);
		List<object> result;
		await using (ServerBD db = ServerDb.OpenMain())
		{
			foreach (Fractionlogs item in await LinqToDBAsyncCompatibility.ToListAsync((from v in db.Fractionlogs
				where v.Fraction == (sbyte)fractionData.Id && v.Type == 19
				orderby v.AutoId descending
				select v).Take(count)))
			{
				if (string.IsNullOrEmpty(item.Text) || (!(item.BalKind == "BONUS") && !(item.BalKind == "BONUS_MASS")) || (!string.IsNullOrEmpty(q) && !$"{item.Name} {item.Uuid} {item.Text}".ToLowerInvariant().Contains(q)))
				{
					continue;
				}
				string fractionRankName = NeptuneEvo.Fractions.Manager.GetFractionRankName(fractionData.Id, item.Rank);
				object obj = ParseBonusLog(item.Name, item.Uuid, item.Rank, item.Text, item.Time, fractionRankName, item.BalKind);
				if (obj != null)
				{
					rows.Add(obj);
					if (rows.Count >= limit)
					{
						break;
					}
				}
			}
			result = rows;
		}
		return result;
	}

	private static async Task<List<object>> BuildOrgRowsAsync(OrganizationData organizationData, string? query = null)
	{
		List<object> rows = new List<object>();
		string q = (query ?? "").Trim().ToLowerInvariant();
		int count = (string.IsNullOrEmpty(q) ? 200 : 1200);
		int limit = (string.IsNullOrEmpty(q) ? 50 : 100);
		List<object> result;
		await using (ServerBD db = ServerDb.OpenMain())
		{
			foreach (Orglogs item in await LinqToDBAsyncCompatibility.ToListAsync((from v in db.Orglogs
				where v.Organization == (short)organizationData.Id && v.Type == 10
				orderby v.AutoId descending
				select v).Take(count)))
			{
				if (string.IsNullOrEmpty(item.Text) || (!(item.BalKind == "BONUS") && !(item.BalKind == "BONUS_MASS")) || (!string.IsNullOrEmpty(q) && !$"{item.Name} {item.Uuid} {item.Text}".ToLowerInvariant().Contains(q)))
				{
					continue;
				}
				string organizationRankName = NeptuneEvo.Organizations.Manager.GetOrganizationRankName(organizationData.Id, item.Rank);
				object obj = ParseBonusLog(item.Name, item.Uuid, item.Rank, item.Text, item.Time, organizationRankName, item.BalKind);
				if (obj != null)
				{
					rows.Add(obj);
					if (rows.Count >= limit)
					{
						break;
					}
				}
			}
			result = rows;
		}
		return result;
	}

	public static object? ParseBonusLog(string name, int uuid, int rank, string text, DateTime time, string? rankName = null, string? balKind = null)
	{
		if (string.IsNullOrEmpty(text) || string.IsNullOrEmpty(balKind) || !BalanceLogText.TryFromCode(balKind, out var kind) || !BalanceLogText.IsBonusHistory(kind))
		{
			return null;
		}
		bool flag = kind == BalanceLogKind.BonusMass;
		long num = ParseBonusMoneyAmount(text);
		if (num <= 0)
		{
			return null;
		}
		string text2 = name?.Replace('_', ' ') ?? "—";
		string text3 = uuid.ToString();
		string text4 = "—";
		if (flag)
		{
			int num2 = text.LastIndexOf('(');
			if (num2 >= 0 && text.EndsWith(")"))
			{
				text4 = text.Substring(num2 + 1, text.Length - num2 - 2).Trim();
			}
		}
		else
		{
			int num3 = text.IndexOf(':');
			if (num3 >= 0 && num3 < text.Length - 1)
			{
				text4 = text.Substring(num3 + 1).Trim();
				text4 = Regex.Replace(text4, "^\\$[\\d.,\\s]+\\s*", "").Trim();
			}
		}
		if (string.IsNullOrEmpty(text4) || LooksLikeBonusMoneyToken(text4))
		{
			text4 = "—";
		}
		string text5;
		if (string.IsNullOrWhiteSpace(rankName))
		{
			text5 = ((rank > 0) ? rank.ToString() : "—");
		}
		else
		{
			text5 = rankName;
		}
		return new
		{
			name = text2,
			uid = text3,
			rank = text5,
			sum = num,
			comment = text4,
			date = time.ToString("dd.MM.yyyy HH:mm"),
			givenBy = (flag ? text2 : ExtractBonusIssuer(text)),
			givenByUid = (flag ? text3 : "—"),
			givenByRank = (flag ? text5 : "—"),
			received = (flag ? "—" : text2),
			receivedUid = (flag ? "—" : text3),
			receivedRank = (flag ? "—" : text5)
		};
	}

	private static string ExtractBonusIssuer(string text)
	{
		if (string.IsNullOrEmpty(text))
		{
			return "—";
		}
		Match match = Regex.Match(text, "от\\s+([^:]+):", RegexOptions.IgnoreCase);
		if (!match.Success)
		{
			return "—";
		}
		string text2 = match.Groups[1].Value.Trim();
		if (!string.IsNullOrEmpty(text2))
		{
			return text2.Replace('_', ' ');
		}
		return "—";
	}

	private static long ParseBonusMoneyAmount(string text)
	{
		if (string.IsNullOrEmpty(text))
		{
			return 0L;
		}
		Match match = Regex.Match(text, "\\$\\s*([\\d.,\\s]+)");
		if (match.Success)
		{
			return ParseBonusWalletNumber(match.Groups[1].Value);
		}
		return 0L;
	}

	private static long ParseBonusWalletNumber(string raw)
	{
		if (string.IsNullOrWhiteSpace(raw))
		{
			return 0L;
		}
		if (!long.TryParse(Regex.Replace(raw.Trim(), "[^\\d.,\\s]", "").Replace(" ", "").Replace(".", "")
			.Replace(",", ""), out var result))
		{
			return 0L;
		}
		return result;
	}

	private static bool LooksLikeBonusMoneyToken(string value)
	{
		if (string.IsNullOrWhiteSpace(value))
		{
			return false;
		}
		string text = value.Trim();
		if (text == "—" || text == "-")
		{
			return false;
		}
		if (text.IndexOf('$') < 0)
		{
			return Regex.IsMatch(text, "^\\d[\\d\\s.,]*$");
		}
		return true;
	}
}
