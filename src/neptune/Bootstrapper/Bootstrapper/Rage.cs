using System;
using System.Runtime.InteropServices;
using System.Security;
using System.Text;
using GTANetworkAPI;
using NeoSmart.Hashing;
using NeoSmart.Hashing.XXHash;

namespace Bootstrapper;

[SecurityCritical]
internal class Rage
{
	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate int GetMaxPlayersDelegate();

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate uint GetEntityDimensionDelegate(ushort id, byte type);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void SetEntityDimensionDelegate(ushort id, byte type, uint dimension);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate uint GetEntityModelDelegate(ushort id, byte type);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void SetEntityModelDelegate(ushort id, byte type, uint model);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate byte GetEntityTransparencyDelegate(ushort id, byte type);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void SetEntityTransparencyDelegate(ushort id, byte type, byte alpha);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public unsafe delegate void GetEntityPositionInternalDelegate(ushort id, byte type, float* output);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void SetEntityPositionDelegate(ushort id, byte type, float x, float y, float z);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void DeleteEntityDelegate(ushort id, byte type);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void KickPlayerDelegate(ushort id, string reason);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void KickPlayerSilentDelegate(ushort id, string reason);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void BanPlayerDelegate(ushort id, string reason);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate bool IsPlayerAimingDelegate(ushort id);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate bool IsPlayerInVehicleDelegate(ushort id);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate bool IsPlayerInCoverDelegate(ushort id);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate bool IsPlayerOnLadderDelegate(ushort id);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate float GetPlayerHealthDelegate(ushort id);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void SetPlayerHealthDelegate(ushort id, float value);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate float GetPlayerArmourDelegate(ushort id);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void SetPlayerArmourDelegate(ushort id, float value);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate float GetPlayerHeadingDelegate(ushort id);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void SetPlayerHeadingDelegate(ushort id, float value);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void ExplodeVehicleDelegate(ushort id);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void SendChatMessageDelegate(ushort id, [MarshalAs(UnmanagedType.LPUTF8Str)] string message);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void SendChatMessageThreadSafeDelegate(ushort id, string message);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void PlayPlayerAnimationDelegate(ushort id, [MarshalAs(UnmanagedType.LPStr)] string dict, [MarshalAs(UnmanagedType.LPStr)] string name, float speed, int flag);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void PlayPlayerScenarioDelegate(ushort id, [MarshalAs(UnmanagedType.LPStr)] string name);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void SetPlayerNameDelegate(ushort id, [MarshalAs(UnmanagedType.LPUTF8Str)] string name);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void EvalPlayerDelegate(ushort id, [MarshalAs(UnmanagedType.LPUTF8Str)] string code);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate IntPtr GetPlayerNameDelegate(ushort id);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate IntPtr GetPlayerSerialDelegate(ushort id);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate IntPtr GetPlayerSocialClubDelegate(ushort id);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate ulong GetPlayerSocialClubIdDelegate(ushort id);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate IntPtr GetPlayerIpDelegate(ushort id);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void SendNotificationDelegate(ushort id, [MarshalAs(UnmanagedType.LPUTF8Str)] string message);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate bool IsPlayerConnectedDelegate(ushort id);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate bool IsPlayerReloadingDelegate(ushort id);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate IntPtr GetPlayerAimingAtDelegate(ushort id);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate bool DoesEntityExistForPlayerDelegate(ushort id, ushort entity, byte type);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void SetVehicleNumberPlateDelegate(ushort id, [MarshalAs(UnmanagedType.LPStr)] string numberPlate);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate IntPtr GetVehicleNumberPlateDelegate(ushort id);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate uint GetVehiclePassengerAtSeatDelegate(ushort id, byte seat);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void SetVehicleLockedDelegate(ushort id, bool toggle);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate bool GetVehicleLockedDelegate(ushort id);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate ushort GetVehicleTrailerDelegate(ushort id);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate ushort GetVehicleTraileredByDelegate(ushort id);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void SetVehicleSirenStateDelegate(ushort id, bool toggle);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void EnablePlayerVoiceToDelegate(ushort id, ushort targetId);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void DisablePlayerVoiceToDelegate(ushort id, ushort targetId);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate bool GetVehicleSirenStateDelegate(ushort id);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void SetVehicleExtraDelegate(ushort id, int state, bool toggle);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate bool GetVehicleExtraDelegate(ushort id, int state);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void SetVehicleEngineStatusDelegate(ushort id, bool toggle);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate bool GetVehicleEngineStatusDelegate(ushort id);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void SetVehicleModDelegate(ushort id, int state, int mod);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void SetVehicleCustomTiresDelegate(ushort id, bool enable);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate bool GetVehicleCustomTiresDelegate(ushort id);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate int GetVehicleModDelegate(ushort id, int state);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void SetVehiclePaintDelegate(ushort id, bool primary, int state);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate int GetVehiclePaintDelegate(ushort id, bool primary);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void SetVehicleNeonStateDelegate(ushort id, bool turnedOn);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate bool GetVehicleNeonStateDelegate(ushort id);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void SetVehicleNeonColorDelegate(ushort id, int color);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate int GetVehicleNeonColorDelegate(ushort id);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void SetTimeDelegate(int time);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate int GetTimeDelegate();

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void SetVehicleColorDelegate(ushort id, bool primary, int color);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate int GetVehicleColorDelegate(ushort id, bool primary);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void SetVehicleCustomColorDelegate(ushort id, bool primary, int color);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate int GetVehicleCustomColorDelegate(ushort id, bool primary);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate int GetPlayerPingDelegate(ushort id);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void SetPlayerClothesDelegate(ushort id, int slot, int drawable, int texture);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void SetPlayerMultipleClothesDelegate(ushort id, int count, int[] slot, int[] drawable, int[] texture);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate int GetPlayerClothesDelegate(ushort id, int slot);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void SetPlayerAccessoryDelegate(ushort id, int slot, int drawable, int texture);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate int GetPlayerAccessoryDelegate(ushort id, int slot);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void ClearPlayerTasksDelegate(ushort id);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate sbyte GetPlayerVehicleSeatDelegate(ushort id);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void SetEntityRotationDelegate(ushort id, byte type, float x, float y, float z);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public unsafe delegate void GetEntityRotationInternalDelegate(ushort id, byte type, float* output);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void SetEntityVelocityDelegate(ushort id, byte type, float x, float y, float z);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate IntPtr GetEntityVelocityDelegate(ushort id, byte type);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void PutPlayerIntoVehicleDelegate(ushort id, ushort vehicleId, byte seat);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void RemovePlayerFromVehicleDelegate(ushort id);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate bool DoesEntityExistDelegate(ushort id, byte type);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate float GetVehicleEngineHealthDelegate(ushort id);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void SetVehicleEngineHealthDelegate(ushort id, float health);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate float GetVehicleBodyHealthDelegate(ushort id);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void SetVehicleBodyHealthDelegate(ushort id, float health);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void RepairVehicleDelegate(ushort id);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void SpawnVehicleDelegate(ushort id, float x, float y, float z, float heading);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void SetBlipColorDelegate(ushort id, int color);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate int GetBlipColorDelegate(ushort id);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void SetBlipNameDelegate(ushort id, [MarshalAs(UnmanagedType.LPUTF8Str)] string name);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate IntPtr GetBlipNameDelegate(ushort id);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void SetBlipShortRangeDelegate(ushort id, bool shortRange);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate bool GetBlipShortRangeDelegate(ushort id);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void SetBlipScaleDelegate(ushort id, float scale);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate float GetBlipScaleDelegate(ushort id);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void SetCheckpointScaleDelegate(ushort id, float scale);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate float GetCheckpointScaleDelegate(ushort id);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void SetCheckpointDirectionDelegate(ushort id, float x, float y, float z);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate IntPtr GetCheckpointDirectionDelegate(ushort id);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void SetCheckpointColorDelegate(ushort id, int color);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate int GetCheckpointColorDelegate(ushort id);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void SetCheckpointVisibleDelegate(ushort id, bool state);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate bool GetCheckpointVisibleDelegate(ushort id);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void SetMarkerScaleDelegate(ushort id, float scale);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate float GetMarkerScaleDelegate(ushort id);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void SetMarkerVisibleDelegate(ushort id, bool state);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate bool GetMarkertVisibleDelegate(ushort id);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void SetMarkerBobUpAndDownDelegate(ushort id, bool state);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate bool GetMarkerBobUpAndDownDelegate(ushort id);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void SetMarkerDirectionDelegate(ushort id, float x, float y, float z);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate IntPtr GetMarkerDirectionDelegate(ushort id);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void SetMarkerColorDelegate(ushort id, int color);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate int GetMarkerColorDelegate(ushort id);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate ushort GetPlayerVehicleIdDelegate(ushort id);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate float GetPlayerFaceFeatureDelegate(ushort id, int featureId);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void SetPlayerFaceFeatureDelegate(ushort id, int featureId, float scale);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate int GetPlayerHeadBlendPaletteColorDelegate(ushort id, int typeId);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void SetPlayerHeadBlendPaletteColorDelegate(ushort id, int typeId, int color);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void RemovePlayerHeadBlendPaletteColorDelegate(ushort id, int typeId);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void DoesPlayerHaveDecorationDelegate(ushort id, uint collection, uint overlay);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void RemovePlayerDecorationDelegate(ushort id, uint collection, uint overlay);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void ClearPlayerDecorationsDelegate(ushort id);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void SetPlayerDecorationDelegate(ushort id, uint collection, uint overlay);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void SetPlayerDecorationsDelegate(ushort id, int count, uint[] collection, uint[] overlay);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate byte GetPlayerHairColorDelegate(ushort id);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void SetPlayerHairColorDelegate(ushort id, byte color, byte highlightColor);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate byte GetPlayerEyeColorDelegate(ushort id);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void SetPlayerEyeColorDelegate(ushort id, byte color);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void UpdatePlayerHeadBlendDelegate(ushort id, float shapeMix, float skinMix, float thirdMix);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void SetPlayerCustomizationDelegate(ushort id, bool gender, byte shape1, byte shape2, byte shape3, byte skin1, byte skin2, byte skin3, float shapeMix, float skinMix, float thirdMix, byte eyeColor, byte hairColor, byte highlightColor, float[] faceFeatures, int headOverlaysCount, int[] hoIds, byte[] hoIndexes, float[] hoOpacity, byte[] hoColors, byte[] hoSecColors, int decCount, uint[] decCollections, uint[] decOverlays);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void SetPlayerHeadBlendDelegate(ushort id, byte shape1, byte shape2, byte shape3, byte skin1, byte skin2, byte skin3, float shapeMix, float skinMix, float thirdMix);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate IntPtr GetPlayerHeadBlendDelegate(ushort id);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate IntPtr GetPlayerHeadOverlayDelegate(ushort id, int ovId);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void SetPlayerHeadOverlayDelegate(ushort id, int ovId, byte overlayId, float opacity, byte color, byte secondaryColor);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void SetDummyEntityTypeDelegate(ushort id, int dummyType);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate int GetDummyEntityTypeDelegate(ushort id);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void SetTextLabelTextDelegate(ushort id, [MarshalAs(UnmanagedType.LPUTF8Str)] string text);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate IntPtr GetTextLabelTextDelegate(ushort id);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void SetTextLabelRangeDelegate(ushort id, float range);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate float GetTextLabelRangeDelegate(ushort id);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void SetTextLabelColorDelegate(ushort id, int color);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate int GetTextLabelColorDelegate(ushort id);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void SetTextLabelSeethroughDelegate(ushort id, bool seethrough);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate bool GetTextLabelSeethroughDelegate(ushort id);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate bool IsPointWithinColshapeDelegate(ushort id, float x, float y, float z);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate ushort CreateCircleColShapeDelegate(float x, float y, float range, uint dimension);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate ushort CreateSphereColShapeDelegate(float x, float y, float z, float range, uint dimension);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate ushort CreateCylinderColShapeDelegate(float x, float y, float z, float range, float height, uint dimension);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate ushort Create2DColShapeDelegate(float x, float y, float width, float height, uint dimension);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate ushort Create3DColShapeDelegate(float x, float y, float z, float x2, float y2, float z2, uint dimension);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate ushort CreateObjectDelegate(uint model, float x, float y, float z, float rotX, float rotY, float rotZ, byte alpha, uint dimension);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate ushort CreateVehicleDelegate(uint model, float x, float y, float z, float heading, [MarshalAs(UnmanagedType.LPStr)] string numberPlate, byte alpha, int colorType, int color1, int color2, bool locked, bool engine, uint dimension);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate ushort CreatePedDelegate(uint model, float x, float y, float z, float heading, bool dynamic, bool invincible, bool frozen, bool controlLocked, uint dimension);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate ushort GetPedControllerDelegate(ushort id);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void SetPedControllerDelegate(ushort id, ushort controller);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate ushort GetVehicleControllerDelegate(ushort id);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void SetVehicleControllerDelegate(ushort id, ushort controller);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate ushort CreateBlipDelegate(uint model, float x, float y, float z, float scale, byte color, [MarshalAs(UnmanagedType.LPUTF8Str)] string name, byte alpha, float drawDistance, bool shortRange, short rotation, uint dimension);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public unsafe delegate ushort CreateDummyEntityDelegate(int type, int count, ulong* key, uint dimension);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate ushort CreateTextLabelDelegate([MarshalAs(UnmanagedType.LPUTF8Str)] string text, float x, float y, float z, int font, int color, float range, bool seethough, uint dimension);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate ushort CreateMarkerDelegate(uint model, float x, float y, float z, float rotX, float rotY, float rotZ, float dirX, float dirY, float dirZ, float scale, int color, uint dimension);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate ushort CreateCheckpointDelegate(uint model, float x, float y, float z, float rotX, float rotY, float rotZ, float scale, int color, uint dimension);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void SetEntitySharedDataDelegate(ushort id, byte type, ulong key);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void SetPlayerOwnSharedDataDelegate(ushort id, ulong key);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public unsafe delegate void SetEntitySharedDataBinBufferDelegate(ushort id, byte type, ulong key, byte* buff, int length);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void SetEntitySharedDataBooleanDelegate(ushort id, byte type, ulong key, bool data);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void SetEntitySharedDataInt32Delegate(ushort id, byte type, ulong key, int data);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void SetEntitySharedDataUInt32Delegate(ushort id, byte type, ulong key, uint data);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void SetEntitySharedDataInt64Delegate(ushort id, byte type, ulong key, long data);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void SetEntitySharedDataUInt64Delegate(ushort id, byte type, ulong key, ulong data);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void SetEntitySharedDataEntityDelegate(ushort id, byte type, ulong key, ushort entityid, byte entityType);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void SetEntitySharedDataObjectDelegate(ushort id, byte type, ulong key, [MarshalAs(UnmanagedType.LPUTF8Str)] string data);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void SetEntitySharedDataStringDelegate(ushort id, byte type, ulong key, [MarshalAs(UnmanagedType.LPUTF8Str)] string data);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void SetEntitySharedDataVectorDelegate(ushort id, byte type, ulong key, float x, float y, float z);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void SetEntitySharedDataFloatDelegate(ushort id, byte type, ulong key, float value);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public unsafe delegate void SetEntityMultipleSharedDataDelegate(ushort id, byte type, int count, ulong* key);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public unsafe delegate void SetPlayerOwnMultipleSharedDataDelegate(ushort id, int count, ulong* key);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate IntPtr GetEntitySharedDataDelegate(ushort id, byte type, ulong key);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate IntPtr GetPlayerOwnSharedDataDelegate(ushort id, ulong key);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void SetWeatherDelegate([MarshalAs(UnmanagedType.LPStr)] string name);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void RequestIplDelegate([MarshalAs(UnmanagedType.LPStr)] string ipl);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void RemoveIplDelegate([MarshalAs(UnmanagedType.LPStr)] string ipl);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate IntPtr GetWeatherDelegate();

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void InvokeNativeForPlayerDelegate(ushort id, ulong hash);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate IntPtr AllocEvent_TSDelegate();

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate IntPtr PushEventInt32_TSDelegate(IntPtr eventsSlot, int value);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate IntPtr PushEventUInt32_TSDelegate(IntPtr eventsSlot, uint value);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate IntPtr PushEventInt64_TSDelegate(IntPtr eventsSlot, long value);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate IntPtr PushEventUInt64_TSDelegate(IntPtr eventsSlot, ulong value);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate IntPtr PushEventFloat_TSDelegate(IntPtr eventsSlot, float value);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate IntPtr PushEventVector_TSDelegate(IntPtr eventsSlot, float x, float y, float z);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate IntPtr PushEventEntity_TSDelegate(IntPtr eventsSlot, ushort id, byte type);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate IntPtr PushEventString_TSDelegate(IntPtr eventsSlot, [MarshalAs(UnmanagedType.LPUTF8Str)] string str);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate IntPtr PushEventObject_TSDelegate(IntPtr eventsSlot, [MarshalAs(UnmanagedType.LPUTF8Str)] string str);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public unsafe delegate IntPtr PushEventMsgPackObject_TSDelegate(IntPtr eventsSlot, byte* obj, int size);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public unsafe delegate IntPtr PushEventBinBuffer_TSDelegate(IntPtr eventsSlot, byte* buffer, int length);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate IntPtr PushEventBoolean_TSDelegate(IntPtr eventsSlot, bool v);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate IntPtr PushEventNull_TSDelegate(IntPtr eventsSlot);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void PushEventInt32Delegate(int value);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void PushEventUInt32Delegate(uint value);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void PushEventInt64Delegate(long value);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void PushEventUInt64Delegate(ulong value);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void PushEventFloatDelegate(float value);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void PushEventVectorDelegate(float x, float y, float z);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void PushEventEntityDelegate(ushort id, byte type);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void PushEventStringDelegate([MarshalAs(UnmanagedType.LPUTF8Str)] string str);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public unsafe delegate IntPtr PushEventBinBufferDelegate(byte* buffer, int length);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void PushEventObjectDelegate([MarshalAs(UnmanagedType.LPUTF8Str)] string str);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public unsafe delegate void PushEventMsgPackObjectDelegate(byte* obj, int size);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void PushEventBooleanDelegate(bool v);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void PushEventNullDelegate();

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void InvokeNativeToAllDelegate(ulong hash);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void InvokeNativeToPlayersInRangeDelegate(float x, float y, float z, float range, uint dimension, ulong hash);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void InvokeNativeToPlayersInDimensionDelegate(uint dimension, ulong hash);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void InvokeNativeForPlayersDelegate(ushort[] players, int playersCount, ulong hash);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void TriggerClientEventDelegate(ushort id, ulong text, bool reliable);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate uint TriggerClientProcedureDelegate(ushort id, ulong text);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void ReplyRpcDelegate(ushort id, uint text);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void RejectRpcDelegate(ushort id, ulong text);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate bool HasPendingRpcDelegate(ushort id, ulong text);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void CancelPendingRpcDelegate(ushort id, ulong text);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void TriggerClientEvent_TSDelegate(IntPtr eventsSlot, int argsCount, ushort id, ulong evName);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void TriggerClientEventForAll_TSDelegate(IntPtr eventsSlot, int argsCount, ulong evName);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void TriggerClientEventForPlayers_TSDelegate(IntPtr eventsSlot, int argsCount, ushort[] players, int playersCount, ulong evName);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate ulong TriggerClientEventEventedDelegate(ushort id, ulong text);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void TriggerClientEventForAllDelegate(ulong text);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void TriggerLocalEventDelegate(ulong text);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void TriggerClientEventForPlayersDelegate(ushort[] players, int playersCount, ulong text);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void TriggerClientEventInRangeDelegate(float x, float y, float z, float range, uint dimension, ulong text);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void TriggerClientEventInDimensionDelegate(uint dimension, ulong text);

