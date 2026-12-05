using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Database;
using GTANetworkAPI;
using LinqToDB;
using NeptuneEvo.Accounts;
using NeptuneEvo.Accounts.Autorization;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Utils;
using Newtonsoft.Json.Linq;
using Redage.SDK;

namespace NeptuneEvo.Core;

public class DeviceIdentity : Script
{
	private static readonly nLog Log = new nLog("Core.DeviceIdentity");

	private static readonly Regex SignedUidRegex = new Regex("^[a-f0-9]{48}$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

	private static readonly Regex LegacyUidRegex = new Regex("^[a-f0-9]{8}-[a-f0-9]{4}-4[a-f0-9]{3}-[89ab][a-f0-9]{3}-[a-f0-9]{12}$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

	private const int MaxFpJsonBytes = 4096;

	private const string NeutralKick = "Ошибка проверки устройства. Код: DV-01. Обратитесь к администрации.";

	private static readonly string[] CoreKeys = new string[5] { "glVendor", "glRenderer", "canvas", "audio", "math" };

	private static readonly string[] EnvKeys = new string[6] { "screen", "dpr", "tz", "lang", "hc", "mem" };

	private static List<string>? _vmRenderers;

	private static readonly object VmLock = new object();

	public static bool IsDeviceLockEnabled()
	{
		return Main.ServerSettings.DeviceLockMode > 0;
	}

	public static bool IsDeviceLockHard()
	{
		return Main.ServerSettings.DeviceLockMode >= 2;
	}

	public static bool RequireSignedUid()
	{
		return Main.ServerSettings.DeviceUidRequireSigned >= 1;
	}

	public static string IssueUid()
	{
		string text = DeviceSecret.RandomHex(12);
		string text2 = DeviceSecret.HmacHex(text, 24);
		return (text + text2).ToLowerInvariant();
	}

	public static string IssueNonce()
	{
		return DeviceSecret.RandomHex(16);
	}

	public static bool IsSignedUid(string uid)
	{
		if (string.IsNullOrEmpty(uid) || !SignedUidRegex.IsMatch(uid))
		{
			return false;
		}
		string data = uid.Substring(0, 24);
		string a = uid.Substring(24, 24);
		string b = DeviceSecret.HmacHex(data, 24);
		return FixedTimeEquals(a, b);
	}

	public static bool IsLegacyUid(string uid)
	{
		if (!string.IsNullOrEmpty(uid))
		{
			return LegacyUidRegex.IsMatch(uid);
		}
		return false;
	}

	public static bool ValidateUid(string uid)
	{
		if (IsSignedUid(uid))
		{
			return true;
		}
		if (!RequireSignedUid() && IsLegacyUid(uid))
		{
			return true;
		}
		return false;
	}

	public static string HashFpCore(string fpJson)
	{
		return HashKeys(fpJson, CoreKeys);
	}

	public static string HashFpEnv(string fpJson)
	{
		return HashKeys(fpJson, EnvKeys);
	}

	public static string HashFingerprint(string fpJson)
	{
		return HashFpCore(fpJson);
	}

	public static int FpMatchScore(string fpJsonA, string fpJsonB)
	{
		if (!JsonText.TryParseObject(fpJsonA, out JObject obj) || obj == null || !JsonText.TryParseObject(fpJsonB, out JObject obj2) || obj2 == null)
		{
			return 0;
		}
		int num = 0;
		string[] coreKeys = CoreKeys;
		foreach (string propertyName in coreKeys)
		{
			string text = obj[propertyName]?.ToString() ?? "";
			string b = obj2[propertyName]?.ToString() ?? "";
			if (!string.IsNullOrEmpty(text) && string.Equals(text, b, StringComparison.Ordinal))
			{
				num++;
			}
		}
		return num;
	}

	private static string HashKeys(string fpJson, string[] keys)
	{
		if (!JsonText.TryParseObject(fpJson, out JObject obj) || obj == null)
		{
			return "";
		}
		try
		{
			StringBuilder stringBuilder = new StringBuilder();
			foreach (string key in keys)
			{
				Append(stringBuilder, obj, key);
			}
			if (stringBuilder.Length == 0)
			{
				return "";
			}
			using SHA256 sHA = SHA256.Create();
			byte[] array = sHA.ComputeHash(Encoding.UTF8.GetBytes(stringBuilder.ToString()));
			StringBuilder stringBuilder2 = new StringBuilder(array.Length * 2);
			byte[] array2 = array;
			foreach (byte b in array2)
			{
				stringBuilder2.Append(b.ToString("x2"));
			}
			return stringBuilder2.ToString();
		}
		catch
		{
			return "";
		}
	}

	private static void Append(StringBuilder sb, JObject obj, string key)
	{
		JToken jToken = obj[key];
		if (jToken == null && obj["core"] is JObject jObject)
		{
			jToken = jObject[key];
		}
		if (jToken == null && obj["env"] is JObject jObject2)
		{
			jToken = jObject2[key];
		}
		string text = ((jToken == null) ? "" : jToken.ToString());
		if (!string.IsNullOrEmpty(text) && !string.Equals(text, "pending", StringComparison.OrdinalIgnoreCase) && !string.Equals(text, "async", StringComparison.OrdinalIgnoreCase))
		{
			sb.Append(key).Append('=').Append(text)
				.Append('|');
		}
	}

	private static bool FixedTimeEquals(string a, string b)
	{
		if (a == null || b == null || a.Length != b.Length)
		{
			return false;
		}
		int num = 0;
		for (int i = 0; i < a.Length; i++)
		{
			num |= a[i] ^ b[i];
		}
		return num == 0;
	}

	private static List<string> GetVmRenderers()
	{
		if (_vmRenderers != null)
		{
			return _vmRenderers;
		}
		lock (VmLock)
		{
			if (_vmRenderers != null)
			{
				return _vmRenderers;
			}
			try
			{
				_vmRenderers = Settings.ReadAsync("deviceVmRenderers", new List<string> { "VirtualBox", "VMware", "QEMU", "Microsoft Basic Render Driver", "llvmpipe", "SVGA3D" }) ?? new List<string>();
			}
			catch
			{
				_vmRenderers = new List<string>();
			}
			return _vmRenderers;
		}
	}

	private static void CheckVmRenderer(ExtPlayer player, string fpJson)
	{
		if (!JsonText.TryParseObject(fpJson, out JObject obj) || obj == null)
		{
			return;
		}
		string text = obj["glRenderer"]?.ToString() ?? (obj["core"] as JObject)?["glRenderer"]?.ToString() ?? "";
		if (string.IsNullOrEmpty(text))
		{
			return;
		}
		foreach (string vmRenderer in GetVmRenderers())
		{
			if (!string.IsNullOrEmpty(vmRenderer) && text.IndexOf(vmRenderer, StringComparison.OrdinalIgnoreCase) >= 0)
			{
				DeviceTrigger.Report(player, "DEVICE_VM_RENDERER(" + Truncate(vmRenderer, 24) + ")");
				break;
			}
		}
	}

	[CustomEvent("server.device")]
	public void Receive(ExtPlayer player, string uid, string uidAlt, string nonce, string fpJson)
	{
		if (uid == null)
		{
			uid = "";
		}
		if (uidAlt == null)
		{
			uidAlt = "";
		}
		if (nonce == null)
		{
			nonce = "";
		}
		if (fpJson == null)
		{
			fpJson = "";
		}
		if (!InboundArgs.server_deviceArgs.TryParse(new object[4] { uid, uidAlt, nonce, fpJson }, out var dto, out var _))
		{
			return;
		}
		uid = dto.A0;
		uidAlt = dto.A1;
		nonce = dto.A2;
		fpJson = dto.A3;
		try
		{
			if (player == null)
			{
				return;
			}
			ExtPlayer connectedPlayer = player;
			SessionData sessionData = connectedPlayer.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			if (!string.IsNullOrEmpty(sessionData.DeviceNonce) && !string.Equals(nonce ?? "", sessionData.DeviceNonce, StringComparison.Ordinal))
			{
				DeviceTrigger.Report(connectedPlayer, "DEVICE_REPLAY");
				if (IsDeviceLockHard() && sessionData.LoggedIn)
				{
					KickNeutral(connectedPlayer, "DEVICE_REPLAY");
				}
				return;
			}
			uid = (uid ?? "").ToLowerInvariant();
			uidAlt = (uidAlt ?? "").ToLowerInvariant();
			bool flag = IsSignedUid(uid);
			bool flag2 = IsLegacyUid(uid);
			bool flag3 = !RequireSignedUid() & flag2;
			if (!flag && !flag3)
			{
				DeviceTrigger.Report(connectedPlayer, "DEVICE_ID_FORGED");
				return;
			}
			if (flag2 && !IsSignedUid(sessionData.DeviceIssuedUid))
			{
				sessionData.DeviceIssuedUid = IssueUid();
			}
			string text = sessionData.DeviceUid ?? "";
			bool num = sessionData.LoggedIn && sessionData.DeviceReceived && !string.IsNullOrEmpty(text);
			string text2 = sessionData.DeviceUidLegacy ?? "";
			string text3;
			if (flag2 && IsSignedUid(sessionData.DeviceIssuedUid))
			{
				sessionData.DeviceUidLegacy = uid;
				text3 = sessionData.DeviceIssuedUid;
			}
			else
			{
				text3 = uid;
				if (IsLegacyUid(uidAlt))
				{
					sessionData.DeviceUidLegacy = uidAlt;
				}
				else if (string.IsNullOrEmpty(sessionData.DeviceUidLegacy) && IsLegacyUid(text2))
				{
					sessionData.DeviceUidLegacy = text2;
				}
			}
			if (num && !string.Equals(text, text3, StringComparison.OrdinalIgnoreCase) && !string.Equals(text, uid, StringComparison.OrdinalIgnoreCase) && (!IsLegacyUid(uid) || !string.Equals(text, sessionData.DeviceIssuedUid, StringComparison.OrdinalIgnoreCase)))
			{
				OnDeviceUidChangedMidSession(connectedPlayer, sessionData, text3);
				if (!connectedPlayer.IsSessionData())
				{
					return;
				}
			}
			sessionData.DeviceUid = text3;
			if (IsSignedUid(text3))
			{
				sessionData.DeviceIssuedUid = text3;
			}
			sessionData.LastDeviceRecheckAt = DateTime.Now;
			sessionData.DeviceUidAlt = uidAlt;
			if (!string.IsNullOrEmpty(uidAlt) && !string.Equals(sessionData.DeviceUid, uidAlt, StringComparison.OrdinalIgnoreCase) && !string.Equals(sessionData.DeviceUidLegacy, uidAlt, StringComparison.OrdinalIgnoreCase) && !IsLegacyUid(uidAlt))
			{
				DeviceTrigger.Report(connectedPlayer, "DEVICE_STORE_MISMATCH");
			}
			if (fpJson != null && fpJson.Length > 4096)
			{
				DeviceTrigger.Report(connectedPlayer, "DEVICE_FP_TOO_LARGE");
				fpJson = "";
			}
			sessionData.FpRaw = fpJson ?? "";
			if (!string.IsNullOrEmpty(sessionData.FpRaw) && !JsonText.LooksLikeJson(sessionData.FpRaw))
			{
				string text4 = ((sessionData.FpRaw.Length <= 32) ? sessionData.FpRaw : sessionData.FpRaw.Substring(0, 32));
				Log.Write("Receive bad FpRaw player=" + connectedPlayer.Name + " preview=" + text4, nLog.Type.Warn);
				sessionData.FpRaw = "";
			}
			sessionData.FpHash = HashFpCore(sessionData.FpRaw);
			sessionData.FpEnvHash = HashFpEnv(sessionData.FpRaw);
			sessionData.DeviceReceived = true;
			sessionData.DeviceRecheckPendingAt = DateTime.MinValue;
			sessionData.DeviceRecheckMisses = 0;
			sessionData.DeviceNonce = "";
			CheckVmRenderer(connectedPlayer, sessionData.FpRaw);
			if (Trigger.SetBulkTask(async (CancellationToken ct) =>
			{
				try
				{
					await CheckDeviceBanOnReceive(connectedPlayer, sessionData);
				}
				catch (Exception arg2)
				{
					Log.Write($"CheckDeviceBanOnReceive Exception: {arg2}");
				}
			}, $"device_ban:{connectedPlayer.Value}", default, 15000, TaskQueueWorkPolicy.SingleFlightJoin, "Receive", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\DeviceIdentity.cs", 321) == TaskQueueAdmitResult.Rejected)
			{
				Log.Write("DeviceIdentity admit rejected");
			}
		}
		catch (Exception arg)
		{
			Log.Write($"Receive Exception: {arg}");
		}
	}

	public static bool IsFpBanMatch(string banFp, string banHwid, string banSc, SessionData sessionData)
	{
		if (sessionData == null || string.IsNullOrEmpty(banFp) || string.IsNullOrEmpty(sessionData.FpHash))
		{
			return false;
		}
		if (!string.Equals(banFp, sessionData.FpHash, StringComparison.OrdinalIgnoreCase))
		{
			return false;
		}
		return HardwareOrSocialHits(banHwid, banSc, sessionData);
	}

	public static bool IsHardBanLinkedToSession(string banDeviceUid, string banFp, string banHwid, string banSc, SessionData sessionData)
	{
		if (sessionData == null)
		{
			return false;
		}
		bool flag = DeviceUidHits(banDeviceUid, sessionData);
		if (IsFpBanMatch(banFp, banHwid, banSc, sessionData))
		{
			return true;
		}
		if (!flag)
		{
			return false;
		}
		return HardwareOrSocialHits(banHwid, banSc, sessionData);
	}

	private static bool DeviceUidHits(string banDeviceUid, SessionData sessionData)
	{
		if (string.IsNullOrEmpty(banDeviceUid))
		{
			return false;
		}
		if (!string.IsNullOrEmpty(sessionData.DeviceUid) && string.Equals(banDeviceUid, sessionData.DeviceUid, StringComparison.OrdinalIgnoreCase))
		{
			return true;
		}
		if (!string.IsNullOrEmpty(sessionData.DeviceUidLegacy) && string.Equals(banDeviceUid, sessionData.DeviceUidLegacy, StringComparison.OrdinalIgnoreCase))
		{
			return true;
		}
		return false;
	}

	private static bool HardwareOrSocialHits(string banHwid, string banSc, SessionData sessionData)
	{
		string text = sessionData.RealHWID ?? "";
		string text2 = sessionData.RealSocialClub ?? "";
		if (!string.IsNullOrEmpty(banHwid) && !string.IsNullOrEmpty(text) && text != "NONE" && string.Equals(banHwid, text, StringComparison.OrdinalIgnoreCase))
		{
			return true;
		}
		if (!string.IsNullOrEmpty(banSc) && !string.IsNullOrEmpty(text2) && text2 != "NONE" && string.Equals(banSc, text2, StringComparison.Ordinal))
		{
			return true;
		}
		return false;
	}

	private static async Task CheckDeviceBanOnReceive(ExtPlayer player, SessionData sessionData)
	{
		if (player == null || sessionData == null || string.IsNullOrEmpty(sessionData.DeviceUid))
		{
			return;
		}
		await using ServerBD db = ServerDb.OpenMain();
		List<Banneds> list = await LinqToDBAsyncCompatibility.ToListAsync(db.Banned.Where((Banneds b) => b.Until > ServerTime.NowMsk && b.Ishard > 0 && ((b.DeviceUid ?? "") == sessionData.DeviceUid || (!string.IsNullOrEmpty(sessionData.DeviceUidLegacy) && (b.DeviceUid ?? "") == sessionData.DeviceUidLegacy) || (!string.IsNullOrEmpty(sessionData.FpHash) && (b.FpHash ?? "") == sessionData.FpHash))));
		Banneds ban = null;
		int fpScore = 0;
		foreach (Banneds item in list)
		{
			if (IsHardBanLinkedToSession(item.DeviceUid, item.FpHash, item.Hwid, item.Socialclub, sessionData))
			{
				ban = item;
				if (IsFpBanMatch(item.FpHash, item.Hwid, item.Socialclub, sessionData))
				{
					fpScore = CoreKeys.Length;
				}
				break;
			}
		}
		if (ban == null)
		{
			return;
		}
		Trigger.SetMainTask(() =>
		{
			try
			{
				if (!(player == null) && player.IsSessionData())
				{
					DeviceTrigger.Report(player, (fpScore > 0) ? $"DEVICE_BAN_HIT(fpScore={fpScore})" : "DEVICE_BAN_HIT");
					player.setHardBan(ban);
				}
			}
			catch (Exception arg)
			{
				Log.Write($"CheckDeviceBanOnReceive main Exception: {arg}");
			}
		}, "CheckDeviceBanOnReceive", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\DeviceIdentity.cs", 415);
	}

	public static void TickSerialCheck(ExtPlayer player, SessionData sessionData)
	{
		try
		{
			if (!IsDeviceLockEnabled() || player == null || sessionData == null || !sessionData.IsConnect || sessionData.EventsRejected || !sessionData.LoggedIn || (DateTime.Now - sessionData.LastSerialCheckAt).TotalSeconds < 60.0)
			{
				return;
			}
			sessionData.LastSerialCheckAt = DateTime.Now;
			string serial;
			try
			{
				serial = player.Serial;
			}
			catch
			{
				return;
			}
			if (string.IsNullOrEmpty(serial) || serial == "NONE")
			{
				sessionData.SerialNoneCount++;
				DeviceTrigger.Report(player, $"DEVICE_SERIAL_NONE(n={sessionData.SerialNoneCount})");
				if (IsDeviceLockHard() && sessionData.SerialNoneCount >= Math.Max(1, Main.ServerSettings.DeviceSerialNoneHardCount))
				{
					KickNeutral(player, "DEVICE_SERIAL_NONE");
				}
				return;
			}
			sessionData.SerialNoneCount = 0;
			if (string.IsNullOrEmpty(sessionData.RealHWID) || sessionData.RealHWID == "NONE" || string.Equals(serial, sessionData.RealHWID, StringComparison.OrdinalIgnoreCase))
			{
				return;
			}
			DeviceTrigger.Report(player, "DEVICE_SERIAL_MIDSESSION(" + Truncate(sessionData.RealHWID, 12) + "->" + Truncate(serial, 12) + ")");
			if (IsDeviceLockHard())
			{
				long accountId = player.GetAccountData()?.AccountId ?? 0;
				if (accountId > 0 && Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					_ = 1;
					try
					{
						await using ServerBD db = ServerDb.OpenMain();
						await DeviceGate.SetDeviceLockAsync(db, accountId, "Serial changed mid-session");
					}
					catch
					{
					}
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "TickSerialCheck", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\DeviceIdentity.cs", 470) == TaskQueueAdmitResult.Rejected)
				{
					Log.Write("DeviceIdentity admit rejected");
				}
				KickNeutral(player, "DEVICE_SERIAL_MIDSESSION");
			}
		}
		catch (Exception arg)
		{
			Log.Write($"TickSerialCheck Exception: {arg}");
		}
	}

	public static void TickDeviceRecheck(ExtPlayer player, SessionData sessionData)
	{
		try
		{
			if (!IsDeviceLockEnabled() || player == null || sessionData == null || !sessionData.LoggedIn || !sessionData.IsConnect || sessionData.EventsRejected)
			{
				return;
			}
			int num = Math.Max(1, Main.ServerSettings.DeviceRecheckMinutes);
			if (sessionData.DeviceRecheckPendingAt != DateTime.MinValue && (DateTime.Now - sessionData.DeviceRecheckPendingAt).TotalSeconds > 30.0)
			{
				sessionData.DeviceRecheckMisses++;
				if (sessionData.DeviceRecheckMisses <= 2)
				{
					RequestDevice(player, sessionData, pendingRecheck: true);
					return;
				}
				DeviceTrigger.Report(player, "DEVICE_NO_RESPONSE");
				Log.Write($"DV-01 DEVICE_NO_RESPONSE name={player.Name} misses={sessionData.DeviceRecheckMisses}");
				sessionData.DeviceRecheckPendingAt = DateTime.MinValue;
				sessionData.DeviceRecheckMisses = 0;
			}
			else if (!((DateTime.Now - sessionData.LastDeviceRecheckAt).TotalMinutes < (double)num))
			{
				sessionData.LastDeviceRecheckAt = DateTime.Now;
				sessionData.DeviceRecheckMisses = 0;
				RequestDevice(player, sessionData, pendingRecheck: true);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"TickDeviceRecheck Exception: {arg}");
		}
	}

	public static void OnDeviceUidChangedMidSession(ExtPlayer player, SessionData sessionData, string newUid)
	{
		if (player == null || sessionData == null || !sessionData.LoggedIn || string.IsNullOrEmpty(sessionData.DeviceUid) || string.IsNullOrEmpty(newUid) || string.Equals(sessionData.DeviceUid, newUid, StringComparison.OrdinalIgnoreCase))
		{
			return;
		}
		if (IsSignedUid(newUid) && string.Equals(sessionData.DeviceIssuedUid, newUid, StringComparison.OrdinalIgnoreCase))
		{
			sessionData.DeviceUid = newUid;
		}
		else
		{
			if (!string.IsNullOrEmpty(sessionData.DeviceUidLegacy) && string.Equals(sessionData.DeviceUidLegacy, newUid, StringComparison.OrdinalIgnoreCase))
			{
				return;
			}
			DeviceTrigger.Report(player, "DEVICE_UID_MIDSESSION(" + Truncate(sessionData.DeviceUid, 12) + "->" + Truncate(newUid, 12) + ")");
			if (IsDeviceLockHard())
			{
				long accountId = player.GetAccountData()?.AccountId ?? 0;
				if (accountId > 0 && Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					_ = 1;
					try
					{
						await using ServerBD db = ServerDb.OpenMain();
						await DeviceGate.SetDeviceLockAsync(db, accountId, "Device uid changed mid-session");
					}
					catch
					{
					}
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "OnDeviceUidChangedMidSession", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\DeviceIdentity.cs", 551) == TaskQueueAdmitResult.Rejected)
				{
					Log.Write("DeviceIdentity admit rejected");
				}
				KickNeutral(player, "DEVICE_UID_MIDSESSION");
			}
		}
	}

	public static void RequestDevice(ExtPlayer player, SessionData sessionData, bool pendingRecheck = false)
	{
		if (!(player == null) && sessionData != null)
		{
			sessionData.DeviceNonce = IssueNonce();
			if (IsSignedUid(sessionData.DeviceUid))
			{
				sessionData.DeviceIssuedUid = sessionData.DeviceUid;
			}
			else if (string.IsNullOrEmpty(sessionData.DeviceIssuedUid) || !IsSignedUid(sessionData.DeviceIssuedUid))
			{
				sessionData.DeviceIssuedUid = IssueUid();
			}
			if (pendingRecheck)
			{
				sessionData.DeviceRecheckPendingAt = DateTime.Now;
			}
			ClientEvents.client_device_request(player, sessionData.DeviceNonce, sessionData.DeviceIssuedUid);
		}
	}

	public static void KickNeutral(ExtPlayer player, string reason = "")
	{
		try
		{
			if (player == null || !player.IsSessionData())
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || (sessionData.IsConnect && !sessionData.EventsRejected))
			{
				if (!string.IsNullOrEmpty(reason))
				{
					Log.Write("DV-01 " + reason + " name=" + player.Name);
				}
				player.setKick("Ошибка проверки устройства. Код: DV-01. Обратитесь к администрации.");
			}
		}
		catch
		{
		}
	}

	private static string Truncate(string s, int max)
	{
		if (string.IsNullOrEmpty(s))
		{
			return "";
		}
		if (s.Length > max)
		{
			return s.Substring(0, max);
		}
		return s;
	}

	public static async Task WaitForDeviceAsync(ExtPlayer player, SessionData sessionData, CancellationToken cancellationToken = default(CancellationToken))
	{
		if (sessionData == null)
		{
			return;
		}
		if (!IsDeviceLockEnabled())
		{
			sessionData.DeviceReceived = true;
		}
		else
		{
			if (sessionData.DeviceReceived && ValidateUid(sessionData.DeviceUid))
			{
				return;
			}
			int maxAttempts = Math.Max(1, Main.ServerSettings.DeviceWaitAttempts);
			int stepMs = Math.Max(500, Main.ServerSettings.DeviceWaitStepMs);
			int generation = sessionData.SessionGeneration;
			try
			{
				for (int attempt = 0; attempt < maxAttempts; attempt++)
				{
					if (cancellationToken.IsCancellationRequested || !sessionData.IsConnect || sessionData.SessionGeneration != generation || (sessionData.DeviceReceived && ValidateUid(sessionData.DeviceUid)) || player == null || !player.IsSessionData())
					{
						return;
					}
					sessionData.DeviceRequestAttempts = attempt + 1;
					if (attempt > 0 || string.IsNullOrEmpty(sessionData.DeviceNonce))
					{
						Trigger.SetMainTask(() =>
						{
							try
							{
								if (player != null && player.IsSessionData() && sessionData.IsConnect)
								{
									RequestDevice(player, sessionData);
								}
							}
							catch
							{
							}
						}, "WaitForDeviceAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\DeviceIdentity.cs", 636);
					}
					int waited = 0;
					while (waited < stepMs)
					{
						if (cancellationToken.IsCancellationRequested)
						{
							return;
						}
						try
						{
							await Task.Delay(50, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
						}
						catch (OperationCanceledException)
						{
							return;
						}
						waited += 50;
						if (!sessionData.IsConnect || sessionData.SessionGeneration != generation || (sessionData.DeviceReceived && ValidateUid(sessionData.DeviceUid)) || player == null || !player.IsSessionData())
						{
							return;
						}
					}
				}
				if ((!sessionData.DeviceReceived || !ValidateUid(sessionData.DeviceUid)) && sessionData.IsConnect && sessionData.SessionGeneration == generation && !cancellationToken.IsCancellationRequested)
				{
					DeviceTrigger.Report(player, "DEVICE_ID_MISSING");
				}
			}
			catch (OperationCanceledException)
			{
			}
		}
	}

	public static async Task MigrateLegacyUidAsync(ServerBD db, long accountId, string signedUid, string legacyUid)
	{
		if (db == null || accountId <= 0 || string.IsNullOrEmpty(signedUid) || string.IsNullOrEmpty(legacyUid) || !IsSignedUid(signedUid) || !IsLegacyUid(legacyUid))
		{
			return;
		}
		if (!(await LinqToDBAsyncCompatibility.AnyAsync(db.AccountDevices, (AccountDevices d) => d.AccountId == accountId && d.DeviceUid == signedUid)))
		{
			await db.AccountDevices.Where((AccountDevices d) => d.AccountId == accountId && (d.DeviceUid == legacyUid || d.DeviceUidLegacy == legacyUid)).Set((AccountDevices d) => d.DeviceUid, signedUid).Set((AccountDevices d) => d.DeviceUidLegacy, legacyUid)
				.UpdateAsync();
		}
		else
		{
			if (!(await LinqToDBAsyncCompatibility.AnyAsync(db.AccountDevices, (AccountDevices d) => d.AccountId == accountId && d.DeviceUid != signedUid && (d.DeviceUid == legacyUid || d.DeviceUidLegacy == legacyUid) && d.Trusted)))
			{
				await db.AccountDevices.Where((AccountDevices d) => d.AccountId == accountId && d.DeviceUid == signedUid).Set((AccountDevices d) => d.DeviceUidLegacy, legacyUid).UpdateAsync();
			}
			else
			{
				await db.AccountDevices.Where((AccountDevices d) => d.AccountId == accountId && d.DeviceUid == signedUid).Set((AccountDevices d) => d.DeviceUidLegacy, legacyUid).Set((AccountDevices d) => d.Trusted, value: true)
					.Set((AccountDevices d) => d.Pending, value: false)
					.Set((Expression<Func<AccountDevices, string>>)((AccountDevices d) => d.UnlockHash), (string)null)
					.UpdateAsync();
			}
			await db.AccountDevices.Where((AccountDevices d) => d.AccountId == accountId && d.DeviceUid != signedUid && (d.DeviceUid == legacyUid || d.DeviceUidLegacy == legacyUid)).DeleteAsync();
		}
		await db.Banned.Where((Banneds b) => (b.DeviceUid ?? "") == legacyUid).Set((Banneds b) => b.DeviceUid, signedUid).UpdateAsync();
	}
}
