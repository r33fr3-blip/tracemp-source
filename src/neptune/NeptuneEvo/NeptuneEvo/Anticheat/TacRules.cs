using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using MySqlConnector;
using NeptuneEvo.Accounts;
using NeptuneEvo.Accounts.Models;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Core;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Utils;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Redage.SDK;
using Redage.SDK.Models;

namespace NeptuneEvo.Anticheat;

public static class TacRules
{
	private static readonly nLog Log = new nLog("Anticheat.TacRules");

	private const int TeleportFarMeters = 500;

	private const int DefaultLogCooldownSec = 8;

	private const int ClientReportsPerMinute = 40;

	private const int SuspiciousKeyCooldownSec = 15;

	private static readonly object CacheLock = new object();

	private static Dictionary<string, AnticheatRule> _byReason = new Dictionary<string, AnticheatRule>(StringComparer.Ordinal);

	private static readonly ConcurrentDictionary<string, List<DateTime>> Strikes = new ConcurrentDictionary<string, List<DateTime>>();

	private static readonly ConcurrentDictionary<string, (DateTime At, string Source)> CrossSourceDedupe = new ConcurrentDictionary<string, (DateTime, string)>();

	private static readonly ConcurrentDictionary<string, DateTime> SuspiciousKeyLast = new ConcurrentDictionary<string, DateTime>();

	private static readonly Dictionary<string, string> TriageDescriptions = new Dictionary<string, string>(StringComparer.Ordinal)
	{
		["footTeleport"] = "Клиент/сервер: телепорт пешком <500м. Код: tac.js checkFootVehicleTeleport + TeleportDetectMonitor. FP: void/origin/vertical snap/EMS spawn (ShouldSuppressTeleportFp); серверный TP без ArmServerTeleport. База: adm_chat, escalate hardban×2/60m.",
		["footTeleportFar"] = "Телепорт пешком ≥500м (RemapReason). Обычно hardban. FP: серверный TP без ArmServerTeleport / race baseline до SetEntityPosition. meta dist + pos; сверить с админ/ивент телепортами.",
		["vehicleTeleport"] = "Телепорт в ТС <500м. Клиент tac.js + сервер TeleportDetect. По умолчанию часто off. FP: гараж/эвакуатор/вход в ТС. meta dist/pos/from.",
		["vehicleTeleportFar"] = "Телепорт в ТС ≥500м. hardban. FP: серверный варп ТС без markLegit. meta dist + ctx veh/pos.",
		["noclip"] = "Noclip: высота над землёй (клиент checkNoclip / сервер soft). FP: лифты, мосты, cutscene, markLegit. meta + ctx dim; escalate×3/60m.",
		["noclipv2"] = "Пеший noclip v2: hag 10–35 м над поверхностью под педом (checkNoclipV2), 16 тиков. Выше 35 м — noclip. Сброс: grace, падение, коллизия не загружена, луч ближе 3.25 м. meta hag.",
		["ripping"] = "Срыв координат: сумма |Δ| history≥порог (every2Sec ripping). FP: серверный TP без grace/markLegit. meta: cord/diff/pos/dim/graceMsLeft + ctx. escalate×3.",
		["aim"] = "Silent aim: угол камеры vs bone hit. Обычно off. meta aims series. Не путать с hitbox/samebone.",
		["useBlacklistWeapon"] = "Чёрный список оружия (minigun/RPG/…). Клиент gate/shot/strip → hardban. meta: src=gate|shot|strip, givenWeapon, currentWeapon. Проверь выдачу оружия сервером vs spoof.",
		["weaponMismatch"] = "Нативное оружие педа ≠ выданному (без blacklist). meta src/given/current. FP: strip race, pseudo-weapon, stripGrace, vehicle-weapon / water cannon firetruk. escalate×5.",
		["fastShots"] = "Слишком частые выстрелы stungun (<stunMinInterval). Обычно off. meta hash timing.",
		["blockEvent"] = "RETIRED: был FP на cuff/demorgan (флаг toggletp=true). Эмит удалён; ProcessDetect silent drop.",
		["skinChanger"] = "Модель педа ≠ skinExpected с сервера. Обычно off. FP: смена одежды/кастомизация без sync. meta model/expected.",
		["work"] = "Слишком быстрый прогресс работы (Jobs/Shaxta). Обычно off. Серверный reason #112.",
		["suspiciousKeys"] = "Подозрительные клавиши INSERT/HOME/END/DELETE/F4/… (сразу, КД 15с на клавишу). adm_chat шум — не бан. meta count/keys в логах. Легитимные бинды возможны.",
		["tacAfk"] = "AFK: долгое отсутствие движения (antiAfk). Обычно off. meta minutes.",
		["rpcFail"] = "Сбой отправки TAC RPC / secret code. Обычно off. meta failedReason/err.",
		["reloadCheat"] = "Стрельба сверх магазина без reload. Обычно off. meta clip/shots. FP: ammo sync lag.",
		["carFly"] = "Carfly: высота над землёй / groundDelta (checkCarFly). FP: рампы, мосты, hagKnown=0 при byGz. meta: hag/byGz/byHag/consec/wheels/detail + ctx veh. escalate.",
		["speedHack"] = "Скорость ТС выше порога (speedHackKmh). Обычно off. meta kmh. FP: падение/буст скриптов.",
		["wallShoot"] = "Односторонний wallShoot (не correlated). Обычно off. Канал wallShoot.js → ClientReports.",
		["ammoFlush"] = "Аномальный ammo flush / отклонение патронов (CustomDamage reject). meta + серверный путь. FP: re-give оружия.",
		["godmode"] = "Локальный/lethal godmode. hardban. FP: admingm, death, safezone, cutscene; hpLock: armor absorb/resist (expect только от healthLost после applyBoneDamage), slack/hits. meta hpLock hp/expectMax/healthLost/arm/ageMs/slack — не путать с healCheat.",
		["armorCheat"] = "Чит брони: orphan (броня без isArmor) или bump выше expected. FP: unequip race; stale re-read fixed via explicit vitalSync/isArmor payload. meta src/arm/expected/syncAgeMs/isArmor + ctx arm.",
		["healCheat"] = "Чит HP: bump выше healthExpected вне vitalSync grace. FP: exit safezone (expected stale) + setHealth scale; хил без SetPlayerHealth. meta src/hp/expected/syncAgeMs + ctx hp.",
		["godmodeRemote"] = "Репорт чужого godmode (godmodeRemote→remap). Обычно off. meta target/hp.",
		["reportFlood"] = "Флуд client TAC-репортов (>40/мин). Обычно off. Смотри src=client flood.",
		["eventsCall"] = "server.events.detected — bypass call:. HitBox/events. Обычно off. meta event dump.",
		["eventsCallRemote"] = "server.events.detected — bypass callRemote:. Обычно off.",
		["eventsChange"] = "server.events.detected — подмена mp._events. Обычно off.",
		["eventsGeneric"] = "server.events.detected — прочее. Обычно off.",
		["cefUrl"] = "CEF URL injection вне allowlist. Обычно off. cefBrowserAllowlist.js.",
		["cefInline"] = "CEF inline script injection. Обычно off.",
		["wallShootCorrelated"] = "WallShoot подтверждён с двух сторон (correlated). Обычно off. AnticheatClientReports.",
		["doubledamage"] = "DoubleDamage. FP: rapid_hit/sniper (IsRapidHitFalsePositive). Обычно off.",
		["samebone"] = "Серия попаданий в одну кость cross-player. Обычно off.",
		["hitbox"] = "Изменённые размеры hitbox педа. Обычно off. HitBox.cs.",
		["vehicleSlapper"] = "Vehicle slapper / sync чужих ТС. Обычно off. VehicleSlapperDetectMonitor."
	};

