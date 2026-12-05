using GTANetworkAPI;
using NeptuneEvo.Fractions;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;

namespace NeptuneEvo.Table.Weapons;

public class QuickSetController : Script
{
	[Interaction(ColShapeEnums.FractionQuickSets, false, false)]
	public void Interaction(ExtPlayer player, int fractionId)
	{
		QuickSetService.Open(player);
	}

	[CustomEvent("server.frac.quickSets.manage")]
	public void Manage(ExtPlayer player)
	{
		QuickSetService.Manage(player);
	}

	[CustomEvent("server.frac.quickSets.open")]
	public void Open(ExtPlayer player)
	{
		QuickSetService.Open(player);
	}

	[CustomEvent("server.frac.quickSets.take")]
	public void Take(ExtPlayer player, int kitId)
	{
		QuickSetService.Take(player, kitId);
	}

	[CustomEvent("server.frac.quickSets.save")]
	public void Save(ExtPlayer player, string json)
	{
		QuickSetService.Save(player, json);
	}

	[CustomEvent("server.frac.quickSets.toggle")]
	public void Toggle(ExtPlayer player, int kitId, bool enabled)
	{
		QuickSetService.Toggle(player, kitId, enabled);
	}

	[CustomEvent("server.frac.quickSets.delete")]
	public void Delete(ExtPlayer player, int kitId)
	{
		QuickSetService.Delete(player, kitId);
	}
}
