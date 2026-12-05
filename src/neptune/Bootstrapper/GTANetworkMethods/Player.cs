using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using Bootstrapper;
using GTANetworkAPI;
using GTANetworkInternals;
using RAGE;

namespace GTANetworkMethods;

public class Player : Clean, IPlayer
{
	public void DeletePlayerWorldProp(GTANetworkAPI.Player player, int modelHash, Vector3 position, float radius)
	{
		Rage.RemoveObject(player.Handle.Value, (uint)modelHash, position.X, position.Y, position.Z, radius);
	}

	public void DeletePlayerWorldProp(GTANetworkAPI.Player player, uint modelHash, Vector3 position, float radius)
	{
		Rage.RemoveObject(player.Handle.Value, modelHash, position.X, position.Y, position.Z, radius);
	}

	public void SpawnPlayer(GTANetworkAPI.Player player, Vector3 pos, float heading = 0f)
	{
		Rage.SpawnPlayer(player.Handle.Value, pos.X, pos.Y, pos.Z, heading);
	}

	public GTANetworkAPI.Vehicle GetPlayerVehicle(GTANetworkAPI.Player player)
	{
		ushort num = Rage.GetPlayerVehicleId(player.Handle.Value);
		if (num != ushort.MaxValue)
		{
			return Entities.Vehicles.GetAt(num);
		}
		return null;
	}

	public GameTypes GetPlayerGameType(GTANetworkAPI.Player player)
	{
		return (GameTypes)Rage.GetPlayerGameType(player.Handle.Value);
	}

	public HeadOverlay GetPlayerHeadOverlay(GTANetworkAPI.Player player, int overlayId)
	{
		return Marshal.PtrToStructure<HeadOverlay>(Rage.GetPlayerHeadOverlay(player.Handle.Value, overlayId));
	}

	public void SetPlayerHeadOverlay(GTANetworkAPI.Player player, int overlayId, HeadOverlay headOverlay)
	{
		Rage.SetPlayerHeadOverlay(player.Handle.Value, overlayId, headOverlay.Index, headOverlay.Opacity, headOverlay.Color, headOverlay.SecondaryColor);
	}

	public HeadBlend GetPlayerHeadBlend(GTANetworkAPI.Player player)
	{
		return Marshal.PtrToStructure<HeadBlend>(Rage.GetPlayerHeadBlend(player.Handle.Value));
	}

	public void SetPlayerHeadBlend(GTANetworkAPI.Player player, HeadBlend headblend)
	{
		Rage.SetPlayerHeadBlend(player.Handle.Value, headblend.ShapeFirst, headblend.ShapeSecond, headblend.ShapeThird, headblend.SkinFirst, headblend.SkinSecond, headblend.SkinThird, headblend.ShapeMix, headblend.SkinMix, headblend.ThirdMix);
	}

	public void SetPlayerCustomization(GTANetworkAPI.Player player, bool gender, HeadBlend headblend, byte eyeColor, byte hairColor, byte highlightColor, float[] faceFeatures, Dictionary<int, HeadOverlay> headOverlays, Decoration[] decorations)
	{
		int count = headOverlays.Count;
		byte[] array = new byte[count];
		float[] array2 = new float[count];
		byte[] array3 = new byte[count];
		byte[] array4 = new byte[count];
		HeadOverlay[] array5 = headOverlays.Values.ToArray();
		for (int i = 0; i < array5.Length; i++)
		{
			HeadOverlay headOverlay = array5[i];
			array[i] = headOverlay.Index;
			array2[i] = headOverlay.Opacity;
			array3[i] = headOverlay.Color;
			array4[i] = headOverlay.SecondaryColor;
		}
		int num = decorations.Length;
		uint[] array6 = new uint[num];
		uint[] array7 = new uint[num];
		for (int j = 0; j < num; j++)
		{
			array6[j] = decorations[j].Collection;
			array7[j] = decorations[j].Overlay;
		}
		if (faceFeatures.Length != 0)
		{
			faceFeatures = new float[20];
		}
		Rage.SetPlayerCustomization(player.Handle.Value, gender, headblend.ShapeFirst, headblend.ShapeSecond, headblend.ShapeThird, headblend.SkinFirst, headblend.SkinSecond, headblend.SkinThird, headblend.ShapeMix, headblend.SkinMix, headblend.ThirdMix, eyeColor, hairColor, highlightColor, faceFeatures, count, headOverlays.Keys.ToArray(), array, array2, array3, array4, num, array6, array7);
	}

