using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using GTANetworkAPI;
using NeptuneEvo.Accounts;
using NeptuneEvo.Accounts.Models;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Events;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Utils;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Redage.SDK;

namespace NeptuneEvo.Anticheat;

public class AnticheatTac : Script
{
	private static readonly nLog Log = new nLog("Anticheat.Tac");

	private static readonly ConcurrentDictionary<string, DateTime> LastByKey = new ConcurrentDictionary<string, DateTime>();

	private static readonly ConcurrentDictionary<int, List<DateTime>> ClientReportTimes = new ConcurrentDictionary<int, List<DateTime>>();

	private static readonly HashSet<string> AllowedReasons = new HashSet<string>
	{
		"footTeleport", "footTeleportFar", "vehicleTeleport", "vehicleTeleportFar", "noclip", "noclipv2", "ripping", "aim", "useBlacklistWeapon", "weaponMismatch",
		"fastShots", "blockEvent", "skinChanger", "work", "suspiciousKeys", "tacAfk", "rpcFail", "reloadCheat", "carFly", "speedHack",
		"wallShoot", "ammoFlush", "godmode", "armorCheat", "healCheat", "godmodeRemote", "reportFlood"
	};

	private static int _bootstrapped;

	private static readonly int[] DefaultWeaponBlacklist = new int[13]
	{
		1119849093, -1312131151, -1355376991, 1198256469, 1834241177, -1238556825, -1568386805, 2138347493, 1672152130, 1305664598,
		1813897027, 741814745, 1752584910
	};

	private const double CarFlyMinHagM = 10.0;

	private const int LethalPersistSkipMaxHp = 15;

	public static bool IsDevServer => Main.ServerNumber == 0;

	public static string ReasonToRu(string reason)
	{
		if (string.IsNullOrEmpty(reason))
		{
			return reason ?? "";
		}
		AnticheatRule anticheatRule = TacRules.Get(reason);
		if (anticheatRule != null && !string.IsNullOrEmpty(anticheatRule.Name))
		{
			return anticheatRule.Name;
		}
		return reason;
	}

	public static bool IsPlayerAdmin(ExtPlayer player)
	{
		CharacterData characterData = player?.GetCharacterData();
		if (characterData != null)
		{
			return characterData.AdminLVL > 0;
		}
		return false;
	}

	public static bool ShouldSkipAdminDetect(ExtPlayer player)
	{
		if (IsPlayerAdmin(player))
		{
			return !IsDevServer;
		}
		return false;
	}

	public static void SoftenAdminPunish(ExtPlayer player, TacRuleDecision decision)
	{
		if (decision != null && IsPlayerAdmin(player))
		{
			string text = decision.Action ?? "off";
			if (!(text != "kick") || !(text != "hardban"))
			{
				decision.Action = "adm_chat";
				decision.ActionRule = (string.IsNullOrEmpty(decision.ActionRule) ? "adminNoPunish" : (decision.ActionRule + ":adminNoPunish"));
			}
		}
	}

	public static void Bootstrap()
	{
		if (Interlocked.Exchange(ref _bootstrapped, 1) == 1)
		{
			return;
		}
		try
		{
			TacRules.Load();
			TacLog.Start();
			Log.Write("TAC backend bootstrapped");
		}
		catch (Exception arg)
		{
			Log.Write($"Bootstrap Exception: {arg}");
		}
	}

	public static void NotifyAdminsIfDev(string message)
	{
		try
		{
			if (IsDevServer && !string.IsNullOrEmpty(message))
			{
				Trigger.SendToAdmins(5, message, 0);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"NotifyAdminsIfDev Exception: {arg}");
		}
	}

	public static void LogDetect(ExtPlayer player, string reason, string? meta = null)
	{
		LogDetect(player, reason, meta ?? "", "server");
	}

