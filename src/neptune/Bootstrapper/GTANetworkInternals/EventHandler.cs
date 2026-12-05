using System.Collections.Generic;
using System.Linq;
using GTANetworkAPI;

namespace GTANetworkInternals;

internal class EventHandler
{
	private readonly Dictionary<string, EventCollection> _eventCollections = new Dictionary<string, EventCollection>();

	private EventCollection[] _cachedCollections;

	private EventInvokeData[][] _cachedEvents;

	internal void Reload()
	{
		_cachedCollections = _eventCollections.Values.ToArray();
		_cachedEvents = new EventInvokeData[37][];
		for (int i = 0; i < 37; i++)
		{
			List<EventInvokeData> list = new List<EventInvokeData>();
			for (int j = 0; j < _cachedCollections.Length; j++)
			{
				if (!_cachedCollections[j].ResourceEvents.ContainsKey((Event)i))
				{
					continue;
				}
				foreach (EventParser item in _cachedCollections[j].ResourceEvents[(Event)i])
				{
					list.Add(new EventInvokeData
					{
						Method = item.Method,
						Script = item.Engine.CompiledScript
					});
				}
			}
			_cachedEvents[i] = list.ToArray();
		}
	}

	public void Register(Resources res)
	{
		_eventCollections.Set(res.DirectoryName, new EventCollection(res));
		Reload();
	}

	public void Unregister(string resource)
	{
		_eventCollections.Remove(resource);
		Reload();
	}

	public void Parse(Event _event, params object[] arguments)
	{
		EventInvokeData[] array = _cachedEvents[(int)_event];
		for (int i = 0; i < array.Length; i++)
		{
			EventInvokeData eventInvokeData = array[i];
			eventInvokeData.Method.Invoke(eventInvokeData.Script, arguments);
		}
	}

	public bool ParseRet(Event _event, params object[] arguments)
	{
		if (_cachedEvents == null)
		{
			return true;
		}
		EventInvokeData[] array = _cachedEvents[(int)_event];
		int num = array.Length;
		for (int i = 0; i < num; i++)
		{
			object obj = array[i].Method.Invoke(array[i].Script, arguments);
			if (obj.GetType() == typeof(bool) && !(bool)obj)
			{
				return false;
			}
		}
		return true;
	}

	public void ParseEx(Event _event, ScriptingEngine engine, params object[] arguments)
	{
		EventCollection[] cachedCollections = _cachedCollections;
		for (int i = 0; i < cachedCollections.Length; i++)
		{
			cachedCollections[i].ParseEx(_event, engine, arguments);
		}
	}
}
