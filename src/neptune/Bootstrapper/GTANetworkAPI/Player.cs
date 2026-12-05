using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Bootstrapper;
using GTANetworkMethods;

namespace GTANetworkAPI;

public class Player : Entity
{
	private List<RpcInfo> pendingTasks;

	public Vehicle Vehicle => NAPI.Player.GetPlayerVehicle(this);

	public GameTypes GameType => NAPI.Player.GetPlayerGameType(this);

	public bool IsInVehicle => NAPI.Player.IsPlayerInAnyVehicle(this);

	public int VehicleSeat => NAPI.Player.GetPlayerVehicleSeat(this);

	public int Ping => NAPI.Player.GetPlayerPing(this);

	public string Name
	{
		get
		{
			return NAPI.Player.GetPlayerName(this);
		}
		set
		{
			NAPI.Player.SetPlayerName(this, value);
		}
	}

	public string Serial => NAPI.Player.GetPlayerSerial(this);

	public string SocialClubName => NAPI.Player.GetPlayerSocialClubName(this);

	public ulong SocialClubId => NAPI.Player.GetPlayerSocialClubId(this);

	public bool IsCeFenabled => NAPI.Player.IsCefEnabled(this);

	public bool IsMediaStreamEnabled => NAPI.Player.IsMediaStreamEnabled(this);

	public new float Heading
	{
		get
		{
			return Rotation.Z;
		}
		set
		{
			Rage.SetPlayerHeading(Id, value);
		}
	}

	public Vector3 Velocity
	{
		get
		{
			return NAPI.Player.GetPlayerVelocity(this);
		}
		set
		{
			NAPI.Player.SetPlayerVelocity(this, value);
		}
	}

	public HeadBlend HeadBlend
	{
		get
		{
			return NAPI.Player.GetPlayerHeadBlend(this);
		}
		set
		{
			NAPI.Player.SetPlayerHeadBlend(this, value);
		}
	}

	public WeaponHash[] Weapons => NAPI.Player.GetPlayerWeapons(this);

	public WeaponHash CurrentWeapon => NAPI.Player.GetPlayerCurrentWeapon(this);

	public string Address => NAPI.Player.GetPlayerAddress(this);

	public int Health
	{
		get
		{
			return NAPI.Player.GetPlayerHealth(this);
		}
		set
		{
			NAPI.Player.SetPlayerHealth(this, value);
		}
	}

	public int Armor
	{
		get
		{
			return NAPI.Player.GetPlayerArmor(this);
		}
		set
		{
			NAPI.Player.SetPlayerArmor(this, value);
		}
	}

	public bool IsAiming => NAPI.Player.IsPlayerAiming(this);

	public bool IsShooting => NAPI.Player.IsPlayerShooting(this);

	public bool IsReloading => NAPI.Player.IsPlayerReloading(this);

	public bool IsInCover => NAPI.Player.IsPlayerInCover(this);

	public bool IsOnLadder => NAPI.Player.IsPlayerOnLadder(this);

	public Vector3 AimingPoint => NAPI.Player.GetPlayerAimingPoint(this);

	public bool Dead => NAPI.Player.IsPlayerDead(this);

	public string Nametag
	{
		get
		{
			return NAPI.Player.GetPlayerNametag(this);
		}
		set
		{
			NAPI.Player.SetPlayerNametag(this, value);
		}
	}

	public Player(NetHandle handle)
		: base(handle)
	{
		pendingTasks = new List<RpcInfo>();
	}

	public static implicit operator NetHandle(Player c)
	{
		return c.Handle;
	}

	public void SetOwnSharedData(string key, object value)
	{
		NAPI.Data.SetPlayerOwnSharedData(this, key, value);
	}

	public void SetOwnSharedData(Dictionary<string, object> value)
	{
		NAPI.Data.SetPlayerOwnSharedData(this, value);
	}

	public T GetOwnSharedData<T>(string key)
	{
		return (T)NAPI.Data.GetPlayerOwnSharedData(this, key);
	}

	public void ResetOwnSharedData(string key)
	{
		NAPI.Data.ResetPlayerOwnSharedData(this, key);
	}

	public bool HasOwnSharedData(string key)
	{
		return NAPI.Data.HasPlayerOwnSharedData(this, key);
	}

	public void SendChatMessage(string message)
	{
		NAPI.Chat.SendChatMessageToPlayer(this, message);
	}

