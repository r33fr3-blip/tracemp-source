using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Database;
using LinqToDB;
using LinqToDB.Data;
using NeptuneEvo.Character;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Debugs;
using NeptuneEvo.Fractions;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Houses;
using NeptuneEvo.MoneySystem;
using NeptuneEvo.Organizations;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Players.Phone.Forbes.Models;
using NeptuneEvo.Utils;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Redage.SDK;

namespace NeptuneEvo.Players.Phone.Forbes;

public class Repository
{
	private static readonly nLog Log = new nLog("Players.Phone.Forbes");

	private const int TopPhoneCount = 25;

	private const int TopPanelCount = 100;

	private const sbyte OrgKindOrganization = 1;

	private const string DefaultForbesAvatarUrl = "https://cdn.trace-rp.com/img/avatar/male.svg";

	private static string ForbesTopString = JsonConvert.SerializeObject(new List<List<object>>());

	public static string ForbesPanelJson = "{}";

	private static DateTime NextForbesRunAllowedAfter = DateTime.MinValue;

	private static int _forbesBusy;

	private static readonly string[] RuMonthShort = new string[12]
	{
		"Янв.", "Февр.", "Март", "Апр.", "Май", "Июнь", "Июль", "Авг.", "Сент.", "Окт.",
		"Нояб.", "Дек."
	};

