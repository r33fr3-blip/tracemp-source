using LinqToDB.Mapping;
using NeptuneEvo.Chars.Models;

namespace Database;

[Table("roulette")]
public class Roulettes
{
	[Column("autoId")]
	[PrimaryKey]
	[Identity]
	public int AutoId { get; set; }

	[Column("caseId")]
	[Nullable]
	public int? CaseId { get; set; }

	[Column("name")]
	[Nullable]
	public string Name { get; set; }

	[Column("image")]
	[Nullable]
	public string Image { get; set; }

	[Column("returnTC")]
	[Nullable]
	public int? ReturnTC { get; set; }

	[Column("percent")]
	[Nullable]
	public int? Percent { get; set; }

	[Column("color")]
	[Nullable]
	public int? Color { get; set; }

	[Column("rewardType")]
	[NotNull]
	public RouletteRewardType RewardType { get; set; }

	[Column("rewardData")]
	[NotNull]
	public string RewardData { get; set; }
}
