namespace GTANetworkInternals;

internal class EntityArgument : NativeArgument
{
	internal int NetHandle { get; set; }

	internal EntityArgument()
	{
	}

	internal EntityArgument(int netHandle)
	{
		NetHandle = netHandle;
	}
}
