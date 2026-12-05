using GTANetworkAPI;
using NeptuneEvo.Handles;
using Redage.SDK;

namespace NeptuneEvo.Chars.Whistle;

public class Sync : Script
{
	[CustomEvent("e-dev.whistle.sync")]
	public static void On(ExtPlayer player)
	{
		Trigger.PlayAnimation(player, "rcmnigel1c", "hailing_whistle_waive_a", 49);
		int playerId = player.Value;
		int gen = player.SessionData?.SessionGeneration ?? 0;
		bool requireGen = player.SessionData != null;
		Timers.StartOnce(2000, () =>
		{
			Trigger.SetMainTask(() =>
			{
				if (Trigger.TryResolvePlayer(playerId, gen, requireGen, out ExtPlayer player2))
				{
					Trigger.StopUpperBodyAnimation(player2, "rcmnigel1c", "hailing_whistle_waive_a");
				}
			}, "On", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Whistle.cs", 18);
		}, isnapitask: true, "On", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Whistle.cs", 18);
	}
}
