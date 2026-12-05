using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Database;
using LinqToDB;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Debugs;
using NeptuneEvo.Fractions.EternalFactions.CriminalRecord;
using NeptuneEvo.Handles;
using NeptuneEvo.Table.Models.Payloads.Outbound;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Fractions.Table.Modules;

public static class OrgDatabaseSearchHelper
{
	public static void SearchAsync(ExtPlayer player, string query, string tab)
	{
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			try
			{
				string normalizedQuery = (query ?? "").Trim();
				string normalizedTab = (string.IsNullOrWhiteSpace(tab) ? "players" : tab.Trim().ToLowerInvariant());
				List<object> rows = await DatabaseSearchHelper.BuildRowsAsync(player, normalizedQuery, normalizedTab);
				ClientEvents.client_org_main_databaseInit(player, JsonConvert.SerializeObject(new
				{
					tab = normalizedTab,
					query = normalizedQuery,
					rows = rows
				}));
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "SearchAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Table\\Modules\\DatabaseSearchHelper.cs", 1210) != TaskQueueAdmitResult.Accepted)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
		}
	}

	public static void LoadPlayerCardAsync(ExtPlayer player, string uidRaw, string tab)
	{
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 6;
			try
			{
				if (int.TryParse(uidRaw, out var uuid) && uuid > 0)
				{
					tab = (string.IsNullOrWhiteSpace(tab) ? "history" : tab.Trim().ToLowerInvariant());
					await using ServerBD db = ServerDb.OpenMain();
					Characters ch = await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(db.Characters.Where((Characters c) => !c.IsDelete && c.Uuid == uuid));
					if (ch == null)
					{
						return;
					}
					string name = (ch.Firstname + "_" + ch.Lastname).Replace('_', ' ');
					int wanted = DatabaseSearchHelper.ParseWantedLevel(ch.Wanted);
					bool flag = await NeptuneEvo.Fractions.EternalFactions.CriminalRecord.Repository.HasActiveAsync(ch.Uuid);
					object profile = new
					{
						name = name.Replace('_', ' '),
						uid = ch.Uuid.ToString(),
						phone = ((ch.Sim > 0) ? ch.Sim.ToString() : "—"),
						search = ((wanted > 0) ? $"{wanted}★" : "Нет"),
						conviction = (flag ? "Есть судимость" : "Нет судимости"),
						record = (flag ? "Есть судимость" : "Нет судимости")
					};
					List<object> rows = new List<object>();
					switch (tab)
					{
					case "arrests":
						rows = await DatabaseSearchHelper.SearchArrestsForPlayerAsync(db, ch.Uuid, 80);
						break;
					case "fines":
						rows = await DatabaseSearchHelper.SearchFinesForPlayerAsync(db, ch.Uuid, 80);
						break;
					default:
						rows = await DatabaseSearchHelper.SearchPlayerHistoryPublicAsync(db, ch.Uuid, 80);
						break;
					case "record":
						break;
					}
					if (tab == "record")
					{
						List<CRecords> list = await LinqToDBAsyncCompatibility.ToListAsync((from r in db.CRecord
							where r.Uuid == ch.Uuid && r.ExpiresAt > DateTime.Now
							orderby r.CreatedAt descending
							select r).Take(80));
						if (list.Count > 0)
						{
							rows = ((IEnumerable<CRecords>)list).Select((Func<CRecords, object>)((CRecords r) => new
							{
								reason = r.Reason,
								expiresAt = r.ExpiresAt.ToString("dd.MM.yyyy"),
								date = r.CreatedAt.ToString("dd.MM.yyyy HH:mm")
							})).ToList();
							profile = new
							{
								name = name.Replace('_', ' '),
								uid = ch.Uuid.ToString(),
								phone = ((ch.Sim > 0) ? ch.Sim.ToString() : "—"),
								search = ((wanted > 0) ? $"{wanted}★" : "Нет"),
								conviction = "Есть судимость",
								record = "Есть судимость"
							};
						}
					}
					ClientEvents.client_org_main_databasePlayerInit(player, JsonConvert.SerializeObject(new DatabaseSearchPayload
					{
						Tab = tab,
						Profile = profile,
						Rows = rows
					}));
				}
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "LoadPlayerCardAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Table\\Modules\\DatabaseSearchHelper.cs", 1237) != TaskQueueAdmitResult.Accepted)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
		}
	}
}
