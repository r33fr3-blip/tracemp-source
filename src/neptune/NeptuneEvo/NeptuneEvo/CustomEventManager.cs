using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using GTANetworkAPI;
using NeptuneEvo.Accounts;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Data;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.CustomEvents.Methods;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.SoundSystem.Vehicles;
using NeptuneEvo.Utils;
using NeptuneEvo.VehicleModel;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo;

public class CustomEventManager : Script
{
	public class PendingConnectState
	{
		public string? Token { get; set; }
	}

	private sealed class MismatchState
	{
		public DateTime WindowStartMsk;

		public int Count;
	}

	private static readonly nLog _logger = new nLog("CustomEventManager");

	private static ConcurrentDictionary<string, EventParser> Events = new ConcurrentDictionary<string, EventParser>();

	private static Dictionary<string, string> BaseWireToLogical = new Dictionary<string, string>(StringComparer.Ordinal);

	private const string eventCallback = "2219045624";

	private static readonly ConcurrentDictionary<int, PendingConnectState> _pendingConnectTokens = new ConcurrentDictionary<int, PendingConnectState>();

	private static readonly ConcurrentDictionary<int, DateTime> _tokenResyncLogLastByPlayer = new ConcurrentDictionary<int, DateTime>();

	private static readonly ConcurrentDictionary<int, DateTime> _tokenReissueLogLastByPlayer = new ConcurrentDictionary<int, DateTime>();

	private static readonly ConcurrentDictionary<int, MismatchState> _mismatchByPlayer = new ConcurrentDictionary<int, MismatchState>();

	private static readonly ConcurrentDictionary<int, MismatchState> _unknownByPlayer = new ConcurrentDictionary<int, MismatchState>();

	private static readonly ConcurrentDictionary<int, MismatchState> _schemaMismatchByPlayer = new ConcurrentDictionary<int, MismatchState>();

	private static readonly ConcurrentDictionary<int, MismatchState> _badBlobByPlayer = new ConcurrentDictionary<int, MismatchState>();

	private static readonly ConcurrentDictionary<string, DateTime> _entityGoneThrottle = new ConcurrentDictionary<string, DateTime>();

	private const int EntityGoneThrottleSeconds = 2;

	private static readonly TransportAdmissionBudget TransportBudget = new TransportAdmissionBudget();

	private static BoundedPayloadAssembler _payloadChunks = new BoundedPayloadAssembler();

	private static long _s2cSealSkippedNoKey;

	private static long _s2cPlaintextSkippedSealRequired;

	private static readonly HashSet<string> _piiEventNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
	{
		"server.accounts.login", "server.accounts.register", "server.accounts.recovery", "signin", "signup", "registration_cancel", "signin_totp", "restorepass", "totprecover", "authcode",
		"emailfix", "bankSystem.action"
	};

	private static readonly HashSet<string> _logBlacklist = new HashSet<string>
	{
		"voice_diff", "add_voice_listener", "remove_voice_listener", "add_voice_listeners", "remove_voice_listeners", "set_polygon", "set_whisper", "addRadio", "disableRadio", "UpdateWalkieTalkieFrequency",
		"TakeWalkieTalkie_server", "PressedDangerButton", "client_trycatch", "unmuteAll", "server.damage.PlayerToPlayer", "server.damage.vehicleTyrePunctured", "server.damage.playerToPet", "Server.setPlayerPropIndex", "inGreenZone", "outGreenZone",
		"IsSafeZone", "inSniperSafeZone", "outSniperSafeZone", "invisible", "invisible.pos", "admin.tpWaypoint", "IsCompensation", "server.phone.open", "server.phone.close", "server.weapon.reload",
		"e-dev.whistle.sync", "server.fpsync.update", "server.cctv.refreshSabotage", "server.vehicle.updateMileage", "server.updateAfkStatus", "server.playersOnline.fps", "server.playersOnline.view", "VehStream_SetVehicleDirt"
	};

	private static readonly HashSet<string> _outgoingLogBlacklist = new HashSet<string>(StringComparer.Ordinal) { "client.fpsync.update", "setPlayerPropIndex", "taskPlayAnim", "PlayAnimToKey", "setResistStage", "changeBlipAlpha" };

	private const int MaxEventLogParamsChars = 4096;

	private static int _initialized;

	private static ConcurrentDictionary<Type, object> _instancesPerClass = new ConcurrentDictionary<Type, object>();

	public static bool IsReady => Volatile.Read(in _initialized) != 0;

	[ServerEvent(Event.ResourceStop)]
	public void StopPayloadAssembly()
	{
		_payloadChunks.Dispose();
		TransportBudget.Clear();
	}

	[ServerEvent(Event.ResourceStart)]
	public void StartPayloadAssembly()
	{
		if (_payloadChunks.IsDisposed)
		{
			_payloadChunks = new BoundedPayloadAssembler();
		}
	}

	public static void NoteS2cSealSkippedNoKey(string eventName)
	{
		long num = Interlocked.Increment(ref _s2cSealSkippedNoKey);
		if (num == 1 || num % 50 == 0L)
		{
			_logger.Write($"s2c_seal_skipped_no_key count={num} event={eventName}");
		}
	}

	public static void NoteS2cPlaintextSkippedSealRequired(string eventName)
	{
		long num = Interlocked.Increment(ref _s2cPlaintextSkippedSealRequired);
		if (num == 1 || num % 50 == 0L)
		{
			_logger.Write($"s2c_plaintext_skipped_seal_required count={num} event={eventName}");
		}
	}

