using System;
using LinqToDB.Mapping;

namespace Database;

[Table("fraction_ipad_laws")]
public class FractionIpadLaws
{
	[Column("id")]
	[PrimaryKey]
	[Identity]
	public int Id { get; set; }

	[Column("article")]
	[NotNull]
	public string Article { get; set; }

	[Column("description")]
	[NotNull]
	public string Description { get; set; }

	[Column("fine")]
	[NotNull]
	public int Fine { get; set; }

	[Column("updated_by_uuid")]
	[NotNull]
	public int UpdatedByUuid { get; set; }

	[Column("updated_by_name")]
	[NotNull]
	public string UpdatedByName { get; set; }

	[Column("updated_at")]
	[NotNull]
	public DateTime UpdatedAt { get; set; }
}
