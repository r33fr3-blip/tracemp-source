using LinqToDB.Mapping;

namespace Database;

[Table("lottery_players")]
public class LotteryPlayers
{
	[Column("id")]
	[PrimaryKey]
	[Identity]
	public int Id { get; set; }

	[Column("number")]
	[NotNull]
	public uint Number { get; set; }

	[Column("ticket")]
	[NotNull]
	public uint Ticket { get; set; }

	[Column("player")]
	[NotNull]
	public int Player { get; set; }
}