	public static void Initialize()
	{
		try
		{
			Assembly assembly = typeof(CustomEventManager).Assembly;
			foreach (MethodInfo item in assembly.GetTypes().SelectMany((Type type) => from m in type.GetMethods(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
				where m.GetCustomAttribute<CustomEventAttribute>(inherit: false) != null
				select m))
			{
				CustomEventAttribute customAttribute = item.GetCustomAttribute<CustomEventAttribute>();
				if (customAttribute == null)
				{
					continue;
				}
				string eventName = customAttribute.EventName;
				if (string.IsNullOrEmpty(eventName))
				{
					continue;
				}
				string text = EventNameHash.ToWire(eventName);
				if (Events.TryGetValue(text, out EventParser value))
				{
					if (string.Equals(value.LogicalName, eventName, StringComparison.Ordinal))
					{
						_logger.Write("Ивент " + eventName + " уже объявлен");
						continue;
					}
					throw new InvalidOperationException("FATAL: event name hash collision: \"" + eventName + "\" vs \"" + value.LogicalName + "\" -> " + text);
				}
				Delegate methodInvoker = new FastMethodInvoker().GetMethodInvoker(item);
				CustomEventAttributeData methodData = new CustomEventAttributeData(item, methodInvoker);
				if (AddInstanceIfRequired(item, methodData))
				{
					EventParser value2 = new EventParser
					{
						MethodData = methodData,
						Parameters = item.GetParameters(),
						LogicalName = eventName
					};
					if (!Events.TryAdd(text, value2))
					{
						throw new InvalidOperationException("FATAL: event name hash collision on TryAdd: \"" + eventName + "\" -> " + text);
					}
				}
			}
			_logger.Write($"Загруженно {Events.Count} ивентов (wire keys) assembly={assembly.GetName().Name}");
			MemoryProbe.Checkpoint("events.catalog.begin");
			EventCatalog.Load();
			MemoryProbe.Checkpoint("events.catalog.end");
			RebuildBaseWireToLogical();
			_logger.Write($"EventCatalog schema entries: {EventCatalog.Count} source={EventCatalog.LastSource} (Reload updates runtime args only; rebuild for ClientEvents/InboundArgs)");
			AsyncEventLog.EnsureDayLogFiles();
			EventSecurityLog.WriteDaySummaryIfNeeded();
			Volatile.Write(ref _initialized, 1);
		}
		catch (InvalidOperationException)
		{
			throw;
		}
		catch (Exception ex2)
		{
			_logger.Write("EventHandler: " + ex2.ToString());
		}
	}

	private static void RebuildBaseWireToLogical()
	{
		Dictionary<string, string> map = new Dictionary<string, string>(StringComparer.Ordinal);
		foreach (KeyValuePair<string, EventParser> @event in Events)
		{
			AddLogical(@event.Value.LogicalName);
		}
		foreach (string item in EventCatalog.EnumerateAllNames())
		{
			AddLogical(item);
		}
		BaseWireToLogical = map;
		void AddLogical(string? logical)
		{
			if (!string.IsNullOrEmpty(logical))
			{
				map[EventNameHash.ToWire(logical)] = logical;
			}
		}
	}

	private static bool AddInstanceIfRequired(MethodInfo method, CustomEventAttributeData methodData)
	{
		if (method.IsStatic)
		{
			return true;
		}
		object methodInstance = GetMethodInstance(method);
		if (methodInstance == null)
		{
			return false;
		}
		methodData.Instance = methodInstance;
		return true;
	}

	public static string GenerateEventToken()
	{
		byte[] array = new byte[32];
		RandomNumberGenerator.Fill(array);
		return Convert.ToBase64String(array).TrimEnd('=').Replace('+', '-')
			.Replace('/', '_');
	}

	public static string IssueConnectToken(ExtPlayer player)
	{
		if (player == null)
		{
			return string.Empty;
		}
		string text = GenerateEventToken();
		PendingConnectState value = new PendingConnectState
		{
			Token = text
		};
		_pendingConnectTokens[player.Value] = value;
		return text;
	}

	public static string TryGetEventToken(ExtPlayer player)
	{
		if (player == null)
		{
			return string.Empty;
		}
		SessionData sessionData = player.GetSessionData();
		if (!string.IsNullOrEmpty(sessionData?.EventToken))
		{
			return sessionData.EventToken;
		}
		if (_pendingConnectTokens.TryGetValue(player.Value, out PendingConnectState value) && !string.IsNullOrEmpty(value.Token))
		{
			return value.Token;
		}
		return string.Empty;
	}

	public static void PromoteConnectToken(ExtPlayer player, SessionData sessionData)
	{
		if (player == null || sessionData == null)
		{
			return;
		}
		sessionData.EventsRejected = false;
		if (_pendingConnectTokens.TryRemove(player.Value, out PendingConnectState value) && !string.IsNullOrEmpty(value.Token))
		{
			sessionData.EventToken = value.Token;
		}
		else if (string.IsNullOrEmpty(sessionData.EventToken))
		{
			sessionData.EventToken = GenerateEventToken();
			try
			{
				SendClientStartThenResyncWire(player, sessionData.EventToken);
			}
			catch
			{
			}
		}
	}

	public static string ReissueEventToken(ExtPlayer player)
	{
		if (player == null)
		{
			return string.Empty;
		}
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null || sessionData.EventsRejected || !sessionData.IsConnect)
		{
			return string.Empty;
		}
		DateTime nowMsk = ServerTime.NowMsk;
		if ((nowMsk - sessionData.LastEventTokenReissueMsk).TotalSeconds < 3.0 && !string.IsNullOrEmpty(sessionData.EventToken))
		{
			try
			{
				SendClientStartThenResyncWire(player, sessionData.EventToken);
			}
			catch
			{
			}
			return sessionData.EventToken;
		}
		string text = (sessionData.EventToken = GenerateEventToken());
		sessionData.LastEventTokenReissueMsk = nowMsk;
		_pendingConnectTokens.TryRemove(player.Value, out PendingConnectState _);
		try
		{
			SendClientStartThenResyncWire(player, text);
		}
		catch
		{
		}
		return text;
	}

	private static void SendClientStartThenResyncWire(ExtPlayer player, string token)
	{
		ClientEvent.EventSync(player, "client.start", token, GetCallbackCode());
		ResyncSessionWireAfterClientStart(player);
	}

