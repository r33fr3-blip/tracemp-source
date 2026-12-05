using System;

namespace NeptuneEvo.Players.Phone.News.Models;

public class AdvertData
{
	public int ID { get; set; }

	public string? Author { get; set; }

	public int AuthorSIM { get; set; }

	public string? AD { get; set; }

	public string? Link { get; set; }

	public string? Editor { get; set; }

	public string? EditedAD { get; set; }

	public DateTime Opened { get; set; }

	public DateTime Closed { get; set; }

	public bool Status { get; set; }

	public int Type { get; set; }

	public bool IsPremium { get; set; }
}
