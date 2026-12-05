using System.Collections.Generic;

namespace NeptuneEvo.Table.Models;

public class CraftAccessMatrixData
{
	public Dictionary<string, CraftItemAccessRule> Items { get; set; } = new Dictionary<string, CraftItemAccessRule>();

	public Dictionary<int, Dictionary<string, int>> MemberOverrides { get; set; } = new Dictionary<int, Dictionary<string, int>>();
}
