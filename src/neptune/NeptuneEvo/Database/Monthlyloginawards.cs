using LinqToDB.Mapping;

namespace Database;

[Table("monthlyloginawards")]
public class Monthlyloginawards
{
	[Column("autoId")]
	[PrimaryKey]
	[Identity]
	public int AutoId { get; set; }

	[Column("day")]
	[NotNull]
	public int Day { get; set; }

	[Column("type")]
	[NotNull]
	public int Type { get; set; }

	[Column("itemId")]
	[NotNull]
	public int ItemId { get; set; }

	[Column("count")]
	[NotNull]
	public int Count { get; set; }

	[Column("data")]
	[NotNull]
	public string Data { get; set; }

	[Column("dataMale")]
	[NotNull]
	public string DataMale { get; set; }

	[Column("dataFemale")]
	[NotNull]
	public string DataFemale { get; set; }

	[Column("desc")]
	[NotNull]
	public string Desc { get; set; }

	[Column("pngUrl")]
	[NotNull]
	public string PngUrl { get; set; }

	[Column("active")]
	[NotNull]
	public bool Active { get; set; }
}
