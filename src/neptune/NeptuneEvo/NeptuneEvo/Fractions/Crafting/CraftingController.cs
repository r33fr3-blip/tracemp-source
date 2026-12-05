using GTANetworkAPI;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;

namespace NeptuneEvo.Fractions.Crafting;

public class CraftingController : Script
{
	[ServerEvent(Event.ResourceStart)]
	public void OnStart()
	{
		if (!ServerBootCoordinator.DeferResourceStart("NeptuneEvo.Fractions.Crafting.CraftingController.OnStart", () =>
		{
			OnStart();
		}))
		{
			CraftingManager.OnStart();
		}
	}

	[Interaction(ColShapeEnums.FractionCrafting, false, false)]
	public void OnInteraction(ExtPlayer player, int fractionId)
	{
		CraftingManager.OnInteraction(player, fractionId);
	}

	[CustomEvent("server.fractions.crafting.do")]
	public void Event_Craft(ExtPlayer player, int index, int qty = 1)
	{
		if (!InboundArgs.server_fractions_crafting_doArgs.TryParse(new object[2] { index, qty }, out var dto, out var _))
		{
			CraftingManager.NotifyResult(player, success: false, "Некорректный запрос крафта.");
			return;
		}
		index = dto.A0;
		qty = dto.A1;
		CraftingManager.Craft(player, index, qty);
	}
}
