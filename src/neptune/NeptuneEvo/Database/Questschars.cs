using System;
using LinqToDB.Mapping;

namespace Database;

[Table("questschar")]
public class Questschars
{
	[Column("q_auto_id")]
	[PrimaryKey]
	[Identity]
	public int QAutoId { get; set; }

	[Column("q_actor_name")]
	[NotNull]
	public string QActorName { get; set; }

	[Column("q_line")]
	[NotNull]
	public short QLine { get; set; }

	[Column("q_status")]
	[NotNull]
	public sbyte QStatus { get; set; }

	[Column("q_time")]
	[NotNull]
	public DateTime QTime { get; set; }

	[Column("char_id")]
	[NotNull]
	public int CharId { get; set; }

	[Column("q_complete")]
	[NotNull]
	public bool QComplete { get; set; }

	[Column("q_stage")]
	[NotNull]
	public sbyte QStage { get; set; }

	[Column("q_data")]
	[NotNull]
	public string QData { get; set; }

	[Column("q_use")]
	[NotNull]
	public bool QUse { get; set; }
}
