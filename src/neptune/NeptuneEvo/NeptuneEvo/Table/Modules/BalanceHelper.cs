using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Database;
using LinqToDB;
using NeptuneEvo.Debugs;
using NeptuneEvo.Fractions;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Table.Modules;
using NeptuneEvo.Handles;
using NeptuneEvo.Organizations;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Table.Models;
using NeptuneEvo.Table.Models.Payloads.Outbound;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Redage.SDK;

namespace NeptuneEvo.Table.Modules;

public static class BalanceHelper
{
	private const int MaxTransactions = 50;

	public static void LoadFractionBalance(ExtPlayer player, FractionData fractionData, string? query = null)
	{
		if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
		{
			try
			{
				int expectedId = live.Value;
				List<object> rows = await BuildFractionBalanceRows(fractionData, query);
				if (Trigger.IsPlayerTaskAlive(live, expectedId))
				{
					Trigger.ClientEvent(live, TableSideEvents.BalanceInit(TableSideKind.Fraction), JsonConvert.SerializeObject(new BalanceInitPayload
					{
						Query = (query ?? ""),
						Balance = fractionData.Money,
						Rows = rows
					}));
				}
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
		}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "LoadFractionBalance", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Table\\Modules\\BalanceHelper.cs", 29) != TaskQueueAdmitResult.Accepted)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
		}
	}

	public static void RefreshFractionBalance(ExtPlayer player, FractionData fractionData)
	{
		LoadFractionBalance(player, fractionData);
	}

	public static void LoadOrganizationBalance(ExtPlayer player, OrganizationData organizationData, string? query = null)
	{
		if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
		{
			try
			{
				int expectedId = live.Value;
				List<object> rows = await BuildOrganizationBalanceRows(organizationData, query);
				if (Trigger.IsPlayerTaskAlive(live, expectedId))
				{
					Trigger.ClientEvent(live, TableSideEvents.BalanceInit(TableSideKind.Organization), JsonConvert.SerializeObject(new BalanceInitPayload
					{
						Query = (query ?? ""),
						Balance = organizationData.Money,
						Rows = rows
					}));
				}
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
		}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "LoadOrganizationBalance", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Table\\Modules\\BalanceHelper.cs", 62) != TaskQueueAdmitResult.Accepted)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
		}
	}

	public static void RefreshOrganizationBalance(ExtPlayer player, OrganizationData organizationData)
	{
		LoadOrganizationBalance(player, organizationData);
	}

