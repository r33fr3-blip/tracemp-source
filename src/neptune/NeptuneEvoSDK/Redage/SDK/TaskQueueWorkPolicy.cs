namespace Redage.SDK;

public enum TaskQueueWorkPolicy : byte
{
	ExecuteAll,
	SingleFlightJoin,
	LatestWins,
	MergePending,
	MustRun,
	DropTelemetry
}
