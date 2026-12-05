namespace NeptuneEvo.Players;

public enum PlayerSaveResult : byte
{
	Saved,
	Superseded,
	TimedOut,
	Failed,
	Conflict,
	Invalid
}
