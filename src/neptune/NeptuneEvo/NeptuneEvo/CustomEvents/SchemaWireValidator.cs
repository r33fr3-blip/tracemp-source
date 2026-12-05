using System;
using Redage.SDK;

namespace NeptuneEvo.CustomEvents;

public static class SchemaWireValidator
{
	public static bool IsEntitySlot(EventCatalog.ArgSchema a)
	{
		if (a == null)
		{
			return false;
		}
		if ((a.Cs ?? string.Empty).Equals("ExtPlayer", StringComparison.Ordinal))
		{
			return true;
		}
		string text = a.Raw ?? string.Empty;
		if (text.Equals("ExtPlayer", StringComparison.Ordinal) || text.Equals("ExtVehicle", StringComparison.Ordinal) || text.Equals("ExtPed", StringComparison.Ordinal) || text.Equals("ExtObject", StringComparison.Ordinal) || text.Equals("Entity", StringComparison.Ordinal))
		{
			return true;
		}
		string text2 = a.Ts ?? string.Empty;
		if (!text2.Equals("PlayerMp", StringComparison.Ordinal) && !text2.Equals("VehicleMp", StringComparison.Ordinal) && !text2.Equals("PedMp", StringComparison.Ordinal) && !text2.Equals("ObjectMp", StringComparison.Ordinal))
		{
			return text2.Equals("EntityMp", StringComparison.Ordinal);
		}
		return true;
	}

	public static bool IsUnresolvedEntityValue(object? value)
	{
		if (value != null)
		{
			return value is UnresolvedEntityRef;
		}
		return true;
	}

	public static bool TryGetUnresolvedEntity(object? value, out string? kind, out int id)
	{
		kind = null;
		id = 0;
		if (value is UnresolvedEntityRef unresolvedEntityRef)
		{
			kind = unresolvedEntityRef.Kind;
			id = unresolvedEntityRef.Id;
			return !string.IsNullOrEmpty(kind);
		}
		return false;
	}

	public static bool HasUnresolvedEntity(string eventName, object?[] payload, out int index)
	{
		index = -1;
		if (!EventCatalog.TryGet(eventName, out EventCatalog.EventSchemaEntry entry) || entry?.Args == null)
		{
			return false;
		}
		if (payload == null)
		{
			payload = Array.Empty<object>();
		}
		for (int i = 0; i < entry.Args.Length && i < payload.Length; i++)
		{
			if (IsEntitySlot(entry.Args[i]) && !entry.Args[i].Optional && IsUnresolvedEntityValue(payload[i]))
			{
				index = i;
				return true;
			}
		}
		return false;
	}

	public static bool TryMatch(string eventName, object?[] payload, out string? reason)
	{
		reason = null;
		if (string.IsNullOrEmpty(eventName))
		{
			reason = "empty_name";
			return false;
		}
		if (!EventCatalog.TryGet(eventName, out EventCatalog.EventSchemaEntry entry) || entry == null)
		{
			return true;
		}
		if (!string.Equals(entry.Dir, "c2s", StringComparison.Ordinal))
		{
			return true;
		}
		if (payload == null)
		{
			payload = Array.Empty<object>();
		}
		EventCatalog.ArgSchema[] args = entry.Args;
		if (args == null || args.Length == 0)
		{
			return true;
		}
		int num = 0;
		for (int i = 0; i < args.Length; i++)
		{
			if (!args[i].Optional)
			{
				num = i + 1;
			}
		}
		if (payload.Length < num)
		{
			reason = "arity";
			return false;
		}
		for (int j = 0; j < args.Length && j < payload.Length; j++)
		{
			EventCatalog.ArgSchema argSchema = args[j];
			object obj = payload[j];
			if (obj == null || obj is UnresolvedEntityRef)
			{
				if (!argSchema.Optional)
				{
					reason = $"null:a{j}";
					return false;
				}
				continue;
			}
			string text = argSchema.Cs ?? "object";
			switch (text)
			{
			case "int":
				if (!IsIntLike(obj))
				{
					reason = $"type:a{j}:int";
					return false;
				}
				break;
			case "object":
			case "json":
			case "ExtPlayer":
				continue;
			}
			if (text == "float" && !WireNumbers.TryFloat(obj, out var _))
			{
				reason = $"type:a{j}:float";
				return false;
			}
			if (text == "double" && !IsFloatLike(obj))
			{
				reason = $"type:a{j}:double";
				return false;
			}
			if (text == "bool" && !IsBoolLike(obj))
			{
				reason = $"type:a{j}:bool";
				return false;
			}
			if (text == "string" && !(obj is string) && !IsPrimitiveStringable(obj))
			{
				reason = $"type:a{j}:string";
				return false;
			}
		}
		return true;
	}

	private static bool IsIntLike(object v)
	{
		int value;
		return WireNumbers.TryInt(v, out value);
	}

	private static bool IsFloatLike(object v)
	{
		double value;
		return WireNumbers.TryDouble(v, out value);
	}

	private static bool IsBoolLike(object v)
	{
		if ((!(v is bool) && !(v is int)) || 1 == 0)
		{
			if (v is string value)
			{
				bool result;
				return bool.TryParse(value, out result);
			}
			return false;
		}
		return true;
	}

	private static bool IsPrimitiveStringable(object v)
	{
		return v is IConvertible;
	}
}
