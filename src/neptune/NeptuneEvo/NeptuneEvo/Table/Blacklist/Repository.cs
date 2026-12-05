using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Database;
using LinqToDB;
using NeptuneEvo.Debugs;
using NeptuneEvo.Handles;
using NeptuneEvo.Table.Models;
using NeptuneEvo.Table.Models.Payloads.Outbound;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Table.Blacklist;

public static class Repository
{
	private const char ActorSep = '\u001f';

	private static readonly ConcurrentDictionary<long, List<BlacklistEntry>> ByOwner = new ConcurrentDictionary<long, List<BlacklistEntry>>();

	private static readonly ConcurrentDictionary<long, List<BlacklistLogEntry>> LogsByOwner = new ConcurrentDictionary<long, List<BlacklistLogEntry>>();

	private static readonly ConcurrentDictionary<long, bool> LoadedOwners = new ConcurrentDictionary<long, bool>();

	private static long Key(TableSideKind side, int ownerId)
	{
		return ((long)side << 32) | (uint)ownerId;
	}

	public static void LoadAsync(ExtPlayer player, TableSideKind side, int ownerId, string? query = null)
	{
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 1;
			try
			{
				await EnsureLoadedAsync(side, ownerId);
				string normalized = (query ?? "").Trim();
				List<object> list = ((!string.IsNullOrEmpty(normalized)) ? (await BuildSearchRowsAsync(side, ownerId, normalized)) : GetRows(side, ownerId));
				List<object> rows = list;
				Trigger.ClientEvent(player, TableSideEvents.BlacklistInit(side), JsonConvert.SerializeObject(new QueryRowsPayload
				{
					Query = normalized,
					Rows = rows
				}));
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "LoadAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Table\\Blacklist\\Repository.cs", 48) != TaskQueueAdmitResult.Accepted)
		{
			Main.Log.Write("Repository admit rejected");
		}
	}

	private static object ToListRow(BlacklistEntry e)
	{
		return new
		{
			name = e.Name,
			uid = e.Uid,
			enteredUid = e.Uid,
			madeName = (string.IsNullOrWhiteSpace(e.MadeName) ? "—" : e.MadeName),
			madeUid = (string.IsNullOrWhiteSpace(e.MadeUid) ? "—" : e.MadeUid),
			reason = e.Reason,
			comment = e.Reason,
			date = e.Date
		};
	}

	private static object ToLogRow(BlacklistLogEntry e)
	{
		return new
		{
			madeLogin = e.MadeLogin,
			madeName = e.MadeLogin,
			madeUid = e.MadeUid,
			action = NormalizeAction(e.Action),
			enteredUid = (string.IsNullOrWhiteSpace(e.TargetUid) ? "—" : e.TargetUid),
			uid = (string.IsNullOrWhiteSpace(e.TargetUid) ? "—" : e.TargetUid),
			reason = e.Reason,
			comment = e.Reason,
			date = e.Date
		};
	}

	private static string NormalizeAction(string? action)
	{
		if (string.IsNullOrWhiteSpace(action))
		{
			return "—";
		}
		string text = action;
		int num = action.IndexOf('|');
		if (num >= 0)
		{
			text = action.Substring(0, num);
		}
		if (text.Equals("added", StringComparison.OrdinalIgnoreCase) || text.Equals("Добавлен", StringComparison.OrdinalIgnoreCase) || text.Equals("Занёс", StringComparison.OrdinalIgnoreCase))
		{
			return "added";
		}
		if (text.Equals("removed", StringComparison.OrdinalIgnoreCase) || text.Equals("Удалён", StringComparison.OrdinalIgnoreCase) || text.Equals("Вынес", StringComparison.OrdinalIgnoreCase))
		{
			return "removed";
		}
		return text;
	}

	private static string ParseActionCode(string raw, out string targetUid)
	{
		targetUid = "—";
		if (string.IsNullOrWhiteSpace(raw))
		{
			return "added";
		}
		int num = raw.IndexOf('|');
		if (num >= 0)
		{
			targetUid = raw.Substring(num + 1);
			if (string.IsNullOrWhiteSpace(targetUid))
			{
				targetUid = "—";
			}
			return NormalizeAction(raw.Substring(0, num));
		}
		return NormalizeAction(raw);
	}

	private static void ParseActorRank(string rank, out string madeName, out string madeUid)
	{
		madeName = "—";
		madeUid = "—";
		if (string.IsNullOrWhiteSpace(rank) || rank == "—")
		{
			return;
		}
		int num = rank.IndexOf('\u001f');
		if (num >= 0)
		{
			madeName = rank.Substring(0, num);
			madeUid = rank.Substring(num + 1);
			if (string.IsNullOrWhiteSpace(madeName))
			{
				madeName = "—";
			}
			if (string.IsNullOrWhiteSpace(madeUid))
			{
				madeUid = "—";
			}
		}
	}

	private static string PackActorRank(string? madeName, string? madeUid)
	{
		return string.Format("{0}{1}{2}", Trim(madeName ?? "—", 48), '\u001f', Trim(madeUid ?? "—", 14));
	}

	private static async Task<List<object>> BuildSearchRowsAsync(TableSideKind side, int ownerId, string query)
	{
		await EnsureLoadedAsync(side, ownerId);
		string text = query.ToLowerInvariant();
		string field = "";
		int num = text.IndexOf('|');
		if (num > 0)
		{
			field = text.Substring(0, num);
			text = text.Substring(num + 1);
		}
		List<object> list = new List<object>();
		if (ByOwner.TryGetValue(Key(side, ownerId), out List<BlacklistEntry> value))
		{
			foreach (BlacklistEntry item in value)
			{
				if (RowMatches(field, text, new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
				{
					["name"] = item.Name ?? "",
					["enteredUid"] = item.Uid ?? "",
					["uid"] = item.Uid ?? "",
					["madeName"] = item.MadeName ?? "",
					["madeUid"] = item.MadeUid ?? "",
					["reason"] = item.Reason ?? "",
					["comment"] = item.Reason ?? "",
					["date"] = item.Date ?? ""
				}))
				{
					list.Add(ToListRow(item));
				}
			}
		}
		if (LogsByOwner.TryGetValue(Key(side, ownerId), out List<BlacklistLogEntry> value2))
		{
			foreach (BlacklistLogEntry item2 in value2)
			{
				if (RowMatches(field, text, new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
				{
					["madeLogin"] = item2.MadeLogin ?? "",
					["madeName"] = item2.MadeLogin ?? "",
					["madeUid"] = item2.MadeUid ?? "",
					["action"] = item2.Action ?? "",
					["enteredUid"] = item2.TargetUid ?? "",
					["uid"] = item2.TargetUid ?? "",
					["reason"] = item2.Reason ?? "",
					["comment"] = item2.Reason ?? "",
					["date"] = item2.Date ?? ""
				}))
				{
					list.Add(ToLogRow(item2));
				}
			}
		}
		return list;
	}

	private static bool RowMatches(string field, string q, Dictionary<string, string> map)
	{
		if (string.IsNullOrEmpty(q))
		{
			return true;
		}
		if (!string.IsNullOrEmpty(field) && map.TryGetValue(field, out string value))
		{
			return value.ToLowerInvariant().Contains(q);
		}
		return map.Values.Any((string v) => v.ToLowerInvariant().Contains(q));
	}

	public static List<object> GetRows(TableSideKind side, int ownerId)
	{
		List<object> list = new List<object>();
		if (ByOwner.TryGetValue(Key(side, ownerId), out List<BlacklistEntry> value))
		{
			list.AddRange(value.Select(ToListRow));
		}
		if (LogsByOwner.TryGetValue(Key(side, ownerId), out List<BlacklistLogEntry> value2))
		{
			list.AddRange(value2.Select(ToLogRow));
		}
		return list;
	}

	public static void Add(TableSideKind side, int ownerId, string name, string uid, string reason, string actorName, string actorUid)
	{
		List<BlacklistEntry> orAdd = ByOwner.GetOrAdd(Key(side, ownerId), (long _) => new List<BlacklistEntry>());
		orAdd.RemoveAll((BlacklistEntry e) => e.Uid == uid);
		orAdd.Insert(0, new BlacklistEntry
		{
			Name = name,
			Uid = uid,
			MadeName = (actorName ?? "—"),
			MadeUid = (actorUid ?? "—"),
			Reason = (reason ?? "—"),
			Date = DateTime.Now.ToString("dd.MM.yyyy HH:mm")
		});
		AppendLog(side, ownerId, actorName ?? "", actorUid ?? "", "added", uid, reason ?? "");
		LoadedOwners[Key(side, ownerId)] = true;
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			await PersistAddAsync(side, ownerId, name, uid, reason, actorName, actorUid);
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Add", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Table\\Blacklist\\Repository.cs", 241) != TaskQueueAdmitResult.Accepted)
		{
			Main.Log.Write("Repository admit rejected");
		}
	}

	public static void Remove(TableSideKind side, int ownerId, string uid, string reason, string actorName, string actorUid)
	{
		if (ByOwner.TryGetValue(Key(side, ownerId), out List<BlacklistEntry> value))
		{
			value.RemoveAll((BlacklistEntry e) => e.Uid == uid);
		}
		AppendLog(side, ownerId, actorName ?? "", actorUid ?? "", "removed", uid, reason ?? "");
		LoadedOwners[Key(side, ownerId)] = true;
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			await PersistRemoveAsync(side, ownerId, uid, reason, actorName, actorUid);
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Remove", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Table\\Blacklist\\Repository.cs", 255) != TaskQueueAdmitResult.Accepted)
		{
			Main.Log.Write("Repository admit rejected");
		}
	}

	public static bool IsBlacklisted(TableSideKind side, int ownerId, int uuid)
	{
		string uid = uuid.ToString();
		if (ByOwner.TryGetValue(Key(side, ownerId), out List<BlacklistEntry> value) && LoadedOwners.ContainsKey(Key(side, ownerId)))
		{
			return value.Any((BlacklistEntry blacklistEntry) => blacklistEntry.Uid == uid);
		}
		try
		{
			using ServerBD serverBD = ServerDb.OpenMain();
			if (side == TableSideKind.Fraction)
			{
				return serverBD.FractionIpadBlacklist.Any((FractionIpadBlacklists v) => v.FractionId == ownerId && v.Uid == uid);
			}
			return serverBD.OrganizationIpadBlacklist.Any((OrganizationIpadBlacklists v) => v.OrgId == ownerId && v.Uid == uid);
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
			return false;
		}
	}

	private static void AppendLog(TableSideKind side, int ownerId, string? actorName, string? actorUid, string action, string? targetUid, string? reason)
	{
		if (!string.IsNullOrWhiteSpace(actorName))
		{
			LogsByOwner.GetOrAdd(Key(side, ownerId), (long _) => new List<BlacklistLogEntry>()).Insert(0, new BlacklistLogEntry
			{
				MadeLogin = actorName,
				MadeUid = (actorUid ?? "—"),
				Action = action,
				TargetUid = (targetUid ?? "—"),
				Reason = (reason ?? "—"),
				Date = DateTime.Now.ToString("dd.MM.yyyy HH:mm")
			});
		}
	}

	private static async Task EnsureLoadedAsync(TableSideKind side, int ownerId)
	{
		if (LoadedOwners.ContainsKey(Key(side, ownerId)))
		{
			return;
		}
		await using ServerBD db = ServerDb.OpenMain();
		List<BlacklistEntry> list = new List<BlacklistEntry>();
		List<BlacklistLogEntry> value;
		if (side == TableSideKind.Fraction)
		{
			foreach (FractionIpadBlacklists item in await LinqToDBAsyncCompatibility.ToListAsync(from v in db.FractionIpadBlacklist
				where v.FractionId == ownerId
				orderby v.Id descending
				select v))
			{
				ParseActorRank(item.Rank, out string madeName, out string madeUid);
				list.Add(new BlacklistEntry
				{
					Name = item.Name,
					Uid = item.Uid,
					MadeName = madeName,
					MadeUid = madeUid,
					Reason = item.Reason,
					Date = item.CreatedAt.ToString("dd.MM.yyyy HH:mm")
				});
			}
			value = (await LinqToDBAsyncCompatibility.ToListAsync((from v in db.FractionIpadBlacklistLog
				where v.FractionId == ownerId
				orderby v.Id descending
				select v).Take(100))).Select((FractionIpadBlacklistLogs row) =>
			{
				string action = ParseActionCode(row.Action, out string targetUid);
				return new BlacklistLogEntry
				{
					MadeLogin = row.ActorName,
					MadeUid = row.ActorUid,
					Action = action,
					TargetUid = targetUid,
					Reason = row.Reason,
					Date = row.CreatedAt.ToString("dd.MM.yyyy HH:mm")
				};
			}).ToList();
		}
		else
		{
			foreach (OrganizationIpadBlacklists item2 in await LinqToDBAsyncCompatibility.ToListAsync(from v in db.OrganizationIpadBlacklist
				where v.OrgId == ownerId
				orderby v.Id descending
				select v))
			{
				ParseActorRank(item2.Rank, out string madeName2, out string madeUid2);
				list.Add(new BlacklistEntry
				{
					Name = item2.Name,
					Uid = item2.Uid,
					MadeName = madeName2,
					MadeUid = madeUid2,
					Reason = item2.Reason,
					Date = item2.CreatedAt.ToString("dd.MM.yyyy HH:mm")
				});
			}
			value = (await LinqToDBAsyncCompatibility.ToListAsync((from v in db.OrganizationIpadBlacklistLog
				where v.OrgId == ownerId
				orderby v.Id descending
				select v).Take(100))).Select((OrganizationIpadBlacklistLogs row) =>
			{
				string action = ParseActionCode(row.Action, out string targetUid);
				return new BlacklistLogEntry
				{
					MadeLogin = row.ActorName,
					MadeUid = row.ActorUid,
					Action = action,
					TargetUid = targetUid,
					Reason = row.Reason,
					Date = row.CreatedAt.ToString("dd.MM.yyyy HH:mm")
				};
			}).ToList();
		}
		ByOwner[Key(side, ownerId)] = list;
		LogsByOwner[Key(side, ownerId)] = value;
		LoadedOwners[Key(side, ownerId)] = true;
	}

	private static async Task PersistAddAsync(TableSideKind side, int ownerId, string name, string uid, string? reason, string? actorName, string? actorUid)
	{
		try
		{
			await using ServerBD db = ServerDb.OpenMain();
			DateTime now = DateTime.Now;
			if (side == TableSideKind.Fraction)
			{
				await db.FractionIpadBlacklist.Where((FractionIpadBlacklists v) => v.FractionId == ownerId && v.Uid == uid).DeleteAsync();
				await db.InsertAsync(new FractionIpadBlacklists
				{
					FractionId = ownerId,
					Uid = uid,
					Name = Trim(name, 64),
					Rank = PackActorRank(actorName, actorUid),
					Reason = Trim(reason ?? "—", 128),
					CreatedAt = now
				});
				if (!string.IsNullOrWhiteSpace(actorName))
				{
					await db.InsertAsync(new FractionIpadBlacklistLogs
					{
						FractionId = ownerId,
						ActorName = Trim(actorName, 64),
						ActorUid = Trim(actorUid ?? "—", 16),
						Action = Trim("added|" + uid, 32),
						Reason = Trim(reason ?? "—", 128),
						CreatedAt = now
					});
				}
			}
			else
			{
				await db.OrganizationIpadBlacklist.Where((OrganizationIpadBlacklists v) => v.OrgId == ownerId && v.Uid == uid).DeleteAsync();
				await db.InsertAsync(new OrganizationIpadBlacklists
				{
					OrgId = ownerId,
					Uid = uid,
					Name = Trim(name, 64),
					Rank = PackActorRank(actorName, actorUid),
					Reason = Trim(reason ?? "—", 128),
					CreatedAt = now
				});
				if (!string.IsNullOrWhiteSpace(actorName))
				{
					await db.InsertAsync(new OrganizationIpadBlacklistLogs
					{
						OrgId = ownerId,
						ActorName = Trim(actorName, 64),
						ActorUid = Trim(actorUid ?? "—", 16),
						Action = Trim("added|" + uid, 32),
						Reason = Trim(reason ?? "—", 128),
						CreatedAt = now
					});
				}
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	private static async Task PersistRemoveAsync(TableSideKind side, int ownerId, string uid, string? reason, string? actorName, string? actorUid)
	{
		try
		{
			await using ServerBD db = ServerDb.OpenMain();
			DateTime now = DateTime.Now;
			if (side == TableSideKind.Fraction)
			{
				await db.FractionIpadBlacklist.Where((FractionIpadBlacklists v) => v.FractionId == ownerId && v.Uid == uid).DeleteAsync();
				if (!string.IsNullOrWhiteSpace(actorName))
				{
					await db.InsertAsync(new FractionIpadBlacklistLogs
					{
						FractionId = ownerId,
						ActorName = Trim(actorName, 64),
						ActorUid = Trim(actorUid ?? "—", 16),
						Action = Trim("removed|" + uid, 32),
						Reason = Trim(reason ?? "—", 128),
						CreatedAt = now
					});
				}
			}
			else
			{
				await db.OrganizationIpadBlacklist.Where((OrganizationIpadBlacklists v) => v.OrgId == ownerId && v.Uid == uid).DeleteAsync();
				if (!string.IsNullOrWhiteSpace(actorName))
				{
					await db.InsertAsync(new OrganizationIpadBlacklistLogs
					{
						OrgId = ownerId,
						ActorName = Trim(actorName, 64),
						ActorUid = Trim(actorUid ?? "—", 16),
						Action = Trim("removed|" + uid, 32),
						Reason = Trim(reason ?? "—", 128),
						CreatedAt = now
					});
				}
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	private static string Trim(string value, int max)
	{
		string text;
		if (value == null || value.Length <= max)
		{
			text = value;
			if (text == null)
			{
				return "";
			}
		}
		else
		{
			text = value.Substring(0, max);
		}
		return text;
	}
}
