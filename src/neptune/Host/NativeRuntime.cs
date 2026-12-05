using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using System.Text.Json;
using Bootstrapper;
using GTANetworkAPI;
using MP.Legacy;

namespace MP.Neptune;

internal static class NativeRuntime
{
    internal static EngineTransport Transport = null!;
    [ThreadStatic] static List<object?>? arguments;
    [ThreadStatic] static List<IntPtr>? allocations;
    static readonly ConcurrentDictionary<long, List<object?>> slots = new();
    static long slotSequence;

    internal static T Call<T>(string operation, params object?[] values)
    {
        var reply = Request(operation, values);
        return reply.Deserialize<T>(EngineTransport.Json) ?? throw new InvalidDataException("The MP engine returned an invalid native result: " + operation);
    }

    internal static void Call(string operation, params object?[] values)
    {
        if (operation.StartsWith("PushEvent", StringComparison.Ordinal)) { Push(operation, values); return; }
        Request(operation, values);
    }

    static JsonElement Request(string operation, object?[] values)
    {
        ClearMemory();
        var prepared = values.ToArray();
        if (operation.Contains("SharedData", StringComparison.Ordinal)) {
            var keyIndex = operation.Contains("PlayerOwn", StringComparison.Ordinal) ? 1 : 2;
            if (!operation.Contains("Multiple", StringComparison.Ordinal) && keyIndex < prepared.Length && prepared[keyIndex] is ulong hash)
                prepared[keyIndex] = WireNames.Resolve(hash);
        }
        object?[]? eventArguments = null;
        if (operation.StartsWith("Trigger", StringComparison.Ordinal) || operation.StartsWith("InvokeNative", StringComparison.Ordinal) ||
            operation is "ReplyRpc" or "RejectRpc" or "SetEntitySharedData" or "SetPlayerOwnSharedData" || operation.Contains("MultipleSharedData", StringComparison.Ordinal) || operation == "CreateDummyEntity") {
            if (operation.EndsWith("_TS", StringComparison.Ordinal)) {
                var slot = Convert.ToInt64(prepared[0], System.Globalization.CultureInfo.InvariantCulture);
                if (!slots.TryRemove(slot, out var queued)) throw new InvalidDataException("Unknown Neptune event slot.");
                eventArguments = queued.ToArray();
            } else { eventArguments = arguments?.ToArray() ?? []; arguments?.Clear(); }
        }
        if (operation.StartsWith("TriggerClient", StringComparison.Ordinal) || operation == "TriggerLocalEvent") {
            var index = prepared.Length - 1;
            if (operation == "TriggerClientEvent") index = 1;
            if (index >= 0 && prepared[index] is ulong hash) prepared[index] = WireNames.Resolve(hash);
        }
        var reply = Transport.Call(operation, eventArguments == null ? prepared : [.. prepared, new EventArguments(eventArguments)]);
        if (operation.StartsWith("Create", StringComparison.Ordinal)) {
            var type = operation switch {
                "CreateVehicle" => 1, "CreateObject" => 2, "CreateBlip" => 4, "CreateCheckpoint" => 5,
                "CreateMarker" => 6, "CreateTextLabel" => 8, "CreateDummyEntity" => 9, "CreatePed" => 10,
                _ when operation.EndsWith("ColShape", StringComparison.Ordinal) => 7, _ => -1
            };
            if (type >= 0) EventInternalClass.OnEntityCreated((byte)type, reply.Deserialize<ushort>(EngineTransport.Json));
        }
        return reply;
    }

    static void Push(string operation, object?[] values)
    {
        var threaded = operation.EndsWith("_TS", StringComparison.Ordinal);
        List<object?> queue;
        if (threaded) {
            var slot = Convert.ToInt64(values[0], System.Globalization.CultureInfo.InvariantCulture);
            if (!slots.TryGetValue(slot, out queue!)) throw new InvalidDataException("Unknown Neptune event slot.");
            values = values[1..];
        } else queue = arguments ??= [];
        if (queue.Count >= 256) throw new InvalidDataException("Too many Neptune event arguments.");
        var kind = operation.Replace("PushEvent", "", StringComparison.Ordinal).Replace("_TS", "", StringComparison.Ordinal);
        var value = kind switch {
            "Null" => null,
            "Entity" => new EntityReference(Convert.ToUInt16(values[0]), Convert.ToByte(values[1])),
            "Vector" => new Position(Convert.ToSingle(values[0]), Convert.ToSingle(values[1]), Convert.ToSingle(values[2])),
            "Object" => JsonDocument.Parse((string)values[0]!).RootElement.Clone(),
            "BinBuffer" => new BinaryValue((string)values[0]!),
            "MsgPackObject" => new MessagePackValue((string)values[0]!),
            _ => values[0]
        };
        queue.Add(value);
    }

