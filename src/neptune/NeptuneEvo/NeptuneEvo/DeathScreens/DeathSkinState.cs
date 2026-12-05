using System.Collections.Generic;

namespace NeptuneEvo.DeathScreens;

public sealed class DeathSkinState
{
	public Dictionary<string, HashSet<int>> Owned { get; } = new Dictionary<string, HashSet<int>>();

	public Dictionary<string, int> Equipped { get; } = new Dictionary<string, int>();

	public int Get(string entity)
	{
		if (!Equipped.TryGetValue(entity, out var value))
		{
			return -1;
		}
		return value;
	}

	public object Card()
	{
		return new
		{
			designId = Get("death_screen_design"),
			emojiId = Get("death_screen_emoji"),
			phrase = Get("death_screen_phrase")
		};
	}
}
