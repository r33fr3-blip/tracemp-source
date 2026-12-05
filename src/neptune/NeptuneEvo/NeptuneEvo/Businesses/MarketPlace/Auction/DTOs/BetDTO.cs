using NeptuneEvo.Businesses.MarketPlace.Auction.Classes;
using NeptuneEvo.Businesses.MarketPlace.Methods;
using Newtonsoft.Json;

namespace NeptuneEvo.Businesses.MarketPlace.Auction.DTOs;

public class BetDTO
{
	[JsonProperty("author")]
	public int Author { get; set; }

	[JsonProperty("authorName")]
	public string? AuthorName { get; set; }

	[JsonProperty("bet")]
	public long Bet { get; set; }

	[JsonProperty("newBet")]
	public long NewBet { get; set; }

	[JsonProperty("date")]
	public long Date { get; set; }

	[JsonProperty("upTime")]
	public int UpTime { get; set; }

	public BetDTO(BetData betData)
	{
		Author = betData.Author;
		AuthorName = (Main.TryGetPlayerName(Author, out string name) ? name : "Unknown");
		Bet = betData.Bet;
		NewBet = betData.NewBet;
		UpTime = betData.UpTime;
		Date = Formatter.DateTimeToMilliseconds(betData.Date);
	}
}
