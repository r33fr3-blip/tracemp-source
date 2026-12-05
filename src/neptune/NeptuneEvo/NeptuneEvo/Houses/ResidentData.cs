using System;

namespace NeptuneEvo.Houses;

public class ResidentData
{
	public bool isFurniture { get; set; }

	public bool isPark { get; set; }

	public DateTime Date { get; set; } = DateTime.Now;
}