    internal static IntPtr Pointer(string operation, params object?[] values)
    {
        if (operation == "AllocEvent_TS") {
            var id = Interlocked.Increment(ref slotSequence);
            if (!slots.TryAdd(id, [])) throw new InvalidDataException("Duplicate event slot.");
            return new IntPtr(id);
        }
        if (operation.StartsWith("PushEvent", StringComparison.Ordinal)) {
            Push(operation, values);
            return operation.EndsWith("_TS", StringComparison.Ordinal) ? new IntPtr(Convert.ToInt64(values[0])) : IntPtr.Zero;
        }
        var reply = Request(operation, values);
        if (operation is "GetEntitySharedData" or "GetPlayerOwnSharedData") {
            var argument = EventInternalClass.Argument.FromObject(Unpack(reply));
            if (argument.Type is 3 or 6) Track(argument.StringValue);
            return Structure(argument);
        }
        if (operation is "GetEntityVelocity" or "GetMarkerDirection" or "GetCheckpointDirection" or "GetPlayerAimingAt") {
            var vector = reply.Deserialize<float[]>(EngineTransport.Json) ?? throw new InvalidDataException("Invalid MP vector.");
            if (vector.Length != 3) throw new InvalidDataException("Invalid MP vector length.");
            return Structure(new Vector3(vector[0], vector[1], vector[2]));
        }
        if (operation == "GetPlayerHeadBlend") return Structure(reply.Deserialize<HeadBlend>(EngineTransport.Json));
        if (operation == "GetPlayerHeadOverlay") return Structure(reply.Deserialize<HeadOverlay>(EngineTransport.Json));
        return Track(Marshal.StringToCoTaskMemUTF8(reply.GetString() ?? ""));
    }

    internal static object? Unpack(JsonElement value) => value.ValueKind switch {
        JsonValueKind.Null => null,
        JsonValueKind.True => true,
        JsonValueKind.False => false,
        JsonValueKind.String => value.GetString(),
        JsonValueKind.Number when value.TryGetInt32(out var number) => number,
        JsonValueKind.Number when value.TryGetInt64(out var number) => number,
        JsonValueKind.Number => value.GetSingle(),
        JsonValueKind.Array => value.EnumerateArray().Select(Unpack).ToArray(),
        JsonValueKind.Object when value.TryGetProperty("__mpEntity", out var entity) => RAGE.EntityManager.GetAt((EntityType)value.GetProperty("entityType").GetByte(), entity.GetUInt16()),
        JsonValueKind.Object when value.TryGetProperty("__mpVector", out var vector) => new Vector3(vector[0].GetSingle(), vector[1].GetSingle(), vector[2].GetSingle()),
        _ => Newtonsoft.Json.JsonConvert.DeserializeObject(value.GetRawText())
    };

    static IntPtr Structure<T>(T value)
    {
        var pointer = Track(Marshal.AllocCoTaskMem(Marshal.SizeOf<T>()));
        Marshal.StructureToPtr(value!, pointer, false);
        return pointer;
    }
    static IntPtr Track(IntPtr value) { (allocations ??= []).Add(value); return value; }
    static void ClearMemory()
    {
        if (allocations == null) return;
        foreach (var pointer in allocations) Marshal.FreeCoTaskMem(pointer);
        allocations.Clear();
    }
    internal static unsafe string Bytes(byte* buffer, int length)
    {
        if (length < 0 || length > EngineTransport.MaximumFrameBytes || (length > 0 && buffer == null)) throw new InvalidDataException("Invalid Neptune binary buffer.");
        return Convert.ToBase64String(new ReadOnlySpan<byte>(buffer, length));
    }
    internal static unsafe string[] Keys(ulong* keys, int count)
    {
        if (count < 0 || count > 4096 || (count > 0 && keys == null)) throw new InvalidDataException("Invalid Neptune data key buffer.");
        var result = new string[count];
        for (var i = 0; i < count; i++) result[i] = WireNames.Resolve(keys[i]);
        return result;
    }

    sealed record EventArguments(object?[] EventArgs);
    sealed record EntityReference([property: System.Text.Json.Serialization.JsonPropertyName("__mpEntity")] ushort Id, byte EntityType);
    sealed record Position([property: System.Text.Json.Serialization.JsonPropertyName("__mpVector")] float[] Coordinates) {
        public Position(float x, float y, float z) : this([x, y, z]) { }
    }
    sealed record BinaryValue([property: System.Text.Json.Serialization.JsonPropertyName("__mpBinary")] string Value);
    sealed record MessagePackValue([property: System.Text.Json.Serialization.JsonPropertyName("__mpMessagePack")] string Value);
}
