using System;
using System.Collections.Generic;
using System.Reflection;
using GTANetworkAPI;
using GTANetworkInternals;

namespace GTANetworkMethods;

public class Father : Clean, IEntity, IChat, IBlip, ICheckpoint, IClientEvent, IColShape, IData, IExplosion, IMarker, INative, INotification, IObject, IParticle, IPed, IPickup, IPlayer, IPools, IResource, IServer, ITextLabel, IUtil, IVehicle, IWorld, IACL
{
	private readonly IEntity _entityImplementation = NAPI.Entity;

	private readonly IChat _chatImplementation = NAPI.Chat;

	private readonly IBlip _blipImplementation = NAPI.Blip;

	private readonly ICheckpoint _checkpointImplementation = NAPI.Checkpoint;

	private readonly IClientEvent _clientEventImplementation = NAPI.ClientEvent;

	private readonly IColShape _colShapeImplementation = NAPI.ColShape;

	private readonly IData _dataImplementation = NAPI.Data;

	private readonly IExplosion _explosionImplementation = NAPI.Explosion;

	private readonly IMarker _markerImplementation = NAPI.Marker;

	private readonly INative _nativeImplementation = NAPI.Native;

	private readonly INotification _notificationImplementation = NAPI.Notification;

	private readonly IObject _objectImplementation = NAPI.Object;

	private readonly IParticle _particleImplementation = NAPI.Particle;

	private readonly IPed _pedImplementation = NAPI.Ped;

	private readonly IPickup _pickupImplementation = NAPI.Pickup;

	private readonly IPlayer _playerImplementation = NAPI.Player;

	private readonly IPools _poolsImplementation = NAPI.Pools;

	private readonly IResource _resourceImplementation = NAPI.Resource;

	private readonly IServer _serverImplementation = NAPI.Server;

	private readonly ITextLabel _textLabelImplementation = NAPI.TextLabel;

	private readonly IUtil _utilImplementation = NAPI.Util;

	private readonly IVehicle _vehicleImplementation = NAPI.Vehicle;

	private readonly IWorld _worldImplementation = NAPI.World;

	private readonly IACL _iaclImplementation = NAPI.ACL;

	public void DeleteEntity(NetHandle netHandle)
	{
		_entityImplementation.DeleteEntity(netHandle);
	}

	public bool DoesEntityExist(NetHandle entity)
	{
		return _entityImplementation.DoesEntityExist(entity);
	}

	public bool DoesEntityExistForPlayer(GTANetworkAPI.Player player, NetHandle entity)
	{
		return _entityImplementation.DoesEntityExistForPlayer(player, entity);
	}

	public uint GetEntityDimension(NetHandle entity)
	{
		return _entityImplementation.GetEntityDimension(entity);
	}

	public T GetEntityFromHandle<T>(NetHandle handle)
	{
		return _entityImplementation.GetEntityFromHandle<T>(handle);
	}

	public uint GetEntityModel(NetHandle ent)
	{
		return _entityImplementation.GetEntityModel(ent);
	}

	public Vector3 GetEntityPosition(NetHandle entity)
	{
		return _entityImplementation.GetEntityPosition(entity);
	}

	public Vector3 GetEntityRotation(NetHandle entity)
	{
		return _entityImplementation.GetEntityRotation(entity);
	}

	public byte GetEntityTransparency(NetHandle entity)
	{
		return _entityImplementation.GetEntityTransparency(entity);
	}

	public EntityType GetEntityType(NetHandle handle)
	{
		return _entityImplementation.GetEntityType(handle);
	}

	public Vector3 GetEntityVelocity(NetHandle entity)
	{
		return _entityImplementation.GetEntityVelocity(entity);
	}

	public void SetEntityDimension(NetHandle entity, uint dimension)
	{
		_entityImplementation.SetEntityDimension(entity, dimension);
	}

	public void SetEntityModel(NetHandle handle, int modelHash)
	{
		_entityImplementation.SetEntityModel(handle, modelHash);
	}

	public void SetEntityModel(NetHandle handle, uint modelHash)
	{
		_entityImplementation.SetEntityModel(handle, modelHash);
	}

	public void SetEntityPosition(NetHandle netHandle, Vector3 newPosition)
	{
		_entityImplementation.SetEntityPosition(netHandle, newPosition);
	}

	public void SetEntityRotation(NetHandle netHandle, Vector3 newRotation)
	{
		_entityImplementation.SetEntityRotation(netHandle, newRotation);
	}

	public void SetEntityTransparency(NetHandle entity, int newAlpha)
	{
		_entityImplementation.SetEntityTransparency(entity, newAlpha);
	}

	public void SetEntityVelocity(NetHandle netHandle, Vector3 newVelocity)
	{
		_entityImplementation.SetEntityVelocity(netHandle, newVelocity);
	}

	public void SendChatMessageToAll(string message, bool oldColors = true)
	{
		_chatImplementation.SendChatMessageToAll(message);
	}

	public void SendChatMessageToAll(string sender, string message, bool oldColors = true)
	{
		_chatImplementation.SendChatMessageToAll(sender, message);
	}

	public void SendChatMessageToPlayer(GTANetworkAPI.Player player, string message, bool oldColors = true)
	{
		_chatImplementation.SendChatMessageToPlayer(player, message);
	}

	public void SendChatMessageToPlayer(GTANetworkAPI.Player player, string sender, string message, bool oldColors = true)
	{
		_chatImplementation.SendChatMessageToPlayer(player, sender, message);
	}

	public GTANetworkAPI.Blip CreateBlip(int sprite, Vector3 position, float scale, byte color, string name = "", byte alpha = byte.MaxValue, float drawDistance = 0f, bool shortRange = false, short rotation = 0, uint dimension = uint.MaxValue)
	{
		return _blipImplementation.CreateBlip(sprite, position, scale, color, name, alpha, drawDistance, shortRange, rotation, dimension);
	}

	public GTANetworkAPI.Blip CreateBlip(NetHandle entity)
	{
		return _blipImplementation.CreateBlip(entity);
	}

	public GTANetworkAPI.Blip CreateBlip(uint sprite, Vector3 position, float scale, byte color, string name = "", byte alpha = byte.MaxValue, float drawDistance = 0f, bool shortRange = false, short rotation = 0, uint dimension = uint.MaxValue)
	{
		return _blipImplementation.CreateBlip(sprite, position, scale, color, name, alpha, drawDistance, shortRange, rotation, dimension);
	}

	public GTANetworkAPI.Blip CreateBlip(Vector3 pos, uint dimension = uint.MaxValue)
	{
		return _blipImplementation.CreateBlip(pos, dimension);
	}

	public GTANetworkAPI.Blip CreateBlip(Vector3 pos, float range, uint dimension = uint.MaxValue)
	{
		return _blipImplementation.CreateBlip(pos, range, dimension);
	}

	public int GetBlipColor(NetHandle blip)
	{
		return _blipImplementation.GetBlipColor(blip);
	}

	public string GetBlipName(NetHandle blip)
	{
		return _blipImplementation.GetBlipName(blip);
	}

	public Vector3 GetBlipPosition(NetHandle blip)
	{
		return _blipImplementation.GetBlipPosition(blip);
	}

	public int GetBlipRouteColor(NetHandle blip)
	{
		return _blipImplementation.GetBlipRouteColor(blip);
	}

	public bool GetBlipRouteVisible(NetHandle blip)
	{
		return _blipImplementation.GetBlipRouteVisible(blip);
	}

	public float GetBlipScale(NetHandle blip)
	{
		return _blipImplementation.GetBlipScale(blip);
	}

	public bool GetBlipShortRange(NetHandle blip)
	{
		return _blipImplementation.GetBlipShortRange(blip);
	}

	public uint GetBlipSprite(NetHandle blip)
	{
		return _blipImplementation.GetBlipSprite(blip);
	}

	public int GetBlipTransparency(NetHandle blip)
	{
		return _blipImplementation.GetBlipTransparency(blip);
	}

	public void SetBlipColor(NetHandle blip, int color)
	{
		_blipImplementation.SetBlipColor(blip, color);
	}

	public void SetBlipName(NetHandle blip, string name)
	{
		_blipImplementation.SetBlipName(blip, name);
	}

	public void SetBlipPosition(NetHandle blip, Vector3 newPos)
	{
		_blipImplementation.SetBlipPosition(blip, newPos);
	}

