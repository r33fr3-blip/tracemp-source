using System.Collections.Generic;

namespace NeptuneEvo.Table.Modules;

public static class TaxationHelper
{
	public static List<object> GetRows()
	{
		return new List<object>
		{
			new
			{
				title = "Налог на имущество",
				note = "15% от стоимости"
			}
		};
	}
}
