using System.Collections.Generic;

namespace NeptuneEvo.Character.Macro;

public static class MacroSettings
{
	public const int SlotCount = 10;

	public const int MaxStepsPerMacro = 10;

	public const int MaxTextLength = 128;

	public const int MaxNameLength = 32;

	public const int CooldownMs = 3000;

	public const int MinDelayMs = 200;

	public const int MaxDelayMs = 5000;

	public static readonly HashSet<string> AllowedCommands = new HashSet<string> { "me", "do", "try", "b", "ic", "dep", "gov" };
}
