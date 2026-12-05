using System.Threading.Tasks;

namespace GTANetworkAPI;

internal class RpcInfo
{
	public ulong ProcName;

	public uint CallIdx;

	public TaskCompletionSource<object> Task;

	internal static string[] RejectionReasons = new string[4] { "TimedOut", "Cancelled", "TargetPlayerQuit", "ClientRejection" };
}