	public void SetBlipRouteColor(NetHandle blip, int color)
	{
		_blipImplementation.SetBlipRouteColor(blip, color);
	}

	public void SetBlipRouteVisible(NetHandle blip, bool visible)
	{
		_blipImplementation.SetBlipRouteVisible(blip, visible);
	}

	public void SetBlipScale(NetHandle blip, float scale)
	{
		_blipImplementation.SetBlipScale(blip, scale);
	}

	public void SetBlipShortRange(NetHandle blip, bool range)
	{
		_blipImplementation.SetBlipShortRange(blip, range);
	}

	public void SetBlipSprite(NetHandle blip, int sprite)
	{
		_blipImplementation.SetBlipSprite(blip, sprite);
	}

	public void SetBlipSprite(NetHandle blip, uint sprite)
	{
		_blipImplementation.SetBlipSprite(blip, sprite);
	}

	public void SetBlipTransparency(NetHandle blip, int alpha)
	{
		_blipImplementation.SetBlipTransparency(blip, alpha);
	}

	public GTANetworkAPI.Checkpoint CreateCheckpoint(int model, Vector3 pos, Vector3 dir, float scale, Color color, uint dimension = uint.MaxValue)
	{
		return _checkpointImplementation.CreateCheckpoint(model, pos, dir, scale, color, dimension);
	}

	public GTANetworkAPI.Checkpoint CreateCheckpoint(uint model, Vector3 pos, Vector3 dir, float scale, Color color, uint dimension = uint.MaxValue)
	{
		return _checkpointImplementation.CreateCheckpoint(model, pos, dir, scale, color, dimension);
	}

	public Color GetCheckpointColor(NetHandle marker)
	{
		return _checkpointImplementation.GetCheckpointColor(marker);
	}

	public Vector3 GetCheckpointDirection(NetHandle marker)
	{
		return _checkpointImplementation.GetCheckpointDirection(marker);
	}

	public float GetCheckpointScale(NetHandle marker)
	{
		return _checkpointImplementation.GetCheckpointScale(marker);
	}

	public void SetCheckpointColor(NetHandle marker, int alpha, int red, int green, int blue)
	{
		_checkpointImplementation.SetCheckpointColor(marker, alpha, red, green, blue);
	}

	public void SetCheckpointDirection(NetHandle marker, Vector3 dir)
	{
		_checkpointImplementation.SetCheckpointDirection(marker, dir);
	}

	public void SetCheckpointScale(NetHandle marker, float scale)
	{
		_checkpointImplementation.SetCheckpointScale(marker, scale);
	}

	public void TriggerClientEvent(GTANetworkAPI.Player player, string eventName, params object[] args)
	{
		_clientEventImplementation.TriggerClientEvent(player, eventName, args);
	}

	public void TriggerClientEventForAll(string eventName, params object[] args)
	{
		_clientEventImplementation.TriggerClientEventForAll(eventName, args);
	}

	public void TriggerClientEventInDimension(uint dimension, string eventName, params object[] args)
	{
		_clientEventImplementation.TriggerClientEventInDimension(dimension, eventName, args);
	}

	public void TriggerClientEventInRange(Vector3 pos, float range, string eventName, params object[] args)
	{
		_clientEventImplementation.TriggerClientEventInRange(pos, range, eventName, args);
	}

	public void TriggerClientEventToPlayers(GTANetworkAPI.Player[] players, string eventName, params object[] args)
	{
		_clientEventImplementation.TriggerClientEventToPlayers(players, eventName, args);
	}

	public void Register(MethodInfo method, string eventName, object classInstance)
	{
		_clientEventImplementation.Register(method, eventName, classInstance);
	}

	public void Unregister(string eventName)
	{
		_clientEventImplementation.Unregister(eventName);
	}

	public GTANetworkAPI.ColShape CreatCircleColShape(float x, float y, float range, uint dimension = uint.MaxValue)
	{
		return _colShapeImplementation.CreatCircleColShape(x, y, range, dimension);
	}

	public GTANetworkAPI.ColShape Create2DColShape(float x, float y, float width, float height, uint dimension = uint.MaxValue)
	{
		return _colShapeImplementation.Create2DColShape(x, y, width, height, dimension);
	}

	public GTANetworkAPI.ColShape Create3DColShape(Vector3 start, Vector3 end, uint dimension = uint.MaxValue)
	{
		return _colShapeImplementation.Create3DColShape(start, end, dimension);
	}

	public GTANetworkAPI.ColShape CreateCylinderColShape(Vector3 position, float range, float height, uint dimension = uint.MaxValue)
	{
		return _colShapeImplementation.CreateCylinderColShape(position, range, height, dimension);
	}

	public GTANetworkAPI.ColShape CreateSphereColShape(Vector3 position, float range, uint dimension = uint.MaxValue)
	{
		return _colShapeImplementation.CreateSphereColShape(position, range, dimension);
	}

	public void DeleteColShape(GTANetworkAPI.ColShape shape)
	{
		_colShapeImplementation.DeleteColShape(shape);
	}

	public bool IsPointWithinColshape(GTANetworkAPI.ColShape shape, Vector3 point)
	{
		return _colShapeImplementation.IsPointWithinColshape(shape, point);
	}

	public string[] GetAllEntityData(GTANetworkAPI.Entity entity)
	{
		return _dataImplementation.GetAllEntityData(entity);
	}

	public string[] GetAllEntitySharedData(GTANetworkAPI.Entity entity)
	{
		return _dataImplementation.GetAllEntitySharedData(entity);
	}

	public string[] GetAllWorldData()
	{
		return _dataImplementation.GetAllWorldData();
	}

	public string[] GetAllWorldSharedData()
	{
		return _dataImplementation.GetAllWorldSharedData();
	}

	public dynamic GetEntityData(GTANetworkAPI.Entity entity, string key)
	{
		return _dataImplementation.GetEntityData(entity, key);
	}

	public dynamic GetEntitySharedData(GTANetworkAPI.Entity entity, string key)
	{
		return _dataImplementation.GetEntitySharedData(entity, key);
	}

	public dynamic GetWorldData(string key)
	{
		return _dataImplementation.GetWorldData(key);
	}

	public dynamic GetWorldSharedData(string key)
	{
		return _dataImplementation.GetWorldSharedData(key);
	}

	public bool HasEntityData(GTANetworkAPI.Entity entity, string key)
	{
		return _dataImplementation.HasEntityData(entity, key);
	}

	public bool HasEntitySharedData(GTANetworkAPI.Entity entity, string key)
	{
		return _dataImplementation.HasEntitySharedData(entity, key);
	}

	public bool HasWorldData(string key)
	{
		return _dataImplementation.HasWorldData(key);
	}

	public bool HasWorldSharedData(string key)
	{
		return _dataImplementation.HasWorldSharedData(key);
	}

	public void ResetEntityData(GTANetworkAPI.Entity entity, string key)
	{
		_dataImplementation.ResetEntityData(entity, key);
	}

	public void ResetEntitySharedData(GTANetworkAPI.Entity entity, string key)
	{
		_dataImplementation.ResetEntitySharedData(entity, key);
	}

	public void ResetWorldData(string key)
	{
		_dataImplementation.ResetWorldData(key);
	}

	public void ResetWorldSharedData(string key)
	{
		_dataImplementation.ResetWorldSharedData(key);
	}

	public void SetEntityData(GTANetworkAPI.Entity entity, string key, object value)
	{
		_dataImplementation.SetEntityData(entity, key, value);
	}

	public void SetEntitySharedData(GTANetworkAPI.Entity entity, string key, object value)
	{
		_dataImplementation.SetEntitySharedData(entity, key, value);
	}

	public void SetWorldData(string key, object value)
	{
		_dataImplementation.SetWorldData(key, value);
	}

	public void SetWorldSharedData(string key, object value)
	{
		_dataImplementation.SetWorldSharedData(key, value);
	}

	public void CreateExplosion(ExplosionType explosionType, Vector3 position, float damageScale = 1f, uint dimension = uint.MaxValue)
	{
		_explosionImplementation.CreateExplosion(explosionType, position, damageScale, dimension);
	}

	public void CreateOwnedExplosion(GTANetworkAPI.Player owner, ExplosionType explosionType, Vector3 position, float damageScale = 1f, uint dimension = uint.MaxValue)
	{
		_explosionImplementation.CreateOwnedExplosion(owner, explosionType, position, damageScale, dimension);
	}

