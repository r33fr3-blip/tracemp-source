using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Database;
using LinqToDB;
using LinqToDB.Data;
using NeptuneEvo.Debugs;
using NeptuneEvo.Fractions.Models;
using Newtonsoft.Json.Linq;

namespace NeptuneEvo.Fractions.Table.Modules;

public static class FinesRowsBuilder
{
	private const int MaxRows = 50;

	private const int MaxSearchRows = 100;

	private static void ParseQuery(string? raw, out string q, out string? filter)
	{
		q = (raw ?? "").Trim();
		filter = null;
		if (q.Length < 2 || q[0] != '{')
		{
			return;
		}
		try
		{
			JObject jObject = JObject.Parse(q);
			q = (jObject.Value<string>("q") ?? "").Trim();
			filter = (jObject.Value<string>("filter") ?? "").Trim();
			if (string.IsNullOrEmpty(filter))
			{
				filter = null;
			}
		}
		catch
		{
		}
	}

	private static string ResolveOfficerRank(int fractionId, int officerUuid)
	{
		if (officerUuid <= 0)
		{
			return "—";
		}
		FractionMemberData fractionMemberData = ((fractionId > 0) ? Manager.GetFractionMemberData(officerUuid, fractionId) : Manager.GetFractionMemberData(officerUuid));
		if (fractionMemberData == null)
		{
			return "—";
		}
		string fractionRankName = Manager.GetFractionRankName((fractionId > 0) ? fractionId : fractionMemberData.Id, fractionMemberData.Rank);
		if (!string.IsNullOrWhiteSpace(fractionRankName))
		{
			return fractionRankName;
		}
		return "—";
	}

