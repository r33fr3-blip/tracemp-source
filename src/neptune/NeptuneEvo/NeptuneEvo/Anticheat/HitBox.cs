using System;
using System.Collections.Generic;
using System.Globalization;
using Database;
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

public class HitBox : Script
{
	private static readonly nLog Log = new nLog("Anticheat");

	private const int TacBanDays = 30;

	private const int DoubleDamageKickCooldownMs = 8000;

	private const int DoubleDamageDetailMaxLen = 300;

	private const int DoubleDamageEngineDupDeltaMs = 10;

	private const int RapidHitDefaultCooldownMs = 55;

	private const int RapidHitMgCooldownMs = 45;

	private const int RapidHitAssaultRifleCooldownMs = 50;

	private static readonly object DoubleDamageKickCooldownLock = new object();

	private static readonly Dictionary<int, DateTime> LastDoubleDamageKickAtByPlayerId = new Dictionary<int, DateTime>();

	private static readonly HashSet<uint> RapidHitExemptWeaponHashes = new HashSet<uint> { 100416529u, 205991906u, 3342088282u, 177293209u, 1785463520u };

	private static readonly HashSet<uint> RapidHitAssaultRifleHashes = new HashSet<uint>
	{
		3220176749u, 961480735u, 2210333304u, 2937143193u, 3231910285u, 2132975508u, 1649403952u, 2526821735u, 2228664589u, 2434475183u,
		3347935668u, 4208062921u, 2635739072u, 2210333304u, 2937146985u, 3231910285u, 3220176749u, 2228681469u, 2526821735u, 2132975508u,
		1649403952u, 961495388u
	};

	private static readonly HashSet<uint> RapidHitMgHashes = new HashSet<uint> { 2634544996u, 2144741730u, 3686625920u, 1627465347u, 2634544996u, 2144741730u, 1627465347u, 3173288789u };

	public static string TacPlayerBanReason(int detectCode)
	{
		return $"TAC: Anticheat(#{detectCode})";
	}

	private static Dictionary<string, string> ParseDoubleDamageDetail(string detail)
	{
		Dictionary<string, string> dictionary = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
		if (string.IsNullOrEmpty(detail))
		{
			return dictionary;
		}
		string[] array = detail.Split('|');
		foreach (string text in array)
		{
			int num = text.IndexOf('=');
			if (num > 0 && num < text.Length - 1)
			{
				dictionary[text.Substring(0, num)] = text.Substring(num + 1);
			}
		}
		return dictionary;
	}

	private static bool TryParseDoubleDamageWep(string raw, out uint wep)
	{
		wep = 0u;
		if (string.IsNullOrEmpty(raw))
		{
			return false;
		}
		string text = raw.Trim();
		if (text.StartsWith("0x", StringComparison.OrdinalIgnoreCase) || text.StartsWith("0X", StringComparison.OrdinalIgnoreCase))
		{
			text = text.Substring(2);
		}
		if (!uint.TryParse(text, NumberStyles.HexNumber, null, out wep))
		{
			return uint.TryParse(text, NumberStyles.Integer, null, out wep);
		}
		return true;
	}

	private static int GetRapidHitWeaponCooldownMs(uint wep)
	{
		if (RapidHitExemptWeaponHashes.Contains(wep))
		{
			return 536870911;
		}
		if (RapidHitAssaultRifleHashes.Contains(wep))
		{
			return 50;
		}
		if (RapidHitMgHashes.Contains(wep))
		{
			return 45;
		}
		return 55;
	}

	private static bool IsRapidHitFalsePositive(string detail, out string? rejectReason)
	{
		rejectReason = null;
		Dictionary<string, string> dictionary = ParseDoubleDamageDetail(detail);
		if (!dictionary.TryGetValue("path", out var value) || !string.Equals(value, "rapid_hit", StringComparison.OrdinalIgnoreCase))
		{
			return false;
		}
		if (dictionary.TryGetValue("delta", out var value2) && int.TryParse(value2, out var result) && result < 10)
		{
			rejectReason = $"delta={result}";
			return true;
		}
		uint wep = 0u;
		bool flag = dictionary.TryGetValue("wep", out var value3) && TryParseDoubleDamageWep(value3, out wep);
		if (flag && RapidHitExemptWeaponHashes.Contains(wep))
		{
			rejectReason = $"wep=0x{wep:X}";
			return true;
		}
		if (dictionary.TryGetValue("delta", out value2) && int.TryParse(value2, out result))
		{
			int num = (flag ? GetRapidHitWeaponCooldownMs(wep) : 55);
			int num2 = (int)((double)num * 0.7);
			if (result >= num2)
			{
				rejectReason = $"rof delta={result} cd={num}";
				return true;
			}
		}
		return false;
	}

