using Redage.SDK;

namespace NeptuneEvo.Fractions.EternalFactions.Arrest;

public static class GameConfig_Arrest
{
	private static readonly nLog Log = new nLog("GameConfig_Arrest");

	public static int[] TimeSettings { get; set; } = new int[2] { 1, 12 };

	public static int[] PledgeSettings { get; set; } = new int[2] { 10000000, 500000000 };
}
