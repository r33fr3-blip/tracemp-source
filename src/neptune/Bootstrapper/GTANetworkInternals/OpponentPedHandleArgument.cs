namespace GTANetworkInternals;

internal class OpponentPedHandleArgument : NativeArgument
{
	internal long Data { get; set; }

	internal OpponentPedHandleArgument(long opponentHandle)
	{
		Data = opponentHandle;
	}

	internal OpponentPedHandleArgument()
	{
	}
}
