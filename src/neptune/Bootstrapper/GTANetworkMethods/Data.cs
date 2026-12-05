using System.Collections.Generic;
using System.Linq;
using System.Text;
using Bootstrapper;
using GTANetworkAPI;
using GTANetworkInternals;
using NeoSmart.Hashing;
using NeoSmart.Hashing.XXHash;

namespace GTANetworkMethods;

public class Data : Clean, IData
{
	public unsafe void SetEntitySharedData(GTANetworkAPI.Entity entity, string key, string value)
	{
		//The blocks IL_000d are reachable both inside and outside the pinned region starting at IL_0009. ILSpy has duplicated these blocks in order to place them both within and outside the `fixed` statement.
		if (key != null)
		{
			fixed (char* ptr = &key.GetPinnableReference())
			{
				_ = ptr;
				_ = key.Length;
				ulong key2 = HashCore<XXHash64Core, XXHash64StreamingCore, ulong>.Hash(0uL, MP.Legacy.WireNames.Utf8(key));
				Rage.SetEntitySharedDataString(entity.Id, (byte)entity.Type, key2, value);
			}
		}
		else
		{
			_ = key.Length;
			ulong key2 = HashCore<XXHash64Core, XXHash64StreamingCore, ulong>.Hash(0uL, MP.Legacy.WireNames.Utf8(key));
			Rage.SetEntitySharedDataString(entity.Id, (byte)entity.Type, key2, value);
		}
	}

	public unsafe void SetEntitySharedData(GTANetworkAPI.Entity entity, string key, GTANetworkAPI.Entity value)
	{
		//The blocks IL_000d are reachable both inside and outside the pinned region starting at IL_0009. ILSpy has duplicated these blocks in order to place them both within and outside the `fixed` statement.
		if (key != null)
		{
			fixed (char* ptr = &key.GetPinnableReference())
			{
				_ = ptr;
				_ = key.Length;
				ulong key2 = HashCore<XXHash64Core, XXHash64StreamingCore, ulong>.Hash(0uL, MP.Legacy.WireNames.Utf8(key));
				Rage.SetEntitySharedData(entity.Id, (byte)entity.Type, key2);
			}
		}
		else
		{
			_ = key.Length;
			ulong key2 = HashCore<XXHash64Core, XXHash64StreamingCore, ulong>.Hash(0uL, MP.Legacy.WireNames.Utf8(key));
			Rage.SetEntitySharedData(entity.Id, (byte)entity.Type, key2);
		}
	}

	public unsafe void SetEntitySharedData(GTANetworkAPI.Entity entity, string key, byte[] value)
	{
		//The blocks IL_000d, IL_0029, IL_002a, IL_003f, IL_005c are reachable both inside and outside the pinned region starting at IL_0009. ILSpy has duplicated these blocks in order to place them both within and outside the `fixed` statement.
		byte[] array;
		if (key != null)
		{
			fixed (char* ptr = &key.GetPinnableReference())
			{
				_ = ptr;
				_ = key.Length;
				ulong key2 = HashCore<XXHash64Core, XXHash64StreamingCore, ulong>.Hash(0uL, MP.Legacy.WireNames.Utf8(key));
				array = value;
				fixed (byte* ptr2 = array)
				{
					byte* buff = ptr2;
					Rage.SetEntitySharedDataBinBuffer(entity.Id, (byte)entity.Type, key2, buff, value.Length);
				}
			}
		}
		else
		{
			_ = key.Length;
			ulong key2 = HashCore<XXHash64Core, XXHash64StreamingCore, ulong>.Hash(0uL, MP.Legacy.WireNames.Utf8(key));
			array = value;
			fixed (byte* ptr2 = array)
			{
				byte* buff = ptr2;
				Rage.SetEntitySharedDataBinBuffer(entity.Id, (byte)entity.Type, key2, buff, value.Length);
			}
		}
	}