	public delegate void BroadcastMessageDelegate([MarshalAs(UnmanagedType.LPUTF8Str)] string message);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void SpawnPlayerDelegate(ushort id, float x, float y, float z, float heading);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void RemoveObjectDelegate(ushort id, uint model, float x, float y, float z, float radius);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void SetPlayerWeaponAmmoDelegate(ushort id, uint model, int ammo);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate int GetPlayerWeaponAmmoDelegate(ushort id, uint model);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate uint GetPlayerCurrentWeaponDelegate(ushort id);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate uint SetPlayerCurrentWeaponDelegate(ushort id, uint model);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate int GetPlayerCurrentWeaponAmmoDelegate(ushort id);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate int SetPlayerCurrentWeaponAmmoDelegate(ushort id, int ammo);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void GivePlayerWeaponDelegate(ushort id, uint weapon, int ammo);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void RemovePlayerWeaponDelegate(ushort id, uint weapon);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void RemoveAllPlayerWeaponsDelegate(ushort id);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate bool GetVehicleSpecialLightStatusDelegate(ushort id);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void SetVehicleSpecialLightStatusDelegate(ushort id, bool state);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate bool HasEntitySharedDataDelegate(ushort id, byte type, ulong key);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate bool HasPlayerOwnSharedDataDelegate(ushort id, ulong key);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate int GetPlayerGameTypeDelegate(ushort id);

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void StartBatchDelegate();