	public static async Task<List<object>> BuildFractionBalanceRows(FractionData fractionData, string? query = null)
	{
		List<object> rows = new List<object>();
		ParseBalanceSearch(query, out string field, out string needle);
		int count = (string.IsNullOrEmpty(needle) ? 200 : 1200);
		int limit = (string.IsNullOrEmpty(needle) ? 50 : 100);
		List<object> result;
		await using (ServerBD db = ServerDb.OpenMain())
		{
			foreach (Fractionlogs item in await LinqToDBAsyncCompatibility.ToListAsync((from v in db.Fractionlogs
				where v.Fraction == (sbyte)fractionData.Id && v.Type == 19
				orderby v.AutoId descending
				select v).Take(count)))
			{
				if (!IsBalanceHistoryText(item.BalKind))
				{
					continue;
				}
				string fractionRankName = NeptuneEvo.Fractions.Manager.GetFractionRankName(fractionData.Id, item.Rank);
				object obj = ParseBalanceLog(item.Name, item.Uuid, item.Rank, item.Text, item.Time, fractionRankName, item.BalKind);
				if (obj != null && (string.IsNullOrEmpty(needle) || BalanceRowMatches(item.Name, item.Uuid, item.Text, obj, field, needle)))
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

	public static async Task<List<object>> BuildOrganizationBalanceRows(OrganizationData organizationData, string? query = null)
	{
		List<object> rows = new List<object>();
		ParseBalanceSearch(query, out string field, out string needle);
		int count = (string.IsNullOrEmpty(needle) ? 200 : 1200);
		int limit = (string.IsNullOrEmpty(needle) ? 50 : 100);
		List<object> result;
		await using (ServerBD db = ServerDb.OpenMain())
		{
			foreach (Orglogs item in await LinqToDBAsyncCompatibility.ToListAsync((from v in db.Orglogs
				where v.Organization == organizationData.Id && v.Type == 10
				orderby v.AutoId descending
				select v).Take(count)))
			{
				if (!IsBalanceHistoryText(item.BalKind))
				{
					continue;
				}
				string organizationRankName = NeptuneEvo.Organizations.Manager.GetOrganizationRankName(organizationData.Id, item.Rank);
				object obj = ParseBalanceLog(item.Name, item.Uuid, item.Rank, item.Text, item.Time, organizationRankName, item.BalKind);
				if (obj != null && (string.IsNullOrEmpty(needle) || BalanceRowMatches(item.Name, item.Uuid, item.Text, obj, field, needle)))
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

	public static void ParseBalanceSearch(string? query, out string field, out string needle)
	{
		field = "";
		needle = "";
		if (string.IsNullOrWhiteSpace(query))
		{
			return;
		}
		string text = query.Trim();
		if (text.Length == 0 || text[0] != '{')
		{
			return;
		}
		try
		{
			JObject jObject = JObject.Parse(text);
			field = (jObject.Value<string>("field") ?? "").Trim().ToLowerInvariant();
			needle = (jObject.Value<string>("q") ?? "").Trim().ToLowerInvariant();
		}
		catch
		{
		}
	}

	private static bool BalanceRowMatches(string name, int uuid, string text, object tx, string field, string needle)
	{
		if (string.IsNullOrEmpty(needle))
		{
			return true;
		}
		string text2 = JsonConvert.SerializeObject(tx).ToLowerInvariant();
		switch (field)
		{
		case "name":
			return (name ?? "").ToLowerInvariant().Contains(needle);
		case "uid":
			return uuid.ToString().Contains(needle);
		case "rank":
		case "comment":
		case "sum":
			return text2.Contains(needle);
		default:
			if (!string.IsNullOrEmpty(name) && name.ToLowerInvariant().Contains(needle))
			{
				return true;
			}
			if (uuid.ToString().Contains(needle))
			{
				return true;
			}
			if (!string.IsNullOrEmpty(text) && text.ToLowerInvariant().Contains(needle))
			{
				return true;
			}
			return text2.Contains(needle);
		}
	}

	public static bool IsStockMoneyText(string balKind)
	{
		if (string.IsNullOrEmpty(balKind) || !BalanceLogText.TryFromCode(balKind, out var kind))
		{
			return false;
		}
		return BalanceLogText.IsStockMoney(kind);
	}

	public static bool IsBalanceHistoryText(string? balKind)
	{
		if (string.IsNullOrEmpty(balKind) || !BalanceLogText.TryFromCode(balKind, out var kind))
		{
			return false;
		}
		return BalanceLogText.IsBalanceHistory(kind);
	}

	public static object? ParseBalanceLog(string name, int uuid, int rank, string text, DateTime time, string? rankName = null, string? balKind = null)
	{
		if (string.IsNullOrEmpty(text) || string.IsNullOrEmpty(balKind) || !BalanceLogText.TryFromCode(balKind, out var kind))
		{
			return null;
		}
		string text2 = BalanceLogText.UiType(kind);
		if (text2 == null || !BalanceLogText.IsBalanceHistory(kind))
		{
			return null;
		}
		bool flag = BalanceLogText.IsWithdrawKind(kind);
		bool isTransfer = kind == BalanceLogKind.Transfer;
		long num = ParseMoneyAmountFromLog(text);
		string text3 = ExtractBalanceComment(text, isTransfer);
		if (num == 0L && LooksLikeMoneyToken(text3))
		{
			num = ParseWalletFormattedNumber(text3.Trim().TrimStart('$'));
			text3 = "—";
		}
		if (flag && num > 0)
		{
			num = -num;
		}
		if (string.IsNullOrWhiteSpace(text3) || LooksLikeMoneyToken(text3))
		{
			text3 = "—";
		}
		string rank2;
		if (string.IsNullOrWhiteSpace(rankName))
		{
			rank2 = ((rank > 0) ? rank.ToString() : "—");
		}
		else
		{
			rank2 = rankName;
		}
		return new BalanceRowPayload
		{
			Name = (string.IsNullOrWhiteSpace(name) ? "—" : name),
			Uid = uuid.ToString(),
			Rank = rank2,
			Type = text2,
			Comment = text3,
			Sum = num,
			Date = time.ToString("dd.MM.yyyy HH:mm")
		};
	}

	private static string ExtractBalanceComment(string text, bool isTransfer)
	{
		if (string.IsNullOrEmpty(text))
		{
			return "—";
		}
		if (isTransfer)
		{
			int num = text.IndexOf('→');
			if (num >= 0)
			{
				string text2 = text.Substring(num + 1).Trim();
				string text3 = ExtractTrailingParen(text2);
				if (!string.IsNullOrWhiteSpace(text3))
				{
					return text3;
				}
				return text2;
			}
		}
		string text4 = ExtractTrailingParen(text);
		if (!string.IsNullOrWhiteSpace(text4))
		{
			return text4;
		}
		return "—";
	}

	private static string ExtractTrailingParen(string text)
	{
		if (string.IsNullOrEmpty(text))
		{
			return "";
		}
		int num = text.LastIndexOf(')');
		if (num < 0)
		{
			return "";
		}
		int num2 = text.LastIndexOf('(', num);
		if (num2 < 0 || num <= num2 + 1)
		{
			return "";
		}
		return text.Substring(num2 + 1, num - num2 - 1).Trim();
	}

	private static bool LooksLikeMoneyToken(string value)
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

	private static long ParseMoneyAmountFromLog(string text)
	{
		if (string.IsNullOrEmpty(text))
		{
			return 0L;
		}
		Match match = Regex.Match(text, "\\$\\s*([\\d.,\\s]+)");
		if (match.Success)
		{
			return ParseWalletFormattedNumber(match.Groups[1].Value);
		}
		Match match2 = Regex.Match(text, "\\(\\s*\\$?\\s*([\\d.,\\s]+)\\s*\\)");
		if (match2.Success)
		{
			return ParseWalletFormattedNumber(match2.Groups[1].Value);
		}
		Match match3 = Regex.Match(text, "([\\d]+(?:[.,\\s][\\d]+)*)");
		if (!match3.Success)
		{
			return 0L;
		}
		return ParseWalletFormattedNumber(match3.Groups[1].Value);
	}

	private static long ParseWalletFormattedNumber(string raw)
	{
		if (string.IsNullOrWhiteSpace(raw))
		{
			return 0L;
		}
		if (!long.TryParse(Regex.Replace(raw.Trim().TrimStart('$'), "[^\\d.,\\s]", "").Replace(" ", "").Replace(".", "")
			.Replace(",", ""), out var result))
		{
			return 0L;
		}
		return result;
	}
}
