using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Database;
using LinqToDB;
using NeptuneEvo.Debugs;
using NeptuneEvo.Fractions;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Organizations;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Table.Models;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Table.Stock;

public static class IssueAccessSyncService
{
	public static void SeedCraftMatrixFromFractionWeapons(FractionData fractionData)
	{
		if (fractionData == null || (fractionData.CraftAccessMatrix?.Items != null && fractionData.CraftAccessMatrix.Items.Count > 0) || !Configs.FractionWeapons.TryGetValue(fractionData.Id, out Dictionary<string, int> value) || value.Count == 0)
		{
			return;
		}
		CraftAccessMatrixData craftAccessMatrixData;
		if (fractionData.CraftAccessMatrix == null)
		{
			craftAccessMatrixData = (fractionData.CraftAccessMatrix = new CraftAccessMatrixData());
		}
		craftAccessMatrixData = fractionData.CraftAccessMatrix;
		if (craftAccessMatrixData.Items == null)
		{
			Dictionary<string, CraftItemAccessRule> dictionary = (craftAccessMatrixData.Items = new Dictionary<string, CraftItemAccessRule>());
		}
		foreach (KeyValuePair<string, int> item in value)
		{
			if (item.Value >= 1)
			{
				if (!fractionData.CraftAccessMatrix.Items.ContainsKey(item.Key))
				{
					fractionData.CraftAccessMatrix.Items[item.Key] = new CraftItemAccessRule();
				}
				fractionData.CraftAccessMatrix.Items[item.Key].MinRank = item.Value;
			}
		}
	}

	public static void EnsureCatalogDefaults(TableData data, IEnumerable<CraftAccessService.CraftCatalogItem> catalog)
	{
		if (data == null || catalog == null)
		{
			return;
		}
		CraftAccessMatrixData craftAccessMatrixData;
		if (data.CraftAccessMatrix == null)
		{
			craftAccessMatrixData = (data.CraftAccessMatrix = new CraftAccessMatrixData());
		}
		craftAccessMatrixData = data.CraftAccessMatrix;
		if (craftAccessMatrixData.Items == null)
		{
			Dictionary<string, CraftItemAccessRule> dictionary = (craftAccessMatrixData.Items = new Dictionary<string, CraftItemAccessRule>());
		}
		foreach (CraftAccessService.CraftCatalogItem item in catalog)
		{
			if (!string.IsNullOrEmpty(item.Key) && !data.CraftAccessMatrix.Items.ContainsKey(item.Key))
			{
				data.CraftAccessMatrix.Items[item.Key] = new CraftItemAccessRule
				{
					MinRank = 1
				};
			}
		}
	}

	public static void ApplyCraftMatrixToFractionWeapons(FractionData fractionData)
	{
		if (fractionData?.CraftAccessMatrix?.Items != null)
		{
			Dictionary<string, int> weapons = fractionData.CraftAccessMatrix.Items.Where((KeyValuePair<string, CraftItemAccessRule> p) => p.Value != null && p.Value.MinRank > 0).ToDictionary((KeyValuePair<string, CraftItemAccessRule> p) => p.Key, (KeyValuePair<string, CraftItemAccessRule> p) => p.Value.MinRank);
			Configs.FractionWeapons[fractionData.Id] = weapons;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				_ = 1;
				try
				{
					await using ServerBD db = ServerDb.OpenMain();
					string value = JsonConvert.SerializeObject(weapons);
					await db.Fractionaccess.Where((Fractionaccesses f) => f.Fraction == fractionData.Id).Set((Fractionaccesses f) => f.Weapons, value).UpdateAsync();
				}
				catch (Exception e)
				{
					NeptuneEvo.Debugs.Repository.Exception(e);
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "ApplyCraftMatrixToFractionWeapons", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Table\\Stock\\IssueAccessSyncService.cs", 71) != TaskQueueAdmitResult.Accepted)
			{
				Main.Log.Write("IssueAccessSyncService admit rejected");
			}
		}
	}

	public static void ApplyCraftMatrixToOrganizationWeapons(OrganizationData organizationData)
	{
		if (organizationData?.CraftAccessMatrix?.Items == null)
		{
			return;
		}
		foreach (KeyValuePair<string, CraftItemAccessRule> item in organizationData.CraftAccessMatrix.Items)
		{
			if (item.Value != null && item.Value.MinRank >= 1 && NeptuneEvo.Organizations.Manager.WeaponsOrgPrice.ContainsKey(item.Key))
			{
				organizationData.Schemes[item.Key] = true;
			}
		}
	}

	public static void EnsureGunStockCatalogDefaults(TableData data, IEnumerable<CraftAccessService.CraftCatalogItem> catalog)
	{
		if (data == null || catalog == null)
		{
			return;
		}
		CraftAccessMatrixData craftAccessMatrixData;
		if (data.GunStockAccessMatrix == null)
		{
			craftAccessMatrixData = (data.GunStockAccessMatrix = new CraftAccessMatrixData());
		}
		craftAccessMatrixData = data.GunStockAccessMatrix;
		if (craftAccessMatrixData.Items == null)
		{
			Dictionary<string, CraftItemAccessRule> dictionary = (craftAccessMatrixData.Items = new Dictionary<string, CraftItemAccessRule>());
		}
		foreach (CraftAccessService.CraftCatalogItem item in catalog)
		{
			if (!string.IsNullOrEmpty(item.Key) && !data.GunStockAccessMatrix.Items.ContainsKey(item.Key))
			{
				data.GunStockAccessMatrix.Items[item.Key] = new CraftItemAccessRule
				{
					MinRank = 1
				};
			}
		}
	}
}
