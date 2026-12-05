using System;
using System.Threading;
using System.Threading.Tasks;

namespace NeptuneEvo.Players;

public sealed class DisconnectSaveSnapshot
{
	public string OperationId { get; init; } = "";

	public long AccountId { get; init; }

	public int Uuid { get; init; }

	public string Login { get; init; } = "";

	public long EconomySessionId { get; init; }

	public long SaveGeneration { get; init; }

	public long ReservationSessionId { get; init; }

	public long EnqueuedAtTick { get; init; } = Environment.TickCount64;

	public Func<CancellationToken, Task<PlayerSaveResult>>? SaveAsync { get; init; }

	public Func<CancellationToken, Task>? CaptureAsync { get; init; }
}
