using System.Collections.Generic;

namespace NeptuneEvo.Core;

internal class Clothes
{
	public int Variation { get; }

	public List<int> Colors { get; }

	public int Price { get; }

	public int Type { get; }

	public Clothes(int variation, List<int> colors, int price, int type = -1)
	{
		Variation = variation;
		Colors = colors;
		Price = price;
		Type = type;
	}
}
