using LinqToDB.Mapping;

namespace Database;

[Table("customization")]
public class Customizations
{
	[Column("uuid")]
	[PrimaryKey]
	[NotNull]
	public int Uuid { get; set; }

	[Column("gender")]
	[Nullable]
	public sbyte? Gender { get; set; }

	[Column("parents")]
	[Nullable]
	public string Parents { get; set; }

	[Column("features")]
	[Nullable]
	public string Features { get; set; }

	[Column("appearance")]
	[Nullable]
	public string Appearance { get; set; }

	[Column("hair")]
	[Nullable]
	public string Hair { get; set; }

	[Column("tattoos")]
	[Nullable]
	public string Tattoos { get; set; }

	[Column("eyec")]
	[Nullable]
	public int? Eyec { get; set; }

	[Column("iscreated")]
	[NotNull]
	public sbyte Iscreated { get; set; }
}
