using GTANetworkAPI;

namespace GTANetworkMethods;

public interface IParticle
{
	ParticleEffect CreateLoopedParticleEffectOnEntity(string ptfxLib, string ptfxName, NetHandle entity, Vector3 offset, Vector3 rotation, float scale, int bone = -1, uint dimension = uint.MaxValue);

	ParticleEffect CreateLoopedParticleEffectOnPosition(string ptfxLib, string ptfxName, Vector3 position, Vector3 rotation, float scale, uint dimension = uint.MaxValue);

	void CreateParticleEffectOnEntity(string ptfxLibrary, string ptfxName, NetHandle entity, Vector3 offset, Vector3 rotation, float scale, int boneIndex = -1, uint dimension = uint.MaxValue);

	void CreateParticleEffectOnPosition(string ptfxLibrary, string ptfxName, Vector3 position, Vector3 rotation, float scale, uint dimension = uint.MaxValue);
}
