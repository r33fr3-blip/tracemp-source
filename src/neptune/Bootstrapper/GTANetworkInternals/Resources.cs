using System.Collections.Generic;
using GTANetworkAPI;

namespace GTANetworkInternals;

internal class Resources
{
	internal string DirectoryName { get; set; }

	internal ResourceInfo MetaData { get; set; }

	internal List<ScriptingEngine> Engines { get; set; }

	internal Dictionary<string, CustomSetting> Settings { get; set; }

	internal XmlGroup Map { get; set; }

	internal List<NetHandle> MapEntities { get; set; }
}
