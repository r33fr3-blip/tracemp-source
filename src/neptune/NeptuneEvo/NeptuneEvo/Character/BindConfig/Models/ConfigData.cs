using System.Collections.Generic;

namespace NeptuneEvo.Character.BindConfig.Models;

public class ConfigData
{
	public Dictionary<object, int> BindConfig { get; set; } = new Dictionary<object, int>();

	public string AnimBind { get; set; } = "";

	public string MacroData { get; set; } = "";

	public AdminOption AdminOption { get; set; } = new AdminOption();
}