	[SuppressUnmanagedCodeSecurity]
	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	public delegate void EndBatchDelegate();

	public static CreateBlipDelegate CreateBlip;

	public static SetBlipColorDelegate SetBlipColor;

	public static GetBlipColorDelegate GetBlipColor;

	public static SetBlipNameDelegate SetBlipName;

	public static GetBlipNameDelegate GetBlipName;

	public static SetBlipShortRangeDelegate SetBlipShortRange;

	public static GetBlipShortRangeDelegate GetBlipShortRange;

	public static SetBlipScaleDelegate SetBlipScale;

	public static GetBlipScaleDelegate GetBlipScale;

	public static CreateCheckpointDelegate CreateCheckpoint;

	public static CreateMarkerDelegate CreateMarker;

	public static GetCheckpointColorDelegate GetCheckpointColor;

	public static SetCheckpointColorDelegate SetCheckpointColor;

	public static GetMarkerColorDelegate GetMarkerColor;

	public static SetMarkerColorDelegate SetMarkerColor;

	public static GetCheckpointDirectionDelegate GetCheckpointDirection;

	public static SetCheckpointDirectionDelegate SetCheckpointDirection;

	public static GetMarkerDirectionDelegate GetMarkerDirection;

	public static SetMarkerDirectionDelegate SetMarkerDirection;

