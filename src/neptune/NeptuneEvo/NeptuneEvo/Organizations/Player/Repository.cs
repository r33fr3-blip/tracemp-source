using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Localization;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Database.Models;
using NeptuneEvo.Debugs;
using NeptuneEvo.Handles;
using NeptuneEvo.Houses;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Table.Department;
using NeptuneEvo.Table.Models;
using NeptuneEvo.World.War;
using Redage.SDK;

namespace NeptuneEvo.Organizations.Player;

public static class Repository
{
	private static readonly nLog Log = new nLog("Repository");

	public static void Init(ExtPlayer player)
	{
		try
		{
			OrganizationMemberData organizationMemberData = Manager.GetOrganizationMemberData(player.GetUUID());
			if (organizationMemberData == null)
			{
				return;
			}
			OrganizationData organizationData = Manager.GetOrganizationData(organizationMemberData.Id);
			if (organizationData == null)
			{
				return;
			}
			organizationMemberData.SetPlayerId(player.Id);
			player.SetOrganizationData(organizationMemberData);
			player.SetSharedData("organization", organizationMemberData.Id);
			player.SetSharedData("family", Main.RgbaToHex(organizationData.Color.Red, organizationData.Color.Green, organizationData.Color.Blue, organizationData.Name ?? ""));
			if (organizationData.OwnerUUID == player.GetUUID())
			{
				player.SetSharedData("leader", true);
				int num = ((organizationData.Ranks.Count > 0) ? organizationData.Ranks.Keys.Max() : 0);
				if (organizationMemberData.Rank != num)
				{
					organizationMemberData.Rank = (byte)num;
					organizationMemberData.IsSave = true;
				}
			}
			else if (organizationData.Ranks.Count > 0 && !organizationData.Ranks.ContainsKey(organizationMemberData.Rank))
			{
				SetRank(organizationMemberData.Id, organizationMemberData.UUID, organizationData.Ranks.Keys.Min());
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	public static void DisconnectOrganization(this ExtPlayer player)
	{
		OrganizationMemberData organizationMemberData = Manager.GetOrganizationMemberData(player.GetUUID()) ?? player.GetOrganizationMemberData();
		if (organizationMemberData != null)
		{
			organizationMemberData.SetPlayerId();
			organizationMemberData.IsSave = true;
		}
	}

	public static bool AddOrganizationMemberData(this ExtPlayer player, int orgId, int rank = 1, string invitedBy = "")
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			OrganizationData organizationData = Manager.GetOrganizationData(orgId);
			if (characterData == null || organizationData == null || !organizationData.Status)
			{
				return false;
			}
			DateTime now = DateTime.Now;
			OrganizationMemberData member = new OrganizationMemberData
			{
				UUID = characterData.UUID,
				Name = player.GetName(),
				Id = orgId,
				Rank = (byte)rank,
				Date = now,
				LastLoginDate = now,
				InvitedBy = (invitedBy ?? "")
			};
			if (!Members.TryAdd(member, organization: true))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
				return false;
			}
			player.RemoveOrganizationMemberData(isBdDell: false);
			Manager.RegisterOrganizationMember(member);
			Init(player);
			WarAudienceIndex.OnPlayerSideChanged(player);
			return true;
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
			return false;
		}
	}

	public static bool RemoveOrganizationMemberData(this ExtPlayer player, bool isBdDell = true)
	{
		OrganizationMemberData organizationMemberData = Manager.GetOrganizationMemberData(player.GetUUID()) ?? player.GetOrganizationMemberData();
		if (organizationMemberData == null)
		{
			return false;
		}
		return RemoveOrganizationMemberData(organizationMemberData.Id, organizationMemberData.UUID, isBdDell);
	}

