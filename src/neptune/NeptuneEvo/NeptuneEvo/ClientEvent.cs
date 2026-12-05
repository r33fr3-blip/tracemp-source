using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading;
using GTANetworkAPI;
using GTANetworkMethods;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using Redage.SDK;

namespace NeptuneEvo;

public class ClientEvent : Script
{
	private const string _eventName = "1427950851";

	private static readonly HashSet<string> _unreliableDownEvents;

	private static Action<GTANetworkAPI.Player, string, object[]>? _unreliableSender;

	private static int _unreliableEnabled;

	private static int _loggedUnreliableStatus;

	private static int _payloadChunkFrameId;

	private const int ClientEventFanoutBatchSize = 8;

	private static int _fanoutSeq;

	internal static bool UnreliableTransportAvailable => Interlocked.CompareExchange(ref _unreliableEnabled, 0, 0) == 1;

	static ClientEvent()
	{
		_unreliableDownEvents = new HashSet<string>(StringComparer.Ordinal)
		{
			"client.fpsync.update", "setPlayerPropIndex", "setPlayerPropIndexForeach", "client.addHit", "client.anticheat.tac.vitalSync", "client.livestream.updateHud", "VehStream_SetVehicleIndicatorLights", "VehStream_SetIndicatorLightsData", "VehStream_SetSirenSound", "VehStream_updateSirenStatus",
			"VehStream_SetVehicleHeadLightColor", "syncSirenSound", "setZoneFlash", "setZoneColor", "changeBlipAlpha", "changeBlipColor", "client.clothes.setPropIndex", "client.clothes.setComponentVariation", "client.clothes.setDecoration", "client.clothes.setEyeColor",
			"client.clothes.setHairColor", "client.clothes.setHeadOverlay", "client.clothes.setHeadOverlayColor", "client.particleEffect", "client.pet.setEat", "voice.resetListeners", "UpdateVoiceRadio"
		};
		_unreliableSender = ResolveUnreliableSender(out var available);
		Interlocked.Exchange(ref _unreliableEnabled, available ? 1 : 0);
		if (!available)
		{
			LogUnreliableStatus("unavailable at resolve; using reliable fallback");
		}
	}

	internal static bool IsUnreliableDownEvent(string eventName)
	{
		if (!string.IsNullOrEmpty(eventName))
		{
			return _unreliableDownEvents.Contains(eventName);
		}
		return false;
	}

	private static void LogUnreliableStatus(string message)
	{
		if (Interlocked.Exchange(ref _loggedUnreliableStatus, 1) == 0)
		{
			Console.WriteLine("ClientEvent: unreliable down transport " + message);
		}
	}

	private static void DisableUnreliable(Exception ex)
	{
		Interlocked.Exchange(ref _unreliableEnabled, 0);
		LogUnreliableStatus("disabled after invoke failure: " + ex.GetType().Name + ": " + ex.Message);
	}

	private static IEnumerable<Type> EnumerateTypeHierarchy(Type type)
	{
		Type t = type;
		while (t != null)
		{
			yield return t;
			t = t.BaseType;
		}
		if (!(type == null))
		{
			Type[] interfaces = type.GetInterfaces();
			for (int i = 0; i < interfaces.Length; i++)
			{
				yield return interfaces[i];
			}
		}
	}

	private static MethodInfo? FindMethod(Type type, string name, BindingFlags flags, Func<MethodInfo, bool> match)
	{
		foreach (Type item in EnumerateTypeHierarchy(type))
		{
			MethodInfo[] methods;
			try
			{
				methods = item.GetMethods(flags);
			}
			catch
			{
				continue;
			}
			MethodInfo[] array = methods;
			foreach (MethodInfo methodInfo in array)
			{
				if (methodInfo.Name != name)
				{
					continue;
				}
				try
				{
					if (match(methodInfo))
					{
						return methodInfo;
					}
				}
				catch
				{
				}
			}
		}
		return null;
	}

	private static bool IsPlayerParam(ParameterInfo p)
	{
		return typeof(GTANetworkAPI.Player).IsAssignableFrom(p.ParameterType);
	}

