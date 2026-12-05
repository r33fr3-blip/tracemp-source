using System;
using GTANetworkInternals;

namespace GTANetworkAPI;

public abstract class Script
{
	[Obsolete("It is recommended to use NAPI instead.")]
	public API API = new API();

	internal ScriptingEngine ScriptingEngine { get; set; }
}
