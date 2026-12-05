namespace Redage.SDK;

public sealed class IdentityReceipt<TSession, TCharacter> where TSession : class where TCharacter : class
{
	public readonly TSession Session;

	public readonly TCharacter Character;

	public readonly int Generation;

	public readonly int Uuid;

	public readonly long EconomySession;

	public IdentityReceipt(TSession session, TCharacter character, int generation, int uuid, long economySession)
	{
		Session = session;
		Character = character;
		Generation = generation;
		Uuid = uuid;
		EconomySession = economySession;
	}

	public bool Matches(TSession? session, TCharacter? character, int generation, int uuid, long economySession)
	{
		if (Session == session && Character == character && Generation == generation && Uuid == uuid)
		{
			return EconomySession == economySession;
		}
		return false;
	}
}