	private static bool IsParamsObjectArray(ParameterInfo p)
	{
		if (!(p.ParameterType == typeof(object[])))
		{
			return p.GetCustomAttributes(typeof(ParamArrayAttribute), inherit: false).Length != 0;
		}
		return true;
	}

	private static bool IsArityMismatch(Exception ex)
	{
		for (Exception ex2 = ex; ex2 != null; ex2 = ex2.InnerException)
		{
			if (ex2 is TargetParameterCountException)
			{
				return true;
			}
		}
		return false;
	}

	private static object[] FlattenInvokeArgs(object[] prefix, object[] args)
	{
		if (args == null)
		{
			args = Array.Empty<object>();
		}
		if (args.Length == 0)
		{
			return prefix;
		}
		object[] array = new object[prefix.Length + args.Length];
		Array.Copy(prefix, 0, array, 0, prefix.Length);
		Array.Copy(args, 0, array, prefix.Length, args.Length);
		return array;
	}

	private static Action<GTANetworkAPI.Player, string, object[]>? BindInvoker(MethodInfo method, object? instanceTarget)
	{
		ParameterInfo[] parameters = method.GetParameters();
		object target = (method.IsStatic ? null : instanceTarget);
		if (parameters.Length == 3 && IsPlayerParam(parameters[0]) && parameters[1].ParameterType == typeof(string) && IsParamsObjectArray(parameters[2]))
		{
			return (GTANetworkAPI.Player player, string name, object[] args) =>
			{
				object[] array = args ?? Array.Empty<object>();
				try
				{
					method.Invoke(target, FlattenInvokeArgs(new object[2] { player, name }, array));
				}
				catch (Exception ex) when (IsArityMismatch(ex))
				{
					method.Invoke(target, new object[3] { player, name, array });
				}
			};
		}
		if (parameters.Length == 2 && parameters[0].ParameterType == typeof(string) && IsParamsObjectArray(parameters[1]))
		{
			return (GTANetworkAPI.Player player, string name, object[] args) =>
			{
				object[] array = args ?? Array.Empty<object>();
				try
				{
					method.Invoke(player, FlattenInvokeArgs(new object[1] { name }, array));
				}
				catch (Exception ex) when (IsArityMismatch(ex))
				{
					method.Invoke(player, new object[2] { name, array });
				}
			};
		}
		return null;
	}

	private static Action<GTANetworkAPI.Player, string, object[]>? ResolveUnreliableSender(out bool available)
	{
		available = false;
		try
		{
			GTANetworkMethods.ClientEvent clientEvent = NAPI.ClientEvent;
			if (clientEvent != null)
			{
				MethodInfo methodInfo = FindMethod(clientEvent.GetType(), "TriggerClientEventUnreliable", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.FlattenHierarchy, (MethodInfo m) =>
				{
					ParameterInfo[] parameters = m.GetParameters();
					return parameters.Length == 3 && IsPlayerParam(parameters[0]) && parameters[1].ParameterType == typeof(string) && IsParamsObjectArray(parameters[2]);
				});
				if (methodInfo != null)
				{
					Action<GTANetworkAPI.Player, string, object[]> action = BindInvoker(methodInfo, clientEvent);
					if (action != null)
					{
						available = true;
						return action;
					}
				}
			}
		}
		catch (Exception ex)
		{
			Console.WriteLine("ClientEvent.ResolveUnreliableSender(NAPI): " + ex.Message);
		}
		try
		{
			string[] array = new string[2] { "TriggerEventUnreliable", "CallUnreliable" };
			foreach (string name in array)
			{
				MethodInfo methodInfo2 = FindMethod(typeof(GTANetworkAPI.Player), name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.FlattenHierarchy, (MethodInfo m) =>
				{
					ParameterInfo[] parameters = m.GetParameters();
					return parameters.Length == 2 && parameters[0].ParameterType == typeof(string) && IsParamsObjectArray(parameters[1]);
				});
				if (!(methodInfo2 == null))
				{
					Action<GTANetworkAPI.Player, string, object[]> action2 = BindInvoker(methodInfo2, null);
					if (action2 != null)
					{
						available = true;
						return action2;
					}
				}
			}
		}
		catch (Exception ex2)
		{
			Console.WriteLine("ClientEvent.ResolveUnreliableSender(Player): " + ex2.Message);
		}
		return null;
	}

