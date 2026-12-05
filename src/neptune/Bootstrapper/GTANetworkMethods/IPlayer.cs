using System.Collections.Generic;
using GTANetworkAPI;

namespace GTANetworkMethods;

public interface IPlayer
{
	void BanPlayer(GTANetworkAPI.Player player);

	void BanPlayer(GTANetworkAPI.Player player, string reason);

	void ClearPlayerAccessory(GTANetworkAPI.Player player, int slot);

	void ClearPlayerTasks(GTANetworkAPI.Player player);

	void DeletePlayerWorldProp(GTANetworkAPI.Player player, int modelHash, Vector3 position, float radius);

	void DeletePlayerWorldProp(GTANetworkAPI.Player player, uint modelHash, Vector3 position, float radius);

	ComponentVariation GetPlayerAccessory(GTANetworkAPI.Player player, int slot);

	int GetPlayerAccessoryDrawable(GTANetworkAPI.Player player, int slot);

	int GetPlayerAccessoryTexture(GTANetworkAPI.Player player, int slot);

	string GetPlayerAddress(GTANetworkAPI.Player player);

	Vector3 GetPlayerAimingPoint(GTANetworkAPI.Player player);

	int GetPlayerArmor(GTANetworkAPI.Player player);

	ComponentVariation GetPlayerClothes(GTANetworkAPI.Player player, int slot);

	int GetPlayerClothesDrawable(GTANetworkAPI.Player player, int slot);

	int GetPlayerClothesTexture(GTANetworkAPI.Player player, int slot);

	WeaponHash GetPlayerCurrentWeapon(GTANetworkAPI.Player player);

	void SetPlayerCurrentWeapon(GTANetworkAPI.Player player, WeaponHash weapon);

	byte GetPlayerEyeColor(GTANetworkAPI.Player player);

	float GetPlayerFaceFeature(GTANetworkAPI.Player player, int id);

	GTANetworkAPI.Player GetPlayerFromHandle(NetHandle handle);

	GTANetworkAPI.Player GetPlayerFromName(string name);

	byte GetPlayerHairColor(GTANetworkAPI.Player player);

	HeadBlend GetPlayerHeadBlend(GTANetworkAPI.Player player);

	HeadOverlay GetPlayerHeadOverlay(GTANetworkAPI.Player player, int overlayId);

	int GetPlayerHealth(GTANetworkAPI.Player player);

	string GetPlayerName(GTANetworkAPI.Player player);

	int GetPlayerPing(GTANetworkAPI.Player player);

	string GetPlayerSerial(GTANetworkAPI.Player player);

	List<GTANetworkAPI.Player> GetPlayersInRadiusOfPlayer(double radius, GTANetworkAPI.Player player);

	List<GTANetworkAPI.Player> GetPlayersInRadiusOfPosition(double radius, Vector3 position);

	string GetPlayerSocialClubName(GTANetworkAPI.Player player);

	GTANetworkAPI.Vehicle GetPlayerVehicle(GTANetworkAPI.Player player);

	int GetPlayerVehicleSeat(GTANetworkAPI.Player player);

	Vector3 GetPlayerVelocity(GTANetworkAPI.Player player);

	int GetPlayerWeaponAmmo(GTANetworkAPI.Player player, WeaponHash weaponHash);

	WeaponHash[] GetPlayerWeapons(GTANetworkAPI.Player player);

	void GivePlayerWeapon(GTANetworkAPI.Player player, WeaponHash weaponHash, int ammo);

	bool IsCefEnabled(GTANetworkAPI.Player player);

	bool IsMediaStreamEnabled(GTANetworkAPI.Player player);

	bool IsPlayerAiming(GTANetworkAPI.Player player);

	bool IsPlayerConnected(GTANetworkAPI.Player player);

	bool IsPlayerDead(GTANetworkAPI.Player player);

	bool IsPlayerInAnyVehicle(GTANetworkAPI.Player player);

	bool IsPlayerInCover(GTANetworkAPI.Player player);

	bool IsPlayerOnLadder(GTANetworkAPI.Player player);

	bool IsPlayerReloading(GTANetworkAPI.Player player);

	bool IsPlayerRespawning(GTANetworkAPI.Player player);

	bool IsPlayerShooting(GTANetworkAPI.Player player);

	void KickPlayer(GTANetworkAPI.Player player);

	void KickPlayer(GTANetworkAPI.Player player, string reason);

	void KickPlayerSilent(GTANetworkAPI.Player player);

	void KickPlayerSilent(GTANetworkAPI.Player player, string reason);

	void PlayPlayerAnimation(GTANetworkAPI.Player player, int flag, string animDict, string animName, float speed = 8f);

	void PlayPlayerScenario(GTANetworkAPI.Player player, string scenarioName);

	void RemoveAllPlayerWeapons(GTANetworkAPI.Player player);

	void RemovePlayerWeapon(GTANetworkAPI.Player player, WeaponHash weapon);

	void SetPlayerAccessory(GTANetworkAPI.Player player, int slot, int drawable, int texture);

	void SetPlayerArmor(GTANetworkAPI.Player player, int armor);

	void SetPlayerClothes(GTANetworkAPI.Player player, int slot, int drawable, int texture);

	void SetPlayerEyeColor(GTANetworkAPI.Player player, byte color);

	void SetPlayerFaceFeature(GTANetworkAPI.Player player, int id, float scale);

	void SetPlayerHairColor(GTANetworkAPI.Player player, byte color, byte highlightColor);

	void SetPlayerHeadBlend(GTANetworkAPI.Player player, HeadBlend headblend);

	void SetPlayerHeadOverlay(GTANetworkAPI.Player player, int overlayId, HeadOverlay headOverlay);

	void SetPlayerHealth(GTANetworkAPI.Player player, int health);

	void SetPlayerIntoVehicle(GTANetworkAPI.Player player, NetHandle vehicle, int seat);

	bool SetPlayerName(GTANetworkAPI.Player player, string newName);

	void SetPlayerVelocity(GTANetworkAPI.Player player, Vector3 velocity);

	void SetPlayerWeaponAmmo(GTANetworkAPI.Player player, WeaponHash weaponHash, int ammo);

	void SpawnPlayer(GTANetworkAPI.Player player, Vector3 pos, float heading = 0f);

	void StopPlayerAnimation(GTANetworkAPI.Player player);

	void UpdatePlayerHeadBlend(GTANetworkAPI.Player player, float shapeMix, float skinMix, float thirdMix);

	void WarpPlayerOutOfVehicle(GTANetworkAPI.Player player);

	void SetPlayerCurrentWeaponAmmo(GTANetworkAPI.Player player, int value);

	int GetPlayerCurrentWeaponAmmo(GTANetworkAPI.Player player);

	void Eval(GTANetworkAPI.Player player, string code);
}