	public void CreateOwnedProjectile(GTANetworkAPI.Player owner, WeaponHash weapon, Vector3 start, Vector3 target, int damage, float speed = -1f, uint dimension = uint.MaxValue)
	{
		_explosionImplementation.CreateOwnedProjectile(owner, weapon, start, target, damage, speed, dimension);
	}

	public void CreateProjectile(WeaponHash weapon, Vector3 start, Vector3 target, int damage, float speed = -1f, uint dimension = uint.MaxValue)
	{
		_explosionImplementation.CreateProjectile(weapon, start, target, damage, speed, dimension);
	}

	public GTANetworkAPI.Marker CreateMarker(int markerType, Vector3 pos, Vector3 dir, Vector3 rot, float scale, Color color, bool bobUpAndDown = false, uint dimension = uint.MaxValue)
	{
		return _markerImplementation.CreateMarker(markerType, pos, dir, rot, scale, color, bobUpAndDown, dimension);
	}

	public GTANetworkAPI.Marker CreateMarker(uint markerType, Vector3 pos, Vector3 dir, Vector3 rot, float scale, Color color, bool bobUpAndDown = false, uint dimension = uint.MaxValue)
	{
		return _markerImplementation.CreateMarker(markerType, pos, dir, rot, scale, color, bobUpAndDown, dimension);
	}

	public bool GetMarkerBobUpAndDown(NetHandle marker)
	{
		return _markerImplementation.GetMarkerBobUpAndDown(marker);
	}

	public Color GetMarkerColor(NetHandle marker)
	{
		return _markerImplementation.GetMarkerColor(marker);
	}

	public Vector3 GetMarkerDirection(NetHandle marker)
	{
		return _markerImplementation.GetMarkerDirection(marker);
	}

	public float GetMarkerScale(NetHandle marker)
	{
		return _markerImplementation.GetMarkerScale(marker);
	}

	public uint GetMarkerType(NetHandle marker)
	{
		return _markerImplementation.GetMarkerType(marker);
	}

	public void SetMarkerBobUpAndDown(NetHandle marker, bool state)
	{
		_markerImplementation.SetMarkerBobUpAndDown(marker, state);
	}

	public void SetMarkerColor(NetHandle marker, int alpha, int red, int green, int blue)
	{
		_markerImplementation.SetMarkerColor(marker, alpha, red, green, blue);
	}

	public void SetMarkerDirection(NetHandle marker, Vector3 dir)
	{
		_markerImplementation.SetMarkerDirection(marker, dir);
	}

	public void SetMarkerScale(NetHandle marker, float scale)
	{
		_markerImplementation.SetMarkerScale(marker, scale);
	}

	public void SetMarkerType(NetHandle marker, int type)
	{
		_markerImplementation.SetMarkerType(marker, type);
	}

	public void SetMarkerType(NetHandle marker, uint type)
	{
		_markerImplementation.SetMarkerType(marker, type);
	}

	public T FetchNativeFromPlayer<T>(GTANetworkAPI.Player player, Hash native, params object[] args)
	{
		return _nativeImplementation.FetchNativeFromPlayer<T>(player, native, args);
	}

	public T FetchNativeFromPlayer<T>(GTANetworkAPI.Player player, ulong longHash, params object[] args)
	{
		return _nativeImplementation.FetchNativeFromPlayer<T>(player, longHash, args);
	}

	public void SendNativeToAllPlayers(Hash native, params object[] args)
	{
		_nativeImplementation.SendNativeToAllPlayers(native, args);
	}

	public void SendNativeToAllPlayers(ulong longHash, params object[] args)
	{
		_nativeImplementation.SendNativeToAllPlayers(longHash, args);
	}

	public void SendNativeToPlayer(GTANetworkAPI.Player player, Hash native, params object[] args)
	{
		_nativeImplementation.SendNativeToPlayer(player, native, args);
	}

	public void SendNativeToPlayer(GTANetworkAPI.Player player, ulong longHash, params object[] args)
	{
		_nativeImplementation.SendNativeToPlayer(player, longHash, args);
	}

	public void SendNativeToPlayersInDimension(uint dimension, Hash native, params object[] args)
	{
		_nativeImplementation.SendNativeToPlayersInDimension(dimension, native, args);
	}

	public void SendNativeToPlayersInDimension(uint dimension, ulong hash, params object[] args)
	{
		_nativeImplementation.SendNativeToPlayersInDimension(dimension, hash, args);
	}

	public void SendNativeToPlayersInRange(Vector3 pos, float range, Hash native, params object[] args)
	{
		_nativeImplementation.SendNativeToPlayersInRange(pos, range, native, args);
	}

	public void SendNativeToPlayersInRange(Vector3 pos, float range, ulong hash, params object[] args)
	{
		_nativeImplementation.SendNativeToPlayersInRange(pos, range, hash, args);
	}

	public void SendNativeToPlayersInRangeInDimension(Vector3 pos, float range, uint dimension, Hash native, params object[] args)
	{
		_nativeImplementation.SendNativeToPlayersInRangeInDimension(pos, range, dimension, native, args);
	}

	public void SendNativeToPlayersInRangeInDimension(Vector3 pos, float range, uint dimension, ulong hash, params object[] args)
	{
		_nativeImplementation.SendNativeToPlayersInRangeInDimension(pos, range, dimension, hash, args);
	}

	public void SendNotificationToAll(string message, bool flashing = false)
	{
		_notificationImplementation.SendNotificationToAll(message, flashing);
	}

	public void SendNotificationToPlayer(GTANetworkAPI.Player player, string message, bool flashing = false)
	{
		_notificationImplementation.SendNotificationToPlayer(player, message, flashing);
	}

	public void SendPictureNotificationToAll(string body, string pic, int flash, int iconType, string sender, string subject)
	{
		_notificationImplementation.SendPictureNotificationToAll(body, pic, flash, iconType, sender, subject);
	}

	public void SendPictureNotificationToPlayer(GTANetworkAPI.Player player, string body, string pic, int flash, int iconType, string sender, string subject)
	{
		_notificationImplementation.SendPictureNotificationToPlayer(player, body, pic, flash, iconType, sender, subject);
	}

	public GTANetworkAPI.Object CreateObject(int model, Vector3 pos, Quaternion rot, uint dimension = uint.MaxValue)
	{
		return _objectImplementation.CreateObject(model, pos, rot, dimension);
	}

	public GTANetworkAPI.Object CreateObject(uint model, Vector3 pos, Quaternion rot, uint dimension = uint.MaxValue)
	{
		return _objectImplementation.CreateObject(model, pos, rot, dimension);
	}

	public GTANetworkAPI.Object CreateObject(int model, Vector3 pos, Vector3 rot, byte alpha = byte.MaxValue, uint dimension = uint.MaxValue)
	{
		return _objectImplementation.CreateObject(model, pos, rot, alpha, dimension);
	}

	public GTANetworkAPI.Object CreateObject(uint model, Vector3 pos, Vector3 rot, byte alpha = byte.MaxValue, uint dimension = uint.MaxValue)
	{
		return _objectImplementation.CreateObject(model, pos, rot, alpha, dimension);
	}

	public ParticleEffect CreateLoopedParticleEffectOnEntity(string ptfxLib, string ptfxName, NetHandle entity, Vector3 offset, Vector3 rotation, float scale, int bone = -1, uint dimension = uint.MaxValue)
	{
		return _particleImplementation.CreateLoopedParticleEffectOnEntity(ptfxLib, ptfxName, entity, offset, rotation, scale, bone, dimension);
	}

	public ParticleEffect CreateLoopedParticleEffectOnPosition(string ptfxLib, string ptfxName, Vector3 position, Vector3 rotation, float scale, uint dimension = uint.MaxValue)
	{
		return _particleImplementation.CreateLoopedParticleEffectOnPosition(ptfxLib, ptfxName, position, rotation, scale, dimension);
	}

	public void CreateParticleEffectOnEntity(string ptfxLibrary, string ptfxName, NetHandle entity, Vector3 offset, Vector3 rotation, float scale, int boneIndex = -1, uint dimension = uint.MaxValue)
	{
		_particleImplementation.CreateParticleEffectOnEntity(ptfxLibrary, ptfxName, entity, offset, rotation, scale, boneIndex, dimension);
	}