	public static void ApplyCoreTacHardBan(ExtPlayer player, string reasonKey, int detectCode, string detail, int banDays = 30)
	{
		if (!(player == null) && player.Exists)
		{
			string text = detail ?? string.Empty;
			if (text.Length > 500)
			{
				text = text.Substring(0, 500);
			}
			string arg = AnticheatTac.ReasonToRu(reasonKey);
			string playerBanReason = TacPlayerBanReason(detectCode);
			int num = ((banDays > 0) ? banDays : 30);
			ApplyTacHardBan(player, "tac_" + (reasonKey ?? "core"), $"TAC #{detectCode} {arg}", text, $"TacCore(#{detectCode})", $"TAC core #{detectCode} {reasonKey}: HARDBAN {num}d (ID: {player.Value}) {text}", writeAnticheatDbLog: true, num, playerBanReason);
		}
	}

	private static void ApplyTacHardBan(ExtPlayer player, string anticheatTypeKey, string detectDescription, string gameLogDetail, string adminLogSuffix, string warnLogLine, bool writeAnticheatDbLog = true, int banDays = 30, string? playerBanReason = null)
	{
		CharacterData characterData = player.GetCharacterData();
		AccountData accountData = player.GetAccountData();
		SessionData sessionData = player.GetSessionData();
		if (AnticheatTac.IsPlayerAdmin(player))
		{
			return;
		}
		if (sessionData != null)
		{
			if (sessionData.AccBanned)
			{
				return;
			}
			sessionData.AccBanned = true;
		}
		string text = player.Name ?? "Unknown";
		long? accountId = ((accountData != null && accountData.AccountId > 0) ? new long?(accountData.AccountId) : ((long?)null));
		string ip = sessionData?.Address ?? player.Address ?? "N/A";
		string reason = (string.IsNullOrEmpty(playerBanReason) ? ("TAC: " + detectDescription) : playerBanReason);
		DateTime until = ServerTime.NowMsk.AddDays(banDays);
		Log.Write(warnLogLine, nLog.Type.Warn);
		if (accountData != null && characterData != null)
		{
			Ban.Online(player, until, ishard: true, reason, "AntiCheat");
			GameLog.Ban(-2, characterData.UUID, accountId, until, reason, isHard: true);
			GameLog.Admin(null, $"{adminLogSuffix}({banDays}d)", characterData.UUID);
		}
		if (writeAnticheatDbLog)
		{
			GameLog.Anticheat(anticheatTypeKey, text, characterData?.UUID ?? (-1), accountId, ip, gameLogDetail, accountData != null && characterData != null);
		}
		Banneds ban = new Banneds
		{
			Uuid = (characterData?.UUID ?? 0),
			Name = text,
			AccountId = accountData?.AccountId,
			Time = ServerTime.NowMsk,
			Until = until,
			Ishard = 1,
			Reason = reason,
			Byadmin = "AntiCheat"
		};
		player.setHardBan(ban);
	}

	public static void ApplyZpoHardBan(ExtPlayer player, string anticheatTypeKey, string internalDetail, int detectCode)
	{
		if (!(player == null) && player.Exists)
		{
			string text = internalDetail ?? string.Empty;
			if (text.Length > 500)
			{
				text = text.Substring(0, 500);
			}
			string reason = ((detectCode == 5) ? "cefUrl" : "cefInline");
			AnticheatTac.Bootstrap();
			TacRules.TryHandleConfigured(player, reason, text, "server");
		}
	}

	public static void KickForVehicleSlapper(ExtPlayer player, string detail)
	{
		if (!(player == null) && player.Exists && !AnticheatTac.ShouldSkipAdminDetect(player))
		{
			string text = detail ?? string.Empty;
			if (text.Length > 500)
			{
				text = text.Substring(0, 500);
			}
			AnticheatTac.Bootstrap();
			TacRules.TryHandleConfigured(player, "vehicleSlapper", text, "server");
		}
	}

