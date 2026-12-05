using System;
using System.Threading.Tasks;
using Database;
using NeptuneEvo.Database.Models;
using NeptuneEvo.Players.Models;

namespace NeptuneEvo.Fractions.Models;

public class FractionMemberData : MemberData
{
	public DateTime PatrollingTime = DateTime.MinValue;

	public Task Save(ServerBD db)
	{
		return Members.SaveAsync(this, organization: false);
	}
}
