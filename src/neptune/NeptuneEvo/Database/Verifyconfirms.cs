using System;
using LinqToDB.Mapping;

namespace Database;

[Table("verifyconfirm")]
public class Verifyconfirms
{
	[Column("hash")]
	[PrimaryKey]
	[NotNull]
	public string Hash { get; set; }

	[Column("email")]
	[NotNull]
	public string Email { get; set; }

	[Column("socialclub")]
	[NotNull]
	public string Socialclub { get; set; }

	[Column("data")]
	[NotNull]
	public DateTime Data { get; set; }

	[Column("serverId")]
	[NotNull]
	public sbyte ServerId { get; set; }

	[Column("type")]
	[NotNull]
	public sbyte Type { get; set; }
}
