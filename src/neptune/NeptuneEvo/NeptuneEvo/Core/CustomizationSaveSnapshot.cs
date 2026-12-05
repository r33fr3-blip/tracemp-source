namespace NeptuneEvo.Core;

public sealed class CustomizationSaveSnapshot
{
	public int Uuid { get; init; }

	public bool Skip { get; init; }

	public sbyte Gender { get; init; }

	public string Parents { get; init; } = "null";

	public string Features { get; init; } = "[]";

	public string Appearance { get; init; } = "[]";

	public string Hair { get; init; } = "null";

	public int EyeColor { get; init; }

	public string Tattoos { get; init; } = "{}";

	public bool UpdateCreate { get; init; }
}
