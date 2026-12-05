using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using GTANetworkAPI;
using Redage.SDK;

namespace NeptuneEvo.Functions;

internal class InteractionCollection : Script
{
	private class InteractionAttributeData
	{
		public MethodInfo Method { get; }

		public Delegate FastInvokeHandler { get; }

		public object? Instance { get; internal set; }

		public InteractionAttributeData(MethodInfo method, Delegate fastInvokeHandler)
		{
			Method = method;
			FastInvokeHandler = fastInvokeHandler;
		}
	}

	private static readonly nLog Log = new nLog("Functions.InteractionCollection");

	private static ConcurrentDictionary<string, InteractionAttributeData> InteractionFunction = new ConcurrentDictionary<string, InteractionAttributeData>();

	private readonly Dictionary<Type, object> _instancesPerClass = new Dictionary<Type, object>();

	private bool AddInstanceIfRequired(MethodInfo method, InteractionAttributeData methodData)
	{
		if (method.IsStatic)
		{
			return true;
		}
		object methodInstance = GetMethodInstance(method);
		if (methodInstance == null)
		{
			Console.WriteLine("Method " + method.Name + " in class " + method.DeclaringType.FullName + " can not be added because it's neither static nor an object of the class can be created (e.g. because of missing parameterless constructor or being a static/abstract class.");
			return false;
		}
		methodData.Instance = methodInstance;
		return true;
	}

	private object? GetMethodInstance(MethodInfo method)
	{
		Type declaringType = method.DeclaringType;
		if (_instancesPerClass.TryGetValue(declaringType, out object value))
		{
			return value;
		}
		value = Activator.CreateInstance(declaringType);
		if (value == null)
		{
			return null;
		}
		_instancesPerClass[declaringType] = value;
		return value;
	}

	public InteractionCollection()
	{
		FastMethodInvoker fastMethodInvoker = new FastMethodInvoker();
		foreach (MethodInfo item in Assembly.GetExecutingAssembly().GetTypes().SelectMany((Type type) => from m in type.GetMethods(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
			where m.GetCustomAttribute<InteractionAttribute>(inherit: false) != null
			select m))
		{
			InteractionAttribute customAttribute = item.GetCustomAttribute<InteractionAttribute>();
			if (!InteractionFunction.ContainsKey(customAttribute.Name))
			{
				Delegate methodInvoker = fastMethodInvoker.GetMethodInvoker(item);
				InteractionAttributeData interactionAttributeData = new InteractionAttributeData(item, methodInvoker);
				if (AddInstanceIfRequired(item, interactionAttributeData))
				{
					InteractionFunction.TryAdd(customAttribute.Name, interactionAttributeData);
				}
			}
		}
	}

	public static void Call(string name, params object[] parameters)
	{
		try
		{
			if (!InteractionFunction.ContainsKey(name))
			{
				return;
			}
			InteractionAttributeData interactionAttributeData = InteractionFunction[name];
			if (parameters.Length < interactionAttributeData.Method.GetParameters().Length)
			{
				Log.Write($"Interaction '{name}' rejected: received {parameters.Length} arguments, expected {interactionAttributeData.Method.GetParameters().Length}", nLog.Type.Warn);
			}
			else if (interactionAttributeData.FastInvokeHandler is FastInvokeHandler fastInvokeHandler)
			{
				object instance = interactionAttributeData.Instance;
				if (instance != null)
				{
					fastInvokeHandler(instance, parameters);
				}
			}
			else if (interactionAttributeData.FastInvokeHandler is FastInvokeHandlerStatic fastInvokeHandlerStatic)
			{
				fastInvokeHandlerStatic(parameters);
			}
		}
		catch (Exception ex)
		{
			Log.Write("InteractionCollection.Call Exception for method '" + name + "': " + ex.ToString());
		}
	}

	public static bool isFunction(string name)
	{
		return InteractionFunction.ContainsKey(name);
	}
}
