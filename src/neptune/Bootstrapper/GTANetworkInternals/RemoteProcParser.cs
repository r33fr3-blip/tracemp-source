using System;
using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Threading.Tasks;
using Bootstrapper;
using GTANetworkAPI;
using GTANetworkMethods;

namespace GTANetworkInternals;

internal class RemoteProcParser
{
	public ulong RemoteProc;

	public string RemoteProcString;

	public ScriptingEngine Engine;

	public object ClassInstance;

	public MethodInfo Method;

	public ParameterInfo[] Parameters;

	public bool Async;

	public bool Parse(GTANetworkAPI.Player sender, ulong eventNameHash, out object ret, params object[] args)
	{
		if (RemoteProc != eventNameHash)
		{
			ret = null;
			return false;
		}
		switch (Parameters.Length)
		{
		case 1:
			ret = Method.Invoke(ClassInstance, new object[1] { sender });
			return true;
		case 2:
			if (Parameters[1].ParameterType == typeof(object[]))
			{
				ret = Method.Invoke(ClassInstance, new object[2] { sender, args });
				return true;
			}
			break;
		}
		object[] array = new object[Parameters.Length];
		array[0] = sender;
		for (int i = 0; i < Parameters.Length - 1; i++)
		{
			try
			{
				Type parameterType = Parameters[i + 1].ParameterType;
				if (parameterType == typeof(uint))
				{
					array[i + 1] = (uint)(int)args[i];
				}
				else
				{
					array[i + 1] = Convert.ChangeType(args[i], parameterType, CultureInfo.InvariantCulture);
				}
			}
			catch (Exception exception)
			{
				if (GameServer.GlobalLogBadRemoteEventParams)
				{
					Program.Output(RemoteProcString + ": " + exception.Demystify().ToString());
				}
				ret = null;
				return false;
			}
		}
		ret = Method.Invoke(ClassInstance, array);
		return true;
	}

	public async void ParseAsync(GTANetworkAPI.Player sender, uint callIdx, ulong eventNameHash, params object[] args)
	{
		if (RemoteProc != eventNameHash)
		{
			return;
		}
		ushort playerId = sender.Handle.Value;
		object ret = null;
		bool rejected = false;
		try
		{
			int num = Parameters.Length;
			Task<object> task;
			if (num != 1)
			{
				if (num == 2 && Parameters[1].ParameterType == typeof(object[]))
				{
					task = (Task<object>)Method.Invoke(ClassInstance, new object[2] { sender, args });
				}
				else
				{
					object[] array = new object[Parameters.Length];
					array[0] = sender;
					for (int i = 0; i < Parameters.Length - 1; i++)
					{
						try
						{
							Type parameterType = Parameters[i + 1].ParameterType;
							if (parameterType == typeof(uint))
							{
								array[i + 1] = (uint)(int)args[i];
							}
							else
							{
								array[i + 1] = Convert.ChangeType(args[i], parameterType, CultureInfo.InvariantCulture);
							}
						}
						catch (Exception exception)
						{
							if (GameServer.GlobalLogBadRemoteEventParams)
							{
								Program.Output(RemoteProcString + ": " + exception.Demystify().ToString());
							}
							rejected = true;
							ret = null;
						}
					}
					task = (Task<object>)Method.Invoke(ClassInstance, array);
				}
			}
			else
			{
				task = (Task<object>)Method.Invoke(ClassInstance, new object[1] { sender });
			}
			ret = await task;
		}
		catch (Exception exception2)
		{
			rejected = true;
			Program.Output(exception2.Demystify().ToString());
		}
		if (!rejected)
		{
			if (GameServer.IsMainThread.Value)
			{
				if (ret != null)
				{
					EventPusher.Push(ret);
				}
				Rage.ReplyRpc(playerId, callIdx);
				return;
			}
			NAPI.Task.Run(() =>
			{
				if (ret != null)
				{
					EventPusher.Push(ret);
				}
				Rage.ReplyRpc(playerId, callIdx);
			}, 0L);
		}
		else if (GameServer.IsMainThread.Value)
		{
			Rage.RejectRpc(playerId, callIdx);
		}
		else
		{
			NAPI.Task.Run(() =>
			{
				Rage.RejectRpc(playerId, callIdx);
			}, 0L);
		}
	}
}