	private static void SendEnvelope(ExtPlayer player, string logicalEventName, object[] parameters)
	{
		if (parameters == null || parameters.Length == 0)
		{
			return;
		}
		if (IsUnreliableDownEvent(logicalEventName) && UnreliableTransportAvailable && _unreliableSender != null)
		{
			try
			{
				_unreliableSender(player, "1427950851", parameters);
				return;
			}
			catch (Exception ex)
			{
				DisableUnreliable((ex is TargetInvocationException { InnerException: not null } ex2) ? ex2.InnerException : ex);
			}
		}
		NAPI.ClientEvent.TriggerClientEvent(player, "1427950851", parameters);
	}

	private static bool SendChunkedSealedBlob(ExtPlayer player, string logicalEventName, string transportWire, string eventToken, byte[] key, string sealedBlob)
	{
		int num = Interlocked.Increment(ref _payloadChunkFrameId);
		int num2 = 4000;
		for (int i = 0; i < 8; i++)
		{
			int num3 = (sealedBlob.Length + num2 - 1) / num2;
			if (num3 < 1)
			{
				num3 = 1;
			}
			if (num3 > 256)
			{
				Console.WriteLine($"ClientEvent chunk total out of range ({num3}>{256}) for {logicalEventName} ({sealedBlob.Length} sealed chars)");
				return false;
			}
			string[] array = new string[num3];
			bool flag = true;
			for (int j = 0; j < num3; j++)
			{
				int num4 = j * num2;
				int length = Math.Min(num2, sealedBlob.Length - num4);
				string text = sealedBlob.Substring(num4, length);
				string text2;
				try
				{
					text2 = EventPayloadCrypto.Seal(key, new object[5] { "__npc", num, j, num3, text });
				}
				catch (Exception ex)
				{
					Console.WriteLine("ClientEvent chunk seal failed: " + ex.Message);
					return false;
				}
				if (text2.Length > 6000)
				{
					flag = false;
					break;
				}
				array[j] = text2;
			}
			if (flag)
			{
				for (int k = 0; k < num3; k++)
				{
					SendEnvelope(player, logicalEventName, new object[3]
					{
						transportWire,
						eventToken,
						array[k]
					});
				}
				AsyncEventLog.NoteTransportChunked();
				return true;
			}
			int num5 = num2 * 4 / 5;
			if (num5 >= num2)
			{
				num5 = num2 - 1;
			}
			if (num5 < 256)
			{
				Console.WriteLine($"ClientEvent chunk frame exceeds MaxSealedBlobChars ({sealedBlob.Length} sealed chars)");
				return false;
			}
			num2 = num5;
		}
		return false;
	}

