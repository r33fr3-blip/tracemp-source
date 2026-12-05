using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Reflection;
using GTANetworkAPI;

namespace GTANetworkInternals;

internal class EventCollection
{
	public Resources Resource;

	public readonly Dictionary<Event, List<EventParser>> ResourceEvents = new Dictionary<Event, List<EventParser>>();

	public EventCollection(Resources res)
	{
		Resource = res;
		string text = "";
		foreach (ScriptingEngine engine in res.Engines)
		{
			text = engine.ResourceParent.DirectoryName;
			List<MethodInfo> list = (from ifo in engine.CompiledScript.GetType().GetMethods(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
				where ifo.CustomAttributes.Any((CustomAttributeData att) => att.AttributeType == typeof(ServerEventAttribute))
				select ifo).ToList();
			if (list.Any())
			{
				Program.Output($"{text}: loading server events.. found {list.Count} server event(s)", System.Drawing.Color.Gray, text + ":", System.Drawing.Color.CadetBlue);
			}
			foreach (MethodInfo item2 in list)
			{
				ServerEventAttribute customAttribute = item2.GetCustomAttribute<ServerEventAttribute>();
				EventParser item = new EventParser
				{
					Event = customAttribute.EventId,
					Engine = engine,
					Method = item2
				};
				if (ResourceEvents.ContainsKey(customAttribute.EventId))
				{
					ResourceEvents[customAttribute.EventId].Add(item);
					continue;
				}
				ResourceEvents[customAttribute.EventId] = new List<EventParser> { item };
			}
		}
		int num = 0;
		foreach (KeyValuePair<Event, List<EventParser>> resourceEvent in ResourceEvents)
		{
			num += resourceEvent.Value.Count;
		}
		if (num > 0)
		{
			Program.Output($"{text}: loaded {num} server events(s)", System.Drawing.Color.Gray, text + ":", System.Drawing.Color.CadetBlue);
		}
	}

	public void Parse(Event _event, params object[] arguments)
	{
		if (ResourceEvents.ContainsKey(_event))
		{
			for (int i = 0; i < ResourceEvents[_event].Count; i++)
			{
				ResourceEvents[_event][i].Parse(_event, arguments);
			}
		}
	}

	public void ParseEx(Event _event, ScriptingEngine engine, params object[] arguments)
	{
		if (ResourceEvents.ContainsKey(_event))
		{
			ResourceEvents[_event].Where((EventParser x) => x.Engine == engine).ToList().ForEach((EventParser x) =>
			{
				x.Parse(_event, arguments);
			});
		}
	}
}
