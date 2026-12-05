using System;
using System.Collections.Generic;
using System.Linq;
using Database;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated.Payloads;
using NeptuneEvo.Debugs;
using NeptuneEvo.Events;
using NeptuneEvo.Fractions;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Handles;
using NeptuneEvo.Organizations;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Table.Models;
using NeptuneEvo.Table.Tasks.Models;
using NeptuneEvo.Utils;

namespace NeptuneEvo.Table;

public class Repository
{
	public static int MaxLogSkip = 20;

	public static int MaxRankCount = 30;

	public const int MembersPageSize = 50;

	public static int DepartmentsMax = 15;

	public static ClientTableMemberPayload BuildMemberPayload(MemberData? memberData, Func<int, string>? getDepartmentName = null, ISet<int>? bannedUuids = null)
	{
		try
		{
			if (memberData == null)
			{
				return new ClientTableMemberPayload
				{
					uuid = 0,
					name = "Нет информации",
					rank = 0,
					playerId = -1,
					avatar = "",
					date = DateTime.MinValue,
					departmentId = 0,
					departmentRank = 0,
					access = new List<int>(),
					@lock = new List<int>(),
					lastLoginDate = DateTime.MinValue,
					todayTime = 0,
					weekTime = 0,
					monthTime = 0,
					totalTime = 0,
					warns = 0,
					status = "offline",
					invitedBy = "",
					organization = ""
				};
			}
			TimeInfo timeInfo = memberData.Time ?? new TimeInfo();
			return new ClientTableMemberPayload
			{
				uuid = memberData.UUID,
				name = (memberData.Name ?? ""),
				rank = memberData.Rank,
				playerId = memberData.PlayerId,
				avatar = (memberData.Avatar ?? ""),
				date = memberData.Date,
				departmentId = memberData.DepartmentId,
				departmentRank = memberData.DepartmentRank,
				departmentName = (getDepartmentName?.Invoke(memberData.DepartmentId) ?? ""),
				access = GetAccess(memberData.Access ?? new List<RankToAccess>()),
				@lock = GetAccess(memberData.Lock ?? new List<RankToAccess>()),
				lastLoginDate = memberData.LastLoginDate,
				todayTime = timeInfo.TodayTime,
				weekTime = timeInfo.WeekTime,
				monthTime = timeInfo.MonthTime,
				totalTime = (int)Math.Min(timeInfo.TotalTime, 2147483647uL),
				warns = memberData.Warns,
				status = ResolveMemberStatus(memberData, bannedUuids),
				invitedBy = (memberData.InvitedBy ?? ""),
				organization = ResolveMemberOrganizationName(memberData)
			};
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
			return new ClientTableMemberPayload
			{
				uuid = 0,
				name = "Нет информации",
				playerId = -1,
				access = new List<int>(),
				@lock = new List<int>(),
				status = "offline",
				invitedBy = "",
				organization = ""
			};
		}
	}