	public void UpdatePlayerHeadBlend(GTANetworkAPI.Player player, float shapeMix, float skinMix, float thirdMix)
	{
		Rage.UpdatePlayerHeadBlend(player.Handle.Value, shapeMix, skinMix, thirdMix);
	}

	public void SetPlayerEyeColor(GTANetworkAPI.Player player, byte color)
	{
		Rage.SetPlayerEyeColor(player.Handle.Value, color);
	}

	public byte GetPlayerEyeColor(GTANetworkAPI.Player player)
	{
		return Rage.GetPlayerEyeColor(player.Handle.Value);
	}

	public byte GetPlayerHairColor(GTANetworkAPI.Player player)
	{
		return Rage.GetPlayerHairColor(player.Handle.Value);
	}

	public void SetPlayerHairColor(GTANetworkAPI.Player player, byte color, byte highlightColor)
	{
		Rage.SetPlayerHairColor(player.Handle.Value, color, highlightColor);
	}

	public float GetPlayerFaceFeature(GTANetworkAPI.Player player, int id)
	{
		return Rage.GetPlayerFaceFeature(player.Handle.Value, id);
	}

	public void SetPlayerFaceFeature(GTANetworkAPI.Player player, int id, float scale)
	{
		Rage.SetPlayerFaceFeature(player.Handle.Value, id, scale);
	}

	public Color GetPlayerHeadBlendPaletteColor(GTANetworkAPI.Player player, int id)
	{
		return new Color(Rage.GetPlayerHeadBlendPaletteColor(player.Handle.Value, id));
	}

	public void SetPlayerHeadBlendPaletteColor(GTANetworkAPI.Player player, int id, Color color)
	{
		Rage.SetPlayerHeadBlendPaletteColor(player.Handle.Value, id, color.ToInt32());
	}

	public void RemovePlayerHeadBlendPaletteColor(GTANetworkAPI.Player player, int id)
	{
		Rage.RemovePlayerHeadBlendPaletteColor(player.Handle.Value, id);
	}

	public void ClearPlayerDecorations(GTANetworkAPI.Player player)
	{
		Rage.ClearPlayerDecorations(player.Handle.Value);
	}

	public void SetPlayerDecoration(GTANetworkAPI.Player player, Decoration decoration)
	{
		Rage.SetPlayerDecoration(player.Handle.Value, decoration.Collection, decoration.Overlay);
	}

	public void RemovePlayerDecoration(GTANetworkAPI.Player player, Decoration decoration)
	{
		Rage.RemovePlayerDecoration(player.Handle.Value, decoration.Collection, decoration.Overlay);
	}

	public void SetPlayerDecoration(GTANetworkAPI.Player player, Decoration[] decoration)
	{
		int num = decoration.Length;
		uint[] array = new uint[num];
		uint[] array2 = new uint[num];
		for (int i = 0; i < num; i++)
		{
			array[i] = decoration[i].Collection;
			array2[i] = decoration[i].Overlay;
		}
		Rage.SetPlayerDecorations(player.Handle.Value, num, array, array2);
	}

	public int GetPlayerHealth(GTANetworkAPI.Player player)
	{
		return (int)Rage.GetPlayerHealth(player.Handle.Value);
	}

	public void SetPlayerArmor(GTANetworkAPI.Player player, int armor)
	{
		Rage.SetPlayerArmour(player.Handle.Value, armor);
	}

	public int GetPlayerArmor(GTANetworkAPI.Player player)
	{
		return (int)Rage.GetPlayerArmour(player.Handle.Value);
	}

	public void SetPlayerHealth(GTANetworkAPI.Player player, int health)
	{
		Rage.SetPlayerHealth(player.Handle.Value, health);
	}

	public void SetPlayerIntoVehicle(GTANetworkAPI.Player player, NetHandle vehicle, int seat)
	{
		Rage.PutPlayerIntoVehicle(player.Handle.Value, vehicle.Value, (byte)seat);
	}

	public void WarpPlayerOutOfVehicle(GTANetworkAPI.Player player)
	{
		Rage.RemovePlayerFromVehicle(player.Handle.Value);
	}

	public string GetPlayerAddress(GTANetworkAPI.Player player)
	{
		return Marshal.PtrToStringAnsi(Rage.GetPlayerIp(player.Handle.Value));
	}

	public void KickPlayer(GTANetworkAPI.Player player, string reason)
	{
		Rage.KickPlayer(player.Handle.Value, reason);
	}

