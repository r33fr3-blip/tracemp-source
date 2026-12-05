using System.Collections.Generic;
using Newtonsoft.Json;

namespace NeptuneEvo.Character.Macro.Models;

public class MacroSlot
{
	[JsonProperty("n")]
	public string? Name { get; set; }

	[JsonProperty("st")]
	public List<MacroStep> Steps { get; set; } = new List<MacroStep>();

	[JsonProperty("h")]
	public int? Hud { get; set; }

	[JsonIgnore]
	public bool ShowInHud => Hud == 1;
}
