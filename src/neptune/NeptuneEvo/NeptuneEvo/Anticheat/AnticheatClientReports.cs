using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using GTANetworkAPI;
using NeptuneEvo.Accounts;
using NeptuneEvo.Accounts.Models;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Utils;
using Redage.SDK;

namespace NeptuneEvo.Anticheat;

public class AnticheatClientReports : Script
{
	private const int ClientCefScriptInterventionCooldownSec = 35;

	private static readonly nLog Log = new nLog("Anticheat.ClientReports");

	private static readonly ConcurrentDictionary<string, DateTime> ClientBehaviourLastByKey = new ConcurrentDictionary<string, DateTime>();

	private static readonly ConcurrentDictionary<int, DateTime> ClientCefScriptInterventionLastByPlayer = new ConcurrentDictionary<int, DateTime>();

	private static readonly ConcurrentDictionary<string, DateTime> WallShootCorrelationLastByPair = new ConcurrentDictionary<string, DateTime>();

	private const int WallShootCorrelationWindowSec = 25;

	private const int WallShootReportCooldownSec = 35;

	private const int WallShootBanCooldownSec = 300;

	private static readonly ConcurrentDictionary<int, DateTime> WallShootBanLastByPlayer = new ConcurrentDictionary<int, DateTime>();

	private static readonly HashSet<string> ClientBehaviourAllowedReasons = new HashSet<string> { "Прострел через стены" };

	private const int CefDetectCodeDisallowedUrl = 5;

	private const int CefDetectCodeInlineScript = 6;

	public static void ClearPlayerCaches(int playerValue)
	{
		if (playerValue >= 0)
		{
			WallShootBanLastByPlayer.TryRemove(playerValue, out var _);
		}
	}

	private static bool IsAllowedClientBehaviourReason(string reason)
	{
		if (string.IsNullOrEmpty(reason) || reason.Length > 64)
		{
			return false;
		}
		return ClientBehaviourAllowedReasons.Contains(reason);
	}

	private static void PruneClientBehaviourLast()
	{
		if (ClientBehaviourLastByKey.Count < 6000)
		{
			return;
		}
		DateTime value = ServerTime.NowMsk;
		DateTime dateTime = value.AddHours(-2.0);
		KeyValuePair<string, DateTime>[] array = ClientBehaviourLastByKey.ToArray();
		for (int i = 0; i < array.Length; i++)
		{
			KeyValuePair<string, DateTime> keyValuePair = array[i];
			if (keyValuePair.Value < dateTime)
			{
				ClientBehaviourLastByKey.TryRemove(keyValuePair.Key, out value);
			}
		}
	}

	private static bool AllowClientBehaviourReport(int playerValue, string reason)
	{
		int num = 35;
		string key = $"{playerValue}\0{reason}";
		DateTime nowMsk = ServerTime.NowMsk;
		if (ClientBehaviourLastByKey.TryGetValue(key, out var value) && (nowMsk - value).TotalSeconds < (double)num)
		{
			return false;
		}
		ClientBehaviourLastByKey[key] = nowMsk;
		PruneClientBehaviourLast();
		return true;
	}

	private static void PruneWallShootCorrelationLast()
	{
		if (WallShootCorrelationLastByPair.Count < 6000)
		{
			return;
		}
		DateTime value = ServerTime.NowMsk;
		DateTime dateTime = value.AddMinutes(-10.0);
		KeyValuePair<string, DateTime>[] array = WallShootCorrelationLastByPair.ToArray();
		for (int i = 0; i < array.Length; i++)
		{
			KeyValuePair<string, DateTime> keyValuePair = array[i];
			if (keyValuePair.Value < dateTime)
			{
				WallShootCorrelationLastByPair.TryRemove(keyValuePair.Key, out value);
			}
		}
	}

