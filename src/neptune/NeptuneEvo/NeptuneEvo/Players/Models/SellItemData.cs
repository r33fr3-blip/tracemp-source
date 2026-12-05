using System;
using NeptuneEvo.Handles;

namespace NeptuneEvo.Players.Models;

public class SellItemData
{
	public ExtPlayer? Buyer { get; set; }

	public string? Number { get; set; }

	public int Sim { get; set; }

	public int Count { get; set; }

	public ExtPlayer? Seller { get; set; }

	public long Price { get; set; }

	public DateTime Time { get; set; } = DateTime.Now;
}
