using System.Collections.Generic;

namespace NeptuneEvo.CustomEvents.Generated.Payloads;

public sealed class ClientTableMemberPayload
{
	public int uuid { get; set; }

	public string name { get; set; }

	public int rank { get; set; }

	public int playerId { get; set; }

	public string avatar { get; set; }

	public object date { get; set; }

	public int departmentId { get; set; }

	public int departmentRank { get; set; }

	public string departmentName { get; set; }

	public List<int> access { get; set; }

	public List<int> @lock { get; set; }

	public object lastLoginDate { get; set; }

	public int todayTime { get; set; }

	public int weekTime { get; set; }

	public int monthTime { get; set; }

	public int totalTime { get; set; }

	public int warns { get; set; }

	public string status { get; set; }

	public string invitedBy { get; set; }

	public string organization { get; set; }
}
