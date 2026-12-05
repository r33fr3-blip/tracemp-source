using System;
using System.Security.Cryptography;

namespace NeptuneEvo.NewCasino;

internal static class CasinoSecureRandom
{
	private static readonly RandomNumberGenerator Rng = RandomNumberGenerator.Create();

	public static int Next(int minInclusive, int maxExclusive)
	{
		if (minInclusive >= maxExclusive)
		{
			throw new ArgumentOutOfRangeException("maxExclusive");
		}
		long num = (long)maxExclusive - (long)minInclusive;
		byte[] array = new byte[4];
		uint num2;
		long num3;
		long num4;
		do
		{
			Rng.GetBytes(array);
			num2 = BitConverter.ToUInt32(array, 0);
			num3 = 4294967296L;
			num4 = num3 % num;
		}
		while (num2 >= num3 - num4);
		return (int)(minInclusive + num2 % num);
	}
}
