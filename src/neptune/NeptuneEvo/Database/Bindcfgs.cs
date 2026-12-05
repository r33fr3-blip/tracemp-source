using LinqToDB.Mapping;

namespace Database;

[Table("bindcfg")]
public class Bindcfgs
{
	[Column("uuid")]
	[PrimaryKey]
	[NotNull]
	public int Uuid { get; set; }

	[Column("bindSetting")]
	[NotNull]
	public string BindSetting { get; set; }

	[Column("chatSetting")]
	[NotNull]
	public string ChatSetting { get; set; }

	[Column("animBind")]
	[NotNull]
	public string AnimBind { get; set; }

	[Column("macroData")]
	[NotNull]
	public string MacroData { get; set; }

	[Column("adminOption")]
	[NotNull]
	public string AdminOption { get; set; }
}
