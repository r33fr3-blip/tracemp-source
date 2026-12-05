using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;

namespace NeptuneEvo.NewCasino;

public static class CasinoUi
{
	public static void UnlockBlackjackBet(ExtPlayer player)
	{
		if (!(player == null))
		{
			ClientEvents.client_blackjack_isBtn(player, 1, 0);
		}
	}

	public static void UnlockRouletteBet(ExtPlayer player)
	{
		if (!(player == null))
		{
			ClientEvents.client_roulette_betDenied(player);
		}
	}

	public static void UnlockSpin(ExtPlayer player)
	{
		if (!(player == null))
		{
			ClientEvents.client_spin_CLEAR_SPIN(player);
		}
	}

	public static void UnlockLuckyWheel(ExtPlayer player)
	{
		if (!(player == null))
		{
			ClientEvents.luckywheel_unlock(player);
		}
	}

	public static void UnlockHorse(ExtPlayer player)
	{
		if (!(player == null))
		{
			ClientEvents.client_horse_isBtn(player, 1);
		}
	}
}
