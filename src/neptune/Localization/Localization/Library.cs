using System;
using System.Collections.Generic;

namespace Localization;

public class Library
{
	public static Dictionary<DataName, string> DefaultText = new Dictionary<DataName, string>();

	public static void Init()
	{
		LibraryRu.Init();
		LibraryEn.Init();
		DefaultText = LibraryRu.Data();
		foreach (object? value in Enum.GetValues(typeof(DataName)))
		{
			if (value is DataName dataName)
			{
				try
				{
					LangFunc.GetText(LangType.Ru, dataName, 0, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1);
				}
				catch (Exception)
				{
					Console.WriteLine(dataName);
				}
			}
		}
	}
}
