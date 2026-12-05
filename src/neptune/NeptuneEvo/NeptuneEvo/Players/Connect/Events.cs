using System;
using System.Collections.Concurrent;
using System.Threading;
using GTANetworkAPI;
using NeptuneEvo.Accounts;
using NeptuneEvo.Accounts.Autorization;
using NeptuneEvo.Businesses.Containers;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Players.Queue;
using NeptuneEvo.World.Weather;
using Redage.SDK;

namespace NeptuneEvo.Players.Connect;

internal class Events : Script
{
	private static readonly nLog Log = new nLog("Players.Connect.Events");

	private static readonly ConcurrentDictionary<int, ExtPlayer> PendingConnectHandshake = new ConcurrentDictionary<int, ExtPlayer>();

	[ServerEvent(Event.PlayerConnected)]
	private void OnPlayerConnected(ExtPlayer player)
	{
		try
		{
			if (player == null)
			{
				return;
			}
			if (player.IsSessionData())
			{
				Log.Write($"Ignoring repeated connect/startGame for player={player.Value} generation={player.SessionData?.SessionGeneration}");
				return;
			}
			Main.PlayerIdToEntity[player.Value] = player;
			if (!CustomEventManager.IsReady)
			{
				PendingConnectHandshake[player.Value] = player;
				try
				{
					TeleportDetectMonitor.ChangeDimensionArmed(player, Dimensions.RequestPrivateDimension(player.Value));
				}
				catch (Exception arg)
				{
					Log.Write($"OnPlayerConnected pending dimension Exception: {arg}");
				}
				Log.Write(player.Name + " (" + player.SocialClubName + ") connected during boot; handshake deferred.");
			}
			else
			{
				CompleteConnectHandshake(player);
			}
		}
		catch (Exception ex)
		{
			Log.Write("OnPlayerConnected Exception: " + ex.ToString());
			if (player != null)
			{
				player.setKick("Не удалось подключиться. Перезайдите.");
			}
		}
	}

	internal static void FlushPendingConnectHandshakes()
	{
		if (!CustomEventManager.IsReady)
		{
			return;
		}
		foreach (int key in PendingConnectHandshake.Keys)
		{
			if (!PendingConnectHandshake.TryRemove(key, out ExtPlayer value) || !Main.PlayerIdToEntity.TryGetValue(key, out ExtPlayer value2) || value2 == null || (object)value2 != value || !value2.Exists || value2.IsSessionData())
			{
				continue;
			}
			try
			{
				CompleteConnectHandshake(value2);
			}
			catch (Exception arg)
			{
				Log.Write($"FlushPendingConnectHandshakes Exception: {arg}");
				try
				{
					value2.setKick("Не удалось подключиться. Перезайдите.");
				}
				catch
				{
				}
			}
		}
	}