	public static GetCheckpointVisibleDelegate GetCheckpointVisible;

	public static SetCheckpointVisibleDelegate SetCheckpointVisible;

	public static SetMarkerVisibleDelegate SetMarkerVisible;

	public static GetMarkerScaleDelegate GetMarkerScale;

	public static SetMarkerScaleDelegate SetMarkerScale;

	public static GetCheckpointScaleDelegate GetCheckpointScale;

	public static SetCheckpointScaleDelegate SetCheckpointScale;

	public static CreateCircleColShapeDelegate CreateCircleColShape;

	public static CreateSphereColShapeDelegate CreateSphereColShape;

	public static CreateCylinderColShapeDelegate CreateCylinderColShape;

	public static Create2DColShapeDelegate Create2DColShape;

	public static Create3DColShapeDelegate Create3DColShape;

	public static IsPointWithinColshapeDelegate IsPointWithinColshape;

	public static GetEntityDimensionDelegate GetEntityDimension;

	public static SetEntityDimensionDelegate SetEntityDimension;

	public static GetEntityModelDelegate GetEntityModel;

	public static SetEntityModelDelegate SetEntityModel;

	public static SetEntityTransparencyDelegate SetEntityTransparency;

	public static GetEntityTransparencyDelegate GetEntityTransparency;

