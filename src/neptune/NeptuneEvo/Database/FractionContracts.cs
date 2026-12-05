using System;
using LinqToDB.Mapping;

namespace Database;

[Table("fraction_contracts")]
public class FractionContracts
{
	[Column("fraction_id")]
	[PrimaryKey]
	[NotNull]
	public int FractionId { get; set; }

	[Column("payload")]
	[NotNull]
	public string Payload { get; set; }

	[Column("updated_at")]
	[NotNull]
	public DateTime UpdatedAt { get; set; }
}
