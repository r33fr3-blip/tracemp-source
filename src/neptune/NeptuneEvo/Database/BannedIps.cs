using System;
using LinqToDB.Mapping;

namespace Database;

[Table("banned_ips")]
public class BannedIps
{
	[Column("id")]
	[PrimaryKey]
	[Identity]
	public int Id { get; set; }

	[Column("ip")]
	[NotNull]
	public string Ip { get; set; }

	[Column("until")]
	[NotNull]
	public DateTime Until { get; set; }

	[Column("id_banned")]
	[Nullable]
	public int? IdBanned { get; set; }
}
