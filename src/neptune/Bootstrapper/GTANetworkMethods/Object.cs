using System.Threading;
using Bootstrapper;
using GTANetworkAPI;
using GTANetworkInternals;
using RAGE;

namespace GTANetworkMethods;

public class Object : Clean, IObject
{
	public GTANetworkAPI.Object CreateObject(uint model, Vector3 pos, Vector3 rot, byte alpha = byte.MaxValue, uint dimension = uint.MaxValue)
	{
		if (Thread.CurrentThread.ManagedThreadId != NAPI.MainThreadId)
		{
			API.NotThreadSafeFunc("CreateObject");
			return null;
		}
		ushort id = Rage.CreateObject(model, pos.X, pos.Y, pos.Z, rot.X, rot.Y, rot.Z, alpha, dimension);
		return Entities.Objects.GetAt(id);
	}

	public GTANetworkAPI.Object CreateObject(int model, Vector3 pos, Vector3 rot, byte alpha = byte.MaxValue, uint dimension = uint.MaxValue)
	{
		return CreateObject((uint)model, pos, rot, alpha, dimension);
	}

	public GTANetworkAPI.Object CreateObject(uint model, Vector3 pos, Quaternion rot, uint dimension = uint.MaxValue)
	{
		Program.Output("WARNING: CreatObject with Quaternion param overload has not yet been implemented.");
		return null;
	}

	public GTANetworkAPI.Object CreateObject(int model, Vector3 pos, Quaternion rot, uint dimension = uint.MaxValue)
	{
		Program.Output("WARNING: CreatObject with Quaternion param overload has not yet been implemented.");
		return null;
	}
}