	public unsafe void SetEntitySharedData(GTANetworkAPI.Entity entity, string key, NetHandle value)
	{
		//The blocks IL_000d are reachable both inside and outside the pinned region starting at IL_0009. ILSpy has duplicated these blocks in order to place them both within and outside the `fixed` statement.
		if (key != null)
		{
			fixed (char* ptr = &key.GetPinnableReference())
			{
				_ = ptr;
				_ = key.Length;
				ulong key2 = HashCore<XXHash64Core, XXHash64StreamingCore, ulong>.Hash(0uL, MP.Legacy.WireNames.Utf8(key));
				Rage.SetEntitySharedDataEntity(entity.Id, (byte)entity.Type, key2, value.Value, (byte)value.Type);
			}
		}
		else
		{
			_ = key.Length;
			ulong key2 = HashCore<XXHash64Core, XXHash64StreamingCore, ulong>.Hash(0uL, MP.Legacy.WireNames.Utf8(key));
			Rage.SetEntitySharedDataEntity(entity.Id, (byte)entity.Type, key2, value.Value, (byte)value.Type);
		}
	}

	public unsafe void SetEntitySharedData(GTANetworkAPI.Entity entity, string key, Vector3 value)
	{
		//The blocks IL_000d are reachable both inside and outside the pinned region starting at IL_0009. ILSpy has duplicated these blocks in order to place them both within and outside the `fixed` statement.
		if (key != null)
		{
			fixed (char* ptr = &key.GetPinnableReference())
			{
				_ = ptr;
				_ = key.Length;
				ulong key2 = HashCore<XXHash64Core, XXHash64StreamingCore, ulong>.Hash(0uL, MP.Legacy.WireNames.Utf8(key));
				Rage.SetEntitySharedDataVector(entity.Id, (byte)entity.Type, key2, value.X, value.Y, value.Z);
			}
		}
		else
		{
			_ = key.Length;
			ulong key2 = HashCore<XXHash64Core, XXHash64StreamingCore, ulong>.Hash(0uL, MP.Legacy.WireNames.Utf8(key));
			Rage.SetEntitySharedDataVector(entity.Id, (byte)entity.Type, key2, value.X, value.Y, value.Z);
		}
	}

	public unsafe void SetEntitySharedData(GTANetworkAPI.Entity entity, string key, int value)
	{
		//The blocks IL_000d are reachable both inside and outside the pinned region starting at IL_0009. ILSpy has duplicated these blocks in order to place them both within and outside the `fixed` statement.
		if (key != null)
		{
			fixed (char* ptr = &key.GetPinnableReference())
			{
				_ = ptr;
				_ = key.Length;
				ulong key2 = HashCore<XXHash64Core, XXHash64StreamingCore, ulong>.Hash(0uL, MP.Legacy.WireNames.Utf8(key));
				Rage.SetEntitySharedDataInt32(entity.Id, (byte)entity.Type, key2, value);
			}
		}
		else
		{
			_ = key.Length;
			ulong key2 = HashCore<XXHash64Core, XXHash64StreamingCore, ulong>.Hash(0uL, MP.Legacy.WireNames.Utf8(key));
			Rage.SetEntitySharedDataInt32(entity.Id, (byte)entity.Type, key2, value);
		}
	}

	public unsafe void SetEntitySharedData(GTANetworkAPI.Entity entity, string key, uint value)
	{
		//The blocks IL_000d are reachable both inside and outside the pinned region starting at IL_0009. ILSpy has duplicated these blocks in order to place them both within and outside the `fixed` statement.
		if (key != null)
		{
			fixed (char* ptr = &key.GetPinnableReference())
			{
				_ = ptr;
				_ = key.Length;
				ulong key2 = HashCore<XXHash64Core, XXHash64StreamingCore, ulong>.Hash(0uL, MP.Legacy.WireNames.Utf8(key));
				Rage.SetEntitySharedDataUInt32(entity.Id, (byte)entity.Type, key2, value);
			}
		}
		else
		{
			_ = key.Length;
			ulong key2 = HashCore<XXHash64Core, XXHash64StreamingCore, ulong>.Hash(0uL, MP.Legacy.WireNames.Utf8(key));
			Rage.SetEntitySharedDataUInt32(entity.Id, (byte)entity.Type, key2, value);
		}
	}

