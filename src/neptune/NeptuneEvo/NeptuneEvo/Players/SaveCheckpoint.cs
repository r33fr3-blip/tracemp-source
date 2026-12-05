using System.Collections.Generic;

namespace NeptuneEvo.Players;

public sealed class SaveCheckpoint
{
	public int Uuid;

	public long AccountId;

	public string Payload = "";

	public Dictionary<string, string> Baselines = new Dictionary<string, string>();
}
