using System;
using System.Diagnostics;
using System.Globalization;
using System.Reflection;

namespace GTANetworkInternals;

internal class LocalEventParser
{
	public ulong LocalEvent;

	public string LocalEventString;

	public ScriptingEngine Engine;

	public object ClassInstance;

	public MethodInfo Method;

	public ParameterInfo[] Parameters;

	public void Parse(ulong eventNameHash, params object[] args)
	{
		if (LocalEvent != eventNameHash)
		{
			return;
		}
		if (Parameters.Length == 1)
		{
			Method.Invoke(ClassInstance, new object[1] { args });
			return;
		}
		object[] array = new object[Parameters.Length];
		for (int i = 0; i < Parameters.Length; i++)
		{
			try
			{
				array[i] = Convert.ChangeType(args[i], Parameters[i].ParameterType, CultureInfo.InvariantCulture);
			}
			catch (Exception exception)
			{
				Program.Output(exception.Demystify().ToString());
				return;
			}
		}
		Method.Invoke(ClassInstance, array);
	}
}
