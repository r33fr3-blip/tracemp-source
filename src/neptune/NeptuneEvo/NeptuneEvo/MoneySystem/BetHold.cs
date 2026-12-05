using System;

namespace NeptuneEvo.MoneySystem;

public sealed class BetHold
{
	public Guid Id { get; set; }

	public ulong EscrowId { get; set; }

	public ulong OperationId { get; set; }

	public int Uuid { get; set; }

	public long Amount { get; set; }

	public BetCurrency Currency { get; set; }

	public int TargetId { get; set; }

	public string TargetType { get; set; } = "character";
}