	public void CreateParticleEffectOnPosition(string ptfxLibrary, string ptfxName, Vector3 position, Vector3 rotation, float scale, uint dimension = uint.MaxValue)
	{
		_particleImplementation.CreateParticleEffectOnPosition(ptfxLibrary, ptfxName, position, rotation, scale, dimension);
	}

	public GTANetworkAPI.Ped CreatePed(PedHash model, Vector3 pos, float heading, uint dimension = uint.MaxValue)
	{
		return _pedImplementation.CreatePed(model, pos, heading, dimension);
	}

	public GTANetworkAPI.Ped CreatePed(uint model, Vector3 pos, float heading, uint dimension = uint.MaxValue)
	{
		return _pedImplementation.CreatePed(model, pos, heading, dimension);
	}

	public GTANetworkAPI.Ped CreatePed(uint model, Vector3 pos, float heading, bool dynamic = false, bool invincible = false, bool frozen = false, bool controlLocked = true, uint dimension = uint.MaxValue)
	{
		return _pedImplementation.CreatePed(model, pos, heading, dynamic, invincible, frozen, controlLocked, dimension);
	}

	public void PlayPedAnimation(GTANetworkAPI.Ped ped, bool looped, string dictionary, string name)
	{
		throw new NotImplementedException();
	}

	public void PlayPedScenario(GTANetworkAPI.Ped ped, string scenario)
	{
		throw new NotImplementedException();
	}

	public void ClearPedTasks(GTANetworkAPI.Ped ped)
	{
		throw new NotImplementedException();
	}

	public GTANetworkAPI.Pickup CreatePickup(int model, Vector3 pos, Vector3 rot, bool vehicle, uint respawnTime, uint dimension = uint.MaxValue)
	{
		return _pickupImplementation.CreatePickup(model, pos, rot, vehicle, respawnTime, dimension);
	}

	public GTANetworkAPI.Pickup CreatePickup(PickupHash pickupHash, Vector3 pos, Vector3 rot, int amount, uint respawnTime, uint dimension = uint.MaxValue)
	{
		return _pickupImplementation.CreatePickup(pickupHash, pos, rot, amount, respawnTime, dimension);
	}

	public GTANetworkAPI.Pickup CreatePickup(uint model, Vector3 pos, Vector3 rot, bool vehicle, uint respawnTime, uint dimension = uint.MaxValue)
	{
		return _pickupImplementation.CreatePickup(model, pos, rot, vehicle, respawnTime, dimension);
	}

	public int GetPickupAmount(NetHandle pickup)
	{
		return _pickupImplementation.GetPickupAmount(pickup);
	}

	public uint GetPickupCustomModel(NetHandle pickup)
	{
		return _pickupImplementation.GetPickupCustomModel(pickup);
	}

	public bool GetPickupPickedUp(NetHandle pickup)
	{
		return _pickupImplementation.GetPickupPickedUp(pickup);
	}

	public void RespawnPickup(NetHandle pickup)
	{
		_pickupImplementation.RespawnPickup(pickup);
	}

	public void BanPlayer(GTANetworkAPI.Player player)
	{
		_playerImplementation.BanPlayer(player);
	}

	public void BanPlayer(GTANetworkAPI.Player player, string reason)
	{
		_playerImplementation.BanPlayer(player, reason);
	}

	public void ClearPlayerAccessory(GTANetworkAPI.Player player, int slot)
	{
		_playerImplementation.ClearPlayerAccessory(player, slot);
	}

	public void ClearPlayerTasks(GTANetworkAPI.Player player)
	{
		_playerImplementation.ClearPlayerTasks(player);
	}

	public void DeletePlayerWorldProp(GTANetworkAPI.Player player, int modelHash, Vector3 position, float radius)
	{
		_playerImplementation.DeletePlayerWorldProp(player, modelHash, position, radius);
	}

	public void DeletePlayerWorldProp(GTANetworkAPI.Player player, uint modelHash, Vector3 position, float radius)
	{
		_playerImplementation.DeletePlayerWorldProp(player, modelHash, position, radius);
	}

	public ComponentVariation GetPlayerAccessory(GTANetworkAPI.Player player, int slot)
	{
		return _playerImplementation.GetPlayerAccessory(player, slot);
	}

	public int GetPlayerAccessoryDrawable(GTANetworkAPI.Player player, int slot)
	{
		return _playerImplementation.GetPlayerAccessoryDrawable(player, slot);
	}

	public int GetPlayerAccessoryTexture(GTANetworkAPI.Player player, int slot)
	{
		return _playerImplementation.GetPlayerAccessoryTexture(player, slot);
	}

	public string GetPlayerAddress(GTANetworkAPI.Player player)
	{
		return _playerImplementation.GetPlayerAddress(player);
	}

	public Vector3 GetPlayerAimingPoint(GTANetworkAPI.Player player)
	{
		return _playerImplementation.GetPlayerAimingPoint(player);
	}

	public int GetPlayerArmor(GTANetworkAPI.Player player)
	{
		return _playerImplementation.GetPlayerArmor(player);
	}

	public ComponentVariation GetPlayerClothes(GTANetworkAPI.Player player, int slot)
	{
		return _playerImplementation.GetPlayerClothes(player, slot);
	}

	public int GetPlayerClothesDrawable(GTANetworkAPI.Player player, int slot)
	{
		return _playerImplementation.GetPlayerClothesDrawable(player, slot);
	}

	public int GetPlayerClothesTexture(GTANetworkAPI.Player player, int slot)
	{
		return _playerImplementation.GetPlayerClothesTexture(player, slot);
	}

	public WeaponHash GetPlayerCurrentWeapon(GTANetworkAPI.Player player)
	{
		return _playerImplementation.GetPlayerCurrentWeapon(player);
	}

	public void SetPlayerCurrentWeapon(GTANetworkAPI.Player player, WeaponHash weapon)
	{
		_playerImplementation.SetPlayerCurrentWeapon(player, weapon);
	}

	public byte GetPlayerEyeColor(GTANetworkAPI.Player player)
	{
		return _playerImplementation.GetPlayerEyeColor(player);
	}

	public float GetPlayerFaceFeature(GTANetworkAPI.Player player, int id)
	{
		return _playerImplementation.GetPlayerFaceFeature(player, id);
	}

	public GTANetworkAPI.Player GetPlayerFromHandle(NetHandle handle)
	{
		return _playerImplementation.GetPlayerFromHandle(handle);
	}

	public GTANetworkAPI.Player GetPlayerFromName(string name)
	{
		return _playerImplementation.GetPlayerFromName(name);
	}

	public byte GetPlayerHairColor(GTANetworkAPI.Player player)
	{
		return _playerImplementation.GetPlayerHairColor(player);
	}

	public HeadBlend GetPlayerHeadBlend(GTANetworkAPI.Player player)
	{
		return _playerImplementation.GetPlayerHeadBlend(player);
	}

	public HeadOverlay GetPlayerHeadOverlay(GTANetworkAPI.Player player, int overlayId)
	{
		return _playerImplementation.GetPlayerHeadOverlay(player, overlayId);
	}

	public int GetPlayerHealth(GTANetworkAPI.Player player)
	{
		return _playerImplementation.GetPlayerHealth(player);
	}

	public string GetPlayerName(GTANetworkAPI.Player player)
	{
		return _playerImplementation.GetPlayerName(player);
	}

	public int GetPlayerPing(GTANetworkAPI.Player player)
	{
		return _playerImplementation.GetPlayerPing(player);
	}

	public string GetPlayerSerial(GTANetworkAPI.Player player)
	{
		return _playerImplementation.GetPlayerSerial(player);
	}

	public List<GTANetworkAPI.Player> GetPlayersInRadiusOfPlayer(double radius, GTANetworkAPI.Player player)
	{
		return _playerImplementation.GetPlayersInRadiusOfPlayer(radius, player);
	}

	public List<GTANetworkAPI.Player> GetPlayersInRadiusOfPosition(double radius, Vector3 position)
	{
		return _playerImplementation.GetPlayersInRadiusOfPosition(radius, position);
	}

	public string GetPlayerSocialClubName(GTANetworkAPI.Player player)
	{
		return _playerImplementation.GetPlayerSocialClubName(player);
	}