	public static bool RemoveOrganizationMemberData(int orgId, int uuid, bool isBdDell = true)
	{
		try
		{
			OrganizationMemberData organizationMemberData = Manager.GetOrganizationMemberData(uuid, orgId) ?? Main.GetPlayerByUUID(uuid)?.GetOrganizationMemberData();
			if (organizationMemberData == null || organizationMemberData.Id != orgId)
			{
				return false;
			}
			if (isBdDell && !Members.TryRemove(new OrganizationMemberData[1] { organizationMemberData }, organization: true))
			{
				ExtPlayer playerByUUID = Main.GetPlayerByUUID(uuid);
				if (playerByUUID != null)
				{
					Notify.Send(playerByUUID, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
				}
				return false;
			}
			Manager.RemoveOrganizationMemberData(uuid, orgId);
			ExtPlayer playerByUUID2 = Main.GetPlayerByUUID(uuid);
			if (playerByUUID2 != null)
			{
				playerByUUID2.SetSharedData("organization", 0);
				playerByUUID2.SetSharedData("leader", false);
				playerByUUID2.ResetSharedData("family");
				GarageWorldMarkers.ClearFamily(playerByUUID2);
				playerByUUID2.SetOrganizationData();
				ClientEvents.LeaveRadio(playerByUUID2);
				NeptuneEvo.Chars.Repository.isRadio(playerByUUID2);
				Manager.RemovePlayer(playerByUUID2);
				WarAudienceIndex.OnPlayerSideChanged(playerByUUID2);
			}
			return true;
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
			return false;
		}
	}

	public static OrganizationMemberData? GetOrganizationMemberData(this ExtPlayer player)
	{
		if (player != null)
		{
			return player.OrganizationData;
		}
		return null;
	}

	public static OrganizationData? GetOrganizationData(this ExtPlayer player)
	{
		OrganizationMemberData organizationMemberData = player.GetOrganizationMemberData();
		if (organizationMemberData != null)
		{
			return Manager.GetOrganizationData(organizationMemberData.Id);
		}
		return null;
	}

	public static string GetOrganizationName(this ExtPlayer player)
	{
		OrganizationData organizationData = player.GetOrganizationData();
		if (organizationData != null)
		{
			return organizationData.Name ?? "";
		}
		return string.Empty;
	}

	public static string GetOrganizationRankName(this ExtPlayer player)
	{
		OrganizationMemberData organizationMemberData = player.GetOrganizationMemberData();
		if (organizationMemberData != null)
		{
			return Manager.GetOrganizationRankName(organizationMemberData.Id, organizationMemberData.Rank);
		}
		return string.Empty;
	}

	public static bool IsOrganizationMemberData([NotNullWhen(true)] this ExtPlayer? player)
	{
		if (player != null)
		{
			return player.GetOrganizationMemberData() != null;
		}
		return false;
	}

	public static void SetName(string oldName, string newName, bool isSave = true)
	{
		try
		{
			OrganizationMemberData organizationMemberData = Manager.GetOrganizationMemberData(oldName);
			if (organizationMemberData == null)
			{
				return;
			}
			organizationMemberData.Name = newName;
			if (isSave)
			{
				organizationMemberData.IsSave = true;
			}
			ExtPlayer playerByUUID = Main.GetPlayerByUUID(organizationMemberData.UUID);
			if (playerByUUID != null)
			{
				organizationMemberData = playerByUUID.GetOrganizationMemberData();
				if (organizationMemberData != null)
				{
					organizationMemberData.Name = newName;
				}
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	public static bool SetRank(int orgId, int uuid, int newRank, bool isSave = true)
	{
		OrganizationMemberData organizationMemberData = Manager.GetOrganizationMemberData(uuid, orgId);
		if (organizationMemberData == null)
		{
			return false;
		}
		if (organizationMemberData.Rank == newRank)
		{
			return false;
		}
		organizationMemberData.Rank = (byte)newRank;
		if (isSave)
		{
			organizationMemberData.IsSave = true;
		}
		ExtPlayer playerByUUID = Main.GetPlayerByUUID(uuid);
		if (playerByUUID != null)
		{
			organizationMemberData = playerByUUID.GetOrganizationMemberData();
			if (organizationMemberData != null)
			{
				organizationMemberData.Rank = (byte)newRank;
			}
		}
		return true;
	}

	public static void UpdateAccess(int orgId, int uuid, List<RankToAccess> access, List<RankToAccess> locks, bool isSave = true)
	{
		OrganizationMemberData organizationMemberData = Manager.GetOrganizationMemberData(uuid, orgId);
		if (organizationMemberData == null)
		{
			return;
		}
		organizationMemberData.Access = access;
		organizationMemberData.Lock = locks;
		if (isSave)
		{
			organizationMemberData.IsSave = true;
		}
		ExtPlayer playerByUUID = Main.GetPlayerByUUID(uuid);
		if (playerByUUID != null)
		{
			organizationMemberData = playerByUUID.GetOrganizationMemberData();
			if (organizationMemberData != null)
			{
				organizationMemberData.Access = access;
				organizationMemberData.Lock = locks;
			}
		}
	}

	public static bool SetDepartment(int orgId, int uuid, int departmentId, int rank, bool isSave = true)
	{
		return NeptuneEvo.Table.Department.Repository.SetOrganizationDepartment(orgId, uuid, departmentId, isSave);
	}

	public static bool IsOrganizationAccess(this ExtPlayer player, RankToAccess command, bool notify = true)
	{
		try
		{
			OrganizationMemberData organizationMemberData = player.GetOrganizationMemberData();
			if (organizationMemberData == null)
			{
				if (notify)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не состоите в семье", 3000);
				}
				return false;
			}
			OrganizationData organizationData = Manager.GetOrganizationData(organizationMemberData.Id);
			if (organizationData == null)
			{
				if (notify)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не состоите в семье", 3000);
				}
				return false;
			}
			if (organizationData.OwnerUUID == player.GetUUID() && organizationData.DefaultAccess.Contains(command))
			{
				return true;
			}
			if (organizationMemberData.Access.Contains(command))
			{
				return true;
			}
			if (organizationMemberData.Lock.Contains(command))
			{
				if (notify)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не состоите в семье", 3000);
				}
				return false;
			}
			byte rank = organizationMemberData.Rank;
			if (organizationData.Ranks.ContainsKey(rank) && organizationData.Ranks[rank].Access.Contains(command))
			{
				return true;
			}
			if (notify)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoDostup), 3000);
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
		return false;
	}

