using System.Collections.Generic;
using System.Linq;
using NeptuneEvo.Fractions.Table.Modules;
using NeptuneEvo.Handles;
using NeptuneEvo.Organizations.FamilyZones;
using NeptuneEvo.Organizations.FamilyZones.Models;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Organizations.Player;
using NeptuneEvo.Organizations.Table.Modules.Blacklist;
using NeptuneEvo.Table.Models;
using NeptuneEvo.Table.Modules;

namespace NeptuneEvo.Organizations.Table.Modules;

public static class DataBuilder
{
	public static List<object> BuildRows(ExtPlayer player, string module, OrganizationData organizationData)
	{
		switch (module)
		{
		case "balance":
		case "bonuses":
			return new List<object>();
		case "store":
			return new List<object>
			{
				new
				{
					key = "money",
					title = "Деньги",
					value = $"${organizationData.Money:N0}"
				},
				new
				{
					key = "materials",
					title = "Материалы",
					value = $"{organizationData.Materials}"
				},
				new
				{
					key = "medkits",
					title = "Аптечки",
					value = $"{organizationData.MedKits} шт."
				},
				new
				{
					key = "stock",
					title = "Склад",
					value = (organizationData.IsOpenStock ? "Открыт" : "Закрыт")
				}
			};
		case "blacklist":
			return NeptuneEvo.Organizations.Table.Modules.Blacklist.Repository.GetRows(organizationData.Id);
		case "database":
			return new List<object>
			{
				new
				{
					note = "Поиск через базу данных"
				}
			};
		case "news":
		{
			OrganizationMemberData organizationMemberData = player.GetOrganizationMemberData();
			return NewsHelper.BuildBoardRows(organizationData.BoardsList, organizationMemberData?.UUID ?? 0, player.IsOrganizationAccess(RankToAccess.EditAllTabletWall));
		}
		case "calls":
			return new List<object>();
		case "fines":
			return new List<object>();
		case "cameras":
		case "financing":
		case "taxation":
		case "laws":
		case "deliveries":
		case "dispatcher":
		case "advertisement":
			return OrgModuleRowsHelper.GetOrgModuleRows(module, organizationData);
		case "perkTree":
			return PerkTreeHelper.BuildOrganizationRows(player, organizationData);
		case "contracts":
			return ContractsHelper.BuildOrganizationRows(organizationData);
		case "captureMap":
		{
			int orgId = organizationData.Id;
			int value = Enumerable.Count(NeptuneEvo.Organizations.FamilyZones.Repository.FamilyZones.Values, (FamilyZoneData z) => z.OrganizationId == orgId);
			return new List<object>
			{
				new
				{
					title = "Зон под контролем",
					value = value
				},
				new
				{
					title = "Всего зон",
					value = NeptuneEvo.Organizations.FamilyZones.Repository.FamilyZones.Count
				}
			};
		}
		default:
			return new List<object>
			{
				new
				{
					module = module,
					money = organizationData.Money
				}
			};
		}
	}
}
