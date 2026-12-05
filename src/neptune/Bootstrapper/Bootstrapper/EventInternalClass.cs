using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security;
using System.Text;
using GTANetworkAPI;
using GTANetworkInternals;
using NeoSmart.Hashing;
using NeoSmart.Hashing.XXHash;
using Newtonsoft.Json;
using RAGE;

namespace Bootstrapper;

[SuppressUnmanagedCodeSecurity]
[SecurityCritical]
internal class EventInternalClass
{
	internal delegate void SetValueDegate(IntPtr value);

	[StructLayout(LayoutKind.Explicit, Size = 13)]
	public struct Argument
	{
		public enum ArgumentTypes
		{
			Int32,
			Int64,
			Float,
			String,
			Boolean,
			Vector3,
			Object,
			MsgPackObject,
			BinaryBuffer,
			Null,
			Entity
		}

		[FieldOffset(0)]
		public int Int32Value;

		[FieldOffset(0)]
		public uint UInt32Value;

		[FieldOffset(0)]
		public long Int64Value;

		[FieldOffset(0)]
		public ulong UInt64Value;

		[FieldOffset(0)]
		public float FloatValue;

		[FieldOffset(0)]
		public bool BoolValue;

		[FieldOffset(0)]
		public byte EntityType;

		[FieldOffset(1)]
		public ushort EntityId;

		[FieldOffset(0)]
		public IntPtr StringValue;

		[FieldOffset(0)]
		public IntPtr ObjectPtrValue;

		[FieldOffset(0)]
		public float VectorX;

		[FieldOffset(4)]
		public float VectorY;

		[FieldOffset(8)]
		public float VectorZ;

		[FieldOffset(12)]
		public byte Type;

		[SuppressUnmanagedCodeSecurity]
		[SecurityCritical]
		public static Argument FromObject(object obj)
		{
			Argument result = default;
			if (obj == null)
			{
				result.Type = 9;
			}
			else
			{
				Type type = obj.GetType();
				switch (System.Type.GetTypeCode(type))
				{
				case TypeCode.Int32:
					result.Type = 0;
					result.Int32Value = (int)obj;
					break;
				case TypeCode.SByte:
				case TypeCode.Byte:
				case TypeCode.Int16:
				case TypeCode.UInt16:
				case TypeCode.Decimal:
					result.Type = 0;
					result.Int32Value = Convert.ToInt32(obj);
					break;
				case TypeCode.UInt32:
					result.Type = 0;
					result.UInt32Value = (uint)obj;
					break;
				case TypeCode.Int64:
					result.Type = 1;
					result.Int64Value = (long)obj;
					break;
				case TypeCode.UInt64:
					result.Type = 1;
					result.UInt64Value = (ulong)obj;
					break;
				case TypeCode.Single:
				case TypeCode.Double:
					result.Type = 2;
					result.FloatValue = (float)obj;
					break;
				case TypeCode.Boolean:
					result.Type = 4;
					result.BoolValue = (bool)obj;
					break;
				case TypeCode.Char:
					result.Type = 3;
					result.StringValue = Marshal.StringToCoTaskMemUTF8(((char)obj).ToString());
					break;
				case TypeCode.String:
					result.Type = 3;
					result.StringValue = Marshal.StringToCoTaskMemUTF8((string)obj);
					break;
				case TypeCode.Object:
					if (obj as Entity != null)
					{
						result.Type = 10;
						NetHandle handle = ((Entity)obj).Handle;
						result.EntityType = (byte)handle.Type;
						result.EntityId = handle.Value;
					}
					else if (type == typeof(NetHandle))
					{
						result.Type = 10;
						NetHandle netHandle = (NetHandle)obj;
						result.EntityType = (byte)netHandle.Type;
						result.EntityId = netHandle.Value;
					}
					else if (type == typeof(Vector3))
					{
						result.Type = 5;
						Vector3 vector = (Vector3)obj;
						result.VectorX = vector.X;
						result.VectorY = vector.Y;
						result.VectorZ = vector.Z;
					}
					else
					{
						result.Type = 6;
						result.StringValue = Marshal.StringToCoTaskMemUTF8(JsonConvert.SerializeObject(obj));
					}
					break;
				default:
					result.Type = 9;
					break;
				}
			}
			return result;
		}

