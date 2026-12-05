using System;
using System.Text;
using NeoSmart.Hashing;
using NeoSmart.Hashing.XXHash;

namespace GTANetworkAPI;

[AttributeUsage(AttributeTargets.Method)]
public class RemoteEventAttribute : Attribute
{
	public readonly string RemoteEventString;

	public readonly Type CastToType;

	public readonly ulong NameHash;

	public RemoteEventAttribute(string eventName, Type castTo)
	{
		NameHash = HashCore<XXHash64Core, XXHash64StreamingCore, ulong>.Hash(0uL, MP.Legacy.WireNames.Utf8(eventName));
		RemoteEventString = eventName;
		CastToType = castTo;
	}

	public RemoteEventAttribute(string eventName)
	{
		NameHash = HashCore<XXHash64Core, XXHash64StreamingCore, ulong>.Hash(0uL, MP.Legacy.WireNames.Utf8(eventName));
		RemoteEventString = eventName;
		CastToType = null;
	}

	public RemoteEventAttribute()
	{
		NameHash = 0uL;
		RemoteEventString = null;
		CastToType = null;
	}
}
