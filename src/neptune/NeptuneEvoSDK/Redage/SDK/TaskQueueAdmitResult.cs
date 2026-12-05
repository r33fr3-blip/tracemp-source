namespace Redage.SDK;

public enum TaskQueueAdmitResult : byte
{
	Accepted,
	Coalesced,
	Rejected
}