		[SuppressUnmanagedCodeSecurity]
		[SecurityCritical]
		public static Argument[] FromObject(object[] objs)
		{
			Argument[] array = new Argument[objs.Length];
			for (int i = 0; i < objs.Length; i++)
			{
				array[i] = FromObject(objs[i]);
			}
			return array;
		}

		public object ToObject()
		{
			return (ArgumentTypes)Type switch
			{
				ArgumentTypes.Boolean => BoolValue, 
				ArgumentTypes.Float => FloatValue, 
				ArgumentTypes.Int32 => Int32Value, 
				ArgumentTypes.Int64 => Int64Value, 
				ArgumentTypes.String => Marshal.PtrToStringUTF8(StringValue), 
				ArgumentTypes.Entity => EntityManager.GetAt((EntityType)EntityType, EntityId), 
				ArgumentTypes.Object => JsonConvert.DeserializeObject(Marshal.PtrToStringUTF8(ObjectPtrValue)), 
				ArgumentTypes.Vector3 => new Vector3(VectorX, VectorY, VectorZ), 
				ArgumentTypes.Null => null, 
				_ => null, 
			};
		}

		public unsafe static object ToObjectFast(IntPtr ptr)
		{
			switch ((ArgumentTypes)Marshal.ReadByte(ptr + 12))
			{
			case ArgumentTypes.Boolean:
				return Convert.ToBoolean(Marshal.ReadByte(ptr));
			case ArgumentTypes.Float:
				return *(float*)ptr.ToPointer();
			case ArgumentTypes.Int32:
				return Marshal.ReadInt32(ptr);
			case ArgumentTypes.Int64:
				return Marshal.ReadInt64(ptr);
			case ArgumentTypes.String:
				return Marshal.PtrToStringUTF8(Marshal.ReadIntPtr(ptr));
			case ArgumentTypes.Entity:
			{
				byte type = Marshal.ReadByte(ptr);
				ushort entityId = (ushort)Marshal.ReadInt16(IntPtr.Add(ptr, 1));
				return EntityManager.GetAt((EntityType)type, entityId);
			}
			case ArgumentTypes.BinaryBuffer:
			{
				int num = Marshal.ReadInt32(ptr + 8);
				byte[] array = new byte[num];
				Marshal.Copy(Marshal.ReadIntPtr(ptr), array, 0, num);
				return array;
			}
			case ArgumentTypes.Object:
				return JsonConvert.DeserializeObject(Marshal.PtrToStringUTF8(Marshal.ReadIntPtr(ptr)));
			case ArgumentTypes.Vector3:
			{
				float* ptr2 = (float*)ptr.ToPointer();
				return new Vector3(*(ptr2++), *(ptr2++), *(ptr2++));
			}
			case ArgumentTypes.Null:
				return null;
			default:
				return null;
			}
		}

		[SuppressUnmanagedCodeSecurity]
		[SecurityCritical]
		public static object[] ToObject(Argument[] args)
		{
			object[] array = new object[args.Length];
			for (int i = 0; i < args.Length; i++)
			{
				array[i] = args[i].ToObject();
			}
			return array;
		}

		[SuppressUnmanagedCodeSecurity]
		[SecurityCritical]
		public static void FreeStrings(Argument[] args)
		{
			for (int i = 0; i < args.Length; i++)
			{
				if (args[i].Type == 3)
				{
					Marshal.ZeroFreeCoTaskMemUTF8(args[i].StringValue);
				}
			}
		}
	}

	[SuppressUnmanagedCodeSecurity]
	[SecurityCritical]
	internal unsafe static void InitializeAPI(uint sectionSize, ulong* names, IntPtr method)
	{
		try
		{
			Dictionary<ulong, SetValueDegate> dictionary = new Dictionary<ulong, SetValueDegate>();
			FieldInfo[] fields = typeof(Rage).GetFields();
			foreach (FieldInfo p in fields)
			{
				dictionary[HashCore<XXHash64Core, XXHash64StreamingCore, ulong>.Hash(0uL, MP.Legacy.WireNames.Utf8(p.Name))] = (IntPtr methodPtr) =>
				{
					p.SetValue(null, Marshal.GetDelegateForFunctionPointer(methodPtr, p.FieldType));
				};
			}
			IntPtr* ptr = (IntPtr*)method.ToPointer();
			for (uint num = 0u; num < sectionSize; num++)
			{
				ulong key = names[num];
				IntPtr value = ptr[num];
				if (dictionary.TryGetValue(key, out var value2))
				{
					value2(value);
				}
			}
			GameServer.InitializeBootstrapper();
		}
		catch (Exception exception)
		{
			string message = exception.Demystify().Message;
			if (message.Contains("Couldn't find a valid ICU package installed on the system."))
			{
				Console.WriteLine("Unable to start the server: Dependencies missing.\nhttps://wiki.gtanet.work/index.php?title=Setting_up_the_Bridge_on_Linux/Windows#Prerequisite\n\n");
			}
			else
			{
				Console.WriteLine(message);
			}
		}
	}