	public static bool CanSellOrgVehicle(this ExtPlayer player, OrganizationData organizationData)
	{
		if (organizationData == null)
		{
			return false;
		}
		if (organizationData.IsLeader(player.GetUUID()))
		{
			return true;
		}
		return player.IsOrganizationAccess(RankToAccess.OrgSellCar, notify: false);
	}

	public static bool IsOrganizationDepartmentAccess(this ExtPlayer player, int departmentId, int rank)
	{
		try
		{
			OrganizationMemberData organizationMemberData = player.GetOrganizationMemberData();
			if (organizationMemberData == null || organizationMemberData.DepartmentId != departmentId)
			{
				return false;
			}
			return organizationMemberData.DepartmentRank >= rank;
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
		return false;
	}

	public static void SetAvatar(int orgId, int uuid, string png)
	{
		OrganizationMemberData organizationMemberData = Manager.GetOrganizationMemberData(uuid, orgId);
		if (organizationMemberData == null)
		{
			return;
		}
		organizationMemberData.Avatar = png;
		organizationMemberData.IsSave = true;
		ExtPlayer playerByUUID = Main.GetPlayerByUUID(uuid);
		if (playerByUUID != null)
		{
			organizationMemberData = playerByUUID.GetOrganizationMemberData();
			if (organizationMemberData != null)
			{
				organizationMemberData.Avatar = png;
			}
		}
	}

	public static void UpdateOrganizationTime(this ExtPlayer player)
	{
		OrganizationMemberData organizationMemberData = player.GetOrganizationMemberData();
		if (organizationMemberData != null)
		{
			DateTime now = DateTime.Now;
			int day = now.Day;
			int month = now.Month;
			int year = now.Year;
			if (organizationMemberData.Time.Year != year)
			{
				organizationMemberData.Time.Year = year;
				organizationMemberData.Time.YearTime = 0uL;
			}
			if (organizationMemberData.Time.Month != month)
			{
				organizationMemberData.Time.Month = month;
				organizationMemberData.Time.MonthTime = 0;
			}
			if (organizationMemberData.Time.Day != day)
			{
				organizationMemberData.Time.Day = day;
				organizationMemberData.Time.TodayTime = 0;
			}
			if (organizationMemberData.Time.Week != Main.WeekInfo)
			{
				organizationMemberData.Time.Week = Main.WeekInfo;
				organizationMemberData.Time.WeekTime = 0;
			}
			organizationMemberData.Time.TotalTime++;
			organizationMemberData.Time.TodayTime++;
			organizationMemberData.Time.WeekTime++;
			organizationMemberData.Time.MonthTime++;
			organizationMemberData.Time.YearTime++;
			TimeInfo time = organizationMemberData.Time;
			organizationMemberData = Manager.GetOrganizationMemberData(organizationMemberData.UUID, organizationMemberData.Id);
			if (organizationMemberData != null)
			{
				organizationMemberData.Time = time;
			}
		}
	}
}
