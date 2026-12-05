using System;
using LinqToDB.Mapping;

namespace Database;

[Table("c_record")]
public class CRecords
{
	[Column("id")]
	[PrimaryKey]
	[Identity]
	public int Id { get; set; }

	[Column("uuid")]
	[NotNull]
	public int Uuid { get; set; }

	[Column("officer_uuid")]
	[NotNull]
	public int OfficerUuid { get; set; }

	[Column("officer_name")]
	[NotNull]
	public string OfficerName { get; set; }

	[Column("reason")]
	[NotNull]
	public string Reason { get; set; }

	[Column("created_at")]
	[NotNull]
	public DateTime CreatedAt { get; set; }

	[Column("expires_at")]
	[NotNull]
	public DateTime ExpiresAt { get; set; }
}
