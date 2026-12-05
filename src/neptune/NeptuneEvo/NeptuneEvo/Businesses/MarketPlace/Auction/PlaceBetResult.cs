namespace NeptuneEvo.Businesses.MarketPlace.Auction;

public enum PlaceBetResult
{
	Ok,
	NotFound,
	OwnBet,
	StorageFull,
	InsufficientFunds,
	Inactive,
	InvalidBank,
	Error
}