	public unsafe void SetEntitySharedData(GTANetworkAPI.Entity entity, string key, long value)
	{
		//The blocks IL_000d are reachable both inside and outside the pinned region starting at IL_0009. ILSpy has duplicated these blocks in order to place them both within and outside the `fixed` statement.
		if (key != null)
		{
			fixed (char* ptr = &key.GetPinnableReference())
			{
				_ = ptr;
				_ = key.Length;
				ulong key2 = HashCore<XXHash64Core, XXHash64StreamingCore, ulong>.Hash(0uL, MP.Legacy.WireNames.Utf8(key));
				Rage.SetEntitySharedDataInt64(entity.Id, (byte)entity.Type, key2, value);
			}
		}
		else
		{
			_ = key.Length;
			ulong key2 = HashCore<XXHash64Core, XXHash64StreamingCore, ulong>.Hash(0uL, MP.Legacy.WireNames.Utf8(key));
			Rage.SetEntitySharedDataInt64(entity.Id, (byte)entity.Type, key2, value);
		}
	}

	public unsafe void SetEntitySharedData(GTANetworkAPI.Entity entity, string key, ulong value)
	{
		//The blocks IL_000d are reachable both inside and outside the pinned region starting at IL_0009. ILSpy has duplicated these blocks in order to place them both within and outside the `fixed` statement.
		if (key != null)
		{
			fixed (char* ptr = &key.GetPinnableReference())
			{
				_ = ptr;
				_ = key.Length;
				ulong key2 = HashCore<XXHash64Core, XXHash64StreamingCore, ulong>.Hash(0uL, MP.Legacy.WireNames.Utf8(key));
				Rage.SetEntitySharedDataUInt64(entity.Id, (byte)entity.Type, key2, value);
			}
		}
		else
		{
			_ = key.Length;
			ulong key2 = HashCore<XXHash64Core, XXHash64StreamingCore, ulong>.Hash(0uL, MP.Legacy.WireNames.Utf8(key));
			Rage.SetEntitySharedDataUInt64(entity.Id, (byte)entity.Type, key2, value);
		}
	}

	public unsafe void SetEntitySharedData(GTANetworkAPI.Entity entity, string key, float value)
	{
		//The blocks IL_000d are reachable both inside and outside the pinned region starting at IL_0009. ILSpy has duplicated these blocks in order to place them both within and outside the `fixed` statement.
		if (key != null)
		{
			fixed (char* ptr = &key.GetPinnableReference())
			{
				_ = ptr;
				_ = key.Length;
				ulong key2 = HashCore<XXHash64Core, XXHash64StreamingCore, ulong>.Hash(0uL, MP.Legacy.WireNames.Utf8(key));
				Rage.SetEntitySharedDataFloat(entity.Id, (byte)entity.Type, key2, value);
			}
		}
		else
		{
			_ = key.Length;
			ulong key2 = HashCore<XXHash64Core, XXHash64StreamingCore, ulong>.Hash(0uL, MP.Legacy.WireNames.Utf8(key));
			Rage.SetEntitySharedDataFloat(entity.Id, (byte)entity.Type, key2, value);
		}
	}

	public unsafe void SetEntitySharedData(GTANetworkAPI.Entity entity, string key, bool value)
	{
		//The blocks IL_000d are reachable both inside and outside the pinned region starting at IL_0009. ILSpy has duplicated these blocks in order to place them both within and outside the `fixed` statement.
		if (key != null)
		{
			fixed (char* ptr = &key.GetPinnableReference())
			{
				_ = ptr;
				_ = key.Length;
				ulong key2 = HashCore<XXHash64Core, XXHash64StreamingCore, ulong>.Hash(0uL, MP.Legacy.WireNames.Utf8(key));
				Rage.SetEntitySharedDataBoolean(entity.Id, (byte)entity.Type, key2, value);
			}
		}
		else
		{
			_ = key.Length;
			ulong key2 = HashCore<XXHash64Core, XXHash64StreamingCore, ulong>.Hash(0uL, MP.Legacy.WireNames.Utf8(key));
			Rage.SetEntitySharedDataBoolean(entity.Id, (byte)entity.Type, key2, value);
		}
	}

	public unsafe void SetEntitySharedData(GTANetworkAPI.Entity entity, string key, object value)
	{
		//The blocks IL_0013 are reachable both inside and outside the pinned region starting at IL_000f. ILSpy has duplicated these blocks in order to place them both within and outside the `fixed` statement.
		EventPusher.PushOne(value);
		if (key != null)
		{
			fixed (char* ptr = &key.GetPinnableReference())
			{
				_ = ptr;
				_ = key.Length;
				ulong key2 = HashCore<XXHash64Core, XXHash64StreamingCore, ulong>.Hash(0uL, MP.Legacy.WireNames.Utf8(key));
				Rage.SetEntitySharedData(entity.Id, (byte)entity.Type, key2);
			}
		}
		else
		{
			_ = key.Length;
			ulong key2 = HashCore<XXHash64Core, XXHash64StreamingCore, ulong>.Hash(0uL, MP.Legacy.WireNames.Utf8(key));
			Rage.SetEntitySharedData(entity.Id, (byte)entity.Type, key2);
		}
	}

