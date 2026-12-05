using GTANetworkAPI;

namespace GTANetworkMethods;

public interface IEntity
{
	void DeleteEntity(NetHandle netHandle);

	bool DoesEntityExist(NetHandle entity);

	bool DoesEntityExistForPlayer(GTANetworkAPI.Player player, NetHandle entity);

	uint GetEntityDimension(NetHandle entity);

	T GetEntityFromHandle<T>(NetHandle handle);

	uint GetEntityModel(NetHandle ent);

	Vector3 GetEntityPosition(NetHandle entity);

	Vector3 GetEntityRotation(NetHandle entity);

	byte GetEntityTransparency(NetHandle entity);

	EntityType GetEntityType(NetHandle handle);

	Vector3 GetEntityVelocity(NetHandle entity);

	void SetEntityDimension(NetHandle entity, uint dimension);

	void SetEntityModel(NetHandle handle, int modelHash);

	void SetEntityModel(NetHandle handle, uint modelHash);

	void SetEntityPosition(NetHandle netHandle, Vector3 newPosition);

	void SetEntityRotation(NetHandle netHandle, Vector3 newRotation);

	void SetEntityTransparency(NetHandle entity, int newAlpha);

	void SetEntityVelocity(NetHandle netHandle, Vector3 newVelocity);
}
