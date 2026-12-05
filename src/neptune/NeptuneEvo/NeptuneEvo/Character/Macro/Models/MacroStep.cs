using Newtonsoft.Json;

namespace NeptuneEvo.Character.Macro.Models;

public class MacroStep
{
	[JsonProperty("t")]
	public string? Type { get; set; }

	[JsonProperty("c")]
	public string? Cmd { get; set; }

	[JsonProperty("x")]
	public string? Text { get; set; }

	[JsonProperty("m")]
	public int Ms { get; set; }
}
