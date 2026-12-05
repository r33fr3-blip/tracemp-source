using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Reflection;
using System.Text;
using GTANetworkAPI;
using NeoSmart.Hashing;
using NeoSmart.Hashing.XXHash;

namespace GTANetworkInternals;

internal class RemoteProcCollection
{
	public Resources Resource;

	public Dictionary<ulong, RemoteProcParser> ResourceRemoteProcs = new Dictionary<ulong, RemoteProcParser>();

	public RemoteProcCollection(Resources res)
	{
		Resource = res;
		string text = "";
		foreach (ScriptingEngine engine in res.Engines)
		{
			text = engine.ResourceParent.DirectoryName;
			List<MethodInfo> list = (from ifo in engine.CompiledScript.GetType().GetMethods(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
				where ifo.CustomAttributes.Any((CustomAttributeData att) => att.AttributeType == typeof(RemoteProcAttribute))
				select ifo).ToList();
			if (list.Any())
			{
				Program.Output($"{text}: loading remote procedures.. found {list.Count} remote procedure(s)", System.Drawing.Color.Gray, text + ":", System.Drawing.Color.CadetBlue);
			}
			foreach (MethodInfo item in list)
			{
				RemoteProcAttribute customAttribute = item.GetCustomAttribute<RemoteProcAttribute>();
				ParameterInfo[] parameters = item.GetParameters();
				RemoteProcParser remoteProcParser = new RemoteProcParser
				{
					RemoteProc = ((customAttribute.NameHash == 0L) ? HashCore<XXHash64Core, XXHash64StreamingCore, ulong>.Hash(0uL, MP.Legacy.WireNames.Utf8(item.Name)) : customAttribute.NameHash),
					RemoteProcString = (string.IsNullOrWhiteSpace(customAttribute.RemoteProcString) ? item.Name : customAttribute.RemoteProcString),
					Async = customAttribute.Async,
					Engine = engine,
					ClassInstance = engine.CompiledScript,
					Method = item,
					Parameters = parameters
				};
				if (ResourceRemoteProcs.ContainsKey(remoteProcParser.RemoteProc))
				{
					Program.Output(text + ": remote procedure '" + remoteProcParser.RemoteProcString + "' already exists!", System.Drawing.Color.Yellow, text + ":", System.Drawing.Color.CadetBlue);
				}
				else
				{
					ResourceRemoteProcs.Add(remoteProcParser.RemoteProc, remoteProcParser);
				}
			}
		}
		if (ResourceRemoteProcs.Any())
		{
			Program.Output($"{text}: loaded {ResourceRemoteProcs.Count} remote procedure(s)", System.Drawing.Color.Gray, text + ":", System.Drawing.Color.CadetBlue);
		}
	}
}
