using System.Collections.Generic;

namespace NeptuneEvo.Fractions.Table.Modules;

public class OrgContractsState
{
	public int Reputation { get; set; }

	public int Exp { get; set; }

	public List<OrgContractEntry> Contracts { get; set; } = new List<OrgContractEntry>();

	public List<object> Bots { get; set; } = new List<object>();
}
