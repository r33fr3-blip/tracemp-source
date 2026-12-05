using System.Collections.Generic;

namespace NeptuneEvo.Table.Modules;

public static class LawsHelper
{
	public static List<object> GetRows()
	{
		return new List<object>
		{
			new
			{
				article = "1.1",
				description = "Превышение скорости",
				fine = "$5 000"
			},
			new
			{
				article = "1.2",
				description = "Проезд на красный",
				fine = "$3 000"
			}
		};
	}
}