	public static void Event(ExtPlayer player, string eventName, params object[] args)
	{
		if (player == null)
		{
			return;
		}
		if (Trigger.IsOnMainThread)
		{
			EventInternal(player, eventName, args);
			return;
		}
		int playerId = player.Value;
		int gen = player.SessionData?.SessionGeneration ?? 0;
		bool requireGen = player.SessionData != null;
		Trigger.SetMainTask(() =>
		{
			if (Trigger.TryResolvePlayer(playerId, gen, requireGen, out ExtPlayer player2))
			{
				EventInternal(player2, eventName, args);
			}
		}, "Event", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\CustomEvents\\ClientEvent.cs", 369);
	}

	public static void EventSync(ExtPlayer player, string eventName, params object[] args)
	{
		EventInternal(player, eventName, args);
	}

	internal static bool TryEventSync(ExtPlayer player, string eventName, params object[] args)
	{
		return EventInternal(player, eventName, args);
	}

	public static void EventInRange(Vector3 pos, float range, string eventName, params object[] args)
	{
		SchedulePoolFanout(0, eventName, args, (GTANetworkAPI.Player p) => p != null && p.Exists && p.Position.DistanceTo(pos) <= range);
	}

	public static void EventForAll(string eventName, params object[] args)
	{
		SchedulePoolFanout(0, eventName, args, (GTANetworkAPI.Player p) => p != null && p.Exists);
	}

	public static void EventToPlayers(GTANetworkAPI.Player[] players, string eventName, params object[] args)
	{
		if (players != null && players.Length != 0)
		{
			SchedulePlayerEventBatch(players, 0, eventName, args);
		}
	}

	public static void EventInDimension(uint dim, string eventName, params object[] args)
	{
		SchedulePoolFanout(0, eventName, args, (GTANetworkAPI.Player p) => p != null && p.Exists && p.Dimension == dim);
	}

	private static void SchedulePoolFanout(int poolIndex, string eventName, object[] args, Func<GTANetworkAPI.Player, bool> include)
	{
		int num = Interlocked.Increment(ref _fanoutSeq);
		MainThreadDispatcher.EnqueueBackground($"EventFanout:{eventName}:{num}", () =>
		{
			List<GTANetworkAPI.Player> allPlayers = NAPI.Pools.GetAllPlayers();
			int num2 = 0;
			for (int i = poolIndex; i < allPlayers.Count; i++)
			{
				GTANetworkAPI.Player player = allPlayers[i];
				if (include(player))
				{
					ExtPlayer extPlayer = ExtPlayer.FromPlayer(player);
					if (!(extPlayer == null))
					{
						EventInternal(extPlayer, eventName, args);
						num2++;
						if (num2 >= 8 && i + 1 < allPlayers.Count)
						{
							SchedulePoolFanout(i + 1, eventName, args, include);
							break;
						}
					}
				}
			}
		}, "EventFanout:" + eventName, MainThreadFlightTracker.Kind.SetMainTask);
	}

	private static void SchedulePlayerEventBatch(GTANetworkAPI.Player[] players, int offset, string eventName, object[] args)
	{
		int num = Interlocked.Increment(ref _fanoutSeq);
		MainThreadDispatcher.EnqueueBackground($"EventBatch:{eventName}:{num}", () =>
		{
			if (players != null && players.Length != 0)
			{
				int num2 = Math.Min(offset + 8, players.Length);
				for (int i = offset; i < num2; i++)
				{
					GTANetworkAPI.Player player = players[i];
					if (!(player == null) && player.Exists)
					{
						ExtPlayer extPlayer = ExtPlayer.FromPlayer(player);
						if (!(extPlayer == null))
						{
							EventInternal(extPlayer, eventName, args);
						}
					}
				}
				if (num2 < players.Length)
				{
					SchedulePlayerEventBatch(players, num2, eventName, args);
				}
			}
		}, "EventBatch:" + eventName, MainThreadFlightTracker.Kind.SetMainTask);
	}

	private static bool EventInternal(ExtPlayer player, string eventName, object[] args)
	{
		if (player == null || !player.Exists)
		{
			return false;
		}
		SessionData sessionData = player.GetSessionData();
		bool flag;
		switch (eventName)
		{
		case "client.kick":
		case "client.ban":
		case "client.hardban":
			flag = true;
			break;
		default:
			flag = false;
			break;
		}
		bool flag2 = flag;
		if (sessionData != null && (sessionData.EventsRejected || !sessionData.IsConnect) && !flag2)
		{
			return false;
		}
		if (sessionData != null && sessionData.EventWireOutboundBlocked && !EventNameHash.AllowsPlaintextPayload(eventName))
		{
			return false;
		}
		string text = CustomEventManager.TryGetEventToken(player);
		if (string.IsNullOrEmpty(text))
		{
			if (sessionData != null && sessionData.IsConnect && !sessionData.EventsRejected)
			{
				text = CustomEventManager.ReissueEventToken(player);
			}
			if (string.IsNullOrEmpty(text))
			{
				return false;
			}
		}
		args = TrimTrailingNullArgs(args);
		CustomEventManager.LogOutgoingEvent(player, eventName, args);
		object[] parameters = GetParameters(player, eventName, args, text);
		if (parameters == null)
		{
			return false;
		}
		if (parameters.Length == 3 && parameters[2] is string { Length: >6000 } text2)
		{
			byte[] array = player.GetSessionData()?.EventPayloadKey;
			if (array != null && array.Length == 32 && parameters[0] is string transportWire && parameters[1] is string eventToken)
			{
				return SendChunkedSealedBlob(player, eventName, transportWire, eventToken, array, text2);
			}
			Console.WriteLine($"ClientEvent drop oversized sealed blob ({text2.Length}) for {eventName}: no chunk key");
			AsyncEventLog.NoteTransportDropped();
			return false;
		}
		SendEnvelope(player, eventName, parameters);
		return true;
	}

	private static object[] TrimTrailingNullArgs(object[] args)
	{
		if (args == null || args.Length == 0)
		{
			return Array.Empty<object>();
		}
		int num = args.Length;
		while (num > 0 && args[num - 1] == null)
		{
			num--;
		}
		if (num == args.Length)
		{
			return args;
		}
		if (num == 0)
		{
			return Array.Empty<object>();
		}
		object[] array = new object[num];
		Array.Copy(args, array, num);
		return array;
	}

	private static object[]? GetParameters(ExtPlayer player, string eventName, object[] args, string eventToken)
	{
		try
		{
			if (eventName == null)
			{
				eventName = string.Empty;
			}
			if (args == null)
			{
				args = Array.Empty<object>();
			}
			if (string.IsNullOrEmpty(eventToken))
			{
				eventToken = CustomEventManager.TryGetEventToken(player) ?? string.Empty;
			}
			string baseWire = EventNameHash.ToWire(eventName);
			SessionData sessionData = player?.GetSessionData();
			string text = sessionData?.EventWireSalt ?? sessionData?.EventWireSaltPending;
			string text2 = EventNameHash.ToTransportWire(eventName, baseWire, text ?? string.Empty);
			byte[] array = sessionData?.EventPayloadKey;
			if ((array == null || array.Length != 32) && sessionData != null && !EventNameHash.AllowsPlaintextPayload(eventName))
			{
				CustomEventManager.RefreshPayloadKey(sessionData);
				array = sessionData.EventPayloadKey;
			}
			bool flag = array != null && array.Length == 32;
			if (!EventNameHash.AllowsPlaintextPayload(eventName) && !flag)
			{
				bool flag2 = sessionData != null && (!string.IsNullOrEmpty(sessionData.EventWireSalt) || !string.IsNullOrEmpty(sessionData.EventWireSaltPending));
				if (sessionData != null && sessionData.PayloadSealRequired)
				{
					if (!flag2)
					{
						CustomEventManager.NoteS2cPlaintextSkippedSealRequired(eventName);
					}
					else
					{
						CustomEventManager.NoteS2cSealSkippedNoKey(eventName);
					}
				}
				return null;
			}
			if (EventNameHash.MustSealPayload(flag, eventName))
			{
				try
				{
					if (array == null)
					{
						return null;
					}
					string text3 = EventPayloadCrypto.Seal(array, args);
					return new object[3] { text2, eventToken, text3 };
				}
				catch (Exception ex)
				{
					Console.WriteLine("Get Parameters ClientEvent seal failed: " + ex.Message);
					return null;
				}
			}
			object[] array2 = new object[args.Length + 2];
			array2[0] = text2;
			array2[1] = eventToken;
			for (int i = 0; i < args.Length; i++)
			{
				array2[i + 2] = args[i];
			}
			return array2;
		}
		catch (Exception arg)
		{
			Console.WriteLine(string.Format("Get Parameters ClientEvent: Exception in GetParameters. eventName: {0}, args: {1}, Error: {2}", eventName ?? "null", (args == null) ? "null" : $"length={args.Length}", arg));
			return null;
		}
	}
}