	public static void ResyncSessionWireAfterClientStart(ExtPlayer player)
	{
		if (player == null)
		{
			return;
		}
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			return;
		}
		sessionData.EventWireOutboundBlocked = true;
		try
		{
			ClearSessionWire(sessionData);
			if (player.IsAccountData())
			{
				ActivateSessionWire(player);
			}
		}
		finally
		{
			sessionData.EventWireOutboundBlocked = false;
		}
	}

	public static void RevokeEventToken(ExtPlayer player)
	{
		if (!(player == null))
		{
			_pendingConnectTokens.TryRemove(player.Value, out PendingConnectState _);
			_tokenResyncLogLastByPlayer.TryRemove(player.Value, out var value2);
			_tokenReissueLogLastByPlayer.TryRemove(player.Value, out value2);
			_mismatchByPlayer.TryRemove(player.Value, out MismatchState value3);
			_unknownByPlayer.TryRemove(player.Value, out value3);
			_schemaMismatchByPlayer.TryRemove(player.Value, out value3);
			_badBlobByPlayer.TryRemove(player.Value, out value3);
			EventSecurityLog.ClearPlayer(player.Value);
			EventRateBudget.ClearPlayer(player.Value);
			_payloadChunks.ClearOwner(player.Value);
			TransportBudget.ClearOwner(player.Value);
			EconomyActionCooldown.Clear(player.Value);
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null)
			{
				sessionData.EventsRejected = true;
				sessionData.EventToken = null;
				sessionData.LastEventTokenReissueMsk = DateTime.MinValue;
				sessionData.PayloadSealRequired = false;
				sessionData.EventWireOutboundBlocked = false;
				sessionData.PendingToslotsArgs = null;
				ClearSessionWire(sessionData);
			}
		}
	}

	public static void ActivateSessionWire(ExtPlayer player)
	{
		if (player == null || !player.IsAccountData())
		{
			return;
		}
		if (Thread.CurrentThread.Name != "Main")
		{
			Trigger.SetMainTask(() =>
			{
				ActivateSessionWire(player);
			}, "ActivateSessionWire", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\CustomEvents\\CustomEventManager.cs", 407);
		}
		else
		{
			if (!player.Exists)
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || sessionData.EventsRejected || !sessionData.IsConnect || !string.IsNullOrEmpty(sessionData.EventWireSalt) || !string.IsNullOrEmpty(sessionData.EventWireSaltPending))
			{
				return;
			}
			byte[] array = new byte[16];
			RandomNumberGenerator.Fill(array);
			string text = (sessionData.EventWireSaltPending = BitConverter.ToString(array).Replace("-", "").ToLowerInvariant());
			sessionData.EventWireSalt = null;
			sessionData.EventSessionToBaseWire = BuildSessionToBaseMap(text);
			RefreshPayloadKey(sessionData, text);
			if (sessionData.EventPayloadKey != null && sessionData.EventPayloadKey.Length == 32)
			{
				sessionData.PayloadSealRequired = true;
				try
				{
					ClientEvent.EventSync(player, "client.sessionWire.activate", text);
					return;
				}
				catch (Exception arg)
				{
					_logger.Write($"ActivateSessionWire: {arg}");
					return;
				}
			}
			sessionData.EventWireSaltPending = null;
			sessionData.EventWireSalt = null;
			sessionData.EventSessionToBaseWire = null;
			sessionData.EventPayloadKey = null;
			_logger.Write("ActivateSessionWire skipped: no EventPayloadKey for " + player.Name);
		}
	}

	public static void ConfirmSessionWire(ExtPlayer player)
	{
		if (player == null || !player.Exists)
		{
			return;
		}
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null || sessionData.EventsRejected || !sessionData.IsConnect || !string.IsNullOrEmpty(sessionData.EventWireSalt))
		{
			return;
		}
		string eventWireSaltPending = sessionData.EventWireSaltPending;
		if (string.IsNullOrEmpty(eventWireSaltPending))
		{
			return;
		}
		sessionData.EventWireSalt = eventWireSaltPending;
		sessionData.EventWireSaltPending = null;
		if (sessionData.EventSessionToBaseWire == null)
		{
			sessionData.EventSessionToBaseWire = BuildSessionToBaseMap(eventWireSaltPending);
		}
		RefreshPayloadKey(sessionData, eventWireSaltPending);
		TrySendPackUnwrap(player, sessionData);
		try
		{
			if (sessionData.IsSession)
			{
				ClientEvents.client_character_accountIsSession(player, true);
			}
		}
		catch (Exception arg)
		{
			_logger.Write($"ConfirmSessionWire accountIsSession: {arg}");
		}
		try
		{
			VehicleRadioList.Init(player);
		}
		catch (Exception arg2)
		{
			_logger.Write($"ConfirmSessionWire VehicleRadioList.Init: {arg2}");
		}
		try
		{
			DroneJammer.BroadcastZones(player);
		}
		catch (Exception arg3)
		{
			_logger.Write($"ConfirmSessionWire DroneJammer.BroadcastZones: {arg3}");
		}
		TryFlushPendingToslots(player, sessionData);
	}

	public static void TryFlushPendingToslots(ExtPlayer player, SessionData sessionData)
	{
		if (player == null || sessionData == null)
		{
			return;
		}
		object[] pendingToslotsArgs = sessionData.PendingToslotsArgs;
		if (pendingToslotsArgs == null || pendingToslotsArgs.Length < 4)
		{
			return;
		}
		sessionData.PendingToslotsArgs = null;
		try
		{
			ClientEvent.EventSync(player, "toslots", pendingToslotsArgs[0], pendingToslotsArgs[1], pendingToslotsArgs[2], pendingToslotsArgs[3]);
		}
		catch (Exception arg)
		{
			sessionData.PendingToslotsArgs = pendingToslotsArgs;
			_logger.Write($"TryFlushPendingToslots: {arg}");
		}
	}

	public static void TrySendPackUnwrap(ExtPlayer player, SessionData? sessionData = null)
	{
		if (player == null || (sessionData != null && sessionData.EventPackUnwrapped))
		{
			return;
		}
		string text = Main.ServerSettings?.EventPackKeyHex;
		if (string.IsNullOrWhiteSpace(text))
		{
			return;
		}
		text = text.Trim();
		if (text.Length != 64)
		{
			_logger.Write("TrySendPackUnwrap: EventPackKeyHex must be 64 hex chars");
			return;
		}
		if (sessionData != null)
		{
			sessionData.EventPackUnwrapped = true;
		}
		try
		{
			ClientEvents.client_pack_unwrap(player, text);
		}
		catch (Exception arg)
		{
			_logger.Write($"TrySendPackUnwrap: {arg}");
			if (sessionData != null)
			{
				sessionData.EventPackUnwrapped = false;
			}
		}
	}

	public static void ClearSessionWire(SessionData sessionData)
	{
		if (sessionData != null)
		{
			sessionData.EventWireSalt = null;
			sessionData.EventWireSaltPending = null;
			sessionData.EventSessionToBaseWire = null;
			sessionData.EventPayloadKey = null;
			sessionData.PendingToslotsArgs = null;
			if (sessionData.EventPayloadC2sNonceWindow == null)
			{
				sessionData.EventPayloadC2sNonceWindow = new EventPayloadC2sNonceWindow();
			}
			else
			{
				sessionData.EventPayloadC2sNonceWindow.Reset();
			}
			sessionData.EventPackUnwrapped = false;
		}
	}

	internal static void RefreshPayloadKey(SessionData sessionData, string? saltHex = null)
	{
		if (sessionData == null)
		{
			return;
		}
		string text = saltHex ?? sessionData.EventWireSalt ?? sessionData.EventWireSaltPending;
		if (string.IsNullOrEmpty(sessionData.EventToken) || string.IsNullOrEmpty(text))
		{
			sessionData.EventPayloadKey = null;
			if (sessionData.EventPayloadC2sNonceWindow == null)
			{
				sessionData.EventPayloadC2sNonceWindow = new EventPayloadC2sNonceWindow();
			}
			else
			{
				sessionData.EventPayloadC2sNonceWindow.Reset();
			}
			return;
		}
		byte[] array = EventPayloadCrypto.ParseSaltHex(text);
		if (array == null || string.IsNullOrEmpty(sessionData.EventToken))
		{
			sessionData.EventPayloadKey = null;
			if (sessionData.EventPayloadC2sNonceWindow == null)
			{
				sessionData.EventPayloadC2sNonceWindow = new EventPayloadC2sNonceWindow();
			}
			else
			{
				sessionData.EventPayloadC2sNonceWindow.Reset();
			}
		}
		else
		{
			sessionData.EventPayloadKey = EventPayloadCrypto.DeriveKey(sessionData.EventToken, array);
			if (sessionData.EventPayloadC2sNonceWindow == null)
			{
				sessionData.EventPayloadC2sNonceWindow = new EventPayloadC2sNonceWindow();
			}
			else
			{
				sessionData.EventPayloadC2sNonceWindow.Reset();
			}
		}
	}

	[CustomEvent("server.sessionWire.ack")]
	public void OnSessionWireAck(ExtPlayer player)
	{
		ConfirmSessionWire(player);
	}

	private static Dictionary<string, string> BuildSessionToBaseMap(string salt)
	{
		Dictionary<string, string> map = new Dictionary<string, string>(StringComparer.Ordinal);
		foreach (KeyValuePair<string, EventParser> @event in Events)
		{
			AddLogical(@event.Value.LogicalName);
		}
		foreach (string item in EventCatalog.EnumerateC2SNames())
		{
			AddLogical(item);
		}
		return map;
		void AddLogical(string? logical)
		{
			if (!string.IsNullOrEmpty(logical) && !EventNameHash.IsFixedBaseLogical(logical))
			{
				string text = EventNameHash.ToWire(logical);
				string key = EventNameHash.ToSessionWire(text, salt);
				map[key] = text;
			}
		}
	}

	private static string ResolveInboundWire(ExtPlayer player, string wireName)
	{
		if (string.IsNullOrEmpty(wireName))
		{
			return wireName;
		}
		if (Events.ContainsKey(wireName))
		{
			return wireName;
		}
		Dictionary<string, string> dictionary = (player?.GetSessionData())?.EventSessionToBaseWire;
		if (dictionary != null && dictionary.TryGetValue(wireName, out var value))
		{
			return value;
		}
		return wireName;
	}

	internal static string? ResolveResyncToken(string? sessionToken, string? pendingToken)
	{
		if (!string.IsNullOrEmpty(sessionToken))
		{
			return sessionToken;
		}
		if (!string.IsNullOrEmpty(pendingToken))
		{
			return pendingToken;
		}
		return null;
	}

	private static bool TryResyncEventToken(ExtPlayer? player)
	{
		if (player == null)
		{
			return false;
		}
		SessionData sessionData = player.GetSessionData();
		if (sessionData != null && (sessionData.EventsRejected || !sessionData.IsConnect))
		{
			return false;
		}
		string pendingToken = null;
		if (_pendingConnectTokens.TryGetValue(player.Value, out PendingConnectState value))
		{
			pendingToken = value?.Token;
		}
		string text = ResolveResyncToken(sessionData?.EventToken, pendingToken);
		if (string.IsNullOrEmpty(text))
		{
			return false;
		}
		try
		{
			SendClientStartThenResyncWire(player, text);
		}
		catch
		{
		}
		return true;
	}

	private static void HandleTokenMismatchReject(ExtPlayer? player, string eventName)
	{
		if (IsEventsRejected(player))
		{
			return;
		}
		int num = player?.Value ?? (-1);
		DateTime now = ServerTime.NowMsk;
		if (num >= 0)
		{
			MismatchState orAdd = _mismatchByPlayer.GetOrAdd(num, (int _) => new MismatchState
			{
				WindowStartMsk = now
			});
			lock (orAdd)
			{
				if ((now - orAdd.WindowStartMsk).TotalSeconds > 30.0)
				{
					orAdd.WindowStartMsk = now;
					orAdd.Count = 0;
				}
				orAdd.Count++;
				if (orAdd.Count >= 10)
				{
					HandleSecurityViolation(player, "mismatch_threshold", eventName, "reasonDetail=mismatch");
					orAdd.Count = 0;
					orAdd.WindowStartMsk = now;
					return;
				}
			}
		}
		bool flag = true;
		if (num >= 0 && _tokenResyncLogLastByPlayer.TryGetValue(num, out var value) && (now - value).TotalSeconds < 5.0)
		{
			flag = false;
		}
		if (flag)
		{
			if (num >= 0)
			{
				_tokenResyncLogLastByPlayer[num] = now;
			}
			bool flag2 = TryResyncEventToken(player);
			WriteSecurity(player, flag2 ? "token_resync_sent" : "token_mismatch_reject", eventName, "reasonDetail=mismatch", "log_only");
		}
	}

	private static void HandleEmptyServerToken(ExtPlayer? player, string eventName, string clientCode)
	{
		if (player == null || IsEventsRejected(player))
		{
			return;
		}
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null || !sessionData.IsConnect)
		{
			return;
		}
		int value = player.Value;
		DateTime nowMsk = ServerTime.NowMsk;
		bool flag = true;
		if (_tokenReissueLogLastByPlayer.TryGetValue(value, out var value2) && (nowMsk - value2).TotalSeconds < 3.0)
		{
			flag = false;
		}
		if (string.IsNullOrEmpty(ReissueEventToken(player)))
		{
			WriteSecurity(player, "invalid_token", eventName, "reasonDetail=empty_server_token reissue_failed", "log_only");
			return;
		}
		if (flag)
		{
			_tokenReissueLogLastByPlayer[value] = nowMsk;
			WriteSecurity(player, "token_reissue_empty", eventName, $"reasonDetail=empty_server_token clientCodeEmpty={string.IsNullOrEmpty(clientCode)}", "reissue_sent");
		}
		try
		{
			ClientEvents.client_eventToken_reissued(player);
		}
		catch
		{
		}
	}

	public static string GetCallbackCode()
	{
		return "2219045624";
	}

	private static object? GetMethodInstance(MethodInfo method)
	{
		Type declaringType = method.DeclaringType;
		if (declaringType == null)
		{
			return null;
		}
		return _instancesPerClass.GetOrAdd(declaringType, (Type t) => Activator.CreateInstance(t) ?? new object());
	}

	private static bool FixedTimeEquals(string a, string b)
	{
		if (a == null || b == null)
		{
			return false;
		}
		if (a.Length != b.Length)
		{
			return false;
		}
		Span<byte> span = stackalloc byte[Encoding.UTF8.GetByteCount(a)];
		Span<byte> span2 = stackalloc byte[Encoding.UTF8.GetByteCount(b)];
		Encoding.UTF8.GetBytes(a, span);
		Encoding.UTF8.GetBytes(b, span2);
		return CryptographicOperations.FixedTimeEquals(span, span2);
	}

	private static bool ValidateEventToken(ExtPlayer player, string clientCode)
	{
		if (string.IsNullOrEmpty(clientCode))
		{
			return false;
		}
		SessionData sessionData = player?.GetSessionData();
		if (sessionData != null && !string.IsNullOrEmpty(sessionData.EventToken))
		{
			return FixedTimeEquals(sessionData.EventToken, clientCode);
		}
		if (player != null && _pendingConnectTokens.TryGetValue(player.Value, out PendingConnectState value) && !string.IsNullOrEmpty(value.Token))
		{
			return FixedTimeEquals(value.Token, clientCode);
		}
		return false;
	}

	private static bool IsEventsRejected(ExtPlayer? player)
	{
		SessionData sessionData = player?.GetSessionData();
		if (sessionData != null)
		{
			if (!sessionData.EventsRejected)
			{
				return !sessionData.IsConnect;
			}
			return true;
		}
		return false;
	}

	private static string BuildSecurityContext(ExtPlayer? player, string? details, string? clientCode = null)
	{
		SessionData? sessionData = player?.GetSessionData();
		bool flag = sessionData != null;
		bool flag2 = player != null && _pendingConnectTokens.ContainsKey(player.Value);
		bool flag3 = !string.IsNullOrEmpty(sessionData?.EventToken);
		bool flag4 = flag3 | flag2;
		int valueOrDefault = (player?.GetCharacterData()?.AdminLVL).GetValueOrDefault();
		bool flag5 = sessionData?.IsConnect ?? false;
		bool flag6 = sessionData?.LoggedIn ?? false;
		string text = ((clientCode == null) ? "n/a" : string.IsNullOrEmpty(clientCode).ToString());
		string text2 = $"hasSession={flag} hasPending={flag2} hasToken={flag4} hasSessionToken={flag3} isConnect={flag5} loggedIn={flag6} clientCodeEmpty={text} adminLvl={valueOrDefault}";
		if (!string.IsNullOrEmpty(details))
		{
			return details + " | " + text2;
		}
		return text2;
	}

	private static string? AbsorbPayloadChunk(ExtPlayer player, string eventName, int frameId, int index, int total, string part)
	{
		int num = player.GetSessionData()?.SessionGeneration ?? 0;
		string key = $"{player.Value}:{num}:{eventName}:{frameId}";
		if (!_payloadChunks.TryAdd(player.Value, key, index, total, part, out string complete))
		{
			AsyncEventLog.NoteTransportDropped();
			return null;
		}
		return complete;
	}

	private static void TryNotifyEntityGone(ExtPlayer player, object?[] payload, int unresolvedIndex)
	{
		try
		{
			if (!(player == null) && player.Exists && payload != null && unresolvedIndex >= 0 && unresolvedIndex < payload.Length && SchemaWireValidator.TryGetUnresolvedEntity(payload[unresolvedIndex], out string kind, out int id) && !string.IsNullOrEmpty(kind) && id >= 0)
			{
				string key = $"{player.Value}|{kind}|{id}";
				DateTime nowMsk = ServerTime.NowMsk;
				if (!_entityGoneThrottle.TryGetValue(key, out var value) || !((nowMsk - value).TotalSeconds < 2.0))
				{
					_entityGoneThrottle[key] = nowMsk;
					ClientEvents.client_entityGone(player, kind, id);
				}
			}
		}
		catch
		{
		}
	}

	private static bool IsBase64UrlCharset(string value)
	{
		foreach (char c in value)
		{
			if ((c < 'A' || c > 'Z') && (c < 'a' || c > 'z') && (c < '0' || c > '9') && c != '-' && c != '_')
			{
				return false;
			}
		}
		return true;
	}

	private static void WriteSecurity(ExtPlayer? player, string reason, string? eventName, string? details, string action, string? clientCode = null)
	{
		EventSecurityLog.WriteDaySummaryIfNeeded();
		EventSecurityLog.Write(player, reason, eventName ?? string.Empty, BuildSecurityContext(player, details, clientCode), action);
	}

	private static void TryResyncPayloadKey(ExtPlayer player)
	{
		if (player == null || !player.Exists)
		{
			return;
		}
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null || sessionData.EventsRejected || !sessionData.IsConnect)
		{
			return;
		}
		string text = sessionData.EventWireSalt ?? sessionData.EventWireSaltPending;
		if (string.IsNullOrEmpty(text) || string.IsNullOrEmpty(sessionData.EventToken))
		{
			return;
		}
		RefreshPayloadKey(sessionData, text);
		if (sessionData.EventPayloadKey == null || sessionData.EventPayloadKey.Length != 32)
		{
			return;
		}
		try
		{
			ClientEvent.EventSync(player, "client.sessionWire.activate", text);
		}
		catch (Exception arg)
		{
			_logger.Write($"TryResyncPayloadKey: {arg}");
		}
	}

	private static void HandleBadBlobDecrypt(ExtPlayer player, string eventName, string reasonDetail, string? clientCode)
	{
		if (player == null || IsEventsRejected(player))
		{
			HandleSecurityViolation(player, "payload_decrypt", eventName, "reasonDetail=" + reasonDetail, clientCode);
			return;
		}
		int value = player.Value;
		DateTime now = ServerTime.NowMsk;
		MismatchState orAdd = _badBlobByPlayer.GetOrAdd(value, (int _) => new MismatchState
		{
			WindowStartMsk = now
		});
		bool flag = false;
		lock (orAdd)
		{
			if ((now - orAdd.WindowStartMsk).TotalSeconds > 30.0)
			{
				orAdd.WindowStartMsk = now;
				orAdd.Count = 0;
			}
			orAdd.Count++;
			flag = orAdd.Count >= 3;
		}
		if (flag)
		{
			HandleSecurityViolation(player, "payload_decrypt", eventName, "reasonDetail=" + reasonDetail, clientCode);
			return;
		}
		WriteSecurity(player, "payload_decrypt", eventName, "reasonDetail=" + reasonDetail + " soft_resync", "log_only", clientCode);
		TryResyncPayloadKey(player);
	}

	private static void HandleSecurityViolation(ExtPlayer? player, string reason, string? eventName, string? details = null, string? clientCode = null)
	{
		if (IsEventsRejected(player))
		{
			return;
		}
		EventSecurityAction action = EventSecurityPolicy.GetAction(reason);
		bool flag = action == EventSecurityAction.Kick;
		CharacterData characterData = player?.GetCharacterData();
		bool flag2 = flag && characterData != null && characterData.AdminLVL >= 1 && player != null && !_pendingConnectTokens.ContainsKey(player.Value);
		bool kicked = false;
		if (flag && player != null && !flag2 && !_pendingConnectTokens.ContainsKey(player.Value))
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null && !string.IsNullOrEmpty(sessionData.EventToken) && sessionData.IsConnect)
			{
				kicked = true;
				RevokeEventToken(player);
				try
				{
					int kickPlayerId = player.Value;
					int kickGen = player.SessionData?.SessionGeneration ?? 0;
					bool kickRequireGen = player.SessionData != null;
					Trigger.SetMainTask(() =>
					{
						try
						{
							if (Trigger.TryResolvePlayer(kickPlayerId, kickGen, kickRequireGen, out ExtPlayer player2))
							{
								player2.Kick("Event security violation");
							}
						}
						catch
						{
						}
					}, "HandleSecurityViolation", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\CustomEvents\\CustomEventManager.cs", 1002);
				}
				catch
				{
				}
			}
		}
		string action2 = (flag2 ? "admin_soft_drop" : EventSecurityPolicy.ActionTagFor(action, kicked));
		WriteSecurity(player, reason, eventName, details, action2, clientCode);
	}

	private static string MaskSensitiveLogValue(object? value)
	{
		if (value == null)
		{
			return "null";
		}
		if (value is string input)
		{
			return MaskSensitiveString(input);
		}
		try
		{
			return MaskSensitiveString(JsonConvert.SerializeObject(value));
		}
		catch
		{
			return value.ToString() ?? "null";
		}
	}

	private static string MaskSensitiveString(string input)
	{
		if (string.IsNullOrEmpty(input))
		{
			return input;
		}
		return Regex.Replace(Regex.Replace(input, "(pass(word)?|email|sum|amount|token)\\s*[=:]\\s*[^&\\s\"']+", "$1=***", RegexOptions.IgnoreCase), "\"(pass(word)?|email|sum|amount|token)\"\\s*:\\s*\"[^\"]*\"", "\"$1\":\"***\"", RegexOptions.IgnoreCase);
	}

	private static void LogUnknownEvent(ExtPlayer player, string transportWire, string resolvedWire)
	{
		bool num = !string.IsNullOrEmpty(transportWire) && !string.IsNullOrEmpty(resolvedWire) && !string.Equals(transportWire, resolvedWire, StringComparison.Ordinal);
		string text = null;
		string value2;
		if (!string.IsNullOrEmpty(resolvedWire) && BaseWireToLogical.TryGetValue(resolvedWire, out string value))
		{
			text = value;
		}
		else if (!string.IsNullOrEmpty(transportWire) && BaseWireToLogical.TryGetValue(transportWire, out value2))
		{
			text = value2;
		}
		string text2;
		if (!num && text == null)
		{
			text2 = "session_unmap";
		}
		else
		{
			text2 = ((text == null) ? "unknown_base" : "handler_missing");
		}
		string eventName = text ?? resolvedWire ?? transportWire ?? string.Empty;
		string details = "reasonDetail=" + text2 + " transport=" + transportWire + " resolved=" + resolvedWire + " logical=" + (text ?? "n/a");
		WriteSecurity(player, "unknown_event", eventName, details, "log_only");
		if (text2 == "handler_missing" && !string.IsNullOrEmpty(text))
		{
			_logger.Write("schema_c2s_unregistered handler missing for " + text);
		}
		int num2 = player?.Value ?? (-1);
		if (num2 < 0)
		{
			return;
		}
		DateTime now = ServerTime.NowMsk;
		MismatchState orAdd = _unknownByPlayer.GetOrAdd(num2, (int _) => new MismatchState
		{
			WindowStartMsk = now
		});
		lock (orAdd)
		{
			if ((now - orAdd.WindowStartMsk).TotalSeconds > 60.0)
			{
				orAdd.WindowStartMsk = now;
				orAdd.Count = 0;
			}
			orAdd.Count++;
			if (orAdd.Count >= 25)
			{
				HandleSecurityViolation(player, "unknown_event_threshold", eventName, "reasonDetail=unknown_event");
				orAdd.Count = 0;
				orAdd.WindowStartMsk = now;
			}
		}
	}

	private static void LogSchemaMismatch(ExtPlayer player, string eventName, string detail)
	{
		WriteSecurity(player, "schema_mismatch", eventName, "reasonDetail=" + detail, "log_only");
		_logger.Write("schema_mismatch " + eventName + ": " + detail);
		int num = player?.Value ?? (-1);
		if (num < 0)
		{
			return;
		}
		DateTime now = ServerTime.NowMsk;
		MismatchState orAdd = _schemaMismatchByPlayer.GetOrAdd(num, (int _) => new MismatchState
		{
			WindowStartMsk = now
		});
		lock (orAdd)
		{
			if ((now - orAdd.WindowStartMsk).TotalSeconds > 60.0)
			{
				orAdd.WindowStartMsk = now;
				orAdd.Count = 0;
			}
			orAdd.Count++;
			if (EventSecurityPolicy.SchemaMismatchKickEnabled && orAdd.Count >= 40)
			{
				HandleSecurityViolation(player, "schema_mismatch_threshold", eventName, "reasonDetail=" + detail);
				orAdd.Count = 0;
				orAdd.WindowStartMsk = now;
			}
		}
	}

	private static void LogIncomingEvent(ExtPlayer player, string eventName, object?[] parameters)
	{
		try
		{
			if (Main.ServerSettings.EventWireLogEnabled && !string.IsNullOrEmpty(eventName) && parameters != null)
			{
				EnqueueWireLog("CustomEventsFromPlayers.txt", player, eventName, parameters, 0);
			}
		}
		catch (Exception arg)
		{
			_logger.Write($"LogIncomingEvent Error: {arg}");
		}
	}

	internal static void LogOutgoingEvent(ExtPlayer player, string eventName, object?[] parameters)
	{
		try
		{
			if (Main.ServerSettings.EventWireLogEnabled && !(player == null) && !string.IsNullOrEmpty(eventName) && !_outgoingLogBlacklist.Contains(eventName))
			{
				EnqueueWireLog("CustomEventsToPlayers.txt", player, eventName, parameters ?? Array.Empty<object>(), 4096);
			}
		}
		catch (Exception arg)
		{
			_logger.Write($"LogOutgoingEvent Error: {arg}");
		}
	}

	private static void EnqueueWireLog(string fileName, ExtPlayer player, string eventName, object?[] parameters, int maxParamsChars)
	{
		bool flag = _piiEventNames.Contains(eventName) || eventName.Contains("password", StringComparison.OrdinalIgnoreCase) || eventName.Contains("recovery", StringComparison.OrdinalIgnoreCase) || eventName.Contains("bank", StringComparison.OrdinalIgnoreCase) || eventName.Equals("client.start", StringComparison.Ordinal) || eventName.Equals("client.pack.unwrap", StringComparison.Ordinal);
		bool flag2 = player.GetSessionData()?.EventPayloadKey != null && EventNameHash.MustSealPayload(payloadKeyPresent: true, eventName);
		object[] array = new object[parameters.Length];
		for (int i = 0; i < parameters.Length; i++)
		{
			if (parameters[i] is Player player2)
			{
				array[i] = $"Player({player2.Value}:{player2.Name})";
			}
			else if (parameters[i] is Vehicle vehicle)
			{
				array[i] = $"Vehicle({vehicle.Value}:{vehicle.NumberPlate})";
			}
			else if (flag | flag2)
			{
				array[i] = MaskSensitiveLogValue(parameters[i]);
			}
			else if (parameters[i] is string { Length: >48 } text && text.IndexOf(' ') < 0 && text.IndexOf('.') < 0)
			{
				array[i] = MaskSensitiveLogValue(text);
			}
			else if (parameters[i] is string || parameters[i] == null || parameters[i] is ValueType)
			{
				array[i] = parameters[i];
			}
			else
			{
				array[i] = parameters[i]?.GetType().Name ?? "null";
			}
		}
		AsyncEventLog.EnqueuePlayerEvent(fileName, player.Name ?? "?", player.Value, eventName, array, maxParamsChars);
	}

	[RemoteEvent("2219045624")]
	public void CallLocal(ExtPlayer player, params object[] arguments)
	{
		try
		{
			EventSecurityLog.WriteDaySummaryIfNeeded();
			if (player == null || arguments == null || arguments.Length < 2)
			{
				HandleSecurityViolation(player, "invalid_arguments", (arguments == null) ? null : arguments[0]?.ToString(), "missing_fields");
			}
			else
			{
				if (IsEventsRejected(player))
				{
					return;
				}
				string text = arguments[0]?.ToString() ?? string.Empty;
				string text2 = arguments[1]?.ToString() ?? string.Empty;
				string text3 = ResolveInboundWire(player, text);
				SessionData sessionData = player.GetSessionData();
				bool flag = sessionData != null && !string.IsNullOrEmpty(sessionData.EventToken);
				bool flag2 = _pendingConnectTokens.ContainsKey(player.Value);
				if (!ValidateEventToken(player, text2))
				{
					if (flag | flag2)
					{
						HandleTokenMismatchReject(player, text3);
					}
					else if (sessionData != null && sessionData.IsConnect && !sessionData.EventsRejected)
					{
						HandleEmptyServerToken(player, text3, text2);
					}
					return;
				}
				if (!flag && !flag2)
				{
					HandleSecurityViolation(player, "missing_session", text3, "reasonDetail=missing_session", text2);
					return;
				}
				Events.TryGetValue(text3, out EventParser value);
				string text4 = value?.LogicalName ?? text3;
				int num = arguments.Length - 2;
				long num2 = (long)text.Length + (long)text2.Length;
				if (num > 128)
				{
					AsyncEventLog.NoteTransportDropped();
					return;
				}
				for (int i = 2; i < arguments.Length; i++)
				{
					num2 += ((arguments[i] is string text5) ? text5.Length : 64);
				}
				bool control = text4 == "UnSpectate" || text4 == "UnVanish" || text4 == "admin.worldFly.exit";
				if (!TransportBudget.TryConsume(player.Value, sessionData?.SessionGeneration ?? 0, num2, control))
				{
					AsyncEventLog.NoteTransportDropped();
					return;
				}
				if (value == null)
				{
					LogUnknownEvent(player, text, text3);
					return;
				}
				object[] array = new object[num];
				for (int j = 2; j < arguments.Length; j++)
				{
					array[j - 2] = arguments[j];
				}
				if (EventNameHash.MustSealPayload(sessionData?.EventPayloadKey != null, text4))
				{
					if (array.Length != 1 || !(array[0] is string text6) || string.IsNullOrEmpty(text6))
					{
						HandleSecurityViolation(player, "payload_decrypt", text4, "reasonDetail=missing_blob", text2);
						return;
					}
					if (text6.Length > 6000)
					{
						HandleSecurityViolation(player, "payload_decrypt", text4, "reasonDetail=blob_too_large", text2);
						return;
					}
					if (sessionData == null)
					{
						HandleSecurityViolation(player, "payload_decrypt", text4, "reasonDetail=missing_session", text2);
						return;
					}
					byte[] eventPayloadKey = sessionData.EventPayloadKey;
					if (eventPayloadKey == null || eventPayloadKey.Length != 32)
					{
						HandleSecurityViolation(player, "payload_decrypt", text4, "reasonDetail=missing_key", text2);
						return;
					}
					object[] array2 = EventPayloadCrypto.Open(eventPayloadKey, text6, out byte[] nonceOut);
					if (array2 == null)
					{
						HandleBadBlobDecrypt(player, text4, "bad_blob", text2);
						return;
					}
					if (nonceOut == null || !EventPayloadCrypto.TryReadC2sCounter(nonceOut, out var counter))
					{
						HandleSecurityViolation(player, "payload_replay", text4, "reasonDetail=bad_nonce", text2);
						return;
					}
					if (sessionData.EventPayloadC2sNonceWindow == null)
					{
						sessionData.EventPayloadC2sNonceWindow = new EventPayloadC2sNonceWindow();
					}
					EventPayloadNonceAccept eventPayloadNonceAccept = sessionData.EventPayloadC2sNonceWindow.TryAccept(counter);
					if (eventPayloadNonceAccept != EventPayloadNonceAccept.Ok)
					{
						HandleSecurityViolation(player, "payload_replay", text4, "reasonDetail=" + eventPayloadNonceAccept switch
						{
							EventPayloadNonceAccept.WindowRewind => "window_rewind", 
							EventPayloadNonceAccept.ExactReplay => "exact_replay", 
							_ => "bad_nonce", 
						}, text2);
						return;
					}
					if (EventPayloadCrypto.TryParseChunkFrame(array2, out int frameId, out int index, out int total, out string part))
					{
						if (part == null)
						{
							return;
						}
						string text7 = AbsorbPayloadChunk(player, text4, frameId, index, total, part);
						if (text7 == null)
						{
							return;
						}
						array2 = EventPayloadCrypto.Open(eventPayloadKey, text7, out byte[] nonceOut2);
						if (array2 == null)
						{
							HandleBadBlobDecrypt(player, text4, "bad_blob_chunked", text2);
							return;
						}
						if (nonceOut2 == null || !EventPayloadCrypto.TryReadC2sCounter(nonceOut2, out var counter2))
						{
							HandleSecurityViolation(player, "payload_replay", text4, "reasonDetail=bad_nonce_chunked", text2);
							return;
						}
						EventPayloadNonceAccept eventPayloadNonceAccept2 = sessionData.EventPayloadC2sNonceWindow.TryAccept(counter2);
						if (eventPayloadNonceAccept2 != EventPayloadNonceAccept.Ok)
						{
							HandleSecurityViolation(player, "payload_replay", text4, "reasonDetail=" + eventPayloadNonceAccept2 switch
							{
								EventPayloadNonceAccept.WindowRewind => "window_rewind", 
								EventPayloadNonceAccept.ExactReplay => "exact_replay", 
								_ => "bad_nonce", 
							} + "_chunked", text2);
							return;
						}
					}
					array = array2;
				}
				else if (sessionData?.EventPayloadKey != null && EventNameHash.AllowsPlaintextPayload(text4) && array.Length == 1 && array[0] is string { Length: >48 } text8 && text8[0] != '{' && text8[0] != '[' && IsBase64UrlCharset(text8))
				{
					WriteSecurity(player, "payload_decrypt", text4, "reasonDetail=unexpected_blob_on_plaintext", "log_only", text2);
				}
				if (!player.IsAccountData() && !EventSecurityPolicy.PreAuthEvents.Contains(text4))
				{
					WriteSecurity(player, "pre_auth_denied", text4, "reasonDetail=pre_auth_denied", "log_only");
					return;
				}
				if (!EventPrivilegedAccess.TryAuthorize(player, text4, out string reasonDetail))
				{
					if (string.Equals(reasonDetail, "invisible_denied", StringComparison.Ordinal))
					{
						EventPrivilegedAccess.SyncClient(player);
						AdminWorldIsolation.ForceExitGameplayGhost(player);
					}
					if (!EventRateBudget.TryConsume(player, text4, array, out var kickThreshold))
					{
						if (kickThreshold)
						{
							HandleSecurityViolation(player, "event_flood_threshold", text4, "reasonDetail=admin_event_denied " + EventRateBudget.Describe(player), text2);
						}
						else
						{
							WriteSecurity(player, "event_flood", text4, "reasonDetail=admin_event_denied " + EventRateBudget.Describe(player), "log_only", text2);
						}
					}
					else
					{
						WriteSecurity(player, "admin_event_denied", text4, "reasonDetail=" + (reasonDetail ?? "admin_event_denied"), "log_only");
					}
					return;
				}
				if (SchemaWireValidator.HasUnresolvedEntity(text4, array, out var index2))
				{
					if (!EventRateBudget.TryConsume(player, text4, array, out var kickThreshold2))
					{
						if (kickThreshold2)
						{
							HandleSecurityViolation(player, "event_flood_threshold", text4, "reasonDetail=entity_unresolved " + EventRateBudget.Describe(player), text2);
						}
						else
						{
							WriteSecurity(player, "event_flood", text4, "reasonDetail=entity_unresolved " + EventRateBudget.Describe(player), "log_only", text2);
						}
					}
					else
					{
						TryNotifyEntityGone(player, array, index2);
						WriteSecurity(player, "entity_unresolved", text4, $"reasonDetail=null:a{index2}", "entity_soft_drop");
					}
					return;
				}
				if (!SchemaWireValidator.TryMatch(text4, array, out string reason))
				{
					LogSchemaMismatch(player, text4, reason ?? "schema_mismatch");
					return;
				}
				if (EventRateBudget.TryConsume(player, text4, array, out var kickThreshold3))
				{
					object[] array3 = array ?? Array.Empty<object>();
					if (!_logBlacklist.Contains(text4))
					{
						LogIncomingEvent(player, text4, array3);
					}
					long tickCount = Environment.TickCount64;
					long seq = MainThreadFlightTracker.Begin(MainThreadFlightTracker.Kind.CustomEvent, text4, 0L);
					try
					{
						value.Execute(player, array3);
						return;
					}
					finally
					{
						MainThreadFlightTracker.End(seq, MainThreadFlightTracker.Kind.CustomEvent, text4, 0L);
						MainThreadLagTracker.ObserveCallback(text4, 0L, Environment.TickCount64 - tickCount);
					}
				}
				if (kickThreshold3)
				{
					HandleSecurityViolation(player, "event_flood_threshold", text4, "reasonDetail=event_flood " + EventRateBudget.Describe(player), text2);
				}
				else
				{
					WriteSecurity(player, "event_flood", text4, "reasonDetail=event_flood " + EventRateBudget.Describe(player), "log_only", text2);
				}
			}
		}
		catch (Exception ex)
		{
			_logger.Write("CallLocal: " + ex.ToString());
		}
	}
}
