using System;
using System.Collections.Generic;
using System.Linq;
using NeptuneEvo.Chars.Models;

namespace NeptuneEvo.Chars;

public static class RouletteCaseNames
{
	public const string Regular = "Обычный кейс";

	public const string PremiumCar = "Премиум Автомобильный кейс";

	public const string Animations = "Кейс анимаций";

	public const string Armor = "Кейс «Бронежилетный»";

	public static readonly string[] RegularAlternates = new string[3] { "Стандартный кейс", "Стандартный", "Обычный" };

	public static readonly string[] PremiumCarAlternates = new string[4] { "Премиум Кейс", "Премиум кейс", "Автомобильный премиум кейс", "Автомобильный кейс" };

	public static readonly string[] ArmorAlternates = new string[2] { "Бронежилетный кейс", "Бронежилетный" };

	public static string[] RegularNames()
	{
		string[] array = new string[1 + RegularAlternates.Length];
		array[0] = "Обычный кейс";
		Array.Copy(RegularAlternates, 0, array, 1, RegularAlternates.Length);
		return array;
	}

	public static string[] PremiumCarNames()
	{
		string[] array = new string[1 + PremiumCarAlternates.Length];
		array[0] = "Премиум Автомобильный кейс";
		Array.Copy(PremiumCarAlternates, 0, array, 1, PremiumCarAlternates.Length);
		return array;
	}

	public static string[] ArmorNames()
	{
		string[] array = new string[1 + ArmorAlternates.Length];
		array[0] = "Кейс «Бронежилетный»";
		Array.Copy(ArmorAlternates, 0, array, 1, ArmorAlternates.Length);
		return array;
	}

	private static bool InGroup(string name, string canonical, string[] alternates)
	{
		if (string.Equals(name, canonical, StringComparison.OrdinalIgnoreCase))
		{
			return true;
		}
		return alternates.Any((string a) => string.Equals(name, a, StringComparison.OrdinalIgnoreCase));
	}

	private static IEnumerable<string> ExpandNames(string[] names)
	{
		HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		foreach (string name in names)
		{
			if (string.IsNullOrWhiteSpace(name))
			{
				continue;
			}
			if (seen.Add(name))
			{
				yield return name;
			}
			string[] array = null;
			if (InGroup(name, "Обычный кейс", RegularAlternates))
			{
				array = RegularNames();
			}
			else if (InGroup(name, "Премиум Автомобильный кейс", PremiumCarAlternates))
			{
				array = PremiumCarNames();
			}
			else if (InGroup(name, "Кейс «Бронежилетный»", ArmorAlternates))
			{
				array = ArmorNames();
			}
			else if (string.Equals(name, "Кейс анимаций", StringComparison.OrdinalIgnoreCase))
			{
				array = new string[1] { "Кейс анимаций" };
			}
			if (array == null)
			{
				continue;
			}
			string[] array2 = array;
			foreach (string text in array2)
			{
				if (seen.Add(text))
				{
					yield return text;
				}
			}
		}
	}

	public static int? TryResolveCaseId(params string[] names)
	{
		List<RouletteCaseData> rouletteCasesData = Repository.RouletteCasesData;
		if (rouletteCasesData == null || names == null || names.Length == 0)
		{
			return null;
		}
		foreach (string name in ExpandNames(names))
		{
			RouletteCaseData rouletteCaseData = rouletteCasesData.FirstOrDefault((RouletteCaseData c) => c != null && !string.IsNullOrEmpty(c.Name) && string.Equals(c.Name, name, StringComparison.OrdinalIgnoreCase));
			if (rouletteCaseData != null)
			{
				return rouletteCaseData.CaseId;
			}
		}
		return null;
	}

	public static int? ResolveRegularCaseId()
	{
		return TryResolveCaseId("Обычный кейс");
	}

	public static int? ResolvePremiumCarCaseId()
	{
		return TryResolveCaseId("Премиум Автомобильный кейс");
	}

	public static int? ResolveAnimationsCaseId()
	{
		return TryResolveCaseId("Кейс анимаций");
	}

	public static int? ResolveArmorCaseId()
	{
		return TryResolveCaseId("Кейс «Бронежилетный»");
	}
}
