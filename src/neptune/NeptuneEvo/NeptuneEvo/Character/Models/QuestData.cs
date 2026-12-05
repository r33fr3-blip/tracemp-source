using System;
using Newtonsoft.Json;

namespace NeptuneEvo.Character.Models;

public class QuestData
{
	[JsonIgnore]
	public int AutoId { get; set; }

	public string? ActorName { get; set; }

	public short Line { get; set; }

	[JsonIgnore]
	public sbyte Status { get; set; }

	[JsonIgnore]
	public DateTime Time { get; set; } = DateTime.MinValue;

	public bool Complete { get; set; }

	public sbyte Stage { get; set; }

	public string Data { get; set; } = "0";

	[JsonIgnore]
	public bool Use { get; set; }
}
