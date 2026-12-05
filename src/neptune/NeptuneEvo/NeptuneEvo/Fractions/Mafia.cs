using GTANetworkAPI;
using NeptuneEvo.Core;
using Redage.SDK;

namespace NeptuneEvo.Fractions;

internal class Mafia : Script
{
	private static readonly nLog Log = new nLog("Fractions.Mafia");

	[ServerEvent(Event.ResourceStart)]
	public void Event_ResourceStart()
	{
		ServerBootCoordinator.DeferResourceStart("NeptuneEvo.Fractions.Mafia.Event_ResourceStart", () =>
		{
			Event_ResourceStart();
		});
	}
}