	public static GetEntityPositionInternalDelegate GetEntityPositionInternal;

	public static GetEntityRotationInternalDelegate GetEntityRotationInternal;

	public static SetEntityPositionDelegate SetEntityPosition;

	public static SetEntityRotationDelegate SetEntityRotation;

	public static GetEntityVelocityDelegate GetEntityVelocity;

	public static SetEntityVelocityDelegate SetEntityVelocity;

	public static DeleteEntityDelegate DeleteEntity;

	public static DoesEntityExistDelegate DoesEntityExist;

	public static CreateObjectDelegate CreateObject;

	public static SetTimeDelegate SetTime;

	public static GetTimeDelegate GetTime;

	public static SetWeatherDelegate SetWeather;

	public static GetWeatherDelegate GetWeather;

	public static RequestIplDelegate RequestIpl;

	public static RemoveIplDelegate RemoveIpl;

	public static CreateTextLabelDelegate CreateTextLabel;

	public static SetTextLabelColorDelegate SetTextLabelColor;

	public static GetTextLabelColorDelegate GetTextLabelColor;

	public static SetTextLabelTextDelegate SetTextLabelText;

	public static GetTextLabelTextDelegate GetTextLabelText;

	public static SetTextLabelSeethroughDelegate SetTextLabelSeethrough;

	public static GetTextLabelSeethroughDelegate GetTextLabelSeethrough;

	public static SetTextLabelRangeDelegate SetTextLabelRange;

	public static GetTextLabelRangeDelegate GetTextLabelRange;

	public static IsPlayerConnectedDelegate IsPlayerConnected;

	public static IsPlayerReloadingDelegate IsPlayerReloading;

	public static IsPlayerOnLadderDelegate IsPlayerOnLadder;

	public static GetPlayerAimingAtDelegate GetPlayerAimingAt;

	public static DoesEntityExistForPlayerDelegate DoesEntityExistForPlayer;

	public static KickPlayerDelegate KickPlayer;

