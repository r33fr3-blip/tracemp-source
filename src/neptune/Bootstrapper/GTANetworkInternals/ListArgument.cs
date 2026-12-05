using System.Collections.Generic;

namespace GTANetworkInternals;

internal class ListArgument : NativeArgument
{
	internal List<NativeArgument> Data { get; set; }
}
