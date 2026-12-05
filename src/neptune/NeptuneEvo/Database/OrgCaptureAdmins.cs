using System;
using LinqToDB.Mapping;

namespace Database;

[Table("org_capture_admin")]
public class OrgCaptureAdmins
{
	[Column("organization_id")]
	[PrimaryKey]
	[NotNull]
	public int OrganizationId { get; set; }

	[Column("payload")]
	[NotNull]
	public string Payload { get; set; }

	[Column("updated_at")]
	[NotNull]
	public DateTime UpdatedAt { get; set; }
}
