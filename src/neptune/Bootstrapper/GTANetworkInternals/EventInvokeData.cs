using System.Reflection;

namespace GTANetworkInternals;

internal struct EventInvokeData
{
	public MethodInfo Method;

	public object Script;
}
