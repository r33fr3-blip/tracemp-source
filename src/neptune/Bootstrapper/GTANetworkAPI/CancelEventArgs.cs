namespace GTANetworkAPI;

public class CancelEventArgs
{
	public bool Cancel { get; set; }

	public CancelEventArgs()
	{
		Cancel = false;
	}

	public CancelEventArgs(bool cancel)
	{
		Cancel = cancel;
	}
}