	public GTANetworkAPI.Vehicle GetPlayerVehicle(GTANetworkAPI.Player player)
	{
		return _playerImplementation.GetPlayerVehicle(player);
	}

	public int GetPlayerVehicleSeat(GTANetworkAPI.Player player)
	{
		return _playerImplementation.GetPlayerVehicleSeat(player);
	}

	public Vector3 GetPlayerVelocity(GTANetworkAPI.Player player)
	{
		return _playerImplementation.GetPlayerVelocity(player);
	}

	public int GetPlayerWeaponAmmo(GTANetworkAPI.Player player, WeaponHash weaponHash)
	{
		return _playerImplementation.GetPlayerWeaponAmmo(player, weaponHash);
	}

	public WeaponHash[] GetPlayerWeapons(GTANetworkAPI.Player player)
	{
		return _playerImplementation.GetPlayerWeapons(player);
	}

	public void GivePlayerWeapon(GTANetworkAPI.Player player, WeaponHash weaponHash, int ammo)
	{
		_playerImplementation.GivePlayerWeapon(player, weaponHash, ammo);
	}

	public bool IsCefEnabled(GTANetworkAPI.Player player)
	{
		return _playerImplementation.IsCefEnabled(player);
	}

	public bool IsMediaStreamEnabled(GTANetworkAPI.Player player)
	{
		return _playerImplementation.IsMediaStreamEnabled(player);
	}

	public bool IsPlayerAiming(GTANetworkAPI.Player player)
	{
		return _playerImplementation.IsPlayerAiming(player);
	}

	public bool IsPlayerConnected(GTANetworkAPI.Player player)
	{
		return _playerImplementation.IsPlayerConnected(player);
	}

	public bool IsPlayerDead(GTANetworkAPI.Player player)
	{
		return _playerImplementation.IsPlayerDead(player);
	}

	public bool IsPlayerInAnyVehicle(GTANetworkAPI.Player player)
	{
		return _playerImplementation.IsPlayerInAnyVehicle(player);
	}

	public bool IsPlayerInCover(GTANetworkAPI.Player player)
	{
		return _playerImplementation.IsPlayerInCover(player);
	}

	public bool IsPlayerOnLadder(GTANetworkAPI.Player player)
	{
		return _playerImplementation.IsPlayerOnLadder(player);
	}

	public bool IsPlayerReloading(GTANetworkAPI.Player player)
	{
		return _playerImplementation.IsPlayerReloading(player);
	}

	public bool IsPlayerRespawning(GTANetworkAPI.Player player)
	{
		return _playerImplementation.IsPlayerRespawning(player);
	}

	public bool IsPlayerShooting(GTANetworkAPI.Player player)
	{
		return _playerImplementation.IsPlayerShooting(player);
	}

	public void KickPlayer(GTANetworkAPI.Player player)
	{
		_playerImplementation.KickPlayer(player);
	}

	public void KickPlayer(GTANetworkAPI.Player player, string reason)
	{
		_playerImplementation.KickPlayer(player, reason);
	}

	public void KickPlayerSilent(GTANetworkAPI.Player player)
	{
		_playerImplementation.KickPlayerSilent(player);
	}

	public void KickPlayerSilent(GTANetworkAPI.Player player, string reason)
	{
		_playerImplementation.KickPlayerSilent(player, reason);
	}

	public void PlayPlayerAnimation(GTANetworkAPI.Player player, int flag, string animDict, string animName, float speed = 8f)
	{
		_playerImplementation.PlayPlayerAnimation(player, flag, animDict, animName, speed);
	}

	public void PlayPlayerScenario(GTANetworkAPI.Player player, string scenarioName)
	{
		_playerImplementation.PlayPlayerScenario(player, scenarioName);
	}

	public void RemoveAllPlayerWeapons(GTANetworkAPI.Player player)
	{
		_playerImplementation.RemoveAllPlayerWeapons(player);
	}

	public void RemovePlayerWeapon(GTANetworkAPI.Player player, WeaponHash weapon)
	{
		_playerImplementation.RemovePlayerWeapon(player, weapon);
	}

	public void SetPlayerAccessory(GTANetworkAPI.Player player, int slot, int drawable, int texture)
	{
		_playerImplementation.SetPlayerAccessory(player, slot, drawable, texture);
	}

	public void SetPlayerArmor(GTANetworkAPI.Player player, int armor)
	{
		_playerImplementation.SetPlayerArmor(player, armor);
	}

	public void SetPlayerClothes(GTANetworkAPI.Player player, int slot, int drawable, int texture)
	{
		_playerImplementation.SetPlayerClothes(player, slot, drawable, texture);
	}

	public void SetPlayerEyeColor(GTANetworkAPI.Player player, byte color)
	{
		_playerImplementation.SetPlayerEyeColor(player, color);
	}

	public void SetPlayerFaceFeature(GTANetworkAPI.Player player, int id, float scale)
	{
		_playerImplementation.SetPlayerFaceFeature(player, id, scale);
	}

	public void SetPlayerHairColor(GTANetworkAPI.Player player, byte color, byte highlightColor)
	{
		_playerImplementation.SetPlayerHairColor(player, color, highlightColor);
	}

	public void SetPlayerHeadBlend(GTANetworkAPI.Player player, HeadBlend headblend)
	{
		_playerImplementation.SetPlayerHeadBlend(player, headblend);
	}

	public void SetPlayerHeadOverlay(GTANetworkAPI.Player player, int overlayId, HeadOverlay headOverlay)
	{
		_playerImplementation.SetPlayerHeadOverlay(player, overlayId, headOverlay);
	}

	public void SetPlayerHealth(GTANetworkAPI.Player player, int health)
	{
		_playerImplementation.SetPlayerHealth(player, health);
	}

	public void SetPlayerIntoVehicle(GTANetworkAPI.Player player, NetHandle vehicle, int seat)
	{
		_playerImplementation.SetPlayerIntoVehicle(player, vehicle, seat);
	}

	public bool SetPlayerName(GTANetworkAPI.Player player, string newName)
	{
		return _playerImplementation.SetPlayerName(player, newName);
	}

	public void SetPlayerVelocity(GTANetworkAPI.Player player, Vector3 velocity)
	{
		_playerImplementation.SetPlayerVelocity(player, velocity);
	}

	public void SetPlayerWeaponAmmo(GTANetworkAPI.Player player, WeaponHash weaponHash, int ammo)
	{
		_playerImplementation.SetPlayerWeaponAmmo(player, weaponHash, ammo);
	}

	public void SpawnPlayer(GTANetworkAPI.Player player, Vector3 pos, float heading = 0f)
	{
		_playerImplementation.SpawnPlayer(player, pos, heading);
	}

	public void StopPlayerAnimation(GTANetworkAPI.Player player)
	{
		_playerImplementation.StopPlayerAnimation(player);
	}

	public void UpdatePlayerHeadBlend(GTANetworkAPI.Player player, float shapeMix, float skinMix, float thirdMix)
	{
		_playerImplementation.UpdatePlayerHeadBlend(player, shapeMix, skinMix, thirdMix);
	}

	public void WarpPlayerOutOfVehicle(GTANetworkAPI.Player player)
	{
		_playerImplementation.WarpPlayerOutOfVehicle(player);
	}

	public void SetPlayerCurrentWeaponAmmo(GTANetworkAPI.Player player, int value)
	{
		_playerImplementation.SetPlayerCurrentWeaponAmmo(player, value);
	}

	public int GetPlayerCurrentWeaponAmmo(GTANetworkAPI.Player player)
	{
		return _playerImplementation.GetPlayerCurrentWeaponAmmo(player);
	}

	public void Eval(GTANetworkAPI.Player player, string code)
	{
		_playerImplementation.Eval(player, code);
	}

	public List<GTANetworkAPI.Player> GetAllPlayers()
	{
		return _poolsImplementation.GetAllPlayers();
	}

	public object Call(Script scriptEngine, string className, string methodName, params object[] arguments)
	{
		return _resourceImplementation.Call(scriptEngine, className, methodName, arguments);
	}

	public bool DoesConfigExist(Script scriptEngine, string configName)
	{
		return _resourceImplementation.DoesConfigExist(scriptEngine, configName);
	}

	public bool DoesResourceExist(string resource)
	{
		return _resourceImplementation.DoesResourceExist(resource);
	}

	public string[] GetAllResources()
	{
		return _resourceImplementation.GetAllResources();
	}

