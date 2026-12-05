using LinqToDB.Mapping;

namespace Database;

[Table("phonetinder")]
public class Phonetinders
{
	[Column("uuid")]
	[PrimaryKey]
	[NotNull]
	public int Uuid { get; set; }

	[Column("avatar")]
	[Nullable]
	public string Avatar { get; set; }

	[Column("text")]
	[Nullable]
	public string Text { get; set; }

	[Column("type")]
	[Nullable]
	public sbyte? Type { get; set; }

	[Column("isVisible")]
	[Nullable]
	public bool? IsVisible { get; set; }

	[Column("likes")]
	[Nullable]
	public string Likes { get; set; }

	[Column("noLikes")]
	[Nullable]
	public string NoLikes { get; set; }
}