	public static bool UpdateData(bool force = false)
	{
		if (!force && NextForbesRunAllowedAfter > DateTime.Now)
		{
			return false;
		}
		if (!FunctionsAccess.IsWorking("phoneforbes"))
		{
			NeptuneEvo.Debugs.Repository.Exception(new Exception("Forbes UpdateData skipped: phoneforbes disabled"));
			return false;
		}
		if (Interlocked.CompareExchange(ref _forbesBusy, 1, 0) != 0)
		{
			return false;
		}
		TaskQueueAdmitResult taskQueueAdmitResult = Trigger.SetBulkTask(async (CancellationToken ct) =>
		{
			await GetData(ct).ConfigureAwait(continueOnCapturedContext: false);
		}, "forbes:rebuild", default, 300000, TaskQueueWorkPolicy.SingleFlightJoin, "UpdateData", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Phone\\Forbes\\Repository.cs", 57);
		if (taskQueueAdmitResult != TaskQueueAdmitResult.Accepted)
		{
			Interlocked.Exchange(ref _forbesBusy, 0);
			if (taskQueueAdmitResult == TaskQueueAdmitResult.Rejected)
			{
				Log.Write("Forbes GetData SetBulkTask admit rejected", nLog.Type.Warn);
			}
			return false;
		}
		return true;
	}

	private static bool IsForbesTopEmpty()
	{
		if (!string.IsNullOrEmpty(ForbesTopString))
		{
			return ForbesTopString == "[]";
		}
		return true;
	}

	private static async Task GetData(CancellationToken ct = default(CancellationToken))
	{
		_ = 4;
		try
		{
			ct.ThrowIfCancellationRequested();
			Dictionary<string, ForbesData> forbesData = new Dictionary<string, ForbesData>();
			foreach (Business item4 in BusinessManager.BizList.Values.Where((Business b) => b.IsOwner()).ToList())
			{
				string arg = ((item4.Type >= 0 && item4.Type < BusinessManager.BusinessTypeNames.Length) ? BusinessManager.BusinessTypeNames[item4.Type] : "Biz");
				ForbesList item = new ForbesList
				{
					Type = ForbesType.Biz,
					Name = $"{arg} #{item4.ID}",
					Price = item4.SellPrice
				};
				if (!forbesData.ContainsKey(item4.Owner))
				{
					forbesData.Add(item4.Owner, new ForbesData
					{
						List = new List<ForbesList> { item },
						Name = item4.Owner,
						SumMoney = item4.SellPrice
					});
				}
				else
				{
					ForbesData forbesData2 = forbesData[item4.Owner];
					forbesData2.SumMoney += item4.SellPrice;
					forbesData2.List.Add(item);
				}
			}
			foreach (House item5 in HouseManager.Houses.Where((House b) => b.IsOwned).ToList())
			{
				ForbesList item2 = new ForbesList
				{
					Type = ForbesType.House,
					Name = $"Дом #{item5.ID}",
					Price = item5.Price
				};
				if (!forbesData.ContainsKey(item5.Owner))
				{
					forbesData.Add(item5.Owner, new ForbesData
					{
						List = new List<ForbesList> { item2 },
						Name = item5.Owner,
						SumMoney = item5.Price
					});
				}
				else
				{
					ForbesData forbesData3 = forbesData[item5.Owner];
					forbesData3.SumMoney += item5.Price;
					forbesData3.List.Add(item2);
				}
			}
			await using ServerBD db = ServerDb.OpenMain();
			ct.ThrowIfCancellationRequested();
			var list = await LinqToDBAsyncCompatibility.ToListAsync(from v in db.Vehicles
				where v.OwnerUuid > 0
				select new { v.OwnerUuid, v.Model }, ct);
			ct.ThrowIfCancellationRequested();
			foreach (var item6 in list)
			{
				BusinessManager.BusProductData busProductData = BusinessManager.GetBusProductData(item6.Model);
				if (busProductData != null && Main.PlayerNames.TryGetValue(item6.OwnerUuid, out string value) && !string.IsNullOrEmpty(value))
				{
					ForbesList item3 = new ForbesList
					{
						Type = ForbesType.Vehicle,
						Name = item6.Model.ToUpper(),
						Price = busProductData.Price
					};
					if (!forbesData.ContainsKey(value))
					{
						forbesData.Add(value, new ForbesData
						{
							List = new List<ForbesList> { item3 },
							Name = value,
							SumMoney = busProductData.Price
						});
					}
					else
					{
						ForbesData forbesData4 = forbesData[value];
						forbesData4.SumMoney += busProductData.Price;
						forbesData4.List.Add(item3);
					}
				}
			}
			var list2 = await LinqToDBAsyncCompatibility.ToListAsync(db.Characters.Select((Characters c) => new { c.Uuid, c.Firstname, c.Lastname, c.Adminlvl, c.Money, c.Bank, c.Lvl, c.IsForbesShow }), ct);
			ct.ThrowIfCancellationRequested();
			foreach (var item7 in list2)
			{
				if (item7.Adminlvl.GetValueOrDefault() != 0)
				{
					forbesData.Remove(item7.Firstname + "_" + item7.Lastname);
				}
			}
			var list3 = list2.Where(r => r.Adminlvl.GetValueOrDefault() == 0).ToList();
			List<int> list4 = list3.Select(r => Convert.ToInt32(r.Bank)).Distinct().ToList();
			Dictionary<int, long> dictionary = new Dictionary<int, long>(list4.Count);
			foreach (int item8 in list4)
			{
				dictionary[item8] = Bank.GetBalance(item8);
			}
			foreach (var item9 in list3)
			{
				string text = item9.Firstname + "_" + item9.Lastname;
				bool isForbesShow = item9.IsForbesShow;
				long num = Convert.ToInt64(item9.Money);
				int key = Convert.ToInt32(item9.Bank);
				int lvl = Convert.ToInt32(item9.Lvl);
				num += (dictionary.TryGetValue(key, out var value2) ? value2 : 0);
				if (!forbesData.ContainsKey(text))
				{
					forbesData.Add(text, new ForbesData
					{
						List = new List<ForbesList>(),
						Name = text,
						SumMoney = num,
						Money = num,
						Lvl = lvl,
						IsShowForbes = isForbesShow,
						CharacterUuid = item9.Uuid
					});
					continue;
				}
				ForbesData forbesData5 = forbesData[text];
				forbesData5.SumMoney += num;
				forbesData5.Money += num;
				forbesData5.Lvl = lvl;
				forbesData5.IsShowForbes = isForbesShow;
				forbesData5.CharacterUuid = item9.Uuid;
				if (!isForbesShow)
				{
					forbesData5.List = new List<ForbesList>();
				}
			}
			List<ForbesData> source = forbesData.Values.OrderByDescending((ForbesData f) => f.SumMoney).ToList();
			List<ForbesData> list5 = source.Take(25).ToList();
			List<ForbesData> forbesTopPanel = source.Take(100).ToList();
			List<List<object>> forbesTopString = new List<List<object>>();
			foreach (ForbesData item10 in list5)
			{
				List<object> list6 = new List<object>();
				list6.Add(item10.Name);
				list6.Add(item10.Money);
				list6.Add(item10.SumMoney);
				list6.Add(item10.Lvl);
				list6.Add(item10.IsShowForbes);
				List<object> list7 = new List<object>();
				foreach (ForbesList item11 in item10.List)
				{
					List<object> list8 = new List<object>();
					list8.Add(item11.Name ?? "");
					list8.Add(item11.Price);
					list8.Add(item11.Type);
					list7.Add(list8);
				}
				list6.Add(list7);
				forbesTopString.Add(list6);
			}
			ForbesTopString = JsonConvert.SerializeObject(forbesTopString);
			if (forbesTopString.Count == 0)
			{
				NeptuneEvo.Debugs.Repository.Exception(new Exception("Forbes top empty after rebuild"));
			}
			ct.ThrowIfCancellationRequested();
			DateTime now = DateTime.Now;
			try
			{
				await SyncForbesDatabase(db, forbesTopPanel, now);
				ct.ThrowIfCancellationRequested();
				ForbesPanelJson = await BuildPanelJsonAsync(db, forbesTopPanel, now);
			}
			catch (OperationCanceledException)
			{
				throw;
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
			if (forbesTopString.Count > 0)
			{
				NextForbesRunAllowedAfter = DateTime.Now.AddHours(1.0);
			}
			else
			{
				NextForbesRunAllowedAfter = DateTime.Now.AddMinutes(5.0);
			}
		}
		catch (OperationCanceledException)
		{
			NextForbesRunAllowedAfter = DateTime.Now.AddMinutes(5.0);
			throw;
		}
		catch (Exception e2)
		{
			NeptuneEvo.Debugs.Repository.Exception(e2);
			NextForbesRunAllowedAfter = DateTime.Now.AddMinutes(5.0);
		}
		finally
		{
			Interlocked.Exchange(ref _forbesBusy, 0);
		}
	}

	private static string FormatMoneyCompact(long v)
	{
		string text = ((v < 0) ? "-" : "");
		ulong num = ((v != long.MinValue) ? ((ulong)Math.Abs(v)) : 9223372036854775808uL);
		if (num == 0L)
		{
			return "$0";
		}
		if (num >= 1000000000)
		{
			double num2 = (double)num / 1000000000.0;
			long num3 = (long)Math.Round(num2);
			if (Math.Abs(num2 - (double)num3) < 1E-06)
			{
				return text + "$" + num3.ToString(CultureInfo.InvariantCulture) + "B";
			}
			double num4 = Math.Round(num2 * 10.0) / 10.0;
			if (Math.Abs(num4 - Math.Round(num4)) < 1E-06)
			{
				return text + "$" + ((long)Math.Round(num4)).ToString(CultureInfo.InvariantCulture) + "B";
			}
			return text + "$" + num4.ToString("0.0", CultureInfo.InvariantCulture) + "B";
		}
		if (num >= 1000000)
		{
			return text + "$" + (num / 1000000).ToString(CultureInfo.InvariantCulture) + "M";
		}
		if (num >= 1000)
		{
			return text + "$" + (num / 1000).ToString(CultureInfo.InvariantCulture) + "K";
		}
		return text + "$" + num.ToString(CultureInfo.InvariantCulture);
	}

	private static string DisplayName(string raw)
	{
		if (!string.IsNullOrEmpty(raw))
		{
			return raw.Replace("_", " ");
		}
		return "";
	}

	private static string ResolveBizDisplay(ForbesData f, Dictionary<int, string> bizDisplayByUuid)
	{
		string text = f.List?.FirstOrDefault((ForbesList x) => x.Type == ForbesType.Biz)?.Name;
		if (!string.IsNullOrEmpty(text))
		{
			return text;
		}
		if (f.CharacterUuid <= 0)
		{
			return "—";
		}
		if (bizDisplayByUuid.TryGetValue(f.CharacterUuid, out string value) && !string.IsNullOrEmpty(value))
		{
			return value;
		}
		return "—";
	}

	private static Dictionary<int, string> BuildBizDisplayByUuid(IEnumerable<int> uuids)
	{
		Dictionary<int, string> dictionary = new Dictionary<int, string>();
		foreach (int uuid in uuids)
		{
			if (uuid <= 0)
			{
				continue;
			}
			List<Business> ownedBusinesses = BusinessManager.GetOwnedBusinesses(uuid);
			if (ownedBusinesses.Count != 0)
			{
				Business business = ownedBusinesses.OrderBy((Business b) => b.ID).First();
				string text = $"{BusinessManager.BusinessTypeNames[business.Type]} #{business.ID}";
				if (ownedBusinesses.Count > 1)
				{
					text += $" (+{ownedBusinesses.Count - 1})";
				}
				dictionary[uuid] = text;
			}
		}
		return dictionary;
	}

	private static string ResolveFamilyDisplay(int characterUuid, Dictionary<int, int> orgIdByUuid, Dictionary<int, int> fracIdByUuid, Dictionary<int, string> orgNameByOrgId)
	{
		if (characterUuid <= 0)
		{
			return "—";
		}
		try
		{
			OrganizationMemberData organizationMemberData = NeptuneEvo.Organizations.Manager.GetOrganizationMemberData(characterUuid);
			if (organizationMemberData != null)
			{
				OrganizationData organizationData = NeptuneEvo.Organizations.Manager.GetOrganizationData(organizationMemberData.Id);
				if (!string.IsNullOrEmpty(organizationData?.Name))
				{
					return organizationData.Name;
				}
			}
			FractionMemberData fractionMemberData = NeptuneEvo.Fractions.Manager.GetFractionMemberData(characterUuid);
			if (fractionMemberData != null)
			{
				FractionData fractionData = NeptuneEvo.Fractions.Manager.GetFractionData(fractionMemberData.Id);
				if (!string.IsNullOrEmpty(fractionData?.Name))
				{
					return fractionData.Name;
				}
			}
			if (orgIdByUuid.TryGetValue(characterUuid, out var value) && orgNameByOrgId.TryGetValue(value, out string value2) && !string.IsNullOrEmpty(value2))
			{
				return value2;
			}
			if (fracIdByUuid.TryGetValue(characterUuid, out var value3))
			{
				FractionData fractionData2 = NeptuneEvo.Fractions.Manager.GetFractionData(value3);
				if (!string.IsNullOrEmpty(fractionData2?.Name))
				{
					return fractionData2.Name;
				}
			}
		}
		catch
		{
		}
		return "—";
	}

	private static async Task<(Dictionary<int, int> orgIdByUuid, Dictionary<int, int> fracIdByUuid, Dictionary<int, string> orgNameByOrgId)> LoadFamilyMapsAsync(ServerBD db, List<int> uuids)
	{
		Dictionary<int, int> orgIdByUuid = new Dictionary<int, int>();
		Dictionary<int, int> fracIdByUuid = new Dictionary<int, int>();
		Dictionary<int, string> orgNameByOrgId = new Dictionary<int, string>();
		if (uuids == null || uuids.Count == 0)
		{
			return (orgIdByUuid: orgIdByUuid, fracIdByUuid: fracIdByUuid, orgNameByOrgId: orgNameByOrgId);
		}
		foreach (IGrouping<int, Orgranks> item in from r in await LinqToDBAsyncCompatibility.ToListAsync(db.Orgranks.Where((Orgranks r) => uuids.Contains(r.Uuid)))
			group r by r.Uuid)
		{
			orgIdByUuid[item.Key] = item.First().Id;
		}
		foreach (IGrouping<int, Fracranks> item2 in from r in await LinqToDBAsyncCompatibility.ToListAsync(db.Fracranks.Where((Fracranks r) => uuids.Contains(r.Uuid)))
			group r by r.Uuid)
		{
			fracIdByUuid[item2.Key] = item2.First().Id;
		}
		List<int> orgIds = orgIdByUuid.Values.Distinct().ToList();
		if (orgIds.Count > 0)
		{
			foreach (var item3 in await LinqToDBAsyncCompatibility.ToListAsync(from o in db.Organizations
				where orgIds.Contains(o.Organization)
				select new { o.Organization, o.Name }))
			{
				orgNameByOrgId[item3.Organization] = item3.Name ?? "";
			}
		}
		return (orgIdByUuid: orgIdByUuid, fracIdByUuid: fracIdByUuid, orgNameByOrgId: orgNameByOrgId);
	}

	private static string RankChangeLabel(ushort? prevRank, ushort currRank)
	{
		if (!prevRank.HasValue)
		{
			return "—";
		}
		ushort value = prevRank.Value;
		if (value > currRank)
		{
			return "▲" + (value - currRank);
		}
		if (value < currRank)
		{
			return "▼" + (currRank - value);
		}
		return "=";
	}

	private static async Task<Dictionary<int, ushort>> LoadPlayerPrevMonthRanksAsync(ServerBD db, DateTime now)
	{
		DateTime prevMonthStart = new DateTime(now.Year, now.Month, 1).AddMonths(-1);
		var list = await LinqToDBAsyncCompatibility.ToListAsync(from x in db.ForbesPlayerHistory
			where x.PeriodStart == prevMonthStart
			select new { x.CharacterUuid, x.Rank });
		Dictionary<int, ushort> dictionary = new Dictionary<int, ushort>(list.Count);
		foreach (var item in list)
		{
			dictionary[item.CharacterUuid] = item.Rank;
		}
		return dictionary;
	}

	private static async Task<Dictionary<int, ushort>> LoadOrgPrevMonthRanksAsync(ServerBD db, sbyte orgKind, DateTime now)
	{
		DateTime prevMonthStart = new DateTime(now.Year, now.Month, 1).AddMonths(-1);
		var list = await LinqToDBAsyncCompatibility.ToListAsync(from x in db.ForbesOrgHistory
			where x.PeriodStart == prevMonthStart && x.OrgKind == orgKind
			select new { x.OrgId, x.Rank });
		Dictionary<int, ushort> dictionary = new Dictionary<int, ushort>(list.Count);
		foreach (var item in list)
		{
			dictionary[item.OrgId] = item.Rank;
		}
		return dictionary;
	}

	private static ushort? TryGetPrevMonthRank(Dictionary<int, ushort> prevRanks, int id)
	{
		if (prevRanks != null && prevRanks.TryGetValue(id, out var value) && value > 0)
		{
			return value;
		}
		return null;
	}

	private static async Task<Dictionary<int, ForbesPlayerSpots>> SyncForbesDatabase(ServerBD db, List<ForbesData> top100, DateTime now)
	{
		Dictionary<int, ForbesPlayerSpots> spotByChar = new Dictionary<int, ForbesPlayerSpots>();
		try
		{
			Dictionary<int, ushort> oldRanks = (await LinqToDBAsyncCompatibility.ToListAsync(db.ForbesPlayerSpot)).ToDictionary((ForbesPlayerSpots x) => x.CharacterUuid, (ForbesPlayerSpots x) => x.Rank);
			await db.ExecuteAsync("DELETE FROM forbes_player_spot");
			ushort num = 1;
			List<ForbesPlayerSpots> list = new List<ForbesPlayerSpots>();
			foreach (ForbesData item in top100)
			{
				if (item.CharacterUuid > 0)
				{
					oldRanks.TryGetValue(item.CharacterUuid, out var value);
					ushort? prevRank = ((value > 0) ? new ushort?(value) : ((ushort?)null));
					ForbesPlayerSpots forbesPlayerSpots = new ForbesPlayerSpots
					{
						CharacterUuid = item.CharacterUuid,
						TotalWealth = item.SumMoney,
						Rank = num,
						PrevRank = prevRank,
						UpdatedAt = now
					};
					list.Add(forbesPlayerSpots);
					spotByChar[item.CharacterUuid] = forbesPlayerSpots;
					num++;
				}
			}
			int inserted = list.Count;
			if (list.Count > 0)
			{
				await db.BulkCopyAsync(list);
			}
			DateTime monthStart = new DateTime(now.Year, now.Month, 1);
			await db.ForbesPlayerHistory.Where((ForbesPlayerHistories x) => x.PeriodStart == monthStart).DeleteAsync();
			List<ForbesPlayerHistories> list2 = new List<ForbesPlayerHistories>();
			ushort num2 = 1;
			foreach (ForbesData item2 in top100)
			{
				if (item2.CharacterUuid > 0)
				{
					list2.Add(new ForbesPlayerHistories
					{
						PeriodStart = monthStart,
						CharacterUuid = item2.CharacterUuid,
						TotalWealth = item2.SumMoney,
						Rank = num2,
						CreatedAt = now
					});
					num2++;
				}
			}
			if (list2.Count > 0)
			{
				await db.BulkCopyAsync(list2);
			}
			await db.ForbesOrgHistory.Where((ForbesOrgHistories x) => x.PeriodStart == monthStart && x.OrgKind == 1).DeleteAsync();
			List<global::Database.Organizations> list3 = await LinqToDBAsyncCompatibility.ToListAsync(db.Organizations.OrderByDescending((global::Database.Organizations x) => x.Money).Take(100));
			List<ForbesOrgHistories> list4 = new List<ForbesOrgHistories>();
			ushort num3 = 1;
			foreach (global::Database.Organizations item3 in list3)
			{
				long valueOrDefault = item3.Money.GetValueOrDefault();
				list4.Add(new ForbesOrgHistories
				{
					PeriodStart = monthStart,
					OrgKind = 1,
					OrgId = item3.Organization,
					TotalWealth = valueOrDefault,
					Rank = num3,
					CreatedAt = now
				});
				num3++;
			}
			if (list4.Count > 0)
			{
				await db.BulkCopyAsync(list4);
			}
			await db.InsertAsync(new ForbesJobsLogs
			{
				JobName = "forbes_sync",
				StartedAt = now,
				FinishedAt = DateTime.Now,
				RowsWritten = inserted,
				Error = null
			});
			await db.ExecuteAsync("DELETE FROM forbes_jobs_log WHERE started_at < @cutoff", new
			{
				cutoff = ServerTime.NowMsk.AddDays(-90.0)
			});
		}
		catch (Exception ex)
		{
			NeptuneEvo.Debugs.Repository.Exception(ex);
			try
			{
				await db.InsertAsync(new ForbesJobsLogs
				{
					JobName = "forbes_sync",
					StartedAt = now,
					FinishedAt = DateTime.Now,
					RowsWritten = null,
					Error = ((ex.Message.Length > 500) ? ex.Message.Substring(0, 500) : ex.Message)
				});
			}
			catch
			{
			}
			spotByChar.Clear();
		}
		return spotByChar;
	}

	private static async Task<JArray> BuildPeopleChartAsync(ServerBD db, long maxWealthHint, DateTime now)
	{
		JArray arr = new JArray();
		int year = now.Year;
		var list = await LinqToDBAsyncCompatibility.ToListAsync(from h in db.ForbesPlayerHistory
			where h.PeriodStart.Year == year
			group h by h.PeriodStart.Month into g
			select new
			{
				Month = g.Key,
				Wealth = g.Sum((ForbesPlayerHistories x) => x.TotalWealth)
			});
		Dictionary<int, long> dictionary = new Dictionary<int, long>();
		foreach (var item in list)
		{
			if (item.Month >= 1 && item.Month <= 12)
			{
				dictionary[item.Month] = item.Wealth;
			}
		}
		long num = ((dictionary.Count > 0) ? dictionary.Values.Max() : 0);
		if (num < 1)
		{
			num = ((maxWealthHint > 0) ? maxWealthHint : 1);
		}
		for (int num2 = 1; num2 <= 12; num2++)
		{
			long num3 = (dictionary.TryGetValue(num2, out var value) ? value : 0);
			int num4 = (int)Math.Min(100L, num3 * 100 / num);
			arr.Add(new JObject
			{
				["amount"] = FormatMoneyCompact(num3),
				["height"] = num4,
				["title"] = RuMonthShort[num2 - 1]
			});
		}
		return arr;
	}

	private static async Task<JArray> BuildOrgChartAsync(ServerBD db, sbyte orgKind, long maxWealthHint, DateTime now)
	{
		JArray arr = new JArray();
		int year = now.Year;
		var list = await LinqToDBAsyncCompatibility.ToListAsync(from x in db.ForbesOrgHistory
			where x.OrgKind == orgKind && x.PeriodStart.Year == year
			group x by x.PeriodStart.Month into g
			select new
			{
				Month = g.Key,
				Wealth = g.Sum((ForbesOrgHistories x) => x.TotalWealth)
			});
		Dictionary<int, long> dictionary = new Dictionary<int, long>();
		foreach (var item in list)
		{
			if (item.Month >= 1 && item.Month <= 12)
			{
				dictionary[item.Month] = item.Wealth;
			}
		}
		long num = ((dictionary.Count > 0) ? dictionary.Values.Max() : 0);
		if (num < 1)
		{
			num = ((maxWealthHint > 0) ? maxWealthHint : 1);
		}
		for (int num2 = 1; num2 <= 12; num2++)
		{
			long num3 = (dictionary.TryGetValue(num2, out var value) ? value : 0);
			int num4 = (int)Math.Min(100L, num3 * 100 / num);
			arr.Add(new JObject
			{
				["amount"] = FormatMoneyCompact(num3),
				["height"] = num4,
				["title"] = RuMonthShort[num2 - 1]
			});
		}
		return arr;
	}

	private static async Task<string> BuildPanelJsonAsync(ServerBD db, List<ForbesData> topPanel, DateTime now)
	{
		Dictionary<int, ushort> prevPlayerRanks = await LoadPlayerPrevMonthRanksAsync(db, now);
		Dictionary<int, ushort> prevOrgRanks = await LoadOrgPrevMonthRanksAsync(db, 1, now);
		List<int> uuids = (from x in topPanel
			where x.CharacterUuid > 0
			select x.CharacterUuid).Distinct().ToList();
		Dictionary<int, string> bizDisplayByUuid = BuildBizDisplayByUuid(uuids);
		(Dictionary<int, int>, Dictionary<int, int>, Dictionary<int, string>) tuple = await LoadFamilyMapsAsync(db, uuids);
		ForbesData forbesData = topPanel.FirstOrDefault((ForbesData x) => x.CharacterUuid > 0);
		string text = "—";
		string text2 = "—";
		JArray peopleRows = new JArray();
		ushort num = 1;
		foreach (ForbesData item in topPanel)
		{
			if (item.CharacterUuid > 0)
			{
				string text3 = RankChangeLabel(TryGetPrevMonthRank(prevPlayerRanks, item.CharacterUuid), num);
				string text4 = ResolveBizDisplay(item, bizDisplayByUuid);
				string text5 = ResolveFamilyDisplay(item.CharacterUuid, tuple.Item1, tuple.Item2, tuple.Item3);
				if (forbesData != null && item.CharacterUuid == forbesData.CharacterUuid)
				{
					text = text4;
					text2 = text5;
				}
				peopleRows.Add(new JObject
				{
					["rank"] = num.ToString(CultureInfo.InvariantCulture),
					["name"] = DisplayName(item.Name),
					["staticId"] = item.CharacterUuid.ToString(CultureInfo.InvariantCulture),
					["level"] = item.Lvl.ToString(CultureInfo.InvariantCulture),
					["business"] = text4,
					["family"] = text5,
					["money"] = FormatMoneyCompact(item.SumMoney),
					["change"] = text3,
					["avatar"] = "https://cdn.trace-rp.com/img/avatar/male.svg"
				});
				num++;
			}
		}
		JObject leaderPeople;
		if (forbesData != null)
		{
			ushort? prevRank = TryGetPrevMonthRank(prevPlayerRanks, forbesData.CharacterUuid);
			leaderPeople = new JObject
			{
				["name"] = DisplayName(forbesData.Name),
				["staticId"] = forbesData.CharacterUuid.ToString(CultureInfo.InvariantCulture),
				["level"] = forbesData.Lvl.ToString(CultureInfo.InvariantCulture),
				["business"] = text,
				["family"] = text2,
				["money"] = FormatMoneyCompact(forbesData.SumMoney),
				["avatar"] = "https://cdn.trace-rp.com/img/avatar/male.svg",
				["rankChange"] = RankChangeLabel(prevRank, 1)
			};
		}
		else
		{
			leaderPeople = new JObject
			{
				["name"] = "",
				["staticId"] = "",
				["level"] = "0",
				["business"] = "—",
				["family"] = "—",
				["money"] = FormatMoneyCompact(0L),
				["avatar"] = "https://cdn.trace-rp.com/img/avatar/male.svg",
				["rankChange"] = "—"
			};
		}
		long maxWealthHint = topPanel.Where((ForbesData x) => x.CharacterUuid > 0).Sum((ForbesData x) => x.SumMoney);
		JArray chartPeople = await BuildPeopleChartAsync(db, maxWealthHint, now);
		List<global::Database.Organizations> orgList = await LinqToDBAsyncCompatibility.ToListAsync(db.Organizations.OrderByDescending((global::Database.Organizations x) => x.Money).Take(100));
		List<int> ownerUuids = (from x in orgList
			select x.OwnerUUID into x
			where x > 0
			select x).Distinct().ToList();
		Dictionary<int, string> ownerNames = (await LinqToDBAsyncCompatibility.ToListAsync(from c in db.Characters
			where ownerUuids.Contains(c.Uuid)
			select new { c.Uuid, c.Firstname, c.Lastname })).ToDictionary(x => x.Uuid, x => DisplayName(x.Firstname + "_" + x.Lastname));
		List<int> orgIdsForMembers = orgList.Select((global::Database.Organizations x) => x.Organization).Distinct().ToList();
		Dictionary<int, int> memberCountByOrg = new Dictionary<int, int>();
		if (orgIdsForMembers.Count > 0)
		{
			foreach (var item2 in await LinqToDBAsyncCompatibility.ToListAsync(from r in db.Orgranks
				where orgIdsForMembers.Contains(r.Id)
				group r by r.Id into g
				select new
				{
					OrgId = g.Key,
					Cnt = g.Count()
				}))
			{
				memberCountByOrg[item2.OrgId] = item2.Cnt;
			}
		}
		JArray orgRows = new JArray();
		ushort num2 = 1;
		foreach (global::Database.Organizations item3 in orgList)
		{
			ownerNames.TryGetValue(item3.OwnerUUID, out var value);
			if (string.IsNullOrEmpty(value))
			{
				value = "—";
			}
			long valueOrDefault = item3.Money.GetValueOrDefault();
			int num3 = (memberCountByOrg.TryGetValue(item3.Organization, out var value2) ? value2 : 0);
			ushort? prevRank2 = TryGetPrevMonthRank(prevOrgRanks, item3.Organization);
			orgRows.Add(new JObject
			{
				["rank"] = num2.ToString(CultureInfo.InvariantCulture),
				["name"] = item3.Name ?? "",
				["tag"] = "",
				["leader"] = value,
				["staticId"] = item3.OwnerUUID.ToString(CultureInfo.InvariantCulture),
				["money"] = FormatMoneyCompact(valueOrDefault),
				["change"] = RankChangeLabel(prevRank2, num2),
				["logoUrl"] = item3.LogoUrl ?? "",
				["members"] = num3.ToString(CultureInfo.InvariantCulture),
				["level"] = (item3.OfficeUP.HasValue ? item3.OfficeUP.Value.ToString(CultureInfo.InvariantCulture) : "")
			});
			num2++;
		}
		global::Database.Organizations organizations = orgList.FirstOrDefault();
		long maxWealthHint2 = orgList.Sum((global::Database.Organizations x) => x.Money.GetValueOrDefault());
		JObject leaderOrg;
		if (organizations != null)
		{
			ownerNames.TryGetValue(organizations.OwnerUUID, out var value3);
			if (string.IsNullOrEmpty(value3))
			{
				value3 = "—";
			}
			long valueOrDefault2 = organizations.Money.GetValueOrDefault();
			int num4 = (memberCountByOrg.TryGetValue(organizations.Organization, out var value4) ? value4 : 0);
			leaderOrg = new JObject
			{
				["name"] = organizations.Name ?? "",
				["tag"] = "",
				["leaderName"] = value3,
				["staticId"] = organizations.OwnerUUID.ToString(CultureInfo.InvariantCulture),
				["money"] = FormatMoneyCompact(valueOrDefault2),
				["members"] = num4.ToString(CultureInfo.InvariantCulture),
				["logoUrl"] = organizations.LogoUrl ?? ""
			};
		}
		else
		{
			leaderOrg = new JObject
			{
				["name"] = "",
				["tag"] = "",
				["leaderName"] = "",
				["staticId"] = "",
				["money"] = FormatMoneyCompact(0L),
				["members"] = "",
				["logoUrl"] = ""
			};
		}
		JArray value5 = await BuildOrgChartAsync(db, 1, maxWealthHint2, now);
		return new JObject
		{
			["people"] = new JObject
			{
				["leader"] = leaderPeople,
				["rows"] = peopleRows,
				["chartMonths"] = chartPeople,
				["chartTitle"] = "Изменения состояния за год"
			},
			["organizations"] = new JObject
			{
				["leader"] = leaderOrg,
				["rows"] = orgRows,
				["chartMonths"] = value5,
				["chartTitle"] = "Изменения состояния за год"
			}
		}.ToString(Formatting.None);
	}

	public static void OnLoad(ExtPlayer player)
	{
		if (player.IsCharacterData())
		{
			if (IsForbesTopEmpty())
			{
				UpdateData(force: true);
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null)
			{
				sessionData.oldForbesPanel = ForbesPanelJson;
			}
			ClientEvents.client_phone_forbes_init(player, ForbesTopString);
			ClientEvents.client_gta5devmenu_forbes_init(player, ForbesPanelJson);
		}
	}
}
