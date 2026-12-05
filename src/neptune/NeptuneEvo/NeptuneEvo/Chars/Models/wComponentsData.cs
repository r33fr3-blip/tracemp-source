using System.Collections.Generic;

namespace NeptuneEvo.Chars.Models;

public class wComponentsData
{
	public int Count { get; set; }

	public int DefaultClipSize { get; set; }

	public Dictionary<uint, wComponentData>? Components { get; set; }

	public wComponentsData(int Count, Dictionary<uint, wComponentData> Components)
	{
		this.Count = Count;
		this.Components = Components;
	}
}