	[SuppressUnmanagedCodeSecurity]
	[SecurityCritical]
	public static void Initialize()
	{
	}

	[SuppressUnmanagedCodeSecurity]
	[SecurityCritical]
	public static void OnThreadingException()
	{
		throw new Exception("Non-thread-safe API has been invoked out of main thread. Check NAPI.Task.Run.");
	}

	[SuppressUnmanagedCodeSecurity]
	[SecurityCritical]
	public static void OnPlayerPickup(ushort playerId, ushort pickupId)
	{
	}

	[SuppressUnmanagedCodeSecurity]
	[SecurityCritical]
	public static void OnPlayerDetotnateStickies(ushort playerId)
	{
	}

	[SuppressUnmanagedCodeSecurity]
	[SecurityCritical]
	public static void OnVehicleDoorBreak(ushort vehicleId, int index)
	{
	}

	[SuppressUnmanagedCodeSecurity]
	[SecurityCritical]
	public static void OnVehicleTyreBurst(ushort vehicleId, int index)
	{
	}

	[SuppressUnmanagedCodeSecurity]
	[SecurityCritical]
	public static void OnVehicleWindowSmash(ushort vehicleId, int index)
	{
	}

	[SuppressUnmanagedCodeSecurity]
	[SecurityCritical]
	public static void OnEntityCreated(byte type, ushort id)
	{
		byte b = type;
		Entity entity = EntityManager.Create((EntityType)b, id);
		if (b != 0)
		{
			GameServer.EventHandler.Parse(Event.EntityCreated, entity);
		}
	}

	[SuppressUnmanagedCodeSecurity]
	[SecurityCritical]
	public static void OnEntityDestroyed(byte type, ushort id)
	{
		byte b = type;
		Entity at = EntityManager.GetAt((EntityType)type, id);
		if (b != 0)
		{
			GameServer.EventHandler.Parse(Event.EntityDeleted, at);
		}
		at.IsInstanceAlive = false;
		EntityManager.Destroy((EntityType)type, id);
	}

	[SuppressUnmanagedCodeSecurity]
	[SecurityCritical]
	public static void OnEntityModelChange(byte type, ushort id, uint model)
	{
		Entity at = EntityManager.GetAt((EntityType)type, id);
		GameServer.EventHandler.Parse(Event.EntityModelChange, at, model);
	}

	[SuppressUnmanagedCodeSecurity]
	[SecurityCritical]
	public static bool OnIncomingConnection(IntPtr ipPtr, int ipLen, IntPtr serialPtr, int serialLen, IntPtr rgscPtr, int rgscLen, ulong rgscId, int gameType)
	{
		string text = Marshal.PtrToStringAnsi(ipPtr, ipLen);
		string text2 = Marshal.PtrToStringAnsi(serialPtr, serialLen);
		string text3 = Marshal.PtrToStringAnsi(rgscPtr, rgscLen);
		CancelEventArgs e = new CancelEventArgs();
		GameServer.EventHandler.Parse(Event.IncomingConnection, text, text2, text3, rgscId, (GameTypes)gameType, e);
		return e.Cancel;
	}

	[SuppressUnmanagedCodeSecurity]
	[SecurityCritical]
	public static void OnPlayerReady(ushort playerId)
	{
		Player client = Entities.Players.GetAt(playerId);
		GameServer.EventHandler.Parse(Event.PlayerConnected, client);
		if (GameServer.DeletedWorldProps.Any())
		{
			GameServer.DeletedWorldProps.ForEach((Tuple<uint, Vector3, float> x) =>
			{
				NAPI.Player.DeletePlayerWorldProp(client, x.Item1, x.Item2, x.Item3);
			});
		}
		if (GameServer.AutoConnectSpawn)
		{
			NAPI.Player.SpawnPlayer(client, GameServer.DefaultSpawnLocation, GameServer.DefaultSpawnLocationHeading);
		}
	}