	private static bool TryGetWallShootMetaSide(string meta, out string? side, out int remoteId)
	{
		side = null;
		remoteId = -1;
		if (string.IsNullOrEmpty(meta))
		{
			return false;
		}
		int num = meta.IndexOf("side=", StringComparison.Ordinal);
		if (num < 0)
		{
			return false;
		}
		int num2 = num + "side=".Length;
		int num3 = meta.IndexOf('|', num2);
		side = ((num3 < 0) ? meta.Substring(num2) : meta.Substring(num2, num3 - num2));
		string text;
		if (side == "shooter")
		{
			text = "tgt=";
		}
		else
		{
			text = ((side == "victim") ? "src=" : null);
		}
		if (text == null)
		{
			return false;
		}
		int num4 = meta.IndexOf(text, StringComparison.Ordinal);
		if (num4 < 0)
		{
			return false;
		}
		int num5 = num4 + text.Length;
		int num6 = meta.IndexOf('|', num5);
		return int.TryParse((num6 < 0) ? meta.Substring(num5) : meta.Substring(num5, num6 - num5), out remoteId);
	}

	private static bool TryMarkWallShootCorrelated(int reporterValue, string side, int otherRemoteId, out bool correlated)
	{
		correlated = false;
		if (otherRemoteId < 0 || string.IsNullOrEmpty(side))
		{
			return false;
		}
		if (side != "shooter" && side != "victim")
		{
			return false;
		}
		DateTime nowMsk = ServerTime.NowMsk;
		string key = ((side == "shooter") ? $"s:{reporterValue}\0t:{otherRemoteId}" : $"v:{reporterValue}\0s:{otherRemoteId}");
		string key2 = ((side == "shooter") ? $"v:{otherRemoteId}\0s:{reporterValue}" : $"s:{otherRemoteId}\0t:{reporterValue}");
		WallShootCorrelationLastByPair[key] = nowMsk;
		PruneWallShootCorrelationLast();
		if (WallShootCorrelationLastByPair.TryGetValue(key2, out var value) && (nowMsk - value).TotalSeconds <= 25.0)
		{
			correlated = true;
			WallShootCorrelationLastByPair.TryRemove(key2, out var value2);
			WallShootCorrelationLastByPair.TryRemove(key, out value2);
		}
		return true;
	}

	private static ExtPlayer? TryGetOnlinePlayerByValue(int playerValue)
	{
		if (playerValue < 0)
		{
			return null;
		}
		foreach (Player allPlayer in NAPI.Pools.GetAllPlayers())
		{
			if (!(allPlayer == null) && allPlayer.Exists && (allPlayer.Value == playerValue || allPlayer.Id == playerValue))
			{
				return allPlayer as ExtPlayer;
			}
		}
		return null;
	}

	private static string? TryGetWallShootOtherName(string side, int otherRemoteId)
	{
		ExtPlayer extPlayer = TryGetOnlinePlayerByValue(otherRemoteId);
		if (extPlayer == null)
		{
			return null;
		}
		return extPlayer.Name?.Replace("_", " ") ?? "Unknown";
	}

	private static int GetWallShootCheaterValue(int reporterValue, string side, int otherRemoteId)
	{
		if (string.IsNullOrEmpty(side))
		{
			return -1;
		}
		if (side == "shooter")
		{
			return reporterValue;
		}
		if (side == "victim")
		{
			return otherRemoteId;
		}
		return -1;
	}

	private static void ApplyWallShootCorrelatedScore(ExtPlayer reporter, string side, int otherRemoteId, string? meta, string? otherName)
	{
		int wallShootCheaterValue = GetWallShootCheaterValue(reporter.Value, side, otherRemoteId);
		if (wallShootCheaterValue < 0)
		{
			return;
		}
		ExtPlayer extPlayer = TryGetOnlinePlayerByValue(wallShootCheaterValue);
		if (!(extPlayer == null) && extPlayer.Exists && !AnticheatTac.ShouldSkipAdminDetect(extPlayer))
		{
			DateTime nowMsk = ServerTime.NowMsk;
			if (!WallShootBanLastByPlayer.TryGetValue(wallShootCheaterValue, out var value) || !((nowMsk - value).TotalSeconds < 300.0))
			{
				WallShootBanLastByPlayer[wallShootCheaterValue] = nowMsk;
				string detail = "wallshoot correlated side=" + side + " meta=" + meta;
				Log.Write($"WallShoot correlated HARDBAN cheater={extPlayer.Name} id={wallShootCheaterValue} reporter={reporter.Name} side={side}", nLog.Type.Warn);
				HitBox.WallshootCorrelatedHardBan(extPlayer, detail);
			}
		}
	}

