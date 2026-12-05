using System;

namespace NeptuneEvo.Utils.Sync;

public static class ThreadSafeRandom
{
	private static readonly Random Rng = new Random();

	private static readonly object Lock = new object();

	public static int Next()
	{
		lock (Lock)
		{
			return Rng.Next();
		}
	}

	public static int Next(int maxValue)
	{
		lock (Lock)
		{
			return Rng.Next(maxValue);
		}
	}

	public static int Next(int minValue, int maxValue)
	{
		lock (Lock)
		{
			return Rng.Next(minValue, maxValue);
		}
	}

	public static double NextDouble()
	{
		lock (Lock)
		{
			return Rng.NextDouble();
		}
	}

	public static void NextBytes(byte[] buffer)
	{
		lock (Lock)
		{
			Rng.NextBytes(buffer);
		}
	}
}
