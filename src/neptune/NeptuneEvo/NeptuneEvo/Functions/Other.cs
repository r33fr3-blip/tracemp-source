using GTANetworkAPI;
using NeptuneEvo.Character;
using NeptuneEvo.Handles;

namespace NeptuneEvo.Functions;

internal class Other : Script
{
	public static bool IsPlayerToSquare(ExtPlayer player, float Min_X, float Min_Y, float Max_X, float Max_Y)
	{
		if (!player.IsCharacterData())
		{
			return false;
		}
		if (Min_X <= player.Position.X && player.Position.X <= Max_X && Min_Y <= player.Position.Y && player.Position.Y <= Max_Y)
		{
			return true;
		}
		return false;
	}
}
