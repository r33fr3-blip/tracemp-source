using NeptuneEvo.Handles;
using NeptuneEvo.Table.Models;
using NeptuneEvo.Table.Player;

namespace NeptuneEvo.Fractions.Table.Player;

public class Repository
{
	public static void MainLoad(ExtPlayer player)
	{
		NeptuneEvo.Table.Player.Repository.MainLoad(player, TableSideKind.Fraction);
	}

	public static void GetMembers(ExtPlayer player)
	{
		NeptuneEvo.Table.Player.Repository.GetMembers(player, TableSideKind.Fraction);
	}

	public static void GetMembersData(ExtPlayer player, int page, string sort, string filterType, string filterValue)
	{
		NeptuneEvo.Table.Player.Repository.GetMembersData(player, TableSideKind.Fraction, page, sort, filterType, filterValue);
	}

	public static void UpdateMember(ExtPlayer player, int fracId, int uuid)
	{
		NeptuneEvo.Table.Player.Repository.UpdateMember(player, TableSideKind.Fraction, fracId, uuid);
	}

	public static void InvitePlayer(ExtPlayer player, string name)
	{
		NeptuneEvo.Table.Player.Repository.InvitePlayer(player, TableSideKind.Fraction, name);
	}

	public static void Reprimand(ExtPlayer player, int uuid, string name, string text)
	{
		NeptuneEvo.Table.Player.Repository.Reprimand(player, TableSideKind.Fraction, uuid, name, text);
	}

	public static void RemoveReprimand(ExtPlayer player, int uuid, string name, string text)
	{
		NeptuneEvo.Table.Player.Repository.RemoveReprimand(player, TableSideKind.Fraction, uuid, name, text);
	}

	public static void Avatar(ExtPlayer player, string url)
	{
		NeptuneEvo.Table.Player.Repository.Avatar(player, TableSideKind.Fraction, url);
	}

	public static void Leave(ExtPlayer player)
	{
		NeptuneEvo.Table.Player.Repository.Leave(player, TableSideKind.Fraction);
	}
}
