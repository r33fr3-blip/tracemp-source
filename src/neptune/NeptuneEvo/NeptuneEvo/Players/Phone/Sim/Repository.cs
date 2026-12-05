using System.Collections.Generic;
using NeptuneEvo.Core.Identity;
using NeptuneEvo.Utils.Sync;

namespace NeptuneEvo.Players.Phone.Sim;

public class Repository
{
	private static List<int> SimCards = new List<int>();

	public static int GenerateSimCard(int minValue = 1000000, int maxValue = 9999999)
	{
		int num = ThreadSafeRandom.Next(minValue, maxValue);
		while (SimCards.Contains(num))
		{
			num = ThreadSafeRandom.Next(minValue, maxValue);
		}
		return num;
	}

	public static void Add(int sim)
	{
		if (!SimCards.Contains(sim))
		{
			SimCards.Add(sim);
		}
	}

	public static void Remove(int sim)
	{
		if (SimCards.Contains(sim))
		{
			SimCards.Remove(sim);
		}
	}

	public static void RemoveAssignment(int sim, int uuid)
	{
		if (((ICollection<KeyValuePair<int, int>>)IdentityLookup.SimCards).Remove(new KeyValuePair<int, int>(sim, uuid)))
		{
			Remove(sim);
		}
	}

	public static bool Contains(int sim)
	{
		return SimCards.Contains(sim);
	}
}
