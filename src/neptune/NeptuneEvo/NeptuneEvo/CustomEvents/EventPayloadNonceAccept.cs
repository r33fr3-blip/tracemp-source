namespace NeptuneEvo.CustomEvents;

public enum EventPayloadNonceAccept
{
	Ok,
	ExactReplay,
	WindowRewind,
	BadNonce
}
