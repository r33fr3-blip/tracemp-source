using System;
using GTANetworkAPI;
using NeptuneEvo.Accounts;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Utils;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Core;

internal class BasicSync : Script
{
	internal class AttachedObject
	{
		public uint Model { get; set; }

		public int Bone { get; set; }

		public Vector3 PosOffset { get; set; }

		public Vector3 RotOffset { get; set; }

		public AttachedObject(uint model, int bone, Vector3 pos, Vector3 rot)
		{
			Model = model;
			Bone = bone;
			PosOffset = pos;
			RotOffset = rot;
		}
	}

	private static readonly nLog Log = new nLog("Core.BasicSync");

	[CustomEvent("invisible")]
	public static void SetInvisible(ExtPlayer player, bool toggle)
	{
		if (!InboundArgs.invisibleArgs.TryParse(new object[1] { toggle }, out var dto, out var _))
		{
			return;
		}
		toggle = dto.A0;
		try
		{
			if (player.GetAccountData() == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || !EventPrivilegedAccess.CanUseInvisible(player))
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (((characterData.AdminLVL == 0) & toggle) && ((sessionData != null && sessionData.WarData?.IsWarZone == true) || (sessionData != null && (ServerTime.NowMsk - sessionData.LastCombatAt).TotalSeconds < 30.0)))
			{
				return;
			}
			AdminData adminData = sessionData?.AdminData;
			if (adminData != null)
			{
				if (toggle)
				{
					if (adminData.SpMode || (adminData.VanishMode && !adminData.VanishFreeFly))
					{
						return;
					}
				}
				else if (adminData.SpMode || adminData.VanishMode || (adminData.IsolationActive && !AdminWorldIsolation.IsFlyKind(adminData.IsolationKind)))
				{
					return;
				}
			}
			if (toggle)
			{
				AdminWorldIsolation.EnterWorldFly(player);
				return;
			}
			AdminWorldIsolation.Exit(player, new AdminWorldIsolation.ExitOptions
			{
				RestoreInvisible = false,
				TriggerClientFly = true,
				SkipRelocate = true
			});
		}
		catch (Exception ex)
		{
			Log.Write("SetInvisible Exception: " + ex.ToString());
		}
	}

	[CustomEvent("admin.worldFly.exit")]
	public static void ExitWorldFly(ExtPlayer player, float x, float y, float z, float heading)
	{
		if (!InboundArgs.admin_worldFly_exitArgs.TryParse(new object[4] { x, y, z, heading }, out var dto, out var _))
		{
			return;
		}
		x = dto.A0;
		y = dto.A1;
		z = dto.A2;
		heading = dto.A3;
		try
		{
			if (player.IsCharacterData() && EventPrivilegedAccess.CanUseInvisible(player))
			{
				AdminData adminData = player.GetSessionData()?.AdminData;
				if (adminData != null && adminData.IsolationActive && adminData.IsolationKind == AdminIsolationKind.WorldFly && !adminData.SpMode && !adminData.VanishMode && float.IsFinite(x) && float.IsFinite(y) && float.IsFinite(z) && float.IsFinite(heading) && !(Math.Abs(x) > 16000f) && !(Math.Abs(y) > 16000f) && !(z < -2000f) && !(z > 3000f))
				{
					adminData.WorldFlyPos = new Vector3(x, y, z);
					adminData.WorldFlyHeading = (heading % 360f + 360f) % 360f;
					adminData.WorldFlyPosValid = true;
					adminData.WorldFlyServerSnapUntil = DateTime.MinValue;
					AdminWorldIsolation.Exit(player, new AdminWorldIsolation.ExitOptions
					{
						RestoreInvisible = false,
						TriggerClientFly = true,
						SkipRelocate = true
					});
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"ExitWorldFly Exception: {arg}");
		}
	}

	[CustomEvent("invisible.pos")]
	public static void SyncInvisiblePos(ExtPlayer player, float x, float y, float z, float heading)
	{
		if (!InboundArgs.invisible_posArgs.TryParse(new object[4] { x, y, z, heading }, out var dto, out var _))
		{
			return;
		}
		x = dto.A0;
		y = dto.A1;
		z = dto.A2;
		heading = dto.A3;
		try
		{
			if (player.GetCharacterData() != null && EventPrivilegedAccess.CanUseInvisible(player))
			{
				AdminWorldIsolation.SyncWorldFlyPosition(player, x, y, z, heading);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"SyncInvisiblePos Exception: {arg}");
		}
	}

	[CustomEvent("admin.tpWaypoint")]
	public static void TpWaypoint(ExtPlayer player, float x, float y, float z, int requestId)
	{
		if (!InboundArgs.admin_tpWaypointArgs.TryParse(new object[4] { x, y, z, requestId }, out var dto, out var _))
		{
			return;
		}
		x = dto.A0;
		y = dto.A1;
		z = dto.A2;
		requestId = dto.A3;
		bool value = false;
		try
		{
			if (CommandsAccess.CanUseCmd(player, "tpc") && !AdminVanish.BlockIfVanish(player, "телепорт по метке") && !float.IsNaN(x) && !float.IsNaN(y) && !float.IsNaN(z) && !float.IsInfinity(x) && !float.IsInfinity(y) && !float.IsInfinity(z))
			{
				CharacterData characterData = player.GetCharacterData();
				if (characterData != null)
				{
					bool flag = player.IsInVehicle && player.VehicleSeat == 0 && player.Vehicle != null;
					Admin.AdminLog(characterData.AdminLVL, flag ? $"{player.Name} ({player.Value}) телепортировался по метке с авто {x} {y} {z}" : $"{player.Name} ({player.Value}) телепортировался по метке {x} {y} {z}");
					value = AdminWorldIsolation.RelocateKeepingWorldFly(player, new Vector3(x, y, z), UpdateData.GetPlayerDimension(player));
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"TpWaypoint Exception: {arg}");
		}
		finally
		{
			if (player != null && player.Exists)
			{
				ClientEvents.admin_tpWaypoint_result(player, requestId, value);
			}
		}
	}

	public static void ClearInvisibleIfNotAdmin(ExtPlayer player)
	{
		try
		{
			if (player == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null && characterData.AdminLVL <= 0 && (GetInvisible(player) || player.Transparency != 255 || AdminWorldIsolation.IsActive(player)))
			{
				SetInvisible(player, toggle: false);
				if (AdminWorldIsolation.IsActive(player))
				{
					AdminWorldIsolation.Exit(player, new AdminWorldIsolation.ExitOptions
					{
						RestoreInvisible = false
					});
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"ClearInvisibleIfNotAdmin Exception: {arg}");
		}
	}

	public static void AttachObjectToPlayer(Player player, uint model, int bone, Vector3 posOffset, Vector3 rotOffset)
	{
		AttachedObject value = new AttachedObject(model, bone, posOffset, rotOffset);
		player.SetSharedData("attachedObject", JsonConvert.SerializeObject(value));
		ClientEvents.attachObjectInRange(player.Position, 250f, player);
	}

	public static void DetachObject(Player player)
	{
		if (!(player == null) && player.Exists && player.HasSharedData("attachedObject"))
		{
			player.ResetSharedData("attachedObject");
			ClientEvents.detachObjectInRange(player.Position, 250f, player);
		}
	}

	public static bool GetInvisible(ExtPlayer player)
	{
		try
		{
			return player.GetCharacterData()?.ConfigData.AdminOption.Invisible ?? false;
		}
		catch (Exception ex)
		{
			Log.Write("GetInvisible Exception: " + ex.ToString());
			return false;
		}
	}
}
