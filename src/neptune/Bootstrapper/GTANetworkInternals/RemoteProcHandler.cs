using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using Bootstrapper;
using GTANetworkAPI;
using GTANetworkMethods;

namespace GTANetworkInternals;

internal class RemoteProcHandler
{
	private readonly Dictionary<string, RemoteProcCollection> _remoteEvents = new Dictionary<string, RemoteProcCollection>();

	private RemoteProcCollection[] _cachedList;

	private Dictionary<ulong, RemoteProcParser> _injectedEvents = new Dictionary<ulong, RemoteProcParser>();

	private Dictionary<ulong, RemoteProcParser> _cachedEvents = new Dictionary<ulong, RemoteProcParser>();

	public void Reload()
	{
		_cachedList = _remoteEvents.Values.ToArray();
		_cachedEvents = new Dictionary<ulong, RemoteProcParser>();
		int num = _cachedList.Length;
		for (int i = 0; i < num; i++)
		{
			foreach (KeyValuePair<ulong, RemoteProcParser> resourceRemoteProc in _cachedList[i].ResourceRemoteProcs)
			{
				_cachedEvents[resourceRemoteProc.Key] = resourceRemoteProc.Value;
			}
		}
		foreach (KeyValuePair<ulong, RemoteProcParser> injectedEvent in _injectedEvents)
		{
			_cachedEvents[injectedEvent.Key] = injectedEvent.Value;
		}
	}

	public void RegisterRuntime(ulong eventNameHash, string eventName, MethodInfo methodInfo, object classInstance, bool async)
	{
		ParameterInfo[] parameters = methodInfo.GetParameters();
		RemoteProcParser value = new RemoteProcParser
		{
			RemoteProc = eventNameHash,
			RemoteProcString = eventName,
			Engine = null,
			ClassInstance = classInstance,
			Method = methodInfo,
			Parameters = parameters,
			Async = async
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
		_remoteEvents.Set(res.DirectoryName, new RemoteProcCollection(res));
		Reload();
	}

	public void Unregister(string resource)
	{
		_remoteEvents.Remove(resource);
		Reload();
	}

	public void Parse(GTANetworkAPI.Player player, ulong eventNameHash, uint callIdx, params object[] arguments)
	{
		try
		{
			if (!_cachedEvents.TryGetValue(eventNameHash, out var value))
			{
				return;
			}
			ushort value2 = player.Handle.Value;
			if (!value.Async)
			{
				if (value.Parse(player, eventNameHash, out var ret, arguments))
				{
					if (ret != null)
					{
						EventPusher.Push(ret);
					}
					Rage.ReplyRpc(value2, callIdx);
				}
				else
				{
					Rage.RejectRpc(value2, callIdx);
				}
			}
			else
			{
				value.ParseAsync(player, callIdx, eventNameHash, arguments);
			}
		}
		catch (Exception exception)
		{
			Rage.RejectRpc(player.Handle.Value, callIdx);
			Program.Output(exception.Demystify().ToString());
		}
	}
}
