using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;

namespace GTANetworkInternals;

internal class LocalEventHandler
{
	private Dictionary<ulong, LocalEventParser> _injectedEvents = new Dictionary<ulong, LocalEventParser>();

	private Dictionary<ulong, LocalEventParser> _cachedEvents = new Dictionary<ulong, LocalEventParser>();

	public void Reload()
	{
		_cachedEvents = new Dictionary<ulong, LocalEventParser>();
		foreach (KeyValuePair<ulong, LocalEventParser> injectedEvent in _injectedEvents)
		{
			_cachedEvents[injectedEvent.Key] = injectedEvent.Value;
		}
	}

	public void RegisterRuntime(ulong eventNameHash, string eventName, MethodInfo methodInfo, object classInstance)
	{
		ParameterInfo[] parameters = methodInfo.GetParameters();
		LocalEventParser value = new LocalEventParser
		{
			LocalEvent = eventNameHash,
			LocalEventString = eventName,
			Engine = null,
			ClassInstance = classInstance,
			Method = methodInfo,
			Parameters = parameters
		};
		_injectedEvents[eventNameHash] = value;
		Reload();
	}

	public void UnregisterRuntime(ulong eventName)
	{
		if (_injectedEvents.ContainsKey(eventName))
		{
			_injectedEvents.Remove(eventName);
		}
		Reload();
	}

	public void Parse(ulong eventNameHash, params object[] arguments)
	{
		try
		{
			if (_cachedEvents.TryGetValue(eventNameHash, out var value))
			{
				value.Parse(eventNameHash, arguments);
			}
		}
		catch (Exception exception)
		{
			Program.Output(exception.Demystify().ToString());
		}
	}
}