	private static string ResolveMemberOrganizationName(MemberData memberData)
	{
		try
		{
			if (memberData is OrganizationMemberData)
			{
				FractionMemberData fractionMemberData = NeptuneEvo.Fractions.Manager.GetFractionMemberData(memberData.UUID);
				if (fractionMemberData == null)
				{
					return "";
				}
				return NeptuneEvo.Fractions.Manager.GetShortName(fractionMemberData.Id) ?? "";
			}
			if (memberData is FractionMemberData)
			{
				OrganizationMemberData organizationMemberData = NeptuneEvo.Organizations.Manager.GetOrganizationMemberData(memberData.UUID);
				if (organizationMemberData == null)
				{
					return "";
				}
				OrganizationData organizationData = NeptuneEvo.Organizations.Manager.GetOrganizationData(organizationMemberData.Id);
				if (organizationData == null)
				{
					return "";
				}
				return (!string.IsNullOrWhiteSpace(organizationData.Tag)) ? organizationData.Tag.ToUpperInvariant() : (organizationData.Name ?? "");
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
		return "";
	}

	public static string ResolveMemberStatus(MemberData memberData, ISet<int>? bannedUuids = null)
	{
		if (memberData == null)
		{
			return "offline";
		}
		try
		{
			if (IsUuidBanned(memberData.UUID, bannedUuids))
			{
				return "banned";
			}
			ExtPlayer extPlayer = null;
			if (memberData.UUID > 0)
			{
				extPlayer = Main.GetPlayerByUUID(memberData.UUID);
			}
			if (extPlayer == null && memberData.PlayerId >= 0)
			{
				extPlayer = Main.GetPlayerByID(memberData.PlayerId);
			}
			if (extPlayer == null || memberData.PlayerId == -1)
			{
				return "offline";
			}
			CharacterData characterData = extPlayer.GetCharacterData();
			if (characterData != null && (characterData.ArrestTime > 0 || characterData.DemorganTime > 0))
			{
				return "jailed";
			}
			if (Airsoft.IsGunGamePlayerActive(extPlayer))
			{
				return "gungame";
			}
			SessionData sessionData = extPlayer.GetSessionData();
			if (sessionData != null)
			{
				if (sessionData.DeathData != null && sessionData.DeathData.InDeath)
				{
					return "notAvailable";
				}
				if (sessionData.CuffedData != null && (sessionData.CuffedData.Cuffed || sessionData.CuffedData.CuffedByCop || sessionData.CuffedData.CuffedByMafia))
				{
					return "notAvailable";
				}
				if (!string.IsNullOrEmpty(sessionData.IsCasinoGame))
				{
					return "notAvailable";
				}
				if (sessionData.InCpMode)
				{
					return "notAvailable";
				}
				if (sessionData.AfkData != null && sessionData.AfkData.IsAfk)
				{
					return "afk";
				}
			}
			return "online";
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
			return (memberData.PlayerId == -1) ? "offline" : "online";
		}
	}

	private static bool IsUuidBanned(int uuid, ISet<int>? bannedUuids = null)
	{
		if (uuid <= 0)
		{
			return false;
		}
		try
		{
			SessionData sessionData = Main.GetPlayerByUUID(uuid)?.GetSessionData();
			if (sessionData != null && sessionData.AccBanned)
			{
				return true;
			}
			if (bannedUuids != null)
			{
				return bannedUuids.Contains(uuid);
			}
			if (Trigger.IsOnMainThread)
			{
				return false;
			}
			Banneds banByUuid = Ban.GetBanByUuid(uuid);
			if (banByUuid == null)
			{
				return false;
			}
			return banByUuid.Until > ServerTime.NowMsk;
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
			return false;
		}
	}

	public static ClientTableBoardPayload GetBoard(List<BoardData> boardsData, int index)
	{
		List<BoardData> list = boardsData.ToList();
		list.Reverse();
		index--;
		ClientTableBoardPayload clientTableBoardPayload = new ClientTableBoardPayload
		{
			count = list.Count,
			page = index + 1
		};
		try
		{
			if (index >= 0 && index < list.Count)
			{
				BoardData boardData = list[index];
				clientTableBoardPayload.title = boardData.Title;
				clientTableBoardPayload.text = boardData.Text;
				clientTableBoardPayload.time = boardData.Time;
				clientTableBoardPayload.uuid = boardData.UUId;
				clientTableBoardPayload.name = boardData.Name;
				clientTableBoardPayload.rank = boardData.Rank;
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
		return clientTableBoardPayload;
	}

	public static int ResolveRankHourlySalary(int fractionId, int rankId, RankData rankData)
	{
		int num = rankData?.Salary ?? 0;
		if (fractionId > 0 && NeptuneEvo.Fractions.Manager.FractionTypes.TryGetValue(fractionId, out var value) && value == FractionsType.Gov)
		{
			FractionData fractionData = NeptuneEvo.Fractions.Manager.GetFractionData(fractionId);
			if (fractionData?.Ranks != null && fractionData.Ranks.Count > 1)
			{
				List<int> list = fractionData.Ranks.Keys.OrderBy((int k) => k).ToList();
				int num2 = list.IndexOf(rankId);
				if (num2 >= 0)
				{
					num = Main.PricesSettings.GovPaydayBaseSalary + (int)Math.Round((double)(num2 * 25000) / (double)(list.Count - 1));
				}
			}
		}
		if (num <= 0)
		{
			return 0;
		}
		return num * Main.ServerSettings.MoneyMultiplier;
	}

	public static Dictionary<int, ClientTableRankPayload> GetRanksData(Dictionary<int, RankData> ranks, Dictionary<int, int>? ranksMembersCount = null, int fractionId = 0)
	{
		Dictionary<int, ClientTableRankPayload> dictionary = new Dictionary<int, ClientTableRankPayload>();
		foreach (KeyValuePair<int, RankData> rank in ranks)
		{
			dictionary.Add(rank.Key, new ClientTableRankPayload
			{
				playerCount = ((ranksMembersCount != null && ranksMembersCount.TryGetValue(rank.Key, out var value)) ? value : 0),
				name = rank.Value.Name,
				salary = ResolveRankHourlySalary(fractionId, rank.Key, rank.Value)
			});
		}
		return dictionary;
	}

	public static List<int> GetAccess(List<RankToAccess> accessList)
	{
		List<int> list = new List<int>();
		foreach (RankToAccess access in accessList)
		{
			list.Add((int)access);
		}
		return list;
	}

	public static Dictionary<int, string> GetDepartmentsTag(Dictionary<int, DepartmentData> departments)
	{
		Dictionary<int, string> dictionary = new Dictionary<int, string>();
		foreach (KeyValuePair<int, DepartmentData> department in departments)
		{
			dictionary.Add(department.Key, department.Value.Name);
		}
		return dictionary;
	}

	public static Dictionary<int, ClientTableDepartmentPayload> GetDepartmentData(Dictionary<int, DepartmentData> departments, Dictionary<int, int>? departmentsMembersCount = null)
	{
		Dictionary<int, ClientTableDepartmentPayload> dictionary = new Dictionary<int, ClientTableDepartmentPayload>();
		foreach (KeyValuePair<int, DepartmentData> department in departments)
		{
			dictionary.Add(department.Key, new ClientTableDepartmentPayload
			{
				playerCount = ((departmentsMembersCount != null && departmentsMembersCount.TryGetValue(department.Key, out var value)) ? value : 0),
				chiefName = "",
				name = department.Value.Name,
				tag = department.Value.Name
			});
		}
		return dictionary;
	}

	public static ClientTableMembersOnlineStatsPayload BuildMembersOnlineStats(IEnumerable<MemberData> members)
	{
		int num = 0;
		int num2 = 0;
		int num3 = 0;
		if (members != null)
		{
			foreach (MemberData member in members)
			{
				num3++;
				if (member.PlayerId != -1)
				{
					num++;
				}
				else
				{
					num2++;
				}
			}
		}
		return new ClientTableMembersOnlineStatsPayload
		{
			online = num,
			offline = num2,
			all = num3
		};
	}

	public static int[] GetMembersOnlineStats(IEnumerable<MemberData> members)
	{
		ClientTableMembersOnlineStatsPayload clientTableMembersOnlineStatsPayload = BuildMembersOnlineStats(members);
		return new int[3] { clientTableMembersOnlineStatsPayload.online, clientTableMembersOnlineStatsPayload.offline, clientTableMembersOnlineStatsPayload.all };
	}

	public static (int Page, List<MemberData> Slice, bool EndList) SelectMembersPage(IEnumerable<MemberData> allMembers, int page, string sort, string filterType, string filterValue, Func<int, string> getDepartmentName, Func<int, string>? getRankName = null)
	{
		page = ((page < 1) ? 1 : page);
		IEnumerable<MemberData> enumerable = allMembers;
		if (filterType == "department" && int.TryParse(filterValue, out var deptId))
		{
			enumerable = enumerable.Where((MemberData m) => m.DepartmentId == deptId);
		}
		if (filterType == "departmentSearch" && !string.IsNullOrWhiteSpace(filterValue))
		{
			string[] array = filterValue.Split('|');
			string s = ((array.Length != 0) ? array[0] : filterValue);
			string text = ((array.Length >= 3) ? array[1] : "");
			string text2;
			if (array.Length >= 3)
			{
				text2 = array[2];
			}
			else
			{
				text2 = ((array.Length >= 2) ? array[1] : "");
			}
			if (int.TryParse(s, out var deptSearchId))
			{
				enumerable = enumerable.Where((MemberData m) => m.DepartmentId == deptSearchId);
			}
			filterValue = (string.IsNullOrWhiteSpace(text2) ? "" : text2);
			filterType = (string.IsNullOrWhiteSpace(text) ? "search" : text);
		}
		if (!string.IsNullOrWhiteSpace(filterValue) && filterType != "department")
		{
			string search = filterValue.Trim();
			string searchUpper = search.ToUpper();
			string field = (filterType ?? "").ToLowerInvariant();
			enumerable = enumerable.Where((MemberData m) =>
			{
				if (field == "name" || field == "login")
				{
					if (m.Name != null)
					{
						return m.Name.ToUpper().Contains(searchUpper);
					}
					return false;
				}
				if (field == "uid" || field == "uuid" || field == "id")
				{
					return m.UUID.ToString().Contains(search);
				}
				if (field == "position" || field == "rankname")
				{
					if (getRankName != null)
					{
						return getRankName(m.Rank)?.ToUpper().Contains(searchUpper) ?? false;
					}
					return false;
				}
				if (field == "rank")
				{
					if (!m.Rank.ToString().Contains(search))
					{
						if (m.Rank == 100)
						{
							return "LEADER".Contains(searchUpper);
						}
						return false;
					}
					return true;
				}
				if (m.Name != null && m.Name.ToUpper().Contains(searchUpper))
				{
					return true;
				}
				if (m.UUID.ToString().Contains(search))
				{
					return true;
				}
				if (getRankName != null)
				{
					string text3 = getRankName(m.Rank);
					if (text3 != null && text3.ToUpper().Contains(searchUpper))
					{
						return true;
					}
				}
				string text4 = getDepartmentName?.Invoke(m.DepartmentId);
				return (text4 != null && text4.ToUpper().Contains(searchUpper)) ? true : false;
			});
		}
		List<MemberData> list = SortMembers(enumerable, sort, getDepartmentName);
		int num = (page - 1) * 50;
		List<MemberData> list2 = list.Skip(num).Take(50).ToList();
		int count = list.Count;
		bool item = list2.Count < 50 || num + list2.Count >= count;
		return (Page: page, Slice: list2, EndList: item);
	}

	public static MembersPageData BuildMembersPage(IEnumerable<MemberData> allMembers, int _selfUuid, int page, string sort, string filterType, string filterValue, Func<int, string> getDepartmentName, Func<int, string>? getRankName = null, ISet<int>? bannedUuids = null)
	{
		(int, List<MemberData>, bool) tuple = SelectMembersPage(allMembers, page, sort, filterType, filterValue, getDepartmentName, getRankName);
		return new MembersPageData
		{
			Page = tuple.Item1,
			List = tuple.Item2.Select((MemberData m) => BuildMemberPayload(m, getDepartmentName, bannedUuids)).ToList(),
			EndList = tuple.Item3
		};
	}

	public static ClientTableMembersPagePayload BuildMembersPagePayload(MembersPageData pageResult, ClientTableMembersOnlineStatsPayload onlineStats, string sort, string filterType, string filterValue, DateTime? leaderSince = null)
	{
		string leaderDate = "";
		int leaderDays = 0;
		if (leaderSince.HasValue && leaderSince.Value > DateTime.MinValue)
		{
			DateTime value = leaderSince.Value;
			leaderDate = value.ToString("dd.MM.yyyy");
			leaderDays = Math.Max(0, (ServerTime.NowMsk.Date - value.Date).Days);
		}
		return new ClientTableMembersPagePayload
		{
			page = pageResult.Page,
			list = (pageResult.List ?? new List<ClientTableMemberPayload>()),
			endList = pageResult.EndList,
			onlineStats = (onlineStats ?? new ClientTableMembersOnlineStatsPayload()),
			sort = (sort ?? ""),
			filterType = (filterType ?? ""),
			filterValue = (filterValue ?? ""),
			leaderDate = leaderDate,
			leaderDays = leaderDays
		};
	}

	private static List<MemberData> SortMembers(IEnumerable<MemberData> members, string sort, Func<int, string> getDepartmentName)
	{
		List<MemberData> list = members.ToList();
		if (string.IsNullOrWhiteSpace(sort))
		{
			list.Sort((MemberData a, MemberData b) =>
			{
				int num = (b.PlayerId != -1).CompareTo(a.PlayerId != -1);
				return (num != 0) ? num : b.Rank.CompareTo(a.Rank);
			});
			return list;
		}
		string[] array = sort.Split('-');
		string text = array[0];
		bool desc = array.Length > 1 && array[1].Equals("desc", StringComparison.OrdinalIgnoreCase);
		Comparison<MemberData> cmp = (MemberData a, MemberData b) => a.UUID.CompareTo(b.UUID);
		switch (text)
		{
		case "name":
			cmp = (MemberData a, MemberData b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
			break;
		case "uuid":
		case "uid":
			cmp = (MemberData a, MemberData b) => a.UUID.CompareTo(b.UUID);
			break;
		case "rank":
		case "rankName":
			cmp = (MemberData a, MemberData b) => a.Rank.CompareTo(b.Rank);
			break;
		case "department":
			cmp = (MemberData a, MemberData b) => string.Compare(getDepartmentName?.Invoke(a.DepartmentId) ?? "", getDepartmentName?.Invoke(b.DepartmentId) ?? "", StringComparison.OrdinalIgnoreCase);
			break;
		case "today":
			cmp = (MemberData a, MemberData b) => (a.Time?.TodayTime ?? 0).CompareTo(b.Time?.TodayTime ?? 0);
			break;
		case "month":
			cmp = (MemberData a, MemberData b) => (a.Time?.MonthTime ?? 0).CompareTo(b.Time?.MonthTime ?? 0);
			break;
		case "online":
			cmp = (MemberData a, MemberData b) => (a.PlayerId != -1).CompareTo(b.PlayerId != -1);
			break;
		}
		list.Sort((MemberData a, MemberData b) => (!desc) ? cmp(a, b) : cmp(b, a));
		return list;
	}

	public static bool IsVehicleRankAllowed(int playerRank, int rank)
	{
		return playerRank >= rank;
	}

	public static ClientTableVehicleRowPayload? GetVehicles(int playerRank, string model, string number, int rank, bool isTicket = false, bool isGarage = false)
	{
		if (!IsVehicleRankAllowed(playerRank, rank))
		{
			return null;
		}
		return new ClientTableVehicleRowPayload
		{
			model = model,
			number = number,
			rank = rank,
			isEvacuation = (!isTicket && !isGarage && playerRank >= rank),
			isGps = (!isGarage && playerRank >= rank)
		};
	}

	public static List<ClientTableAwardPayload> GetAwards(List<TableTaskAwards> tableTaskAwards)
	{
		List<ClientTableAwardPayload> list = new List<ClientTableAwardPayload>();
		if (tableTaskAwards == null)
		{
			return list;
		}
		foreach (TableTaskAwards tableTaskAward in tableTaskAwards)
		{
			list.Add(new ClientTableAwardPayload
			{
				type = (int)tableTaskAward.Type,
				itemId = tableTaskAward.ItemId,
				count = tableTaskAward.Count,
				data = (tableTaskAward.Data ?? ""),
				gender = (int)tableTaskAward.Gender
			});
		}
		return list;
	}
}
