namespace NeptuneEvo.Core;

public enum ServerBootPhase
{
	Cold,
	Bootstrap,
	WaitingForEngine,
	WaitingForNetwork,
	CoreInitializing,
	ResourceHandlers,
	Ready,
	Failed,
	Stopping
}
