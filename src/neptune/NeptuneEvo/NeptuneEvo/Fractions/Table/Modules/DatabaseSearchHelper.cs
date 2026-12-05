using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Database;
using LinqToDB;
using LinqToDB.Data;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.CustomEvents.Generated.Payloads;
using NeptuneEvo.Debugs;
using NeptuneEvo.Fractions.EternalFactions.CriminalRecord;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Handles;
using NeptuneEvo.Houses;
using NeptuneEvo.Organizations;
using NeptuneEvo.Table.Models.Payloads.Outbound;
using NeptuneEvo.Table.Modules;
using NeptuneEvo.Utils.Sync;
using NeptuneEvo.VehicleData.Models;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Fractions.Table.Modules;

public static class DatabaseSearchHelper
{
	private class TicketLogDto
	{
		public int AutoId { get; set; }

		public DateTime Time { get; set; }

		public int Player { get; set; }

		public int Target { get; set; }

		public int Sum { get; set; }

		public string? Reason { get; set; }

		public string? Pnick { get; set; }

		public string? Tnick { get; set; }
	}

	private static readonly nLog Log = new nLog("DatabaseSearchHelper");

	private const int MaxRows = 30;

	public const int PlayerCardMaxRows = 80;

	public static void SearchAsync(ExtPlayer player, string query, string tab)
	{
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			try
			{
				string normalizedQuery = (query ?? "").Trim();
				string normalizedTab = (string.IsNullOrWhiteSpace(tab) ? "players" : tab.Trim().ToLowerInvariant());
				List<object> rows = await BuildRowsAsync(player, normalizedQuery, normalizedTab);
				DatabaseSearchCache.SetRows(player, rows, normalizedTab);
				ClientEvents.client_frac_main_databaseInit(player, JsonConvert.SerializeObject(new
				{
					tab = normalizedTab,
					query = normalizedQuery,
					rows = rows
				}));
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
				try
				{
					string tab2 = (string.IsNullOrWhiteSpace(tab) ? "players" : tab.Trim().ToLowerInvariant());
					ClientEvents.client_frac_main_databaseInit(player, JsonConvert.SerializeObject(new
					{
						tab = tab2,
						query = (query ?? "").Trim(),
						rows = Array.Empty<object>()
					}));
				}
				catch (Exception e2)
				{
					NeptuneEvo.Debugs.Repository.Exception(e2);
				}
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "SearchAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Table\\Modules\\DatabaseSearchHelper.cs", 46) != TaskQueueAdmitResult.Accepted)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
		}
	}

	public static void LoadPlayerCardAsync(ExtPlayer player, string uidRaw, string tab, string clientEventName = "client.frac.main.databasePlayerInit")
	{
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 9;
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
					string name = ch.Firstname + "_" + ch.Lastname;
					int wanted = ParseWantedLevel(ch.Wanted);
					bool hasConviction = await NeptuneEvo.Fractions.EternalFactions.CriminalRecord.Repository.HasActiveAsync(ch.Uuid);
					int convictionCount = await LinqToDBAsyncCompatibility.CountAsync(db.CRecord.Where((CRecords r) => r.Uuid == ch.Uuid && r.ExpiresAt > DateTime.Now));
					object profile = await BuildPlayerCardProfileAsync(db, ch, name, wanted, hasConviction, convictionCount);
					List<object> rows = new List<object>();
					switch (tab)
					{
					case "arrests":
						rows = await SearchArrestsAsync(db, ch.Uuid.ToString(), 80);
						break;
					case "fines":
					case "tickets":
						tab = "fines";
						rows = await SearchFinesAsync(db, ch.Uuid.ToString(), 80);
						break;
					case "record":
					case "criminal-record":
						tab = "record";
						break;
					default:
						tab = "history";
						rows = await SearchPlayerHistoryAsync(db, ch.Uuid, 80);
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
								id = r.Id,
								reason = r.Reason,
								expiresAt = r.ExpiresAt.ToString("dd.MM.yyyy"),
								date = r.CreatedAt.ToString("dd.MM.yyyy HH:mm")
							})).ToList();
						}
						profile = await BuildPlayerCardProfileAsync(db, ch, name, wanted, hasConviction: true, list.Count);
					}
					Trigger.ClientEvent(player, clientEventName, JsonConvert.SerializeObject(new DatabaseSearchPayload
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
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "LoadPlayerCardAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Table\\Modules\\DatabaseSearchHelper.cs", 89) != TaskQueueAdmitResult.Accepted)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
		}
	}

	private static async Task<object> BuildPlayerCardProfileAsync(ServerBD db, Characters ch, string name, int wanted, bool hasConviction, int convictionCount)
	{
		ExtPlayer playerByUUID = Main.GetPlayerByUUID(ch.Uuid);
		bool online = playerByUUID != null;
		int onlinePlayerId = ((playerByUUID != null) ? playerByUUID.Value : 0);
		string text = ((!online) ? (await ResolveLastVisitAsync(db, ch.Uuid)) : null);
		string lastVisit = text;
		string text2 = await ResolveOrgLabelAsync(db, ch.Uuid);
		if (text2 == "—")
		{
			text2 = null;
		}
		House house = (from h in HouseManager.GetOwnedHouses(ch.Uuid)
			orderby h.ID
			select h).FirstOrDefault();
		int autoFines = Enumerable.Count(Ticket.VehicleTickets, (VehicleTicket vt) => vt.HolderAutoId == ch.Uuid);
		return new
		{
			name = name,
			login = name,
			uid = ch.Uuid.ToString(),
			phone = ((ch.Sim > 0) ? ch.Sim.ToString() : "—"),
			phoneNumber = ((ch.Sim > 0) ? ch.Sim.ToString() : "—"),
			search = ((wanted > 0) ? $"{wanted}★" : "Нет"),
			conviction = (hasConviction ? "Есть" : "Нет"),
			record = (hasConviction ? "Есть" : "Нет"),
			criminalRecords = (hasConviction ? "Есть" : "Нет"),
			criminalRecordsLogCount = convictionCount,
			firstName = (ch.Firstname ?? ""),
			lastName = (ch.Lastname ?? ""),
			wantedLevel = wanted,
			arrests = (ch.Arrest?.ToString() ?? "0"),
			org = (text2 ?? "Не состоит"),
			organization = (text2 ?? "Не состоит"),
			online = (online ? ((object)onlinePlayerId) : ((object)false)),
			onlineId = onlinePlayerId,
			lastVisit = (lastVisit ?? "—"),
			autoFines = autoFines,
			houseId = (house?.ID ?? 0),
			houseX = (house?.Position.X ?? 0f),
			houseY = (house?.Position.Y ?? 0f),
			apartmentId = 0,
			apartmentX = 0f,
			apartmentY = 0f
		};
	}

	public static async Task<List<object>> BuildRowsAsync(ExtPlayer viewer, string query, string tab)
	{
		query = (query ?? "").Trim();
		tab = (string.IsNullOrWhiteSpace(tab) ? "players" : tab.Trim().ToLowerInvariant());
		List<object> result;
		await using (ServerBD db = ServerDb.OpenMain())
		{
			List<object> rows;
			if (tab == "wanted")
			{
				rows = await SearchWantedAsync(db, viewer, query);
			}
			else if (tab == "fines")
			{
				rows = await FinesRowsBuilder.BuildRecentRowsAsync(db, 0, string.IsNullOrWhiteSpace(query) ? null : query);
			}
			else
			{
				rows = (string.IsNullOrWhiteSpace(query) ? (tab switch
				{
					"wanted" => await SearchWantedAsync(db, viewer, query), 
					"arrests" => await SearchRecentArrestsAsync(db), 
					"players" => await SearchRecentPlayersAsync(db), 
					"vehicles" => await SearchRecentVehiclesAsync(db), 
					_ => new List<object>(), 
				}) : (tab switch
				{
					"vehicles" => await SearchVehiclesAsync(db, query), 
					"arrests" => await SearchArrestsAsync(db, query), 
					_ => await SearchPlayersAsync(db, query), 
				}));
			}
			result = TagDbListRows(rows, tab);
		}
		return result;
	}

	private static List<object> TagDbListRows(List<object> rows, string tab)
	{
		if (rows == null || rows.Count == 0)
		{
			return new List<object>();
		}
		List<object> list = new List<object>(rows.Count);
		foreach (object row in rows)
		{
			list.Add(TagDbListRow(row, tab));
		}
		return list;
	}

	private static ClientpolicecomputerDbListA0Item TagDbListRow(object row, string tab)
	{
		ClientpolicecomputerDbListA0Item? obj = EventJson.From<ClientpolicecomputerDbListA0Item>(row) ?? new ClientpolicecomputerDbListA0Item();
		obj.kind = tab;
		return obj;
	}

	private static async Task<List<object>> SearchWantedAsync(ServerBD db, ExtPlayer viewer, string query)
	{
		int trackerUuid = viewer?.GetUUID() ?? 0;
		List<(int level, bool online, object row)> rows = new List<(int, bool, object)>();
		HashSet<int> onlineUuids = new HashSet<int>();
		query = (query ?? "").Trim();
		foreach (ExtPlayer player in NeptuneEvo.Character.Repository.GetPlayers())
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				continue;
			}
			int num = characterData.WantedLVL?.Level ?? 0;
			if (num > 0)
			{
				onlineUuids.Add(characterData.UUID);
				string text = characterData.FirstName + "_" + characterData.LastName;
				WantedLevel wantedLVL = characterData.WantedLVL;
				if (MatchesWantedQuery(text, characterData.UUID, query))
				{
					rows.Add((num, true, new
					{
						name = text.Replace('_', ' '),
						uid = characterData.UUID.ToString(),
						stars = $"{num}★",
						reason = (wantedLVL?.Reason ?? "—"),
						date = (wantedLVL?.Date.ToString("dd.MM.yyyy") ?? "—"),
						online = "Да",
						canTrack = true,
						isTracking = WantedTrackingService.IsTracking(trackerUuid, characterData.UUID)
					}));
				}
			}
		}
		foreach (Characters item in await LinqToDBAsyncCompatibility.ToListAsync(db.Characters.Where((Characters c) => !c.IsDelete && c.Wanted != null && c.Wanted != "" && c.Wanted != "null").Take(500)))
		{
			if (onlineUuids.Contains(item.Uuid))
			{
				continue;
			}
			int num2 = ParseWantedLevel(item.Wanted);
			if (num2 > 0)
			{
				string text2 = item.Firstname + "_" + item.Lastname;
				if (MatchesWantedQuery(text2, item.Uuid, query))
				{
					WantedLevel wantedLevel = CharacterJsonCodec.DeserializeWanted(item.Wanted);
					rows.Add((num2, false, new
					{
						name = text2.Replace('_', ' '),
						uid = item.Uuid.ToString(),
						stars = $"{num2}★",
						reason = (wantedLevel?.Reason ?? "—"),
						date = (wantedLevel?.Date.ToString("dd.MM.yyyy") ?? "—"),
						online = "Нет",
						canTrack = false,
						isTracking = false
					}));
				}
			}
		}
		return (from r in (from r in rows
				orderby r.online descending, r.level descending
				select r).Take(30)
			select r.row).ToList();
	}

	private static bool MatchesWantedQuery(string name, int uuid, string query)
	{
		if (string.IsNullOrWhiteSpace(query))
		{
			return true;
		}
		if (int.TryParse(query, out var result))
		{
			return uuid == result;
		}
		string value = query.ToLower().Replace(' ', '_');
		if (!name.ToLower().Contains(value))
		{
			return uuid.ToString().Contains(query);
		}
		return true;
	}

	private static async Task<List<object>> SearchPlayersAsync(ServerBD db, string query)
	{
		List<object> rows = new List<object>();
		List<Characters> list;
		if (int.TryParse(query, out var uuidQuery))
		{
			list = await LinqToDBAsyncCompatibility.ToListAsync(db.Characters.Where((Characters c) => !c.IsDelete && c.Uuid == uuidQuery).Take(30));
		}
		else
		{
			string q = query.ToLowerInvariant().Replace('_', ' ').Trim();
			string[] array = q.Split(new char[1] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
			if (array.Length >= 2)
			{
				string fn = array[0];
				string ln = array[^1];
				list = await LinqToDBAsyncCompatibility.ToListAsync((from c in db.Characters
					where !c.IsDelete && c.Firstname != null && c.Lastname != null && c.Firstname.ToLower().Contains(fn) && c.Lastname.ToLower().Contains(ln)
					orderby c.Uuid descending
					select c).Take(30));
			}
			else
			{
				string qUnderscore = query.ToLowerInvariant().Trim();
				list = await LinqToDBAsyncCompatibility.ToListAsync((from c in db.Characters
					where !c.IsDelete && ((c.Firstname != null && c.Firstname.ToLower().Contains(q)) || (c.Lastname != null && c.Lastname.ToLower().Contains(q)) || string.Concat((c.Firstname ?? "") + " ", c.Lastname ?? "").ToLower().Contains(q) || string.Concat((c.Firstname ?? "") + "_", c.Lastname ?? "").ToLower().Contains(qUnderscore))
					orderby c.Uuid descending
					select c).Take(30));
			}
		}
		foreach (Characters item in list)
		{
			List<object> list2 = rows;
			list2.Add(await MapCitizenRowAsync(db, item));
		}
		return rows;
	}

	private static async Task<object> MapCitizenRowAsync(ServerBD db, Characters ch)
	{
		string name = (ch.Firstname + "_" + ch.Lastname).Replace("__", "_");
		string org = await ResolveOrgLabelAsync(db, ch.Uuid);
		int wanted = ParseWantedLevel(ch.Wanted);
		bool online = Main.GetPlayerByUUID(ch.Uuid) != null;
		bool hasConviction = await NeptuneEvo.Fractions.EternalFactions.CriminalRecord.Repository.HasActiveAsync(ch.Uuid);
		string text = ((!online) ? (await ResolveLastVisitAsync(db, ch.Uuid)) : null);
		string text2 = text;
		return new
		{
			name = name,
			uid = ch.Uuid.ToString(),
			org = org,
			phone = ((ch.Sim > 0) ? ch.Sim.ToString() : "—"),
			search = ((wanted > 0) ? $"{wanted}★" : "Нет"),
			wantedLevel = wanted,
			arrests = (ch.Arrest?.ToString() ?? "0"),
			conviction = (hasConviction ? "Да" : "Нет"),
			online = online,
			lastVisit = (text2 ?? "—")
		};
	}

	private static async Task<string> ResolveLastVisitAsync(ServerBD db, int uuid)
	{
		FractionMemberData fractionMemberData = Manager.GetFractionMemberData(uuid);
		if (fractionMemberData != null && fractionMemberData.LastLoginDate > DateTime.MinValue)
		{
			return fractionMemberData.LastLoginDate.ToString("dd.MM.yyyy HH:mm");
		}
		Fracranks fracranks = await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(db.Fracranks.Where((Fracranks f) => f.Uuid == uuid));
		if (fracranks != null && fracranks.LastLoginDate > DateTime.MinValue)
		{
			return fracranks.LastLoginDate.ToString("dd.MM.yyyy HH:mm");
		}
		Orgranks orgranks = await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(db.Orgranks.Where((Orgranks o) => o.Uuid == uuid));
		if (orgranks != null && orgranks.LastLoginDate.HasValue && orgranks.LastLoginDate.Value > DateTime.MinValue)
		{
			return orgranks.LastLoginDate.Value.ToString("dd.MM.yyyy HH:mm");
		}
		return "—";
	}

	private static async Task<string> ResolveOrgLabelAsync(ServerBD db, int uuid)
	{
		List<string> labels = new List<string>();
		Fracranks fracranks = await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(db.Fracranks.Where((Fracranks f) => f.Uuid == uuid));
		if (fracranks != null)
		{
			string shortName = Manager.GetShortName(fracranks.Id);
			labels.Add(string.IsNullOrWhiteSpace(shortName) ? fracranks.Id.ToString() : shortName);
		}
		Orgranks orgranks = await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(db.Orgranks.Where((Orgranks o) => o.Uuid == uuid));
		if (orgranks != null)
		{
			labels.Add(NeptuneEvo.Organizations.Manager.GetOrganizationData(orgranks.Id)?.Name ?? orgranks.Id.ToString());
		}
		return (labels.Count > 0) ? string.Join(", ", labels) : "—";
	}

	public static int ParseWantedLevel(string wantedJson)
	{
		return CharacterJsonCodec.DeserializeWanted(wantedJson)?.Level ?? 0;
	}

	public static string FormatCharacterName(string first, string last)
	{
		string text = (first ?? "").Trim();
		string text2 = (last ?? "").Trim();
		if (text.Length == 0 && text2.Length == 0)
		{
			return "—";
		}
		if (text2.Length == 0)
		{
			return text;
		}
		if (text.Length == 0)
		{
			return text2;
		}
		return text + " " + text2;
	}

	public static string FormatStoredNick(string? nick)
	{
		if (string.IsNullOrWhiteSpace(nick))
		{
			return "—";
		}
		string text = nick.Trim();
		if (text.Contains('_'))
		{
			return text.Replace('_', ' ');
		}
		if (text.Contains(' '))
		{
			return text;
		}
		return Regex.Replace(text, "(?<=[a-zа-яё])(?=[A-ZА-ЯЁ])|(?<=[A-ZА-ЯЁ])(?=[A-ZА-ЯЁ][a-zа-яё])", " ").Trim();
	}

	public static async Task<Dictionary<int, string>> ResolveCharacterNamesAsync(ServerBD db, IEnumerable<int> uuids)
	{
		List<int> ids = uuids.Where((int id) => id > 0).Distinct().ToList();
		if (ids.Count == 0)
		{
			return new Dictionary<int, string>();
		}
		return (await LinqToDBAsyncCompatibility.ToListAsync(from c in db.Characters
			where !c.IsDelete && ids.Contains(c.Uuid)
			select new { c.Uuid, c.Firstname, c.Lastname })).ToDictionary(c => c.Uuid, c => FormatCharacterName(c.Firstname, c.Lastname));
	}

	public static string ResolveNick(IReadOnlyDictionary<int, string>? nameByUuid, int uuid, string? fallbackNick)
	{
		if (uuid > 0 && nameByUuid != null && nameByUuid.TryGetValue(uuid, out string value) && !string.IsNullOrWhiteSpace(value) && value != "—")
		{
			return value;
		}
		return FormatStoredNick(fallbackNick);
	}

	private static object MapVehicleRow(Vehicles v)
	{
		string text = "—";
		if (v.OwnerUuid > 0 && Main.PlayerNames.TryGetValue(v.OwnerUuid, out string value) && !string.IsNullOrWhiteSpace(value))
		{
			text = value.Trim();
		}
		string model = (string.IsNullOrWhiteSpace(v.Model) ? "—" : v.Model.Trim());
		string number = (string.IsNullOrWhiteSpace(v.Number) ? "—" : v.Number.Trim());
		string color = ResolveVehicleColor(v.Components);
		return new
		{
			name = text,
			login = text,
			model = model,
			number = number,
			color = color
		};
	}

	private static string ResolveVehicleColor(string componentsJson)
	{
		if (string.IsNullOrWhiteSpace(componentsJson))
		{
			return "—";
		}
		try
		{
			VehicleCustomization vehicleCustomization = JsonConvert.DeserializeObject<VehicleCustomization>(componentsJson);
			if (vehicleCustomization != null)
			{
				_ = vehicleCustomization.PrimColor;
				if (0 == 0)
				{
					string colorName = Selecting.GetColorName(vehicleCustomization.PrimColor);
					return string.IsNullOrWhiteSpace(colorName) ? "—" : colorName;
				}
			}
			return "—";
		}
		catch
		{
			return "—";
		}
	}

	private static async Task<List<object>> SearchVehiclesAsync(ServerBD db, string query)
	{
		List<object> rows = new List<object>();
		string q = query.ToLower();
		int? queryUuid = null;
		string key = query.Replace(' ', '_');
		int result;
		if (Main.PlayerUUIDs.TryGetValue(key, out var value) && value > 0)
		{
			queryUuid = value;
		}
		else if (int.TryParse(query, out result) && result > 0)
		{
			queryUuid = result;
		}
		foreach (Vehicles item in await LinqToDBAsyncCompatibility.ToListAsync((from v in db.Vehicles
			where v.Number.ToLower().Contains(q) || v.Model.ToLower().Contains(q) || (((int?)queryUuid).HasValue && v.OwnerUuid == ((int?)queryUuid).Value)
			orderby v.AutoId descending
			select v).Take(30)))
		{
			rows.Add(MapVehicleRow(item));
		}
		lock (SharedSyncLocks.PoliceStateLock)
		{
			foreach (KeyValuePair<string, (string, string)> wantedVehicle in Police.WantedVehicles)
			{
				if (wantedVehicle.Key.Contains(query, StringComparison.OrdinalIgnoreCase))
				{
					if (rows.Count >= 30)
					{
						break;
					}
					rows.Add(new
					{
						name = "—",
						login = "—",
						model = (wantedVehicle.Value.Item1 ?? wantedVehicle.Value.Item2 ?? "—"),
						number = wantedVehicle.Key,
						color = "—"
					});
				}
			}
		}
		return rows.Take(30).ToList();
	}

	private static async Task<List<object>> SearchRecentPlayersAsync(ServerBD db)
	{
		List<object> rows = new List<object>();
		foreach (Characters item in await LinqToDBAsyncCompatibility.ToListAsync((from c in db.Characters
			where !c.IsDelete
			orderby c.Uuid descending
			select c).Take(30)))
		{
			List<object> list = rows;
			list.Add(await MapCitizenRowAsync(db, item));
		}
		return rows;
	}

	private static async Task<List<object>> SearchRecentVehiclesAsync(ServerBD db)
	{
		List<object> rows = new List<object>();
		foreach (Vehicles item in await LinqToDBAsyncCompatibility.ToListAsync(db.Vehicles.OrderBy((Vehicles v) => v.Number).Take(30)))
		{
			rows.Add(MapVehicleRow(item));
		}
		return rows;
	}

	private static async Task<List<object>> SearchRecentFinesAsync(ServerBD db)
	{
		List<object> rows = new List<object>();
		List<TicketLogDto> ticketLogs = new List<TicketLogDto>();
		try
		{
			ticketLogs = await db.QueryToListAsync<TicketLogDto>("SELECT id AS AutoId, time AS Time, player AS Player, target AS Target,\n                             sum AS Sum, reason AS Reason, pnick AS Pnick, tnick AS Tnick\n                      FROM " + FractionLogTables.TicketLog + "\n                      ORDER BY time DESC LIMIT @limit", new DataParameter("@limit", 30));
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
		Dictionary<int, string> nameByUuid = await ResolveCharacterNamesAsync(db, ticketLogs.SelectMany((TicketLogDto l) => new int[2] { l.Player, l.Target }));
		foreach (TicketLogDto item in ticketLogs)
		{
			rows.Add(FinesRowsBuilder.MapTicketLog(new TicketLogRow
			{
				AutoId = item.AutoId,
				Time = item.Time,
				Player = item.Player,
				Target = item.Target,
				Sum = item.Sum,
				Reason = item.Reason,
				Pnick = item.Pnick,
				Tnick = item.Tnick
			}, nameByUuid));
		}
		if (rows.Count == 0)
		{
			List<Fractionlogs> fracLogs = await LinqToDBAsyncCompatibility.ToListAsync((from v in db.Fractionlogs
				where v.Type == 7
				orderby v.AutoId descending
				select v).Take(30));
			Dictionary<int, string> nameByUuid2 = await ResolveCharacterNamesAsync(db, fracLogs.Select((Fractionlogs l) => l.Uuid));
			foreach (Fractionlogs item2 in fracLogs)
			{
				string text = FinesRowsBuilder.ParseSumFromText(item2.Text);
				object obj = "—";
				if (text != null && long.TryParse(text, out var result))
				{
					obj = result;
				}
				else if (text != null)
				{
					obj = text;
				}
				string login = ResolveNick(nameByUuid2, item2.Uuid, item2.Name);
				rows.Add(new
				{
					login = login,
					memberUid = item2.Uuid.ToString(),
					employeeRank = "—",
					byLogin = "—",
					byUid = "—",
					comment = (item2.Text ?? "—"),
					amount = obj,
					date = item2.Time.ToString("dd.MM.yyyy HH:mm"),
					name = "—",
					uid = "—",
					sum = obj,
					reason = (item2.Text ?? "—")
				});
			}
		}
		return rows;
	}

	private static async Task<List<object>> SearchRecentArrestsAsync(ServerBD db)
	{
		new List<object>();
		List<ArrestLogDto> logs = new List<ArrestLogDto>();
		try
		{
			logs = await db.QueryToListAsync<ArrestLogDto>("SELECT id AS AutoId, time AS Time, player AS Player, target AS Target,\n                             reason AS Reason, stars AS Stars, pnick AS Pnick, tnick AS Tnick\n                      FROM " + FractionLogTables.ArrestLog + "\n                      ORDER BY time DESC LIMIT @limit", new DataParameter("@limit", 30));
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
		return await MapArrestLogsToRowsAsync(db, logs);
	}

	private static string FormatArrestMinutes(int stars)
	{
		if (stars <= 0)
		{
			return "—";
		}
		int num = ((stars >= 5) ? 3600 : (stars * 10 * 60));
		int num2 = Math.Max(1, num / 60);
		return $"{num2} мин";
	}

	private static string FormatArrestBail(int stars)
	{
		if (stars <= 0)
		{
			return "—";
		}
		return (stars * 1000).ToString();
	}

	private static string PreferUnderscoreNick(string? storedNick, IReadOnlyDictionary<int, string>? nameByUuid, int uuid)
	{
		if (!string.IsNullOrWhiteSpace(storedNick))
		{
			return storedNick.Trim().Replace(' ', '_');
		}
		if (uuid > 0 && nameByUuid != null && nameByUuid.TryGetValue(uuid, out string value) && !string.IsNullOrWhiteSpace(value) && value != "—")
		{
			return value.Trim().Replace(' ', '_');
		}
		return "—";
	}

	private static async Task<List<object>> MapArrestLogsToRowsAsync(ServerBD db, List<ArrestLogDto> logs)
	{
		Dictionary<int, string> nameByUuid = await ResolveCharacterNamesAsync(db, logs.SelectMany((ArrestLogDto l) => new int[2] { l.Player, l.Target }));
		List<object> rows = new List<object>();
		foreach (ArrestLogDto log in logs)
		{
			string employeeOrg = "—";
			Fracranks fracranks = await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(db.Fracranks.Where((Fracranks f) => f.Uuid == log.Player));
			if (fracranks != null)
			{
				string shortName = Manager.GetShortName(fracranks.Id);
				employeeOrg = (string.IsNullOrWhiteSpace(shortName) ? fracranks.Id.ToString() : shortName);
			}
			rows.Add(new
			{
				number = log.AutoId.ToString(),
				employeeOrg = employeeOrg,
				memberName = PreferUnderscoreNick(log.Pnick, nameByUuid, log.Player),
				intruderName = PreferUnderscoreNick(log.Tnick, nameByUuid, log.Target),
				reason = (string.IsNullOrWhiteSpace(log.Reason) ? "—" : log.Reason),
				intruderTime = FormatArrestMinutes(log.Stars),
				intruderBail = FormatArrestBail(log.Stars),
				bail = FormatArrestBail(log.Stars),
				date = log.Time.ToString("dd.MM.yyyy")
			});
		}
		return rows;
	}

	private static async Task<List<object>> SearchArrestsAsync(ServerBD db, string query, int limit = 30)
	{
		new List<object>();
		string value = "%" + query + "%";
		List<ArrestLogDto> logs = new List<ArrestLogDto>();
		try
		{
			logs = ((!int.TryParse(query, out var result)) ? (await db.QueryToListAsync<ArrestLogDto>("SELECT id AS AutoId, time AS Time, player AS Player, target AS Target,\n                                 reason AS Reason, stars AS Stars, pnick AS Pnick, tnick AS Tnick\n                          FROM " + FractionLogTables.ArrestLog + "\n                          WHERE tnick LIKE @pattern OR pnick LIKE @pattern OR reason LIKE @pattern\n                          ORDER BY time DESC LIMIT @limit", new DataParameter[2]
			{
				new DataParameter("@pattern", value),
				new DataParameter("@limit", limit)
			})) : (await db.QueryToListAsync<ArrestLogDto>("SELECT id AS AutoId, time AS Time, player AS Player, target AS Target,\n                                 reason AS Reason, stars AS Stars, pnick AS Pnick, tnick AS Tnick\n                          FROM " + FractionLogTables.ArrestLog + "\n                          WHERE target = @uuid OR player = @uuid\n                          ORDER BY time DESC LIMIT @limit", new DataParameter[2]
			{
				new DataParameter("@uuid", result),
				new DataParameter("@limit", limit)
			})));
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
		List<object> rows = await MapArrestLogsToRowsAsync(db, logs);
		if (rows.Count == 0)
		{
			List<Fractionlogs> fracLogs = await LinqToDBAsyncCompatibility.ToListAsync((from v in db.Fractionlogs
				where v.Type == 8 && v.Text.ToLower().Contains(query.ToLower())
				orderby v.AutoId descending
				select v).Take(limit));
			Dictionary<int, string> nameByUuid = await ResolveCharacterNamesAsync(db, fracLogs.Select((Fractionlogs l) => l.Uuid));
			foreach (Fractionlogs item in fracLogs)
			{
				string shortName = Manager.GetShortName(item.Fraction);
				rows.Add(new
				{
					number = item.AutoId.ToString(),
					employeeOrg = (string.IsNullOrWhiteSpace(shortName) ? item.Fraction.ToString() : shortName),
					memberName = PreferUnderscoreNick(item.Name, nameByUuid, item.Uuid),
					intruderName = PreferUnderscoreNick(ExtractIntruderName(item.Text), null, 0),
					reason = (item.Text ?? "—"),
					intruderTime = "—",
					intruderBail = "—",
					bail = "—",
					date = item.Time.ToString("dd.MM.yyyy")
				});
			}
		}
		return rows;
	}

	private static async Task<List<object>> SearchFinesAsync(ServerBD db, string query, int limit = 30)
	{
		List<object> rows = new List<object>();
		string value = "%" + query + "%";
		List<TicketLogDto> ticketLogs = new List<TicketLogDto>();
		try
		{
			ticketLogs = await db.QueryToListAsync<TicketLogDto>("SELECT id AS AutoId, time AS Time, player AS Player, target AS Target,\n                             sum AS Sum, reason AS Reason, pnick AS Pnick, tnick AS Tnick\n                      FROM " + FractionLogTables.TicketLog + "\n                      WHERE tnick LIKE @pattern OR pnick LIKE @pattern OR reason LIKE @pattern\n                         OR CAST(target AS CHAR) LIKE @pattern\n                      ORDER BY time DESC LIMIT @limit", new DataParameter[2]
			{
				new DataParameter("@pattern", value),
				new DataParameter("@limit", limit)
			});
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
		Dictionary<int, string> nameByUuid = await ResolveCharacterNamesAsync(db, ticketLogs.SelectMany((TicketLogDto l) => new int[2] { l.Player, l.Target }));
		foreach (TicketLogDto item in ticketLogs)
		{
			rows.Add(FinesRowsBuilder.MapTicketLog(new TicketLogRow
			{
				AutoId = item.AutoId,
				Time = item.Time,
				Player = item.Player,
				Target = item.Target,
				Sum = item.Sum,
				Reason = item.Reason,
				Pnick = item.Pnick,
				Tnick = item.Tnick
			}, nameByUuid));
		}
		if (rows.Count == 0)
		{
			List<Fractionlogs> fracLogs = await LinqToDBAsyncCompatibility.ToListAsync((from v in db.Fractionlogs
				where v.Type == 7 && v.Text.ToLower().Contains(query.ToLower())
				orderby v.AutoId descending
				select v).Take(limit));
			Dictionary<int, string> nameByUuid2 = await ResolveCharacterNamesAsync(db, fracLogs.Select((Fractionlogs l) => l.Uuid));
			foreach (Fractionlogs item2 in fracLogs)
			{
				string text = FinesRowsBuilder.ParseSumFromText(item2.Text);
				object obj = "—";
				if (text != null && long.TryParse(text, out var result))
				{
					obj = result;
				}
				else if (text != null)
				{
					obj = text;
				}
				string login = ResolveNick(nameByUuid2, item2.Uuid, item2.Name);
				rows.Add(new
				{
					login = login,
					memberUid = item2.Uuid.ToString(),
					employeeRank = "—",
					byLogin = "—",
					byUid = "—",
					comment = (item2.Text ?? "—"),
					amount = obj,
					date = item2.Time.ToString("dd.MM.yyyy HH:mm"),
					name = "—",
					uid = "—",
					sum = obj,
					reason = (item2.Text ?? "—")
				});
			}
		}
		return rows;
	}

	private static async Task<List<object>> SearchPlayerHistoryAsync(ServerBD db, int uuid, int limit = 30)
	{
		List<(DateTime Time, object Row)> entries = new List<(DateTime, object)>();
		try
		{
			List<ArrestLogDto> arrests = await db.QueryToListAsync<ArrestLogDto>("SELECT id AS AutoId, time AS Time, player AS Player, target AS Target,\n                             reason AS Reason, stars AS Stars, pnick AS Pnick, tnick AS Tnick\n                      FROM " + FractionLogTables.ArrestLog + "\n                      WHERE target = @uuid\n                      ORDER BY time DESC LIMIT @limit", new DataParameter[2]
			{
				new DataParameter("@uuid", uuid),
				new DataParameter("@limit", limit)
			});
			Dictionary<int, string> arrestNames = await ResolveCharacterNamesAsync(db, arrests.SelectMany((ArrestLogDto l) => new int[2] { l.Player, l.Target }));
			foreach (ArrestLogDto log in arrests)
			{
				string employeeOrg = "—";
				string employeeRank = "—";
				Fracranks fracranks = await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(db.Fracranks.Where((Fracranks f) => f.Uuid == log.Player));
				if (fracranks != null)
				{
					string shortName = Manager.GetShortName(fracranks.Id);
					employeeOrg = (string.IsNullOrWhiteSpace(shortName) ? fracranks.Id.ToString() : shortName);
					employeeRank = fracranks.Rank.ToString();
				}
				entries.Add((log.Time, new
				{
					author = ResolveNick(arrestNames, log.Player, log.Pnick),
					employeeName = PreferUnderscoreNick(log.Pnick, arrestNames, log.Player),
					employeeId = ((log.Player > 0) ? log.Player.ToString() : "—"),
					employeeOrg = employeeOrg,
					employeeRank = employeeRank,
					wantedLevel = log.Stars,
					action = "Арест: " + (log.Reason ?? "—"),
					reason = (log.Reason ?? "—"),
					comment = (log.Reason ?? "—"),
					date = log.Time.ToString("dd.MM.yyyy HH:mm"),
					rank = employeeOrg
				}));
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
		try
		{
			List<TicketLogDto> tickets = await db.QueryToListAsync<TicketLogDto>("SELECT id AS AutoId, time AS Time, player AS Player, target AS Target,\n                             sum AS Sum, reason AS Reason, pnick AS Pnick, tnick AS Tnick\n                      FROM " + FractionLogTables.TicketLog + "\n                      WHERE target = @uuid\n                      ORDER BY time DESC LIMIT @limit", new DataParameter[2]
			{
				new DataParameter("@uuid", uuid),
				new DataParameter("@limit", limit)
			});
			Dictionary<int, string> arrestNames = await ResolveCharacterNamesAsync(db, tickets.SelectMany((TicketLogDto l) => new int[2] { l.Player, l.Target }));
			foreach (TicketLogDto log2 in tickets)
			{
				string employeeRank = "—";
				string employeeOrg = "—";
				Fracranks fracranks2 = await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(db.Fracranks.Where((Fracranks f) => f.Uuid == log2.Player));
				if (fracranks2 != null)
				{
					string shortName2 = Manager.GetShortName(fracranks2.Id);
					employeeRank = (string.IsNullOrWhiteSpace(shortName2) ? fracranks2.Id.ToString() : shortName2);
					employeeOrg = fracranks2.Rank.ToString();
				}
				entries.Add((log2.Time, new
				{
					author = ResolveNick(arrestNames, log2.Player, log2.Pnick),
					employeeName = PreferUnderscoreNick(log2.Pnick, arrestNames, log2.Player),
					employeeId = ((log2.Player > 0) ? log2.Player.ToString() : "—"),
					employeeOrg = employeeRank,
					employeeRank = employeeOrg,
					wantedLevel = 0,
					action = string.Format("Штраф ${0:N0}: {1}", log2.Sum, log2.Reason ?? "—"),
					reason = (log2.Reason ?? "—"),
					comment = (log2.Reason ?? "—"),
					amount = log2.Sum,
					date = log2.Time.ToString("dd.MM.yyyy HH:mm"),
					rank = employeeRank
				}));
			}
		}
		catch (Exception e2)
		{
			NeptuneEvo.Debugs.Repository.Exception(e2);
		}
		List<Fractionlogs> fracLogs = await LinqToDBAsyncCompatibility.ToListAsync((from v in db.Fractionlogs
			where v.Uuid == uuid
			orderby v.AutoId descending
			select v).Take(limit));
		Dictionary<int, string> nameByUuid = await ResolveCharacterNamesAsync(db, fracLogs.Select((Fractionlogs l) => l.Uuid));
		foreach (Fractionlogs item in fracLogs)
		{
			string shortName3 = Manager.GetShortName(item.Fraction);
			entries.Add((item.Time, new
			{
				author = ResolveNick(nameByUuid, item.Uuid, item.Name),
				employeeName = PreferUnderscoreNick(item.Name, nameByUuid, item.Uuid),
				employeeId = ((item.Uuid > 0) ? item.Uuid.ToString() : "—"),
				employeeOrg = (string.IsNullOrWhiteSpace(shortName3) ? item.Fraction.ToString() : shortName3),
				employeeRank = "—",
				wantedLevel = 0,
				action = (item.Text ?? "—"),
				reason = (item.Text ?? "—"),
				comment = (item.Text ?? "—"),
				date = item.Time.ToString("dd.MM.yyyy HH:mm"),
				rank = (Manager.FractionNames.TryGetValue(item.Fraction, out string value) ? value : "—")
			}));
		}
		return (from tuple in entries.OrderByDescending(((DateTime Time, object Row) tuple) => tuple.Time).Take(limit)
			select tuple.Row).ToList();
	}

	public static Task<List<object>> SearchPlayerHistoryPublicAsync(ServerBD db, int uuid, int limit = 30)
	{
		return SearchPlayerHistoryAsync(db, uuid, limit);
	}

	public static Task<List<object>> SearchArrestsForPlayerAsync(ServerBD db, int uuid, int limit = 30)
	{
		return SearchArrestsAsync(db, uuid.ToString(), limit);
	}

	public static Task<List<object>> SearchFinesForPlayerAsync(ServerBD db, int uuid, int limit = 30)
	{
		return SearchFinesAsync(db, uuid.ToString(), limit);
	}

	public static async Task<bool> RemoveRecordAsync(int uuid, string tab, string recordIdRaw)
	{
		tab = (string.IsNullOrWhiteSpace(tab) ? "record" : tab.Trim().ToLowerInvariant());
		bool result;
		if (tab == "record" || tab == "conviction")
		{
			if (int.TryParse(recordIdRaw, out var recordId) && recordId > 0)
			{
				await using (ServerBD db = ServerDb.OpenMain())
				{
					result = await db.CRecord.Where((CRecords r) => r.Id == recordId && r.Uuid == uuid).DeleteAsync() > 0;
				}
				return result;
			}
			return await NeptuneEvo.Fractions.EternalFactions.CriminalRecord.Repository.ClearByUuidAsync(uuid) > 0;
		}
		if (!int.TryParse(recordIdRaw, out var result2) || result2 <= 0)
		{
			return false;
		}
		await using (ServerBD conn = ServerDb.OpenMain())
		{
			DataConnection dataContext = conn;
			try
			{
				switch (tab)
				{
				case "arrests":
				case "arrest":
					result = await dataContext.ExecuteAsync("DELETE FROM " + FractionLogTables.ArrestLog + "\n                           WHERE id = @id AND target = @uuid", new DataParameter("@id", result2), new DataParameter("@uuid", uuid)) > 0;
					goto end_IL_0384;
				case "fines":
				case "fine":
					result = await dataContext.ExecuteAsync("DELETE FROM " + FractionLogTables.TicketLog + "\n                           WHERE id = @id AND target = @uuid", new DataParameter("@id", result2), new DataParameter("@uuid", uuid)) > 0;
					goto end_IL_0384;
				}
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
			result = false;
			end_IL_0384:;
		}
		return result;
	}

	private static string ExtractIntruderName(string? text)
	{
		if (string.IsNullOrEmpty(text))
		{
			return "—";
		}
		Match match = Regex.Match(text, "КПЗ\\s+(.+?)\\s*\\(");
		if (!match.Success)
		{
			return FormatStoredNick(text);
		}
		return FormatStoredNick(match.Groups[1].Value);
	}

	private static string? ParseSumFromText(string text)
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
		if (!long.TryParse(match.Groups[1].Value.Replace(" ", "").Replace(",", ""), out var result))
		{
			return match.Groups[1].Value.Trim();
		}
		return result.ToString();
	}
}
