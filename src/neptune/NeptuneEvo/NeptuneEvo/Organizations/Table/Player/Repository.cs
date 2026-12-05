using NeptuneEvo.Handles;
using NeptuneEvo.Table.Models;
using NeptuneEvo.Table.Player;

namespace NeptuneEvo.Organizations.Table.Player;

public class Repository
{
	public static void MainLoad(ExtPlayer player, bool isLoadLogs = true)
	{
		NeptuneEvo.Table.Player.Repository.MainLoad(player, TableSideKind.Organization, isLoadLogs);
	}

	public static void GetMembers(ExtPlayer player)
	{
		NeptuneEvo.Table.Player.Repository.GetMembers(player, TableSideKind.Organization);
	}

	public static void GetMembersData(ExtPlayer player, int page, string sort, string filterType, string filterValue)
	{
		NeptuneEvo.Table.Player.Repository.GetMembersData(player, TableSideKind.Organization, page, sort, filterType, filterValue);
	}

	public static void UpdateMember(ExtPlayer player, int orgId, int uuid)
	{
		NeptuneEvo.Table.Player.Repository.UpdateMember(player, TableSideKind.Organization, orgId, uuid);
	}

	public static void InvitePlayer(ExtPlayer player, string name)
	{
		NeptuneEvo.Table.Player.Repository.InvitePlayer(player, TableSideKind.Organization, name);
	}

	public static void Reprimand(ExtPlayer player, int uuid, string name, string text)
	{
		NeptuneEvo.Table.Player.Repository.Reprimand(player, TableSideKind.Organization, uuid, name, text);
	}

	public static void RemoveReprimand(ExtPlayer player, int uuid, string name, string text)
	{
		NeptuneEvo.Table.Player.Repository.RemoveReprimand(player, TableSideKind.Organization, uuid, name, text);
	}

	public static void Avatar(ExtPlayer player, string url)
	{
		NeptuneEvo.Table.Player.Repository.Avatar(player, TableSideKind.Organization, url);
	}

	public static void Leave(ExtPlayer player)
	{
		NeptuneEvo.Table.Player.Repository.Leave(player, TableSideKind.Organization);
	}

	public static void Disolver(ExtPlayer player)
	{
		NeptuneEvo.Table.Player.Repository.Disolver(player);
	}
}
