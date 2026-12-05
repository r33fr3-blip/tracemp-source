using GTANetworkAPI;
using NeptuneEvo.Character;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using Redage.SDK;

namespace NeptuneEvo.Events;

internal class Island : Script
{
	private static readonly nLog Log = new nLog("Events.Island");

	private static Vector3 MiddleOfIsland = new Vector3(4945f, -4687f, 10f);

	public static void Init()
	{
		CustomColShape.CreateCylinderColShape(MiddleOfIsland, 1800f, 1000f, uint.MaxValue, ColShapeEnums.Island);
		Log.Write("Island loaded");
	}

	[Interaction(ColShapeEnums.Island, true, false)]
	public static void InIsland(ExtPlayer player)
	{
		if (player.IsCharacterData() && player.Dimension != 66 && (player.Dimension < 1500 || player.Dimension >= 2500))
		{
			player.Eval("mp.game.invoke(\"0x9A9D1BA639675CF1\", \"HeistIsland\", true);mp.game.invoke(\"0x5E1460624D194A38\", true);");
		}
	}

	[Interaction(ColShapeEnums.Island, false, true)]
	public static void OutIsland(ExtPlayer player)
	{
		if (player.IsCharacterData() && player.Dimension != 66 && (player.Dimension < 1500 || player.Dimension >= 2500))
		{
			player.Eval("mp.game.invoke(\"0x9A9D1BA639675CF1\", \"HeistIsland\", false);mp.game.invoke(\"0x5E1460624D194A38\", false);");
		}
	}
}
