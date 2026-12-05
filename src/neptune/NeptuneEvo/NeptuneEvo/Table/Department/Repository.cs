using System;
using System.Collections.Generic;
using System.Linq;
using NeptuneEvo.Character;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.CustomEvents.Generated.Payloads;
using NeptuneEvo.Fractions;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Fractions.Table.Logs;
using NeptuneEvo.Fractions.Table.Player;
using NeptuneEvo.Handles;
using NeptuneEvo.Organizations;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Organizations.Player;
using NeptuneEvo.Organizations.Table.Logs;
using NeptuneEvo.Organizations.Table.Player;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Table.Models;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Table.Department;

public static class Repository
{
	public static void DepartmentsLoad(ExtPlayer player, TableSideKind side)
	{
		SendDepartmentsList(player, side);
	}

	public static void CreateDepartment(ExtPlayer player, TableSideKind side, string name, string tag)
	{
		if (!player.IsCharacterData())
		{
			return;
		}
		FractionData fractionData2;
		OrganizationData orgData;
		OrganizationMemberData orgMember;
		if (!TryNormalizeDepartmentName(name, out name, out string error))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, error, 3000);
		}
		else if (side == TableSideKind.Fraction)
		{
			FractionMemberData fractionMemberData = player.GetFractionMemberData();
			FractionData fractionData = ((fractionMemberData == null) ? null : NeptuneEvo.Fractions.Manager.GetFractionData(fractionMemberData.Id));
			if (fractionData == null || !HasDepartmentAccess(side, player, RankToAccess.CreateDepartment, out fractionData2, out orgData, out FractionMemberData fracMember, out orgMember) || fracMember == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Нет доступа", 3000);
				return;
			}
			if (fractionData.Departments.Count >= NeptuneEvo.Table.Repository.DepartmentsMax)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Достигнут лимит отделов", 3000);
				return;
			}
			int key = fractionData.Departments.Keys.DefaultIfEmpty(0).Max() + 1;
			fractionData.Departments[key] = new DepartmentData
			{
				Name = name
			};
			DepartmentPersistence.SaveFractionDepartments(fractionData.Id, fractionData.Departments);
			SendDepartmentsList(player, side);
		}
		else
		{
			OrganizationMemberData organizationMemberData = player.GetOrganizationMemberData();
			OrganizationData organizationData = ((organizationMemberData == null) ? null : NeptuneEvo.Organizations.Manager.GetOrganizationData(organizationMemberData.Id));
			if (organizationData == null || !HasDepartmentAccess(side, player, RankToAccess.CreateDepartment, out fractionData2, out orgData, out FractionMemberData _, out orgMember))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Нет доступа", 3000);
				return;
			}
			if (organizationData.Departments.Count >= NeptuneEvo.Table.Repository.DepartmentsMax)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Достигнут лимит отделов", 3000);
				return;
			}
			int key2 = organizationData.Departments.Keys.DefaultIfEmpty(0).Max() + 1;
			organizationData.Departments[key2] = new DepartmentData
			{
				Name = name
			};
			DepartmentPersistence.SaveOrganizationDepartments(organizationData.Id, organizationData.Departments);
			SendDepartmentsList(player, side);
		}
	}

	public static void DeleteDepartment(ExtPlayer player, TableSideKind side, int departmentId, int transferDepartmentId)
	{
		if (!player.IsCharacterData())
		{
			return;
		}
		if (!TryGetDepartment(side, player, departmentId, RankToAccess.DeleteDepartment, out FractionData fractionData, out OrganizationData orgData, out DepartmentData _))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Отдел не найден", 3000);
			return;
		}
		if (side == TableSideKind.Fraction && fractionData != null)
		{
			ReassignFractionMembers(fractionData.Id, departmentId, transferDepartmentId);
			fractionData.Departments.Remove(departmentId);
			DepartmentPersistence.SaveFractionDepartments(fractionData.Id, fractionData.Departments);
		}
		else if (orgData != null)
		{
			ReassignOrganizationMembers(orgData.Id, departmentId, transferDepartmentId);
			orgData.Departments.Remove(departmentId);
			DepartmentPersistence.SaveOrganizationDepartments(orgData.Id, orgData.Departments);
		}
		SendDepartmentsList(player, side);
	}

	public static void AssignDepartment(ExtPlayer player, TableSideKind side, int targetUuid, int departmentId, int departmentRank, string comment = "")
	{
		if (!player.IsCharacterData())
		{
			return;
		}
		comment = (comment ?? "").Trim();
		departmentRank = 0;
		FractionData fractionData2;
		OrganizationData orgData;
		FractionMemberData fracMember;
		OrganizationMemberData orgMember;
		if (side == TableSideKind.Fraction)
		{
			FractionMemberData fractionMemberData = player.GetFractionMemberData();
			FractionData fractionData = ((fractionMemberData == null) ? null : NeptuneEvo.Fractions.Manager.GetFractionData(fractionMemberData.Id));
			if (fractionData == null || !HasDepartmentAccess(side, player, RankToAccess.InviteDepartment, out fractionData2, out orgData, out fracMember, out orgMember))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Нет доступа", 3000);
				return;
			}
			if (departmentId > 0 && !fractionData.Departments.ContainsKey(departmentId))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Отдел не найден", 3000);
				return;
			}
			if (!SetDepartment(fractionData.Id, targetUuid, departmentId))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось назначить отдел", 3000);
				return;
			}
			FractionMemberData fractionMemberData2 = NeptuneEvo.Fractions.Manager.GetFractionMemberData(targetUuid, fractionData.Id);
			string text;
			if (departmentId <= 0)
			{
				text = "Без отдела";
			}
			else
			{
				text = (fractionData.Departments.TryGetValue(departmentId, out DepartmentData value) ? value.Name : $"#{departmentId}");
			}
			string text2 = (string.IsNullOrEmpty(comment) ? $"Изменил отдел игроку {fractionMemberData2?.Name ?? targetUuid.ToString()} ({targetUuid}): {text}" : $"Изменил отдел игроку {fractionMemberData2?.Name ?? targetUuid.ToString()} ({targetUuid}): {text}. {comment}");
			NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.SetRank, text2);
			NeptuneEvo.Fractions.Table.Player.Repository.UpdateMember(player, fractionData.Id, targetUuid);
			SendDepartmentsList(player, side);
		}
		else
		{
			OrganizationMemberData organizationMemberData = player.GetOrganizationMemberData();
			OrganizationData organizationData = ((organizationMemberData == null) ? null : NeptuneEvo.Organizations.Manager.GetOrganizationData(organizationMemberData.Id));
			if (organizationData == null || !HasDepartmentAccess(side, player, RankToAccess.InviteDepartment, out fractionData2, out orgData, out fracMember, out orgMember))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Нет доступа", 3000);
				return;
			}
			if (departmentId > 0 && !organizationData.Departments.ContainsKey(departmentId))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Отдел не найден", 3000);
				return;
			}
			if (!SetOrganizationDepartment(organizationData.Id, targetUuid, departmentId))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось назначить отдел", 3000);
				return;
			}
			OrganizationMemberData organizationMemberData2 = NeptuneEvo.Organizations.Manager.GetOrganizationMemberData(targetUuid, organizationData.Id);
			string text3;
			if (departmentId <= 0)
			{
				text3 = "Без отдела";
			}
			else
			{
				text3 = (organizationData.Departments.TryGetValue(departmentId, out DepartmentData value2) ? value2.Name : $"#{departmentId}");
			}
			string text4 = (string.IsNullOrEmpty(comment) ? $"Изменил отдел игроку {organizationMemberData2?.Name ?? targetUuid.ToString()} ({targetUuid}): {text3}" : $"Изменил отдел игроку {organizationMemberData2?.Name ?? targetUuid.ToString()} ({targetUuid}): {text3}. {comment}");
			NeptuneEvo.Organizations.Table.Logs.Repository.AddLogs(player, OrganizationLogsType.SetRank, text4);
			NeptuneEvo.Organizations.Table.Player.Repository.UpdateMember(player, organizationData.Id, targetUuid);
			SendDepartmentsList(player, side);
		}
	}

	public static bool SetDepartment(int fracId, int uuid, int departmentId, bool isSave = true)
	{
		FractionMemberData fractionMemberData = NeptuneEvo.Fractions.Manager.GetFractionMemberData(uuid, fracId);
		if (fractionMemberData == null)
		{
			return false;
		}
		fractionMemberData.DepartmentId = Math.Max(0, departmentId);
		fractionMemberData.DepartmentRank = 0;
		fractionMemberData.IsSave = true;
		ExtPlayer playerByUUID = Main.GetPlayerByUUID(uuid);
		if (playerByUUID != null)
		{
			FractionMemberData fractionMemberData2 = playerByUUID.GetFractionMemberData();
			if (fractionMemberData2 != null)
			{
				fractionMemberData2.DepartmentId = fractionMemberData.DepartmentId;
				fractionMemberData2.DepartmentRank = 0;
			}
		}
		if (isSave)
		{
			DepartmentPersistence.PersistMemberDepartment(TableSideKind.Fraction, uuid, fractionMemberData.DepartmentId);
		}
		return true;
	}

	public static bool SetOrganizationDepartment(int orgId, int uuid, int departmentId, bool isSave = true)
	{
		OrganizationMemberData organizationMemberData = NeptuneEvo.Organizations.Manager.GetOrganizationMemberData(uuid, orgId);
		if (organizationMemberData == null)
		{
			return false;
		}
		organizationMemberData.DepartmentId = Math.Max(0, departmentId);
		organizationMemberData.DepartmentRank = 0;
		organizationMemberData.IsSave = true;
		ExtPlayer playerByUUID = Main.GetPlayerByUUID(uuid);
		if (playerByUUID != null)
		{
			OrganizationMemberData organizationMemberData2 = playerByUUID.GetOrganizationMemberData();
			if (organizationMemberData2 != null)
			{
				organizationMemberData2.DepartmentId = organizationMemberData.DepartmentId;
				organizationMemberData2.DepartmentRank = 0;
			}
		}
		if (isSave)
		{
			DepartmentPersistence.PersistMemberDepartment(TableSideKind.Organization, uuid, organizationMemberData.DepartmentId);
		}
		return true;
	}

	private static void ReassignFractionMembers(int fracId, int fromDepartmentId, int transferDepartmentId)
	{
		if (!NeptuneEvo.Fractions.Manager.AllMembers.TryGetValue(fracId, out List<FractionMemberData> value))
		{
			return;
		}
		foreach (FractionMemberData item in value.Where((FractionMemberData m) => m.DepartmentId == fromDepartmentId))
		{
			SetDepartment(fracId, item.UUID, transferDepartmentId);
		}
	}

	private static void ReassignOrganizationMembers(int orgId, int fromDepartmentId, int transferDepartmentId)
	{
		if (!NeptuneEvo.Organizations.Manager.AllMembers.TryGetValue(orgId, out List<OrganizationMemberData> value))
		{
			return;
		}
		foreach (OrganizationMemberData item in value.Where((OrganizationMemberData m) => m.DepartmentId == fromDepartmentId))
		{
			SetOrganizationDepartment(orgId, item.UUID, transferDepartmentId);
		}
	}

	private static bool TryGetDepartment(TableSideKind side, ExtPlayer player, int departmentId, RankToAccess command, out FractionData? fractionData, out OrganizationData? orgData, out DepartmentData department)
	{
		fractionData = null;
		orgData = null;
		department = null;
		FractionData fractionData2;
		OrganizationData orgData2;
		FractionMemberData fracMember;
		OrganizationMemberData orgMember;
		if (side == TableSideKind.Fraction)
		{
			FractionMemberData fractionMemberData = player.GetFractionMemberData();
			fractionData = ((fractionMemberData == null) ? null : NeptuneEvo.Fractions.Manager.GetFractionData(fractionMemberData.Id));
			if (fractionData == null || !HasDepartmentAccess(side, player, command, out fractionData2, out orgData2, out fracMember, out orgMember))
			{
				return false;
			}
			if (!fractionData.Departments.TryGetValue(departmentId, out DepartmentData value))
			{
				return false;
			}
			department = value;
			return true;
		}
		OrganizationMemberData organizationMemberData = player.GetOrganizationMemberData();
		orgData = ((organizationMemberData == null) ? null : NeptuneEvo.Organizations.Manager.GetOrganizationData(organizationMemberData.Id));
		if (orgData == null || !HasDepartmentAccess(side, player, command, out fractionData2, out orgData2, out fracMember, out orgMember))
		{
			return false;
		}
		if (!orgData.Departments.TryGetValue(departmentId, out DepartmentData value2))
		{
			return false;
		}
		department = value2;
		return true;
	}

	private static bool HasDepartmentAccess(TableSideKind side, ExtPlayer player, RankToAccess command, out FractionData? fractionData, out OrganizationData? orgData, out FractionMemberData? fracMember, out OrganizationMemberData? orgMember)
	{
		fractionData = null;
		orgData = null;
		fracMember = null;
		orgMember = null;
		if (side == TableSideKind.Fraction)
		{
			fracMember = player.GetFractionMemberData();
			fractionData = ((fracMember == null) ? null : NeptuneEvo.Fractions.Manager.GetFractionData(fracMember.Id));
			if (fractionData == null || fracMember == null)
			{
				return false;
			}
			if (!fractionData.IsLeader(fracMember.Rank))
			{
				return player.IsFractionAccess(command, notify: false);
			}
			return true;
		}
		orgMember = player.GetOrganizationMemberData();
		orgData = ((orgMember == null) ? null : NeptuneEvo.Organizations.Manager.GetOrganizationData(orgMember.Id));
		if (orgData == null)
		{
			return false;
		}
		if (!orgData.IsLeader(player.GetUUID()))
		{
			return player.IsOrganizationAccess(command, notify: false);
		}
		return true;
	}

	private static void SendDepartmentsList(ExtPlayer player, TableSideKind side)
	{
		if (side == TableSideKind.Fraction)
		{
			FractionMemberData fractionMemberData = player.GetFractionMemberData();
			FractionData fractionData = ((fractionMemberData == null) ? null : NeptuneEvo.Fractions.Manager.GetFractionData(fractionMemberData.Id));
			if (fractionData != null)
			{
				Dictionary<int, int> departmentsMembersCount = CountMembersByDepartment(NeptuneEvo.Fractions.Manager.AllMembers.TryGetValue(fractionData.Id, out List<FractionMemberData> value) ? value : new List<FractionMemberData>());
				Dictionary<int, ClientTableDepartmentPayload> departmentData = NeptuneEvo.Table.Repository.GetDepartmentData(fractionData.Departments, departmentsMembersCount);
				ClientEvents.client_frac_main_departmentsInit(player, JsonConvert.SerializeObject(departmentData));
			}
		}
		else
		{
			OrganizationMemberData organizationMemberData = player.GetOrganizationMemberData();
			OrganizationData organizationData = ((organizationMemberData == null) ? null : NeptuneEvo.Organizations.Manager.GetOrganizationData(organizationMemberData.Id));
			if (organizationData != null)
			{
				Dictionary<int, int> departmentsMembersCount2 = CountMembersByDepartment(NeptuneEvo.Organizations.Manager.AllMembers.TryGetValue(organizationData.Id, out List<OrganizationMemberData> value2) ? value2.Cast<MemberData>().ToList() : new List<MemberData>());
				Dictionary<int, ClientTableDepartmentPayload> departmentData2 = NeptuneEvo.Table.Repository.GetDepartmentData(organizationData.Departments, departmentsMembersCount2);
				ClientEvents.client_org_main_departmentsInit(player, JsonConvert.SerializeObject(departmentData2));
			}
		}
	}

	private static Dictionary<int, int> CountMembersByDepartment(IEnumerable<MemberData> members)
	{
		Dictionary<int, int> dictionary = new Dictionary<int, int>();
		foreach (MemberData member in members)
		{
			if (member.DepartmentId > 0)
			{
				dictionary[member.DepartmentId] = ((!dictionary.TryGetValue(member.DepartmentId, out var value)) ? 1 : (value + 1));
			}
		}
		return dictionary;
	}

	private static bool TryNormalizeDepartmentName(string raw, out string name, out string error)
	{
		name = (raw ?? "").Trim();
		if (name.Length < 2 || name.Length > 8)
		{
			error = "Название отдела: 2–8 символов";
			return false;
		}
		error = "";
		return true;
	}
}
