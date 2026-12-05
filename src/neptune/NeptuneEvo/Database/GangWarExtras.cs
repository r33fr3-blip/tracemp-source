using LinqToDB.Mapping;

namespace Database;

[Table("gang_war_extras")]
public class GangWarExtras
{
	[Column("war_id")]
	[PrimaryKey]
	[NotNull]
	public ushort WarId { get; set; }

	[Column("selected_uuids")]
	[NotNull]
	public string SelectedUuids { get; set; }

	[Column("defender_uuids")]
	[NotNull]
	public string DefenderUuids { get; set; }

	[Column("armor")]
	[NotNull]
	public bool Armor { get; set; }

	[Column("resist")]
	[NotNull]
	public bool Resist { get; set; }
}