	[SuppressUnmanagedCodeSecurity]
	[SecurityCritical]
	public static void OnPlayerQuit(ushort playerId, byte type, IntPtr kickReasonPtr)
	{
		string text = ((kickReasonPtr == (IntPtr)0) ? "" : Marshal.PtrToStringUTF8(kickReasonPtr));
		Player at = Entities.Players.GetAt(playerId);
		GameServer.EventHandler.Parse(Event.PlayerDisconnected, at, (DisconnectionType)type, text);
	}

	[SuppressUnmanagedCodeSecurity]
	[SecurityCritical]
	public static void OnPlayerSpawn(ushort playerId)
	{
		Player at = Entities.Players.GetAt(playerId);
		GameServer.EventHandler.Parse(Event.PlayerSpawn, at);
	}

	[SuppressUnmanagedCodeSecurity]
	[SecurityCritical]
	public static void OnPlayerDamage(ushort playerId, float healthLoss, float armorLoss)
	{
		Player at = Entities.Players.GetAt(playerId);
		GameServer.EventHandler.Parse(Event.PlayerDamage, at, healthLoss, armorLoss);
	}

	[SuppressUnmanagedCodeSecurity]
	[SecurityCritical]
	public static void OnPlayerWeaponChange(ushort playerId, uint oldWeapon, uint newWeapon)
	{
		Player at = Entities.Players.GetAt(playerId);
		GameServer.EventHandler.Parse(Event.PlayerWeaponSwitch, at, (WeaponHash)oldWeapon, (WeaponHash)newWeapon);
	}

	[SuppressUnmanagedCodeSecurity]
	[SecurityCritical]
	public static void OnPlayerCommand(ushort player, IntPtr commandPtr, int len)
	{
		try
		{
			string text = Marshal.PtrToStringUni(commandPtr, len);
			Player at = Entities.Players.GetAt(player);
			bool flag = true;
			if (GameServer.ACLEnabled)
			{
				flag = GameServer.ACL.DoesUserHaveAccessToCommand(at, text.Split()[0].TrimStart('/'));
			}
			if (flag)
			{
				if (!GameServer.CommandHandler.Parse(at, text) && GameServer.GlobalDefaultCommandMessages)
				{
					NAPI.Chat.SendChatMessageToPlayer(at, GameServer.ErrorCmd);
				}
			}
			else if (GameServer.GlobalDefaultCommandMessages)
			{
				NAPI.Chat.SendChatMessageToPlayer(at, "You don't have access to this command!");
			}
		}
		catch (Exception exception)
		{
			Program.Output(exception.Demystify().Message);
		}
	}

	[SuppressUnmanagedCodeSecurity]
	[SecurityCritical]
	public static void OnPlayerChat(ushort player, IntPtr textPtr, int len)
	{
		try
		{
			string text = Marshal.PtrToStringUni(textPtr, len);
			Player at = Entities.Players.GetAt(player);
			GameServer.EventHandler.Parse(Event.ChatMessage, at, text);
			if (GameServer.GlobalChat)
			{
				NAPI.Chat.SendChatMessageToAll(at.Name, text);
				if (GameServer.LogChat)
				{
					NAPI.Util.ConsoleOutput($"[{DateTime.Now:hh:mm:ss}][{at.Value}]{at.Name}: {text}");
				}
			}
		}
		catch (Exception exception)
		{
			Program.Output(exception.Demystify().Message);
		}
	}

	[SuppressUnmanagedCodeSecurity]
	[SecurityCritical]
	public static void OnPlayerStartEnterVehicle(ushort playerId, ushort vehicleId, sbyte seatId)
	{
		Player at = Entities.Players.GetAt(playerId);
		Vehicle at2 = Entities.Vehicles.GetAt(vehicleId);
		GameServer.EventHandler.Parse(Event.PlayerEnterVehicleAttempt, at, at2, seatId);
	}

	[SuppressUnmanagedCodeSecurity]
	[SecurityCritical]
	public static void OnPlayerEnterVehicle(ushort playerId, ushort vehicleId, sbyte seatId)
	{
		Player at = Entities.Players.GetAt(playerId);
		Vehicle at2 = Entities.Vehicles.GetAt(vehicleId);
		GameServer.EventHandler.Parse(Event.PlayerEnterVehicle, at, at2, seatId);
	}