	public static void WallshootCorrelatedHardBan(ExtPlayer player, string detail)
	{
		if (!(player == null) && player.Exists)
		{
			string text = detail ?? string.Empty;
			if (text.Length > 300)
			{
				text = text.Substring(0, 300);
			}
			AnticheatTac.Bootstrap();
			TacRules.TryHandleConfigured(player, "wallShootCorrelated", text, "server");
		}
	}

	[CustomEvent("server.anticheat.vehicleSlapper")]
	public static void VehicleSlapperClientReport(ExtPlayer reporter, int victimRemoteId, int clusterCount, int highVzCount)
	{
		if (!InboundArgs.server_anticheat_vehicleSlapperArgs.TryParse(new object[3] { victimRemoteId, clusterCount, highVzCount }, out var dto, out var _))
		{
			return;
		}
		victimRemoteId = dto.A0;
		clusterCount = dto.A1;
		highVzCount = dto.A2;
		try
		{
			VehicleSlapperDetectMonitor.ProcessClientReport(reporter, victimRemoteId, clusterCount, highVzCount);
		}
		catch (Exception ex)
		{
			Log.Write("VehicleSlapperClientReport: " + ex);
		}
	}

	[CustomEvent("server.anticheat.hitbox")]
	public static void HitboxDetected(ExtPlayer player)
	{
		try
		{
			if (player == null || !player.Exists || AnticheatTac.ShouldSkipAdminDetect(player))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null && characterData.UUID > 0)
			{
				SessionData sessionData = player.GetSessionData();
				if (sessionData != null && sessionData.LoggedIn)
				{
					AnticheatTac.Bootstrap();
					TacRules.TryHandleConfigured(player, "hitbox", "{\"src\":\"hitbox\"}", "server");
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("Detected: " + ex.ToString());
		}
	}

	[CustomEvent("server.anticheat.doubledamage")]
	public static void DoubledamageDetected(ExtPlayer player, string detail = "")
	{
		if (!InboundArgs.server_anticheat_doubledamageArgs.TryParse(new object[1] { detail }, out var dto, out var _))
		{
			return;
		}
		detail = dto.A0;
		try
		{
			if (player == null || !player.Exists || AnticheatTac.ShouldSkipAdminDetect(player) || player.GetCharacterData() == null)
			{
				return;
			}
			if (string.IsNullOrEmpty(detail))
			{
				detail = "path=unknown";
			}
			else if (detail.Length > 300)
			{
				detail = detail.Substring(0, 300);
			}
			if (IsRapidHitFalsePositive(detail, out string rejectReason))
			{
				Log.Write("doubledamage_fp_reject|" + rejectReason + "|" + detail, nLog.Type.Warn);
				return;
			}
			int value = player.Value;
			lock (DoubleDamageKickCooldownLock)
			{
				if (!LastDoubleDamageKickAtByPlayerId.TryGetValue(value, out var value2) || !((DateTime.Now - value2).TotalMilliseconds < 8000.0))
				{
					LastDoubleDamageKickAtByPlayerId[value] = DateTime.Now;
					AnticheatTac.Bootstrap();
					TacRules.TryHandleConfigured(player, "doubledamage", detail, "server");
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("Detected: " + ex.ToString());
		}
	}

	[CustomEvent("server.anticheat.samebone")]
	public static void SameboneDetected(ExtPlayer player, int targetRemoteId, int boneIndex)
	{
		if (!InboundArgs.server_anticheat_sameboneArgs.TryParse(new object[2] { targetRemoteId, boneIndex }, out var dto, out var _))
		{
			return;
		}
		targetRemoteId = dto.A0;
		boneIndex = dto.A1;
		try
		{
			if (!(player == null) && !AnticheatTac.ShouldSkipAdminDetect(player) && player.GetCharacterData() != null)
			{
				string meta = $"crossPlayerSameBone targetRemote={targetRemoteId} bone={boneIndex}";
				AnticheatTac.Bootstrap();
				TacRules.TryHandleConfigured(player, "samebone", meta, "server");
			}
		}
		catch (Exception ex)
		{
			Log.Write("SameboneDetected: " + ex.ToString());
		}
	}
}