	private static void PruneClientCefScriptInterventionLast()
	{
		if (ClientCefScriptInterventionLastByPlayer.Count < 4000)
		{
			return;
		}
		DateTime value = ServerTime.NowMsk;
		DateTime dateTime = value.AddHours(-2.0);
		KeyValuePair<int, DateTime>[] array = ClientCefScriptInterventionLastByPlayer.ToArray();
		for (int i = 0; i < array.Length; i++)
		{
			KeyValuePair<int, DateTime> keyValuePair = array[i];
			if (keyValuePair.Value < dateTime)
			{
				ClientCefScriptInterventionLastByPlayer.TryRemove(keyValuePair.Key, out value);
			}
		}
	}

	private static bool AllowClientCefScriptInterventionReport(int playerValue)
	{
		DateTime nowMsk = ServerTime.NowMsk;
		if (ClientCefScriptInterventionLastByPlayer.TryGetValue(playerValue, out var value) && (nowMsk - value).TotalSeconds < 35.0)
		{
			return false;
		}
		ClientCefScriptInterventionLastByPlayer[playerValue] = nowMsk;
		PruneClientCefScriptInterventionLast();
		return true;
	}

	[Command("wallshootdebug")]
	public static void CMD_WallshootDebug(ExtPlayer player, string state = "")
	{
		try
		{
			if (player == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || characterData.AdminLVL <= 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно прав.", 3000);
				return;
			}
			state = (state ?? "").Trim().ToLowerInvariant();
			ClientEvent.Event(player, "client.anticheat.wallShootDebug", state);
			string text;
			if (string.IsNullOrEmpty(state))
			{
				text = "переключён";
			}
			else
			{
				bool flag;
				switch (state)
				{
				case "on":
				case "1":
				case "off":
				case "0":
					flag = true;
					break;
				default:
					flag = false;
					break;
				}
				string text2;
				if (flag)
				{
					bool flag2 = ((state == "on" || state == "1") ? true : false);
					text2 = (flag2 ? "включён" : "выключен");
				}
				else
				{
					text2 = "переключён";
				}
				text = text2;
			}
			string text3 = text;
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Wallshoot debug " + text3 + ".", 3000);
		}
		catch (Exception arg)
		{
			Log.Write($"CMD_WallshootDebug: {arg}");
		}
	}