	public static void LogDetect(ExtPlayer player, string reason, string meta, string source)
	{
		if (!Trigger.IsOnMainThread)
		{
			Trigger.SetMainTask(() =>
			{
				LogDetect(player, reason, meta, source);
			}, "LogDetect", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\AnticheatEternal\\AnticheatTac.cs", 132);
			return;
		}
		try
		{
			Bootstrap();
			if (!(player == null) && player.Exists)
			{
				reason = reason ?? "";
				if (reason.Length != 0 && !string.Equals(reason, "blockEvent", StringComparison.Ordinal) && AllowedReasons.Contains(reason))
				{
					ProcessDetect(player, reason, meta ?? "", source ?? "server", skipLogCooldown: false);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"LogDetect Exception: {arg}");
		}
	}

	private static void ProcessDetect(ExtPlayer player, string reason, string meta, string source, bool skipLogCooldown)
	{
		if (player == null || !player.Exists || ShouldSkipAdminDetect(player))
		{
			return;
		}
		CharacterData characterData = player.GetCharacterData();
		meta = meta ?? "";
		meta = meta.Trim();
		reason = TacRules.RemapReason(reason, meta);
		if (string.Equals(reason, "blockEvent", StringComparison.Ordinal))
		{
			return;
		}
		bool flag = string.Equals(reason, "suspiciousKeys", StringComparison.Ordinal);
		if (flag)
		{
			if (!TacRules.TryFilterSuspiciousKeysCooldown(characterData?.UUID ?? player.Value, ref meta, CommandsAccess.CanUseCmdByLvl(characterData?.AdminLVL ?? 0, "tpc")))
			{
				return;
			}
		}
		else if (meta.Length > 0)
		{
			meta = Main.BlockSymbols(meta);
			if (meta.Length > 400)
			{
				meta = meta.Substring(0, 400);
			}
		}
		if ((AllowedReasons.Contains(reason) || TacRules.Get(reason) != null) && (flag || skipLogCooldown || AllowReport(player.Value, reason)))
		{
			TacRuleDecision tacRuleDecision = TacRules.Evaluate(characterData?.UUID ?? (-1), reason, source ?? "server");
			if (tacRuleDecision.Enabled)
			{
				SoftenAdminPunish(player, tacRuleDecision);
				TacRules.PersistDetect(player, reason, meta, source ?? "server", tacRuleDecision);
				TacRules.Execute(player, tacRuleDecision, meta);
			}
		}
	}

	private static int CooldownSecFor(string reason)
	{
		return TacRules.CooldownSecFor(reason);
	}

	public static bool TryAllowDetect(int playerValue, string reason)
	{
		int num = CooldownSecFor(reason);
		if (num < 1)
		{
			num = 1;
		}
		string key = string.Format("{0}\0{1}", playerValue, reason ?? "");
		DateTime nowMsk = ServerTime.NowMsk;
		if (LastByKey.TryGetValue(key, out var value) && (nowMsk - value).TotalSeconds < (double)num)
		{
			return false;
		}
		return true;
	}

	private static void PruneLast()
	{
		if (LastByKey.Count < 6000)
		{
			return;
		}
		DateTime value = ServerTime.NowMsk;
		DateTime dateTime = value.AddHours(-2.0);
		KeyValuePair<string, DateTime>[] array = LastByKey.ToArray();
		for (int i = 0; i < array.Length; i++)
		{
			KeyValuePair<string, DateTime> keyValuePair = array[i];
			if (keyValuePair.Value < dateTime)
			{
				LastByKey.TryRemove(keyValuePair.Key, out value);
			}
		}
	}

	private static bool AllowReport(int playerValue, string reason)
	{
		if (!TryAllowDetect(playerValue, reason))
		{
			return false;
		}
		LastByKey[string.Format("{0}\0{1}", playerValue, reason ?? "")] = ServerTime.NowMsk;
		PruneLast();
		return true;
	}

	private static bool CheckClientFlood(ExtPlayer player, out bool floodedNow)
	{
		floodedNow = false;
		int num = TacRules.ClientReportsPerMinuteValue;
		if (num < 5)
		{
			num = 5;
		}
		List<DateTime> orAdd = ClientReportTimes.GetOrAdd(player.Value, (int _) => new List<DateTime>());
		DateTime nowMsk = ServerTime.NowMsk;
		DateTime cutoff = nowMsk.AddMinutes(-1.0);
		lock (orAdd)
		{
			orAdd.RemoveAll((DateTime t) => t < cutoff);
			orAdd.Add(nowMsk);
			if (orAdd.Count > num)
			{
				floodedNow = true;
				return false;
			}
		}
		return true;
	}

	public static void WritePlayerLine(ExtPlayer player, string reason, string meta, string source, string action, string? ctx = null)
	{
		try
		{
			if (!(player == null) && player.Exists)
			{
				CharacterData? characterData = player.GetCharacterData();
				AccountData? accountData = player.GetAccountData();
				SessionData sessionData = player.GetSessionData();
				string text = player.Name?.Replace("_", " ") ?? "Unknown";
				string text2 = accountData?.Login ?? "N/A";
				string text3 = sessionData?.Address ?? player.Address ?? "N/A";
				int num = characterData?.UUID ?? (-1);
				meta = TacContext.Truncate(meta ?? "", 500);
				string text4 = (string.IsNullOrEmpty(ctx) ? "" : (" ctx=" + TacContext.Truncate(ctx, 280)));
				string text5 = (string.IsNullOrEmpty(source) ? "" : (" src=" + source));
				string text6 = (string.IsNullOrEmpty(action) ? "" : (" action=" + action));
				TacLog.Write($"[TAC] {text} id={player.Value} uuid={num} login={text2} ip={text3} reason={reason}{text5}{text6} meta={meta}{text4}");
			}
		}
		catch (Exception arg)
		{
			Log.Write($"WritePlayerLine Exception: {arg}");
		}
	}

	public static void SetTacArmUntilShared(ExtPlayer player, int ms)
	{
		try
		{
			if (!(player == null) && player.Exists)
			{
				if (ms < 0)
				{
					ms = 0;
				}
				if (ms > 60000)
				{
					ms = 60000;
				}
				long num = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + ms;
				long sharedData = Main.GetSharedData(player, "TAC_ARM_UNTIL", 0L);
				if (sharedData > num)
				{
					num = sharedData;
				}
				player.SetSharedData("TAC_ARM_UNTIL", num);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"SetTacArmUntilShared Exception: {arg}");
		}
	}

	public static void NotifyMarkLegit(ExtPlayer player, int ms = 5000)
	{
		try
		{
			if (player == null || !player.Exists)
			{
				return;
			}
			if (ms < 0)
			{
				ms = 0;
			}
			if (ms > 60000)
			{
				ms = 60000;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null)
			{
				DateTime dateTime = ServerTime.NowMsk.AddMilliseconds(ms);
				if (dateTime > sessionData.TeleportLegitUntilMsk)
				{
					sessionData.TeleportLegitUntilMsk = dateTime;
				}
			}
			SetTacArmUntilShared(player, ms);
			ClientEvents.client_anticheat_tac_markLegit(player, ms);
		}
		catch (Exception arg)
		{
			Log.Write($"NotifyMarkLegit Exception: {arg}");
		}
	}

	public static void NotifyIsArmor(ExtPlayer player, bool hasArmor)
	{
		try
		{
			if (!(player == null) && player.Exists)
			{
				int num = 0;
				try
				{
					num = player.Armor;
				}
				catch
				{
					num = 0;
				}
				NotifyIsArmor(player, hasArmor, num);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"NotifyIsArmor Exception: {arg}");
		}
	}

	public static void NotifyIsArmor(ExtPlayer player, bool hasArmor, int armor)
	{
		try
		{
			if (!(player == null) && player.Exists)
			{
				if (armor < 0)
				{
					armor = 0;
				}
				if (armor > 100)
				{
					armor = 100;
				}
				ClientEvents.client_isArmor(player, hasArmor, armor);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"NotifyIsArmor Exception: {arg}");
		}
	}

	public static bool HasEquippedBodyArmor(ExtPlayer player)
	{
		try
		{
			if (player == null || !player.Exists)
			{
				return false;
			}
			return BodyArmorCatalog.IsBodyArmor(NeptuneEvo.Chars.Repository.GetItemData(player, "accessories", 7).ItemId);
		}
		catch
		{
			return false;
		}
	}

	public static void NotifyVitalSync(ExtPlayer player)
	{
		try
		{
			if (!(player == null) && player.Exists)
			{
				int num = 100;
				int num2 = 0;
				try
				{
					num = player.Health;
				}
				catch
				{
					num = 100;
				}
				try
				{
					num2 = player.Armor;
				}
				catch
				{
					num2 = 0;
				}
				bool value = HasEquippedBodyArmor(player) && num2 > 0;
				NotifyVitalSync(player, num, num2, value);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"NotifyVitalSync Exception: {arg}");
		}
	}

	public static void NotifyVitalSync(ExtPlayer player, int health, int armor, bool? hasArmor = null)
	{
		try
		{
			if (!(player == null) && player.Exists)
			{
				if (health < 0)
				{
					health = 0;
				}
				if (health > 100)
				{
					health = 100;
				}
				if (armor < 0)
				{
					armor = 0;
				}
				if (armor > 100)
				{
					armor = 100;
				}
				bool value = hasArmor ?? (HasEquippedBodyArmor(player) && armor > 0);
				ClientEvents.client_anticheat_tac_vitalSync(player, health, armor, value);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"NotifyVitalSync Exception: {arg}");
		}
	}

	public static void SetPlayerHealth(ExtPlayer player, int health)
	{
		try
		{
			if (player == null || !player.Exists)
			{
				return;
			}
			if (health < 0)
			{
				health = 0;
			}
			if (health > 100)
			{
				health = 100;
			}
			NAPI.Player.SetPlayerHealth(player, health);
			if (health > 0)
			{
				try
				{
					int health2 = player.Health;
					if (health2 > health)
					{
						health = ((health2 > 100) ? 100 : health2);
					}
				}
				catch
				{
				}
			}
			int num = 0;
			try
			{
				num = player.Armor;
			}
			catch
			{
				num = 0;
			}
			bool value = HasEquippedBodyArmor(player) && num > 0;
			NotifyVitalSync(player, health, num, value);
		}
		catch (Exception arg)
		{
			Log.Write($"SetPlayerHealth Exception: {arg}");
		}
	}

	public static void AddPlayerHealth(ExtPlayer player, int delta)
	{
		try
		{
			if (!(player == null) && player.Exists)
			{
				int num = 100;
				try
				{
					num = player.Health;
				}
				catch
				{
					num = 100;
				}
				if (num < 0)
				{
					num = 0;
				}
				if (num > 100)
				{
					num = 100;
				}
				SetPlayerHealth(player, num + delta);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"AddPlayerHealth Exception: {arg}");
		}
	}

	public static void SetPlayerArmor(ExtPlayer player, int armor)
	{
		if (!Trigger.IsOnMainThread)
		{
			Trigger.SetMainTask(() =>
			{
				SetPlayerArmor(player, armor);
			}, "SetPlayerArmor", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\AnticheatEternal\\AnticheatTac.cs", 468);
			return;
		}
		try
		{
			if (player == null || !player.Exists)
			{
				return;
			}
			if (armor < 0)
			{
				armor = 0;
			}
			if (armor > 100)
			{
				armor = 100;
			}
			player.Armor = armor;
			try
			{
				int armor2 = player.Armor;
				if (armor == 0)
				{
					armor = 0;
				}
				else if (armor2 > armor)
				{
					armor = ((armor2 > 100) ? 100 : armor2);
				}
			}
			catch
			{
			}
			int num = 100;
			try
			{
				num = player.Health;
			}
			catch
			{
				num = 100;
			}
			bool flag = HasEquippedBodyArmor(player) && armor > 0;
			NotifyIsArmor(player, flag, armor);
			NotifyVitalSync(player, num, armor, flag);
		}
		catch (Exception arg)
		{
			Log.Write($"SetPlayerArmor Exception: {arg}");
		}
	}

	public static void AddPlayerArmor(ExtPlayer player, int delta)
	{
		try
		{
			if (!(player == null) && player.Exists)
			{
				int num = 0;
				try
				{
					num = player.Armor;
				}
				catch
				{
					num = 0;
				}
				if (num < 0)
				{
					num = 0;
				}
				if (num > 100)
				{
					num = 100;
				}
				SetPlayerArmor(player, num + delta);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"AddPlayerArmor Exception: {arg}");
		}
	}

	public static void SyncExpectedSkin(ExtPlayer player)
	{
		try
		{
			if (player == null || !player.Exists)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			uint model = (characterData.Gender ? 1885233650u : 2627665880u);
			try
			{
				if (player.Model != 0)
				{
					model = player.Model;
				}
			}
			catch
			{
			}
			SyncExpectedSkin(player, model);
		}
		catch (Exception arg)
		{
			Log.Write($"SyncExpectedSkin Exception: {arg}");
		}
	}

	public static void SyncExpectedSkin(ExtPlayer player, uint model)
	{
		try
		{
			if (!(player == null) && player.Exists)
			{
				ClientEvents.client_anticheat_tac_skinExpected(player, model.ToString());
			}
		}
		catch (Exception arg)
		{
			Log.Write($"SyncExpectedSkin model Exception: {arg}");
		}
	}

	public static void SyncWeaponBlacklist(ExtPlayer player)
	{
		try
		{
			if (!(player == null) && player.Exists)
			{
				string a = JsonConvert.SerializeObject(DefaultWeaponBlacklist);
				ClientEvents.client_anticheat_tac_weaponBlacklist(player, a);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"SyncWeaponBlacklist Exception: {arg}");
		}
	}

	[CustomEvent("cutsceneEnded")]
	public static void CutsceneEnded(ExtPlayer player)
	{
		try
		{
			if (!(player == null) && player.Exists)
			{
				ClientEvents.client_anticheat_tac_markLegit(player);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"CutsceneEnded Exception: {arg}");
		}
	}

	public static void SyncOnCharacterReady(ExtPlayer player)
	{
		try
		{
			Bootstrap();
			if (!(player == null) && player.Exists)
			{
				SyncExpectedSkin(player);
				SyncWeaponBlacklist(player);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"SyncOnCharacterReady Exception: {arg}");
		}
	}

	[CustomEvent("server.anticheat.tac")]
	public static void TacReport(ExtPlayer player, string reason, string? jsonMeta = null)
	{
		if (!InboundArgs.server_anticheat_tacArgs.TryParse(new object[2]
		{
			reason,
			jsonMeta ?? ""
		}, out var dto, out var _))
		{
			return;
		}
		reason = dto.A0 ?? "";
		jsonMeta = dto.A1;
		try
		{
			Bootstrap();
			if (player == null || !player.Exists)
			{
				return;
			}
			reason = reason ?? "";
			if (reason.Length == 0 || reason.Length > 64 || string.Equals(reason, "blockEvent", StringComparison.Ordinal) || !AllowedReasons.Contains(reason) || ShouldSkipAdminDetect(player))
			{
				return;
			}
			if (!CheckClientFlood(player, out var floodedNow))
			{
				if (floodedNow && AllowReport(player.Value, "reportFlood"))
				{
					ProcessDetect(player, "reportFlood", "{\"orig\":\"" + reason + "\"}", "client", skipLogCooldown: true);
				}
				return;
			}
			jsonMeta = jsonMeta ?? "";
			jsonMeta = jsonMeta.Trim();
			if (jsonMeta == "undefined" || jsonMeta == "null")
			{
				jsonMeta = "";
			}
			if (reason == "godmodeRemote")
			{
				if (jsonMeta.Length > 0)
				{
					jsonMeta = Main.BlockSymbols(jsonMeta);
					if (jsonMeta.Length > 400)
					{
						jsonMeta = jsonMeta.Substring(0, 400);
					}
				}
				HandleGodmodeRemoteReport(player, jsonMeta);
			}
			else if (!(reason == "carFly") || TryAcceptCarFlyClientMeta(jsonMeta))
			{
				ProcessDetect(player, reason, jsonMeta, "client", skipLogCooldown: false);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"TacReport Exception: {arg}");
		}
	}

	private static bool TryAcceptCarFlyClientMeta(string jsonMeta)
	{
		if (!JsonText.TryParseObject(jsonMeta, out JObject obj) || obj == null)
		{
			return false;
		}
		bool? flag = null;
		JToken jToken = obj["hagKnown"];
		if (jToken != null)
		{
			if (jToken.Type == JTokenType.Boolean)
			{
				flag = jToken.Value<bool>();
			}
			else if (jToken.Type == JTokenType.Integer)
			{
				flag = jToken.Value<int>() != 0;
			}
		}
		if (flag == false)
		{
			return false;
		}
		double? num = TryReadMetaDouble(obj, "hag");
		if (!num.HasValue || num.Value < 10.0)
		{
			return false;
		}
		return true;
	}

	private static double? TryReadMetaDouble(JObject obj, string key)
	{
		if (obj == null || string.IsNullOrEmpty(key))
		{
			return null;
		}
		JToken jToken = obj[key];
		if (jToken == null || jToken.Type == JTokenType.Null)
		{
			return null;
		}
		if (jToken.Type == JTokenType.Float || jToken.Type == JTokenType.Integer)
		{
			return jToken.Value<double>();
		}
		if (jToken.Type == JTokenType.String && double.TryParse(jToken.Value<string>(), NumberStyles.Float, CultureInfo.InvariantCulture, out var result))
		{
			return result;
		}
		return null;
	}

	private static void HandleGodmodeRemoteReport(ExtPlayer reporter, string jsonMeta)
	{
		try
		{
			if (reporter == null || !reporter.Exists)
			{
				return;
			}
			int num = -1;
			int num2 = -1;
			if (!JsonText.TryParseObject(jsonMeta, out JObject obj) || obj == null)
			{
				return;
			}
			JToken jToken = obj["target"];
			JToken jToken2 = obj["hp"];
			if (jToken != null)
			{
				num = jToken.Value<int>();
			}
			if (jToken2 != null)
			{
				num2 = jToken2.Value<int>();
			}
			if (num < 0 || num == reporter.Value)
			{
				return;
			}
			ExtPlayer playerByID = Main.GetPlayerByID(num);
			if (playerByID == null || !playerByID.Exists || ShouldSkipAdminDetect(playerByID))
			{
				return;
			}
			SessionData sessionData = playerByID.GetSessionData();
			if (sessionData != null && !sessionData.DeathData.IsDying && !sessionData.DeathData.InDeath && !Airsoft.IsAirsoftWaitingRespawn(playerByID))
			{
				SessionData sessionData2 = reporter.GetSessionData();
				if (sessionData2 != null && !((DateTime.Now - sessionData2.LastShootTime).TotalSeconds > 8.0) && !(reporter.Position.DistanceTo(playerByID.Position) > 120f) && AllowReport(playerByID.Value, "godmode"))
				{
					string meta = $"{{\"src\":\"remote\",\"reporter\":{reporter.Value},\"hp\":{num2},\"srvHp\":{playerByID.Health}}}";
					ProcessDetect(playerByID, "godmode", meta, "client", skipLogCooldown: true);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"HandleGodmodeRemoteReport Exception: {arg}");
		}
	}

	public static void ScheduleLethalGodmodeCheck(ExtPlayer attacker, ExtPlayer target)
	{
		try
		{
			if (attacker == null || target == null || !attacker.Exists || !target.Exists)
			{
				return;
			}
			int attackerId = attacker.Value;
			int targetId = target.Value;
			SessionData sessionData = target.GetSessionData();
			int targetGen = sessionData?.SessionGeneration ?? 0;
			bool targetRequireGen = sessionData != null;
			Timers.StartOnce(900, () =>
			{
				Trigger.SetMainTask(() =>
				{
					try
					{
						if (Trigger.TryResolvePlayer(targetId, targetGen, targetRequireGen, out ExtPlayer player))
						{
							SessionData sessionData2 = player.GetSessionData();
							if (sessionData2 != null && !sessionData2.DeathData.IsDying && !sessionData2.DeathData.InDeath && !Airsoft.IsAirsoftWaitingRespawn(player) && !ShouldSkipAdminDetect(player) && player.Health > 15 && AllowReport(player.Value, "godmode"))
							{
								ProcessDetect(player, "godmode", $"{{\"src\":\"lethalPersist\",\"attacker\":{attackerId},\"srvHp\":{player.Health}}}", "server", skipLogCooldown: true);
							}
						}
					}
					catch (Exception arg2)
					{
						Log.Write($"ScheduleLethalGodmodeCheck Task Exception: {arg2}");
					}
				}, "ScheduleLethalGodmodeCheck", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\AnticheatEternal\\AnticheatTac.cs", 748);
			}, isnapitask: true, "ScheduleLethalGodmodeCheck", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\AnticheatEternal\\AnticheatTac.cs", 748);
		}
		catch (Exception arg)
		{
			Log.Write($"ScheduleLethalGodmodeCheck Exception: {arg}");
		}
	}

	[Command("acdebug")]
	public static void CMD_AcDebug(ExtPlayer player)
	{
		try
		{
			if (!(player == null))
			{
				CharacterData characterData = player.GetCharacterData();
				if (characterData == null || characterData.AdminLVL <= 0)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно прав.", 3000);
					return;
				}
				ClientEvents.client_anticheat_tac_debugToggle(player);
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "TAC acDebug переключён.", 3000);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"CMD_AcDebug Exception: {arg}");
		}
	}

	[Command("acreload")]
	public static void CMD_AcReload(ExtPlayer player)
	{
		try
		{
			if (!(player == null) && CommandsAccess.CanUseCmd(player, "acreload"))
			{
				Bootstrap();
				string text = TacRules.Reload();
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, text, 5000);
				Trigger.SendChatMessage(player, "~o~[TAC] " + text);
				PushRulesToClient(player);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"CMD_AcReload Exception: {arg}");
		}
	}

	[Command("acrules")]
	public static void CMD_AcRules(ExtPlayer player)
	{
		try
		{
			if (!(player == null) && CommandsAccess.CanUseCmd(player, "acrules"))
			{
				Bootstrap();
				PushRulesToClient(player);
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, $"Правила античита: {TacRules.Snapshot().Count}", 3000);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"CMD_AcRules Exception: {arg}");
		}
	}

	[Command("acruleset")]
	public static void CMD_AcRuleSet(ExtPlayer player, string reason, string statusRaw, string action, int paramDays = 30, int strikes = 1, int windowMinutes = 0, string escalateAction = "off", int escalateStrikes = 0, int escalateWindow = 0, int escalateDays = 30)
	{
		try
		{
			if (!(player == null))
			{
				bool status = statusRaw == "1" || string.Equals(statusRaw, "on", StringComparison.OrdinalIgnoreCase) || string.Equals(statusRaw, "true", StringComparison.OrdinalIgnoreCase);
				if (!TryApplyAcRuleSave(player, reason, status, action, paramDays, strikes, windowMinutes, escalateAction, escalateStrikes, escalateWindow, escalateDays, out AnticheatRule saved, out string error))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, error ?? "save fail", 4000);
				}
				else
				{
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Сохранено #{saved.Code} {reason}", 3000);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"CMD_AcRuleSet Exception: {arg}");
		}
	}

	public static void PushRulesToClient(ExtPlayer player)
	{
		if (!(player == null) && player.Exists)
		{
			ClientEvents.client_admin_acRules(player, TacRules.ToJsonSnapshot());
		}
	}

	private static void SendAcRuleSaveResult(ExtPlayer player, bool ok, string message)
	{
		if (!(player == null) && player.Exists)
		{
			Trigger.ClientEvent(player, "client.admin.acRuleSaveResult", ok, message ?? "");
		}
	}

	private static bool TryApplyAcRuleSave(ExtPlayer player, string reason, bool status, string action, int paramDays, int strikes, int windowMinutes, string escalateAction, int escalateStrikes, int escalateWindow, int escalateDays, out AnticheatRule? saved, out string? error)
	{
		saved = null;
		error = null;
		if (player == null || !player.Exists)
		{
			error = "no player";
			return false;
		}
		if (!CommandsAccess.CanUseCmd(player, "acruleset"))
		{
			error = "no access";
			return false;
		}
		Bootstrap();
		AnticheatRule anticheatRule = TacRules.Get(reason);
		if (anticheatRule == null)
		{
			error = "reason не найден";
			return false;
		}
		anticheatRule.Status = status;
		anticheatRule.Action = action;
		anticheatRule.ParamDays = paramDays;
		anticheatRule.Strikes = strikes;
		anticheatRule.WindowMinutes = windowMinutes;
		anticheatRule.EscalateAction = escalateAction;
		anticheatRule.EscalateStrikes = escalateStrikes;
		anticheatRule.EscalateWindowMinutes = escalateWindow;
		anticheatRule.EscalateParamDays = escalateDays;
		if (!TacRules.SaveRule(anticheatRule, player.Name, out string error2))
		{
			error = error2 ?? "save fail";
			return false;
		}
		saved = anticheatRule;
		PushRulesToClient(player);
		return true;
	}

	[CustomEvent("server.admin.acRuleSave")]
	public static void OnAdminAcRuleSave(ExtPlayer player, string payloadJson)
	{
		try
		{
			if (!InboundArgs.server_admin_acRuleSaveArgs.TryParse(new object[1] { payloadJson }, out var dto, out var _))
			{
				SendAcRuleSaveResult(player, ok: false, "bad payload");
				return;
			}
			string text = dto.A0?.ToString();
			if (string.IsNullOrWhiteSpace(text))
			{
				SendAcRuleSaveResult(player, ok: false, "empty payload");
				return;
			}
			JObject jObject;
			try
			{
				jObject = JObject.Parse(text);
			}
			catch
			{
				SendAcRuleSaveResult(player, ok: false, "invalid json");
				return;
			}
			string text2 = jObject.Value<string>("reason");
			if (string.IsNullOrWhiteSpace(text2))
			{
				SendAcRuleSaveResult(player, ok: false, "reason missing");
				return;
			}
			bool valueOrDefault = jObject.Value<bool?>("status") == true;
			string action = jObject.Value<string>("action") ?? "off";
			int paramDays = jObject.Value<int?>("paramDays") ?? 30;
			int strikes = jObject.Value<int?>("strikes") ?? 1;
			int valueOrDefault2 = jObject.Value<int?>("windowMinutes").GetValueOrDefault();
			string escalateAction = jObject.Value<string>("escalateAction") ?? "off";
			int valueOrDefault3 = jObject.Value<int?>("escalateStrikes").GetValueOrDefault();
			int valueOrDefault4 = jObject.Value<int?>("escalateWindowMinutes").GetValueOrDefault();
			int escalateDays = jObject.Value<int?>("escalateParamDays") ?? 30;
			if (!TryApplyAcRuleSave(player, text2, valueOrDefault, action, paramDays, strikes, valueOrDefault2, escalateAction, valueOrDefault3, valueOrDefault4, escalateDays, out AnticheatRule saved, out string error2))
			{
				SendAcRuleSaveResult(player, ok: false, error2 ?? "save fail");
				return;
			}
			SendAcRuleSaveResult(player, ok: true, $"Сохранено #{saved.Code} {text2}");
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Сохранено #{saved.Code} {text2}", 3000);
		}
		catch (Exception arg)
		{
			Log.Write($"OnAdminAcRuleSave Exception: {arg}");
			SendAcRuleSaveResult(player, ok: false, "server error");
		}
	}
}
