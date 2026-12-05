using System.Collections.Generic;
using System.Threading.Tasks;
using NeptuneEvo.Handles;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Table.Modules;

namespace NeptuneEvo.Organizations.Table.Modules;

public static class BalanceHelper
{
	public static void LoadOrganizationBalance(ExtPlayer player, OrganizationData organizationData, string? query = null)
	{
		NeptuneEvo.Table.Modules.BalanceHelper.LoadOrganizationBalance(player, organizationData, query);
	}

	public static void RefreshOrganizationBalance(ExtPlayer player, OrganizationData organizationData)
	{
		NeptuneEvo.Table.Modules.BalanceHelper.RefreshOrganizationBalance(player, organizationData);
	}

	public static Task<List<object>> BuildOrganizationBalanceRows(OrganizationData organizationData, string? query = null)
	{
		return NeptuneEvo.Table.Modules.BalanceHelper.BuildOrganizationBalanceRows(organizationData, query);
	}
}
