using System.Reflection;
using GTANetworkAPI;

namespace GTANetworkInternals;

internal class EventParser
{
	public struct EventInfo(Event id)
	{
		public Event Event = id;
	}

	public Event Event;

	public ScriptingEngine Engine;

	public EventInfo PublicInfo;

	public MethodInfo Method;

	public void Parse(Event _event, params object[] arguments)
	{
		if (Event == _event)
		{
			Engine.InvokeVoidMethod(Method.Name, arguments);
		}
	}
}
