using System.Collections.Generic;
using GTANetworkAPI;
using NeptuneEvo.Table.Models;
using Redage.SDK;

namespace NeptuneEvo.Fractions;

internal class fTable : Script
{
	public static readonly nLog Log = new nLog("Fractions.Table");

	public static Dictionary<int, List<BoardData>> BoardList = new Dictionary<int, List<BoardData>>();

	public static void Init()
	{
		for (int i = 1; i <= Configs.FractionCount; i++)
		{
			BoardList.Add(i, new List<BoardData>());
		}
	}
}
