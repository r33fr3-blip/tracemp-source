using System.Collections.Generic;
using NeptuneEvo.Table.Models;

namespace NeptuneEvo.Table.Stock;

public static class StockManageAccess
{
	public static readonly RankToAccess[] CatalogExtras = new RankToAccess[3]
	{
		RankToAccess.OpenCraft,
		RankToAccess.CraftMatrix,
		RankToAccess.StockMatrix
	};

	public static void EnsureCatalog(List<RankToAccess> defaultAccess)
	{
		if (defaultAccess == null || !defaultAccess.Contains(RankToAccess.OpenStock))
		{
			return;
		}
		RankToAccess[] catalogExtras = CatalogExtras;
		foreach (RankToAccess item in catalogExtras)
		{
			if (!defaultAccess.Contains(item))
			{
				defaultAccess.Add(item);
			}
		}
	}

	public static void AddOpenStockCatalog(List<RankToAccess> defaultAccess)
	{
		if (defaultAccess != null)
		{
			if (!defaultAccess.Contains(RankToAccess.OpenStock))
			{
				defaultAccess.Add(RankToAccess.OpenStock);
			}
			EnsureCatalog(defaultAccess);
		}
	}

	public static void EnsureOpenCraft(List<RankToAccess> access)
	{
		if (access != null && access.Contains(RankToAccess.OpenStock) && !access.Contains(RankToAccess.OpenCraft))
		{
			access.Add(RankToAccess.OpenCraft);
		}
	}
}
