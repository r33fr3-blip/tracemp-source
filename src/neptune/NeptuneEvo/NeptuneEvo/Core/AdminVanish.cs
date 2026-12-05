using System;
using GTANetworkAPI;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Utils;
using NeptuneEvo.Voice;
using Redage.SDK;

namespace NeptuneEvo.Core;

internal class AdminVanish : Script
{
	private static readonly nLog Log = new nLog("Core.AdminVanish");

	private const double FollowTickIntervalMs = 250.0;

	private const double PosSyncIntervalMs = 250.0;

	private static void SaveRestoreState(ExtPlayer admin, AdminData adminData)
	{
		if (!adminData.VanishMode)
		{
			adminData.VanishRestorePos = admin.Position;
			adminData.VanishRestoreDim = UpdateData.GetPlayerDimension(admin);
			adminData.VanishRestoreInvise = BasicSync.GetInvisible(admin);
			adminData.VanishRestoreOutgoingSync = admin.OutgoingSyncDisabled;
		}
	}

	private static void ArmVoiceReset(ExtPlayer admin)
	{
		ClientEvents.clientSyncHandle(admin, true);
	}

	public static bool BlockIfVanish(ExtPlayer player, string actionLabel)
	{
		if (player == null)
		{
			return false;
		}
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			return false;
		}
		if (!sessionData.AdminData.VanishMode)
		{
			return false;
		}
		Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недоступно в vanish: " + actionLabel + ". /unvanish — выход.", 3000);
		return true;
	}

	public static void ForceExitIfVanish(ExtPlayer player)
	{
		AdminWorldIsolation.ForceExitGameplayGhost(player);
	}

	private static void SendVanishHelpHint(ExtPlayer admin)
	{
		Trigger.SendChatMessage(admin, "~y~Vanish:~w~ /sp — обычная слежка | /vanish id — скрытая | /unvanish — выход | /inv = /vanish | в vanish недоступны /tpc и авто.");
	}

	private static bool CanFollowTarget(ExtPlayer admin, ExtPlayer target, int targetId)
	{
		CharacterData characterData = admin.GetCharacterData();
		if (characterData == null)
		{
			return false;
		}
		SessionData sessionData = target.GetSessionData();
		if (sessionData == null)
		{
			return false;
		}
		CharacterData characterData2 = target.GetCharacterData();
		if (characterData2 == null)
		{
			return false;
		}
		if (sessionData.AdminData.SpMode)
		{
			return false;
		}
		if (characterData2.AdminLVL >= 6 && characterData2.ConfigData.AdminOption.HideMe && characterData.AdminLVL < characterData2.AdminLVL)
		{
			Trigger.SendChatMessage(admin, "Игрок под ID " + targetId + " отсутствует.");
			Notify.Send(target, NotifyType.Alert, NotifyPosition.BottomCenter, $"{admin.Name} ({admin.Value}) попытался следить за Вами (/vanish)", 3000);
			return false;
		}
		return true;
	}

	public static void EnterFree(ExtPlayer admin)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(admin, "vanish"))
			{
				return;
			}
			SessionData sessionData = admin.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			CharacterData characterData = admin.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			AdminData adminData = sessionData.AdminData;
			if (adminData.SpMode)
			{
				AdminSP.AbortSpectate(admin);
			}
			if (adminData.VanishMode && adminData.VanishFreeFly)
			{
				Notify.Send(admin, NotifyType.Info, NotifyPosition.BottomCenter, "Вы уже в vanish. Используйте /unvanish.", 3000);
				return;
			}
			bool num = adminData.VanishMode && !adminData.VanishFreeFly;
			bool flag = !adminData.VanishMode;
			if (!adminData.VanishMode)
			{
				SaveRestoreState(admin, adminData);
				ArmVoiceReset(admin);
				admin.OutgoingSyncDisabled = true;
				adminData.VanishMode = true;
			}
			adminData.VanishFreeFly = true;
			adminData.VanishTarget = -1;
			adminData.VanishLastPosSync = DateTime.MinValue;
			AdminWorldIsolation.EnterWorldFly(admin, triggerClientFly: false);
			if (num)
			{
				VoiceSession.HardResyncProximity(admin);
			}
			ClientEvents.vanishMode(admin, null, true, "free");
			Admin.AdminLog(characterData.AdminLVL, $"{admin.Name} ({admin.Value}) вошёл в vanish (free)");
			Notify.Send(admin, NotifyType.Success, NotifyPosition.BottomCenter, "Vanish: свободный полёт. /unvanish — выход.", 3000);
			if (flag)
			{
				SendVanishHelpHint(admin);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"EnterFree Exception: {arg}");
		}
	}

	public static void EnterFollow(ExtPlayer admin, int targetId)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(admin, "vanish"))
			{
				return;
			}
			ExtPlayer playerByID = Main.GetPlayerByID(targetId);
			if (!playerByID.IsCharacterData())
			{
				Trigger.SendChatMessage(admin, "Игрок под ID " + targetId + " отсутствует.");
			}
			else
			{
				if (playerByID == admin)
				{
					return;
				}
				SessionData sessionData = admin.GetSessionData();
				if (sessionData == null)
				{
					return;
				}
				CharacterData characterData = admin.GetCharacterData();
				if (characterData == null)
				{
					return;
				}
				AdminData adminData = sessionData.AdminData;
				if (adminData.SpMode)
				{
					AdminSP.AbortSpectate(admin);
				}
				if (CanFollowTarget(admin, playerByID, targetId))
				{
					bool flag = !adminData.VanishMode;
					if (!adminData.VanishMode)
					{
						SaveRestoreState(admin, adminData);
						ArmVoiceReset(admin);
						admin.OutgoingSyncDisabled = true;
						adminData.VanishMode = true;
					}
					adminData.VanishFreeFly = false;
					adminData.VanishTarget = playerByID.Value;
					adminData.VanishLastFollowTick = DateTime.MinValue;
					AdminWorldIsolation.EnterAttach(admin, new Vector3(playerByID.Position.X, playerByID.Position.Y, playerByID.Position.Z - 8f), UpdateData.GetPlayerDimension(playerByID));
					ClientEvents.vanishMode(admin, playerByID, true, $"follow:{playerByID.Value}");
					Admin.AdminLog(characterData.AdminLVL, $"{admin.Name} ({admin.Value}) вошёл в vanish (follow) {playerByID.Name} ({playerByID.Value})");
					Notify.Send(admin, NotifyType.Success, NotifyPosition.BottomCenter, $"Vanish: слежка за {playerByID.Name} [ID: {playerByID.Value}]. /unvanish — выход.", 3000);
					if (flag)
					{
						SendVanishHelpHint(admin);
					}
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"EnterFollow Exception: {arg}");
		}
	}

	public static void Exit(ExtPlayer admin, bool forceClearIsolation = false)
	{
		try
		{
			SessionData sessionData = admin.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			AdminData adminData = sessionData.AdminData;
			if (adminData.VanishMode)
			{
				CharacterData characterData = admin.GetCharacterData();
				ClientEvents.vanishMode(admin, null, false, "");
				admin.OutgoingSyncDisabled = adminData.VanishRestoreOutgoingSync;
				if (!admin.OutgoingSyncDisabled)
				{
					ClientEvents.clientSyncHandle(admin, false);
				}
				bool num = !forceClearIsolation && adminData.VanishRestoreInvise;
				Vector3 vanishRestorePos = adminData.VanishRestorePos;
				uint vanishRestoreDim = adminData.VanishRestoreDim;
				adminData.VanishMode = false;
				adminData.VanishFreeFly = false;
				adminData.VanishTarget = -1;
				if (num)
				{
					TeleportDetectMonitor.RelocatePlayerWithDimensionAndVoiceReset(admin, vanishRestorePos, vanishRestoreDim, instancedFullVoiceAndRadioReset: true);
					AdminWorldIsolation.EnsureWorldFly(admin);
				}
				else if (AdminWorldIsolation.IsActive(admin))
				{
					AdminWorldIsolation.Exit(admin, new AdminWorldIsolation.ExitOptions
					{
						RestoreInvisible = false,
						RelocatePos = vanishRestorePos,
						HasRelocatePos = true,
						RelocateDim = vanishRestoreDim,
						TriggerClientFly = true
					});
				}
				else
				{
					TeleportDetectMonitor.RelocatePlayerWithDimensionAndVoiceReset(admin, vanishRestorePos, vanishRestoreDim, instancedFullVoiceAndRadioReset: true);
					AdminWorldIsolation.ApplyRestoredVisuals(admin, invisible: false);
					ClientEvents.SetINVISIBLE(admin, false);
					PlayersOnlineSync.ClearViewData(admin);
				}
				if (characterData != null)
				{
					Admin.AdminLog(characterData.AdminLVL, $"{admin.Name} ({admin.Value}) вышел из vanish");
					Trigger.SendChatMessage(admin, "Вы вышли из vanish.");
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"Exit Exception: {arg}");
		}
	}

	public static void FollowTick(ExtPlayer admin)
	{
		try
		{
			SessionData sessionData = admin.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			AdminData adminData = sessionData.AdminData;
			if (!adminData.VanishMode || adminData.VanishFreeFly || adminData.VanishTarget == -1)
			{
				return;
			}
			DateTime nowMsk = ServerTime.NowMsk;
			if (adminData.VanishLastFollowTick != DateTime.MinValue && (nowMsk - adminData.VanishLastFollowTick).TotalMilliseconds < 250.0)
			{
				return;
			}
			adminData.VanishLastFollowTick = nowMsk;
			ExtPlayer playerByID = Main.GetPlayerByID(adminData.VanishTarget);
			if (!playerByID.IsCharacterData())
			{
				Notify.Send(admin, NotifyType.Alert, NotifyPosition.BottomCenter, "Цель вышла — vanish отключён.", 3000);
				Exit(admin);
				return;
			}
			uint playerDimension = UpdateData.GetPlayerDimension(playerByID);
			if (UpdateData.GetPlayerDimension(admin) != playerDimension)
			{
				TeleportDetectMonitor.ChangeDimensionArmed(admin, playerDimension);
			}
			TeleportDetectMonitor.QuietSetEntityPosition(admin, new Vector3(playerByID.Position.X, playerByID.Position.Y, playerByID.Position.Z - 8f));
		}
		catch (Exception arg)
		{
			Log.Write($"FollowTick Exception: {arg}");
		}
	}

	[CustomEvent("VanishPos")]
	public static void SyncFreeFlyPosition(ExtPlayer player, float x, float y, float z)
	{
		if (!InboundArgs.VanishPosArgs.TryParse(new object[3] { x, y, z }, out var dto, out var _))
		{
			return;
		}
		x = dto.A0;
		y = dto.A1;
		z = dto.A2;
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "vanish"))
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			AdminData adminData = sessionData.AdminData;
			if (adminData.VanishMode && adminData.VanishFreeFly)
			{
				DateTime nowMsk = ServerTime.NowMsk;
				if (!(adminData.VanishLastPosSync != DateTime.MinValue) || !((nowMsk - adminData.VanishLastPosSync).TotalMilliseconds < 250.0))
				{
					adminData.VanishLastPosSync = nowMsk;
					AdminWorldIsolation.SyncWorldFlyPosition(player, x, y, z, player.Heading);
					TeleportDetectMonitor.ExtendUiTeleportWatchSilence(player);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"SyncFreeFlyPosition Exception: {arg}");
		}
	}

	[CustomEvent("UnVanish")]
	public static void RemoteUnVanish(ExtPlayer player)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "unvanish"))
			{
				Exit(player);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"RemoteUnVanish Exception: {arg}");
		}
	}

	[CustomEvent("VanishSelect")]
	public static void VanishPrevNext(ExtPlayer player, bool state)
	{
		if (!InboundArgs.VanishSelectArgs.TryParse(new object[1] { state }, out var dto, out var _))
		{
			return;
		}
		state = dto.A0;
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "vanish"))
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			AdminData adminData = sessionData.AdminData;
			if (!adminData.VanishMode || adminData.VanishFreeFly || adminData.VanishTarget == -1)
			{
				return;
			}
			int vanishTarget = adminData.VanishTarget;
			int num;
			if (!state)
			{
				num = vanishTarget - 1;
				if (num == player.Value)
				{
					num--;
				}
			}
			else
			{
				num = vanishTarget + 1;
				if (num == player.Value)
				{
					num++;
				}
			}
			if (num < 0)
			{
				Trigger.SendChatMessage(player, "Игрок под ID " + num + " отсутствует.");
			}
			else if (!Main.GetPlayerByID(num).IsCharacterData())
			{
				Trigger.SendChatMessage(player, "Игрок под ID " + num + " отсутствует.");
			}
			else
			{
				EnterFollow(player, num);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"VanishPrevNext Exception: {arg}");
		}
	}

	public static void EndVanishForObserversOf(ExtPlayer disconnectedTarget)
	{
		try
		{
			if (disconnectedTarget == null || !disconnectedTarget.Exists)
			{
				return;
			}
			int value = disconnectedTarget.Value;
			foreach (ExtPlayer player in NeptuneEvo.Character.Repository.GetPlayers())
			{
				if (player == null || !player.Exists || player == disconnectedTarget || !player.IsCharacterData())
				{
					continue;
				}
				SessionData sessionData = player.GetSessionData();
				if (sessionData != null)
				{
					AdminData adminData = sessionData.AdminData;
					if (adminData.VanishMode && !adminData.VanishFreeFly && adminData.VanishTarget == value)
					{
						Exit(player);
					}
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"EndVanishForObserversOf Exception: {arg}");
		}
	}
}
