using System;

namespace NeptuneEvo.Players;

public sealed class SaveReplayConflict : Exception
{
	public SaveReplayConflict()
		: base("Saved snapshot conflicts with newer SQL state")
	{
	}
}
