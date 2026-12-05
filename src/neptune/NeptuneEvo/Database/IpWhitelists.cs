using LinqToDB.Mapping;

namespace Database;

[Table("ip_whitelist")]
public class IpWhitelists
{
	[Column("id")]
	[PrimaryKey]
	[Identity]
	public int Id { get; set; }

	[Column("ip")]
	[NotNull]
	public string Ip { get; set; }
}