	public static int ClientReportsPerMinuteValue => 40;

	public static string TriageDescription(string reason)
	{
		if (string.IsNullOrEmpty(reason))
		{
			return "";
		}
		if (!TriageDescriptions.TryGetValue(reason, out string value))
		{
			return "";
		}
		return value;
	}

	public static string PublicCodeText(int code)
	{
		return $"TAC: Anticheat(#{code})";
	}

	private static string GetMainConnectionString()
	{
		MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
		return MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase);
	}

	public static void Load()
	{
		try
		{
			Dictionary<string, AnticheatRule> dictionary = LoadFromDbSync();
			if (dictionary.Count == 0)
			{
				Log.Write("anticheat_rules empty — apply migration anticheat_rules_2026.sql", nLog.Type.Warn);
			}
			lock (CacheLock)
			{
				_byReason = dictionary;
			}
			Log.Write($"Loaded anticheat_rules count={dictionary.Count}");
		}
		catch (Exception arg)
		{
			Log.Write($"Load Exception: {arg}");
		}
	}

	public static string Reload()
	{
		Load();
		lock (CacheLock)
		{
			return $"TAC rules reloaded. count={_byReason.Count}";
		}
	}

	public static IReadOnlyList<AnticheatRule> Snapshot()
	{
		lock (CacheLock)
		{
			return _byReason.Values.OrderBy((AnticheatRule r) => r.Code).Select(Clone).ToList();
		}
	}

	public static AnticheatRule? Get(string? reason)
	{
		if (string.IsNullOrEmpty(reason))
		{
			return null;
		}
		lock (CacheLock)
		{
			if (_byReason.TryGetValue(reason, out AnticheatRule value))
			{
				return Clone(value);
			}
		}
		return null;
	}

	public static bool IsEnabled(string reason)
	{
		return Get(reason)?.Status ?? false;
	}

	public static int CooldownSecFor(string reason)
	{
		return 8;
	}

	public static string RemapReason(string reason, string meta)
	{
		if (reason != "footTeleport" && reason != "vehicleTeleport")
		{
			return reason;
		}
		if (ParseDist(meta) >= 500)
		{
			if (!(reason == "footTeleport"))
			{
				return "vehicleTeleportFar";
			}
			return "footTeleportFar";
		}
		return reason;
	}

	public static TacRuleDecision Evaluate(int uuid, string reason, string source)
	{
		TacRuleDecision tacRuleDecision = new TacRuleDecision
		{
			Reason = (reason ?? "")
		};
		string reason2 = reason ?? "";
		AnticheatRule anticheatRule = Get(reason2);
		if (anticheatRule == null || !anticheatRule.Status)
		{
			tacRuleDecision.Enabled = false;
			tacRuleDecision.Action = "off";
			return tacRuleDecision;
		}
		tacRuleDecision.Enabled = true;
		tacRuleDecision.Code = anticheatRule.Code;
		if (IsCrossSourceDeduped(uuid, reason2, source))
		{
			tacRuleDecision.Deduped = true;
			tacRuleDecision.Action = "deduped";
			tacRuleDecision.ActionRule = "crossSource";
			return tacRuleDecision;
		}
		RememberCrossSource(uuid, reason2, source);
		int windowMinutes = Math.Max(anticheatRule.WindowMinutes, anticheatRule.EscalateWindowMinutes);
		int num = (tacRuleDecision.StrikeCount = AddStrike(uuid, reason2, windowMinutes));
		string text = "off";
		int num2 = ((anticheatRule.ParamDays > 0) ? anticheatRule.ParamDays : 30);
		string text2 = "log";
		if (anticheatRule.EscalateStrikes > 0 && !string.IsNullOrEmpty(anticheatRule.EscalateAction) && !string.Equals(anticheatRule.EscalateAction, "off", StringComparison.OrdinalIgnoreCase) && num >= anticheatRule.EscalateStrikes)
		{
			text = NormalizeAction(anticheatRule.EscalateAction);
			num2 = ((anticheatRule.EscalateParamDays > 0) ? anticheatRule.EscalateParamDays : num2);
			text2 = $"escalate:{num}/{anticheatRule.EscalateStrikes}";
		}
		else
		{
			int num3 = ((anticheatRule.Strikes < 1) ? 1 : anticheatRule.Strikes);
			if (num >= num3)
			{
				text = NormalizeAction(anticheatRule.Action);
				num2 = ((anticheatRule.ParamDays > 0) ? anticheatRule.ParamDays : 30);
				text2 = $"base:{num}/{num3}";
			}
			else
			{
				text = "off";
				text2 = $"pending:{num}/{num3}";
			}
		}
		tacRuleDecision.Action = text;
		tacRuleDecision.ParamDays = num2;
		tacRuleDecision.ActionRule = text2;
		return tacRuleDecision;
	}

	public static void Execute(ExtPlayer player, TacRuleDecision decision, string meta)
	{
		try
		{
			if (player == null || !player.Exists || decision == null || !decision.Enabled || decision.Deduped)
			{
				return;
			}
			switch (decision.Action ?? "off")
			{
			case "deduped":
				break;
			case "pending":
				break;
			case "adm_chat":
				if (string.Equals(decision.Reason, "suspiciousKeys", StringComparison.Ordinal))
				{
					List<string> list = FormatAdmChatSuspiciousKeys(player, meta, decision);
					if (list.Count != 0)
					{
						{
							foreach (string item in list)
							{
								Trigger.SendToAdmins(5, item, 0);
							}
							break;
						}
					}
					Trigger.SendToAdmins(5, FormatAdmChatSuspect(player, decision.Reason, decision, meta), 0);
				}
				else
				{
					Trigger.SendToAdmins(5, FormatAdmChatSuspect(player, decision.Reason, decision, meta), 0);
				}
				break;
			case "kick":
				ApplyKick(player, decision);
				break;
			case "hardban":
				HitBox.ApplyCoreTacHardBan(player, decision.Reason, (decision.Code > 0) ? decision.Code : 199, decision.Reason + " rule=" + decision.ActionRule + " meta=" + TacContext.Truncate(meta, 200), (decision.ParamDays > 0) ? decision.ParamDays : 30);
				break;
			}
		}
		catch (Exception arg)
		{
			Log.Write($"Execute Exception: {arg}");
		}
	}

	public static bool TryHandleConfigured(ExtPlayer player, string reason, string meta, string source)
	{
		try
		{
			BootstrapEnsure();
			if (player == null || !player.Exists)
			{
				return false;
			}
			if (AnticheatTac.ShouldSkipAdminDetect(player))
			{
				return true;
			}
			CharacterData characterData = player.GetCharacterData();
			reason = RemapReason(reason, meta);
			if (string.Equals(reason, "suspiciousKeys", StringComparison.Ordinal) && !TryFilterSuspiciousKeysCooldown(characterData?.UUID ?? player.Value, ref meta, CommandsAccess.CanUseCmdByLvl(characterData?.AdminLVL ?? 0, "tpc")))
			{
				return true;
			}
			TacRuleDecision tacRuleDecision = Evaluate(characterData?.UUID ?? (-1), reason, source ?? "server");
			if (!tacRuleDecision.Enabled)
			{
				return true;
			}
			AnticheatTac.SoftenAdminPunish(player, tacRuleDecision);
			PersistDetect(player, reason, meta, source ?? "server", tacRuleDecision);
			Execute(player, tacRuleDecision, meta);
			return true;
		}
		catch (Exception arg)
		{
			Log.Write($"TryHandleConfigured Exception: {arg}");
			return false;
		}
	}

	public static void PersistDetect(ExtPlayer player, string reason, string meta, string source, TacRuleDecision decision)
	{
		if (decision == null || decision.Deduped)
		{
			return;
		}
		string text = decision.Action ?? "off";
		if (text != "kick" && text != "hardban" && text != "adm_chat")
		{
			return;
		}
		string text2 = ((decision.Code > 0) ? $"#{decision.Code}" : reason);
		string text3 = $"{text2} [{source}] ->{text} s={decision.StrikeCount}";
		if (string.Equals(reason, "suspiciousKeys", StringComparison.Ordinal))
		{
			string text4 = FormatSuspiciousKeysMeta(meta);
			if (!string.IsNullOrEmpty(text4))
			{
				text3 = text3 + " " + text4;
			}
		}
		else if (IsTeleportReason(reason))
		{
			string text5 = FormatTeleportTriggerMeta(meta);
			if (!string.IsNullOrEmpty(text5))
			{
				text3 = text3 + " " + text5;
			}
		}
		text3 = TacContext.Truncate(text3, 128);
		AdminConsole.AntiCheatTriggerDatabaseOnly(player, text3);
		string ctx = TacContext.BuildServerCtx(player, decision);
		AnticheatTac.WritePlayerLine(player, reason + "/" + text2, meta, source, text, ctx);
	}

	private static bool IsTeleportReason(string reason)
	{
		switch (reason)
		{
		default:
			return reason == "vehicleTeleportFar";
		case "footTeleport":
		case "footTeleportFar":
		case "vehicleTeleport":
			return true;
		}
	}

	private static string FormatTeleportTriggerMeta(string meta)
	{
		if (string.IsNullOrEmpty(meta) || !JsonText.TryParseObject(meta, out JObject obj) || obj == null)
		{
			return "";
		}
		float? v = TryReadMetaFloat(obj, "fx");
		float? v2 = TryReadMetaFloat(obj, "fy");
		float? v3 = TryReadMetaFloat(obj, "fz");
		float? v4 = TryReadMetaFloat(obj, "x");
		float? v5 = TryReadMetaFloat(obj, "y");
		float? v6 = TryReadMetaFloat(obj, "z");
		float? num = TryReadMetaFloat(obj, "ms");
		if (!v.HasValue && !v2.HasValue && !v3.HasValue && !v4.HasValue && !v5.HasValue && !v6.HasValue && !num.HasValue)
		{
			return "";
		}
		CultureInfo inv = CultureInfo.InvariantCulture;
		List<string> list = new List<string>();
		if (v.HasValue || v2.HasValue || v3.HasValue)
		{
			list.Add("f=" + F(v) + "," + F(v2) + "," + F(v3));
		}
		if (v4.HasValue || v5.HasValue || v6.HasValue)
		{
			list.Add("t=" + F(v4) + "," + F(v5) + "," + F(v6));
		}
		if (num.HasValue)
		{
			list.Add($"ms={(int)Math.Round(num.Value)}");
		}
		return string.Join(" ", list);
		string F(float? num2)
		{
			if (num2.HasValue)
			{
				return ((int)Math.Round(num2.Value)).ToString(inv);
			}
			return "?";
		}
	}

	private static float? TryReadMetaFloat(JObject obj, string key)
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
			return jToken.Value<float>();
		}
		if (jToken.Type == JTokenType.String && float.TryParse(jToken.Value<string>(), NumberStyles.Float, CultureInfo.InvariantCulture, out var result))
		{
			return result;
		}
		return null;
	}

	public static bool SaveRule(AnticheatRule rule, string updatedBy, out string? error)
	{
		error = null;
		if (rule == null || string.IsNullOrEmpty(rule.Reason))
		{
			error = "bad reason";
			return false;
		}
		if (string.Equals(rule.Reason, "blockEvent", StringComparison.Ordinal))
		{
			rule.Status = false;
			rule.Action = "off";
		}
		rule.Action = NormalizeAction(rule.Action);
		rule.EscalateAction = NormalizeAction(rule.EscalateAction);
		if (rule.ParamDays < 0)
		{
			rule.ParamDays = 0;
		}
		if (rule.EscalateParamDays < 0)
		{
			rule.EscalateParamDays = 0;
		}
		if (rule.Strikes < 1)
		{
			rule.Strikes = 1;
		}
		if (rule.EscalateStrikes < 0)
		{
			rule.EscalateStrikes = 0;
		}
		if (rule.WindowMinutes < 0)
		{
			rule.WindowMinutes = 0;
		}
		if (rule.EscalateWindowMinutes < 0)
		{
			rule.EscalateWindowMinutes = 0;
		}
		try
		{
			using MySqlConnection mySqlConnection = new MySqlConnection(GetMainConnectionString());
			mySqlConnection.Open();
			using MySqlCommand mySqlCommand = new MySqlCommand("UPDATE `anticheat_rules` SET `status`=@status,`action`=@action,`param_days`=@param_days,`strikes`=@strikes,`window_minutes`=@window_minutes,`escalate_action`=@escalate_action,`escalate_strikes`=@escalate_strikes,`escalate_window_minutes`=@escalate_window_minutes,`escalate_param_days`=@escalate_param_days,`updated_at`=@updated_at,`updated_by`=@updated_by WHERE `reason`=@reason", mySqlConnection);
			mySqlCommand.Parameters.AddWithValue("@status", rule.Status ? 1 : 0);
			mySqlCommand.Parameters.AddWithValue("@action", rule.Action);
			mySqlCommand.Parameters.AddWithValue("@param_days", rule.ParamDays);
			mySqlCommand.Parameters.AddWithValue("@strikes", rule.Strikes);
			mySqlCommand.Parameters.AddWithValue("@window_minutes", rule.WindowMinutes);
			mySqlCommand.Parameters.AddWithValue("@escalate_action", rule.EscalateAction);
			mySqlCommand.Parameters.AddWithValue("@escalate_strikes", rule.EscalateStrikes);
			mySqlCommand.Parameters.AddWithValue("@escalate_window_minutes", rule.EscalateWindowMinutes);
			mySqlCommand.Parameters.AddWithValue("@escalate_param_days", rule.EscalateParamDays);
			mySqlCommand.Parameters.AddWithValue("@updated_at", DateTime.Now);
			mySqlCommand.Parameters.AddWithValue("@updated_by", TacContext.Truncate(updatedBy ?? "", 64));
			mySqlCommand.Parameters.AddWithValue("@reason", rule.Reason);
			if (mySqlCommand.ExecuteNonQuery() <= 0)
			{
				error = "reason not found";
				return false;
			}
			lock (CacheLock)
			{
				if (_byReason.TryGetValue(rule.Reason, out AnticheatRule value))
				{
					value.Status = rule.Status;
					value.Action = rule.Action;
					value.ParamDays = rule.ParamDays;
					value.Strikes = rule.Strikes;
					value.WindowMinutes = rule.WindowMinutes;
					value.EscalateAction = rule.EscalateAction;
					value.EscalateStrikes = rule.EscalateStrikes;
					value.EscalateWindowMinutes = rule.EscalateWindowMinutes;
					value.EscalateParamDays = rule.EscalateParamDays;
				}
			}
			return true;
		}
		catch (Exception ex)
		{
			error = ex.Message;
			Log.Write($"SaveRule Exception: {ex}");
			return false;
		}
	}

	public static string ToJsonSnapshot()
	{
		return JsonConvert.SerializeObject(Snapshot());
	}

	private static void BootstrapEnsure()
	{
		AnticheatTac.Bootstrap();
	}

	private static Dictionary<string, AnticheatRule> LoadFromDbSync()
	{
		Dictionary<string, AnticheatRule> dictionary = new Dictionary<string, AnticheatRule>(StringComparer.Ordinal);
		using MySqlConnection mySqlConnection = new MySqlConnection(GetMainConnectionString());
		mySqlConnection.Open();
		using MySqlCommand mySqlCommand = new MySqlCommand("SELECT `reason`,`code`,`name`,`description`,`status`,`action`,`param_days`,`strikes`,`window_minutes`,`escalate_action`,`escalate_strikes`,`escalate_window_minutes`,`escalate_param_days` FROM `anticheat_rules`", mySqlConnection);
		using MySqlDataReader mySqlDataReader = mySqlCommand.ExecuteReader();
		while (mySqlDataReader.Read())
		{
			AnticheatRule anticheatRule = new AnticheatRule
			{
				Reason = mySqlDataReader.GetString(0),
				Code = mySqlDataReader.GetInt32(1),
				Name = (mySqlDataReader.IsDBNull(2) ? "" : mySqlDataReader.GetString(2)),
				Description = TriageDescription(mySqlDataReader.GetString(0)),
				Status = (!mySqlDataReader.IsDBNull(4) && Convert.ToInt32(mySqlDataReader.GetValue(4)) != 0),
				Action = NormalizeAction(mySqlDataReader.IsDBNull(5) ? "off" : mySqlDataReader.GetString(5)),
				ParamDays = (mySqlDataReader.IsDBNull(6) ? 30 : mySqlDataReader.GetInt32(6)),
				Strikes = (mySqlDataReader.IsDBNull(7) ? 1 : mySqlDataReader.GetInt32(7)),
				WindowMinutes = ((!mySqlDataReader.IsDBNull(8)) ? mySqlDataReader.GetInt32(8) : 0),
				EscalateAction = NormalizeAction(mySqlDataReader.IsDBNull(9) ? "off" : mySqlDataReader.GetString(9)),
				EscalateStrikes = ((!mySqlDataReader.IsDBNull(10)) ? mySqlDataReader.GetInt32(10) : 0),
				EscalateWindowMinutes = ((!mySqlDataReader.IsDBNull(11)) ? mySqlDataReader.GetInt32(11) : 0),
				EscalateParamDays = (mySqlDataReader.IsDBNull(12) ? 30 : mySqlDataReader.GetInt32(12))
			};
			if (string.Equals(anticheatRule.Reason, "blockEvent", StringComparison.Ordinal))
			{
				anticheatRule.Status = false;
				anticheatRule.Action = "off";
			}
			dictionary[anticheatRule.Reason] = anticheatRule;
		}
		mySqlDataReader.Close();
		using (MySqlCommand mySqlCommand2 = new MySqlCommand("UPDATE `anticheat_rules` SET `status`=0,`action`='off',`updated_at`=@updated_at,`updated_by`=@updated_by WHERE `reason`='blockEvent' AND (`status`<>0 OR `action`<>'off')", mySqlConnection))
		{
			mySqlCommand2.Parameters.AddWithValue("@updated_at", DateTime.Now);
			mySqlCommand2.Parameters.AddWithValue("@updated_by", "retire-blockEvent");
			mySqlCommand2.ExecuteNonQuery();
		}
		return dictionary;
	}

	private static AnticheatRule Clone(AnticheatRule r)
	{
		return new AnticheatRule
		{
			Reason = r.Reason,
			Code = r.Code,
			Name = r.Name,
			Description = TriageDescription(r.Reason),
			Status = r.Status,
			Action = r.Action,
			ParamDays = r.ParamDays,
			Strikes = r.Strikes,
			WindowMinutes = r.WindowMinutes,
			EscalateAction = r.EscalateAction,
			EscalateStrikes = r.EscalateStrikes,
			EscalateWindowMinutes = r.EscalateWindowMinutes,
			EscalateParamDays = r.EscalateParamDays
		};
	}

	private static string NormalizeAction(string action)
	{
		string text = (action ?? "off").Trim().ToLowerInvariant();
		if (text == "admchat")
		{
			text = "adm_chat";
		}
		switch (text)
		{
		case "off":
		case "adm_chat":
		case "kick":
		case "hardban":
			return text;
		default:
			return "off";
		}
	}

	private static int ParseDist(string meta)
	{
		if (string.IsNullOrEmpty(meta))
		{
			return 0;
		}
		if (JsonText.TryParseObject(meta, out JObject obj) && obj != null)
		{
			JToken jToken = obj["dist"];
			if (jToken != null)
			{
				return jToken.Value<int>();
			}
		}
		try
		{
			Match match = Regex.Match(meta, "dist\\s*[:=]?\\s*(\\d+)", RegexOptions.IgnoreCase);
			if (match.Success && int.TryParse(match.Groups[1].Value, out var result))
			{
				return result;
			}
		}
		catch
		{
		}
		return 0;
	}

	private static string DedupeReasonKey(string reason)
	{
		if (string.IsNullOrEmpty(reason))
		{
			return "";
		}
		if (reason == "vehicleTeleportFar")
		{
			return "vehicleTeleport";
		}
		if (reason == "footTeleportFar")
		{
			return "footTeleport";
		}
		return reason;
	}

	private static int AddStrike(int uuid, string reason, int windowMinutes)
	{
		if (uuid <= 0)
		{
			return 1;
		}
		string key = $"{uuid}\0{reason}";
		List<DateTime> orAdd = Strikes.GetOrAdd(key, (string _) => new List<DateTime>());
		DateTime nowMsk = ServerTime.NowMsk;
		lock (orAdd)
		{
			if (windowMinutes > 0)
			{
				DateTime cutoff = nowMsk.AddMinutes(-windowMinutes);
				orAdd.RemoveAll((DateTime t) => t < cutoff);
			}
			orAdd.Add(nowMsk);
			return orAdd.Count;
		}
	}

	private static bool IsCrossSourceDeduped(int uuid, string reason, string source)
	{
		if (uuid <= 0)
		{
			return false;
		}
		string key = $"{uuid}\0{DedupeReasonKey(reason)}";
		if (!CrossSourceDedupe.TryGetValue(key, out (DateTime, string) value))
		{
			return false;
		}
		if ((ServerTime.NowMsk - value.Item1).TotalSeconds > 5.0)
		{
			return false;
		}
		if (string.Equals(value.Item2 ?? "", source ?? "", StringComparison.OrdinalIgnoreCase))
		{
			return false;
		}
		return true;
	}

	private static void RememberCrossSource(int uuid, string reason, string source)
	{
		if (uuid <= 0)
		{
			return;
		}
		CrossSourceDedupe[$"{uuid}\0{DedupeReasonKey(reason)}"] = (ServerTime.NowMsk, source ?? "");
		if (CrossSourceDedupe.Count <= 8000)
		{
			return;
		}
		DateTime dateTime = ServerTime.NowMsk.AddMinutes(-10.0);
		KeyValuePair<string, (DateTime, string)>[] array = CrossSourceDedupe.ToArray();
		for (int i = 0; i < array.Length; i++)
		{
			KeyValuePair<string, (DateTime, string)> keyValuePair = array[i];
			if (keyValuePair.Value.Item1 < dateTime)
			{
				CrossSourceDedupe.TryRemove(keyValuePair.Key, out (DateTime, string) _);
			}
		}
	}

	public static string FormatAdmChatSuspect(ExtPlayer player, string reason, TacRuleDecision? decision = null, string? meta = null)
	{
		string text = AnticheatTac.ReasonToRu(reason);
		string text2 = player?.Name ?? "";
		int num = player?.Value ?? 0;
		string text3 = ((decision != null && decision.Code > 0) ? $"#{decision.Code} " : "");
		return $"~r~[A] Игрок {text2} ({num}) Подозревается в использовании чита ({text3}{text})";
	}

	public static List<string> FormatAdmChatSuspiciousKeys(ExtPlayer player, string meta, TacRuleDecision? decision = null)
	{
		List<string> list = new List<string>();
		string text = player?.Name ?? "";
		int num = player?.Value ?? 0;
		string text2 = AnticheatTac.ReasonToRu("suspiciousKeys");
		string text3 = ((decision != null && decision.Code > 0) ? $"#{decision.Code} " : "");
		foreach (string item in EnumerateSuspiciousKeyNames(meta))
		{
			switch (item)
			{
			case "DELETE":
				list.Add($"~r~[A] Игрок {text} ({num}) {text3}Нажал на кнопку выгрузки чита delete, Возможные читы: 1337/Enfusion/VanishCheat");
				continue;
			case "INSERT":
				list.Add($"~r~[A] Игрок {text} ({num}) {text3}Нажал на кнопку Insert подозревается в использовании чита 1337/Enfusion/0xcheats");
				continue;
			case "F4":
				list.Add($"~r~[A] Игрок {text} ({num}) {text3}Нажал на кнопку F4 подозревается в использовании чита Vanish Cheat");
				continue;
			}
			list.Add($"~r~[A] Игрок {text} ({num}) {text3}Нажал на кнопку {item} подозревается в использовании чита ({text2})");
		}
		return list;
	}

	public static bool TryFilterSuspiciousKeysCooldown(int id, ref string meta, bool ignoreAdminF4 = false)
	{
		List<string> list = EnumerateSuspiciousKeyNames(meta);
		if (list.Count == 0)
		{
			return false;
		}
		DateTime nowMsk = ServerTime.NowMsk;
		List<string> list2 = new List<string>();
		foreach (string item in list)
		{
			if (!ignoreAdminF4 || !(item == "F4"))
			{
				string key = $"{id}\0{item}";
				if (!SuspiciousKeyLast.TryGetValue(key, out var value) || !((nowMsk - value).TotalSeconds < 15.0))
				{
					SuspiciousKeyLast[key] = nowMsk;
					list2.Add(item);
				}
			}
		}
		if (SuspiciousKeyLast.Count > 8000)
		{
			DateTime dateTime = nowMsk.AddMinutes(-10.0);
			KeyValuePair<string, DateTime>[] array = SuspiciousKeyLast.ToArray();
			for (int i = 0; i < array.Length; i++)
			{
				KeyValuePair<string, DateTime> keyValuePair = array[i];
				if (keyValuePair.Value < dateTime)
				{
					SuspiciousKeyLast.TryRemove(keyValuePair.Key, out var _);
				}
			}
		}
		if (list2.Count == 0)
		{
			return false;
		}
		JObject jObject = new JObject();
		foreach (string item2 in list2)
		{
			jObject[item2] = 1;
		}
		meta = new JObject
		{
			["count"] = list2.Count,
			["keys"] = jObject
		}.ToString(Formatting.None);
		return true;
	}

	public static string FormatSuspiciousKeysMeta(string meta)
	{
		if (!TryParseSuspiciousKeys(meta, out JObject obj, out JObject keysToken) || obj == null || keysToken == null)
		{
			return "";
		}
		List<string> list = new List<string>();
		int num = 0;
		foreach (JProperty item in keysToken.Properties())
		{
			string text = item.Name ?? "";
			if (text.Length == 0 || text.Length > 16 || !IsAllowedSuspiciousKeyName(text))
			{
				continue;
			}
			int num2 = 0;
			try
			{
				num2 = item.Value.Value<int>();
			}
			catch
			{
				num2 = 0;
			}
			if (num2 > 0)
			{
				if (num2 > 999)
				{
					num2 = 999;
				}
				num += num2;
				list.Add($"{text}x{num2}");
			}
		}
		if (list.Count == 0)
		{
			return "";
		}
		list.Sort(StringComparer.Ordinal);
		int num3 = 0;
		try
		{
			JToken jToken = obj["count"];
			num3 = ((jToken != null) ? jToken.Value<int>() : num);
		}
		catch
		{
			num3 = num;
		}
		if (num3 <= 0)
		{
			num3 = num;
		}
		return string.Format("{0} (total {1})", string.Join(" ", list), num3);
	}

	private static List<string> EnumerateSuspiciousKeyNames(string meta)
	{
		List<string> list = new List<string>();
		if (!TryParseSuspiciousKeys(meta, out JObject _, out JObject keysToken) || keysToken == null)
		{
			return list;
		}
		foreach (JProperty item in keysToken.Properties())
		{
			string text = item.Name ?? "";
			if (text.Length != 0 && text.Length <= 16 && IsAllowedSuspiciousKeyName(text))
			{
				int num = 0;
				try
				{
					num = item.Value.Value<int>();
				}
				catch
				{
					num = 0;
				}
				if (num > 0)
				{
					list.Add(text);
				}
			}
		}
		list.Sort(StringComparer.Ordinal);
		return list;
	}

	private static bool TryParseSuspiciousKeys(string meta, out JObject? obj, out JObject? keysToken)
	{
		obj = null;
		keysToken = null;
		if (!JsonText.TryParseObject(meta, out obj))
		{
			return false;
		}
		keysToken = obj?["keys"] as JObject;
		if (keysToken != null)
		{
			return keysToken.HasValues;
		}
		return false;
	}

	private static bool IsAllowedSuspiciousKeyName(string name)
	{
		switch (name)
		{
		default:
			return name == "PAGEDOWN";
		case "INSERT":
		case "HOME":
		case "END":
		case "F4":
		case "DELETE":
		case "PAGEUP":
			return true;
		}
	}

	private static void ApplyKick(ExtPlayer player, TacRuleDecision decision)
	{
		if (!AnticheatTac.IsPlayerAdmin(player))
		{
			CharacterData characterData = player.GetCharacterData();
			string text = PublicCodeText(decision.Code);
			AccountData accountData = player.GetAccountData();
			long? accountId = ((accountData != null && accountData.AccountId > 0) ? new long?(accountData.AccountId) : ((long?)null));
			GameLog.Anticheat("tac_kick", player.Name ?? "", characterData?.UUID ?? (-1), accountId, player.GetSessionData()?.Address ?? "", text, banned: false);
			player.setKick(text);
		}
	}
}
