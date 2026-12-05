using GTANetworkAPI;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;

namespace NeptuneEvo.Organizations.Table.Board;

public class Events : Script
{
	[CustomEvent("server.org.main.getBoard")]
	public void Get(ExtPlayer player, int index)
	{
		if (InboundArgs.server_org_main_getBoardArgs.TryParse(new object[1] { index }, out var dto, out var _))
		{
			index = dto.A0;
			Repository.Get(player, index);
		}
	}

	[CustomEvent("server.org.main.addBoard")]
	public void Add(ExtPlayer player, string title, string text)
	{
		if (InboundArgs.server_org_main_addBoardArgs.TryParse(new object[2] { title, text }, out var dto, out var _))
		{
			title = dto.A0;
			text = dto.A1;
			Repository.Add(player, title, text);
		}
	}

	[CustomEvent("server.org.main.updateBoard")]
	public void Update(ExtPlayer player, int index, string title, string text)
	{
		if (InboundArgs.server_org_main_updateBoardArgs.TryParse(new object[3] { index, title, text }, out var dto, out var _))
		{
			index = dto.A0;
			title = dto.A1;
			text = dto.A2;
			Repository.Update(player, index, title, text);
		}
	}

	[CustomEvent("server.org.main.deleteBoard")]
	public void DeleteBoard(ExtPlayer player, int index)
	{
		if (InboundArgs.server_org_main_deleteBoardArgs.TryParse(new object[1] { index }, out var dto, out var _))
		{
			index = dto.A0;
			Repository.Delete(player, index);
		}
	}
}
