using System;
using NeptuneEvo.Handles;
using Newtonsoft.Json;

namespace NeptuneEvo.Businesses.MarketPlace.Auction.Classes;

public class BetData
{
	public int Author { get; set; }

	public long Bet { get; set; }

	public long NewBet { get; set; }

	public DateTime Date { get; set; } = DateTime.Now;

	public int UpTime { get; set; }

	public int BetSeq { get; set; }

	public int BankId { get; set; }

	[JsonIgnore]
	public ExtPlayer? Player => Main.GetPlayerByUUID(Author);
}
