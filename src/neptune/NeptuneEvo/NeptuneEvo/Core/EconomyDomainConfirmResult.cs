namespace NeptuneEvo.Core;

public sealed class EconomyDomainConfirmResult
{
	public bool Ok;

	public bool Replayed;

	public ulong OperationId;

	public string? ResultJson;

	public string? Error;
}
