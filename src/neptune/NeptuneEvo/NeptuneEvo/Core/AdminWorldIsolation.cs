using System;
using GTANetworkAPI;
using NeptuneEvo.Anticheat;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Events;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Utils;
using NeptuneEvo.Voice;
using Redage.SDK;

namespace NeptuneEvo.Core;

internal class AdminWorldIsolation
{
	public class ExitOptions
	{
		public bool? RestoreInvisible { get; set; }

		public bool TriggerClientFly { get; set; } = true;

		public bool SkipRelocate { get; set; }

		public Vector3? RelocatePos { get; set; }

		public uint? RelocateDim { get; set; }

		public float? RelocateHeading { get; set; }

		public bool ClearCctvDamageDisable { get; set; }

		public bool HasRelocatePos { get; set; }
	}

	private static readonly nLog Log = new nLog("Core.AdminWorldIsolation");

	private const float WorldFlyCatchUpMeters = 80f;

	private static readonly TimeSpan WorldFlyServerSnapGrace = TimeSpan.FromSeconds(5.0);

	public static bool IsActive(ExtPlayer player)
	{
		return (player?.GetSessionData()?.AdminData)?.IsolationActive ?? false;
	}

	public static bool IsFlyKind(AdminIsolationKind kind)
	{
		if (kind != AdminIsolationKind.FreeFly)
		{
			return kind == AdminIsolationKind.WorldFly;
		}
		return true;
	}

	public static AdminIsolationKind GetKind(ExtPlayer player)
	{
		return (player?.GetSessionData()?.AdminData)?.IsolationKind ?? AdminIsolationKind.None;
	}

	private static AdminData? GetAdminData(ExtPlayer player)
	{
		return player?.GetSessionData()?.AdminData;
	}

	private static void SaveRestoreIfNeeded(ExtPlayer player, AdminData adminData)
	{
		if (!adminData.IsolationActive)
		{
			adminData.IsolationRestorePos = player.Position;
			adminData.IsolationRestoreDim = UpdateData.GetPlayerDimension(player);
			adminData.IsolationRestoreInvise = BasicSync.GetInvisible(player);
		}
	}

	public static void ApplyHiddenVisuals(ExtPlayer player)
	{
		player.Transparency = 0;
		player.SetSharedData("INVISIBLE", true);
		if (!AnticheatTac.IsDevServer)
		{
			TeleportDetectMonitor.ExtendUiTeleportWatchSilence(player);
		}
	}

	public static void ApplyRestoredVisuals(ExtPlayer player, bool invisible)
	{
		player.Transparency = ((!invisible) ? 255 : 0);
		if (invisible)
		{
			player.SetSharedData("INVISIBLE", true);
		}
		else
		{
			player.ResetSharedData("INVISIBLE");
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData != null)
		{
			characterData.ConfigData.AdminOption.Invisible = invisible;
		}
	}

	private static void ApplyFlyVisuals(ExtPlayer player, bool triggerClientFly)
	{
		ApplyHiddenVisuals(player);
		CharacterData characterData = player.GetCharacterData();
		if (characterData != null)
		{
			characterData.ConfigData.AdminOption.Invisible = true;
		}
		if (triggerClientFly)
		{
			ClientEvents.SetINVISIBLE(player, true);
		}
	}

	public static void EnterWorldFly(ExtPlayer player, bool triggerClientFly = true)
	{
		try
		{
			if (player == null || !player.Exists)
			{
				return;
			}
			AdminData adminData = GetAdminData(player);
			if (adminData == null)
			{
				return;
			}
			SaveRestoreIfNeeded(player, adminData);
			adminData.IsolationActive = true;
			adminData.IsolationKind = AdminIsolationKind.WorldFly;
			adminData.WorldFlyPosValid = false;
			adminData.WorldFlyPos = player.Position;
			adminData.WorldFlyHeading = player.Heading;
			adminData.WorldFlyServerSnapUntil = DateTime.MinValue;
			if (AnticheatTac.IsDevServer)
			{
				SessionData sessionData = player.GetSessionData();
				if (sessionData != null)
				{
					sessionData.TeleportWatchHasSample = false;
					sessionData.TeleportWatchGraceTicks = 4;
				}
			}
			else
			{
				TeleportDetectMonitor.ResetAfterServerTeleport(player);
				TeleportDetectMonitor.ExtendUiTeleportWatchSilence(player, 60.0);
			}
			ApplyFlyVisuals(player, triggerClientFly);
		}
		catch (Exception arg)
		{
			Log.Write($"EnterWorldFly Exception: {arg}");
		}
	}

