using System;
using GTANetworkAPI;

namespace GTANetworkInternals;

internal static class HashConverter
{
	public static readonly string[] vehs = new string[30]
	{
		"AKULA", "AUTARCH", "AVENGER", "AVENGER2", "BARRAGE", "CHERNOBOG", "COMET4", "COMET5", "DELUXO", "GT500",
		"HERMES", "HUSTLER", "KAMACHO", "KHANJALI", "NEON", "PARIAH", "RAIDEN", "REVOLTER", "RIATA", "RIOT2",
		"SAVESTRA", "SC1", "SENTINEL3", "STREITER", "STROMBERG", "THRUSTER", "VISERIS", "VOLATOL", "YOSEMITE", "Z190"
	};

	internal static void Convert()
	{
		string[] array = vehs;
		foreach (string text in array)
		{
			Console.WriteLine($"{text} = {NAPI.Util.GetHashKey(text)}u,");
		}
	}
}
