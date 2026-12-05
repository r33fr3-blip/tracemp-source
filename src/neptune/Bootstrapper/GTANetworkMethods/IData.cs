using GTANetworkAPI;

namespace GTANetworkMethods;

public interface IData
{
	string[] GetAllEntityData(GTANetworkAPI.Entity entity);

	string[] GetAllEntitySharedData(GTANetworkAPI.Entity entity);

	string[] GetAllWorldData();

	string[] GetAllWorldSharedData();

	dynamic GetEntityData(GTANetworkAPI.Entity entity, string key);

	dynamic GetEntitySharedData(GTANetworkAPI.Entity entity, string key);

	dynamic GetWorldData(string key);

	dynamic GetWorldSharedData(string key);

	bool HasEntityData(GTANetworkAPI.Entity entity, string key);

	bool HasEntitySharedData(GTANetworkAPI.Entity entity, string key);

	bool HasWorldData(string key);

	bool HasWorldSharedData(string key);

	void ResetEntityData(GTANetworkAPI.Entity entity, string key);

	void ResetEntitySharedData(GTANetworkAPI.Entity entity, string key);

	void ResetWorldData(string key);

	void ResetWorldSharedData(string key);

	void SetEntityData(GTANetworkAPI.Entity entity, string key, object value);

	void SetEntitySharedData(GTANetworkAPI.Entity entity, string key, object value);

	void SetWorldData(string key, object value);

	void SetWorldSharedData(string key, object value);
}
