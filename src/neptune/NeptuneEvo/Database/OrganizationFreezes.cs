using System;
using LinqToDB.Mapping;

namespace Database;

[Table("organization_freezes")]
public class OrganizationFreezes
{
	[Column("id")]
	[PrimaryKey]
	[Identity]
	public int Id { get; set; }

	[Column("organization_id")]
	[NotNull]
	public int OrganizationId { get; set; }

	[Column("end_date")]
	[NotNull]
	public DateTime EndDate { get; set; }

	[Column("reason")]
	[Nullable]
	public string Reason { get; set; }

	[Column("created_date")]
	[NotNull]
	public DateTime CreatedDate { get; set; }
}
