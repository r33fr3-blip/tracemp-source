using System.Collections.Generic;

namespace GTANetworkInternals;

internal class ScriptEventTrigger
{
	internal string EventName { get; set; }

	internal List<NativeArgument> Arguments { get; set; }

	internal string Resource { get; set; }
}
