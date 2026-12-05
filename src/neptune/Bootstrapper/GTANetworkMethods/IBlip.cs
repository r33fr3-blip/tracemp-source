using GTANetworkAPI;

namespace GTANetworkMethods;

public interface IBlip
{
	GTANetworkAPI.Blip CreateBlip(int sprite, Vector3 position, float scale, byte color, string name = "", byte alpha = byte.MaxValue, float drawDistance = 0f, bool shortRange = false, short rotation = 0, uint dimension = uint.MaxValue);

	GTANetworkAPI.Blip CreateBlip(NetHandle entity);

	GTANetworkAPI.Blip CreateBlip(uint sprite, Vector3 position, float scale, byte color, string name = "", byte alpha = byte.MaxValue, float drawDistance = 0f, bool shortRange = false, short rotation = 0, uint dimension = uint.MaxValue);

	GTANetworkAPI.Blip CreateBlip(Vector3 pos, uint dimension = uint.MaxValue);

	GTANetworkAPI.Blip CreateBlip(Vector3 pos, float range, uint dimension = uint.MaxValue);

	int GetBlipColor(NetHandle blip);

	string GetBlipName(NetHandle blip);

	Vector3 GetBlipPosition(NetHandle blip);

	int GetBlipRouteColor(NetHandle blip);

	bool GetBlipRouteVisible(NetHandle blip);

	float GetBlipScale(NetHandle blip);

	bool GetBlipShortRange(NetHandle blip);

	uint GetBlipSprite(NetHandle blip);

	int GetBlipTransparency(NetHandle blip);

	void SetBlipColor(NetHandle blip, int color);

	void SetBlipName(NetHandle blip, string name);

	void SetBlipPosition(NetHandle blip, Vector3 newPos);

	void SetBlipRouteColor(NetHandle blip, int color);

	void SetBlipRouteVisible(NetHandle blip, bool visible);

	void SetBlipScale(NetHandle blip, float scale);

	void SetBlipShortRange(NetHandle blip, bool range);

	void SetBlipSprite(NetHandle blip, int sprite);

	void SetBlipSprite(NetHandle blip, uint sprite);

	void SetBlipTransparency(NetHandle blip, int alpha);
}
