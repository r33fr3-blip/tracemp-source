using System;
using System.Collections.Generic;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Table.Models;
using NeptuneEvo.Table.Tasks.Models;

namespace NeptuneEvo.Players.Models;

public class MemberData
{
	public TableTaskPlayerData[]? TasksData;

	public int UUID { get; set; }

	public string Name { get; set; } = "";

	public int Id { get; set; }

	public byte Rank { get; set; }

	public DateTime Date { get; set; } = DateTime.MinValue;

	public string Avatar { get; set; } = "";

	public int PlayerId { get; set; } = -1;

	public int DepartmentId { get; set; }

	public int DepartmentRank { get; set; }

	public List<RankToAccess> Access { get; set; } = new List<RankToAccess>();

	public List<RankToAccess> Lock { get; set; } = new List<RankToAccess>();

	public DateTime LastLoginDate { get; set; } = DateTime.MinValue;

	public bool IsSave { get; set; }

	public TimeInfo Time { get; set; } = new TimeInfo();

	public byte Warns { get; set; }

	public string InvitedBy { get; set; } = "";

	public void SetPlayerId(int id = -1)
	{
		PlayerId = id;
	}
}
