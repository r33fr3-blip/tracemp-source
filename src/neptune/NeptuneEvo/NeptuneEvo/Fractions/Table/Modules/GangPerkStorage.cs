using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Database;
using LinqToDB;
using NeptuneEvo.Debugs;
using NeptuneEvo.Fractions.Models;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Fractions.Table.Modules;

public static class GangPerkStorage
{
	private static readonly nLog Log = new nLog("GangPerkStorage");

	private static readonly ConcurrentDictionary<int, HashSet<int>> Cache = new ConcurrentDictionary<int, HashSet<int>>();

	private static readonly ConcurrentDictionary<int, int> ReputationBank = new ConcurrentDictionary<int, int>();

	public static int GetReputationBank(int fractionId)
	{
		return ReputationBank.GetOrAdd(fractionId, (int id) => Enumerable.Count(GangsCapture.GangPoints.Values, (GangsCapture.GangPoint r) => r.GangOwner == id) * 10);
	}

	public static bool TrySpendReputation(int fractionId, int amount)
	{
		if (amount <= 0)
		{
			return false;
		}
		int reputationBank = GetReputationBank(fractionId);
		if (amount > reputationBank)
		{
			return false;
		}
		ReputationBank[fractionId] = reputationBank - amount;
		return true;
	}

	public static void AddReputation(int fractionId, int amount)
	{
		if (amount > 0)
		{
			ReputationBank.AddOrUpdate(fractionId, amount, (int _, int cur) => cur + amount);
		}
	}

	public static bool IsPurchased(int fractionId, int threshold)
	{
		return Cache.GetOrAdd(fractionId, (int _) => new HashSet<int>()).Contains(threshold);
	}

	public static void MarkPurchased(FractionData fractionData, int threshold)
	{
		HashSet<int> orAdd = Cache.GetOrAdd(fractionData.Id, (int _) => new HashSet<int>());
		orAdd.Add(threshold);
		fractionData.GangPerks = orAdd.OrderBy((int v) => v).ToList();
		SaveAsync(fractionData);
	}

	public static void UnmarkPurchased(FractionData fractionData, int threshold)
	{
		HashSet<int> orAdd = Cache.GetOrAdd(fractionData.Id, (int _) => new HashSet<int>());
		orAdd.Remove(threshold);
		fractionData.GangPerks = orAdd.OrderBy((int v) => v).ToList();
		SaveAsync(fractionData);
	}

	public static void LoadFromFraction(FractionData fractionData)
	{
		HashSet<int> orAdd = Cache.GetOrAdd(fractionData.Id, (int _) => new HashSet<int>());
		orAdd.Clear();
		if (fractionData.GangPerks == null)
		{
			return;
		}
		foreach (int gangPerk in fractionData.GangPerks)
		{
			orAdd.Add(gangPerk);
		}
	}

	public static void EnsureLoaded(FractionData fractionData)
	{
		if (!Cache.ContainsKey(fractionData.Id))
		{
			LoadFromFraction(fractionData);
		}
	}

	private static void SaveAsync(FractionData fractionData)
	{
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 1;
			try
			{
				await using ServerBD db = ServerDb.OpenMain();
				string value = JsonConvert.SerializeObject(fractionData.GangPerks ?? new List<int>());
				await db.Fractions.Where((global::Database.Fractions f) => f.Id == fractionData.Id).Set((global::Database.Fractions f) => f.GangPerks, value).UpdateAsync();
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "SaveAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Table\\Modules\\GangPerkStorage.cs", 81) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("GangPerkStorage admit rejected");
		}
	}

	public static async Task LoadAllFromDbAsync()
	{
		_ = 1;
		try
		{
			await using ServerBD db = ServerDb.OpenMain();
			foreach (global::Database.Fractions item in await LinqToDBAsyncCompatibility.ToListAsync(db.Fractions))
			{
				List<int> collection = ParseJson(item.GangPerks);
				Cache[item.Id] = new HashSet<int>(collection);
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	private static List<int> ParseJson(string json)
	{
		if (string.IsNullOrWhiteSpace(json))
		{
			return new List<int>();
		}
		try
		{
			return JsonConvert.DeserializeObject<List<int>>(json) ?? new List<int>();
		}
		catch
		{
			return new List<int>();
		}
	}
}