	public void SendChatMessage(string sender, string message)
	{
		NAPI.Chat.SendChatMessageToPlayer(this, sender, message);
	}

	public void SendNotification(string message, bool flashing = true)
	{
		NAPI.Notification.SendNotificationToPlayer(this, message, flashing);
	}

	public void SendPictureNotificationToPlayer(string body, string pic, int flash, int iconType, string sender, string subject)
	{
		NAPI.Notification.SendPictureNotificationToPlayer(this, body, pic, flash, iconType, sender, subject);
	}

	public void SetIntoVehicle(NetHandle car, int seat)
	{
		NAPI.Player.SetPlayerIntoVehicle(this, car, seat);
	}

	public void WarpOutOfVehicle()
	{
		NAPI.Player.WarpPlayerOutOfVehicle(this);
	}

	public void SetSkin(PedHash newSkin)
	{
		NAPI.Player.SetPlayerSkin(this, newSkin);
	}

	public void SetSkin(uint newSkin)
	{
		NAPI.Player.SetPlayerSkin(this, newSkin);
	}

	public void PlayAnimation(string animDict, string animName, int flag)
	{
		NAPI.Player.PlayPlayerAnimation(this, flag, animDict, animName);
	}

	public void PlayScenario(string scenarioName)
	{
		NAPI.Player.PlayPlayerScenario(this, scenarioName);
	}

	public void StopAnimation()
	{
		NAPI.Player.StopPlayerAnimation(this);
	}

	public void EnableVoiceTo(Player target)
	{
		NAPI.Player.EnablePlayerVoiceTo(this, target);
	}

	public void DisableVoiceTo(Player target)
	{
		NAPI.Player.DisablePlayerVoiceTo(this, target);
	}

	public void ClearDecorations()
	{
		NAPI.Player.ClearPlayerDecorations(this);
	}

	public void SetDecoration(Decoration decoration)
	{
		NAPI.Player.SetPlayerDecoration(this, decoration);
	}

	public void RemoveDecoration(Decoration decoration)
	{
		NAPI.Player.RemovePlayerDecoration(this, decoration);
	}

	public void SetDecoration(Decoration[] decoration)
	{
		NAPI.Player.SetPlayerDecoration(this, decoration);
	}

	public void UpdateHeadBlend(float shapeMix, float skinMix, float thirdMix)
	{
		NAPI.Player.UpdatePlayerHeadBlend(this, shapeMix, skinMix, thirdMix);
	}

	public void SetCustomization(bool gender, HeadBlend headBlend, byte eyeColor, byte hairColor, byte highlightColor, float[] faceFeatures, Dictionary<int, HeadOverlay> headOverlays, Decoration[] decorations)
	{
		NAPI.Player.SetPlayerCustomization(this, gender, headBlend, eyeColor, hairColor, highlightColor, faceFeatures, headOverlays, decorations);
	}

	public void SetFaceFeature(int slot, float scale)
	{
		NAPI.Player.SetPlayerFaceFeature(this, slot, scale);
	}

	public float GetFaceFeature(int slot)
	{
		return NAPI.Player.GetPlayerFaceFeature(this, slot);
	}

	public void SetHeadBlendPaletteColor(int slot, Color color)
	{
		NAPI.Player.SetPlayerHeadBlendPaletteColor(this, slot, color);
	}

	public Color GetHeadBlendPaletteColor(int slot)
	{
		return NAPI.Player.GetPlayerHeadBlendPaletteColor(this, slot);
	}

	public void RemoveHeadBlendPaletteColor(int slot)
	{
		NAPI.Player.RemovePlayerHeadBlendPaletteColor(this, slot);
	}

	public void SetHeadOverlay(int overlayId, HeadOverlay headOverlay)
	{
		NAPI.Player.SetPlayerHeadOverlay(this, overlayId, headOverlay);
	}

	public HeadOverlay GetHeadOverlay(int overlayId)
	{
		return NAPI.Player.GetPlayerHeadOverlay(this, overlayId);
	}

	public void SetClothes(int slot, int drawable, int texture)
	{
		NAPI.Player.SetPlayerClothes(this, slot, drawable, texture);
	}

	public void SetClothes(Dictionary<int, ComponentVariation> clothes)
	{
		NAPI.Player.SetPlayerClothes(this, clothes);
	}

	public void SetAccessories(int slot, int drawable, int texture)
	{
		NAPI.Player.SetPlayerAccessory(this, slot, drawable, texture);
	}

