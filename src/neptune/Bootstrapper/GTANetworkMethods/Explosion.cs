using GTANetworkAPI;

namespace GTANetworkMethods;

public class Explosion : Clean, IExplosion
{
	public void CreateExplosion(ExplosionType explosionType, Vector3 position, float damageScale = 1f, uint dimension = uint.MaxValue)
	{
		NAPI.Native.SendNativeToPlayersInRangeInDimension(position, 50f, dimension, 16405817240112490924uL, position.X, position.Y, position.Z, (int)explosionType, damageScale, true, false, 1f);
	}

	public void CreateOwnedExplosion(GTANetworkAPI.Player owner, ExplosionType explosionType, Vector3 position, float damageScale = 1f, uint dimension = uint.MaxValue)
	{
		NAPI.Native.SendNativeToPlayersInRangeInDimension(position, 50f, dimension, 4522075382744027402uL, owner.Handle, position.X, position.Y, position.Z, (int)explosionType, damageScale, true, false, 1f);
	}

	public void CreateProjectile(WeaponHash weapon, Vector3 start, Vector3 target, int damage, float speed = -1f, uint dimension = uint.MaxValue)
	{
		NAPI.Native.SendNativeToPlayersInDimension(dimension, 15201609155708206162uL, start.X, start.Y, start.Z, target.X, target.Y, target.Z, damage, 1, (int)weapon, null, true, false, speed);
	}

	public void CreateOwnedProjectile(GTANetworkAPI.Player owner, WeaponHash weapon, Vector3 start, Vector3 target, int damage, float speed = -1f, uint dimension = uint.MaxValue)
	{
		NAPI.Native.SendNativeToPlayersInDimension(dimension, 15201609155708206162uL, start.X, start.Y, start.Z, target.X, target.Y, target.Z, damage, 1, (int)weapon, owner.Handle.Value, true, false, speed);
	}
}
