using System.Collections.Generic;

namespace NeptuneEvo.Chars;

public sealed class TradeSessionSnapshot
{
	public long SessionId;

	public string Status = "";

	public int OfferSeq;

	public int FirstUuid;

	public int SecondUuid;

	public string? ResultJson;

	public readonly List<TradeOfferState> Items = new List<TradeOfferState>();

	public readonly Dictionary<int, long> Money = new Dictionary<int, long>();

	public long MoneyOf(int uuid)
	{
		if (!Money.TryGetValue(uuid, out var value))
		{
			return 0L;
		}
		return value;
	}

	public int PartnerOf(int uuid)
	{
		if (uuid != FirstUuid)
		{
			return FirstUuid;
		}
		return SecondUuid;
	}
}
