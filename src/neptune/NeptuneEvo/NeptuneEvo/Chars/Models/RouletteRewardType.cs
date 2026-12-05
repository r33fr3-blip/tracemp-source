using LinqToDB.Mapping;

namespace NeptuneEvo.Chars.Models;

public enum RouletteRewardType
{
	[MapValue("item")]
	Item,
	[MapValue("clothing")]
	Clothing,
	[MapValue("premium")]
	Premium,
	[MapValue("armor_skin")]
	ArmorSkin,
	[MapValue("vehicle")]
	Vehicle,
	[MapValue("animation")]
	Animation,
	[MapValue("rubles")]
	Rubles,
	[MapValue("trace_coins")]
	TraceCoins,
	[MapValue("cash")]
	Cash,
	[MapValue("music")]
	Music,
	[MapValue("death_screen")]
	DeathScreen,
	[MapValue("case")]
	Case,
	[MapValue("bundle")]
	Bundle
}
