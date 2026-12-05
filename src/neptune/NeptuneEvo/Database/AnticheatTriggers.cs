using System;
using LinqToDB.Mapping;

namespace Database;

[Table("anticheat_triggers")]
public class AnticheatTriggers
{
	[Column("id")]
	[PrimaryKey]
	[Identity]
	public int Id { get; set; }

	[Column("uuid")]
	[NotNull]
	public int Uuid { get; set; }

	[Column("player_name")]
	[NotNull]
	public string PlayerName { get; set; }

	[Column("account_id")]
	[Nullable]
	public long? AccountId { get; set; }

	[Column("trigger")]
	[NotNull]
	public string Trigger { get; set; }

	[Column("ip")]
	[Nullable]
	public string Ip { get; set; }

	[Column("hwid")]
	[Nullable]
	public string Hwid { get; set; }

	[Column("social_club")]
	[Nullable]
	public string SocialClub { get; set; }

	[Column("server_number")]
	[NotNull]
	public sbyte ServerNumber { get; set; }

	[Column("created_at")]
	[NotNull]
	public DateTime CreatedAt { get; set; }
}
