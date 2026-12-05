using GTANetworkAPI;

namespace GTANetworkMethods;

public interface IUtil
{
	void ConsoleOutput(string text);

	void ConsoleOutput(string text, params object[] args);

	dynamic FromJson(string json);

	WeaponComponent[] GetAllWeaponComponents(WeaponHash weapon);

	uint GetHashKey(string input);

	string GetHashSha256(string input);

	PedHash PedNameToModel(string modelName);

	PickupHash PickupNameToModel(string modelName);

	string ToJson(object data);

	VehicleHash VehicleNameToModel(string modelName);

	WeaponHash WeaponNameToModel(string modelName);
}
