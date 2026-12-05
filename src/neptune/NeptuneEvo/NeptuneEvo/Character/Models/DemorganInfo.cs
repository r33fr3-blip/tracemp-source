using System.Collections.Generic;

namespace NeptuneEvo.Character.Models;

public class DemorganInfo
{
	public string Admin { get; set; } = "-1";

	public string Reason { get; set; } = "-1";

	public List<DemorganSeizedItem> Items { get; set; } = new List<DemorganSeizedItem>();
}
