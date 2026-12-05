using System;

namespace NeptuneEvo.Businesses.MarketPlace.Classes;

public class AppSession
{
	public string? Page { get; set; }

	public int ListPage { get; set; } = 1;

	public int SelectedLot { get; set; }

	public DateTime LastPageAtUtc { get; set; } = DateTime.MinValue;

	public DateTime LastSelectAtUtc { get; set; } = DateTime.MinValue;

	public string? PendingPage { get; set; }

	public int PendingListPage { get; set; } = 1;

	public bool PageDeferScheduled { get; set; }

	public int PageDeferToken { get; set; }
}