	public void KickPlayer(GTANetworkAPI.Player player)
	{
		Rage.KickPlayer(player.Handle.Value, "");
	}

	public void KickPlayerSilent(GTANetworkAPI.Player player, string reason)
	{
		Rage.KickPlayerSilent(player.Handle.Value, reason);
	}

	public void KickPlayerSilent(GTANetworkAPI.Player player)
	{
		Rage.KickPlayerSilent(player.Handle.Value, "");
	}

	public void BanPlayer(GTANetworkAPI.Player player, string reason)
	{
		Rage.BanPlayer(player.Handle.Value, reason);
	}

	public void BanPlayer(GTANetworkAPI.Player player)
	{
		Rage.BanPlayer(player.Handle.Value, "");
	}

	public WeaponHash[] GetPlayerWeapons(GTANetworkAPI.Player player)
	{
		API.NotImplementedFunc("GetPlayerWeapons");
		return null;
	}

	public WeaponHash GetPlayerCurrentWeapon(GTANetworkAPI.Player player)
	{
		return (WeaponHash)Rage.GetPlayerCurrentWeapon(player.Handle.Value);
	}

	public void SetPlayerCurrentWeapon(GTANetworkAPI.Player player, WeaponHash weapon)
	{
		Rage.SetPlayerCurrentWeapon(player.Handle.Value, (uint)weapon);
	}

	public void SetPlayerCurrentWeapon(GTANetworkAPI.Player player, uint weapon)
	{
		Rage.SetPlayerCurrentWeapon(player.Handle.Value, weapon);
	}

	public int GetPlayerCurrentWeaponAmmo(GTANetworkAPI.Player player)
	{
		return Rage.GetPlayerCurrentWeaponAmmo(player.Handle.Value);
	}

	public void Eval(GTANetworkAPI.Player player, string code)
	{
		Rage.EvalPlayer(player.Handle.Value, code);
	}

	public void SetPlayerCurrentWeaponAmmo(GTANetworkAPI.Player player, int value)
	{
		Rage.SetPlayerCurrentWeaponAmmo(player.Handle.Value, value);
	}

	public void GivePlayerWeapon(GTANetworkAPI.Player player, WeaponHash weaponHash, int ammo)
	{
		Rage.GivePlayerWeapon(player.Handle.Value, (uint)weaponHash, ammo);
	}

	public int GetPlayerWeaponAmmo(GTANetworkAPI.Player player, WeaponHash weaponHash)
	{
		return Rage.GetPlayerWeaponAmmo(player.Handle.Value, (uint)weaponHash);
	}

	public void SetPlayerWeaponAmmo(GTANetworkAPI.Player player, WeaponHash weaponHash, int ammo)
	{
		Rage.SetPlayerWeaponAmmo(player.Handle.Value, (uint)weaponHash, ammo);
	}

	public void RemovePlayerWeapon(GTANetworkAPI.Player player, WeaponHash weapon)
	{
		Rage.RemovePlayerWeapon(player.Handle.Value, (uint)weapon);
	}

	public void GivePlayerWeapon(GTANetworkAPI.Player player, uint weaponHash, int ammo)
	{
		Rage.GivePlayerWeapon(player.Handle.Value, weaponHash, ammo);
	}

	public int GetPlayerWeaponAmmo(GTANetworkAPI.Player player, uint weaponHash)
	{
		return Rage.GetPlayerWeaponAmmo(player.Handle.Value, weaponHash);
	}

	public void SetPlayerWeaponAmmo(GTANetworkAPI.Player player, uint weaponHash, int ammo)
	{
		Rage.SetPlayerWeaponAmmo(player.Handle.Value, weaponHash, ammo);
	}

	public void RemovePlayerWeapon(GTANetworkAPI.Player player, uint weapon)
	{
		Rage.RemovePlayerWeapon(player.Handle.Value, weapon);
	}

	public void RemoveAllPlayerWeapons(GTANetworkAPI.Player player)
	{
		Rage.RemoveAllPlayerWeapons(player.Handle.Value);
	}

	public string GetPlayerSocialClubName(GTANetworkAPI.Player player)
	{
		return Marshal.PtrToStringUTF8(Rage.GetPlayerSocialClub(player.Handle.Value));
	}

	public ulong GetPlayerSocialClubId(GTANetworkAPI.Player player)
	{
		return Rage.GetPlayerSocialClubId(player.Handle.Value);
	}