	public unsafe void SetPlayerOwnSharedData(GTANetworkAPI.Player entity, string key, object value)
	{
		//The blocks IL_0013 are reachable both inside and outside the pinned region starting at IL_000f. ILSpy has duplicated these blocks in order to place them both within and outside the `fixed` statement.
		EventPusher.PushOne(value);
		if (key != null)
		{
			fixed (char* ptr = &key.GetPinnableReference())
			{
				_ = ptr;
				_ = key.Length;
				ulong key2 = HashCore<XXHash64Core, XXHash64StreamingCore, ulong>.Hash(0uL, MP.Legacy.WireNames.Utf8(key));
				Rage.SetPlayerOwnSharedData(entity.Id, key2);
			}
		}
		else
		{
			_ = key.Length;
			ulong key2 = HashCore<XXHash64Core, XXHash64StreamingCore, ulong>.Hash(0uL, MP.Legacy.WireNames.Utf8(key));
			Rage.SetPlayerOwnSharedData(entity.Id, key2);
		}
	}

	public void SetEntitySharedData(GTANetworkAPI.Entity entity, Dictionary<string, object> value)
	{
		int count = value.Count;
		EventPusher.Push(value.Values.ToArray());
		string[] key = value.Keys.ToArray();
		Rage._SetEntityMultipleSharedData(entity.Id, (byte)entity.Type, count, key);
	}

	public void SetPlayerOwnSharedData(GTANetworkAPI.Player entity, Dictionary<string, object> value)
	{
		int count = value.Count;
		EventPusher.Push(value.Values.ToArray());
		string[] key = value.Keys.ToArray();
		Rage._SetPlayerOwnMultipleSharedData(entity.Id, count, key);
	}

	public unsafe object GetEntitySharedData(GTANetworkAPI.Entity entity, string key)
	{
		//The blocks IL_000d are reachable both inside and outside the pinned region starting at IL_0009. ILSpy has duplicated these blocks in order to place them both within and outside the `fixed` statement.
		ulong key2;
		if (key != null)
		{
			fixed (char* ptr = &key.GetPinnableReference())
			{
				_ = ptr;
				_ = key.Length;
				key2 = HashCore<XXHash64Core, XXHash64StreamingCore, ulong>.Hash(0uL, MP.Legacy.WireNames.Utf8(key));
				return EventInternalClass.Argument.ToObjectFast(Rage.GetEntitySharedData(entity.Id, (byte)entity.Type, key2));
			}
		}
		_ = key.Length;
		key2 = HashCore<XXHash64Core, XXHash64StreamingCore, ulong>.Hash(0uL, MP.Legacy.WireNames.Utf8(key));
		return EventInternalClass.Argument.ToObjectFast(Rage.GetEntitySharedData(entity.Id, (byte)entity.Type, key2));
	}

	public unsafe object GetPlayerOwnSharedData(GTANetworkAPI.Player entity, string key)
	{
		//The blocks IL_000d are reachable both inside and outside the pinned region starting at IL_0009. ILSpy has duplicated these blocks in order to place them both within and outside the `fixed` statement.
		ulong key2;
		if (key != null)
		{
			fixed (char* ptr = &key.GetPinnableReference())
			{
				_ = ptr;
				_ = key.Length;
				key2 = HashCore<XXHash64Core, XXHash64StreamingCore, ulong>.Hash(0uL, MP.Legacy.WireNames.Utf8(key));
				return EventInternalClass.Argument.ToObjectFast(Rage.GetPlayerOwnSharedData(entity.Id, key2));
			}
		}
		_ = key.Length;
		key2 = HashCore<XXHash64Core, XXHash64StreamingCore, ulong>.Hash(0uL, MP.Legacy.WireNames.Utf8(key));
		return EventInternalClass.Argument.ToObjectFast(Rage.GetPlayerOwnSharedData(entity.Id, key2));
	}

	public string[] GetAllEntitySharedData(GTANetworkAPI.Entity entity)
	{
		API.NotImplementedFunc("GetAllEntitySharedData");
		return null;
	}

