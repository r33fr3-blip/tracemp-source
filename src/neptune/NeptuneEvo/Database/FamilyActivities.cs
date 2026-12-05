using System;
using LinqToDB.Mapping;

namespace Database;

[Table("family_activities")]
public class FamilyActivities
{
	[Column("id")]
	[PrimaryKey]
	[Identity]
	public int Id { get; set; }

	[Column("owner")]
	[NotNull]
	public int Owner { get; set; }

	[Column("name")]
	[NotNull]
	public string Name { get; set; }

	[Column("point")]
	[NotNull]
	public string Point { get; set; }

	[Column("radius")]
	[NotNull]
	public int Radius { get; set; }

	[Column("heading")]
	[NotNull]
	public int Heading { get; set; }

	[Column("lastcapture")]
	[NotNull]
	public DateTime Lastcapture { get; set; }
}
