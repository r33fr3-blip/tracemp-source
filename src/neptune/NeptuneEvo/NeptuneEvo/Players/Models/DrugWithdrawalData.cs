using System;

namespace NeptuneEvo.Players.Models;

public class DrugWithdrawalData
{
	public bool Active { get; set; }

	public DateTime EndTime { get; set; } = DateTime.MinValue;
}
