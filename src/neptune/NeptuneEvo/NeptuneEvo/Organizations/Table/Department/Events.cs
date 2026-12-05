using GTANetworkAPI;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using NeptuneEvo.Table.Department;
using NeptuneEvo.Table.Models;

namespace NeptuneEvo.Organizations.Table.Department;

public class Events : Script
{
	[CustomEvent("server.org.main.departmentsLoad")]
	public void DepartmentsLoad(ExtPlayer player)
	{
		Repository.DepartmentsLoad(player, TableSideKind.Organization);
	}

	[CustomEvent("server.org.main.createDepartment")]
	public void CreateDepartment(ExtPlayer player, string name, string tag)
	{
		if (InboundArgs.server_org_main_createDepartmentArgs.TryParse(new object[2] { name, tag }, out var dto, out var _))
		{
			Repository.CreateDepartment(player, TableSideKind.Organization, dto.A0, dto.A1);
		}
	}

	[CustomEvent("server.org.main.deleteDepartment")]
	public void DeleteDepartment(ExtPlayer player, int departmentId, int transferDepartmentId)
	{
		if (InboundArgs.server_org_main_deleteDepartmentArgs.TryParse(new object[2] { departmentId, transferDepartmentId }, out var dto, out var _))
		{
			Repository.DeleteDepartment(player, TableSideKind.Organization, dto.A0, dto.A1);
		}
	}

	[CustomEvent("server.org.main.assignDepartment")]
	public void AssignDepartment(ExtPlayer player, int targetUuid, int departmentId, int departmentRank, string comment)
	{
		if (InboundArgs.server_org_main_assignDepartmentArgs.TryParse(new object[4]
		{
			targetUuid,
			departmentId,
			departmentRank,
			comment ?? ""
		}, out var dto, out var _))
		{
			Repository.AssignDepartment(player, TableSideKind.Organization, dto.A0, dto.A1, dto.A2, dto.A3);
		}
	}
}
