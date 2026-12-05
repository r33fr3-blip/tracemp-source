namespace NeptuneEvo.CustomEvents.Generated.Payloads;

public sealed class ClientrewardslistMonthInitA0Payload
{
	public object currentDay { get; set; }

	public object cycleDays { get; set; }

	public object receivedToday { get; set; }

	public object secondsToReset { get; set; }

	public object autoGrant { get; set; }

	public object awards { get; set; }

	public string month { get; set; }

	public int buyPrice { get; set; }

	public string serverToday { get; set; }

	public string currentMonth { get; set; }

	public bool ready { get; set; }

	public long revision { get; set; }

	public ClientrewardslistMonthInitA0Month[] months { get; set; }

	public ClientrewardslistMonthInitA0Requirement[] requirements { get; set; }
}