	public static KickPlayerSilentDelegate KickPlayerSilent;

	public static BanPlayerDelegate BanPlayer;

	public static IsPlayerAimingDelegate IsPlayerAiming;

	public static IsPlayerInVehicleDelegate IsPlayerInVehicle;

	public static IsPlayerInCoverDelegate IsPlayerInCover;

	public static GetPlayerHealthDelegate GetPlayerHealth;

	public static SetPlayerHealthDelegate SetPlayerHealth;

	public static GetPlayerArmourDelegate GetPlayerArmour;

	public static SetPlayerArmourDelegate SetPlayerArmour;

	public static GetPlayerHeadingDelegate GetPlayerHeading;

	public static SetPlayerHeadingDelegate SetPlayerHeading;

	public static SendChatMessageDelegate SendChatMessage;

	public static SendNotificationDelegate SendNotification;

	public static GetPlayerPingDelegate GetPlayerPing;

	public static GetPlayerVehicleIdDelegate GetPlayerVehicleId;

	public static GetPlayerVehicleSeatDelegate GetPlayerVehicleSeat;

	public static SetPlayerClothesDelegate SetPlayerClothes;

	public static SetPlayerMultipleClothesDelegate SetPlayerMultipleClothes;

	public static SetPlayerCustomizationDelegate SetPlayerCustomization;

	public static GetPlayerClothesDelegate GetPlayerClothes;

	public static SetPlayerAccessoryDelegate SetPlayerAccessory;

	public static GetPlayerAccessoryDelegate GetPlayerAccessory;

	public static ClearPlayerTasksDelegate ClearPlayerTasks;

	public static PlayPlayerAnimationDelegate PlayPlayerAnimation;

	public static PlayPlayerScenarioDelegate PlayPlayerScenario;

	public static SetPlayerHairColorDelegate SetPlayerHairColor;

	public static EnablePlayerVoiceToDelegate EnablePlayerVoiceTo;

	public static DisablePlayerVoiceToDelegate DisablePlayerVoiceTo;

	public static GetPlayerHairColorDelegate GetPlayerHairColor;

	public static GetPlayerEyeColorDelegate GetPlayerEyeColor;

	public static SetPlayerEyeColorDelegate SetPlayerEyeColor;

	public static UpdatePlayerHeadBlendDelegate UpdatePlayerHeadBlend;

	public static SetPlayerHeadBlendDelegate SetPlayerHeadBlend;

	public static GetPlayerHeadBlendDelegate GetPlayerHeadBlend;

	public static GetPlayerHeadOverlayDelegate GetPlayerHeadOverlay;

	public static GetPlayerFaceFeatureDelegate GetPlayerFaceFeature;

	public static SetPlayerFaceFeatureDelegate SetPlayerFaceFeature;

	public static GetPlayerHeadBlendPaletteColorDelegate GetPlayerHeadBlendPaletteColor;

	public static SetPlayerHeadBlendPaletteColorDelegate SetPlayerHeadBlendPaletteColor;

	public static RemovePlayerHeadBlendPaletteColorDelegate RemovePlayerHeadBlendPaletteColor;

	public static DoesPlayerHaveDecorationDelegate DoesPlayerHaveDecoration;

	public static SetPlayerDecorationDelegate SetPlayerDecoration;

	public static RemovePlayerDecorationDelegate RemovePlayerDecoration;

	public static ClearPlayerDecorationsDelegate ClearPlayerDecorations;

	public static SetPlayerDecorationsDelegate SetPlayerDecorations;

	public static SetPlayerHeadOverlayDelegate SetPlayerHeadOverlay;

	public static GivePlayerWeaponDelegate GivePlayerWeapon;

	public static SetPlayerCurrentWeaponDelegate SetPlayerCurrentWeapon;

	public static SetPlayerCurrentWeaponAmmoDelegate SetPlayerCurrentWeaponAmmo;

	public static GetPlayerWeaponAmmoDelegate GetPlayerWeaponAmmo;

	public static SetPlayerWeaponAmmoDelegate SetPlayerWeaponAmmo;

	public static RemovePlayerWeaponDelegate RemovePlayerWeapon;

	public static RemoveAllPlayerWeaponsDelegate RemoveAllPlayerWeapons;

	public static GetPlayerCurrentWeaponDelegate GetPlayerCurrentWeapon;

	public static GetPlayerCurrentWeaponAmmoDelegate GetPlayerCurrentWeaponAmmo;

	public static PutPlayerIntoVehicleDelegate PutPlayerIntoVehicle;

	public static RemovePlayerFromVehicleDelegate RemovePlayerFromVehicle;

	public static AllocEvent_TSDelegate AllocEvent_TS;

	public static PushEventNull_TSDelegate PushEventNull_TS;

	public static PushEventInt32_TSDelegate PushEventInt32_TS;

	public static PushEventInt64_TSDelegate PushEventInt64_TS;

	public static PushEventUInt32_TSDelegate PushEventUInt32_TS;

	public static PushEventUInt64_TSDelegate PushEventUInt64_TS;

	public static PushEventFloat_TSDelegate PushEventFloat_TS;

	public static PushEventVector_TSDelegate PushEventVector_TS;

	public static PushEventEntity_TSDelegate PushEventEntity_TS;

	public static PushEventBoolean_TSDelegate PushEventBoolean_TS;

