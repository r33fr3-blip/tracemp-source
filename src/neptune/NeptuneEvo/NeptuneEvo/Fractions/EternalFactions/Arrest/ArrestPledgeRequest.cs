using System;
using Newtonsoft.Json;

namespace NeptuneEvo.Fractions.EternalFactions.Arrest;

public sealed class ArrestPledgeRequest
{
	public string Id = Guid.NewGuid().ToString("N");

	public int Uuid;

	public long Amount;

	public string? ArrestInfo;

	[JsonIgnore]
	public string Key => "arrest:pledge:" + Id;

	[JsonIgnore]
	public string ProjectionKey => "arrest:pledge:projection:" + Id;

	[JsonIgnore]
	public string Payload => JsonConvert.SerializeObject(this);
}
