using System;

namespace GTANetworkAPI;

[AttributeUsage(AttributeTargets.Method)]
public abstract class CommandConditionAttribute : Attribute
{
	public abstract bool Check(Player player, string cmdName, string cmdText);
}
