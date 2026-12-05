namespace NeptuneEvo.Core;

public class Group
{
	public static string[] GroupNames = new string[5] { "Игрок", "Bronze", "Silver", "Gold", "Platinum" };

	public static float[] GroupPayAdd = new float[6] { 1f, 1f, 1.15f, 1.25f, 1.35f, 1.35f };

	public static int[] GroupAddPayment = new int[7] { 0, 50, 70, 110, 200, 200, 300 };

	public static int[] GroupEXP = new int[6] { 1, 1, 2, 2, 3, 3 };
}
