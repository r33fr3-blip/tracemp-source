using System;
using LinqToDB.Mapping;

namespace Database;

[Table("fraction_ipad_laws_moderation")]
public class FractionIpadLawsModerations
{
	[Column("log_id")]
	[PrimaryKey]
	[NotNull]
	public int LogId { get; set; }

	[Column("status")]
	[NotNull]
	public string Status { get; set; }

	[Column("updated_at")]
	[NotNull]
	public DateTime UpdatedAt { get; set; }
}
