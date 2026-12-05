using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Reflection;
using System.Text;
using GTANetworkAPI;
using NeoSmart.Hashing;
using NeoSmart.Hashing.XXHash;

namespace GTANetworkInternals;

internal class RemoteEventCollection
{
	public Resources Resource;

	public Dictionary<ulong, RemoteEventParser> ResourceRemoteEvents = new Dictionary<ulong, RemoteEventParser>();

	public RemoteEventCollection(Resources res)
	{
		Resource = res;
		string text = "";
		foreach (ScriptingEngine engine in res.Engines)
		{
			text = engine.ResourceParent.DirectoryName;
			List<MethodInfo> list = (from ifo in engine.CompiledScript.GetType().GetMethods(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
				where ifo.CustomAttributes.Any((CustomAttributeData att) => att.AttributeType == typeof(RemoteEventAttribute))
				select ifo).ToList();
			if (list.Any())
			{
				Program.Output($"{text}: loading remote events.. found {list.Count} remote event(s)", System.Drawing.Color.Gray, text + ":", System.Drawing.Color.CadetBlue);
			}
			foreach (MethodInfo item in list)
			{
				RemoteEventAttribute customAttribute = item.GetCustomAttribute<RemoteEventAttribute>();
				ParameterInfo[] parameters = item.GetParameters();
				RemoteEventParser remoteEventParser = new RemoteEventParser
				{
					RemoteEvent = ((customAttribute.NameHash == 0L) ? HashCore<XXHash64Core, XXHash64StreamingCore, ulong>.Hash(0uL, MP.Legacy.WireNames.Utf8(item.Name)) : customAttribute.NameHash),
					RemoteEventString = (string.IsNullOrWhiteSpace(customAttribute.RemoteEventString) ? item.Name : customAttribute.RemoteEventString),
					Engine = engine,
					ClassInstance = engine.CompiledScript,
					Method = item,
					Parameters = parameters
				};
				if (ResourceRemoteEvents.ContainsKey(remoteEventParser.RemoteEvent))
				{
					Program.Output(text + ": remote event '" + remoteEventParser.RemoteEventString + "' already exists!", System.Drawing.Color.Yellow, text + ":", System.Drawing.Color.CadetBlue);
				}
				else
				{
					ResourceRemoteEvents.Add(remoteEventParser.RemoteEvent, remoteEventParser);
				}
			}
		}
		if (ResourceRemoteEvents.Any())
		{
			Program.Output($"{text}: loaded {ResourceRemoteEvents.Count} remote event(s)", System.Drawing.Color.Gray, text + ":", System.Drawing.Color.CadetBlue);
		}
	}
}