	public static PushEventString_TSDelegate PushEventString_TS;

	public static PushEventObject_TSDelegate PushEventObject_TS;

	public static PushEventBinBuffer_TSDelegate PushEventBinBuffer_TS;

	public static PushEventMsgPackObject_TSDelegate PushEventMsgPackObject_TS;

	public static PushEventNullDelegate PushEventNull;

	public static PushEventInt32Delegate PushEventInt32;

	public static PushEventInt64Delegate PushEventInt64;

	public static PushEventUInt32Delegate PushEventUInt32;

	public static PushEventUInt64Delegate PushEventUInt64;

	public static PushEventFloatDelegate PushEventFloat;

	public static PushEventVectorDelegate PushEventVector;

	public static PushEventEntityDelegate PushEventEntity;

	public static PushEventBooleanDelegate PushEventBoolean;

	public static PushEventStringDelegate PushEventString;

	public static PushEventObjectDelegate PushEventObject;

	public static PushEventBinBufferDelegate PushEventBinBuffer;

	public static PushEventMsgPackObjectDelegate PushEventMsgPackObject;

	public static SetEntitySharedDataBinBufferDelegate SetEntitySharedDataBinBuffer;

	public static SetEntitySharedDataInt32Delegate SetEntitySharedDataInt32;

	public static SetEntitySharedDataInt64Delegate SetEntitySharedDataInt64;

	public static SetEntitySharedDataUInt32Delegate SetEntitySharedDataUInt32;

	public static SetEntitySharedDataUInt64Delegate SetEntitySharedDataUInt64;

	public static SetEntitySharedDataFloatDelegate SetEntitySharedDataFloat;

	public static SetEntitySharedDataVectorDelegate SetEntitySharedDataVector;

	public static SetEntitySharedDataEntityDelegate SetEntitySharedDataEntity;

	public static SetEntitySharedDataBooleanDelegate SetEntitySharedDataBoolean;

	public static SetEntitySharedDataStringDelegate SetEntitySharedDataString;

	public static SetEntitySharedDataObjectDelegate SetEntitySharedDataObject;

	public static GetEntitySharedDataDelegate GetEntitySharedData;

	public static SetEntitySharedDataDelegate SetEntitySharedData;

	public static GetPlayerOwnSharedDataDelegate GetPlayerOwnSharedData;

	public static SetPlayerOwnSharedDataDelegate SetPlayerOwnSharedData;

	public static SetEntityMultipleSharedDataDelegate SetEntityMultipleSharedData;

	public static SetPlayerOwnMultipleSharedDataDelegate SetPlayerOwnMultipleSharedData;

	public static GetVehicleControllerDelegate GetVehicleController;

	public static GetPedControllerDelegate GetPedController;

	public static SetPedControllerDelegate SetPedController;

	public static CreateDummyEntityDelegate CreateDummyEntity;

	public static GetDummyEntityTypeDelegate GetDummyEntityType;

	public static SetDummyEntityTypeDelegate SetDummyEntityType;

	public static HasEntitySharedDataDelegate HasEntitySharedData;

	public static HasPlayerOwnSharedDataDelegate HasPlayerOwnSharedData;

	public static TriggerClientEventForAll_TSDelegate TriggerClientEventForAll_TS;

	public static TriggerClientEventForPlayers_TSDelegate TriggerClientEventForPlayers_TS;

	public static TriggerClientEvent_TSDelegate TriggerClientEvent_TS;

	public static TriggerClientEventForAllDelegate TriggerClientEventForAll;

	public static TriggerClientEventInDimensionDelegate TriggerClientEventInDimension;

	public static TriggerClientEventInRangeDelegate TriggerClientEventInRange;

	public static TriggerClientEventDelegate TriggerClientEvent;

	public static TriggerClientProcedureDelegate TriggerClientProcedure;

	public static ReplyRpcDelegate ReplyRpc;

	public static RejectRpcDelegate RejectRpc;

	public static HasPendingRpcDelegate HasPendingRpc;

	public static CancelPendingRpcDelegate CancelPendingRpc;

	public static TriggerClientEventForPlayersDelegate TriggerClientEventForPlayers;

	public static InvokeNativeToAllDelegate InvokeNativeToAll;

	public static InvokeNativeToPlayersInDimensionDelegate InvokeNativeToPlayersInDimension;

	public static InvokeNativeToPlayersInRangeDelegate InvokeNativeToPlayersInRange;

	public static InvokeNativeForPlayerDelegate InvokeNativeForPlayer;

	public static InvokeNativeForPlayersDelegate InvokeNativeForPlayers;

	public static BroadcastMessageDelegate BroadcastMessage;

	public static GetPlayerNameDelegate GetPlayerName;

	public static GetPlayerIpDelegate GetPlayerIp;

	public static GetPlayerSocialClubDelegate GetPlayerSocialClub;

	public static GetPlayerSocialClubIdDelegate GetPlayerSocialClubId;

	public static SetPlayerNameDelegate SetPlayerName;

	public static EvalPlayerDelegate EvalPlayer;

	public static GetPlayerSerialDelegate GetPlayerSerial;

	public static SpawnPlayerDelegate SpawnPlayer;

	public static RemoveObjectDelegate RemoveObject;

	public static CreatePedDelegate CreatePed;

