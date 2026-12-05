using System;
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
using NeptuneEvo.Handles;
using NeptuneEvo.Organizations;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Table.Models.Payloads.Outbound;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Table.Modules;

public static class StoreHelper
{
	private const int MaxLogs = 50;

	public static void LoadFractionAsync(ExtPlayer player, FractionData fractionData, string? query = null)
	{
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			try
			{
				string normalized = (query ?? "").Trim();
				StoreLogFilter filter = null;
				if (!string.IsNullOrEmpty(normalized))
				{
					filter = new StoreLogFilter
					{
						Query = normalized,
						PageNumber = 1,
						PageSize = 80,
						Sort = "desc"
					};
				}
				List<object> rows = await BuildFractionRowsAsync(fractionData, filter);
				ClientEvents.client_frac_main_storeInit(player, JsonConvert.SerializeObject(new QueryRowsPayload
				{
					Query = normalized,
					Rows = rows
				}));
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "LoadFractionAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Table\\Modules\\ModuleHelpers.cs", 478) != TaskQueueAdmitResult.Accepted)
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
				string normalized = (query ?? "").Trim();
				StoreLogFilter filter = null;
				if (!string.IsNullOrEmpty(normalized))
				{
					filter = new StoreLogFilter
					{
						Query = normalized,
						PageNumber = 1,
						PageSize = 80,
						Sort = "desc"
					};
				}
				List<object> rows = await BuildOrgRowsAsync(organizationData, filter);
				ClientEvents.client_org_main_storeInit(player, JsonConvert.SerializeObject(new QueryRowsPayload
				{
					Query = normalized,
					Rows = rows
				}));
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "LoadOrgAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Table\\Modules\\ModuleHelpers.cs", 509) != TaskQueueAdmitResult.Accepted)
		{
			Main.Log.Write("ModuleHelpers admit rejected");
		}
	}

	public static async Task<List<object>> BuildFractionRowsAsync(FractionData fractionData, StoreLogFilter? filter = null, bool logsOnly = false)
	{
		List<object> rows = new List<object>();
		if (!logsOnly)
		{
			rows.Add(new
			{
				key = "money",
				title = "Деньги",
				value = $"${fractionData.Money:N0}"
			});
			rows.Add(new
			{
				key = "materials",
				title = "Материалы",
				value = $"{fractionData.Materials} / {fractionData.MaxMats}"
			});
			rows.Add(new
			{
				key = "medkits",
				title = "Аптечки",
				value = $"{fractionData.MedKits} шт."
			});
			rows.Add(new
			{
				key = "drugs",
				title = "Наркотики",
				value = $"{fractionData.Drugs} шт."
			});
			rows.Add(new
			{
				key = "craft",
				title = "Крафт",
				value = (fractionData.IsCraftEnabled ? "Разрешён" : "Запрещён")
			});
			rows.Add(new
			{
				key = "stock",
				title = "Склад",
				value = (fractionData.IsOpenStock ? "Открыт" : "Закрыт")
			});
			rows.Add(new
			{
				key = "gunstock",
				title = "Оружейный склад",
				value = (fractionData.IsOpenGunStock ? "Открыт" : "Закрыт")
			});
		}
		List<object> result;
		await using (ServerBD db = ServerDb.OpenMain())
		{
			sbyte[] stockTypes = new sbyte[7] { 21, 2, 3, 17, 18, 19, 20 };
			int num = ((filter == null || filter.PageNumber <= 0) ? 1 : filter.PageNumber);
			bool num2 = !string.IsNullOrWhiteSpace(filter?.Query) || !string.IsNullOrWhiteSpace(filter?.Author);
			int pageSize = ((filter != null && filter.PageSize > 0) ? Math.Min(filter.PageSize, 50) : 50);
			if (num2)
			{
				pageSize = Math.Max(pageSize, 80);
			}
			int skip = (num - 1) * pageSize;
			int count = (num2 ? Math.Min(800, 800) : Math.Min(pageSize * num + pageSize, 150));
			IQueryable<Fractionlogs> source = db.Fractionlogs.Where((Fractionlogs v) => v.Fraction == (sbyte)fractionData.Id && stockTypes.Contains(v.Type));
			List<Fractionlogs> list = ((!string.IsNullOrWhiteSpace(filter?.Sort) && !filter.Sort.Equals("desc", StringComparison.OrdinalIgnoreCase) && !filter.Sort.EndsWith("-desc", StringComparison.OrdinalIgnoreCase)) ? (await LinqToDBAsyncCompatibility.ToListAsync(source.OrderBy((Fractionlogs v) => v.AutoId).Take(count))) : (await LinqToDBAsyncCompatibility.ToListAsync(source.OrderByDescending((Fractionlogs v) => v.AutoId).Take(count))));
			List<object> list2 = new List<object>();
			foreach (Fractionlogs item2 in list)
			{
				string text = item2.Name?.Replace('_', ' ') ?? "—";
				ParseStockLogText(item2.Text, item2.Type, out string action, out string item, out string amount);
				string date = item2.Time.ToString("dd.MM.yyyy HH:mm");
				string text2 = NeptuneEvo.Fractions.Manager.GetFractionRankName(fractionData.Id, item2.Rank);
				if (string.IsNullOrWhiteSpace(text2))
				{
					text2 = ((item2.Rank > 0) ? item2.Rank.ToString() : "—");
				}
				if (MatchesStoreFilter(filter, text, action, item, amount, text2, date, item2.Text))
				{
					list2.Add(new
					{
						author = text,
						login = text,
						uid = item2.Uuid.ToString(),
						id = item2.Uuid,
						rank = text2,
						action = action,
						amount = amount,
						item = item,
						comment = item,
						date = date
					});
				}
			}
			foreach (object item3 in list2.Skip(skip).Take(pageSize))
			{
				rows.Add(item3);
			}
			result = rows;
		}
		return result;
	}

	public static async Task<List<object>> BuildOrgRowsAsync(OrganizationData organizationData, StoreLogFilter? filter = null, bool logsOnly = false)
	{
		List<object> rows = new List<object>();
		if (!logsOnly)
		{
			rows.Add(new
			{
				key = "money",
				title = "Деньги",
				value = $"${organizationData.Money:N0}"
			});
			rows.Add(new
			{
				key = "materials",
				title = "Материалы",
				value = $"{organizationData.Materials}"
			});
			rows.Add(new
			{
				key = "medkits",
				title = "Аптечки",
				value = $"{organizationData.MedKits} шт."
			});
			rows.Add(new
			{
				key = "craft",
				title = "Крафт",
				value = (organizationData.IsCraftEnabled ? "Разрешён" : "Запрещён")
			});
			rows.Add(new
			{
				key = "stock",
				title = "Склад",
				value = (organizationData.IsOpenStock ? "Открыт" : "Закрыт")
			});
		}
		List<object> result;
		await using (ServerBD db = ServerDb.OpenMain())
		{
			sbyte[] stockTypes = new sbyte[7] { 12, 2, 3, 8, 9, 10, 11 };
			int num = ((filter == null || filter.PageNumber <= 0) ? 1 : filter.PageNumber);
			bool num2 = !string.IsNullOrWhiteSpace(filter?.Query) || !string.IsNullOrWhiteSpace(filter?.Author);
			int pageSize = ((filter != null && filter.PageSize > 0) ? Math.Min(filter.PageSize, 50) : 50);
			if (num2)
			{
				pageSize = Math.Max(pageSize, 80);
			}
			int skip = (num - 1) * pageSize;
			int count = (num2 ? Math.Min(800, 800) : Math.Min(pageSize * num + pageSize, 150));
			IQueryable<Orglogs> source = db.Orglogs.Where((Orglogs v) => v.Organization == (short)organizationData.Id && stockTypes.Contains(v.Type));
			List<Orglogs> list = ((!string.IsNullOrWhiteSpace(filter?.Sort) && !filter.Sort.Equals("desc", StringComparison.OrdinalIgnoreCase) && !filter.Sort.EndsWith("-desc", StringComparison.OrdinalIgnoreCase)) ? (await LinqToDBAsyncCompatibility.ToListAsync(source.OrderBy((Orglogs v) => v.AutoId).Take(count))) : (await LinqToDBAsyncCompatibility.ToListAsync(source.OrderByDescending((Orglogs v) => v.AutoId).Take(count))));
			List<object> list2 = new List<object>();
			foreach (Orglogs item2 in list)
			{
				string text = item2.Name?.Replace('_', ' ') ?? "—";
				ParseStockLogText(item2.Text, item2.Type, out string action, out string item, out string amount);
				string date = item2.Time.ToString("dd.MM.yyyy HH:mm");
				string text2 = NeptuneEvo.Organizations.Manager.GetOrganizationRankName(organizationData.Id, item2.Rank);
				if (string.IsNullOrWhiteSpace(text2))
				{
					text2 = ((item2.Rank > 0) ? item2.Rank.ToString() : "—");
				}
				if (MatchesStoreFilter(filter, text, action, item, amount, text2, date, item2.Text))
				{
					list2.Add(new
					{
						author = text,
						login = text,
						uid = item2.Uuid.ToString(),
						id = item2.Uuid,
						rank = text2,
						action = action,
						amount = amount,
						item = item,
						comment = item,
						date = date
					});
				}
			}
			foreach (object item3 in list2.Skip(skip).Take(pageSize))
			{
				rows.Add(item3);
			}
			result = rows;
		}
		return result;
	}

	private static void ParseStockLogText(string text, sbyte type, out string action, out string item, out string amount)
	{
		if (text == null)
		{
			text = "";
		}
		if (type == 2 || type == 2)
		{
			action = "Открыл";
			item = "Склад";
			amount = "—";
			return;
		}
		if (type == 3 || type == 3)
		{
			action = "Закрыл";
			item = "Склад";
			amount = "—";
			return;
		}
		string text2 = text.ToLowerInvariant();
		action = (text2.Contains("полож") ? "Положил" : "Взял");
		Match match = Regex.Match(text, "\\(x\\s*(\\d+)\\)\\s*$", RegexOptions.IgnoreCase);
		amount = (match.Success ? match.Groups[1].Value : "—");
		item = Regex.Replace(text, "^(взял со склада|положил на склад)\\s*", "", RegexOptions.IgnoreCase).Trim();
		item = Regex.Replace(item, "\\s*\\(x\\s*\\d+\\)\\s*$", "", RegexOptions.IgnoreCase).Trim();
		if (string.IsNullOrWhiteSpace(item))
		{
			item = (string.IsNullOrWhiteSpace(text) ? "—" : text);
		}
	}

	private static bool MatchesStoreFilter(StoreLogFilter? filter, string author, string action, string item, string amount, string rank, string date, string comment)
	{
		if (filter == null)
		{
			return true;
		}
		string text = (filter.Query ?? "").Trim();
		if (!string.IsNullOrEmpty(text) && !(author + " " + action + " " + item + " " + amount + " " + rank + " " + date + " " + comment).ToLowerInvariant().Contains(text.ToLowerInvariant()))
		{
			return false;
		}
		if (!string.IsNullOrWhiteSpace(filter.Author) && author.IndexOf(filter.Author, StringComparison.OrdinalIgnoreCase) < 0)
		{
			return false;
		}
		if (!string.IsNullOrWhiteSpace(filter.Action) && action.IndexOf(filter.Action, StringComparison.OrdinalIgnoreCase) < 0)
		{
			return false;
		}
		if (!string.IsNullOrWhiteSpace(filter.Date) && date.IndexOf(filter.Date, StringComparison.OrdinalIgnoreCase) < 0)
		{
			return false;
		}
		return true;
	}
}