	public string GetCurrentGamemode()
	{
		return _resourceImplementation.GetCurrentGamemode();
	}

	public string[] GetMapGamemodes(string resource)
	{
		return _resourceImplementation.GetMapGamemodes(resource);
	}

	public IEnumerable<string> GetMapsForGamemode(string gamemode)
	{
		return _resourceImplementation.GetMapsForGamemode(gamemode);
	}

	public string GetResourceAuthor(string resource)
	{
		return _resourceImplementation.GetResourceAuthor(resource);
	}

	public CommandInfo GetResourceCommandInfo(string resource, string command)
	{
		return _resourceImplementation.GetResourceCommandInfo(resource, command);
	}

	public CommandInfo[] GetResourceCommandInfos(string resource)
	{
		return _resourceImplementation.GetResourceCommandInfos(resource);
	}

	public string[] GetResourceCommands(string resource)
	{
		return _resourceImplementation.GetResourceCommands(resource);
	}

	public string GetResourceDescription(string resource)
	{
		return _resourceImplementation.GetResourceDescription(resource);
	}

	public string GetResourceFolder(Script scriptEngine)
	{
		return _resourceImplementation.GetResourceFolder(scriptEngine);
	}

	public string GetResourceName(string resource)
	{
		return _resourceImplementation.GetResourceName(resource);
	}

	public T GetResourceSetting<T>(string resource, string setting)
	{
		return _resourceImplementation.GetResourceSetting<T>(resource, setting);
	}

	public string GetResourceSettingDescription(string resource, string setting)
	{
		return _resourceImplementation.GetResourceSettingDescription(resource, setting);
	}

	public string[] GetResourceSettings(string resource)
	{
		return _resourceImplementation.GetResourceSettings(resource);
	}

	public ResourceType GetResourceType(string resource)
	{
		return _resourceImplementation.GetResourceType(resource);
	}

	public string GetResourceVersion(string resource)
	{
		return _resourceImplementation.GetResourceVersion(resource);
	}

	public string[] GetRunningResources()
	{
		return _resourceImplementation.GetRunningResources();
	}

	public T GetSetting<T>(Script scriptEngine, string settingName)
	{
		return _resourceImplementation.GetSetting<T>(scriptEngine, settingName);
	}

	public string GetThisResource(Script scriptEngine)
	{
		return _resourceImplementation.GetThisResource(scriptEngine);
	}

	public bool HasResourceSetting(string resource, string settingName)
	{
		return _resourceImplementation.HasResourceSetting(resource, settingName);
	}

	public bool HasSetting(Script scriptEngine, string settingName)
	{
		return _resourceImplementation.HasSetting(scriptEngine, settingName);
	}

	public bool IsResourceRunning(string resource)
	{
		return _resourceImplementation.IsResourceRunning(resource);
	}

	public XmlGroup LoadXml(string path)
	{
		return _resourceImplementation.LoadXml(path);
	}

	public void SetResourceSetting(string resource, string setting, object value)
	{
		_resourceImplementation.SetResourceSetting(resource, setting, value);
	}

	public void SetSetting(Script scriptEngine, string settingName, object value)
	{
		_resourceImplementation.SetSetting(scriptEngine, settingName, value);
	}

	public bool StartResource(string resourceName)
	{
		return _resourceImplementation.StartResource(resourceName);
	}

	public bool StopResource(string name)
	{
		return _resourceImplementation.StopResource(name);
	}

	public int GetMaxPlayers()
	{
		return _serverImplementation.GetMaxPlayers();
	}

	public string GetServerName()
	{
		return _serverImplementation.GetServerName();
	}

	public int GetServerPort()
	{
		return _serverImplementation.GetServerPort();
	}

	public bool IsPasswordProtected()
	{
		return _serverImplementation.IsPasswordProtected();
	}

	public void SetCommandErrorMessage(string msg)
	{
		_serverImplementation.SetCommandErrorMessage(msg);
	}

	public void SetDefaultSpawnLocation(Vector3 location, float heading = 0f)
	{
		_serverImplementation.SetDefaultSpawnLocation(location, heading);
	}

	public void SetGamemodeName(string newName)
	{
		_serverImplementation.SetGamemodeName(newName);
	}

	public void SetLogCommandParamParserExceptions(bool value)
	{
		_serverImplementation.SetLogCommandParamParserExceptions(value);
	}

	public void SetLogRemoteEventParamParserExceptions(bool value)
	{
		_serverImplementation.SetLogRemoteEventParamParserExceptions(value);
	}

	public GTANetworkAPI.TextLabel CreateTextLabel(string text, Vector3 pos, float range, float size, int font, Color color, bool entitySeethrough = false, uint dimension = uint.MaxValue)
	{
		return _textLabelImplementation.CreateTextLabel(text, pos, range, size, font, color, entitySeethrough, dimension);
	}

	public Color GetTextLabelColor(NetHandle label)
	{
		return _textLabelImplementation.GetTextLabelColor(label);
	}

	public float GetTextLabelRange(NetHandle label)
	{
		return _textLabelImplementation.GetTextLabelRange(label);
	}

	public bool GetTextLabelSeethrough(NetHandle label)
	{
		return _textLabelImplementation.GetTextLabelSeethrough(label);
	}

	public string GetTextLabelText(NetHandle label)
	{
		return _textLabelImplementation.GetTextLabelText(label);
	}

	public void SetTextLabelColor(NetHandle label, int red, int green, int blue, int alpha)
	{
		_textLabelImplementation.SetTextLabelColor(label, red, green, blue, alpha);
	}

	public void SetTextLabelRange(NetHandle label, float newRange)
	{
		_textLabelImplementation.SetTextLabelRange(label, newRange);
	}

	public void SetTextLabelSeethrough(NetHandle label, bool seethrough)
	{
		_textLabelImplementation.SetTextLabelSeethrough(label, seethrough);
	}

	public void SetTextLabelText(NetHandle label, string newText)
	{
		_textLabelImplementation.SetTextLabelText(label, newText);
	}

	public void ConsoleOutput(string text)
	{
		_utilImplementation.ConsoleOutput(text);
	}

	public void ConsoleOutput(string text, params object[] args)
	{
		_utilImplementation.ConsoleOutput(text, args);
	}

	public dynamic FromJson(string json)
	{
		return _utilImplementation.FromJson(json);
	}

	public WeaponComponent[] GetAllWeaponComponents(WeaponHash weapon)
	{
		return _utilImplementation.GetAllWeaponComponents(weapon);
	}

	public uint GetHashKey(string input)
	{
		return _utilImplementation.GetHashKey(input);
	}

	public string GetHashSha256(string input)
	{
		return _utilImplementation.GetHashSha256(input);
	}

	public PedHash PedNameToModel(string modelName)
	{
		return _utilImplementation.PedNameToModel(modelName);
	}

	public PickupHash PickupNameToModel(string modelName)
	{
		return _utilImplementation.PickupNameToModel(modelName);
	}

	public string ToJson(object data)
	{
		return _utilImplementation.ToJson(data);
	}

	public VehicleHash VehicleNameToModel(string modelName)
	{
		return _utilImplementation.VehicleNameToModel(modelName);
	}

	public WeaponHash WeaponNameToModel(string modelName)
	{
		return _utilImplementation.WeaponNameToModel(modelName);
	}

	public GTANetworkAPI.Vehicle CreateVehicle(int model, Vector3 pos, float rot, int color1, int color2, string numberPlate = "", byte alpha = byte.MaxValue, bool locked = false, bool engine = true, uint dimension = 0u)
	{
		return _vehicleImplementation.CreateVehicle(model, pos, rot, color1, color2, numberPlate, alpha, locked, engine, dimension);
	}

	public GTANetworkAPI.Vehicle CreateVehicle(int model, Vector3 pos, Vector3 rot, int color1, int color2, string numberPlate = "", byte alpha = byte.MaxValue, bool locked = false, bool engine = true, uint dimension = 0u)
	{
		return _vehicleImplementation.CreateVehicle(model, pos, rot, color1, color2, numberPlate, alpha, locked, engine, dimension);
	}

	public GTANetworkAPI.Vehicle CreateVehicle(uint model, Vector3 pos, float rot, int color1, int color2, string numberPlate = "", byte alpha = byte.MaxValue, bool locked = false, bool engine = true, uint dimension = 0u)
	{
		return _vehicleImplementation.CreateVehicle(model, pos, rot, color1, color2, numberPlate, alpha, locked, engine, dimension);
	}

