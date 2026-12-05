using System.Reflection;

namespace GTANetworkAPI;

public struct RemoteEventInfo(string cmd, ParameterInfo[] param, RemoteEventAttribute from)
{
	public string RemoteEvent = cmd;
}
