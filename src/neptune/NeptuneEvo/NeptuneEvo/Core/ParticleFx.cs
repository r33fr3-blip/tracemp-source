using GTANetworkAPI;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.CustomEvents.Generated.Payloads;

namespace NeptuneEvo.Core;

internal class ParticleFx : Script
{
	private static string ToWireData(ParticleFxData? data)
	{
		if (data == null)
		{
			data = new ParticleFxData();
		}
		ParticleFxColor particleFxColor = data.rgb ?? new ParticleFxColor();
		return EventJson.Of(new ParticleFxDataPayload
		{
			scale = data.scale,
			r = particleFxColor.r,
			g = particleFxColor.g,
			b = particleFxColor.b,
			xOffset = data.xOffset,
			yOffset = data.yOffset,
			zOffset = data.zOffset,
			xRot = data.xRot,
			yRot = data.yRot,
			zRot = data.zRot
		});
	}

	public static void PlayFXonPos(Vector3 pos, float range, float xPos, float yPos, float zPos, string fxLib, string fxName, int dellTime = 1000, ParticleFxData? data = null)
	{
		ClientEvents.client_playFXonPosInRange(pos, range, xPos, yPos, zPos, fxLib, fxName, dellTime, ToWireData(data));
	}

	public static void PlayFXonPosOnce(Vector3 pos, float range, float xPos, float yPos, float zPos, string fxLib, string fxName, int dellTime = 1000, ParticleFxData? data = null)
	{
		ClientEvents.client_playFXonPosOnceInRange(pos, range, xPos, yPos, zPos, fxLib, fxName, dellTime, ToWireData(data));
	}

	public static void PlayFXonEntity(Vector3 pos, float range, Entity entity, string fxLib, string fxName, int dellTime = 1000, ParticleFxData? data = null)
	{
		ClientEvents.client_playFXonEntityInRange(pos, range, entity, fxLib, fxName, dellTime, ToWireData(data));
	}

	public static void PlayFXonEntityOnce(Vector3 pos, float range, Entity entity, string fxLib, string fxName, ParticleFxData? data = null)
	{
		ClientEvents.client_playFXonEntityOnceInRange(pos, range, entity, fxLib, fxName, ToWireData(data));
	}

	public static void PlayFXonEntityBone(Vector3 pos, float range, Entity entity, int boneName, string fxLib, string fxName, int dellTime = 1000, ParticleFxData? data = null)
	{
		ClientEvents.client_playFXonEntityBoneInRange(pos, range, entity, boneName, fxLib, fxName, dellTime, ToWireData(data));
	}
}
