namespace NeptuneEvo.ArmorSkins;

public readonly struct ArmorSkinSyntheticVestInfo(ArmorSkinSyntheticKind kind, bool genderMale, int drawable, int texture, string slug, string factionTag, bool heavy)
{
	public ArmorSkinSyntheticKind Kind { get; } = kind;

	public bool GenderMale { get; } = genderMale;

	public int Drawable { get; } = drawable;

	public int Texture { get; } = texture;

	public string Slug { get; } = slug ?? string.Empty;

	public string FactionTag { get; } = factionTag ?? string.Empty;

	public bool Heavy { get; } = heavy;
}
