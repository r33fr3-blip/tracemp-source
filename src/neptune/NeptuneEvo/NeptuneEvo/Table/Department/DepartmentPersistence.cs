using System.Collections.Generic;
using System.Data;
using System.Linq;
using NeptuneEvo.Database.Models;
using NeptuneEvo.Fractions;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Organizations;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Table.Models;
using NeptuneEvo.Utils;
using Newtonsoft.Json;

namespace NeptuneEvo.Table.Department;

public static class DepartmentPersistence
{
	public static Dictionary<int, DepartmentData> Deserialize(string? json)
	{
		if (string.IsNullOrWhiteSpace(json) || json == "null")
		{
			return new Dictionary<int, DepartmentData>();
		}
		try
		{
			return JsonConvert.DeserializeObject<Dictionary<int, DepartmentData>>(json) ?? new Dictionary<int, DepartmentData>();
		}
		catch
		{
			return new Dictionary<int, DepartmentData>();
		}
	}

	public static string Serialize(Dictionary<int, DepartmentData> departments)
	{
		return JsonConvert.SerializeObject(departments ?? new Dictionary<int, DepartmentData>());
	}

	public static int ReadMemberDepartmentId(DataRow row)
	{
		if (!row.Table.Columns.Contains("department_id"))
		{
			return 0;
		}
		return NeptuneEvo.Utils.Repository.SafeConvertToInt32(row, "department_id");
	}

	public static int ReadMemberDepartmentRank(DataRow row)
	{
		if (!row.Table.Columns.Contains("department_rank"))
		{
			return 0;
		}
		return NeptuneEvo.Utils.Repository.SafeConvertToInt32(row, "department_rank");
	}

	public static void SaveFractionDepartments(int fractionId, Dictionary<int, DepartmentData> departments)
	{
		if (fractionId > 0)
		{
			LatestSqlWrites.Put("fraction-departments:" + fractionId, "UPDATE fractions SET departments=@d WHERE id=@u", ("@u", fractionId), ("@d", Serialize(departments)));
		}
	}

	public static void SaveOrganizationDepartments(int organizationId, Dictionary<int, DepartmentData> departments)
	{
		if (organizationId > 0)
		{
			LatestSqlWrites.Put("organization-departments:" + organizationId, "UPDATE organizations SET departments=@d WHERE Organization=@u", ("@u", organizationId), ("@d", Serialize(departments)));
		}
	}

	public static void PersistMemberDepartment(TableSideKind side, int uuid, int departmentId)
	{
		if (uuid > 0)
		{
			bool flag = side != TableSideKind.Fraction;
			MemberData memberData = (flag ? ((MemberData)NeptuneEvo.Organizations.Manager.FindOrganizationMemberData(uuid)) : ((MemberData)NeptuneEvo.Fractions.Manager.FindFractionMemberData(uuid)));
			if (memberData != null)
			{
				Members.TrySave(memberData, flag);
			}
		}
	}

	public static void SaveAllLoaded()
	{
		foreach (int item in NeptuneEvo.Fractions.Manager.Fractions.Keys.ToList())
		{
			FractionData fractionData = NeptuneEvo.Fractions.Manager.GetFractionData(item);
			if (fractionData != null)
			{
				SaveFractionDepartments(fractionData.Id, fractionData.Departments);
			}
		}
		foreach (OrganizationData item2 in NeptuneEvo.Organizations.Manager.EnumerateOrganizations())
		{
			SaveOrganizationDepartments(item2.Id, item2.Departments);
		}
	}
}