	public static void EnsureWorldFly(ExtPlayer player, bool triggerClientFly = true)
	{
		try
		{
			AdminData adminData = GetAdminData(player);
			if (adminData != null)
			{
				if (!adminData.IsolationActive)
				{
					EnterWorldFly(player, triggerClientFly);
					return;
				}
				adminData.IsolationKind = AdminIsolationKind.WorldFly;
				ApplyFlyVisuals(player, triggerClientFly);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"EnsureWorldFly Exception: {arg}");
		}
	}

	public static void EnterFreeFly(ExtPlayer player, bool triggerClientFly = true)
	{
		try
		{
			if (player == null || !player.Exists)
			{
				return;
			}
			AdminData adminData = GetAdminData(player);
			if (adminData == null)
			{
				return;
			}
			SaveRestoreIfNeeded(player, adminData);
			adminData.IsolationActive = true;
			adminData.IsolationKind = AdminIsolationKind.FreeFly;
			if (AnticheatTac.IsDevServer)
			{
				SessionData sessionData = player.GetSessionData();
				if (sessionData != null)
				{
					sessionData.TeleportWatchHasSample = false;
					sessionData.TeleportWatchGraceTicks = 4;
				}
			}
			else
			{
				TeleportDetectMonitor.ResetAfterServerTeleport(player);
				TeleportDetectMonitor.ExtendUiTeleportWatchSilence(player, 60.0);
			}
			uint num = Dimensions.RequestPrivateDimension(player.Value);
			if (UpdateData.GetPlayerDimension(player) != num)
			{
				TeleportDetectMonitor.ChangeDimensionArmed(player, num);
			}
			ApplyFlyVisuals(player, triggerClientFly);
		}
		catch (Exception arg)
		{
			Log.Write($"EnterFreeFly Exception: {arg}");
		}
	}

	public static void EnsureFreeFly(ExtPlayer player, bool triggerClientFly = true)
	{
		try
		{
			AdminData adminData = GetAdminData(player);
			if (adminData == null)
			{
				return;
			}
			if (!adminData.IsolationActive)
			{
				EnterFreeFly(player, triggerClientFly);
				return;
			}
			adminData.IsolationKind = AdminIsolationKind.FreeFly;
			uint num = Dimensions.RequestPrivateDimension(player.Value);
			if (UpdateData.GetPlayerDimension(player) != num)
			{
				TeleportDetectMonitor.ChangeDimensionArmed(player, num);
			}
			ApplyFlyVisuals(player, triggerClientFly);
		}
		catch (Exception arg)
		{
			Log.Write($"EnsureFreeFly Exception: {arg}");
		}
	}