	public GTANetworkAPI.Vehicle CreateVehicle(VehicleHash model, Vector3 pos, float rot, Color color1, Color color2, string numberPlate = "", byte alpha = byte.MaxValue, bool locked = false, bool engine = true, uint dimension = 0u)
	{
		return _vehicleImplementation.CreateVehicle(model, pos, rot, color1, color2, numberPlate, alpha, locked, engine, dimension);
	}

	public GTANetworkAPI.Vehicle CreateVehicle(VehicleHash model, Vector3 pos, float rot, int color1, int color2, string numberPlate = "", byte alpha = byte.MaxValue, bool locked = false, bool engine = true, uint dimension = 0u)
	{
		return _vehicleImplementation.CreateVehicle(model, pos, rot, color1, color2, numberPlate, alpha, locked, engine, dimension);
	}

	public GTANetworkAPI.Vehicle CreateVehicle(VehicleHash model, Vector3 pos, Vector3 rot, int color1, int color2, string numberPlate = "", byte alpha = byte.MaxValue, bool locked = false, bool engine = true, uint dimension = 0u)
	{
		return _vehicleImplementation.CreateVehicle(model, pos, rot, color1, color2, numberPlate, alpha, locked, engine, dimension);
	}

	public void ExplodeVehicle(GTANetworkAPI.Vehicle vehicle)
	{
		_vehicleImplementation.ExplodeVehicle(vehicle);
	}

	public float GetVehicleBodyHealth(NetHandle vehicle)
	{
		return _vehicleImplementation.GetVehicleBodyHealth(vehicle);
	}

	public bool GetVehicleBulletproofTyres(NetHandle vehicle)
	{
		return _vehicleImplementation.GetVehicleBulletproofTyres(vehicle);
	}

	public int GetVehicleClass(VehicleHash model)
	{
		return _vehicleImplementation.GetVehicleClass(model);
	}

	public string GetVehicleClassName(int classId)
	{
		return _vehicleImplementation.GetVehicleClassName(classId);
	}

	public Color GetVehicleCustomPrimaryColor(NetHandle vehicle)
	{
		return _vehicleImplementation.GetVehicleCustomPrimaryColor(vehicle);
	}

	public Color GetVehicleCustomSecondaryColor(NetHandle vehicle)
	{
		return _vehicleImplementation.GetVehicleCustomSecondaryColor(vehicle);
	}

	public int GetVehicleDashboardColor(NetHandle vehicle)
	{
		return _vehicleImplementation.GetVehicleDashboardColor(vehicle);
	}

	public string GetVehicleDisplayName(VehicleHash model)
	{
		return _vehicleImplementation.GetVehicleDisplayName(model);
	}

	public GTANetworkAPI.Entity GetVehicleDriver(NetHandle vehicle)
	{
		return _vehicleImplementation.GetVehicleDriver(vehicle);
	}

	public float GetVehicleEngineHealth(NetHandle vehicle)
	{
		return _vehicleImplementation.GetVehicleEngineHealth(vehicle);
	}

	public float GetVehicleEnginePowerMultiplier(NetHandle vehicle)
	{
		return _vehicleImplementation.GetVehicleEnginePowerMultiplier(vehicle);
	}

	public bool GetVehicleEngineStatus(NetHandle vehicle)
	{
		return _vehicleImplementation.GetVehicleEngineStatus(vehicle);
	}

	public float GetVehicleEngineTorqueMultiplier(NetHandle vehicle)
	{
		return _vehicleImplementation.GetVehicleEngineTorqueMultiplier(vehicle);
	}

	public bool GetVehicleExtra(NetHandle vehicle, int slot)
	{
		return _vehicleImplementation.GetVehicleExtra(vehicle, slot);
	}

	public float GetVehicleHealth(NetHandle vehicle)
	{
		return _vehicleImplementation.GetVehicleHealth(vehicle);
	}

	public int GetVehicleLivery(NetHandle vehicle)
	{
		return _vehicleImplementation.GetVehicleLivery(vehicle);
	}

	public bool GetVehicleLocked(NetHandle vehicle)
	{
		return _vehicleImplementation.GetVehicleLocked(vehicle);
	}

	public float GetVehicleMaxAcceleration(VehicleHash model)
	{
		return _vehicleImplementation.GetVehicleMaxAcceleration(model);
	}

	public float GetVehicleMaxBraking(VehicleHash model)
	{
		return _vehicleImplementation.GetVehicleMaxBraking(model);
	}

	public int GetVehicleMaxPassengers(VehicleHash model)
	{
		return _vehicleImplementation.GetVehicleMaxPassengers(model);
	}

	public float GetVehicleMaxSpeed(VehicleHash model)
	{
		return _vehicleImplementation.GetVehicleMaxSpeed(model);
	}

	public float GetVehicleMaxTraction(VehicleHash model)
	{
		return _vehicleImplementation.GetVehicleMaxTraction(model);
	}

	public int GetVehicleMod(NetHandle vehicle, int slot)
	{
		return _vehicleImplementation.GetVehicleMod(vehicle, slot);
	}

	public Color GetVehicleNeonColor(NetHandle vehicle)
	{
		return _vehicleImplementation.GetVehicleNeonColor(vehicle);
	}

	public bool GetVehicleNeonState(NetHandle vehicle)
	{
		return _vehicleImplementation.GetVehicleNeonState(vehicle);
	}

	public string GetVehicleNumberPlate(NetHandle vehicle)
	{
		return _vehicleImplementation.GetVehicleNumberPlate(vehicle);
	}

	public int GetVehicleNumberPlateStyle(NetHandle vehicle)
	{
		return _vehicleImplementation.GetVehicleNumberPlateStyle(vehicle);
	}

	public List<GTANetworkAPI.Entity> GetVehicleOccupants(NetHandle vehicle)
	{
		return _vehicleImplementation.GetVehicleOccupants(vehicle);
	}

	public int GetVehiclePearlescentColor(NetHandle vehicle)
	{
		return _vehicleImplementation.GetVehiclePearlescentColor(vehicle);
	}

	public int GetVehiclePrimaryColor(NetHandle vehicle)
	{
		return _vehicleImplementation.GetVehiclePrimaryColor(vehicle);
	}

	public VehiclePaint GetVehiclePrimaryPaint(NetHandle vehicle)
	{
		return _vehicleImplementation.GetVehiclePrimaryPaint(vehicle);
	}

	public int GetVehicleSecondaryColor(NetHandle vehicle)
	{
		return _vehicleImplementation.GetVehicleSecondaryColor(vehicle);
	}

	public VehiclePaint GetVehicleSecondaryPaint(NetHandle vehicle)
	{
		return _vehicleImplementation.GetVehicleSecondaryPaint(vehicle);
	}

	public bool GetVehicleSirenState(NetHandle vehicle)
	{
		return _vehicleImplementation.GetVehicleSirenState(vehicle);
	}

	public bool GetVehicleSpecialLightStatus(NetHandle vehicle)
	{
		return _vehicleImplementation.GetVehicleSpecialLightStatus(vehicle);
	}

	public GTANetworkAPI.Vehicle GetVehicleTrailer(NetHandle vehicle)
	{
		return _vehicleImplementation.GetVehicleTrailer(vehicle);
	}

	public GTANetworkAPI.Vehicle GetVehicleTraileredBy(NetHandle vehicle)
	{
		return _vehicleImplementation.GetVehicleTraileredBy(vehicle);
	}

	public int GetVehicleTrimColor(NetHandle vehicle)
	{
		return _vehicleImplementation.GetVehicleTrimColor(vehicle);
	}

	public Color GetVehicleTyreSmokeColor(NetHandle vehicle)
	{
		return _vehicleImplementation.GetVehicleTyreSmokeColor(vehicle);
	}

	public int GetVehicleWheelColor(NetHandle vehicle)
	{
		return _vehicleImplementation.GetVehicleWheelColor(vehicle);
	}

	public int GetVehicleWheelType(NetHandle vehicle)
	{
		return _vehicleImplementation.GetVehicleWheelType(vehicle);
	}

	public int GetVehicleWindowTint(NetHandle vehicle)
	{
		return _vehicleImplementation.GetVehicleWindowTint(vehicle);
	}

