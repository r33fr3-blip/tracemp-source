using System;
using LinqToDB.Mapping;

namespace Database;

[Table("cctv_fine_cooldowns")]
public class CctvFineCooldowns
{
	[Column("holder_uuid")]
	[PrimaryKey]
	[NotNull]
	public int HolderUuid { get; set; }

	[Column("fined_at")]
	[NotNull]
	public DateTime FinedAt { get; set; }
}
