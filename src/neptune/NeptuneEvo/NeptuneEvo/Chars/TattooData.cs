using System.Collections.Generic;

namespace NeptuneEvo.Chars;

internal class TattooData
{
	public string Name { get; set; } = "";

	public string Dictionary { get; set; } = "";

	public string MaleHash { get; set; } = "";

	public string FemaleHash { get; set; } = "";

	public string? CdnImage { get; set; }

	public List<int>? Slots { get; set; }

	public int Price { get; set; }

	public int Donate { get; set; }
}
