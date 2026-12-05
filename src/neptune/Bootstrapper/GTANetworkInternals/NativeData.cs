using System.Collections.Generic;

namespace GTANetworkInternals;

internal class NativeData
{
	internal ulong Hash { get; set; }

	internal List<NativeArgument> Arguments { get; set; }

	internal NativeArgument ReturnType { get; set; }

	internal uint Id { get; set; }

	internal bool Internal { get; set; }
}
