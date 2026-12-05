using LinqToDB.Mapping;

namespace Database;

[Table("verifyconfirmhandler")]
public class Verifyconfirmhandlers
{
	[Column("hash")]
	[PrimaryKey]
	[NotNull]
	public string Hash { get; set; }

	[Column("ga")]
	[NotNull]
	public string Ga { get; set; }
}
