using System;
using System.Collections.Generic;
using System.Linq;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Debugs;
using NeptuneEvo.Fractions;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Fractions.Table.Rank;
using NeptuneEvo.Handles;
using NeptuneEvo.Organizations;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Organizations.Player;
using NeptuneEvo.Organizations.Table.Rank;
using NeptuneEvo.Table.Models;
using Newtonsoft.Json;

namespace NeptuneEvo.Table.Stock;

public static class StockAccessRepository
{
	public static readonly int[] TakePermissionIds = new int[5] { 28, 29, 30, 31, 32 };

	public static bool IsTakePermission(int id)
	{
		return TakePermissionIds.Contains(id);
	}

	public static List<object> FilterAccessList(List<int> accessList)
	{
		List<object> list = new List<object>();
		int[] takePermissionIds = TakePermissionIds;
		foreach (int num in takePermissionIds)
		{
			list.Add(new
			{
				id = num,
				enabled = (accessList?.Contains(num) ?? false)
			});
		}
		return list;
	}

	public static Dictionary<int, int> ParseAccessUpdate(string json)
	{
		Dictionary<int, int> dictionary = JsonConvert.DeserializeObject<Dictionary<int, int>>(json);
		if (dictionary == null)
		{
			return new Dictionary<int, int>();
		}
		return dictionary.Where((KeyValuePair<int, int> p) => IsTakePermission(p.Key)).ToDictionary((KeyValuePair<int, int> p) => p.Key, (KeyValuePair<int, int> p) => p.Value);
	}

	public static void FractionRankAccessLoad(ExtPlayer player, int rankId)
	{
		try
		{
			FractionData fractionData = player.GetFractionData();
			FractionMemberData fractionMemberData = player.GetFractionMemberData();
			if (fractionData != null && fractionMemberData != null && fractionData.IsLeader(fractionMemberData.Rank) && fractionData.Ranks.ContainsKey(rankId))
			{
				List<int> access = Repository.GetAccess(fractionData.Ranks[rankId].Access);
				ClientEvents.client_frac_main_stockRankAccessInit(player, rankId, JsonConvert.SerializeObject(FilterAccessList(access)));
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	public static void FractionRankAccessSave(ExtPlayer player, int rankId, string json)
	{
		try
		{
			FractionData fractionData = player.GetFractionData();
			FractionMemberData fractionMemberData = player.GetFractionMemberData();
			if (fractionData != null && fractionMemberData != null && fractionData.IsLeader(fractionMemberData.Rank))
			{
				Dictionary<int, int> dictionary = ParseAccessUpdate(json);
				if (dictionary.Count != 0)
				{
					NeptuneEvo.Fractions.Table.Rank.Repository.UpdateRankAccess(player, rankId, JsonConvert.SerializeObject(dictionary));
				}
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	public static void FractionMemberAccessLoad(ExtPlayer player, int memberUuid)
	{
		try
		{
			FractionData fractionData = player.GetFractionData();
			FractionMemberData fractionMemberData = player.GetFractionMemberData();
			if (fractionData != null && fractionMemberData != null && fractionData.IsLeader(fractionMemberData.Rank) && NeptuneEvo.Fractions.Manager.AllMembers.ContainsKey(fractionData.Id))
			{
				FractionMemberData fractionMemberData2 = NeptuneEvo.Fractions.Manager.AllMembers[fractionData.Id].FirstOrDefault((FractionMemberData m) => m.UUID == memberUuid);
				if (fractionMemberData2 != null)
				{
					ClientEvents.client_frac_main_stockMemberAccessInit(player, memberUuid, JsonConvert.SerializeObject(fractionMemberData2.Access ?? new List<RankToAccess>()), JsonConvert.SerializeObject(fractionMemberData2.Lock ?? new List<RankToAccess>()));
				}
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	public static void FractionMemberAccessSave(ExtPlayer player, int memberUuid, string json)
	{
		try
		{
			FractionData fractionData = player.GetFractionData();
			FractionMemberData fractionMemberData = player.GetFractionMemberData();
			if (fractionData != null && fractionMemberData != null && fractionData.IsLeader(fractionMemberData.Rank))
			{
				Dictionary<int, int> dictionary = ParseAccessUpdate(json);
				if (dictionary.Count != 0)
				{
					NeptuneEvo.Fractions.Table.Rank.Repository.UpdateMemberRankAccess(player, memberUuid, JsonConvert.SerializeObject(dictionary));
				}
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	public static void OrganizationRankAccessLoad(ExtPlayer player, int rankId)
	{
		try
		{
			OrganizationData organizationData = player.GetOrganizationData();
			if (organizationData != null && organizationData.IsLeader(player.GetUUID()) && organizationData.Ranks.ContainsKey(rankId))
			{
				List<int> access = Repository.GetAccess(organizationData.Ranks[rankId].Access);
				ClientEvents.client_org_main_stockRankAccessInit(player, rankId, JsonConvert.SerializeObject(FilterAccessList(access)));
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	public static void OrganizationRankAccessSave(ExtPlayer player, int rankId, string json)
	{
		try
		{
			OrganizationData organizationData = player.GetOrganizationData();
			if (organizationData != null && organizationData.IsLeader(player.GetUUID()))
			{
				Dictionary<int, int> dictionary = ParseAccessUpdate(json);
				if (dictionary.Count != 0)
				{
					NeptuneEvo.Organizations.Table.Rank.Repository.UpdateRankAccess(player, rankId, JsonConvert.SerializeObject(dictionary));
				}
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	public static void OrganizationMemberAccessLoad(ExtPlayer player, int memberUuid)
	{
		try
		{
			OrganizationData organizationData = player.GetOrganizationData();
			if (organizationData != null && organizationData.IsLeader(player.GetUUID()) && NeptuneEvo.Organizations.Manager.AllMembers.ContainsKey(organizationData.Id))
			{
				OrganizationMemberData organizationMemberData = NeptuneEvo.Organizations.Manager.AllMembers[organizationData.Id].FirstOrDefault((OrganizationMemberData m) => m.UUID == memberUuid);
				if (organizationMemberData != null)
				{
					ClientEvents.client_org_main_stockMemberAccessInit(player, memberUuid, JsonConvert.SerializeObject(organizationMemberData.Access ?? new List<RankToAccess>()), JsonConvert.SerializeObject(organizationMemberData.Lock ?? new List<RankToAccess>()));
				}
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	public static void OrganizationMemberAccessSave(ExtPlayer player, int memberUuid, string json)
	{
		try
		{
			OrganizationData organizationData = player.GetOrganizationData();
			if (organizationData != null && organizationData.IsLeader(player.GetUUID()))
			{
				Dictionary<int, int> dictionary = ParseAccessUpdate(json);
				if (dictionary.Count != 0)
				{
					NeptuneEvo.Organizations.Table.Rank.Repository.UpdateMemberRankAccess(player, memberUuid, JsonConvert.SerializeObject(dictionary));
				}
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}
}
