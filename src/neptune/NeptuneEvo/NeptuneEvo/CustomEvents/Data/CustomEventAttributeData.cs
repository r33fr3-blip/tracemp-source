using System;
using System.Reflection;

namespace NeptuneEvo.CustomEvents.Data;

public class CustomEventAttributeData
{
	public MethodInfo Method { get; }

	public Delegate FastInvokeHandler { get; }

	public object? Instance { get; internal set; }

	public CustomEventAttributeData(MethodInfo method, Delegate fastInvokeHandler)
	{
		Method = method;
		FastInvokeHandler = fastInvokeHandler;
	}
}
