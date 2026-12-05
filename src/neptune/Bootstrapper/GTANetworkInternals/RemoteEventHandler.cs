using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using GTANetworkAPI;

namespace GTANetworkInternals;

internal class RemoteEventHandler
{
	private readonly Dictionary<string, RemoteEventCollection> _remoteEvents = new Dictionary<string, RemoteEventCollection>();

	private RemoteEventCollection[] _cachedList;

	private Dictionary<ulong, RemoteEventParser> _injectedEvents = new Dictionary<ulong, RemoteEventParser>();

	private Dictionary<ulong, RemoteEventParser> _cachedEvents = new Dictionary<ulong, RemoteEventParser>();

	public void Reload()
	{
		_cachedList = _remoteEvents.Values.ToArray();
		_cachedEvents = new Dictionary<ulong, RemoteEventParser>();
		int num = _cachedList.Length;
		for (int i = 0; i < num; i++)
		{
			foreach (KeyValuePair<ulong, RemoteEventParser> resourceRemoteEvent in _cachedList[i].ResourceRemoteEvents)
			{
				_cachedEvents[resourceRemoteEvent.Key] = resourceRemoteEvent.Value;
			}
		}
		foreach (KeyValuePair<ulong, RemoteEventParser> injectedEvent in _injectedEvents)
		{
			_cachedEvents[injectedEvent.Key] = injectedEvent.Value;
		}
	}

	public void RegisterRuntime(ulong eventNameHash, string eventName, MethodInfo methodInfo, object classInstance)
	{
		ParameterInfo[] parameters = methodInfo.GetParameters();
		RemoteEventParser value = new RemoteEventParser
		{
			RemoteEvent = eventNameHash,
			RemoteEventString = eventName,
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

	public void Register(Resources res)
	{
		_remoteEvents.Set(res.DirectoryName, new RemoteEventCollection(res));
		Reload();
	}

	public void Unregister(string resource)
	{
		_remoteEvents.Remove(resource);
		Reload();
	}

	public void Parse(Player sender, ulong eventNameHash, params object[] arguments)
	{
		try
		{
			if (_cachedEvents.TryGetValue(eventNameHash, out var value))
			{
				value.Parse(sender, eventNameHash, arguments);
			}
		}
		catch (Exception exception)
		{
			if (GameServer.GlobalLogBadRemoteEventParams)
			{
				Program.Output(exception.Demystify().ToString());
			}
		}
	}
}
