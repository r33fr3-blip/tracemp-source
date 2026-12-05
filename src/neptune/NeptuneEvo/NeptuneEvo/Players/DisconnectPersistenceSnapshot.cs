using NeptuneEvo.Accounts.Save;
using NeptuneEvo.Character.Save;

namespace NeptuneEvo.Players;

public sealed class DisconnectPersistenceSnapshot
{
	public int Uuid { get; init; }

	public string Login { get; init; } = "";

	public long EconomySessionId { get; init; }

	public AccountSaveSnapshot? Account { get; init; }

	public CharacterSaveSnapshot? Character { get; init; }
}
