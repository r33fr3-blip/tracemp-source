using NeptuneEvo.Chars.Models;

namespace NeptuneEvo.ArmorSkins;

public readonly struct ArmorSkinApplyContext(ItemId bodyArmorItemId, string serviceSerialSlug)
{
	public ItemId BodyArmorItemId { get; } = bodyArmorItemId;

	public string ServiceSerialSlug { get; } = serviceSerialSlug;
}