	public string GetPlayerSerial(GTANetworkAPI.Player player)
	{
		return Marshal.PtrToStringUTF8(Rage.GetPlayerSerial(player.Handle.Value));
	}

	public string GetPlayerName(GTANetworkAPI.Player player)
	{
		return Marshal.PtrToStringUTF8(Rage.GetPlayerName(player.Handle.Value));
	}

	public Vector3 GetPlayerVelocity(GTANetworkAPI.Player player)
	{
		return NAPI.Entity.GetEntityVelocity(player.Handle);
	}

	public void SetPlayerVelocity(GTANetworkAPI.Player player, Vector3 velocity)
	{
		NAPI.Entity.SetEntityVelocity(player.Handle, velocity);
	}

	public int GetPlayerVehicleSeat(GTANetworkAPI.Player player)
	{
		return Rage.GetPlayerVehicleSeat(player.Handle.Value);
	}

	public bool IsCefEnabled(GTANetworkAPI.Player player)
	{
		return true;
	}

	public bool IsMediaStreamEnabled(GTANetworkAPI.Player player)
	{
		return true;
	}

	public bool SetPlayerName(GTANetworkAPI.Player player, string newName)
	{
		Rage.SetPlayerName(player.Handle.Value, newName);
		return true;
	}

	public List<GTANetworkAPI.Player> GetPlayersInRadiusOfPlayer(double radius, GTANetworkAPI.Player player)
	{
		return GetPlayersInRadiusOfPosition(radius, player.Position);
	}

	public List<GTANetworkAPI.Player> GetPlayersInRadiusOfPosition(double radius, Vector3 position)
	{
		return NAPI.Pools.GetAllPlayers().Where(FilterByRadius).ToList();
		bool FilterByRadius(GTANetworkAPI.Player player)
		{
			if (player != null)
			{
				return Math.Pow(position.X - player.Position.X, 2.0) + Math.Pow(position.Y - player.Position.Y, 2.0) + Math.Pow(position.Z - player.Position.Z, 2.0) < Math.Pow(radius, 2.0);
			}
			return false;
		}
	}

	public void SetPlayerClothes(GTANetworkAPI.Player player, int slot, int drawable, int texture)
	{
		Rage.SetPlayerClothes(player.Handle.Value, slot, drawable, texture);
	}

	public void SetPlayerClothes(GTANetworkAPI.Player player, Dictionary<int, ComponentVariation> clothes)
	{
		int count = clothes.Count;
		int[] slot = clothes.Keys.ToArray();
		int[] array = new int[count];
		int[] array2 = new int[count];
		ComponentVariation[] array3 = clothes.Values.ToArray();
		for (int i = 0; i < count; i++)
		{
			array[i] = array3[i].Drawable;
			array2[i] = array3[i].Texture;
		}
		Rage.SetPlayerMultipleClothes(player.Handle.Value, count, slot, array, array2);
	}

	public ComponentVariation GetPlayerClothes(GTANetworkAPI.Player player, int slot)
	{
		return new ComponentVariation(Rage.GetPlayerClothes(player.Handle.Value, slot));
	}

	public int GetPlayerClothesDrawable(GTANetworkAPI.Player player, int slot)
	{
		return GetPlayerClothes(player, slot).Drawable;
	}

	public int GetPlayerClothesTexture(GTANetworkAPI.Player player, int slot)
	{
		return GetPlayerClothes(player, slot).Texture;
	}

	public void SetPlayerAccessory(GTANetworkAPI.Player player, int slot, int drawable, int texture)
	{
		Rage.SetPlayerAccessory(player.Handle.Value, slot, drawable, texture);
	}

	public void ClearPlayerAccessory(GTANetworkAPI.Player player, int slot)
	{
		SetPlayerAccessory(player, slot, 255, 0);
	}

	public ComponentVariation GetPlayerAccessory(GTANetworkAPI.Player player, int slot)
	{
		return new ComponentVariation(Rage.GetPlayerAccessory(player.Handle.Value, slot));
	}

	public int GetPlayerAccessoryDrawable(GTANetworkAPI.Player player, int slot)
	{
		return GetPlayerAccessory(player, slot).Drawable;
	}

	public int GetPlayerAccessoryTexture(GTANetworkAPI.Player player, int slot)
	{
		return GetPlayerAccessory(player, slot).Texture;
	}

	public void ClearPlayerTasks(GTANetworkAPI.Player player)
	{
		Rage.ClearPlayerTasks(player.Handle.Value);
	}

