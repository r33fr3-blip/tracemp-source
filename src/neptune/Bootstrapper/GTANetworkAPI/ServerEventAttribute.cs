using System;

namespace GTANetworkAPI;

[AttributeUsage(AttributeTargets.Method)]
public class ServerEventAttribute : Attribute
{
	public readonly Event EventId;

	public ServerEventAttribute(Event eventName)
	{
		EventId = eventName;
	}
}
