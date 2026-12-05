namespace GTANetworkInternals;

internal class EntityPointerArgument : NativeArgument
{
	internal int NetHandle { get; set; }

	internal EntityPointerArgument(int netHandle)
	{
		NetHandle = netHandle;
	}

	internal EntityPointerArgument()
	{
	}
}