	[CustomEvent("server.anticheat.clientBehaviour")]
	public static void ClientBehaviour(ExtPlayer player, string reason, string? meta = null)
	{
		if (!InboundArgs.server_anticheat_clientBehaviourArgs.TryParse(new object[2]
		{
			reason,
			meta ?? ""
		}, out var dto, out var _))
		{
			return;
		}
		reason = dto.A0 ?? "";
		meta = dto.A1;
		try
		{
			if (player == null)
			{
				return;
			}
			reason = reason ?? "";
			if (!IsAllowedClientBehaviourReason(reason))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			bool flag = reason == "Прострел через стены";
			if ((characterData != null && characterData.AdminLVL > 0 && !AnticheatTac.IsDevServer) || !AllowClientBehaviourReport(player.Value, reason))
			{
				return;
			}
			meta = meta ?? "";
			meta = meta.Trim();
			if (meta.Length > 220)
			{
				meta = meta.Substring(0, 220);
			}
			if (!flag || !TryGetWallShootMetaSide(meta, out string side, out int remoteId) || side == null)
			{
				return;
			}
			if (meta.Length > 0)
			{
				meta = Main.BlockSymbols(meta);
				if (meta.Length > 220)
				{
					meta = meta.Substring(0, 220);
				}
			}
			TryMarkWallShootCorrelated(player.Value, side, remoteId, out var correlated);
			if (!correlated)
			{
				if (!AnticheatTac.IsDevServer)
				{
					return;
				}
				ExtPlayer extPlayer = TryGetOnlinePlayerByValue(GetWallShootCheaterValue(player.Value, side, remoteId));
				string text = (string.IsNullOrEmpty(meta) ? ("side=" + side + "|correlated=false") : (meta + "|correlated=false"));
				if (text.Length > 400)
				{
					text = text.Substring(0, 400);
				}
				if (extPlayer != null && extPlayer.Exists)
				{
					if (AnticheatTac.TryAllowDetect(extPlayer.Value, "wallShoot"))
					{
						AnticheatTac.LogDetect(extPlayer, "wallShoot", text);
					}
				}
				else if (AnticheatTac.TryAllowDetect(player.Value, "wallShoot"))
				{
					AnticheatTac.LogDetect(player, "wallShoot", text);
				}
				return;
			}
			string text2 = TryGetWallShootOtherName(side, remoteId);
			int wallShootCheaterValue = GetWallShootCheaterValue(player.Value, side, remoteId);
			ExtPlayer extPlayer2 = TryGetOnlinePlayerByValue(wallShootCheaterValue);
			if (extPlayer2 != null && extPlayer2.Exists)
			{
				CharacterData? characterData2 = extPlayer2.GetCharacterData();
				AccountData accountData = extPlayer2.GetAccountData();
				SessionData? sessionData = extPlayer2.GetSessionData();
				extPlayer2.Name?.Replace("_", " ");
				long? accountId = ((accountData != null && accountData.AccountId > 0) ? new long?(accountData.AccountId) : ((long?)null));
				string ip = sessionData?.Address ?? extPlayer2.Address ?? "N/A";
				int uuid = characterData2?.UUID ?? (-1);
				string text3 = meta;
				if (!string.IsNullOrEmpty(text2))
				{
					text3 = (string.IsNullOrEmpty(text3) ? ("{\"otherName\":\"" + text2 + "\",\"correlated\":true}") : (text3 + "|otherName=" + text2 + "|correlated=true"));
				}
				if (text3.Length > 400)
				{
					text3 = text3.Substring(0, 400);
				}
				if (AnticheatTac.TryAllowDetect(extPlayer2.Value, "wallShoot"))
				{
					AnticheatTac.LogDetect(extPlayer2, "wallShoot", text3);
				}
				string text4 = ((meta.Length > 0) ? (reason + " | " + meta) : reason);
				if (!string.IsNullOrEmpty(text2))
				{
					text4 = text4 + "|otherName=" + text2;
				}
				text4 = ((text4.Length > 280) ? text4.Substring(0, 280) : text4);
				text4 += "|correlated=true";
				if (text4.Length > 300)
				{
					text4 = text4.Substring(0, 300);
				}
				GameLog.Anticheat("client_behaviour", extPlayer2.Name ?? "Unknown", uuid, accountId, ip, text4, banned: false);
			}
			else
			{
				AnticheatTac.NotifyAdminsIfDev($"~r~[TAC] wallShoot correlated cheater offline id={wallShootCheaterValue} reporter={player.Value}");
				TacLog.Write($"[TAC] wallShoot offline cheaterId={wallShootCheaterValue} reporter={player.Value} meta={meta}");
			}
			ApplyWallShootCorrelatedScore(player, side, remoteId, meta, text2);
		}
		catch (Exception arg)
		{
			Log.Write($"ClientBehaviour: {arg}");
		}
	}

	private static bool IsAllowedCefInterventionKind(string kind)
	{
		if (!(kind == "inline_html"))
		{
			return kind == "disallowed_url";
		}
		return true;
	}

	[CustomEvent("server.anticheat.clientCefScriptIntervention")]
	public static void ClientCefScriptIntervention(ExtPlayer player, string kind)
	{
		if (!InboundArgs.server_anticheat_clientCefScriptInterventionArgs.TryParse(new object[1] { kind }, out var dto, out var _))
		{
			return;
		}
		kind = dto.A0;
		try
		{
			if (player == null)
			{
				return;
			}
			kind = kind ?? "";
			if (string.IsNullOrWhiteSpace(kind))
			{
				kind = "inline_html";
			}
			else if (!IsAllowedCefInterventionKind(kind))
			{
				return;
			}
			if (!AnticheatTac.ShouldSkipAdminDetect(player) && AllowClientCefScriptInterventionReport(player.Value))
			{
				player.Name?.Replace("_", " ");
				string text;
				string internalDetail;
				int detectCode;
				if (kind == "disallowed_url")
				{
					text = "client_cef_disallowed_url";
					internalDetail = "cef_disallowed_url";
					detectCode = 5;
				}
				else
				{
					text = "client_cef_script_intervention";
					internalDetail = "cef_inline_script";
					detectCode = 6;
				}
				GameLog.Admin(null, text, player.GetCharacterData()?.UUID);
				HitBox.ApplyZpoHardBan(player, text, internalDetail, detectCode);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"ClientCefScriptIntervention: {arg}");
		}
	}
}
