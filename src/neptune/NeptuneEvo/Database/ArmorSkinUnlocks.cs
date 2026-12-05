using LinqToDB.Mapping;

namespace Database;

[Table("armor_skin_unlocks")]
public class ArmorSkinUnlocks
{
	[Column("character_uuid")]
	[PrimaryKey]
	[NotNull]
	public int CharacterUuid { get; set; }

	[Column("unlocks_json")]
	[NotNull]
	public string UnlocksJson { get; set; }
}
