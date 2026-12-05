using GTANetworkAPI;

namespace GTANetworkMethods;

public interface IExplosion
{
	void CreateExplosion(ExplosionType explosionType, Vector3 position, float damageScale = 1f, uint dimension = uint.MaxValue);

	void CreateOwnedExplosion(GTANetworkAPI.Player owner, ExplosionType explosionType, Vector3 position, float damageScale = 1f, uint dimension = uint.MaxValue);

	void CreateOwnedProjectile(GTANetworkAPI.Player owner, WeaponHash weapon, Vector3 start, Vector3 target, int damage, float speed = -1f, uint dimension = uint.MaxValue);

	void CreateProjectile(WeaponHash weapon, Vector3 start, Vector3 target, int damage, float speed = -1f, uint dimension = uint.MaxValue);
}
