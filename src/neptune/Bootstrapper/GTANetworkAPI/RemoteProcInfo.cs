using System.Reflection;

namespace GTANetworkAPI;

public struct RemoteProcInfo(string cmd, ParameterInfo[] param, RemoteProcAttribute from)
{
	public string RemoteProc = cmd;
}
