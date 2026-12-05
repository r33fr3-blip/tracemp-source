using System;

namespace NeptuneEvo.Voice;

[Flags]
public enum VoiceEdgeKind
{
	None = 0,
	Proximity = 1,
	Radio = 2,
	Phone = 4,
	Any = Proximity | Radio | Phone
}
