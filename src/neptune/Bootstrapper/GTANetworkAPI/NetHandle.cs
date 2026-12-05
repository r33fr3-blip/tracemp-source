namespace GTANetworkAPI;

public struct NetHandle(ushort handle, EntityType type)
{
	public bool IsNull => Value == ushort.MaxValue;

	public ushort Value { get; set; } = handle;

	public EntityType Type { get; set; } = type;

	public override bool Equals(object obj)
	{
		if (!(obj is NetHandle netHandle))
		{
			return false;
		}
		if (Value == netHandle.Value)
		{
			return Type == netHandle.Type;
		}
		return false;
	}

	public static bool operator ==(NetHandle left, NetHandle right)
	{
		if (left.Value == right.Value)
		{
			return left.Type == right.Type;
		}
		return false;
	}

	public static bool operator !=(NetHandle left, NetHandle right)
	{
		if (left.Value == right.Value)
		{
			return left.Type != right.Type;
		}
		return true;
	}

	public override int GetHashCode()
	{
		return Value.GetHashCode();
	}

	public override string ToString()
	{
		return Value.ToString();
	}

	public T Entity<T>()
	{
		return NAPI.Entity.GetEntityFromHandle<T>(this);
	}
}
