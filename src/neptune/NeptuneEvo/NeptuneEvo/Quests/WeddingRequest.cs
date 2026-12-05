using System;
using NeptuneEvo.Core;
using Newtonsoft.Json;

namespace NeptuneEvo.Quests;

public sealed class WeddingRequest
{
	public string Id { get; init; } = Guid.NewGuid().ToString("N");

	public string Action { get; init; } = "";

	public int ActorUuid { get; init; }

	public int PeerUuid { get; init; }

	public string ActorName { get; init; } = "";

	public string PeerName { get; init; } = "";

	public int ActorWeddingUuid { get; init; }

	public int PeerWeddingUuid { get; init; }

	public int Price { get; init; }

	public int TypeSurname { get; init; }

	[JsonIgnore]
	public string Key => "wedding:" + Action + ":" + Id;

	[JsonIgnore]
	public string ProjectionKey => "wedding:projection:" + Id;

	[JsonIgnore]
	public string Payload => EconomyOps.NormalizePayloadJson(JsonConvert.SerializeObject(this));
}