	public GTANetworkAPI.Player GetPlayerFromName(string name)
	{
		return NAPI.Pools.GetAllPlayers().FirstOrDefault((GTANetworkAPI.Player c) => GetPlayerName(c) == name);
	}

	public int GetPlayerPing(GTANetworkAPI.Player player)
	{
		return Rage.GetPlayerPing(player.Handle.Value);
	}

	public void FreezePlayerTime(GTANetworkAPI.Player client, bool freeze)
	{
		Program.Output("DEPRECATE: FreezePlayertime is deprecated.");
	}

	public void PlayPlayerAnimation(GTANetworkAPI.Player player, int flag, string animDict, string animName, float speed = 8f)
	{
		Rage.PlayPlayerAnimation(player.Handle.Value, animDict, animName, speed, flag);
	}

	public void PlayPlayerScenario(GTANetworkAPI.Player player, string scenarioName)
	{
		Rage.PlayPlayerScenario(player.Handle.Value, scenarioName);
	}

	public void StopPlayerAnimation(GTANetworkAPI.Player player)
	{
		ClearPlayerTasks(player);
	}

	public void EnablePlayerVoiceTo(GTANetworkAPI.Player player, GTANetworkAPI.Player target)
	{
		if (target != null)
		{
			Rage.EnablePlayerVoiceTo(player.Handle.Value, target.Handle.Value);
		}
	}

	public void DisablePlayerVoiceTo(GTANetworkAPI.Player player, GTANetworkAPI.Player target)
	{
		if (target != null)
		{
			Rage.DisablePlayerVoiceTo(player.Handle.Value, target.Handle.Value);
		}
	}

	public void SetPlayerSkin(GTANetworkAPI.Player player, PedHash modelHash)
	{
		Rage.SetEntityModel(player.Handle.Value, (byte)player.Handle.Type, (uint)modelHash);
	}

	public void SetPlayerSkin(GTANetworkAPI.Player player, uint modelHash)
	{
		Rage.SetEntityModel(player.Handle.Value, (byte)player.Handle.Type, modelHash);
	}

	public GTANetworkAPI.Player GetPlayerFromHandle(NetHandle handle)
	{
		if (handle.Type == EntityType.Player)
		{
			return Entities.Players.GetAt(handle.Value);
		}
		return null;
	}

	public bool IsPlayerConnected(GTANetworkAPI.Player player)
	{
		return Rage.IsPlayerConnected(player.Handle.Value);
	}

	public bool IsPlayerAiming(GTANetworkAPI.Player player)
	{
		return Rage.IsPlayerAiming(player.Handle.Value);
	}

	public bool IsPlayerShooting(GTANetworkAPI.Player player)
	{
		API.NotImplementedFunc("IsPlayerShooting");
		return false;
	}

	public bool IsPlayerReloading(GTANetworkAPI.Player player)
	{
		return Rage.IsPlayerReloading(player.Handle.Value);
	}

	public bool IsPlayerInCover(GTANetworkAPI.Player player)
	{
		return Rage.IsPlayerInCover(player.Handle.Value);
	}

	public bool IsPlayerOnLadder(GTANetworkAPI.Player player)
	{
		return Rage.IsPlayerOnLadder(player.Handle.Value);
	}

	public Vector3 GetPlayerAimingPoint(GTANetworkAPI.Player player)
	{
		return Marshal.PtrToStructure<Vector3>(Rage.GetPlayerAimingAt(player.Handle.Value));
	}

	public bool IsPlayerInAnyVehicle(GTANetworkAPI.Player player)
	{
		return Rage.IsPlayerInVehicle(player.Handle.Value);
	}

	public bool IsPlayerDead(GTANetworkAPI.Player player)
	{
		return GetPlayerHealth(player) <= 0;
	}

	public bool IsPlayerRespawning(GTANetworkAPI.Player player)
	{
		Program.Output("DEPRECATE: IsPlayerRespawning is deprecated.");
		return false;
	}

	public void SetPlayerNametag(GTANetworkAPI.Player player, string text)
	{
		Program.Output("DEPRECATE: SetPlayerNametag is deprecated.");
	}

	public string GetPlayerNametag(GTANetworkAPI.Player player)
	{
		Program.Output("DEPRECATE: GetPlayerNametag is deprecated.");
		return null;
	}

	public void ResetPlayerNametag(GTANetworkAPI.Player player)
	{
		Program.Output("DEPRECATE: ResetPlayerNametag is deprecated.");
	}
}
