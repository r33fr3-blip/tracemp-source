using System;

namespace Redage.SDK;

public static class RetryBackoff
{
	public static int DelayMs(int failures, int key)
	{
		int num = Math.Min(4, Math.Max(0, failures - 1));
		int num2 = Math.Min(4000, 250 << num);
		uint num3 = (uint)(key * -1640531535 + failures * -2048144777);
		return num2 + (int)(num3 % (uint)(num2 / 4 + 1));
	}
}
