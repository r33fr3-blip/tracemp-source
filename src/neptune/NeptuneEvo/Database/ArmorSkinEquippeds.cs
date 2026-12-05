using LinqToDB.Mapping;

namespace Database;

[Table("armor_skin_equipped")]
public class ArmorSkinEquippeds
{
	[Column("character_uuid")]
	[PrimaryKey(1)]
	[NotNull]
	public int CharacterUuid { get; set; }

	[Column("drawable_key")]
	[PrimaryKey(2)]
	[NotNull]
	public string DrawableKey { get; set; }

	[Column("skin_id")]
	[NotNull]
	public int SkinId { get; set; }
}
