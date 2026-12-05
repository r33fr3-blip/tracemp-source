using System;
using LinqToDB.Mapping;

namespace Database;

[Table("advertised")]
public class Advertiseds
{
	[PrimaryKey]
	[Identity]
	public int ID { get; set; }

	[Column]
	[NotNull]
	public string Author { get; set; }

	[Column]
	[NotNull]
	public int AuthorSIM { get; set; }

	[Column]
	[NotNull]
	public string AD { get; set; }

	[Column]
	[NotNull]
	public string Link { get; set; }

	[Column]
	[Nullable]
	public string Editor { get; set; }

	[Column]
	[Nullable]
	public string EditedAD { get; set; }

	[Column]
	[NotNull]
	public DateTime Opened { get; set; }

	[Column]
	[NotNull]
	public DateTime Closed { get; set; }

	[Column]
	[NotNull]
	public bool Status { get; set; }

	[Column]
	[NotNull]
	public sbyte Type { get; set; }

	[Column]
	[NotNull]
	public bool IsPremium { get; set; }
}
