using System;

namespace NeptuneEvo.Quests;

public sealed class QuestSaveSnapshot
{
	public string ActorName { get; init; } = "";

	public short Line { get; init; }

	public sbyte Status { get; init; }

	public DateTime Time { get; init; }

	public bool Complete { get; init; }

	public sbyte Stage { get; init; }

	public string Data { get; init; } = "0";

	public bool Use { get; init; }
}
