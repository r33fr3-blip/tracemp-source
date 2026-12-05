namespace NeptuneEvo.Players.Phone;

public sealed class PhoneSettingsSaveSnapshot
{
	public string? BlackList { get; init; }

	public string? Contacts { get; init; }

	public string Settings { get; init; } = "{}";

	public string? Recents { get; init; }

	public string? Gallery { get; init; }
}
