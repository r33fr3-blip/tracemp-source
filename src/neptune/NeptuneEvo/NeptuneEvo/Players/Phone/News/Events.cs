using GTANetworkAPI;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;

namespace NeptuneEvo.Players.Phone.News;

public class Events : Script
{
	[CustomEvent("server.phone.loadNews")]
	public void LoadNews(ExtPlayer player)
	{
		Repository.LoadNews(player);
	}

	[CustomEvent("server.phone.addNews")]
	public void LoadNews(ExtPlayer player, string text, string? link, sbyte type, bool isPremium)
	{
		if (InboundArgs.server_phone_addNewsArgs.TryParse(new object[4]
		{
			text,
			link ?? string.Empty,
			type,
			isPremium
		}, out var dto, out var _))
		{
			Repository.Add(player, dto.A0, dto.A1, (sbyte)dto.A2, dto.A3);
		}
	}
}
