using System.Collections.Generic;

namespace NeptuneEvo.Table.Models;

public class RankData
{
	public string Name = "";

	public int Salary;

	public List<RankToAccess> Access = new List<RankToAccess>();
}
