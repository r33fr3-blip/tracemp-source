using System.Runtime.InteropServices;
using System.Threading;
using Bootstrapper;
using GTANetworkAPI;
using RAGE;

namespace GTANetworkMethods;

public class Blip : Clean, IBlip
{
	public GTANetworkAPI.Blip CreateBlip(uint sprite, Vector3 position, float scale, byte color, string name = "", byte alpha = byte.MaxValue, float drawDistance = 0f, bool shortRange = false, short rotation = 0, uint dimension = uint.MaxValue)
	{
		if (Thread.CurrentThread.ManagedThreadId != NAPI.MainThreadId)
		{
			API.NotThreadSafeFunc("CreateBlip");
			return null;
		}
		ushort id = Rage.CreateBlip(sprite, position.X, position.Y, position.Z, scale, color, name, alpha, drawDistance, shortRange, rotation, dimension);
		return Entities.Blips.GetAt(id);
	}

	public GTANetworkAPI.Blip CreateBlip(int sprite, Vector3 position, float scale, byte color, string name = "", byte alpha = byte.MaxValue, float drawDistance = 0f, bool shortRange = false, short rotation = 0, uint dimension = uint.MaxValue)
	{
		return CreateBlip((uint)sprite, position, scale, color, name, alpha, drawDistance, shortRange, rotation, dimension);
	}

	public GTANetworkAPI.Blip CreateBlip(Vector3 pos, float range, uint dimension = uint.MaxValue)
	{
		return CreateBlip(0, pos, 1f, 0, "", byte.MaxValue, range, shortRange: false, 0, dimension);
	}

	public GTANetworkAPI.Blip CreateBlip(Vector3 pos, uint dimension = uint.MaxValue)
	{
		return CreateBlip(0, pos, 1f, 0, "", byte.MaxValue, 0f, shortRange: false, 0, dimension);
	}

	public GTANetworkAPI.Blip CreateBlip(NetHandle entity)
	{
		API.NotImplementedFunc("CreateBlip");
		return null;
	}

	public void SetBlipColor(NetHandle blip, int color)
	{
		Rage.SetBlipColor(blip.Value, color);
	}

	public int GetBlipColor(NetHandle blip)
	{
		return Rage.GetBlipColor(blip.Value);
	}

	public void SetBlipName(NetHandle blip, string name)
	{
		Rage.SetBlipName(blip.Value, name);
	}

	public string GetBlipName(NetHandle blip)
	{
		return Marshal.PtrToStringUTF8(Rage.GetBlipName(blip.Value));
	}

	public void SetBlipTransparency(NetHandle blip, int alpha)
	{
		NAPI.Entity.SetEntityTransparency(blip, alpha);
	}

	public int GetBlipTransparency(NetHandle blip)
	{
		return NAPI.Entity.GetEntityTransparency(blip);
	}

	public void SetBlipShortRange(NetHandle blip, bool range)
	{
		Rage.SetBlipShortRange(blip.Value, range);
	}

	public bool GetBlipShortRange(NetHandle blip)
	{
		return Rage.GetBlipShortRange(blip.Value);
	}

	public void SetBlipPosition(NetHandle blip, Vector3 newPos)
	{
		Rage.SetEntityPosition(blip.Value, (byte)blip.Type, newPos.X, newPos.Y, newPos.Z);
	}

	public Vector3 GetBlipPosition(NetHandle blip)
	{
		return Rage.GetEntityPosition(blip.Value, (byte)blip.Type);
	}

	public void SetBlipSprite(NetHandle blip, int sprite)
	{
		NAPI.Entity.SetEntityModel(blip, sprite);
	}

	public void SetBlipSprite(NetHandle blip, uint sprite)
	{
		NAPI.Entity.SetEntityModel(blip, sprite);
	}

	public uint GetBlipSprite(NetHandle blip)
	{
		return NAPI.Entity.GetEntityModel(blip);
	}

	public void SetBlipScale(NetHandle blip, float scale)
	{
		Rage.SetBlipScale(blip.Value, scale);
	}

	public float GetBlipScale(NetHandle blip)
	{
		return Rage.GetBlipScale(blip.Value);
	}

	public void SetBlipRouteVisible(NetHandle blip, bool visible)
	{
		API.NotImplementedFunc("SetBlipRouteVisible");
	}

	public bool GetBlipRouteVisible(NetHandle blip)
	{
		API.NotImplementedFunc("GetBlipRouteVisible");
		return false;
	}

	public void SetBlipRouteColor(NetHandle blip, int color)
	{
		API.NotImplementedFunc("SetBlipRouteColor");
	}

	public int GetBlipRouteColor(NetHandle blip)
	{
		API.NotImplementedFunc("GetBlipRouteColor");
		return 0;
	}
}