	[SuppressUnmanagedCodeSecurity]
	[SecurityCritical]
	public static void OnPlayerStartExitVehicle(ushort playerId, ushort vehicleId)
	{
		Player at = Entities.Players.GetAt(playerId);
		Vehicle at2 = Entities.Vehicles.GetAt(vehicleId);
		GameServer.EventHandler.Parse(Event.PlayerExitVehicleAttempt, at, at2);
	}

	[SuppressUnmanagedCodeSecurity]
	[SecurityCritical]
	public static void OnPlayerExitVehicle(ushort playerId, ushort vehicleId)
	{
		Player at = Entities.Players.GetAt(playerId);
		Vehicle at2 = Entities.Vehicles.GetAt(vehicleId);
		GameServer.EventHandler.Parse(Event.PlayerExitVehicle, at, at2);
	}

	[SuppressUnmanagedCodeSecurity]
	[SecurityCritical]
	public static void OnPlayerDeath(ushort player, uint reason, ushort killerId)
	{
		Player client = Entities.Players.GetAt(player);
		Player at = Entities.Players.GetAt(killerId);
		GameServer.EventHandler.Parse(Event.PlayerDeath, client, at, reason);
		if (GameServer.AutoRespawn)
		{
			NAPI.Task.Run(() =>
			{
				NAPI.Player.SpawnPlayer(client, GameServer.DefaultSpawnLocation, GameServer.DefaultSpawnLocationHeading);
			}, 4000L);
		}
	}

	[SuppressUnmanagedCodeSecurity]
	[SecurityCritical]
	public static void OnVehicleDeath(ushort vehicle, uint reason, ushort killer)
	{
		Vehicle at = Entities.Vehicles.GetAt(vehicle);
		GameServer.EventHandler.Parse(Event.VehicleDeath, at);
	}

	[SuppressUnmanagedCodeSecurity]
	[SecurityCritical]
	public static void OnVehicleDamage(ushort vehicleId, float bodyHealthLoss, float engineHealthLoss)
	{
		Vehicle at = Entities.Vehicles.GetAt(vehicleId);
		GameServer.EventHandler.Parse(Event.VehicleDamage, at, bodyHealthLoss, engineHealthLoss);
	}

	[SuppressUnmanagedCodeSecurity]
	[SecurityCritical]
	public static void OnVehicleSirenToggle(ushort vehicle, bool toggle)
	{
		Vehicle at = Entities.Vehicles.GetAt(vehicle);
		GameServer.EventHandler.Parse(Event.VehicleSirenToggle, at);
	}

	[SuppressUnmanagedCodeSecurity]
	[SecurityCritical]
	public static void OnVehicleHornToggle(ushort vehicle)
	{
		Vehicle at = Entities.Vehicles.GetAt(vehicle);
		GameServer.EventHandler.Parse(Event.VehicleHornToggle, at);
	}

	[SuppressUnmanagedCodeSecurity]
	[SecurityCritical]
	public static void OnTrailerAttached(ushort vehicle, ushort trailerId)
	{
		Vehicle at = Entities.Vehicles.GetAt(vehicle);
		Vehicle at2 = Entities.Vehicles.GetAt(trailerId);
		GameServer.EventHandler.Parse(Event.VehicleTrailerChange, at, at2);
	}

	[SuppressUnmanagedCodeSecurity]
	[SecurityCritical]
	public static void OnPlayerEnterColshape(ushort playerId, ushort colshapeId)
	{
		ColShape at = Entities.Colshapes.GetAt(colshapeId);
		Player at2 = Entities.Players.GetAt(playerId);
		at.InvokeEnterColshape(at2);
		GameServer.EventHandler.Parse(Event.PlayerEnterColshape, at, at2);
	}

	[SuppressUnmanagedCodeSecurity]
	[SecurityCritical]
	public static void OnPlayerExitColshape(ushort playerId, ushort colshapeId)
	{
		ColShape at = Entities.Colshapes.GetAt(colshapeId);
		Player at2 = Entities.Players.GetAt(playerId);
		at.InvokeExitColshape(at2);
		GameServer.EventHandler.Parse(Event.PlayerExitColshape, at, at2);
	}

	[SuppressUnmanagedCodeSecurity]
	[SecurityCritical]
	public static void OnPlayerEnterCheckpoint(ushort playerId, ushort checkpointId)
	{
		Checkpoint at = Entities.Checkpoints.GetAt(checkpointId);
		Player at2 = Entities.Players.GetAt(playerId);
		GameServer.EventHandler.Parse(Event.PlayerEnterCheckpoint, at, at2);
	}