	public void RemoveVehicleMod(NetHandle vehicle, int modType)
	{
		_vehicleImplementation.RemoveVehicleMod(vehicle, modType);
	}

	public void RepairVehicle(NetHandle vehicle)
	{
		_vehicleImplementation.RepairVehicle(vehicle);
	}

	public void SpawnVehicle(NetHandle vehicle, Vector3 position, float heading = 0f)
	{
		_vehicleImplementation.SpawnVehicle(vehicle, position, heading);
	}

	public void SetVehicleBodyHealth(NetHandle vehicle, float health)
	{
		_vehicleImplementation.SetVehicleBodyHealth(vehicle, health);
	}

	public void SetVehicleBulletproofTyres(NetHandle vehicle, bool state)
	{
		_vehicleImplementation.SetVehicleBulletproofTyres(vehicle, state);
	}

	public void SetVehicleCustomPrimaryColor(NetHandle vehicle, int red, int green, int blue)
	{
		_vehicleImplementation.SetVehicleCustomPrimaryColor(vehicle, red, green, blue);
	}

	public void SetVehicleCustomSecondaryColor(NetHandle vehicle, int red, int green, int blue)
	{
		_vehicleImplementation.SetVehicleCustomSecondaryColor(vehicle, red, green, blue);
	}

	public void SetVehicleDashboardColor(NetHandle vehicle, int type)
	{
		_vehicleImplementation.SetVehicleDashboardColor(vehicle, type);
	}

	public void SetVehicleEngineHealth(NetHandle vehicle, float health)
	{
		_vehicleImplementation.SetVehicleEngineHealth(vehicle, health);
	}

	public void SetVehicleEnginePowerMultiplier(NetHandle vehicle, float mult)
	{
		_vehicleImplementation.SetVehicleEnginePowerMultiplier(vehicle, mult);
	}

	public void SetVehicleEngineStatus(NetHandle vehicle, bool turnedOn)
	{
		_vehicleImplementation.SetVehicleEngineStatus(vehicle, turnedOn);
	}

	public void SetVehicleEngineTorqueMultiplier(NetHandle vehicle, float mult)
	{
		_vehicleImplementation.SetVehicleEngineTorqueMultiplier(vehicle, mult);
	}

	public void SetVehicleExtra(NetHandle vehicle, int slot, bool enabled)
	{
		_vehicleImplementation.SetVehicleExtra(vehicle, slot, enabled);
	}

	public void SetVehicleHealth(NetHandle vehicle, float health)
	{
		_vehicleImplementation.SetVehicleHealth(vehicle, health);
	}

	public void SetVehicleLivery(NetHandle vehicle, int livery)
	{
		_vehicleImplementation.SetVehicleLivery(vehicle, livery);
	}

	public void SetVehicleLocked(NetHandle vehicle, bool locked)
	{
		_vehicleImplementation.SetVehicleLocked(vehicle, locked);
	}

	public void SetVehicleMod(NetHandle vehicle, int modType, int mod)
	{
		_vehicleImplementation.SetVehicleMod(vehicle, modType, mod);
	}

	public void SetVehicleCustomTires(NetHandle vehicle, bool toggle)
	{
		_vehicleImplementation.SetVehicleCustomTires(vehicle, toggle);
	}

	public bool GetVehicleCustomTires(NetHandle vehicle)
	{
		return _vehicleImplementation.GetVehicleCustomTires(vehicle);
	}

	public void SetVehicleNeonColor(NetHandle vehicle, int r, int g, int b)
	{
		_vehicleImplementation.SetVehicleNeonColor(vehicle, r, g, b);
	}

	public void SetVehicleNeonState(NetHandle vehicle, bool turnedOn)
	{
		_vehicleImplementation.SetVehicleNeonState(vehicle, turnedOn);
	}

	public void SetVehicleNumberPlate(NetHandle vehicle, string plate)
	{
		_vehicleImplementation.SetVehicleNumberPlate(vehicle, plate);
	}

	public void SetVehicleNumberPlateStyle(NetHandle vehicle, int style)
	{
		_vehicleImplementation.SetVehicleNumberPlateStyle(vehicle, style);
	}

	public void SetVehiclePearlescentColor(NetHandle vehicle, int color)
	{
		_vehicleImplementation.SetVehiclePearlescentColor(vehicle, color);
	}

	public void SetVehiclePrimaryColor(NetHandle vehicle, int color)
	{
		_vehicleImplementation.SetVehiclePrimaryColor(vehicle, color);
	}

	public void SetVehiclePrimaryPaint(NetHandle vehicle, int paintType, int color)
	{
		_vehicleImplementation.SetVehiclePrimaryPaint(vehicle, paintType, color);
	}

	public void SetVehicleSecondaryColor(NetHandle vehicle, int color)
	{
		_vehicleImplementation.SetVehicleSecondaryColor(vehicle, color);
	}

	public void SetVehicleSecondaryPaint(NetHandle vehicle, int paintType, int color)
	{
		_vehicleImplementation.SetVehicleSecondaryPaint(vehicle, paintType, color);
	}

	public void SetVehicleSirenState(NetHandle vehicle, bool state)
	{
		_vehicleImplementation.SetVehicleSirenState(vehicle, state);
	}

	public void SetVehicleSpecialLightStatus(NetHandle vehicle, bool turnedOn)
	{
		_vehicleImplementation.SetVehicleSpecialLightStatus(vehicle, turnedOn);
	}

	public void SetVehicleTrimColor(NetHandle vehicle, int type)
	{
		_vehicleImplementation.SetVehicleTrimColor(vehicle, type);
	}

	public void SetVehicleTyreSmokeColor(NetHandle vehicle, Color color)
	{
		_vehicleImplementation.SetVehicleTyreSmokeColor(vehicle, color);
	}

	public void SetVehicleWheelColor(NetHandle vehicle, int color)
	{
		_vehicleImplementation.SetVehicleWheelColor(vehicle, color);
	}

	public void SetVehicleWheelType(NetHandle vehicle, int type)
	{
		_vehicleImplementation.SetVehicleWheelType(vehicle, type);
	}

	public void SetVehicleWindowTint(NetHandle vehicle, int type)
	{
		_vehicleImplementation.SetVehicleWindowTint(vehicle, type);
	}

	public TimeSpan GetTime()
	{
		return _worldImplementation.GetTime();
	}

	public Weather GetWeather()
	{
		return _worldImplementation.GetWeather();
	}

	public void RemoveIpl(string iplName)
	{
		_worldImplementation.RemoveIpl(iplName);
	}

	public void RequestIpl(string iplName)
	{
		_worldImplementation.RequestIpl(iplName);
	}

	public void ResetIplList()
	{
		_worldImplementation.ResetIplList();
	}

	public void SetTime(int hours, int minutes, int seconds)
	{
		_worldImplementation.SetTime(hours, minutes, seconds);
	}

	public void SetWeather(string weather)
	{
		_worldImplementation.SetWeather(weather);
	}

	public void SetWeather(Weather weather)
	{
		_worldImplementation.SetWeather(weather);
	}

	public void DeleteWorldProp(uint modelHash, Vector3 position, float radius)
	{
		_worldImplementation.DeleteWorldProp(modelHash, position, radius);
	}

	public void DeleteWorldProp(int modelHash, Vector3 position, float radius)
	{
		_worldImplementation.DeleteWorldProp(modelHash, position, radius);
	}

	public bool DoesPlayerHaveAccessToCommand(GTANetworkAPI.Player player, string cmd)
	{
		return _iaclImplementation.DoesPlayerHaveAccessToCommand(player, cmd);
	}

	public string GetPlayerAclGroup(GTANetworkAPI.Player player)
	{
		return _iaclImplementation.GetPlayerAclGroup(player);
	}

	public bool IsAclEnabled()
	{
		return _iaclImplementation.IsAclEnabled();
	}

	public bool IsPlayerLoggedIn(GTANetworkAPI.Player player)
	{
		return _iaclImplementation.IsPlayerLoggedIn(player);
	}

	public LoginResult LoginPlayer(GTANetworkAPI.Player player, string password)
	{
		return _iaclImplementation.LoginPlayer(player, password);
	}

	public void LogoutPlayer(GTANetworkAPI.Player player)
	{
		_iaclImplementation.LogoutPlayer(player);
	}
}
