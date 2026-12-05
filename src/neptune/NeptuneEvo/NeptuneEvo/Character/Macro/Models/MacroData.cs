using System.Collections.Generic;
using Newtonsoft.Json;

namespace NeptuneEvo.Character.Macro.Models;

public class MacroData
{
	[JsonProperty("s")]
	public List<MacroSlot?> Slots { get; set; } = new List<MacroSlot>();

	[JsonProperty("o")]
	public List<int> HudOrder { get; set; } = new List<int>();

	[JsonProperty("l")]
	public List<int> ListOrder { get; set; } = new List<int>();
}