	public void ResetEntitySharedData(GTANetworkAPI.Entity entity, string key)
	{
		SetEntitySharedData(entity, key, (object)null);
	}

	public void ResetPlayerOwnSharedData(GTANetworkAPI.Player entity, string key)
	{
		SetPlayerOwnSharedData(entity, key, null);
	}

	public unsafe bool HasEntitySharedData(GTANetworkAPI.Entity entity, string key)
	{
		//The blocks IL_000d are reachable both inside and outside the pinned region starting at IL_0009. ILSpy has duplicated these blocks in order to place them both within and outside the `fixed` statement.
		ulong key2;
		if (key != null)
		{
			fixed (char* ptr = &key.GetPinnableReference())
			{
				_ = ptr;
				_ = key.Length;
				key2 = HashCore<XXHash64Core, XXHash64StreamingCore, ulong>.Hash(0uL, MP.Legacy.WireNames.Utf8(key));
				return Rage.HasEntitySharedData(entity.Id, (byte)entity.Type, key2);
			}
		}
		_ = key.Length;
		key2 = HashCore<XXHash64Core, XXHash64StreamingCore, ulong>.Hash(0uL, MP.Legacy.WireNames.Utf8(key));
		return Rage.HasEntitySharedData(entity.Id, (byte)entity.Type, key2);
	}

	public unsafe bool HasPlayerOwnSharedData(GTANetworkAPI.Player entity, string key)
	{
		//The blocks IL_000d are reachable both inside and outside the pinned region starting at IL_0009. ILSpy has duplicated these blocks in order to place them both within and outside the `fixed` statement.
		ulong key2;
		if (key != null)
		{
			fixed (char* ptr = &key.GetPinnableReference())
			{
				_ = ptr;
				_ = key.Length;
				key2 = HashCore<XXHash64Core, XXHash64StreamingCore, ulong>.Hash(0uL, MP.Legacy.WireNames.Utf8(key));
				return Rage.HasPlayerOwnSharedData(entity.Id, key2);
			}
		}
		_ = key.Length;
		key2 = HashCore<XXHash64Core, XXHash64StreamingCore, ulong>.Hash(0uL, MP.Legacy.WireNames.Utf8(key));
		return Rage.HasPlayerOwnSharedData(entity.Id, key2);
	}

	public void SetWorldSharedData(string key, object value)
	{
		API.NotImplementedFunc("SetWorldSharedData");
	}

	public dynamic GetWorldSharedData(string key)
	{
		API.NotImplementedFunc("GetWorldSharedData");
		return null;
	}

	public string[] GetAllWorldSharedData()
	{
		API.NotImplementedFunc("GetAllWorldSharedData");
		return null;
	}

	public void ResetWorldSharedData(string key)
	{
		API.NotImplementedFunc("ResetWorldSharedData");
	}

	public bool HasWorldSharedData(string key)
	{
		API.NotImplementedFunc("HasWorldSharedData");
		return false;
	}

	public void SetEntityData(GTANetworkAPI.Entity entity, string key, object value)
	{
		entity?.SetData(key, value);
	}

	public dynamic GetEntityData(GTANetworkAPI.Entity entity, string key)
	{
		return entity?.GetData<object>(key);
	}

	public void ResetEntityData(GTANetworkAPI.Entity entity, string key)
	{
		entity?.ResetData(key);
	}

	public bool HasEntityData(GTANetworkAPI.Entity entity, string key)
	{
		if (entity != null)
		{
			return entity.HasData(key);
		}
		return false;
	}

	public string[] GetAllEntityData(GTANetworkAPI.Entity entity)
	{
		return entity?.GetAllData().ToArray();
	}

	public void SetWorldData(string key, object value)
	{
		GameServer.WorldProperties.Set(key, value);
	}

	public dynamic GetWorldData(string key)
	{
		return GameServer.WorldProperties.Get(key);
	}

	public string[] GetAllWorldData()
	{
		return GameServer.WorldProperties.Select((KeyValuePair<string, object> pair) => pair.Key).ToArray();
	}

	public void ResetWorldData(string key)
	{
		GameServer.WorldProperties.Remove(key);
	}

	public bool HasWorldData(string key)
	{
		return GameServer.WorldProperties.ContainsKey(key);
	}
}
