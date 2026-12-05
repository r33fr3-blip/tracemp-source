using System;
using NeptuneEvo.Players.Phone.News.Models;

namespace NeptuneEvo.Utils;

public sealed class AdvertisementSubmission
{
	internal volatile bool ProjectionDone;

	public AdvertData Advert { get; set; } = new AdvertData();

	public int BankId { get; set; }

	public int Price { get; set; }

	public int PlayerId { get; set; }

	public int SessionGeneration { get; set; }

	public int CharacterUuid { get; set; }

	public DateTime PreviousCooldown { get; set; }

	public DateTime ReservedCooldown { get; set; }
}
