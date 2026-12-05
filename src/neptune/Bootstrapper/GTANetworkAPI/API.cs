using System.Runtime.CompilerServices;
using GTANetworkInternals;
using GTANetworkMethods;

namespace GTANetworkAPI;

public class API : Father
{
	public const uint GlobalDimension = uint.MaxValue;

	public dynamic Exported => GameServer.ExportedFunctions;

	public static API Shared => GameServer.ServerInstance.PublicAPI;

	internal static void NotImplementedFunc([CallerMemberName] string caller = "")
	{
		Program.Output("WARNING: \"" + caller + "\" function is not implemented yet.");
	}

	internal static void NotThreadSafeFunc([CallerMemberName] string caller = "")
	{
		Program.Output("ERROR: \"" + caller + "\" function is not thread-safe, use \"NAPI.Task.Run\". (https://wiki.gtanet.work/index.php?title=Task)");
	}
}
