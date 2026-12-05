using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Threading;
using Database;
using GTANetworkAPI;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Players.Disconnect;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Players.Phone.Models;
using NeptuneEvo.Quests.Models;
using NeptuneEvo.Utils;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Players;

public static class Repository
{
	private const int KickPlaqueDelayMs = 2500;

	public static bool IsSessionData([NotNullWhen(true)] this ExtPlayer? player)
	{
		if ((object)player == null)
		{
			return false;
		}
		return player.SessionData != null;
	}

	public static bool GetLoginIn([NotNullWhen(true)] this ExtPlayer? player)
	{
		return (player?.SessionData)?.LoggedIn ?? false;
	}

	public static SessionData? GetSessionData(this ExtPlayer? player)
	{
		if (player != null)
		{
			return player.SessionData;
		}
		return null;
	}

	public static PlayerCustomization? GetCustomization(this ExtPlayer? player)
	{
		if (player != null)
		{
			return player.Customization;
		}
		return null;
	}

	public static PlayerQuestModel? GetQuest(this ExtPlayer? player)
	{
		if (player != null)
		{
			return player.Quest;
		}
		return null;
	}

	public static List<ExtColShapeData>? GetColShapesData(this ExtPlayer? player)
	{
		if (player != null)
		{
			return player.ColShapesData;
		}
		return null;
	}

	public static ExtColShapeData? GetLastColShapeData(this ExtPlayer? player)
	{
		List<ExtColShapeData> colShapesData = player.GetColShapesData();
		if (colShapesData == null || colShapesData.Count == 0)
		{
			return null;
		}
		for (int num = colShapesData.Count - 1; num >= 0; num--)
		{
			if (colShapesData[num].ColShapeId == ColShapeEnums.BusinessAction)
			{
				return colShapesData[num];
			}
		}
		return colShapesData[colShapesData.Count - 1];
	}

	public static ExtColShapeData? GetColShapeData(this ExtColShape? shape)
	{
		if (shape != null)
		{
			return shape.ColShapeData;
		}
		return null;
	}

	public static void setSkin(this ExtPlayer player, PedHash model)
	{
		if (player != null)
		{
			player.Skin = model;
			player.SetSkin(model);
		}
	}

	public static void ShowKickPlaque(this ExtPlayer player, string text)
	{
		Trigger.SetMainTask(() =>
		{
			if (!(player == null) && player.Exists)
			{
				player.SessionData?.ConnectFlow?.Handoff("kick_sent");
				ClientEvents.client_kick(player, text);
				SessionData sessionData = player.GetSessionData();
				if (sessionData?.AuntificationData != null)
				{
					sessionData.AuntificationData.IsBlockAuth = true;
				}
				CustomEventManager.RevokeEventToken(player);
			}
		}, "ShowKickPlaque", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Repository.cs", 114);
	}

	public static void setKick(this ExtPlayer player, string text)
	{
		Trigger.SetMainTask(() =>
		{
			if (!(player == null) && player.Exists)
			{
				player.SessionData?.ConnectFlow?.Handoff("kick_sent");
				ClientEvents.client_kick(player, text);
				SessionData sessionData = player.GetSessionData();
				if (sessionData?.AuntificationData != null)
				{
					sessionData.AuntificationData.IsBlockAuth = true;
				}
				ScheduleForcedDisconnect(player, text);
			}
		}, "setKick", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Repository.cs", 128);
	}

	public static void setBan(this ExtPlayer player, string text)
	{
		Trigger.SetMainTask(() =>
		{
			if (!(player == null) && player.Exists)
			{
				player.SessionData?.ConnectFlow?.Handoff("ban_sent");
				ClientEvents.client_ban(player, text);
				SessionData sessionData = player.GetSessionData();
				if (sessionData?.AuntificationData != null)
				{
					sessionData.AuntificationData.IsBlockAuth = true;
				}
				ScheduleForcedDisconnect(player, text);
			}
		}, "setBan", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Repository.cs", 142);
	}

	private static void ScheduleForcedDisconnect(ExtPlayer player, string text)
	{
		int playerId = player.Value;
		SessionData sessionData = player.GetSessionData();
		int generation = sessionData?.SessionGeneration ?? 0;
		bool requireGeneration = sessionData != null;
		Timers.StartOnce(2500, () =>
		{
			Trigger.SetMainTask(() =>
			{
				try
				{
					if (Trigger.TryGetPlayerHandle(playerId, out ExtPlayer player2) && !(player2 != player))
					{
						if (requireGeneration)
						{
							SessionData? sessionData2 = player2.GetSessionData();
							if (sessionData2 == null || sessionData2.SessionGeneration != generation)
							{
								return;
							}
						}
						NeptuneEvo.Players.Disconnect.Repository.OnPlayerDisconnect(player2, DisconnectionType.Kicked, text);
						if (player2 != null && player2.Exists)
						{
							player2.Kick(text);
						}
					}
				}
				catch
				{
				}
			}, "ScheduleForcedDisconnect", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Repository.cs", 162);
		}, isnapitask: true, "ScheduleForcedDisconnect", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Repository.cs", 160);
	}

	public static void SendHardBanScreen(this ExtPlayer player, Banneds ban)
	{
		if (ban != null)
		{
			string text = ((ban.Uuid > 0) ? ban.Uuid.ToString() : "—");
			if (ban.Id > 0)
			{
				text = $"{text} [{ban.Id}]";
			}
			string until = ((ban.Until.Year >= 3000) ? "Навсегда" : ServerTime.FormatPlayer(ban.Until));
			string payload = JsonConvert.SerializeObject(new
			{
				login = (ban.AccountId?.ToString() ?? ""),
				staticId = text,
				admin = (ban.Byadmin ?? ""),
				time = ServerTime.FormatPlayer(ban.Time),
				until = until,
				reason = (ban.Reason ?? "")
			});
			Trigger.SetMainTask(() =>
			{
				ClientEvents.client_hardban(player, payload);
			}, "SendHardBanScreen", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Repository.cs", 198);
		}
	}

	public static void setHardBan(this ExtPlayer player, Banneds ban)
	{
		if (ban != null && !(player == null))
		{
			player.SessionData?.ConnectFlow?.Handoff("hardban_sent");
			player.SendHardBanScreen(ban);
			SessionData sessionData = player.GetSessionData();
			if (sessionData?.AuntificationData != null)
			{
				sessionData.AuntificationData.IsBlockAuth = true;
			}
		}
	}

	public static PhoneData? getPhoneData(this ExtPlayer? player)
	{
		if (player != null)
		{
			return player.PhoneData;
		}
		return null;
	}

	public static KeyClampData? GetKeyClampData(this ExtPlayer? player)
	{
		if (player != null)
		{
			return player.KeyClampData;
		}
		return null;
	}

	public static Vector3 GetPosition(this ExtPlayer? player)
	{
		if (player != null && Thread.CurrentThread.Name == "Main")
		{
			Vector3 position = player.Position;
			return new Vector3(position.X, position.Y, position.Z);
		}
		return new Vector3();
	}
}