	public static async Task<List<object>> BuildRecentRowsAsync(ServerBD db, int fractionId = 0, string? query = null)
	{
		List<object> rows = new List<object>();
		ParseQuery(query, out string q, out string filter);
		int limit = (string.IsNullOrEmpty(q) ? 50 : 100);
		int uuidQuery = (int.TryParse(q, out var result) ? result : 0);
		List<int> list = new List<int>();
		if (fractionId > 0)
		{
			Manager.EnsureFracMembers(fractionId);
		}
		if (fractionId > 0 && Manager.AllMembers.TryGetValue(fractionId, out List<FractionMemberData> value))
		{
			list = value.Select((FractionMemberData m) => m.UUID).ToList();
		}
		try
		{
			if (list.Count > 0)
			{
				List<DataParameter> list2 = new List<DataParameter>();
				List<string> list3 = new List<string>();
				for (int num = 0; num < list.Count; num++)
				{
					string text = $"@officerUuid{num}";
					list3.Add(text);
					list2.Add(new DataParameter(text, list[num]));
				}
				list2.Add(new DataParameter("@limit", limit));
				string text2 = "";
				if (!string.IsNullOrEmpty(q))
				{
					list2.Add(new DataParameter("@q", "%" + q + "%"));
					list2.Add(new DataParameter("@uuid", uuidQuery));
					text2 = BuildTicketWhereExtra(filter, uuidQuery);
				}
				List<TicketLogRow> ticketLogs = await db.QueryToListAsync<TicketLogRow>("SELECT id AS AutoId, time AS Time, player AS Player, target AS Target,\r\n                                 sum AS Sum, reason AS Reason, pnick AS Pnick, tnick AS Tnick\r\n                          FROM " + FractionLogTables.TicketLog + "\r\n                          WHERE player IN (" + string.Join(",", list3) + ")" + text2 + "\r\n                          ORDER BY time DESC LIMIT @limit", list2.ToArray());
				Dictionary<int, string> nameByUuid = await DatabaseSearchHelper.ResolveCharacterNamesAsync(db, ticketLogs.SelectMany((TicketLogRow l) => new int[2] { l.Player, l.Target }));
				foreach (TicketLogRow item in ticketLogs)
				{
					object obj = MapTicketLog(item, nameByUuid, fractionId);
					if (MatchesRankFilter(obj, filter, q))
					{
						rows.Add(obj);
					}
				}
			}
			else if (fractionId <= 0)
			{
				List<DataParameter> list4 = new List<DataParameter>
				{
					new DataParameter("@limit", limit)
				};
				string text3 = "";
				if (!string.IsNullOrEmpty(q))
				{
					list4.Add(new DataParameter("@q", "%" + q + "%"));
					list4.Add(new DataParameter("@uuid", uuidQuery));
					text3 = ToWhereSql(BuildTicketWhereExtra(filter, uuidQuery));
				}
				List<TicketLogRow> ticketLogs = await db.QueryToListAsync<TicketLogRow>("SELECT id AS AutoId, time AS Time, player AS Player, target AS Target,\r\n                                 sum AS Sum, reason AS Reason, pnick AS Pnick, tnick AS Tnick\r\n                          FROM " + FractionLogTables.TicketLog + "\r\n                          " + text3 + "\r\n                          ORDER BY time DESC LIMIT @limit", list4.ToArray());
				Dictionary<int, string> nameByUuid2 = await DatabaseSearchHelper.ResolveCharacterNamesAsync(db, ticketLogs.SelectMany((TicketLogRow l) => new int[2] { l.Player, l.Target }));
				foreach (TicketLogRow item2 in ticketLogs)
				{
					object obj2 = MapTicketLog(item2, nameByUuid2, fractionId);
					if (MatchesRankFilter(obj2, filter, q))
					{
						rows.Add(obj2);
					}
				}
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
		if (rows.Count < limit)
		{
			IQueryable<Fractionlogs> source = from v in db.Fractionlogs
				where v.Type == 7
				where fractionId <= 0 || v.Fraction == (sbyte)fractionId
				select v;
			if (!string.IsNullOrEmpty(q) && filter != "employeeRank" && filter != "member-rank")
			{
				string ql = q.ToLowerInvariant();
				source = source.Where((Fractionlogs v) => (v.Text != null && v.Text.ToLower().Contains(ql)) || (v.Name != null && v.Name.ToLower().Contains(ql)) || (uuidQuery > 0 && v.Uuid == uuidQuery) || v.Uuid.ToString().Contains(q));
			}
			List<Fractionlogs> fracLogs = await LinqToDBAsyncCompatibility.ToListAsync(source.OrderByDescending((Fractionlogs v) => v.AutoId).Take(limit - rows.Count));
			Dictionary<int, string> nameByUuid3 = await DatabaseSearchHelper.ResolveCharacterNamesAsync(db, fracLogs.Select((Fractionlogs l) => l.Uuid));
			foreach (Fractionlogs item3 in fracLogs)
			{
				string text4 = ParseSumFromText(item3.Text);
				object obj3 = "—";
				if (text4 != null && long.TryParse(text4, out var result2))
				{
					obj3 = result2;
				}
				else if (text4 != null)
				{
					obj3 = text4;
				}
				string login = DatabaseSearchHelper.ResolveNick(nameByUuid3, item3.Uuid, item3.Name);
				string employeeRank = ResolveOfficerRank((fractionId > 0) ? fractionId : item3.Fraction, item3.Uuid);
				var anon = new
				{
					login = login,
					memberUid = item3.Uuid.ToString(),
					employeeRank = employeeRank,
					byLogin = "—",
					byUid = "—",
					comment = (item3.Text ?? "—"),
					amount = obj3,
					date = item3.Time.ToString("dd.MM.yyyy HH:mm"),
					name = "—",
					uid = "—",
					sum = obj3,
					reason = (item3.Text ?? "—")
				};
				if (MatchesRankFilter(anon, filter, q))
				{
					rows.Add(anon);
				}
			}
		}
		return rows;
	}

	private static string ToWhereSql(string andClause)
	{
		string text = (andClause ?? "").Trim();
		if (string.IsNullOrEmpty(text))
		{
			return "";
		}
		if (text.StartsWith("AND ", StringComparison.OrdinalIgnoreCase))
		{
			text = text.Substring(4).Trim();
		}
		if (!string.IsNullOrEmpty(text))
		{
			return " WHERE " + text;
		}
		return "";
	}

	private static string BuildTicketWhereExtra(string? filter, int uuidQuery)
	{
		switch (filter)
		{
		case "login":
		case "member":
			return " AND IFNULL(pnick,'') LIKE @q";
		case "memberUid":
		case "member-uid":
			if (uuidQuery <= 0)
			{
				return " AND CAST(player AS CHAR) LIKE @q";
			}
			return " AND player = @uuid";
		case "byLogin":
		case "intruder":
			return " AND IFNULL(tnick,'') LIKE @q";
		case "byUid":
		case "intruder-uid":
			if (uuidQuery <= 0)
			{
				return " AND CAST(target AS CHAR) LIKE @q";
			}
			return " AND target = @uuid";
		case "reason":
		case "comment":
		case "article":
			return " AND IFNULL(reason,'') LIKE @q";
		case "amount":
		case "sum":
			return " AND CAST(sum AS CHAR) LIKE @q";
		case "employeeRank":
		case "member-rank":
			return "";
		default:
			return " AND (\r\n                            CAST(target AS CHAR) LIKE @q OR CAST(player AS CHAR) LIKE @q OR\r\n                            IFNULL(tnick,'') LIKE @q OR IFNULL(pnick,'') LIKE @q OR IFNULL(reason,'') LIKE @q\r\n                            OR CAST(sum AS CHAR) LIKE @q\r\n                            OR (@uuid > 0 AND (target = @uuid OR player = @uuid))\r\n                        )";
		}
	}

	private static bool MatchesRankFilter(object row, string? filter, string q)
	{
		if (string.IsNullOrEmpty(q))
		{
			return true;
		}
		if (filter != "employeeRank" && filter != "member-rank")
		{
			return true;
		}
		if (row == null)
		{
			return false;
		}
		return (row.GetType().GetProperty("employeeRank")?.GetValue(row)?.ToString() ?? "").IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0;
	}

	public static object MapTicketLog(TicketLogRow log, IReadOnlyDictionary<int, string>? nameByUuid = null, int fractionId = 0)
	{
		string login = DatabaseSearchHelper.ResolveNick(nameByUuid, log.Player, log.Pnick);
		string text = DatabaseSearchHelper.ResolveNick(nameByUuid, log.Target, log.Tnick);
		string employeeRank = ResolveOfficerRank(fractionId, log.Player);
		return new
		{
			login = login,
			memberUid = log.Player.ToString(),
			employeeRank = employeeRank,
			byLogin = text,
			byUid = log.Target.ToString(),
			comment = (string.IsNullOrWhiteSpace(log.Reason) ? "—" : log.Reason),
			amount = log.Sum,
			date = log.Time.ToString("dd.MM.yyyy HH:mm"),
			name = text,
			uid = log.Target.ToString(),
			sum = log.Sum,
			reason = (string.IsNullOrWhiteSpace(log.Reason) ? "—" : log.Reason)
		};
	}

	public static string? ParseSumFromText(string? text)
	{
		if (string.IsNullOrEmpty(text))
		{
			return null;
		}
		Match match = Regex.Match(text, "\\$?([\\d\\s,\\.]+)");
		if (!match.Success)
		{
			return null;
		}
		string text2 = match.Groups[1].Value.Replace(" ", "").Replace(",", "");
		if (!long.TryParse(text2, out var _))
		{
			return match.Groups[1].Value.Trim();
		}
		return text2;
	}
}
