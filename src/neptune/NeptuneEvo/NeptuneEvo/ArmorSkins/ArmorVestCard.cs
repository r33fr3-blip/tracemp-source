namespace NeptuneEvo.ArmorSkins;

public sealed class ArmorVestCard
{
	public ArmorVestDt Dt { get; }

	public string FactionTag { get; }

	public bool Heavy { get; }

	public ArmorVestCard(int drawable, int texture, string factionTag, bool heavy)
	{
		Dt = new ArmorVestDt(drawable, texture);
		FactionTag = factionTag ?? string.Empty;
		Heavy = heavy;
	}
}
