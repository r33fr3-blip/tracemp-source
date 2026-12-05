using GTANetworkAPI;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;

namespace NeptuneEvo.Organizations.Table.Logs;

public class Events : Script
{
	[CustomEvent("server.org.main.getLog")]
	public void GetLogs(ExtPlayer player, int uuid, bool isStock, string text, int pageId)
	{
		if (InboundArgs.server_org_main_getLogArgs.TryParse(new object[4] { uuid, isStock, text, pageId }, out var dto, out var _))
		{
			uuid = dto.A0;
			isStock = dto.A1;
			text = dto.A2;
			pageId = dto.A3;
			Repository.GetLogs(player, uuid, isStock, text, pageId);
		}
	}
}
