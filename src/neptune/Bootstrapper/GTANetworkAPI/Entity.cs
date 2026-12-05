using System.Collections.Generic;

namespace GTANetworkAPI;

public abstract class Entity
{
	private readonly object[] externalData;

	internal Dictionary<string, object> Data;

	public NetHandle Handle { get; protected set; }

	public NetHandle HandleCopy => new NetHandle(Handle.Value, Handle.Type);

	public int HashCode { get; private set; }

	public int Value => Handle.Value;

	public ushort Id => Handle.Value;

	public virtual Vector3 Position
	{
		get
		{
			return NAPI.Entity.GetEntityPosition(this);
		}
		set
		{
			NAPI.Entity.SetEntityPosition(this, value);
		}
	}

	public virtual Vector3 Rotation
	{
		get
		{
			return NAPI.Entity.GetEntityRotation(this);
		}
		set
		{
			NAPI.Entity.SetEntityRotation(this, value);
		}
	}

	public virtual float Heading => NAPI.Entity.GetEntityRotation(this).Z;

	public bool IsNull => Handle.IsNull;

	public bool Exists => NAPI.Entity.DoesEntityExist(this);

	public bool IsInstanceAlive { get; internal set; }

	public EntityType Type => Handle.Type;

	public virtual int Transparency
	{
		get
		{
			return NAPI.Entity.GetEntityTransparency(this);
		}
		set
		{
			NAPI.Entity.SetEntityTransparency(this, value);
		}
	}

	public uint Dimension
	{
		get
		{
			return NAPI.Entity.GetEntityDimension(this);
		}
		set
		{
			NAPI.Entity.SetEntityDimension(this, value);
		}
	}

	public uint Model => NAPI.Entity.GetEntityModel(this);

	internal Entity(NetHandle handle)
	{
		Handle = handle;
		HashCode = Value + ((int)Type << 24);
		IsInstanceAlive = true;
		externalData = new object[16];
		Data = new Dictionary<string, object>();
	}

	public T GetExternalData<T>(int slot)
	{
		if (slot < 16)
		{
			return (T)externalData[slot];
		}
		return default;
	}

	public void SetExternalData<T>(int slot, T data)
	{
		if (slot < 16)
		{
			externalData[slot] = data;
		}
	}

	public static implicit operator NetHandle(Entity c)
	{
		return c.Handle;
	}

	public override int GetHashCode()
	{
		return HashCode;
	}

	public override bool Equals(object obj)
	{
		return (obj as Entity)?.Value == Value;
	}

	public static bool operator ==(Entity left, Entity right)
	{
		return (object)left == right;
	}

	public static bool operator !=(Entity left, Entity right)
	{
		return (object)left != right;
	}

	public T GetData<T>(string key)
	{
		if (Data.TryGetValue(key, out var value))
		{
			return (T)value;
		}
		return default;
	}

	public Dictionary<string, object>.KeyCollection GetAllData()
	{
		return Data.Keys;
	}

	public void SetData<T>(string key, T value)
	{
		Data[key] = value;
	}

	public bool ResetData(string key)
	{
		return Data.Remove(key);
	}

	public void ResetData()
	{
		Data.Clear();
	}

	public bool HasData(string key)
	{
		return Data.ContainsKey(key);
	}

	public void Delete()
	{
		NAPI.Entity.DeleteEntity(this);
	}

	public void CreateParticleEffect(string ptfxLib, string ptfxName, Vector3 offset, Vector3 rotation, float scale, int bone = -1)
	{
		NAPI.Particle.CreateParticleEffectOnEntity(ptfxLib, ptfxName, this, offset, rotation, scale, bone, Dimension);
	}

	public void SetSharedData(string key, object value)
	{
		NAPI.Data.SetEntitySharedData(this, key, value);
	}

	public void SetSharedData(string key, byte[] value)
	{
		NAPI.Data.SetEntitySharedData(this, key, value);
	}

	public void SetSharedData(string key, string value)
	{
		NAPI.Data.SetEntitySharedData(this, key, value);
	}

	public void SetSharedData(string key, Vector3 value)
	{
		NAPI.Data.SetEntitySharedData(this, key, value);
	}

	public void SetSharedData(string key, Entity value)
	{
		NAPI.Data.SetEntitySharedData(this, key, value);
	}

	public void SetSharedData(string key, NetHandle value)
	{
		NAPI.Data.SetEntitySharedData(this, key, value);
	}

	public void SetSharedData(string key, int value)
	{
		NAPI.Data.SetEntitySharedData(this, key, value);
	}

	public void SetSharedData(string key, uint value)
	{
		NAPI.Data.SetEntitySharedData(this, key, value);
	}

	public void SetSharedData(string key, long value)
	{
		NAPI.Data.SetEntitySharedData(this, key, value);
	}

	public void SetSharedData(string key, ulong value)
	{
		NAPI.Data.SetEntitySharedData(this, key, value);
	}

	public void SetSharedData(string key, float value)
	{
		NAPI.Data.SetEntitySharedData(this, key, value);
	}

	public void SetSharedData(string key, bool value)
	{
		NAPI.Data.SetEntitySharedData(this, key, value);
	}

	public void SetSharedData(Dictionary<string, object> value)
	{
		NAPI.Data.SetEntitySharedData(this, value);
	}

	public T GetSharedData<T>(string key)
	{
		return (T)NAPI.Data.GetEntitySharedData(this, key);
	}

	public void ResetSharedData(string key)
	{
		NAPI.Data.ResetEntitySharedData(this, key);
	}

	public bool HasSharedData(string key)
	{
		return NAPI.Data.HasEntitySharedData(this, key);
	}
}