	public static CreateVehicleDelegate CreateVehicle;

	public static RepairVehicleDelegate RepairVehicle;

	public static SpawnVehicleDelegate SpawnVehicle;

	public static SetVehicleNumberPlateDelegate SetVehicleNumberPlate;

	public static GetVehicleNumberPlateDelegate GetVehicleNumberPlate;

	public static SetVehicleModDelegate SetVehicleMod;

	public static GetVehicleModDelegate GetVehicleMod;

	public static GetVehiclePassengerAtSeatDelegate GetVehiclePassengerAtSeat;

	public static SetVehicleLockedDelegate SetVehicleLocked;

	public static GetVehicleLockedDelegate GetVehicleLocked;

	public static SetVehicleCustomTiresDelegate SetVehicleCustomTires;

	public static GetVehicleCustomTiresDelegate GetVehicleCustomTires;

	public static GetVehicleSpecialLightStatusDelegate GetVehicleSpecialLightStatus;

	public static SetVehicleSpecialLightStatusDelegate SetVehicleSpecialLightStatus;

	public static GetVehicleTrailerDelegate GetVehicleTrailer;

	public static GetVehicleTraileredByDelegate GetVehicleTraileredBy;

	public static SetVehicleSirenStateDelegate SetVehicleSirenState;

	public static GetVehicleSirenStateDelegate GetVehicleSirenState;

	public static SetVehicleEngineStatusDelegate SetVehicleEngineStatus;

	public static GetVehicleEngineStatusDelegate GetVehicleEngineStatus;

	public static SetVehicleExtraDelegate SetVehicleExtra;

	public static GetVehicleExtraDelegate GetVehicleExtra;

	public static SetVehiclePaintDelegate SetVehiclePaint;

	public static GetVehiclePaintDelegate GetVehiclePaint;

	public static SetVehicleColorDelegate SetVehicleColor;

	public static GetVehicleColorDelegate GetVehicleColor;

	public static SetVehicleCustomColorDelegate SetVehicleCustomColor;

	public static GetVehicleCustomColorDelegate GetVehicleCustomColor;

	public static SetVehicleNeonStateDelegate SetVehicleNeonState;

	public static GetVehicleNeonStateDelegate GetVehicleNeonState;

	public static SetVehicleNeonColorDelegate SetVehicleNeonColor;

	public static GetVehicleNeonColorDelegate GetVehicleNeonColor;

	public static SetVehicleEngineHealthDelegate SetVehicleEngineHealth;

	public static GetVehicleEngineHealthDelegate GetVehicleEngineHealth;

	public static SetVehicleBodyHealthDelegate SetVehicleBodyHealth;

	public static GetVehicleBodyHealthDelegate GetVehicleBodyHealth;

	public static TriggerLocalEventDelegate TriggerLocalEvent;

	public static SetMarkerBobUpAndDownDelegate SetMarkerBobUpAndDown;

	public static GetMarkerBobUpAndDownDelegate GetMarkerBobUpAndDown;

	public static ExplodeVehicleDelegate ExplodeVehicle;

	public static GetPlayerGameTypeDelegate GetPlayerGameType;

	public static StartBatchDelegate StartBatch;

	public static EndBatchDelegate EndBatch;

	public unsafe static Vector3 GetEntityPosition(ushort id, byte type)
	{
		float[] array = new float[3];
		fixed (float* output = array)
		{
			GetEntityPositionInternal(id, type, output);
		}
		return new Vector3(array[0], array[1], array[2]);
	}

	public unsafe static Vector3 GetEntityRotation(ushort id, byte type)
	{
		float[] array = new float[3];
		fixed (float* output = array)
		{
			GetEntityRotationInternal(id, type, output);
		}
		return new Vector3(array[0], array[1], array[2]);
	}

	public unsafe static void _SetEntityMultipleSharedData(ushort id, byte type, int count, string[] key)
	{
		ulong[] array = new ulong[count];
		for (int i = 0; i < count; i++)
		{
			array[i] = HashCore<XXHash64Core, XXHash64StreamingCore, ulong>.Hash(0uL, MP.Legacy.WireNames.Utf8(key[i]));
		}
		fixed (ulong* key2 = array)
		{
			SetEntityMultipleSharedData(id, type, count, key2);
		}
	}

	public unsafe static void _SetPlayerOwnMultipleSharedData(ushort id, int count, string[] key)
	{
		ulong[] array = new ulong[count];
		for (int i = 0; i < count; i++)
		{
			array[i] = HashCore<XXHash64Core, XXHash64StreamingCore, ulong>.Hash(0uL, MP.Legacy.WireNames.Utf8(key[i]));
		}
		fixed (ulong* key2 = array)
		{
			SetPlayerOwnMultipleSharedData(id, count, key2);
		}
	}

	public unsafe static ushort _CreateDummyEntity(int dummyType, int count, string[] key, uint dimension)
	{
		ulong[] array = new ulong[count];
		for (int i = 0; i < count; i++)
		{
			_ = key[i].Length;
			array[i] = HashCore<XXHash64Core, XXHash64StreamingCore, ulong>.Hash(0uL, MP.Legacy.WireNames.Utf8(key[i]));
		}
		fixed (ulong* key2 = array)
		{
			return CreateDummyEntity(dummyType, count, key2, dimension);
		}
	}
}
