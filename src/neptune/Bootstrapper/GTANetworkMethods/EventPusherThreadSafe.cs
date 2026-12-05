using System;
using Bootstrapper;
using GTANetworkAPI;
using Newtonsoft.Json;

namespace GTANetworkMethods;

internal class EventPusherThreadSafe
{
	internal unsafe static IntPtr PushOne(IntPtr evSlot, object obj)
	{
		if (obj == null)
		{
			return Rage.PushEventNull_TS(evSlot);
		}
		Type type = obj.GetType();
		switch (Type.GetTypeCode(type))
		{
		case TypeCode.Int32:
			return Rage.PushEventInt32_TS(evSlot, (int)obj);
		case TypeCode.UInt32:
			return Rage.PushEventUInt32_TS(evSlot, (uint)obj);
		case TypeCode.Int64:
			return Rage.PushEventInt64_TS(evSlot, (long)obj);
		case TypeCode.UInt64:
			return Rage.PushEventUInt64_TS(evSlot, (ulong)obj);
		case TypeCode.SByte:
		case TypeCode.Byte:
		case TypeCode.Int16:
		case TypeCode.UInt16:
		case TypeCode.Decimal:
			return Rage.PushEventInt32_TS(evSlot, Convert.ToInt32(obj));
		case TypeCode.Single:
		case TypeCode.Double:
			return Rage.PushEventFloat_TS(evSlot, (float)obj);
		case TypeCode.Boolean:
			return Rage.PushEventBoolean_TS(evSlot, (bool)obj);
		case TypeCode.String:
			return Rage.PushEventString_TS(evSlot, (string)obj);
		case TypeCode.Object:
		{
			if (obj is GTANetworkAPI.Entity)
			{
				NetHandle handle = ((GTANetworkAPI.Entity)obj).Handle;
				return Rage.PushEventEntity_TS(evSlot, handle.Value, (byte)handle.Type);
			}
			if (obj is byte[])
			{
				byte[] array = (byte[])obj;
				fixed (byte* buffer = array)
				{
					return Rage.PushEventBinBuffer_TS(evSlot, buffer, array.Length);
				}
			}
			if (type == typeof(NetHandle))
			{
				NetHandle netHandle = (NetHandle)obj;
				return Rage.PushEventEntity_TS(evSlot, netHandle.Value, (byte)netHandle.Type);
			}
			if (type == typeof(Vector3))
			{
				Vector3 vector = (Vector3)obj;
				return Rage.PushEventVector_TS(evSlot, vector.X, vector.Y, vector.Z);
			}
			string str = JsonConvert.SerializeObject(obj);
			return Rage.PushEventObject_TS(evSlot, str);
		}
		default:
			return Rage.PushEventNull_TS(evSlot);
		}
	}

	internal static IntPtr Push(params object[] args)
	{
		IntPtr intPtr = Rage.AllocEvent_TS();
		IntPtr evSlot = intPtr;
		if (args != null)
		{
			foreach (object obj in args)
			{
				evSlot = PushOne(evSlot, obj);
			}
		}
		return intPtr;
	}
}
