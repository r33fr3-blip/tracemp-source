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
using Redage.SDK;

namespace NeptuneEvo.Core;

internal class AdminSP : Script
{
	private static readonly nLog Log = new nLog("Core.AdminSP");

	private const float SpectateParkDistance = 100f;

	private const float SpectateRepparkDistance = 160f;

	private const double FollowTickIntervalMs = 250.0;

	private static readonly object ParkRngLock = new object();

	private static readonly Random ParkRng = new Random();

	public static Vector3 RandomParkOffset(Vector3 targetPos)
	{
		double num;
		lock (ParkRngLock)
		{
			num = ParkRng.NextDouble() * Math.PI * 2.0;
		}
		return new Vector3(targetPos.X + (float)(Math.Cos(num) * 100.0), targetPos.Y + (float)(Math.Sin(num) * 100.0), targetPos.Z);
	}

	private static float HorizontalDistance(Vector3 a, Vector3 b)
	{
		float num = a.X - b.X;
		float num2 = a.Y - b.Y;
		return (float)Math.Sqrt(num * num + num2 * num2);
	}

	private static void ArmSpDesync(ExtPlayer player, AdminData adminData)
	{
		if (!adminData.SpMode)
		{
			adminData.SpRestoreOutgoingSync = player.OutgoingSyncDisabled;
		}
		player.OutgoingSyncDisabled = true;
		ClientEvents.clientSyncHandle(player, true);
	}

	private static void ClearSpDesync(ExtPlayer player, AdminData adminData)
	{
		player.OutgoingSyncDisabled = adminData.SpRestoreOutgoingSync;
		if (!player.OutgoingSyncDisabled)
		{
			ClientEvents.clientSyncHandle(player, false);
		}
	}

	private static void ParkNearTarget(ExtPlayer player, ExtPlayer target)
	{
		AdminWorldIsolation.EnterAttach(player, RandomParkOffset(target.Position), UpdateData.GetPlayerDimension(target));
	}