	public int GetClothesDrawable(int slot)
	{
		return NAPI.Player.GetPlayerClothesDrawable(this, slot);
	}

	public int GetClothesTexture(int slot)
	{
		return NAPI.Player.GetPlayerClothesTexture(this, slot);
	}

	public int GetAccessoryDrawable(int slot)
	{
		return NAPI.Player.GetPlayerAccessoryDrawable(this, slot);
	}

	public int GetAccessoryTexture(int slot)
	{
		return NAPI.Player.GetPlayerAccessoryTexture(this, slot);
	}

	public void ClearAccessory(int slot)
	{
		NAPI.Player.ClearPlayerAccessory(this, slot);
	}

	public void GiveWeapon(WeaponHash weapon, int ammo)
	{
		NAPI.Player.GivePlayerWeapon(this, weapon, ammo);
	}

	public void SetWeaponAmmo(WeaponHash weapon, int ammo)
	{
		NAPI.Player.SetPlayerWeaponAmmo(this, weapon, ammo);
	}

	public int GetWeaponAmmo(WeaponHash weapon)
	{
		return NAPI.Player.GetPlayerWeaponAmmo(this, weapon);
	}

	public void RemoveWeapon(WeaponHash weapon)
	{
		NAPI.Player.RemovePlayerWeapon(this, weapon);
	}

	public void RemoveAllWeapons()
	{
		NAPI.Player.RemoveAllPlayerWeapons(this);
	}

	public void Kick(string reason)
	{
		NAPI.Player.KickPlayer(this, reason);
	}

	public void Kick()
	{
		NAPI.Player.KickPlayer(this);
	}

	public void KickSilent(string reason)
	{
		NAPI.Player.KickPlayerSilent(this, reason);
	}

	public void KickSilent()
	{
		NAPI.Player.KickPlayerSilent(this);
	}

	public void Ban(string reason)
	{
		NAPI.Player.BanPlayer(this, reason);
	}

	public void Ban()
	{
		NAPI.Player.BanPlayer(this);
	}

	public void Kill()
	{
		NAPI.Player.SetPlayerHealth(this, -1);
	}

	public void TriggerEvent(string eventName, params object[] args)
	{
		NAPI.ClientEvent.TriggerClientEvent(this, eventName, args);
	}

	public Task<object> TriggerProcedure(string procedureName, params object[] args)
	{
		return NAPI.ClientEvent.TriggerClientProc(this, procedureName, args);
	}

	public bool HasPendingRpc(string procedureName)
	{
		return NAPI.ClientEvent.HasPendingRpc(this, procedureName);
	}

	public bool HasPendingRpc()
	{
		return NAPI.ClientEvent.HasPendingRpc(this);
	}

	public void CancelPendingRpc(string procedureName)
	{
		NAPI.ClientEvent.CancelPendingRpc(this, procedureName);
	}

	public void CancelPendingRpc()
	{
		NAPI.ClientEvent.CancelPendingRpc(this);
	}

	internal void SetPendingRpc(ulong procName, uint callIdx, TaskCompletionSource<object> tsk)
	{
		pendingTasks.Add(new RpcInfo
		{
			ProcName = procName,
			CallIdx = callIdx,
			Task = tsk
		});
	}

	internal void ResolveRpc(uint callIdx, object result)
	{
		RpcInfo rpcInfo = pendingTasks.Find((RpcInfo inf) => inf.CallIdx == callIdx);
		if (rpcInfo != null)
		{
			pendingTasks.Remove(rpcInfo);
			rpcInfo.Task.SetResult(result);
		}
	}

	internal void RejectRpc(uint callIdx, int result)
	{
		RpcInfo rpcInfo = pendingTasks.Find((RpcInfo inf) => inf.CallIdx == callIdx);
		if (rpcInfo != null)
		{
			pendingTasks.Remove(rpcInfo);
			rpcInfo.Task.SetException(new Exception("RPC Rejected: " + RpcInfo.RejectionReasons[result]));
		}
	}

	public void TriggerEvent(string eventName, ClientEventResponse action, params object[] args)
	{
		NAPI.ClientEvent.TriggerClientEvent(this, eventName, action, args);
	}

	public void TriggerEventUnreliable(string eventName, ClientEventResponse action, params object[] args)
	{
		NAPI.ClientEvent.TriggerClientEvent(this, eventName, action, args);
	}

	public void Eval(string code)
	{
		NAPI.Player.Eval(this, code);
	}
}