	private static void CompleteConnectHandshake(ExtPlayer player)
	{
		if (!(player == null) && player.Exists && !player.IsSessionData() && player.TryBeginConnectHandshake())
		{
			string a = CustomEventManager.IssueConnectToken(player);
			ClientEvents.client_start(player, a, CustomEventManager.GetCallbackCode());
			CustomEventManager.TrySendPackUnwrap(player);
			TeleportDetectMonitor.ChangeDimensionArmed(player, Dimensions.RequestPrivateDimension(player.Value));
			ClientEvents.client_init_cef(player, Main.ServerSettings.ServerId.ToString());
			string banSerial = player.Serial;
			string banSocialclub = player.SocialClubId.ToString();
			int value = player.Value;
			if (Trigger.SetLifecycleTask(async (CancellationToken ct) =>
			{
				await Repository.TrySendHardBanOnConnect(player, banSerial, banSocialclub);
			}, value, default, 0, TaskQueueWorkPolicy.ExecuteAll, "CompleteConnectHandshake", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Connect\\Events.cs", 106) == TaskQueueAdmitResult.Rejected)
			{
				Log.Write("TrySendHardBanOnConnect rejected by lifecycle lane", nLog.Type.Warn);
			}
			if (Admin.IsServerStoping)
			{
				ClientEvents.restart(player);
				player.Kick();
			}
			else if (NeptuneEvo.Players.Queue.Repository.List.Contains(player))
			{
				player.setKick("Ошибка входа на сервер #9461, попробуйте перезайти в игру.");
			}
			else
			{
				Log.Write(player.Name + " (" + player.SocialClubName + ") trying to join the server.");
				Log.Write($"handshake_sent player={player.Value}");
				player.TriggerEvent("PlayerReady");
			}
		}
	}

	[CustomEvent("server.startGame")]
	private void StartGame(ExtPlayer player)
	{
		try
		{
			if (Admin.IsServerStoping)
			{
				ClientEvents.restart(player);
				player.Kick();
			}
			else
			{
				if (player == null || !player.Exists)
				{
					return;
				}
				if (player.IsSessionData())
				{
					SessionData sessionData = player.GetSessionData();
					if (sessionData == null || sessionData.ConnectFlow?.Failed != true)
					{
						if (sessionData != null && WorldBootGate.IsWaiting(player))
						{
							sessionData.ConnectFlow?.Stage("boot_wait");
							sessionData.ConnectFlow?.SendStatus();
						}
						else if (sessionData != null && sessionData.IsConnect && sessionData.ConnectLoginUiReady && !sessionData.LifecycleToken.IsCancellationRequested && !player.IsAccountData())
						{
							NeptuneEvo.Accounts.Autorization.Repository.OpenLoginUi(player);
						}
						else
						{
							sessionData?.ConnectFlow?.SendStatus();
						}
					}
				}
				else
				{
					if (!player.TryBeginStartGame())
					{
						return;
					}
					string text = player.SocialClubId.ToString();
					if (!SocialClubBind.IsLiveIdValid(text))
					{
						Log.Write("StartGame invalid SocialClubId (" + player.Name + " | " + player.SocialClubName + " | " + text + ")");
						player.setKick("Не удалось проверить Social Club. Перезапустите лаунчер.");
						return;
					}
					SessionData sessionData2 = new SessionData
					{
						Value = player.Value,
						Name = player.Name,
						IsConnect = true,
						SocialClubName = player.SocialClubName,
						RealSocialClub = text,
						RealHWID = player.Serial,
						Address = player.Address
					};
					player.SetSessionData(sessionData2);
					sessionData2.BeginLifecycleGeneration();
					CustomEventManager.PromoteConnectToken(player, sessionData2);
					sessionData2.ConnectFlow = new ConnectFlow(player, sessionData2);
					ClientEvents.client_init(player, Main.ServerSettings.ServerId, Main.ServerSettings.ServerName, Main.DonateSettings.Multiplier, Main.DonateSettings.Convert);
					if (WorldBootGate.TryHoldForBoot(player))
					{
						sessionData2.ConnectFlow.Stage("boot_wait");
					}
					else
					{
						ContinueAfterBoot(player);
					}
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("StartGame: " + ex.ToString());
			if (player != null)
			{
				player.setKick("Не удалось начать вход. Перезайдите.");
			}
		}
	}

	internal static void ContinueAfterBoot(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player?.GetSessionData();
			if (!(player == null) && player.Exists && sessionData != null && sessionData.IsConnect && !sessionData.LifecycleToken.IsCancellationRequested && sessionData.TryBeginConnectInitialization())
			{
				sessionData.ConnectFlow?.BeginChecks();
				NeptuneEvo.World.Weather.Repository.Init(player);
				NeptuneEvo.Players.Queue.Repository.AddLogin(player);
				Manager.OnConnected(player);
				_ = player.Value;
				if (Trigger.SetPlayerLifecycleTask(player, async (ExtPlayer live, CancellationToken ct) =>
				{
					try
					{
						await Repository.OnPlayerConnected(live, ct).ConfigureAwait(continueOnCapturedContext: false);
					}
					catch (OperationCanceledException)
					{
					}
				}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "ContinueAfterBoot", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Connect\\Events.cs", 226) == TaskQueueAdmitResult.Rejected)
				{
					sessionData.ConnectFlow?.Fail("queue_rejected", "Сервер перегружен. Перезайдите через минуту.");
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("ContinueAfterBoot: " + ex.ToString());
			if (player != null)
			{
				player.setKick("Не удалось начать вход. Перезайдите.");
			}
		}
	}
}
