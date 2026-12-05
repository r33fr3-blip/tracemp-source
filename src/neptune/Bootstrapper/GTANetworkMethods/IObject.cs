using GTANetworkAPI;

namespace GTANetworkMethods;

public interface IObject
{
	GTANetworkAPI.Object CreateObject(int model, Vector3 pos, Quaternion rot, uint dimension = uint.MaxValue);

	GTANetworkAPI.Object CreateObject(uint model, Vector3 pos, Quaternion rot, uint dimension = uint.MaxValue);

	GTANetworkAPI.Object CreateObject(int model, Vector3 pos, Vector3 rot, byte alpha = byte.MaxValue, uint dimension = uint.MaxValue);

	GTANetworkAPI.Object CreateObject(uint model, Vector3 pos, Vector3 rot, byte alpha = byte.MaxValue, uint dimension = uint.MaxValue);
}