	public static void Repark(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			AdminData adminData = sessionData.AdminData;
			if (adminData.SpMode && adminData.SPPlayer >= 0)
			{
				ExtPlayer playerByID = Main.GetPlayerByID(adminData.SPPlayer);
				if (!playerByID.IsCharacterData())
				{
					UnSpectate(player);
					return;
				}
				uint playerDimension = UpdateData.GetPlayerDimension(playerByID);
				Vector3 position = RandomParkOffset(playerByID.Position);
				TeleportDetectMonitor.RelocatePlayerWithDimensionAndVoiceReset(player, position, playerDimension, instancedFullVoiceAndRadioReset: true);
				AdminWorldIsolation.ApplyHiddenVisuals(player);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"Repark Exception: {arg}");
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
			if (!adminData.SpMode || adminData.SPPlayer < 0)
			{
				return;
			}
			DateTime nowMsk = ServerTime.NowMsk;
			if (adminData.SpLastFollowTick != DateTime.MinValue && (nowMsk - adminData.SpLastFollowTick).TotalMilliseconds < 250.0)
			{
				return;
			}
			adminData.SpLastFollowTick = nowMsk;
			ExtPlayer playerByID = Main.GetPlayerByID(adminData.SPPlayer);
			if (!playerByID.IsCharacterData())
			{
				UnSpectate(admin);
				return;
			}
			uint playerDimension = UpdateData.GetPlayerDimension(playerByID);
			if (UpdateData.GetPlayerDimension(admin) != playerDimension)
			{
				TeleportDetectMonitor.RelocatePlayerWithDimensionAndVoiceReset(admin, RandomParkOffset(playerByID.Position), playerDimension, instancedFullVoiceAndRadioReset: true);
				AdminWorldIsolation.ApplyHiddenVisuals(admin);
			}
			else if (HorizontalDistance(admin.Position, playerByID.Position) > 160f)
			{
				Repark(admin);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"FollowTick Exception: {arg}");
		}
	}

	[CustomEvent("SpectateRepark")]
	public static void RemoteRepark(ExtPlayer player)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "sp"))
			{
				Repark(player);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"RemoteRepark Exception: {arg}");
		}
	}

	[CustomEvent("SpectateSelect")]
	public static void SpectatePrevNext(ExtPlayer player, bool state)
	{
		if (!InboundArgs.SpectateSelectArgs.TryParse(new object[1] { state }, out var dto, out var _))
		{
			return;
		}
		state = dto.A0;
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "sp"))
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			int sPPlayer = sessionData.AdminData.SPPlayer;
			if (sPPlayer == -1)
			{
				return;
			}
			int num;
			if (!state)
			{
				num = sPPlayer - 1;
				if (num == player.Value)
				{
					num--;
				}
			}
			else
			{
				num = sPPlayer + 1;
				if (num == player.Value)
				{
					num++;
				}
			}
			Spectate(player, num);
		}
		catch (Exception ex)
		{
			Log.Write("SpectatePrevNext Exception: " + ex.ToString());
		}
	}

	public static void Spectate(ExtPlayer player, int id)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "sp"))
			{
				return;
			}
			ExtPlayer playerByID = Main.GetPlayerByID(id);
			if (!playerByID.IsCharacterData())
			{
				Trigger.SendChatMessage(player, "Игрок под ID " + id + " отсутствует.");
			}
			else
			{
				if (playerByID == player)
				{
					return;
				}
				SessionData sessionData = player.GetSessionData();
				if (sessionData == null)
				{
					return;
				}
				if (sessionData.AdminData.VanishMode)
				{
					AdminVanish.Exit(player);
				}
				CharacterData characterData = player.GetCharacterData();
				if (characterData == null)
				{
					return;
				}
				SessionData sessionData2 = playerByID.GetSessionData();
				if (sessionData2 == null)
				{
					return;
				}
				CharacterData characterData2 = playerByID.GetCharacterData();
				if (characterData2 == null || sessionData2.AdminData.SpMode)
				{
					return;
				}
				if (characterData2.AdminLVL >= 6 && characterData2.ConfigData.AdminOption.HideMe && characterData.AdminLVL < characterData2.AdminLVL)
				{
					Trigger.SendChatMessage(player, "Игрок под ID " + id + " отсутствует.");
					Notify.Send(playerByID, NotifyType.Alert, NotifyPosition.BottomCenter, $"{player.Name} ({player.Value}) попытался следить за Вами (/sp)", 3000);
					return;
				}
				AdminData adminData = sessionData.AdminData;
				if (!adminData.SpMode)
				{
					adminData.SPPosition = player.Position;
					adminData.SPDimension = UpdateData.GetPlayerDimension(player);
					adminData.SpInvise = BasicSync.GetInvisible(player);
					ArmSpDesync(player, adminData);
				}
				else
				{
					ClientEvents.spmode(player, null, false);
				}
				ParkNearTarget(player, playerByID);
				ClientEvents.SetINVISIBLE(player, false);
				Admin.AdminLog(characterData.AdminLVL, $"{player.Name} ({player.Value}) начал слежение {playerByID.Name} ({playerByID.Value})");
				adminData.SpMode = true;
				adminData.SPPlayer = playerByID.Value;
				adminData.SpLastFollowTick = DateTime.MinValue;
				ClientEvents.spmode(player, playerByID, true);
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Вы наблюдаете за {playerByID.Name} [ID: {playerByID.Value}].", 1000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("Spectate Exception: " + ex.ToString());
		}
	}

	[CustomEvent("UnSpectate")]
	public static void RemoteUnSpectate(ExtPlayer player)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "sp"))
			{
				UnSpectate(player);
			}
		}
		catch (Exception ex)
		{
			Log.Write("RemoteUnSpectate Exception: " + ex.ToString());
		}
	}

	public static void EndSpectateForObserversOf(ExtPlayer disconnectedTarget)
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
					if (adminData.SpMode && adminData.SPPlayer == value)
					{
						UnSpectate(player);
					}
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("EndSpectateForObserversOf Exception: " + ex.ToString());
		}
	}

	public static void AbortSpectate(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null)
			{
				AdminData adminData = sessionData.AdminData;
				if (adminData.SpMode)
				{
					ClientEvents.spmode(player, null, false);
					ClearSpDesync(player, adminData);
					adminData.SPPlayer = -1;
					adminData.SpMode = false;
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("AbortSpectate Exception: " + ex.ToString());
		}
	}

	public static void UnSpectate(ExtPlayer player, bool immediate = false)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			AdminData adminData = sessionData.AdminData;
			if (!adminData.SpMode)
			{
				return;
			}
			ClientEvents.spmode(player, null, false);
			adminData.SPPlayer = -1;
			adminData.SpMode = false;
			ClearSpDesync(player, adminData);
			int restorePlayerId = player.Value;
			int restoreGen = sessionData.SessionGeneration;
			if (immediate)
			{
				ApplyRestore();
				return;
			}
			Timers.StartOnce(400, () =>
			{
				Trigger.SetMainTask(() =>
				{
					try
					{
						ApplyRestore();
					}
					catch (Exception arg)
					{
						Log.Write($"UnSpectate Task Exception: {arg}");
					}
				}, "UnSpectate", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\AdminSP.cs", 379);
			}, isnapitask: true, "UnSpectate", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\AdminSP.cs", 379);
			void ApplyRestore()
			{
				if (Trigger.TryResolvePlayer(restorePlayerId, restoreGen, requireGeneration: true, out ExtPlayer player2))
				{
					SessionData sessionData2 = player2.GetSessionData();
					if (sessionData2 != null)
					{
						AdminData adminData2 = sessionData2.AdminData;
						if (!adminData2.SpMode && !adminData2.VanishMode)
						{
							CharacterData characterData = player2.GetCharacterData();
							if (characterData != null)
							{
								if (adminData2.SpInvise)
								{
									TeleportDetectMonitor.RelocatePlayerWithDimensionAndVoiceReset(player2, adminData2.SPPosition, adminData2.SPDimension, instancedFullVoiceAndRadioReset: true);
									AdminWorldIsolation.EnsureWorldFly(player2);
								}
								else if (AdminWorldIsolation.IsActive(player2))
								{
									AdminWorldIsolation.Exit(player2, new AdminWorldIsolation.ExitOptions
									{
										RestoreInvisible = false,
										RelocatePos = adminData2.SPPosition,
										HasRelocatePos = true,
										RelocateDim = adminData2.SPDimension,
										TriggerClientFly = true
									});
								}
								else
								{
									TeleportDetectMonitor.RelocatePlayerWithDimensionAndVoiceReset(player2, adminData2.SPPosition, adminData2.SPDimension, instancedFullVoiceAndRadioReset: true);
									AdminWorldIsolation.ApplyRestoredVisuals(player2, invisible: false);
									ClientEvents.SetINVISIBLE(player2, false);
									PlayersOnlineSync.ClearViewData(player2);
								}
								Admin.AdminLog(characterData.AdminLVL, $"{player2.Name} ({player2.Value}) вышел из режима слежения");
								Trigger.SendChatMessage(player2, "Вы вышли из режима наблюдателя.");
							}
						}
					}
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("UnSpectate Exception: " + ex.ToString());
		}
	}
}