	[SuppressUnmanagedCodeSecurity]
	[SecurityCritical]
	public static void OnPlayerExitCheckpoint(ushort playerId, ushort checkpointId)
	{
		Checkpoint at = Entities.Checkpoints.GetAt(checkpointId);
		Player at2 = Entities.Players.GetAt(playerId);
		GameServer.EventHandler.Parse(Event.PlayerExitCheckpoint, at, at2);
	}

	[SuppressUnmanagedCodeSecurity]
	[SecurityCritical]
	public static void OnPlayerRemoteEvent(ushort playerId, ulong eventHash, uint argsCount, IntPtr args)
	{
		try
		{
			Player at = Entities.Players.GetAt(playerId);
			if (argsCount == 0)
			{
				GameServer.RemoteEventHandler.Parse(at, eventHash, null);
				return;
			}
			object[] array = new object[argsCount];
			IntPtr ptr = args;
			for (int i = 0; i < argsCount; i++)
			{
				array[i] = Argument.ToObjectFast(ptr);
				ptr += 13;
			}
			GameServer.RemoteEventHandler.Parse(at, eventHash, array);
		}
		catch (Exception exception)
		{
			Program.Output(exception.Demystify().Message);
		}
	}

	[SuppressUnmanagedCodeSecurity]
	[SecurityCritical]
	public static void OnReceiveRpc(ushort playerId, ulong eventHash, uint callIdx, uint argsCount, IntPtr args)
	{
		try
		{
			Player at = Entities.Players.GetAt(playerId);
			if (argsCount == 0)
			{
				GameServer.RemoteProcedureHandler.Parse(at, eventHash, callIdx, null);
				return;
			}
			object[] array = new object[argsCount];
			IntPtr ptr = args;
			for (int i = 0; i < argsCount; i++)
			{
				array[i] = Argument.ToObjectFast(ptr);
				ptr += 13;
			}
			GameServer.RemoteProcedureHandler.Parse(at, eventHash, callIdx, array);
		}
		catch (Exception exception)
		{
			Program.Output(exception.Demystify().Message);
		}
	}

	[SuppressUnmanagedCodeSecurity]
	[SecurityCritical]
	public static void OnResolveRpc(ushort playerId, ulong eventHash, uint callIdx, uint argsCount, IntPtr args)
	{
		try
		{
			Player at = Entities.Players.GetAt(playerId);
			if (argsCount == 0)
			{
				at.ResolveRpc(callIdx, null);
				return;
			}
			object[] array = new object[argsCount];
			IntPtr ptr = args;
			for (int i = 0; i < argsCount; i++)
			{
				array[i] = Argument.ToObjectFast(ptr);
				ptr += 13;
			}
			at.ResolveRpc(callIdx, array[0]);
		}
		catch (Exception exception)
		{
			Program.Output(exception.Demystify().Message);
		}
	}

	[SuppressUnmanagedCodeSecurity]
	[SecurityCritical]
	public static void OnRejectRpc(ushort playerId, ulong eventHash, uint callIdx, int code)
	{
		try
		{
			Entities.Players.GetAt(playerId).RejectRpc(callIdx, code);
		}
		catch (Exception exception)
		{
			Program.Output(exception.Demystify().Message);
		}
	}

	[SuppressUnmanagedCodeSecurity]
	[SecurityCritical]
	public static bool OnLocalEvent(ulong eventHash, uint argsCount, IntPtr args, IntPtr retVal)
	{
		if (argsCount == 0)
		{
			GameServer.LocalEventHandler.Parse(eventHash, null);
		}
		else
		{
			object[] array = new object[argsCount];
			IntPtr ptr = args;
			for (int i = 0; i < argsCount; i++)
			{
				array[i] = Argument.ToObjectFast(ptr);
				ptr += 13;
			}
			GameServer.LocalEventHandler.Parse(eventHash, array);
		}
		return false;
	}

	[SuppressUnmanagedCodeSecurity]
	[SecurityCritical]
	public static void Tick()
	{
		TaskMngr.Pulse();
		GameServer.EventHandler.Parse(Event.Update);
	}

	[SuppressUnmanagedCodeSecurity]
	[SecurityCritical]
	public static void Unload()
	{
		Program.Output("Shutting down..");
		GameServer.EventHandler.Parse(Event.ResourceStop);
		NAPI.Pools.GetAllPlayers().ForEach((Player player) =>
		{
			player.Kick("Server Shutdown.");
		});
	}
}
