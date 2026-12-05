using Newtonsoft.Json;

namespace NeptuneEvo.CustomEvents.Generated.Payloads;

[JsonObject(ItemNullValueHandling = NullValueHandling.Ignore)]
public sealed class ClientbattlepassUpdateTasksA0Item
{
	public object slot { get; set; }

	public object id { get; set; }

	public object name { get; set; }

	public object count { get; set; }

	public object maxCount { get; set; }

	public object exp { get; set; }

	public object isDone { get; set; }

	public object lastReplaceUnix { get; set; }

	public object missionName { get; set; }

	public object missionTitle { get; set; }
}