	public static void EnterAttach(ExtPlayer player, Vector3 position, uint dimension)
	{
		try
		{
			if (!(player == null) && player.Exists)
			{
				AdminData adminData = GetAdminData(player);
				if (adminData != null)
				{
					SaveRestoreIfNeeded(player, adminData);
					adminData.IsolationActive = true;
					adminData.IsolationKind = AdminIsolationKind.Attach;
					TeleportDetectMonitor.RelocatePlayerWithDimensionAndVoiceReset(player, position, dimension, instancedFullVoiceAndRadioReset: true);
					ApplyHiddenVisuals(player);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"EnterAttach Exception: {arg}");
		}
	}

	public static void EnterCctvGhost(ExtPlayer player, Vector3 standPosition)
	{
		try
		{
			if (!(player == null) && player.Exists && player.IsCharacterData())
			{
				AdminData adminData = GetAdminData(player);
				if (adminData != null)
				{
					SaveRestoreIfNeeded(player, adminData);
					adminData.IsolationActive = true;
					adminData.IsolationKind = AdminIsolationKind.CctvGhost;
					uint newDimension = Dimensions.RequestPrivateDimension(player.Value);
					TeleportDetectMonitor.RelocatePlayerWithDimensionAndVoiceReset(player, standPosition, newDimension, instancedFullVoiceAndRadioReset: true);
					ApplyHiddenVisuals(player);
					Trigger.DamageDisable(player, trigger: true);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"EnterCctvGhost Exception: {arg}");
		}
	}

	public static bool RelocateKeepingWorldFly(ExtPlayer player, Vector3 position, uint dimension, float? heading = null)
	{
		try
		{
			if (player == null || !player.Exists || !player.IsCharacterData())
			{
				return false;
			}
			AdminData adminData = GetAdminData(player);
			bool flag = adminData != null && adminData.IsolationActive && adminData.IsolationKind == AdminIsolationKind.WorldFly;
			float num = heading ?? ((adminData != null && adminData.WorldFlyPosValid) ? adminData.WorldFlyHeading : player.Heading);
			if (flag && adminData != null)
			{
				adminData.WorldFlyPos = position;
				adminData.WorldFlyHeading = num;
				adminData.WorldFlyPosValid = true;
				adminData.WorldFlyServerSnapUntil = ServerTime.NowMsk.Add(WorldFlyServerSnapGrace);
			}
			if (!flag && player.IsInVehicle && player.VehicleSeat == 0 && player.Vehicle != null)
			{
				ExtVehicle extVehicle = ExtVehicle.FromVehicle(player.Vehicle);
				if (extVehicle != null && extVehicle.Exists)
				{
					TeleportDetectMonitor.ChangeDimensionArmed(player, dimension);
					VehicleSlapperDetectMonitor.MoveVehicleArmed(extVehicle, position, new Vector3(0f, 0f, extVehicle.Rotation.Z), dimension);
					VoiceSession.ResyncAfterTeleport(player);
					if (heading.HasValue)
					{
						player.Heading = heading.Value;
					}
					return true;
				}
			}
			TeleportDetectMonitor.RelocatePlayerWithDimensionAndVoiceReset(player, position, dimension, instancedFullVoiceAndRadioReset: false);
			if (heading.HasValue)
			{
				player.Heading = heading.Value;
			}
			if (flag)
			{
				ClientEvents.admin_worldFly_snap(player, position.X, position.Y, position.Z, num);
			}
			return true;
		}
		catch (Exception arg)
		{
			Log.Write($"RelocateKeepingWorldFly Exception: {arg}");
			return false;
		}
	}

	public static void SyncWorldFlyPosition(ExtPlayer player, float x, float y, float z, float heading)
	{
		try
		{
			if (player == null || !player.Exists)
			{
				return;
			}
			AdminData adminData = GetAdminData(player);
			if (adminData == null || !adminData.IsolationActive || adminData.IsolationKind != AdminIsolationKind.WorldFly || float.IsNaN(x) || float.IsNaN(y) || float.IsNaN(z) || float.IsNaN(heading) || float.IsInfinity(x) || float.IsInfinity(y) || float.IsInfinity(z) || float.IsInfinity(heading))
			{
				return;
			}
			Vector3 vector = new Vector3(x, y, z);
			if (ServerTime.NowMsk < adminData.WorldFlyServerSnapUntil && adminData.WorldFlyPosValid)
			{
				float num = vector.X - adminData.WorldFlyPos.X;
				float num2 = vector.Y - adminData.WorldFlyPos.Y;
				float num3 = vector.Z - adminData.WorldFlyPos.Z;
				if (num * num + num2 * num2 + num3 * num3 >= 6400f)
				{
					return;
				}
				adminData.WorldFlyServerSnapUntil = DateTime.MinValue;
			}
			adminData.WorldFlyPos = vector;
			adminData.WorldFlyHeading = heading;
			adminData.WorldFlyPosValid = true;
			if (!AnticheatTac.IsDevServer)
			{
				TeleportDetectMonitor.ExtendUiTeleportWatchSilence(player);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"SyncWorldFlyPosition Exception: {arg}");
		}
	}

	private static void ApplyStoredWorldFlyPos(ExtPlayer player, AdminData adminData)
	{
		if (!(player == null) && player.Exists && adminData != null && adminData.WorldFlyPosValid)
		{
			TeleportDetectMonitor.QuietSetEntityPosition(player, adminData.WorldFlyPos);
			player.Heading = adminData.WorldFlyHeading;
			if (!AnticheatTac.IsDevServer)
			{
				TeleportDetectMonitor.ExtendUiTeleportWatchSilence(player);
			}
		}
	}

	public static void Exit(ExtPlayer player, ExitOptions? options = null)
	{
		try
		{
			if (player == null || !player.Exists)
			{
				return;
			}
			AdminData adminData = GetAdminData(player);
			if (adminData == null || !adminData.IsolationActive)
			{
				return;
			}
			if (options == null)
			{
				options = new ExitOptions();
			}
			bool flag = adminData.IsolationKind == AdminIsolationKind.CctvGhost;
			bool flag2 = adminData.IsolationKind == AdminIsolationKind.WorldFly;
			bool flag3 = options.RestoreInvisible ?? adminData.IsolationRestoreInvise;
			Vector3 position = ((options.HasRelocatePos && options.RelocatePos != null) ? options.RelocatePos : adminData.IsolationRestorePos);
			uint newDimension = options.RelocateDim ?? adminData.IsolationRestoreDim;
			adminData.IsolationActive = false;
			adminData.IsolationKind = AdminIsolationKind.None;
			if (!options.SkipRelocate && (!flag2 || options.HasRelocatePos))
			{
				TeleportDetectMonitor.RelocatePlayerWithDimensionAndVoiceReset(player, position, newDimension, instancedFullVoiceAndRadioReset: true);
				if (options.RelocateHeading.HasValue)
				{
					player.Heading = options.RelocateHeading.Value;
				}
			}
			else if (flag2)
			{
				ApplyStoredWorldFlyPos(player, adminData);
			}
			adminData.WorldFlyPosValid = false;
			adminData.WorldFlyServerSnapUntil = DateTime.MinValue;
			if (flag3)
			{
				EnterWorldFly(player, options.TriggerClientFly);
			}
			else
			{
				ApplyRestoredVisuals(player, invisible: false);
				if (options.TriggerClientFly)
				{
					ClientEvents.SetINVISIBLE(player, false);
				}
				PlayersOnlineSync.ClearViewData(player);
			}
			if (!flag && !options.ClearCctvDamageDisable)
			{
				return;
			}
			Trigger.DamageDisable(player, trigger: false);
			try
			{
				Airsoft.RefreshCombatLevelProtection(player);
			}
			catch
			{
			}
		}
		catch (Exception arg)
		{
			Log.Write($"Exit Exception: {arg}");
		}
	}

	public static void ForceExitGameplayGhost(ExtPlayer player)
	{
		try
		{
			if (player == null || !player.Exists)
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null)
			{
				AdminData adminData = sessionData.AdminData;
				if (adminData.VanishMode)
				{
					adminData.VanishRestoreInvise = false;
					AdminVanish.Exit(player, forceClearIsolation: true);
				}
				if (adminData.SpMode)
				{
					AdminSP.UnSpectate(player, immediate: true);
				}
				if (adminData.IsolationActive)
				{
					Exit(player, new ExitOptions
					{
						RestoreInvisible = false
					});
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"ForceExitGameplayGhost Exception: {arg}");
		}
	}
}
