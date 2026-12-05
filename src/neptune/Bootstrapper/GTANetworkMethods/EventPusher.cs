using System;
using Bootstrapper;
using GTANetworkAPI;
using Newtonsoft.Json;

namespace GTANetworkMethods;

internal class EventPusher
{
	internal static void PushOneExplicit(int obj)
	{
		Rage.PushEventInt32(obj);
	}

	internal static void PushOneExplicit(uint obj)
	{
		Rage.PushEventUInt32(obj);
	}

	internal static void PushOneExplicit(long obj)
	{
		Rage.PushEventInt64(obj);
	}

	internal static void PushOneExplicit(ulong obj)
	{
		Rage.PushEventUInt64(obj);
	}

	internal static void PushOneExplicit(float obj)
	{
		Rage.PushEventFloat(obj);
	}

	internal static void PushOneExplicit(bool obj)
	{
		Rage.PushEventBoolean(obj);
	}

	internal static void PushOneExplicit(string obj)
	{
		Rage.PushEventString(obj);
	}

	internal unsafe static void PushOneExplicit(byte[] obj)
	{
		fixed (byte* buffer = obj)
		{
			Rage.PushEventBinBuffer(buffer, obj.Length);
		}
	}

	internal static void PushOneExplicit(GTANetworkAPI.Entity obj)
	{
		NetHandle handle = obj.Handle;
		Rage.PushEventEntity(handle.Value, (byte)handle.Type);
	}

	internal static void PushOneExplicit(NetHandle nh)
	{
		Rage.PushEventEntity(nh.Value, (byte)nh.Type);
	}

	internal static void PushOneExplicit(Vector3 obj)
	{
		Rage.PushEventVector(obj.X, obj.Y, obj.Z);
	}

	internal unsafe static void PushOne(object obj)
	{
		if (obj == null)
		{
			Rage.PushEventNull();
			return;
		}
		Type type = obj.GetType();
		switch (Type.GetTypeCode(type))
		{
		case TypeCode.Int32:
			Rage.PushEventInt32((int)obj);
			break;
		case TypeCode.UInt32:
			Rage.PushEventUInt32((uint)obj);
			break;
		case TypeCode.Int64:
			Rage.PushEventInt64((long)obj);
			break;
		case TypeCode.UInt64:
			Rage.PushEventUInt64((ulong)obj);
			break;
		case TypeCode.SByte:
		case TypeCode.Byte:
		case TypeCode.Int16:
		case TypeCode.UInt16:
		case TypeCode.Decimal:
			Rage.PushEventInt32(Convert.ToInt32(obj));
			break;
		case TypeCode.Double:
			Rage.PushEventFloat(Convert.ToSingle((double)obj));
			break;
		case TypeCode.Single:
			Rage.PushEventFloat((float)obj);
			break;
		case TypeCode.Boolean:
			Rage.PushEventBoolean((bool)obj);
			break;
		case TypeCode.Char:
			Rage.PushEventString(((char)obj).ToString());
			break;
		case TypeCode.String:
			Rage.PushEventString((string)obj);
			break;
		case TypeCode.Object:
			if (obj is GTANetworkAPI.Entity)
			{
				NetHandle handle = ((GTANetworkAPI.Entity)obj).Handle;
				Rage.PushEventEntity(handle.Value, (byte)handle.Type);
			}
			else if (obj is byte[])
			{
				byte[] array = (byte[])obj;
				fixed (byte* buffer = array)
				{
					Rage.PushEventBinBuffer(buffer, array.Length);
				}
			}
			else if (type == typeof(NetHandle))
			{
				NetHandle netHandle = (NetHandle)obj;
				Rage.PushEventEntity(netHandle.Value, (byte)netHandle.Type);
			}
			else if (type == typeof(Vector3))
			{
				Vector3 vector = (Vector3)obj;
				Rage.PushEventVector(vector.X, vector.Y, vector.Z);
			}
			else
			{
				string str = JsonConvert.SerializeObject(obj);
				Rage.PushEventObject(str);
			}
			break;
		default:
			Rage.PushEventNull();
			break;
		}
	}

	internal static void Push(params object[] args)
	{
		if (args != null)
		{
			for (int i = 0; i < args.Length; i++)
			{
				PushOne(args[i]);
			}
		}
	}
}
