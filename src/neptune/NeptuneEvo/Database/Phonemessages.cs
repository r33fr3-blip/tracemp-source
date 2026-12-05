using System;
using LinqToDB.Mapping;

namespace Database;

[Table("phonemessage")]
public class Phonemessages
{
	[Column("autoId")]
	[PrimaryKey]
	[Identity]
	public int AutoId { get; set; }

	[Column("fromUuid")]
	[NotNull]
	public int FromUuid { get; set; }

	[Column("fromPhone")]
	[NotNull]
	public int FromPhone { get; set; }

	[Column("toUuid")]
	[NotNull]
	public int ToUuid { get; set; }

	[Column("toPhone")]
	[NotNull]
	public int ToPhone { get; set; }

	[Column("date")]
	[NotNull]
	public DateTime Date { get; set; }

	[Column("type")]
	[NotNull]
	public sbyte Type { get; set; }

	[Column("text")]
	[NotNull]
	public string Text { get; set; }

	[Column("fromStatus")]
	[NotNull]
	public bool FromStatus { get; set; }

	[Column("toStatus")]
	[NotNull]
	public bool ToStatus { get; set; }
}
