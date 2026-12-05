using GTANetworkAPI;

namespace GTANetworkMethods;

public class Particle : Clean, IParticle
{
	public ParticleEffect CreateLoopedParticleEffectOnPosition(string ptfxLib, string ptfxName, Vector3 position, Vector3 rotation, float scale, uint dimension = uint.MaxValue)
	{
		API.NotImplementedFunc("CreateLoopedParticleEffectOnPosition");
		return null;
	}

	public ParticleEffect CreateLoopedParticleEffectOnEntity(string ptfxLib, string ptfxName, NetHandle entity, Vector3 offset, Vector3 rotation, float scale, int bone = -1, uint dimension = uint.MaxValue)
	{
		API.NotImplementedFunc("CreateLoopedParticleEffectOnEntity");
		return null;
	}

	public void CreateParticleEffectOnPosition(string ptfxLibrary, string ptfxName, Vector3 position, Vector3 rotation, float scale, uint dimension = uint.MaxValue)
	{
		NAPI.Native.SendNativeToPlayersInRangeInDimension(position, 40f, dimension, 2671361570822135507uL, ptfxLibrary, ptfxName, position.X, position.Y, position.Z, rotation.X, rotation.Y, rotation.Z, scale, 0, 0, 0);
	}

	public void CreateParticleEffectOnEntity(string ptfxLibrary, string ptfxName, NetHandle entity, Vector3 offset, Vector3 rotation, float scale, int boneIndex = -1, uint dimension = uint.MaxValue)
	{
		if (boneIndex <= 0)
		{
			NAPI.Native.SendNativeToPlayersInRangeInDimension(NAPI.Entity.GetEntityPosition(entity), 40f, dimension, 960291159887317458uL, ptfxLibrary, ptfxName, entity, offset.X, offset.Y, offset.Z, rotation.X, rotation.Y, rotation.Z, scale, 0, 0, 0);
		}
		else
		{
			NAPI.Native.SendNativeToPlayersInRangeInDimension(NAPI.Entity.GetEntityPosition(entity), 40f, dimension, 1044398152630765081uL, ptfxLibrary, ptfxName, entity, offset.X, offset.Y, offset.Z, rotation.X, rotation.Y, rotation.Z, boneIndex, scale, 0, 0, 0);
		}
	}
}
