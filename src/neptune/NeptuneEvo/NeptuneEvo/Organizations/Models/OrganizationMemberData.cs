using System.Threading.Tasks;
using Database;
using NeptuneEvo.Database.Models;
using NeptuneEvo.Players.Models;

namespace NeptuneEvo.Organizations.Models;

public class OrganizationMemberData : MemberData
{
	public Task Save(ServerBD db)
	{
		return Members.SaveAsync(this, organization: true);
	}
}
