using System;
using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using GTANetworkAPI;

namespace GTANetworkInternals;

internal class RemoteEventParser
{
	public ulong RemoteEvent;

	public string RemoteEventString;

	public ScriptingEngine Engine;

	public object ClassInstance;

	public RemoteEventInfo PublicInfo;

	public MethodInfo Method;

	public ParameterInfo[] Parameters;

	public void Parse(Player sender, ulong eventNameHash, params object[] args)
	{
		if (RemoteEvent != eventNameHash)
		{
			return;
		}
		switch (Parameters.Length)
		{
		case 1:
			Method.Invoke(ClassInstance, new object[1] { sender });
			return;
		case 2:
			if (Parameters[1].ParameterType == typeof(object[]))
			{
				Method.Invoke(ClassInstance, new object[2] { sender, args });
				return;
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
					Program.Output(RemoteEventString + ": " + exception.Demystify().ToString());
				}
				return;
			}
		}
		Method.Invoke(ClassInstance, array);
	}
}
