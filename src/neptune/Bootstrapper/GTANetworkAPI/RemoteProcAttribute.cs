using System;
using System.Text;
using NeoSmart.Hashing;
using NeoSmart.Hashing.XXHash;

namespace GTANetworkAPI;

[AttributeUsage(AttributeTargets.Method)]
public class RemoteProcAttribute : Attribute
{
	public readonly string RemoteProcString;

	public readonly ulong NameHash;

	public readonly bool Async;

	public RemoteProcAttribute(string procName, bool async)
	{
		NameHash = HashCore<XXHash64Core, XXHash64StreamingCore, ulong>.Hash(0uL, MP.Legacy.WireNames.Utf8(procName));
		RemoteProcString = procName;
		Async = async;
	}

	public RemoteProcAttribute(string procName)
	{
		NameHash = HashCore<XXHash64Core, XXHash64StreamingCore, ulong>.Hash(0uL, MP.Legacy.WireNames.Utf8(procName));
		RemoteProcString = procName;
		Async = false;
	}

	public RemoteProcAttribute()
	{
		NameHash = 0uL;
		RemoteProcString = null;
		Async = false;
	}
}
