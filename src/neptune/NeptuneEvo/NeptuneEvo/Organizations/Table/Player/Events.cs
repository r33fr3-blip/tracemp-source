using GTANetworkAPI;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using NeptuneEvo.Organizations.Table.Settings;

namespace NeptuneEvo.Organizations.Table.Player;

public class Events : Script
{
	[CustomEvent("server.org.main.mainLoad")]
	public void MainLoad(ExtPlayer player)
	{
		Repository.MainLoad(player);
	}

	[CustomEvent("server.org.main.membersLoad")]
	public void GetMembers(ExtPlayer player)
	{
		Repository.GetMembers(player);
	}

	[CustomEvent("server.org.main.membersGetData")]
	public void GetMembersData(ExtPlayer player, int page, string sort, string filterType, string filterValue)
	{
		if (InboundArgs.server_org_main_membersGetDataArgs.TryParse(new object[4] { page, sort, filterType, filterValue }, out var dto, out var _))
		{
			page = dto.A0;
			sort = dto.A1;
			filterType = dto.A2;
			filterValue = dto.A3;
			Repository.GetMembersData(player, page, sort ?? "", filterType ?? "", filterValue ?? "");
		}
	}

	[CustomEvent("server.org.main.invitePlayer")]
	public void InvitePlayer(ExtPlayer player, string name)
	{
		if (InboundArgs.server_org_main_invitePlayerArgs.TryParse(new object[1] { name }, out var dto, out var _))
		{
			name = dto.A0;
			Repository.InvitePlayer(player, name);
		}
	}

	[CustomEvent("server.org.main.reprimand")]
	public void Reprimand(ExtPlayer player, int uuid, string name, string text)
	{
		if (InboundArgs.server_org_main_reprimandArgs.TryParse(new object[3] { uuid, name, text }, out var dto, out var _))
		{
			uuid = dto.A0;
			name = dto.A1;
			text = dto.A2;
			Repository.Reprimand(player, uuid, name, text);
		}
	}

	[CustomEvent("server.org.main.removeReprimand")]
	public void RemoveReprimand(ExtPlayer player, int uuid, string name, string text)
	{
		if (InboundArgs.server_org_main_removeReprimandArgs.TryParse(new object[3] { uuid, name, text }, out var dto, out var _))
		{
			uuid = dto.A0;
			name = dto.A1;
			text = dto.A2;
			Repository.RemoveReprimand(player, uuid, name, text);
		}
	}

	[CustomEvent("server.org.main.avatar")]
	public void Avatar(ExtPlayer player, string url)
	{
		if (InboundArgs.server_org_main_avatarArgs.TryParse(new object[1] { url }, out var dto, out var _))
		{
			url = dto.A0;
			Repository.Avatar(player, url);
		}
	}

	[CustomEvent("server.org.main.leave")]
	public void Leave(ExtPlayer player)
	{
		Repository.Leave(player);
	}

	[CustomEvent("server.org.main.disolver")]
	public void Disolver(ExtPlayer player)
	{
		Repository.Disolver(player);
	}

	[CustomEvent("server.org.main.getFamilyLogo")]
	public void GetFamilyLogo(ExtPlayer player)
	{
		NeptuneEvo.Organizations.Table.Settings.Repository.GetFamilyLogo(player);
	}
}
