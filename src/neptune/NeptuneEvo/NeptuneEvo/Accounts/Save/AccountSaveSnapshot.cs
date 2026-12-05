using System;
using NeptuneEvo.Players.Session;

namespace NeptuneEvo.Accounts.Save;

public sealed class AccountSaveSnapshot
{
	public long AccountId { get; init; }

	public int TraceCoins { get; init; }

	public string? Ip { get; init; }

	public string? Promocodes { get; init; }

	public string? Bonuscodes { get; init; }

	public int Character1 { get; init; }

	public int Character2 { get; init; }

	public int Character3 { get; init; }

	public sbyte Present { get; init; }

	public sbyte Refpresent { get; init; }

	public string? CollectionGifts { get; init; }

	public int LastSelectCharUuid { get; init; }

	public bool StarterTcClaimed { get; init; }

	public DateTime ExitDate { get; init; }

	public SessionSaveSnapshot? Session { get; init; }
}
